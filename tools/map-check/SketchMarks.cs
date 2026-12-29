// Screen graphic marks on coloured plan sheets, before anonymous extrusion.
// Named sites and explicit outlines still take precedence.
using System;
using System.Collections.Generic;
using System.Linq;
partial class Admission {
 sealed partial class QuickPlan {
    readonly HashSet<Contour> inkMarks=new HashSet<Contour>();
    bool InkPage(string[][] ops){
        // Height labels are still ink on a mixed sheet. A level constraint
        // changes relief, not the eligibility of graphic / text filtering.
        if(boardMode!=null&&boardMode!="地形")return !ops.Any(a=>In(a[0],"同类","分块"));
        return !ops.Any(a=>In(a[0],"线高","点高","等高距","同类","分块"));
    }
    static bool NearGraphic(Contour c,byte[] hue,byte[] grey,int w,int h){
        int l=Math.Max(0,(int)Math.Round(c.left*w*.01)),t=Math.Max(0,(int)Math.Round(c.top*h*.01));
        int r=Math.Min(w,(int)Math.Round(c.right*w*.01)),b=Math.Min(h,(int)Math.Round(c.bottom*h*.01));
        int dx=r-l,dy=b-t,small=Math.Min(dx,dy),large=Math.Max(dx,dy);
        if(small<3||small>Math.Min(w,h)*.15||dx*dy>w*h*.048)return false;
        bool edge=l<.04*w||w-r<.04*w||t<.05*h||h-b<.05*h;
        int paper=0,ink=0,runs=0,many=0,holes=0,solid=0,rows=0;
        int[] tones=new int[9],widths=new int[dy];
        for(int y=t;y<b;y++){
            int dark=0,spans=0,gaps=0,contrast=0,prev=0;
            for(int x=l;x<r;x++){
                int j=y*w+x,v=grey[j];tones[hue[j]]++;
                if(v>228&&hue[j]==0)paper++;
                if(hue[j]!=0||v<177){
                    if(x==l||prev==0)spans++;
                    if(prev==0&&dark>0)gaps++;
                    dark++;prev=1;
                }else prev=0;
                if(x>=l+2&&Math.Abs(v-grey[j-2])>58)contrast++;
            }
            widths[y-t]=dark;ink+=dark;
            if(dark>dx*.88)solid++;
            if(dark>1)rows++;
            runs+=spans;
            if(gaps>0)holes++;
            if(contrast>=Math.Max(7,dx*.15))many++;
        }
        int area=dx*dy;
        double density=ink/(double)area,rect=RoofArea(c.ring)/BriefSize(c);
        // Broad high-frequency lettering in the band, not just an edge location.
        if(dx>1.45*dy&&many>=Math.Max(2,dy*.16)&&runs>rows*1.38&&paper>area*.015)return true;
        if(edge&&dx>3.3*dy&&rect>.87&&many>=Math.Max(3,dy*.24)&&many<dy*.79)return true;
        if(many>dy*.48&&density<.77&&runs>rows*2.1)return true;
        // Small print: separate strokes through much of the height, with
        // gaps that are absent from a uniformly shaded small roof.
        if(large<Math.Min(w,h)*.14&&density<.69&&paper>area*.26&&
           holes>.3*dy&&runs>rows*1.38&&solid<.24*dy&&
           (tones.Skip(1).Max()>.45*ink||many>.24*dy&&holes>.75*dy&&large<Math.Min(w,h)*.09))return true;
        // A badge has a strongly contrasting motif in its centre or a
        // saturated enclosing halo. Don't erase plain circular structures.
        if(large<=Math.Min(w,h)*.105&&small>=large*.72&&rect<.92){
            int halo=0,hit=0,same=0,white=0,core=0;
            int tint=Array.IndexOf(tones,tones.Skip(1).Max(),1);
            for(int y=Math.Max(0,t-small/2);y<Math.Min(h,b+small/2);y++)
                for(int x=Math.Max(0,l-small/2);x<Math.Min(w,r+small/2);x++){
                    double d=Sq((x+.5-(r+l)*.5)/dx)+Sq((y+.5-(b+t)*.5)/dy);
                    int j=y*w+x;
                    if(d>.34&&d<.55){halo++;if(hue[j]!=0&&hue[j]!=tint)hit++;}
                    if(d<.112){core++;if(grey[j]>218&&hue[j]==0)white++;}
                    if(d>=.14&&d<.21&&hue[j]==tint)same++;
                }
            if(edge&&hit>halo*.74&&tones[tint]>area*.56)return true;
            if(white>core*.14&&same>area*.155&&tones[tint]>area*.48)return true;
        }
        // A triangular direction marker narrows to a point. An arrow on a
        // road also has a narrow shaft and a much wider head.
        if(large>small*1.55&&large<=Math.Max(w,h)*.15&&rect<.78&&tones.Skip(1).Max()>.7*ink){
            if(dy>dx&&edge&&widths.Take(dy/3).Average()<dx*.32&&widths.Skip(dy/2).Max()>dx*.7)return true;
            if(dx>dy&&solid<dy*.62&&widths.Max()>.85*dx&&widths.Count(a=>a>0&&a<dx*.33)>dy*.25){
                int road=0;
                for(int x=l;x<r;x++)foreach(int y in new[]{t-1,b})
                    if(y>=0&&y<h&&hue[y*w+x]==0&&grey[y*w+x]<232)road++;
                if(road>dx*1.6)return true;
            }
        }
        return false;
    }
    // A green rectangle alone is not a pitch. Look for a centre mark,
    // paired end boxes and green shoulders, along either axis of the page.
    Contour FindPitch(byte[] col,byte[] grey,int w,int h,int l,int t,int dx,int dy){
        bool horizontal=dx>dy;
        int m=Math.Min(dx,dy),n=Math.Max(dx,dy);
        if(m<24||n>m*2.5||n<m*1.06)return null;
        int start=t*w+l,along=horizontal?1:w,across=horizontal?w:1;
        int[] spans=new int[m];
        for(int x=0;x<m;x++)for(int y=0;y<n;y++)if(col[start+x*across+y*along]==4)spans[x]++;
        int lo=0,hi=m;
        // A thin adjoining path or hedge can extend one side of the component.
        for(int x=0;x<m;x++){
            if(spans[x]>.38*n)continue;
            if(x<m*.21)lo=x+1;
            if(x>m*.79){hi=x;break;}
        }
        if(hi-lo<20||n>2.55*(hi-lo))return null;
        int[] green=new int[3],count=new int[3];int central=0;
        int[] centreLine=new int[n];
        for(int y=0;y<n;y++)for(int x=lo;x<hi;x++){
            double u=Math.Abs((x+.5-lo)/(hi-lo)-.5),v=(y+.5)/n;
            if(u<.13&&col[start+x*across+y*along]!=4)centreLine[y]++;
            bool end=v<.085||v>.915;
            int band=end?(u>.31&&u<.45?0:-1):
                u<.071&&Math.Abs(v-.5)<.048?1:(v>.18&&v<.82&&u>.15&&u<.43?2:-1);
            if(band<0)continue;
            int p=start+x*across+y*along;
            count[band]++;
            if(col[p]==4)green[band]++;
            if(band==1&&(col[p]==1||col[p]==8||grey[p]<104))central++;
        }
        // Pencil borders can continue beyond the goal. Test a short run
        // of rows at each end instead of requiring a perfectly flush line.
        for(int side=0;side<2;side++){
            int run=0,peak=0;
            for(int j=0;j<n*.15;j++){
                run=centreLine[side==0?j:n-1-j]>(hi-lo)*.175?run+1:0;
                peak=Math.Max(run,peak);
            }
            if(peak<Math.Max(2,n*.042))return null;
        }
        if(green[0]<.58*count[0]||green[2]<.76*count[2]||central<.21*count[1])return null;
        var site=new Contour{left=100.0*(l+(horizontal?0:lo))/w,top=100.0*(t+(horizontal?lo:0))/h,
            right=100.0*(l+(horizontal?n:hi))/w,bottom=100.0*(t+(horizontal?hi:n))/h};
        site.ring=BriefRing(site,0,0);return site;
    }
    // Require red on both sides and two substantial end caps. Isolated
    // pencil lines or one adjacent red roof are not a running track.
    void TrackBorder(Contour field,byte[] col,int w,int h,bool wide){
        if(paintedAreas.Count>37)return;
        int l=(int)Math.Round(field.left*w*.01),t=(int)Math.Round(field.top*h*.01);
        int r=(int)Math.Round(field.right*w*.01),b=(int)Math.Round(field.bottom*h*.01);
        int n=wide?r-l:b-t,m=wide?b-t:r-l;
        int[] pads=new int[4];
        for(int side=0;side<4;side++){
            int sign=side%2==0?-1:1;
            bool cap=side<2;
            int reach=0,missing=0;
            for(int j=0;j<m*(cap?.64:.15);j++){
                int red=0;
                for(int k=-5;k<=5;k++){
                    int u=cap?(sign<0?-j-1:n+j):n/2+k*n/20;
                    int v=cap?m/2+k*m/20:(sign<0?-j-1:m+j);
                    int x=l+(wide?u:v),y=t+(wide?v:u);
                    if(x>=0&&x<w&&y>=0&&y<h&&col[y*w+x]==1)red++;
                }
                if(red>=6){reach=j+1;missing=0;}
                else if(++missing>Math.Max(2,m/24))break;
            }
            if(reach<(cap?.22:.028)*m)return;
            pads[side]=reach;
        }
        if(Math.Abs(pads[0]-pads[1])>.2*m)return;
        var c=new Contour{left=100.0*(l-pads[wide?0:2])/w,right=100.0*(r+pads[wide?1:3])/w,
            top=100.0*(t-pads[wide?2:0])/h,bottom=100.0*(b+pads[wide?3:1])/h};
        paintedAreas.Add(new object[]{"#B8614A",BriefRing(c,0,6)});
        paintedAreas.Add(new object[]{"#F5DAB6",BriefRing(c,.092,6)});
        paintedAreas.Add(new object[]{"#B8614A",BriefRing(c,.111,6)});
        pigmentInfo["trackDetected"]=true;
    }
    void AddPitch(Contour c,string[][] ops,byte[] col,int w,int h){
        if(paintedAreas.Count>40)return;
        foreach(var q in ops){
            if(!BriefRow(q[0])||In(q[0],"路经","路迹"))continue;
            int i=q.Length%2==1?1:2;
            if(q.Length-i<4)continue;
            double x0=100,y0=100,x1=0,y1=0;
            for(;i+1<q.Length;i+=2){
                double sx=X(q,i),sy=X(q,i+1);
                x0=Math.Min(x0,sx);x1=Math.Max(x1,sx);y0=Math.Min(y0,sy);y1=Math.Max(y1,sy);
            }
            if(BriefOverlap(c,new Contour{left=x0,top=y0,right=x1,bottom=y1})>.27*BriefSize(c))return;
        }
        foreach(var s in shapes)if(!s.used&&!s.crossed&&BriefSize(s)<.32*BriefSize(c)&&InsideFill(s,c)>.85)inkMarks.Add(s);
        // Keep inferred fields unlabelled. A user-provided label wins.
        bool wide=(c.right-c.left)*W>(c.bottom-c.top)*H;
        TrackBorder(c,col,w,h,wide);
        double x=c.X,y=c.Y,rx=(c.right-c.left)*.5,ry=(c.bottom-c.top)*.5;
        const string line="#F0F3D6",grass="#79A968";
        paintedAreas.Add(new object[]{line,c.ring});
        paintedAreas.Add(new object[]{grass,BriefRing(c,.038,0)});
        var mid=new Contour{left=x-rx*(wide?.012:.98),right=x+rx*(wide?.012:.98),top=y-ry*(wide?.98:.012),bottom=y+ry*(wide?.98:.012)};
        paintedAreas.Add(new object[]{line,BriefRing(mid,0,0)});
        double rad=Math.Min(rx*W,ry*H)*.22;
        var circle=new Contour{left=x-rad/W,right=x+rad/W,top=y-rad/H,bottom=y+rad/H};
        paintedAreas.Add(new object[]{line,BriefRing(circle,0,5)});
        paintedAreas.Add(new object[]{grass,BriefRing(circle,.17,5)});
        for(int side=-1;side<=1;side+=2){
            double cx=x+(wide?side*rx*.854:0),cy=y+(wide?0:side*ry*.854);
            double a=rx*(wide?.12:.45),b=ry*(wide?.45:.12);
            paintedAreas.Add(new object[]{line,BriefRing(new Contour{left=cx-a,right=cx+a,top=cy-b,bottom=cy+b},0,0)});
        }
        pigmentInfo["pitches"]=++inferredPitches;
    }
    int inferredPitches;
    // A raised piece of a multicolour stripe can look like a small roof when
    // each pigment is considered in isolation. Trace the *whole* paint group
    // at the same working resolution. Reuse the finished colour pass buffers.
    void MarkRibbonParts(byte[] col,int w,int h,string[] types,bool[] used,int[] queue,int[] step,byte[] mask){
        Array.Clear(used,0,used.Length);
        Array.Clear(mask,0,mask.Length);
        int accepted=0;
        // The outer two rows/columns of the voted colour grid are zero.
        for(int i=0;i<col.Length;i++){
            if(col[i]==0||used[i])continue;
            int l=w,r=0,t=h,b=0,n=1;
            queue[0]=i;used[i]=true;
            for(int j=0;j<n;j++){
                int k=queue[j],x=k%w,y=k/w;
                l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                foreach(int off in step)if(!used[k+off]&&col[k+off]!=0){
                    used[k+off]=true;queue[n++]=k+off;
                }
            }
            bool wide=r-l>=b-t;
            int span=wide?r-l+1:b-t+1;
            if(n<col.Length*.004||span<(wide?w:h)*.25)continue;
            var lo=Enumerable.Repeat(col.Length,span).ToArray();
            var hi=new int[span];
            for(int j=0;j<n;j++){
                int k=queue[j],u=wide?k%w-l:k/w-t,v=wide?k/w:k%w;
                lo[u]=Math.Min(lo[u],v);hi[u]=Math.Max(hi[u],v);
            }
            int thick=Enumerable.Range(0,span).Select(u=>hi[u]-lo[u]+1).OrderBy(x=>x).ElementAt(span/2);
            if(thick<8||span<4.5*thick)continue;
            int consistent=0,striped=0,framed=0,extended=0;
            for(int u=0;u<span;u++){
                int width=hi[u]-lo[u]+1;
                if(width>thick*2)extended++;
                if(width<thick*.66||width>thick*1.5)continue;
                consistent++;
                int jump=wide?w:1,start=wide?u+l+lo[u]*w:(u+t)*w+lo[u];
                int inset=(int)Math.Round((width-1)*.07);
                byte e=col[start+inset*jump],m=col[start+(width/2)*jump],f=col[start+(width-1-inset)*jump];
                if(e==0||m==0||f==0)continue;
                if(e!=m||f!=m)striped++;
                if(e==f&&e!=m)framed++;
            }
            // Require repeated colour changes across the short axis. A single
            // solid wing or a pair of parallel narrow roofs is insufficient.
            if(consistent<span*.68||striped<span*.42||
               (framed<span*.32&&(extended<span*.06||striped<consistent*.70)))continue;
            for(int j=0;j<n;j++)mask[queue[j]]=1;
            foreach(var c in shapes){
                byte tint;
                if(c.used||c.crossed||inkMarks.Contains(c)||InkRole(c)!=0||
                    stains.TryGetValue(c,out tint)&&tint<types.Length&&types[tint]=="楼")continue;
                double dx=(c.right-c.left)*w*.01,dy=(c.bottom-c.top)*h*.01;
                // Preserve long roofs and corridors. Short, ragged slivers
                // within a confirmed stripe can also have a long bounding box.
                double aspect=Math.Max(dx,dy)/Math.Max(.001,Math.Min(dx,dy));
                if((wide?dx:dy)>.5*span||aspect>=5||
                    (aspect>3.4&&(c.ring==null||RoofArea(c.ring)>=.65*BriefSize(c))))continue;
                int hits=0,samples=0;
                for(int y=0;y<7;y++)for(int x=0;x<7;x++){
                    double a=c.left+(x+.5)*(c.right-c.left)/7,d=c.top+(y+.5)*(c.bottom-c.top)/7;
                    if(!c.Encloses(a,d))continue;
                    int ix=(int)(a*w*.01),iy=(int)(d*h*.01);
                    samples++;
                    if(ix>=l&&ix<=r&&iy>=t&&iy<=b&&mask[ix+iy*w]!=0)hits++;
                }
                if(samples>=6&&hits>=samples*.75){inkMarks.Add(c);accepted++;}
            }
            for(int j=0;j<n;j++)mask[queue[j]]=0;
        }
        if(accepted>0){
            pigmentInfo["ribbonParts"]=accepted;
            pigmentInfo["graphicMarks"]=inkMarks.Count;
        }
    }
    void ReadGraphics(byte[] hue,byte[] grey,int w,int h,string[] types,string[][] ops){
        if(oblique||!InkPage(ops))return;
        foreach(var s in shapes){
            byte tint;
            if(s.used||s.crossed||stains.TryGetValue(s,out tint)&&tint<types.Length&&types[tint]=="楼")continue;
            if(NearGraphic(s,hue,grey,w,h))inkMarks.Add(s);
        }
        pigmentInfo["graphicMarks"]=inkMarks.Count;
    }
 }
}
