// Scan at bounded resolution. Keep paper strokes as evidence only: closed outlines
// are geometry candidates, not guessed building types or surveyed elevations.
using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    sealed class Contour {
        public double[][] ring;
        public double left,right,top,bottom,area,localArea;
        public bool crossed,used;
        public double X {get{return (left+right)/2;}}
        public double Y {get{return (top+bottom)/2;}}
        public bool Near(double x,double y,double pad){
            return x>=left-pad&&x<=right+pad&&y>=top-pad&&y<=bottom+pad;
        }
        public bool Encloses(double x,double y){
            bool inside=false;
            for(int i=0,j=ring.Length-1;i<ring.Length;j=i++){
                var a=ring[i];var b=ring[j];
                if((a[1]>y)!=(b[1]>y)&&x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1])+a[0])inside=!inside;
            }
            return inside;
        }
    }
    // Integral-image box sums for a luminance estimate and small gap repair.
    sealed class SumGrid {
        int w,h,s;
        int[] v;
        public SumGrid(int[] data,int wide){
            w=wide;h=data.Length/w;s=w+1;v=new int[s*(h+1)];
            for(int y=0;y<h;y++){
                int sum=0;
                for(int x=0;x<w;x++){
                    sum+=data[y*w+x];
                    v[(y+1)*s+x+1]=v[y*s+x+1]+sum;
                }
            }
        }
        public int Sum(int x,int y,int r){
            int u=Math.Max(0,x-r),a=Math.Min(w,x+r+1),p=Math.Max(0,y-r)*s,q=Math.Min(h,y+r+1)*s;
            return v[q+a]-v[q+u]-v[p+a]+v[p+u];
        }
        public int Count(int x,int y,int r){
            return (Math.Min(w,x+r+1)-Math.Max(0,x-r))*(Math.Min(h,y+r+1)-Math.Max(0,y-r));
        }
    }
    static SumGrid PaperPixels(Image source,out int w,out int h){
        double f=Math.Min(1,960.0/Math.Max(source.Width,source.Height));
        w=(int)Math.Round(source.Width*f);h=(int)Math.Round(source.Height*f);
        var lum=new int[w*h];
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b)){
                g.Clear(System.Drawing.Color.White);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(source,0,0,w,h);
            }
            var bits=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,b.PixelFormat);
            try{
                byte[] row=new byte[w*4];
                for(int y=0;y<h;y++){
                    Marshal.Copy(IntPtr.Add(bits.Scan0,bits.Stride*y),row,0,row.Length);
                    for(int x=0;x<w;x++)lum[x+w*y]=(row[4*x]*2+row[4*x+1]*5+row[4*x+2]*3)/10;
                }
            }finally{b.UnlockBits(bits);}
        }
        var lighting=new SumGrid(lum,w);
        int radius=Math.Max(6,Math.Min(w,h)/30);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int c=lum[x+y*w],avg=lighting.Sum(x,y,radius)/lighting.Count(x,y,radius);
            lum[x+y*w]=(c<108||c<204&&avg-c>42)?1:0;
        }
        return new SumGrid(lum,w);
    }
    static bool Strike(SumGrid ink,int x0,int y0,int x1,int y1){
        // Two corner-to-corner strokes crossing in the central part. A single slash
        // or a text label must not silently delete the drawing.
        int reach=Math.Max(1,(int)Math.Round(Math.Min(x1-x0,y1-y0)*.055));
        for(int flip=0;flip<2;flip++){
            int hits=0;
            for(int i=0;i<21;i++){
                double t=.12+.038*i;
                if(ink.Sum((int)(x0+t*(x1-x0)),(int)(y0+(flip==0?t:1-t)*(y1-y0)),reach)>0)hits++;
            }
            if(hits<17)return false;
        }
        return true;
    }
    static int Grow(bool[] layer,int start,int w,int h,int[] q){
        int a=0,b=1;q[0]=start;layer[start]=false;
        while(a<b){
            int i=q[a++],x=i%w;
            if(x>0&&layer[i-1]){q[b++]=i-1;layer[i-1]=false;}
            if(x+1<w&&layer[i+1]){q[b++]=i+1;layer[i+1]=false;}
            if(i>=w&&layer[i-w]){q[b++]=i-w;layer[i-w]=false;}
            if(i+w<layer.Length&&layer[i+w]){q[b++]=i+w;layer[i+w]=false;}
        }
        return b;
    }
    // Ignore lettering inside a wall. Only the outside of this connected stroke
    // group is traced. Other enclosed symbols do not cut holes in a building.
    static Contour FromStroke(int[] q,int count,int w,int h,int radius,SumGrid ink,PointF[] tips,out List<Contour> rooms,Func<Contour,bool> longRoof=null){
        rooms=null;
        int l=w,t=h,r=0,b=0;
        for(int k=0;k<count;k++){
            int i=q[k],x=i%w,y=i/w;l=Math.Min(x,l);r=Math.Max(x,r);t=Math.Min(y,t);b=Math.Max(y,b);
        }
        int dx=r-l+1,dy=b-t+1,sw=dx-2*radius,sh=dy-2*radius;
        bool thin=sw>sh*5.2||sh>sw*5.2;
        if(sw<Math.Max(9,w*.026)||sh<Math.Max(9,h*.029)||sw*sh<w*h*.00155||
           sw>w*.8||sh>h*.84||thin&&(longRoof==null||sw>sh*8||sh>sw*8)||count<(dx+dy)*1.3)return null;
        int pw=dx+2,ph=dy+2;
        var outside=Enumerable.Repeat(true,pw*ph).ToArray();
        for(int k=0;k<count;k++)outside[q[k]%w-l+1+(q[k]/w-t+1)*pw]=false;
        var queue=new int[outside.Length];
        int exterior=Grow(outside,0,pw,ph,queue);
        int solid=outside.Length-exterior;
        double fill=solid/(double)(dx*dy);
        if(fill<.31||solid-count<Math.Max(sw*sh*.18,w*h*.00058))return null;
        var pixels=Enumerable.Repeat(1,outside.Length).ToArray();
        for(int i=0;i<exterior;i++)pixels[queue[i]]=0;
        // A joined pair has two substantial closed interiors. Separate only
        // when the original stroke (before wider repairs) directly partitions them.
        bool crossed=Strike(ink,l+radius,t+radius,r-radius,b-radius);
        if(radius==1&&!crossed&&solid-count>w*h*.006)
            rooms=Partitions(outside,queue,pw,ph,w,h,l,t,solid);
        var sums=new SumGrid(pixels,pw);
        var mask=new bool[outside.Length];int n=0;
        int kmax=(2*radius+1)*(2*radius+1);
        for(int v=radius+1;v<=dy-radius;v++)for(int u=radius+1;u<=dx-radius;u++){
            if(sums.Sum(u,v,radius)<kmax)continue;
            int p=u+pw*v;mask[p]=true;queue[n++]=p;
        }
        if(n<w*h*.0012||n<sw*sh*.29)return null;
        if(!thin&&!crossed&&rooms==null&&tips!=null)foreach(var tip in tips){
            var trimmed=PruneLeader(sums,mask,queue,n,pw,ph,w,h,l,t,sw,sh,radius,tip);
            if(trimmed!=null)return trimmed;
        }
        var ring=MakeRing(mask,queue,n,pw,ph,w,h,l,t,sw,sh,radius,crossed);
        if(thin&&(rooms!=null||ring==null||fill<.85||!longRoof(ring)))return null;
        return ring;
    }
    static List<Contour> Partitions(bool[] holes,int[] queue,int pw,int ph,int w,int h,int l,int t,int solid){
        var rooms=new List<Contour>();
        int total=0;
        bool[] mask=null;
        for(int start=0;start<holes.Length;start++){
            if(!holes[start])continue;
            int n=Grow(holes,start,pw,ph,queue);
            if(n<Math.Max(w*h*.0018,solid*.042))continue;
            int x0=pw,x1=0,y0=ph,y1=0;
            for(int j=0;j<n;j++){
                int x=queue[j]%pw,y=queue[j]/pw;
                x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);
            }
            int sw=x1-x0+1,sh=y1-y0+1;
            if(sw<w*.028||sh<h*.032||n<sw*sh*.55)continue;
            if(mask==null)mask=new bool[holes.Length];
            for(int j=0;j<n;j++)mask[queue[j]]=true;
            var c=MakeRing(mask,queue,n,pw,ph,w,h,l,t,sw,sh,0,false);
            for(int j=0;j<n;j++)mask[queue[j]]=false;
            if(c==null)return null;
            // Recover the outer edge only at exterior walls. Leave the thin
            // interior wall clear, so neighbouring roof edges never overlap.
            int pad=Math.Max(1,Math.Min(6,(int)(Math.Min(sw,sh)*.05)));
            double left=x0+l-1,top=y0+t-1;
            foreach(var p in c.ring){
                double x=p[0]*w/100,y=p[1]*h/100;
                p[0]=R(100*Clamp(x+(x-left<2?-pad:x-left>sw-2?pad:0)*.4,l+1,l+pw-3)/w);
                p[1]=R(100*Clamp(y+(y-top<2?-pad:y-top>sh-2?pad:0)*.4,t+1,t+ph-3)/h);
            }
            c.left=c.ring.Min(p=>p[0]);c.right=c.ring.Max(p=>p[0]);
            c.top=c.ring.Min(p=>p[1]);c.bottom=c.ring.Max(p=>p[1]);
            rooms.Add(c);total+=n;
            if(rooms.Count>18)return null;
        }
        return rooms.Count>=2&&total>=solid*.69?rooms:null;
    }
    static Contour MakeRing(bool[] mask,int[] queue,int n,int pw,int ph,int w,int h,int l,int t,int sw,int sh,int radius,bool crossed){
        int dx=pw-2,dy=ph-2,r=l+dx-1,b=t+dy-1;
        var loops=TraceRoof(mask,queue,n,pw,ph);
        if(loops==null||loops.Length==0)return null;
        var pts=loops[0].Select(v=>new[]{v[0]*pw/100+l-1,v[1]*ph/100+t-1}).ToList();
        // Keep a stable start near a corner, even for tilted or asymmetric plans.
        var mid=new[]{l+dx*.5,t+dy*.5};
        int cut=Enumerable.Range(0,pts.Count).OrderByDescending(i=>Sq(pts[i][0]-mid[0])+Sq(pts[i][1]-mid[1])).First();
        var chain=pts.Skip(cut).Concat(pts.Take(cut+1)).ToList();
        var simple=QuickTrace.Reduce(chain,Math.Max(1.35,Math.Min(sw,sh)*.024),17);
        var ring=simple.Take(simple.Length-1).Select(p=>new[]{R(p[0]*100/w),R(p[1]*100/h)}).ToArray();
        if(ring.Length<3||ring.Length>16)return null;
        var packed=ring.SelectMany(p=>p.Select(v=>(int)Math.Round(v*655.35))).ToArray();
        if(Math.Abs(Twice(packed))<320||Crossings(packed,packed))return null;
        return new Contour{ring=ring,left=R((l+radius)*100.0/w),right=R((r-radius)*100.0/w),top=R((t+radius)*100.0/h),
            bottom=R((b-radius)*100.0/h),area=n/(double)(w*h),crossed=crossed};
    }
    static List<Contour> Outlines(Image src,Func<Contour,bool> skip=null,PointF[] tips=null,Func<Contour,bool> longRoof=null){
        int w,h;
        var ink=PaperPixels(src,out w,out h);
        var shapes=new List<Contour>();
        var layer=new bool[w*h];var queue=new int[w*h];
        int edge=Math.Max(w,h),work=0;
        foreach(int rad in new[]{1,Math.Max(2,edge/208),Math.Max(3,edge/106)}.Distinct()){
            for(int j=0;j<h;j++)for(int i=0;i<w;i++)layer[i+w*j]=ink.Sum(i,j,rad)>0;
            for(int i=0;i<layer.Length;i++){
                if(!layer[i])continue;
                int n=Grow(layer,i,w,h,queue);
                if(n<36)continue;
                if(++work>3000||shapes.Count>=128)return shapes;
                List<Contour> rooms;
                var q=FromStroke(queue,n,w,h,rad,ink,tips,out rooms,longRoof);
                if(q==null||(skip!=null&&skip(q)))continue;
                if(shapes.Any(a=>a.Near(q.X,q.Y,0)&&q.Near(a.X,a.Y,0)||
                    a.Encloses(q.X,q.Y)&&q.area<a.area*.6||
                    rad>1&&q.Encloses(a.X,a.Y)&&a.area<q.area*.7))continue;
                if(rooms==null)shapes.Add(q);
                else shapes.AddRange(rooms.Take(128-shapes.Count));
            }
        }
        return shapes.OrderByDescending(a=>a.area).ToList();
    }
 }
}
