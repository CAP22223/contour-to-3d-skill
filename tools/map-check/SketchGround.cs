using System;
using System.Collections.Generic;
using System.Linq;
partial class Admission {
 sealed partial class QuickPlan {
    readonly List<Contour> openPlots=new List<Contour>();
    readonly Dictionary<Contour,double[][]> innerYards=new Dictionary<Contour,double[][]>();

    // Explicit vertices are stronger evidence than an estimated rectangle.
    // Handle both anonymous and labelled footprints; ApplyBrief still owns
    // validation of coordinates, self-intersections and validity of the ring.
    bool RoofHintAt(Contour a,string[][] ops,bool outlinesOnly){
        foreach(var p in ops){
            if(p[0]!="楼框")continue;
            int start=p.Length%2==1?1:2,n=(p.Length-start)/2;
            if(n==2&&!outlinesOnly){
                if(a.Encloses((X(p,start)+X(p,start+2))*.5,(X(p,start+1)+X(p,start+3))*.5))return true;
            }else if(n>=4&&n<=12){
                var outline=new Contour{ring=Enumerable.Range(0,n).Select(j=>new[]{X(p,start+2*j),X(p,start+2*j+1)}).ToArray()};
                if(outline.Encloses(a.X,a.Y)||outline.ring.Count(q=>a.Encloses(q[0],q[1]))*2>n)return true;
            }
        }
        return false;
    }

    // Scan from the outside, following small steps in a hand drawn wall.
    // A building has a sustained dark edge, not just uniform body paint.
    static int WallSides(byte[] col,byte[] grey,byte tone,int w,int l,int t,int dx,int dy,int dark){
        int sides=0;
        for(int side=0;side<4;side++){
            int len=side<2?dy:dx,d=side<2?dx:dy,jump=side<2?1:w;
            int start=t*w+l+((side&1)==0?0:(d-1)*jump);
            if((side&1)!=0)jump=-jump;
            int n=0;
            for(int k=0;k<len;k++){
                int i=start+k*(side<2?w:1),u=0;
                while(u<d/4&&col[i]!=tone){i+=jump;u++;}
                if(col[i]!=tone)continue;
                for(int j=-3;j<=3;j++){
                    int a=i+j*jump;
                    if(a>=0&&a<grey.Length&&(side>=2||a/w==i/w)&&grey[a]<dark){n++;break;}
                }
            }
            if(n>len*.63)sides++;
        }
        return sides;
    }

    // Only open an enclosed, largely rectilinear void containing ground
    // pigment. An ordinary light roof, skylight or lettering is not a yard.
    static double[][] YardGap(byte[] col,byte roof,int w,int l,int t,int r,int b,int[] q,int[] step,byte[] seen){
        int dx=r-l,dy=b-t;
        for(int y=t;y<b;y++)Array.Clear(seen,y*w+l,dx);
        for(int y=t+1;y<b-1;y++)for(int x=l+1;x<r-1;x++){
            int i=y*w+x;
            if(seen[i]!=0||col[i]!=4)continue;
            seen[i]=1;q[0]=i;
            int n=1,x0=x,x1=x,y0=y,y1=y,plants=0;
            bool open=false;
            for(int j=0;j<n;j++){
                int u=q[j],a=u%w,v=u/w;
                if(a<=l||a>=r-1||v<=t||v>=b-1){open=true;continue;}
                x0=Math.Min(x0,a);x1=Math.Max(x1,a);
                y0=Math.Min(y0,v);y1=Math.Max(y1,v);
                if(col[u]==4)plants++;
                foreach(int off in step){
                    int z=u+off;
                    if(col[z]==roof||seen[z]!=0)continue;
                    seen[z]=1;q[n++]=z;
                }
            }
            int width=x1+1-x0,height=y1+1-y0;
            if(open||plants<n*.25||n<dx*dy*.06||n<width*height*.88||
                width<dx*.18||height<dy*.18||x0-l<3||r-x1<4||y0-t<3||b-y1<4)continue;
            double left=R(x0*100.0/w),right=R((x1+1)*100.0/w);
            double top=R(y0*100.0*w/col.Length),bottom=R((y1+1)*100.0*w/col.Length);
            return new[]{new[]{left,top},new[]{left,bottom},new[]{right,bottom},new[]{right,top}};
        }
        return null;
    }

