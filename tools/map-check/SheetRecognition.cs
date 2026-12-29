// Shared by both editions. Recognize painted footprints before choosing a mesh.
// No text recognition, camera transforms, guessed floor area or extra image read.
using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    bool ReadPlanInk {get{return colourBrief&&autoInk&&!oblique;}}
    byte[] linkInk;
    int linkW,linkH;
    int PlanShade(Contour c,out int count){
        var votes=new int[9];
        for(int i=0;i<7;i++)for(int j=0;j<7;j++){
            var x=c.left+(c.right-c.left)*(i+.5)/7;
            var y=c.top+(c.bottom-c.top)*(j+.5)/7;
            if(c.Encloses(x,y))votes[linkInk[(int)(y*.01*linkH)*linkW+(int)(x*.01*linkW)]]++;
        }
        votes[0]=0;count=votes.Max();return Array.IndexOf(votes,count);
    }
    // Only depict a narrow, continuously painted connection. A flat strip
    // makes no claim about its elevation and leaves both roofs independent.
    void LinkWalks(List<Contour> built){
        if(linkInk==null||built.Count<2)return;
        int found=0;
        var tiles=built.Select(c=>{int n;int v=PlanShade(c,out n);return new{c,n,v};})
            .Where(p=>p.n>=15&&p.v!=4&&p.v!=5&&p.v!=6&&p.v!=7).ToArray();
        foreach(var a in tiles)foreach(var b in tiles){
            if(a==b||a.v!=b.v||found>=24||paintedAreas.Count>=48)continue;
            bool vert=a.c.bottom<b.c.top;
            double from=vert?a.c.bottom:a.c.right,to=vert?b.c.top:b.c.left;
            double low=vert?Math.Max(a.c.left,b.c.left):Math.Max(a.c.top,b.c.top);
            double high=vert?Math.Min(a.c.right,b.c.right):Math.Min(a.c.bottom,b.c.bottom);
            if(to-from<1||to-from>8||high-low<4||high-low>22)continue;
            int span=vert?linkW:linkH,begin=(int)(low*span*.01),end=(int)(high*span*.01);
            int streak=0,start=0,best=0;
            for(int i=begin;i<end;i++){
                int n=0;
                for(int j=0;j<11;j++){
                    double x=(i+.5)*100/span,y=from+(to-from)*(j+.5)/11;
                    if(linkInk[vert?(int)(y*.01*linkH)*linkW+i:i*linkW+(int)(y*.01*linkW)]==a.v&&
                       trace.Allowed(vert?x:y,vert?y:x))n++;
                }
                streak=n>=8?streak+1:0;
                if(streak>best){best=streak;start=i-streak+1;}
            }
            if(best<2||best>(end-begin)*.31)continue;
            double l=start*100.0/span,r=(start+best)*100.0/span,u=(l+r)*.5;
            if(built.Any(c=>c!=a.c&&c!=b.c&&c.Encloses(vert?u:(from+to)/2,vert?(from+to)/2:u)))continue;
            var strip=vert?new Contour{left=l,right=r,top=from-.4,bottom=to+.4}:
                new Contour{left=from-.4,right=to+.4,top=l,bottom=r};
            paintedAreas.Add(new object[]{"#BA9974",BriefRing(strip,0,0)});found++;
        }
        if(found>0)briefInfo["inkLinks"]=found;
        linkInk=null;
    }
    readonly Dictionary<Contour,byte> paintedRoofs=new Dictionary<Contour,byte>();
    readonly Dictionary<string[],Contour> roofSupport=new Dictionary<string[],Contour>();
    readonly HashSet<Contour> verifiedInk=new HashSet<Contour>();
    void SavePaintRoof(byte color,int w,int h,int[] pixels,int count,int l,int t,int dx,int dy){
        if(paintedRoofs.Count>=80)return;
        int step=dx+2;
        var mask=new bool[step*(dy+2)];
        for(int i=0;i<count;i++){
            int u=pixels[i];mask[(u/w-t+1)*step+u%w-l+1]=true;
        }
        var ring=StraightFill(mask,dx,dy,w,h,l,t,count);
        if(ring==null)return;
        var c=GroundPlot(ring,true);
        if(c==null||c.area>.29||c.area<.0038)return;
        // Recheck occupied and empty cells against this ring. A filled-in
        // courtyard, noisy symbols or a thick frame must not pass as a roof.
        int hits=0,inside=0;
        for(int y=0;y<dy;y++)for(int x=0;x<dx;x++){
            if(!c.Encloses((l+x+.5)*100/w,(t+y+.5)*100/h))continue;
            inside++;if(mask[(y+1)*step+x+1])hits++;
        }
        if(hits<.946*inside||hits<.93*count)return;
        paintedRoofs.Add(c,color);
    }
    // A reader's small rectangular hint is approximate. Fit it to four visible
    // pigment edges only when no existing contour could be matched.
    readonly Dictionary<string[],Contour> patchRoofs=new Dictionary<string[],Contour>();
    Contour LocalPaint(Contour box,byte[] hue,byte[] grey,int w,int h,string[] types){
        int l=(int)(box.left*w/100),t=(int)(box.top*h/100);
        int dx=(int)((box.right-box.left)*w/100),dy=(int)((box.bottom-box.top)*h/100);
        if(Math.Min(dx,dy)<11||dx*dy>w*h*.024||Math.Max(dx,dy)>w*.26)return null;
        int[] votes=new int[9];
        for(int y=t;y<t+dy;y++)for(int x=l;x<l+dx;x++)votes[hue[y*w+x]]++;
        votes[0]=0;int v=Array.IndexOf(votes,votes.Max());
        if(v==0||v==4||types[v]!=null&&types[v]!="楼"||votes[v]<dx*dy*.29)return null;
        double cx=box.X*w/100,cy=box.Y*h/100;
        double best=0;Contour fit=null;
        int[] side=new int[4];
        for(int angle=-45;angle<45;angle+=3){
            double u=Math.Cos(angle*Math.PI/180),z=Math.Sin(angle*Math.PI/180);
            int total=0;
            for(int i=0;i<4;i++){
                double a=i<2?u:-z,b=i<2?z:u;
                if((i&1)!=0){a=-a;b=-b;}
                double span=Math.Abs(a)*dx+Math.Abs(b)*dy;
                double span2=Math.Abs(b)*dx+Math.Abs(a)*dy;
                int peak=0;
                // Evaluate inside-outside transitions across the middle of
                // the wall. This tolerates text and a short attached corridor.
                for(int d=Math.Max(4,(int)(span*.135));d<=span*.77;d++){
                    int support=0;
                    for(int j=-5;j<=5;j++){
                        double x=cx+a*d-b*j*span2*.047,y=cy+b*d+a*j*span2*.047;
                        if(x<4||y<4||x>=w-4||y>=h-4)continue;
                        int p=(int)(y-b*2)*w+(int)(x-a*2),q=(int)(y+b*2)*w+(int)(x+a*2);
                        if(hue[p]==v&&hue[q]!=v&&(hue[(int)(y+3*b)*w+(int)(x+3*a)]!=v||grey[p]-grey[q]>32))support++;
                    }
                    if(support>peak){peak=support;side[i]=d;}
                }
                if(peak<6){total=0;break;}
                total+=peak;
            }
            if(total<34)continue;
            double width=side[0]+side[1],height=side[2]+side[3];
            // The two three-pixel pen bands must leave at least as much
            // uncontested interior as the bands occupy (as in WallDirection).
            if(Math.Min(width,height)<12||width*height<.34*dx*dy||width*height>dx*dy*1.35)continue;
            int hit=0,outer=0;
            for(int j=0;j<9;j++)for(int k=0;k<9;k++){
                double a=width*(j+.5)/9-side[1],b=height*(k+.5)/9-side[3];
                int x=(int)(cx+u*a-z*b),y=(int)(cy+z*a+u*b);
                if(x>=0&&y>=0&&x<w&&y<h&&hue[y*w+x]==v){
                    hit++;if(j==0||k==0||j==8||k==8)outer++;
                }
            }
            if(hit<52||outer<22)continue;
            double score=total+outer*.35+hit*.1;
            if(score<=best)continue;
            var ring=new double[4][];
            for(int i=0;i<4;i++){
                double a=i==0||i==3?-side[1]:side[0],b=i<2?-side[3]:side[2];
                ring[i]=new[]{R(100*(cx+u*a-z*b)/w),R(100*(cy+z*a+u*b)/h)};
            }
            if(ring.Any(p=>p[0]<0||p[1]<0||p[0]>100||p[1]>100||!trace.Clear(p[0],p[1])))continue;
            var c=GroundPlot(ring,true);
            if(c==null||InsideFill(c,box)<.70||BriefOverlap(c,box)<.57*BriefSize(box))continue;
            best=score;fit=c;
        }
        if(fit!=null){
            if(DiagonalInk(fit.ring[0],fit.ring[2],grey,w,h,90,1)>=17&&
               DiagonalInk(fit.ring[1],fit.ring[3],grey,w,h,90,1)>=17)return null;
            if(shapes.Any(a=>!a.crossed&&fillSites.Contains(a)&&BriefOverlap(a,fit)>0&&PlotConflict(a.ring,fit.ring)&&
                InsideFill(a,fit)<.55))return null;
        }
        return fit;
    }
    Contour RegionBounds(string[] a,int start){
        var x=new List<double>();var y=new List<double>();
        for(int j=start;j+1<a.Length;j+=2){x.Add(X(a,j));y.Add(X(a,j+1));}
        if(x.Count<2)return null;
        var c=new Contour{left=x.Min(),right=x.Max(),top=y.Min(),bottom=y.Max()};
        c.ring=BriefRing(c,0,0);return c;
    }
    static double WallDistance(Contour c,double x,double y,double scale){
        double best=double.MaxValue;
        for(int i=0;i<c.ring.Length;i++){
            var a=c.ring[i];var b=c.ring[(i+1)%c.ring.Length];
            double u=b[0]-a[0],v=(b[1]-a[1])*scale,px=x-a[0],py=(y-a[1])*scale;
            double s=Clamp((px*u+py*v)/Math.Max(.00001,u*u+v*v),0,1);
            best=Math.Min(best,Sq(px-s*u)+Sq(py-s*v));
        }
        return Math.Sqrt(best);
    }
    bool AnchorOn(Contour c,string[] q){
        if(q[0]=="楼名")return c.Encloses(X(q,2),X(q,3))||WallDistance(c,X(q,2),X(q,3),H/W)<=.95;
        int start=q.Length%2==1?1:2;
        if(q.Length-start!=4)return false;
        var box=RegionBounds(q,start);
        return box!=null&&BriefSize(box)>1&&c.Encloses(box.X,box.Y)&&CoversWing(c,box);
    }
    // Dark fill can satisfy the old two-diagonal test everywhere. Trust a
    // direct building annotation only when both diagonal bands are uniform.
    bool SolidInterior(Contour c,byte color,byte[] hue,byte[] grey,int w,int h){
        if(c.ring.Length!=4||!GridWalls(c.ring))return false;
        int left=(int)(c.left*w*.01),top=(int)(c.top*h*.01);
        int dx=(int)((c.right-c.left)*w*.01),dy=(int)((c.bottom-c.top)*h*.01);
        if(Math.Min(dx,dy)<19)return false;
        var lum=new List<double>();
        for(int i=1;i<=9;i++)for(int j=1;j<=9;j++)
            lum.Add(grey[(top+j*dy/10)*w+left+i*dx/10]);
        double mid=Middle(lum);
        int pad=Math.Max(1,(int)(.044*Math.Min(dx,dy)));
        for(int d=0;d<2;d++){
            int broken=0;
            for(int i=0;i<23;i++){
                double t=.12+i*.034;
                int x=left+(int)(dx*t),y=top+(int)(dy*(d==0?t:1-t));
                bool different=false;
                for(int j=-pad;j<=pad&&!different;j++)for(int k=-pad;k<=pad;k++){
                    int pos=(y+j)*w+x+k;
                    if(grey[pos]<mid-43||(hue[pos]==0&&grey[pos]<mid-12)||
                       (hue[pos]!=color&&!(hue[pos]==7&&color==6)&&Math.Abs(grey[pos]-mid)>28)){
                        different=true;break;
                    }
                }
                if(different)broken++;
            }
            if(broken>=9)return false;
        }
        return true;
    }
    // A large unlabelled shape also needs a pen boundary, not just a colour.
    // Check the normal contrast on every wing and on the empty side of notches.
    bool InkedWings(Contour c,byte[] grey,int w,int h){
        var p=c.ring;int n=p.Length;
        if(n<4||n>16||!GridWalls(p)||c.area<.015||c.area>.21)return false;
        double occupied=RoofArea(p)/BriefSize(c);
        if(n!=4&&(occupied<.4||occupied>.84))return false;
        int votes=0;
        for(int i=0;i<n;i++){
            var a=p[i];var b=p[(i+1)%n];
            double x=a[0]*w*.01,y=a[1]*h*.01,dx=b[0]*w*.01-x,dy=b[1]*h*.01-y;
            double len=Math.Sqrt(dx*dx+dy*dy);
            if(len<10)return false;
            double nx=-dy/len,ny=dx/len;
            int supported=0;
            for(int j=1;j<10;j++){
                int u=(int)(x+dx*j/10),v=(int)(y+dy*j/10);
                if(u<5||v<5||u>=w-5||v>=h-5)continue;
                int k=v*w+u,normal=(int)Math.Round(ny)*w+(int)Math.Round(nx);
                int edge=255;
                for(int s=-3;s<=3;s++)edge=Math.Min(edge,(int)grey[k+s*normal]);
                int lo=grey[k-5*normal],hi=grey[k+5*normal];
                if(Math.Min(lo,hi)-edge>19&&Math.Abs(hi-lo)>32)supported++;
            }
            if(supported<4)return false;
            votes+=supported;
        }
        return votes>=6*n;
    }
    // Project the ink test onto the actual polygon, not its bounding box.
    // Count a stroke only when it is darker than the local fill and spans
    // both halves. Letters in the centre and uniformly dark paint do not.
    static int DiagonalInk(double[] a,double[] b,byte[] grey,int w,int h,int limit,int radius){
        int hits=0,ends=0;
        for(int i=0;i<23;i++){
            double t=.105+.79*i/22;
            int u=(int)((a[0]*(1-t)+b[0]*t)*w*.01);
            int v=(int)((a[1]*(1-t)+b[1]*t)*h*.01);
            if(u<radius||v<radius||u+radius>=w||v+radius>=h)continue;
            bool dark=false;
            for(int y=v-radius;y<=v+radius&&!dark;y++)for(int x=u-radius;x<=u+radius;x++)
                if(grey[y*w+x]<limit){dark=true;break;}
            if(dark){hits++;if(i<5||i>=18)ends++;}
        }
        return Math.Min(hits,ends+11);
    }
    // Dark ink can cut a tilted coloured rectangle into two opposite wedges.
    // Test the two full chords across the gap. Repeated symbols, pillars or
    // neighbouring gables on their own must not be treated as a cancellation.
    void CheckWedges(byte[] grey,int w,int h){
        var tips=shapes.Where(c=>!c.used&&!c.crossed&&stains.ContainsKey(c)&&
            c.ring!=null&&c.ring.Length<=9&&c.area>=.002&&c.area<.042&&
            RoofArea(c.ring)<BriefSize(c)*.66&&InkRole(c)==0).Take(64).ToArray();
        for(int i=0;i<tips.Length;i++)for(int j=0;j<i;j++){
            var a=tips[i];var b=tips[j];
            if(a.crossed||b.crossed||stains[a]!=stains[b]||a.area/b.area<.62||a.area/b.area>1.62||
               Math.Abs(a.X-b.X)>1.6*(a.right-a.left)||Math.Abs(a.Y-b.Y)>1.6*(a.bottom-a.top))continue;
            double x=(a.X+b.X)*.5,y=(a.Y+b.Y)*.5;
            Func<double[],double> d=p=>Sq((p[0]-x)*w*.01)+Sq((p[1]-y)*h*.01);
            double r=Math.Min(a.ring.Max(d),b.ring.Max(d));
            if(r<400||a.ring.Min(d)>r*.06||b.ring.Min(d)>r*.06)continue;
            var ends=a.ring.Where(p=>d(p)>r*.71&&b.ring.Any(q=>d(q)>r*.71&&
                Sq((p[0]+q[0]-2*x)*w*.01)+Sq((p[1]+q[1]-2*y)*h*.01)<r*.034&&
                DiagonalInk(p,q,grey,w,h,51,2)>=20)).ToArray();
            if(ends.Any(p=>ends.Any(q=>Sq((p[0]-q[0])*w*.01)+Sq((p[1]-q[1])*h*.01)>r*.36)))
                a.crossed=b.crossed=true;
        }
    }
    int CheckPenMarks(byte[] hue,byte[] grey,int w,int h,string[][] names,Contour[] reserved){
        CheckWedges(grey,w,h);
        int corrected=0;var hist=new int[10];
        foreach(var c in shapes){
            if(c.used||c.ring==null||inkMarks.Contains(c)||c.area<.004||c.area>.21||
               c.ring.Length<4||c.ring.Length>9||(!c.crossed&&c.ring.Length!=4))continue;
            int width=(int)((c.right-c.left)*w*.01),height=(int)((c.bottom-c.top)*h*.01);
            if(Math.Min(width,height)<20)continue;
            bool tilted=!GridWalls(c.ring);
            bool named=names.Any(a=>c.Encloses(X(a,2),X(a,3)));
            if(c.crossed&&!tilted&&!named)continue;
            int n=0,sum=0;Array.Clear(hist,0,hist.Length);
            for(int j=1;j<18;j++)for(int i=1;i<18;i++){
                double x=c.left+(c.right-c.left)*i/18,y=c.top+(c.bottom-c.top)*j/18;
                if(!c.Encloses(x,y))continue;
                int k=(int)(y*h*.01)*w+(int)(x*w*.01);
                byte v=hue[k];hist[v==7?6:v]++;sum+=grey[k];n++;
            }
            if(n<100)continue;
            int tone=Array.IndexOf(hist,hist.Max());
            if(tone==0||tone==4||hist[tone]<.63*n)continue;
            int pad=Math.Max(1,Math.Min(3,Math.Min(width,height)/40));
            int limit=Math.Min(92,sum/n-29);
            if(limit<26)continue;
            int diagonals=0;
            for(int i=0;i<c.ring.Length&&diagonals<2;i++)
                for(int j=i+2;j<c.ring.Length&&diagonals<2;j++){
                    if(i==0&&j==c.ring.Length-1)continue;
                    if(DiagonalInk(c.ring[i],c.ring[j],grey,w,h,limit,pad)>=18)diagonals++;
                }
            if(!c.crossed){
                if(diagonals==2&&fillSites.Contains(c))c.crossed=true;
                continue;
            }
            // Reuse the pen perimeter only. Never invent one from the text.
            if(diagonals>0||hist[tone]<(named?.70:.89)*n||!named&&
               (c.ring.Length>7||RoofArea(c.ring)>.93*BriefSize(c))||
               reserved.Any(b=>BriefOverlap(c,b)>0&&PlotConflict(c.ring,b.ring)))continue;
            c.crossed=false;corrected++;
        }
        return corrected;
    }
    void ReadRoofSupport(string[][] ops,byte[] hue,byte[] grey,int w,int height){
        var hints=ops.Where(a=>a[0]=="楼框"&&(a.Length==5||a.Length==6)).ToArray();
        var tags=captions.Where(a=>a[0]=="楼名").ToArray();
        var reserved=ops.Where(a=>In(a[0],"忽略框","绿框","水框","场框","广场框","字框")||
            a[0]=="楼框"&&a.Length>6).Select(a=>RegionBounds(a,a.Length%2==1?1:2)).Where(b=>b!=null).ToArray();
        int recovered=0,strikes=0;
        if(InkPage(ops))strikes=CheckPenMarks(hue,grey,w,height,tags,reserved);
        foreach(var c in paintedRoofs.Keys.OrderByDescending(a=>a.area)){
            if(reserved.Any(b=>BriefOverlap(c,b)>0&&PlotConflict(c.ring,b.ring)))continue;
            if(sheet!=null&&c.ring.Any(p=>Enumerable.Range(0,4).Any(i=>{
                double x=p[0]*sheetWidth*.01,y=p[1]*sheetHeight*.01;
                return ((i<2?x:y)-sheet[i].At(i<2?y:x))*((i&1)==0?1:-1)<-1;
            })))continue;
            var overlaps=shapes.Where(z=>z.ring!=null&&BriefOverlap(c,z)>0&&PlotConflict(c.ring,z.ring)).ToList();
            if(overlaps.Any(z=>z.used||inkMarks.Contains(z)||innerYards.ContainsKey(z)||
                outlinedSites.Contains(z)||openPlots.Contains(z)))continue;
            if(openPlots.Any(z=>BriefOverlap(c,z)>0&&PlotConflict(c.ring,z.ring)))continue;
            var owners=hints.Where(a=>AnchorOn(c,a)).ToArray();
            var labelsHere=tags.Where(q=>AnchorOn(c,q)).ToArray();
            if(owners.Length>1||labelsHere.Length>1)continue;
            var h=owners.FirstOrDefault();
            var box=h==null?null:RegionBounds(h,h.Length-4);
            double area=RoofArea(c.ring);
            bool partial=box!=null&&c.ring.Length>=6&&area<.92*BriefSize(c)&&
                BriefSize(box)<.65*area&&BriefSize(box)>.13*area&&InsideFill(box,c)>.79;
            // If a second explicit footprint also touches the paint, defer to the
            // general multi-wing and courtyard logic. Never merge by name.
            if(owners.Length!=0&&hints.Any(q=>q!=h&&BriefOverlap(c,RegionBounds(q,q.Length-4))>0))continue;
            var same=overlaps.FirstOrDefault(z=>InsideFill(z,c)>.875&&InsideFill(c,z)>.875);
            if(overlaps.Any(z=>z!=same&&RoofArea(z.ring)>area*.035))continue;
            if(same!=null){
                if(same.crossed){
                    // No caption: insist on a clear perimeter AND a distinct
                    // neighbouring building of similar size in the same row.
                    bool neighbour=owners.Length+labelsHere.Length==0&&c.ring.Length==4&&
                        InkedWings(c,grey,w,height)&&shapes.Any(a=>!a.crossed&&!a.used&&
                        fillSites.Contains(a)&&a.ring.Length==4&&BriefOverlap(a,c)==0&&
                        a.area>c.area*.55&&a.area<c.area*1.8&&
                        ((Math.Abs(a.Y-c.Y)<.15*(c.bottom-c.top)&&Math.Abs(a.X-c.X)<1.8*(c.right-c.left))||
                         (Math.Abs(a.X-c.X)<.15*(c.right-c.left)&&Math.Abs(a.Y-c.Y)<1.8*(c.bottom-c.top))));
                    if(overlaps.Count!=1||labelsHere.Length+owners.Length!=1&&!neighbour||
                       !SolidInterior(c,paintedRoofs[c],hue,grey,w,height))continue;
                    same.crossed=false;strikes++;
                    // De-noise a recovered rectangle only when each corner
                    // agrees with one distinct user corner within pen width.
                    if(box!=null&&same.ring.Length==4&&c.ring.Length==4&&
                       Math.Min((box.right-box.left)*w,(box.bottom-box.top)*height)>2500&&
                       box.ring.All(p=>same.ring.Count(a=>Math.Abs(p[0]-a[0])*w<=300&&
                           Math.Abs(p[1]-a[1])*height<=300)==1)&&
                       !reserved.Any(b=>PlotConflict(b.ring,box.ring))&&
                       !shapes.Any(a=>a!=same&&a.ring!=null&&BriefOverlap(a,box)>0&&PlotConflict(a.ring,box.ring))){
                        same.ring=box.ring;same.top=box.top;same.bottom=box.bottom;
                        same.left=box.left;same.right=box.right;same.area=BriefSize(box)*.0001;
                    }
                }
                if(!partial){verifiedInk.Add(same);continue;}
                if(same.ring.Length<6||!CoversWing(same,box)||!same.Encloses(box.X,box.Y))continue;
                roofSupport[h]=same;verifiedInk.Add(same);continue;
            }
            if(overlaps.Count!=0||shapes.Count>=HouseLimit)continue;
            if(!partial){
                if(owners.Length>0||hints.Any(q=>BriefOverlap(c,RegionBounds(q,q.Length-4))>0))continue;
                if(labelsHere.Length==0){
                    if(c.ring.Length<6||!InkedWings(c,grey,w,height))continue;
                }else if(c.area>.14)continue;
            }
            if(!trace.Clear(c.X,c.Y)||!c.ring.All(p=>trace.Clear(p[0],p[1])))continue;
            shapes.Add(c);stains[c]=paintedRoofs[c];fillSites.Add(c);verifiedInk.Add(c);
            if(partial)roofSupport[h]=c;
            recovered++;
        }
        briefInfo["solidChecks"]=paintedRoofs.Count;
        briefInfo["recoveredFromPaint"]=recovered;
        briefInfo["solidNotStrike"]=strikes;
    }
    // A named hint can describe just one wing of an already traced coloured
    // roof. Only use it when the centre, extent and other hints all agree.
    Contour SingleWing(string[] q,Contour box,string[][] ops){
        var sites=shapes.Where(a=>!a.used&&!a.crossed&&fillSites.Contains(a)&&
            !innerYards.ContainsKey(a)&&!inkMarks.Contains(a)&&!openPlots.Contains(a)&&
            BriefOverlap(a,box)>0&&a.Encloses(box.X,box.Y)).Take(2).ToArray();
        if(sites.Length!=1)return null;
        var c=sites[0];
        if(c.ring.Length<6||c.ring.Length>12||c.area<.012||c.area>.17)return null;
        double area=RoofArea(c.ring),part=BriefSize(box)/area;
        if(part<.25||part>.73||area>.9*BriefSize(c)||area<.5*BriefSize(c)||
           InsideFill(box,c)<.46||InsideFill(c,box)<.21||
           WallDistance(c,box.X,box.Y,H/W)<.8)return null;
        foreach(var other in ops.Where(a=>a!=q&&a[0]=="楼框")){
            var b=RegionBounds(other,other.Length%2==1?1:2);
            if(b!=null&&BriefOverlap(b,c)>0&&PlotConflict(b.ring,c.ring))return null;
        }
        if(shapes.Any(a=>a!=c&&!a.used&&!a.crossed&&BriefOverlap(a,box)>0&&
            InsideFill(box,a)>.16))return null;
        return c;
    }
    void SettleNames(){
        var matched=new HashSet<Contour>();
        foreach(var q in captions.Where(q=>q[0]=="楼名")){
            double x=X(q,2),y=X(q,3);
            foreach(var a in shapes.Where(c=>!c.crossed&&!c.used&&c.Encloses(x,y)))matched.Add(a);
        }
        int count=0;
        foreach(var q in captions.Where(q=>q[0]=="楼名")){
            double x=X(q,2),y=X(q,3);
            if(shapes.Any(c=>c.Encloses(x,y)))continue;
            var sites=shapes.Where(c=>!c.crossed&&!c.used&&c.Near(x,y,1.6*Math.Max(1,W/H))&&
                WallDistance(c,x,y,H/W)<1.55).Take(2).ToArray();
            if(sites.Length!=1)continue;
            var roof=sites[0];
            if(!verifiedInk.Contains(roof)||matched.Contains(roof)||innerYards.ContainsKey(roof))continue;
            if(WallDistance(roof,x,y,H/W)>.95)continue;
            // Step only just inside a well-supported wall. Never jump a road,
            // a competing outline or a courtyard to guess a label's owner.
            double dist=1.85,u=x,v=y;
            for(int j=-5;j<=5;j++)for(int i=-5;i<=5;i++){
                double a=x+i*.35,b=y+j*.35*W/H,d=.35*Math.Sqrt(i*i+j*j);
                if(d<dist&&roof.Encloses(a,b)&&WallDistance(roof,a,b,H/W)>.3){
                    dist=d;u=a;v=b;
                }
            }
            if(dist>=1.85||!trace.Clear(u,v)||!trace.Clear(x,y)||
                streets.Any(s=>Distance((double[][])s[2],x,y)<D(s[1])*100/W+1.5))continue;
            q[2]=Fmt(u);q[3]=Fmt(v);matched.Add(roof);count++;
        }
        briefInfo["labelSnaps"]=count;
    }
 }
}
