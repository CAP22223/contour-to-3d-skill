// Walkable ink is separate from user-authored animation routes. Keep both
// edges of a drawn street dry and never promote a crossing to a bridge.
using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    sealed class BankGrid {
        readonly int w,h;
        readonly double[] clearance;
        double rad;
        int searches=0;
        public BankGrid(List<double[][]> water,List<double[][]> decks,double aspect){
            w=(int)Math.Round(448*Math.Min(1,1/aspect));
            h=(int)Math.Round(448*Math.Min(1,aspect));
            clearance=new double[w*h];
            using(var bmp=new Bitmap(w,h)){
                using(var g=Graphics.FromImage(bmp)){
                    Func<double[][],PointF[]> px=p=>p.Select(t=>new PointF((float)(t[0]*(w-1)*.01),(float)(t[1]*(h-1)*.01))).ToArray();
                    g.Clear(System.Drawing.Color.White);
                    using(var outline=new Pen(System.Drawing.Color.Black,1)){
                        outline.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
                        foreach(var a in water){var p=px(a);g.FillPolygon(Brushes.Black,p);g.DrawPolygon(outline,p);}
                    }
                    foreach(var deck in decks)g.FillPolygon(Brushes.White,px(deck));
                }
                for(int i=0;i<w*h;i++)clearance[i]=bmp.GetPixel(i%w,i/w).R==0?0:1000;
            }
            // Two-pass chamfer field, computed once for all stroke widths.
            for(int sign=1;sign>=-1;sign-=2)for(int t=0;t<w*h;t++){
                int i=sign==1?t:w*h-1-t,j=i-sign*w;
                bool left=i%w!=(sign>0?0:w-1),right=i%w!=(sign>0?w-1:0);
                double v=clearance[i];
                if(left)v=Math.Min(v,clearance[i-sign]+1);
                if(j>=0&&j<w*h){
                    v=Math.Min(v,clearance[j]+1);
                    if(left)v=Math.Min(v,clearance[j-sign]+1.41);
                    if(right)v=Math.Min(v,clearance[j+sign]+1.41);
                }
                clearance[i]=v;
            }
        }
        int Key(double[] p){return (int)Math.Round((w-1)*p[0]*.01)+w*(int)Math.Round((h-1)*p[1]*.01);}
        double[] Pt(int i){return new[]{R(100.0*(i%w)/(w-1)),R(100.0*(i/w)/(h-1))};}
        double Len(int i,int j){return Math.Sqrt(Sq(i%w-j%w)+Sq(i/w-j/w));}
        bool Dry(int a,int b,List<int> sample){
            int count=(int)Math.Ceiling(2*Len(a,b))+1;
            for(int j=0;j<=count;j++){
                double t=(double)j/count;
                int k=(int)Math.Round(a%w+(b%w-a%w)*t)+w*(int)Math.Round(a/w+(b/w-a/w)*t);
                if(sample!=null){if(sample.Count==0||sample.Last()!=k)sample.Add(k);}
                else if(clearance[k]<rad)return false;
            }
            return true;
        }
        int Snap(int a){
            if(clearance[a]>=rad)return a;
            int radius=(int)(Math.Min(w,h)*.076),best=-1;
            double score=radius+1;
            for(int y=Math.Max(0,a/w-radius);y<=Math.Min(h-1,a/w+radius);y++)
             for(int x=Math.Max(0,a%w-radius);x<=Math.Min(w-1,a%w+radius);x++){
                int i=x+y*w;
                if(clearance[i]>=rad&&Len(i,a)<score){score=Len(i,a);best=i;}
             }
            return best;
        }
        List<int> Detour(int a,int b){
            if(a==b)return new List<int>{a};
            if(++searches>48)return null;
            // Keep the correction local. If a river separates the banks,
            // retain the dry fragments rather than invent a long bypass.
            double max=Len(a,b)+Math.Min(.18*Math.Min(w,h),.95*Len(a,b)+9);
            int[] prev=new int[w*h];double[] cost=new double[w*h];var heap=new QuickTrace.Heap();
            heap.Add(0,a);cost[a]=.01;
            int i;
            while((i=heap.Take())!=-1){
                if(i==b){
                    var p=new List<int>();
                    for(int k=b;k!=a;k=prev[k])p.Add(k);
                    p.Reverse();return p;
                }
                if(cost[i]<0)continue;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                    if(i%w+dx<0||i%w+dx>=w||i/w+dy<0||i/w+dy>=h)continue;
                    int j=i+dy*w+dx;
                    if(clearance[j]<rad||cost[j]<0||dx*dy!=0&&(clearance[i+dx]<rad||clearance[i+w*dy]<rad))continue;
                    double d=cost[i]+(dx*dy==0?1:1.414214);
                    if(cost[j]>0&&d>=cost[j]||d+Len(j,b)>max)continue;
                    prev[j]=i;cost[j]=d;heap.Add(d+Len(j,b),j);
                }
                cost[i]=-1;
            }
            return null;
        }
        void Finish(List<int> part,List<double[][]> paths){
            if(part.Count<=1)return;
            var p=new List<double[]>{Pt(part[0])};
            for(int i=0;i<part.Count-1;){
                int j=i+1;
                while(j+1<part.Count&&j-i<26&&Dry(part[i],part[j+1],null)){
                    // Don't straighten original turns when there is no obstacle.
                    int u=part[i],v=part[j+1],m=part[(i+j+1)/2];
                    if(Math.Abs((m%w-u%w)*(v/w-u/w)-(m/w-u/w)*(v%w-u%w))>1.6*Len(u,v))break;
                    j++;
                }
                if(part[j]!=part[i])p.Add(Pt(part[j]));
                i=j;
                if(p.Count==128){paths.Add(p.ToArray());p=new List<double[]>{p.Last()};}
            }
            if(p.Count>=2)paths.Add(p.ToArray());
        }
        public List<double[][]> Fit(double[][] path,double width){
            rad=width*(w-1)*.005*1.083+1.18;
            var s=new List<int>();var result=new List<double[][]>();
            for(int j=1;j<path.Length;j++)Dry(Key(path[j-1]),Key(path[j]),s);
            if(s.All(i=>clearance[i]>=rad)){result.Add(path);return result;}
            int l=Snap(s[0]),r=Snap(s.Last());
            if(l>=0&&l!=s[0])s.Insert(0,l);
            if(r>=0&&r!=s.Last())s.Add(r);
            var part=new List<int>();bool gap=false;
            foreach(int k in s){
                if(clearance[k]<rad){gap=true;continue;}
                if(gap&&part.Count>0){
                    var detour=Detour(part.Last(),k);
                    if(detour==null){Finish(part,result);part.Clear();}
                    else part.AddRange(detour);
                }
                if(part.Count==0||part.Last()!=k)part.Add(k);
                gap=false;
            }
            Finish(part,result);return result;
        }
    }
 }
}