    // Distinguish a textured extension of a lawn from an adjacent solid
    // roof. Require agreement of adjacency, interior ink and boundary.
    static bool JoinedGarden(byte[] col,byte[] hue,byte[] grey,byte v,int w,int h,int l,int t,int r,int b){
        int dx=r-l,dy=b-t,reach=Math.Max(3,Math.Min(dx,dy)/8);
        bool shared=false;
        for(int s=0;s<4&&!shared;s++){
            int n=0,len=s<2?dy:dx;
            for(int k=0;k<len;k++){
                int a=s==0?l-reach:s==1?r+reach:l+k;
                int y=s==2?t-reach:s==3?b+reach:t+k;
                if(a>=0&&a<w&&y>=0&&y<h&&col[y*w+a]==4)n++;
            }
            shared=n>=len*.4;
        }
        if(!shared)return false;
        int light=0,pixels=0;
        for(int y=t+reach;y<b-reach;y++)for(int x=l+reach;x<r-reach;x++){
            light+=grey[y*w+x];pixels++;
        }
        if(pixels==0)return false;
        int avg=light/pixels,contrast=0,bins=0;
        for(int y=t+reach;y<b-reach;y++)for(int x=l+reach;x<r-reach;x++){
            int i=y*w+x;
            if(hue[i]==0||hue[i]==v||grey[i]>=avg*.76)continue;
            contrast++;bins|=1<<((x-l)*2/dx+2*((y-t)*2/dy));
        }
        return contrast>pixels*.025&&contrast<pixels*.30&&bins==15&&
            WallSides(col,grey,v,w,l,t,dx,dy,(int)(avg*.57))<2;
    }

    void ReadGroundGaps(byte[] col,byte[] hue,byte[] grey,int w,int h,string[] types,int[] q,int[] step,byte[] seen,string[][] ops){
        if(types[4]!=null&&types[4]!="绿地"&&types[4]!="树")return;
        int budget=col.Length*3;
        int[] count=new int[9];
        foreach(var c in shapes){
            if(c.used||c.crossed||inkMarks.Contains(c)||c.ring==null||BriefSize(c)<32||
                RoofArea(c.ring)<.9*BriefSize(c))continue;
            int l=Math.Max(0,(int)Math.Round(c.left*w*.01)),r=Math.Min(w,(int)Math.Round(c.right*w*.01));
            int t=Math.Max(0,(int)Math.Round(c.top*h*.01)),b=Math.Min(h,(int)Math.Round(c.bottom*h*.01));
            int dx=r-l,dy=b-t,pixels=dx*dy;
            if(Math.Min(dx,dy)<14||Math.Max(dx,dy)>Math.Min(dx,dy)*3||pixels>budget)continue;
            budget-=pixels;
            Array.Clear(count,0,count.Length);
            for(int y=t;y<b;y++)for(int x=l;x<r;x++)count[col[y*w+x]]++;
            byte v=1;
            for(byte j=2;j<count.Length;j++)if(count[j]>count[v])v=j;
            if(v==4||count[v]<pixels*.40||types[v]!=null&&types[v]!="楼")continue;
            if(count[4]>pixels*.025){
                var hole=YardGap(col,v,w,l,t,r,b,q,step,seen);
                if(hole!=null&&hole.All(p=>c.Encloses(p[0],p[1]))){
                    innerYards[c]=hole;
                    continue;
                }
            }
            if(types[v]==null&&fillSites.Contains(c)&&InkRole(c)==0&&count[v]>pixels*.78&&
               JoinedGarden(col,hue,grey,v,w,h,l,t,r,b)&&!RoofHintAt(c,ops,true))openPlots.Add(c);
        }
        if(openPlots.Count==0)return;
        foreach(var a in openPlots){
            shapes.Remove(a);fillSites.Remove(a);
            if(paintedAreas.Count<48)paintedAreas.Add(new object[]{"#B6C59E",a.ring});
        }
        pigmentInfo["uncertainGround"]=openPlots.Count;
        notes.Add(openPlots.Count+" 处紧邻绿地的色块边界不清，保留为地面，请核对用途。");
    }
 }
}
