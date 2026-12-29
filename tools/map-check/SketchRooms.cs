using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
partial class Admission {
 sealed partial class QuickPlan {
    // Recover wall interiors cut by an overlapping contour in single-colour sketches.
    static List<Contour> SketchRooms(Image src){
        double f=Math.Min(1,1800.0/Math.Max(src.Width,src.Height));
        int w=(int)Math.Round(src.Width*f),h=(int)Math.Round(src.Height*f),side=Math.Min(w,h),area=w*h;
        var free=new bool[area];var q=new int[area];var rooms=new int[area];
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b)){
                g.Clear(System.Drawing.Color.White);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(src,0,0,w,h);
            }
            var bits=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,b.PixelFormat);
            try{
                var row=new byte[4*w];
                for(int y=0;y<h;y++){
                    Marshal.Copy(IntPtr.Add(bits.Scan0,bits.Stride*y),row,0,row.Length);
                    for(int x=0;x<w;x++)free[x+y*w]=Math.Max(row[x*4+2],Math.Max(row[x*4],row[x*4+1]))>=108;
                }
            }finally{b.UnlockBits(bits);}
        }
        for(int s=0;s<area;s++){
            if(!free[s])continue;
            int n=Grow(free,s,w,h,q);
            if(n<area*.000033||n>side*side*.023)continue;
            int l=w,r=0,t=h,b=0;
            for(int j=0;j<n;j++){
                int x=q[j]%w,y=q[j]/w;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
            }
            if(l==0||r>=w-1||t==0||b>=h-1||Math.Max(r-l,b-t)>.14*side)continue;
            for(int j=0;j<n;j++)rooms[q[j]]=1;
        }
        var grid=new SumGrid(rooms,w);var mark=new bool[area];var results=new List<Contour>();
        foreach(int pad in new[]{2,3,4}){
            for(int i=0;i<area;i++)free[i]=grid.Sum(i%w,i/w,pad)>0;
            for(int s=0;s<area&&results.Count<512;s++){
                if(!free[s])continue;
                int n=Grow(free,s,w,h,q);
                if(n<area*.00023||n>side*side*.023)continue;
                int l=w,r=0,t=h,b=0;
                for(int j=0;j<n;j++){
                    int x=q[j]%w,y=q[j]/w;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                }
                int small=Math.Min(r-l,b-t),big=Math.Max(r-l,b-t);
                if(small<side*.026||big>side*.14||big>small*2.5)continue;
                for(int j=0;j<n;j++)mark[q[j]]=true;
                var loops=TraceRoof(mark,q,n,w,h);
                for(int j=0;j<n;j++)mark[q[j]]=false;
                if(loops==null)continue;
                var pts=loops[0].Select(v=>new[]{v[0]*w/100,v[1]*h/100}).ToList();
                int start=Enumerable.Range(0,pts.Count).OrderByDescending(i=>Sq(pts[i][0]-(l+r)*.5)+Sq(pts[i][1]-(t+b)*.5)).First();
                var chain=pts.Skip(start).Concat(pts.Take(start+1)).ToList();
                var reduced=QuickTrace.Reduce(chain,Math.Max(3.2,small*.068),15);
                int m=reduced.Length-1;if(m<4||m>10)continue;
                int bad=0;
                for(int j=0;j<m;j++){
                    var a=reduced[(j+m-1)%m];var u=reduced[j];var v=reduced[j+1];
                    double ax=a[0]-u[0],ay=a[1]-u[1],vx=v[0]-u[0],vy=v[1]-u[1];
                    if(Sq(ax*vx+ay*vy)>.281*(ax*ax+ay*ay)*(vx*vx+vy*vy))bad++;
                }
                if(bad>(m>=6?1:0))continue;
                var ring=reduced.Take(m).Select(v=>new[]{R(v[0]*100/w),R(v[1]*100/h)}).ToArray();
                var packed=ring.SelectMany(p=>p.Select(v=>(int)Math.Round(v*655.35))).ToArray();
                if(Math.Abs(Twice(packed))<320||Crossings(packed,packed))continue;
                var c=new Contour{ring=ring,left=100.0*l/w,right=100.0*r/w,top=100.0*t/h,bottom=100.0*b/h,area=n/(double)area,localArea=n/Sq(.14*side)};
                if(!results.Any(a=>a.Near(c.X,c.Y,0)||c.Near(a.X,a.Y,0)))results.Add(c);
            }
        }
        return results;
    }
 }
}