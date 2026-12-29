// Detect big halls across tile boundaries and keep the tiny outlines from the tiled pass.
// The overview contributes only when a large, well enclosed ring is actually present.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    void RestoreHalls(Image src){
        if(!denseAuto||shapes.Count<9||!contourActive&&shapes.Count<23)return;
        // In a one-pen drawing, mountain rims can enclose an entire group of houses.
        if(contourActive&&Text(reliefInfo["source"])=="monochrome")return;
        var large=new List<Contour>();
        double f=Math.Min(1,1680.0/Math.Max(src.Width,src.Height));
        int w=(int)Math.Round(src.Width*f),h=(int)Math.Round(src.Height*f);
        var wall=new int[w*h];
        using(var sample=new Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(sample)){
                g.Clear(System.Drawing.Color.White);g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(src,0,0,w,h);
            }
            var bits=sample.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,sample.PixelFormat);
            try{
                var row=new byte[w*4];
                for(int y=0;y<h;y++){
                    System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),row,0,row.Length);
                    for(int x=0;x<w;x++){
                        int r=row[4*x+2],g=row[4*x+1],b=row[4*x];
                        if(HousePen(r,g,b,Math.Max(172,wallThreshold)))wall[x+y*w]=1;
                    }
                }
            }finally{sample.UnlockBits(bits);}
        }
        var sums=new SumGrid(wall,w);
        var free=new bool[w*h];var marked=new bool[w*h];var queue=new int[w*h];
        foreach(var pad in new[]{1,3}){
            for(int i=0;i<free.Length;i++)free[i]=sums.Sum(i%w,i/w,pad)==0;
            for(int i=0;i<free.Length;i++){
                if(!free[i])continue;
                int n=Grow(free,i,w,h,queue);
                if(n<w*h*.0032||n>w*h*.075)continue;
                int l=w,r=0,t=h,b=0;
                for(int a=0;a<n;a++){
                    int x=queue[a]%w,y=queue[a]/w;
                    l=Math.Min(x,l);r=Math.Max(x,r);t=Math.Min(y,t);b=Math.Max(y,b);
                }
                if(l<=0||t<=0||r>=w-1||b>=h-1||n<(r-l)*(b-t)*.36)continue;
                for(int a=0;a<n;a++)marked[queue[a]]=true;
                var site=MakeRing(marked,queue,n,w,h,w,h,1,1,r-l,b-t,0,false);
                for(int a=0;a<n;a++)marked[queue[a]]=false;
                if(site==null)continue;
                site.left=100.0*l/w;site.right=100.0*r/w;site.top=100.0*t/h;site.bottom=100.0*b/h;
                if(!DistrictFrame(site,0,0,1,1,1,1)&&!large.Any(q=>SameSite(q,site)))large.Add(site);
            }
        }
        var areas=shapes.Select(a=>a.area).OrderBy(t=>t).ToArray();
        double min=Math.Max(.0036,areas[areas.Length/2]*2.6);
        int total=0;
        foreach(var a in large){
            if(a.crossed||a.area<min||a.area>.078||a.ring.Length>16||total>=10)continue;
            var hit=shapes.Where(c=>SameSite(c,a)).ToList();
            if(hit.Any(q=>q.area>a.area*.62||q.crossed)||hit.Count>2||hit.Any(q=>q.area>a.area*.12&&!a.Encloses(q.X,q.Y)))continue;
            // Long straight sections and right angles distinguish a hall from a relief ring.
            int corners=0;
            for(int i=0;i<a.ring.Length;i++){
                var p=a.ring[i];var b=a.ring[(i+1)%a.ring.Length];var c=a.ring[(i+2)%a.ring.Length];
                double ax=p[0]-b[0],ay=(p[1]-b[1])*H/W,bx=c[0]-b[0],by=(c[1]-b[1])*H/W;
                if(Sq(ax*bx+ay*by)<.23*(ax*ax+ay*ay)*(bx*bx+by*by))corners++;
            }
            if(corners<3||corners*2<a.ring.Length)continue;
            foreach(var old in hit)shapes.Remove(old);
            shapes.Insert(0,a);total++;
        }
        if(total>0)urbanSummary["wideOutlines"]=total;
        // Small rings have already cleared the connected-wall and area checks on a tile.
        // Use the finer scale for their final area check, never inflate their footprint.
        foreach(var q in shapes)if(q.area>=.000117)q.localArea=Math.Max(q.localArea,q.area*Math.Min(20,(columns+1)*(rows+1)));
    }
 }
}
