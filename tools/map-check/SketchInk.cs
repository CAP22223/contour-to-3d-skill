// The source paper is an input and a flat reference, never a 3D texture.
// Trace disconnected pen strokes in image space before reducing to the navigation grid.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Linq;

partial class Admission {
 static bool IsPaper(Image image){
    if(image==null)return false;
    using(var b=new Bitmap(168,112)){
        using(var g=Graphics.FromImage(b)){
            g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.DrawImage(image,0,0,b.Width,b.Height);
        }
        int blank=0;
        for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){
            Color c=b.GetPixel(x,y);
            int lo=Math.Min(c.R,Math.Min(c.G,c.B)),hi=Math.Max(c.R,Math.Max(c.G,c.B));
            if(lo>=205&&hi-lo<44)blank++;
        }
        return blank>b.Width*b.Height*.61;
    }
 }
 sealed partial class QuickTrace {
    sealed class Dash {
        public double X,Y,U,V,Length;
        public double[] Tip;
        public Dash Tail;
        public int[] Link={-1,-1};
        public double[] Cost={double.MaxValue,double.MaxValue};
        public double Dist(double x,double y){return Math.Sqrt(Sq(x-X)+Sq(y-Y));}
        public void Offer(int index,double side,double cost){
            int k=side<0?0:1;
            if(cost<Cost[k]){Cost[k]=cost;Link[k]=index;}
        }
    }
    int iw,ih;
    readonly List<List<Dash>> chains=new List<List<Dash>>();
    public int LastDashes;
    // Keep only nearby compact components for a two-wing test at route ends.
    // This is geometric evidence, never an attempt to read handwriting.
    readonly List<int[]> arrowInk=new List<int[]>();
    public bool Directed;
    double ArrowScore(Dash last,Dash prior){
        double dx=last.X-prior.X,dy=last.Y-prior.Y,d=Math.Sqrt(dx*dx+dy*dy);
        if(d<3)return 0;
        dx/=d;dy/=d;
        double best=0;
        foreach(var pts in arrowInk){
            if(last.Dist(pts[0]%iw,pts[0]/iw)>d*4.5)continue;
            for(int turn=-1;turn<=1;turn++){
                double ca=turn==0?1:.96593,sa=.258819*turn;
                double tx=dx*ca-dy*sa,ty=dy*ca+dx*sa,tip=-1e6,side=0,lo=1e6;
                foreach(int k in pts){
                    double x=k%iw-last.X,y=k/iw-last.Y,t=x*tx+y*ty;
                    if(t>tip){tip=t;side=x*ty-y*tx;}
                    if(t<lo)lo=t;
                }
                double length=tip-lo;
                // A small detached glyph beyond both the local dash spacing and
                // its own full span is not reliable evidence of a terminal arrow.
                if(lo>d*1.25&&lo>length)continue;
                if(tip<.05*d||tip>2.65*d||Math.Abs(side)>d*.42||length<.37*d||length>3.8*d)continue;
                double widthA=0,widthB=0,atA=0,atB=0;
                foreach(int k in pts){
                    double x=k%iw-last.X,y=k/iw-last.Y,z=tip-x*tx-y*ty,o=x*ty-y*tx-side;
                    if(o>widthA){widthA=o;atA=z;}
                    if(-o>widthB){widthB=-o;atB=z;}
                }
                double wing=(atA+atB)*.5,width=(widthA+widthB)*.5;
                if(width<Math.Max(3.6,.16*d)||width>1.3*d||wing<d*.32||wing>2.3*d||
                    Math.Min(atA,atB)<wing*.6||Math.Min(widthA,widthB)<width*.61||width<wing*.22||width>wing*1.25)continue;
                int left=0,right=0,ahead=0;
                foreach(int k in pts){
                    double x=k%iw-last.X,y=k/iw-last.Y,z=tip-x*tx-y*ty,o=x*ty-y*tx-side;
                    if(z<.31*wing&&Math.Abs(o)>.63*width)ahead++;
                    if(z<.08*wing||z>wing)continue;
                    int bit=1<<((int)(z*10/wing));
                    if(Math.Abs(o-widthA*z/atA)<1.75+width*.19)left|=bit;
                    if(Math.Abs(o+widthB*z/atB)<1.75+width*.19)right|=bit;
                }
                int l=0,r=0;
                for(int j=0;j<10;j++){l+=(left>>j)&1;r+=(right>>j)&1;}
                if(l<7||r<7||ahead>pts.Length*.045)continue;
                double score=(l+r)*.05-Math.Abs(side/d)*.16;
                if(score>best){
                    best=score;
                    last.Tip=new[]{last.X+tip*tx+side*ty,last.Y+tip*ty-side*tx};
                }
            }
        }
        return best;
    }
    // Only rescue a single isolated short dash if it leads into a strong two-wing arrow.
    // Do not relink the stroke graph or change the ordering of competing lines.
    readonly List<Dash> looseEnds=new List<Dash>();
    double TailScore(Dash end,Dash prior){
        Dash match=null;
        double best=0;
        foreach(var d in looseEnds){
            double gap=end.Dist(d.X,d.Y);
            if(d.Length<end.Length*.30||d.Length>end.Length*.50||
               gap<end.Length*.95||gap>end.Length*2||gap>Math.Max(iw,ih)*.079)continue;
            double x=(d.X-end.X)/gap,y=(d.Y-end.Y)/gap;
            if((end.X-prior.X)*x+(end.Y-prior.Y)*y<.5*end.Dist(prior.X,prior.Y)||
               Math.Abs(end.U*x+end.V*y)<.96||Math.Abs(d.U*x+d.V*y)<.96)continue;
            double score=ArrowScore(d,end);
            if(score<.86||d.Tip==null||d.Dist(d.Tip[0],d.Tip[1])>gap*1.25)continue;
            if(match!=null)return 0;
            match=d;best=score;
        }
        if(match!=null){end.Tail=match;end.Tip=match.Tip;}
        return best;
    }
    bool ReverseLine(List<Dash> line){
        var a=line.First();var b=line.Last();
        a.Tail=b.Tail=null;a.Tip=b.Tip=null;
        double left=ArrowScore(a,line[1]),right=ArrowScore(b,line[line.Count-2]);
        if(line.Count>=6&&a.Length>0&&Math.Max(left,right)<.72){
            double ta=TailScore(a,line[1]),tb=TailScore(b,line[line.Count-2]);
            if(ta>0&&tb==0)left=ta;
            if(tb>0&&ta==0)right=tb;
            if(ta>0&&tb>0){a.Tail=b.Tail=null;a.Tip=b.Tip=null;}
        }
        Directed=Math.Max(left,right)>.72&&Math.Abs(right-left)>.14;
        if(Directed)return left>right;
        return Math.Abs(b.Y-a.Y)>Math.Abs(b.X-a.X)*.28?b.Y>a.Y:a.X>b.X;
    }
    public void ReadDashes(Image source){
        double f=Math.Min(1,1024.0/Math.Max(source.Width,source.Height));
        iw=(int)Math.Round(source.Width*f);ih=(int)Math.Round(source.Height*f);
        var ink=new bool[iw*ih];
        using(var b=new Bitmap(iw,ih,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b)){
                g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(source,0,0,iw,ih);
            }
            var pixels=b.LockBits(new Rectangle(0,0,iw,ih),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{
                byte[] row=new byte[iw*4];
                for(int y=0;y<ih;y++){
                    Marshal.Copy(IntPtr.Add(pixels.Scan0,pixels.Stride*y),row,0,row.Length);
                    for(int x=0;x<iw;x++){
                        int k=x*4;
                        ink[x+iw*y]=row[k]+row[k+1]+row[k+2]<525;
                    }
                }
            }finally{b.UnlockBits(pixels);}
        }
        var strokes=new List<Dash>();var dots=new List<Dash>();
        int[] queue=new int[ink.Length];
        double edge=Math.Max(iw,ih);
        for(int start=0;start<ink.Length;start++){
            if(!ink[start])continue;
            int head=0,end=1;queue[0]=start;ink[start]=false;
            double sx=0,sy=0,xx=0,xy=0,yy=0;
            while(head<end){
                int q=queue[head++],x=q%iw,y=q/iw;
                sx+=x;sy+=y;xx+=x*x;xy+=x*y;yy+=y*y;
                for(int j=Math.Max(0,y-1);j<=Math.Min(ih-1,y+1);j++)
                 for(int i=Math.Max(0,x-1);i<=Math.Min(iw-1,x+1);i++){
                    int p=j*iw+i;
                    if(ink[p]){ink[p]=false;queue[end++]=p;}
                 }
            }
            if(end>=14&&end<=edge*edge*.0023&&arrowInk.Count<192){
                int x0=iw,x1=0,y0=ih,y1=0;
                for(int j=0;j<end;j++){
                    int x=queue[j]%iw,y=queue[j]/iw;
                    x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);
                }
                int span=Math.Max(x1-x0,y1-y0);
                if(span>=edge*.011&&span<=edge*.102&&Math.Min(x1-x0,y1-y0)>=edge*.007)
                    arrowInk.Add(queue.Take(end).ToArray());
            }
            if(end<4||end>edge*edge*.0014)continue;
            sx/=end;sy/=end;xx=xx/end-sx*sx;xy=xy/end-sx*sy;yy=yy/end-sy*sy;
            double delta=Math.Sqrt(Sq(xx-yy)+4*xy*xy);
            if(xx+yy+delta<5*(xx+yy-delta)){
                // A round dot has no direction. Retain only compact, filled spots,
                // locally checking their spacing so ordinary text is not a path.
                double diameter=Math.Sqrt(end*4/Math.PI);
                if(xx+yy+delta<=1.95*(xx+yy-delta)&&8*(xx+yy)<1.55*diameter*diameter&&
                   diameter>=Math.Max(2.5,edge*.0026)&&diameter<edge*.021&&dots.Count<=512)
                    dots.Add(new Dash{X=sx,Y=sy,Length=diameter});
                continue;
            }
            double angle=.5*Math.Atan2(2*xy,xx-yy),u=Math.Cos(angle),v=Math.Sin(angle);
            double length=Math.Sqrt(6*(xx+yy+delta)+1);
            if(length<Math.Max(3,edge*.004)||length>Math.Max(12,edge*.055))continue;
            strokes.Add(new Dash{X=sx,Y=sy,U=u,V=v,Length=length});
            if(strokes.Count>640)return; // Dense hatching is not a route.
        }
        if(dots.Count>=6&&dots.Count<=512)ReadDots(dots,edge);
        // Require similar stroke lengths and mutual agreement on both ends.
        for(int i=0;i<strokes.Count;i++)for(int j=i+1;j<strokes.Count;j++){
            Dash a=strokes[i],b=strokes[j];
            double l=(a.Length+b.Length)*.5,dist=a.Dist(b.X,b.Y);
            if(dist<l*.94||dist>l*3.95||dist>edge*.079||Math.Abs(a.Length-b.Length)>l*.68)continue;
            double dx=(b.X-a.X)/dist,dy=(b.Y-a.Y)/dist;
            double m=a.U*dx+a.V*dy,k=b.U*dx+b.V*dy;
            if(Math.Min(Math.Abs(m),Math.Abs(k))<.36||Math.Abs(m)+Math.Abs(k)<1.26)continue;
            double cost=dist*(3-Math.Abs(m)-Math.Abs(k))+.45*Math.Abs(a.Length-b.Length);
            a.Offer(j,m,cost);b.Offer(i,-k,cost);
        }
        JoinDashes(strokes,4);
        looseEnds.AddRange(strokes.Where(s=>s.Link[0]<0&&s.Link[1]<0));
    }
    void ReadDots(List<Dash> dots,double edge){
        for(int i=0;i<dots.Count;i++){
            var a=dots[i];double best=edge*.067;
            for(int j=0;j<dots.Count;j++){
                if(i==j)continue;
                var b=dots[j];double d=a.Dist(b.X,b.Y);
                if(d>=best||d<1.33*a.Length||d>7.5*a.Length||Math.Abs(b.Length-a.Length)>.39*a.Length)continue;
                best=d;a.Link[0]=j;
            }
            if(a.Link[0]<0)continue;
            var first=dots[a.Link[0]];
            double dx=(first.X-a.X)/best,dy=(first.Y-a.Y)/best;
            int across=0;
            for(int j=0;j<dots.Count;j++){
                if(j==i||j==a.Link[0])continue;
                var b=dots[j];double d=a.Dist(b.X,b.Y);
                if(d>best*1.55||Math.Abs(b.Length-a.Length)>.39*a.Length)continue;
                double agree=((a.X-b.X)*dx+(a.Y-b.Y)*dy)/d;
                if(d<best*1.14&&Math.Abs(agree)<.36)across++;
                if(agree>.52)a.Offer(j,1,d*(2-agree));
            }
            // Skip regular grids and dense halftone texture.
            if(across>0)a.Link[0]=a.Link[1]=-1;
        }
        foreach(var a in dots)a.Length=0;
        JoinDashes(dots,6);
    }
    void JoinDashes(List<Dash> strokes,int minimum){
        for(int i=0;i<strokes.Count;i++)for(int j=0;j<2;j++){
            int q=strokes[i].Link[j];
            if(q>=0&&!strokes[q].Link.Contains(i))strokes[i].Link[j]=-1;
        }
        var seen=new bool[strokes.Count];
        for(int i=0;i<strokes.Count;i++){
            if(seen[i]||!strokes[i].Link.Contains(-1))continue;
            var line=new List<Dash>();int prev=-1,current=i;
            while(current!=-1&&!seen[current]){
                seen[current]=true;Dash d=strokes[current];line.Add(d);
                int next=d.Link[0]==prev?d.Link[1]:d.Link[0];
                prev=current;current=next;
            }
            if(line.Count>=minimum)chains.Add(line);
        }
    }
    double[][] FollowDashes(int from,int to){
        double x=(from%w)*(iw-1.0)/(w-1),y=(from/w)*(ih-1.0)/(h-1);
        double u=(to%w)*(iw-1.0)/(w-1),v=(to/w)*(ih-1.0)/(h-1);
        double edge=Math.Max(iw,ih),span=Math.Sqrt(Sq(x-u)+Sq(y-v));
        double best=double.MaxValue;
        List<Dash> path=null;
        foreach(var line in chains){
            int a=0,b=0;
            for(int i=1;i<line.Count;i++){
                if(line[i].Dist(x,y)<line[a].Dist(x,y))a=i;
                if(line[i].Dist(u,v)<line[b].Dist(u,v))b=i;
            }
            if(Math.Abs(a-b)<3)continue;
            double da=line[a].Dist(x,y),db=line[b].Dist(u,v);
            if(Math.Max(da,db)>Math.Min(edge*.085,span*.32)||da+db>=best)continue;
            path=line.GetRange(Math.Min(a,b),Math.Abs(a-b)+1);
            if(b<a)path.Reverse();
            best=da+db;
        }
        if(path==null)return null;
        var pts=new List<double[]>{new[]{x,y}};
        foreach(var d in path){
            if(d.Length==0){pts.Add(new[]{d.X,d.Y});continue;}
            var prior=pts.Last();
            double along=(d.X-prior[0])*d.U+(d.Y-prior[1])*d.V;
            if(d==path[0]&&d.Dist(prior[0],prior[1])<=d.Length*.42)
                along=(path[1].X-d.X)*d.U+(path[1].Y-d.Y)*d.V;
            double half=d.Length*.42*(along<0?-1:1);
            if(d.Dist(prior[0],prior[1])>Math.Abs(half))
               pts.Add(new[]{d.X-half*d.U,d.Y-half*d.V});
            pts.Add(new[]{d.X,d.Y});
            if(d!=path.Last()||d.Dist(u,v)>Math.Abs(half))pts.Add(new[]{d.X+half*d.U,d.Y+half*d.V});
        }
        pts.Add(new[]{u,v});
        // Finish at the arrow tip if there is room for the last stroke.
        var endDash=path.Last();
        if(endDash.Tip!=null&&endDash.Dist(u,v)<edge*.009){
            var extra=new List<double[]>();
            var tail=endDash.Tail;
            if(tail!=null)extra.Add(new[]{tail.X,tail.Y});
            extra.Add(endDash.Tip);
            bool safe=true;
            double ex=u,ey=v;
            foreach(var pt in extra){
                for(int j=0;j<=60;j++){
                    double t=j/60.0;
                    if(!Allowed((ex+t*(pt[0]-ex))*100/(iw-1),(ey+t*(pt[1]-ey))*100/(ih-1))){safe=false;break;}
                }
                if(!safe)break;
                ex=pt[0];ey=pt[1];
            }
            if(safe){
                pts.AddRange(extra);
                if(tail!=null)path.Add(tail); // local route only, after the entire extension is clear
            }
        }
        var route=Reduce(pts,Math.Max(.65,edge*.0013),110)
            .Select(p=>new[]{Math.Round(100*Math.Max(0,Math.Min(1,p[0]/(iw-1))),3),Math.Round(100*Math.Max(0,Math.Min(1,p[1]/(ih-1))),3)}).ToArray();
        // Never connect a dotted line through a blocked building or an unbridged water body.
        for(int i=1;i<route.Length;i++){
            var a=route[i-1];var b=route[i];
            int nstep=1+(int)(Math.Max(Math.Abs(b[0]-a[0])*w,Math.Abs(b[1]-a[1])*h)/40);
            for(int j=0;j<=nstep;j++){
                double t=(double)j/nstep;
                Require(Allowed(a[0]*(1-t)+b[0]*t,a[1]*(1-t)+b[1]*t),"Dashed path crosses a blocked cell. Check footprints and bridge extents.");
            }
        }
        LastDashes=path.Count;
        return route;
    }
 }
}
