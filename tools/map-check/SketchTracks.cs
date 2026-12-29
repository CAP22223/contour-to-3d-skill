using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
partial class Admission {
 sealed partial class QuickPlan {
    static double TrackMedian(IEnumerable<double> seq){
        var a=seq.OrderBy(x=>x).ToArray();
        return a.Length==0?0:(a[a.Length/2]+a[(a.Length-1)/2])*.5;
    }
    static bool TrackName(string name){
        return name.Contains("操场")||name.Contains("运动场")||name.Contains("跑道")||
            name.Contains("田径")||name.IndexOf("track",StringComparison.OrdinalIgnoreCase)>=0;
    }
    // Only examine a user-identified track. Red lines alone may be a roof;
    // require both sidelines, a green interior and the two end caps.
    Contour FitTrack(Image src,Contour box,string name){
        if(!TrackName(name))return null;
        double w=box.right-box.left,h=box.bottom-box.top;
        if(Math.Min(w*src.Width,h*src.Height)<3200)return null;
        const int n=80;
        var ink=new byte[n,n];
        using(var tile=new Bitmap(n,n)){
            using(var g=Graphics.FromImage(tile))
                g.DrawImage(src,new Rectangle(0,0,n,n),(float)(box.left*src.Width*.01),(float)(box.top*src.Height*.01),
                  (float)(w*src.Width*.01),(float)(h*src.Height*.01),GraphicsUnit.Pixel);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                Color c=tile.GetPixel(x,y);
                if(c.R>c.G+20&&c.R>c.G*1.28&&c.R>c.B*1.1)ink[x,y]=1;
                else if(c.G>50&&c.G>c.R*.92&&c.G>c.B*1.22&&c.G>c.B+18)ink[x,y]=2;
            }
        }
        Contour best=null;double score=0;
        foreach(bool flip in new[]{false,true}){
            Func<int,int,byte> pixel=(x,y)=>x<0||x>=n?(byte)0:flip?ink[y,x]:ink[x,y];
            var rows=new List<double[]>();
            for(int y=6;y<n-6;y++){
                int left=-1,green=0,span=0,start=0;
                for(int x=0;x<n;x++){
                    byte t=pixel(x,y);
                    if(t==2)green++;
                    if(t!=1)continue;
                    if(left>=0&&x-left>span&&green>(x-left)*.62){start=left;span=x-left;}
                    green=0;left=x;
                }
                if(span>=17)rows.Add(new[]{(double)y,start+span*.5,span*.5});
            }
            if(rows.Count<20)continue;
            var slopes=from a in rows from b in rows where b[0]-a[0]>13 select (b[1]-a[1])/(b[0]-a[0]);
            double k=TrackMedian(slopes);
            if(Math.Abs(k)<.14||Math.Abs(k)>1.3)continue;
            double center=TrackMedian(rows.Select(a=>a[1]-k*(a[0]-40))),r=TrackMedian(rows.Select(a=>a[2]));
            int good=rows.Count(a=>Math.Abs(a[1]-center-k*(a[0]-40))<4&&Math.Abs(a[2]-r)<r*.38);
            if(good<19||good<rows.Count*.66||r>33||Math.Abs(center-40)>15)continue;
            var ends=new List<double[]>();
            for(int j=-9;j<=9;j++){
                double u=r*j/12;int first=n,last=-1,green=0;
                for(int y=0;y<n;y++){
                    byte t=pixel((int)Math.Round(center+u+k*(y-40)),y);
                    if(t==2)green++;
                    if(t==1){first=Math.Min(first,y);last=y;}
                }
                if(first<24&&last>55&&green>16)ends.Add(new[]{u,(double)first,(double)last});
            }
            if(ends.Count<12)continue;
            double m=TrackMedian(from a in ends from b in ends where b[0]-a[0]>r*.7
                select (b[1]+b[2]-a[1]-a[2])/(2*(b[0]-a[0])));
            m=Math.Max(-.48,Math.Min(.48,m));
            // An oval can pass scans on either axis. Its long sides are
            // straighter than the end caps. Prefer the lower cross-shear.
            double strength=good*ends.Count/(1+Math.Abs(m));
            if(strength<=score)continue;
            double top=TrackMedian(ends.Select(a=>a[1]-m*a[0])),bottom=TrackMedian(ends.Select(a=>a[2]-m*a[0]));
            Func<double,double,double[]> corner=(u,v)=>{
                double y=v+m*u,x=center+u+k*(y-40);
                return new[]{R(Math.Max(0,Math.Min(100,box.left+w*((flip?y:x)+.5)/n))),
                    R(Math.Max(0,Math.Min(100,box.top+h*((flip?x:y)+.5)/n)))};
            };
            double rad=Math.Min(38,r*1.25);
            var corners=new[]{corner(-rad,top),corner(rad,top),corner(rad,bottom),corner(-rad,bottom)};
            if(flip)Array.Reverse(corners,1,3);
            if(corners.Any(p=>p[0]<box.left-.22*w||p[0]>box.right+.22*w||p[1]<box.top-.22*h||p[1]>box.bottom+.22*h))continue;
            var site=GroundPlot(corners);
            if(site!=null){best=site;score=strength;}
        }
        return best;
    }
 }
}
