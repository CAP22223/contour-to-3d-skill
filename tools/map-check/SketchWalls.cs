// Regularise only inferred buildings on flat coloured plans. The local basis
// follows the long pencil edges, not the orientation of the page.
using System;
using System.Collections.Generic;
using System.Linq;
partial class Admission {
 sealed partial class QuickPlan {
    struct FaceLine {
        public int axis;
        public double pos,weight;
    }
    static bool GridWalls(double[][] ring){
        for(int i=0;i<ring.Length;i++){
            var p=ring[i];var q=ring[(i+1)%ring.Length];
            if(p[0]!=q[0]&&p[1]!=q[1])return false;
        }
        return true;
    }
    static void Coalesce(List<FaceLine> face){
        for(int i=face.Count-1;i>=0&&face.Count>1;i--){
            int j=(i+1)%face.Count;
            var x=face[i];var y=face[j];
            if(x.axis!=y.axis)continue;
            x.pos=(x.pos*x.weight+y.pos*y.weight)/(x.weight+y.weight);
            x.weight+=y.weight;face[j]=x;face.RemoveAt(i);
        }
    }
    // Vote with exposed edges only. Faint seams and interior hatching have
    // much less influence on a wall direction than the outer silhouette.
    static double WallDirection(bool[] mask,int w,int h){
        if(Math.Min(w,h)<12)return 0;
        int stride=w+2,n=0;
        var x=new int[2*(w+h)];var y=new int[x.Length];
        for(int k=0;k<2;k++)for(int i=1;i<=(k==0?h:w);i++){
            int a=1,b=k==0?w:h,d=k==0?1:stride,t=k==0?i*stride:i;
            while(a<=b&&!mask[t+d*a])a++;
            while(b>=a&&!mask[t+d*b])b--;
            if(a>=b)continue;
            x[n]=k==0?a:i;y[n++]=k==0?i:a;
            x[n]=k==0?b:i;y[n++]=k==0?i:b;
        }
        int m=w+h+4;
        var bins=new double[4*m];
        double peak=0,angle=0,coarse=0,baseScore=0;
        for(int j=0;j<54;j++){
            if(j==45)coarse=angle;
            double deg=j<45?2*(j<=22?j:j-45):coarse+(j-49)*.25;
            double rad=deg*Math.PI/180,c=Math.Cos(rad),s=Math.Sin(rad);
            Array.Clear(bins,0,bins.Length);
            for(int i=0;i<n;i++){
                double u=m+c*x[i]+s*y[i],v=3*m+c*y[i]-s*x[i];
                int p=(int)u,q=(int)v;
                bins[p]+=p+1-u;bins[p+1]+=u-p;
                bins[q]+=q+1-v;bins[q+1]+=v-q;
            }
            double sum=0;
            for(int i=1;i<bins.Length-1;i++)sum+=bins[i]*(bins[i]+bins[i+1]);
            if(j==0)baseScore=sum;
            if(sum>peak){angle=deg;peak=sum;}
        }
        return peak<baseScore*1.07||Math.Abs(angle)<2?0:angle*Math.PI/180;
    }
    Contour Plumb(Contour c,double? direction=null){
        var pts=c.ring;
        int n=pts.Length;
        if(n<4||n>24||c.crossed||c.used)return c;
        double xx=0,yy=0,total=0,span=0,r=H/W;
        bool aligned=true;
        for(int i=0;i<n;i++){
            var p=pts[i];var q=pts[(i+1)%n];
            double x=p[0]-q[0],y=(p[1]-q[1])*r,s=x*x+y*y;
            if(s<.000001)return c;
            if(Math.Min(Math.Abs(x),Math.Abs(y))>.006)aligned=false;
            double a=x*x-y*y,b=2*x*y;
            xx+=(a*a-b*b)/s;yy+=2*a*b/s;total+=s;
            span=Math.Max(span,Math.Sqrt(s));
        }
        if(aligned||Math.Sqrt(xx*xx+yy*yy)<total*.39||span<.7)return c;
        double angle=direction??(Math.Atan2(yy,xx)*.25);
        if(!direction.HasValue&&Math.Abs(angle)<.086)angle=0;
        double cos=Math.Cos(angle),sin=Math.Sin(angle);
        var xy=pts.Select(p=>new[]{p[0]*cos+p[1]*r*sin,p[1]*r*cos-p[0]*sin}).ToArray();
        double w=xy.Max(p=>p[0])-xy.Min(p=>p[0]),h=xy.Max(p=>p[1])-xy.Min(p=>p[1]);
        double tol=Math.Min(Math.Min(w,h)*.135,Math.Max(.37,Math.Max(w,h)*.053));
        var lines=new List<FaceLine>();
        for(int i=0;i<n;i++){
            var p=xy[i];var q=xy[(i+1)%n];
            double dx=Math.Abs(q[0]-p[0]),dy=Math.Abs(q[1]-p[1]);
            int k=dx>dy?1:0;
            double length=Math.Max(dx,dy);
            // Short diagonals are usually a pencilled or rounded corner.
            if(length<tol||Math.Min(dx,dy)>length*.44&&length<tol*2.8)continue;
            lines.Add(new FaceLine{axis=k,pos=(p[k]+q[k])*.5,weight=length*length});
        }
        Coalesce(lines);
        for(int pass=0;pass<8&&lines.Count>4;pass++){
            int remove=-1;double shortest=tol;
            for(int i=0;i<lines.Count;i++){
                double size=Math.Abs(lines[(i+lines.Count-1)%lines.Count].pos-lines[(i+1)%lines.Count].pos);
                if(size<shortest){shortest=size;remove=i;}
            }
            if(remove<0)break;
            lines.RemoveAt(remove);Coalesce(lines);
        }
        if(lines.Count<4||lines.Count>16||lines.Count%2==1)return c;
        var ring=new double[lines.Count][];
        for(int i=0;i<lines.Count;i++){
            var p=lines[i];var q=lines[(i+1)%lines.Count];
            double x=p.axis==0?p.pos:q.pos,y=p.axis==0?q.pos:p.pos;
            ring[i]=new[]{R(x*cos-y*sin),R((x*sin+y*cos)/r)};
            if(ring[i].Any(z=>z<0||z>100))return c;
        }
        var packed=ring.SelectMany(p=>p.Select(v=>(int)Math.Round(v*655.35))).ToArray();
        if(Crossings(packed,packed)||Math.Abs(Twice(packed))<320)return c;
        double area=RoofArea(ring),old=RoofArea(pts);
        if(area<old*.86||area>old*1.16)return c;
        var clean=new Contour{ring=ring,left=ring.Min(p=>p[0]),right=ring.Max(p=>p[0]),top=ring.Min(p=>p[1]),bottom=ring.Max(p=>p[1])};
        if(InsideFill(c,clean)<.84||InsideFill(clean,c)<.84)return c;
        c.left=clean.left;c.top=clean.top;c.right=clean.right;c.bottom=clean.bottom;c.ring=ring;
        return c;
    }
 }
}
