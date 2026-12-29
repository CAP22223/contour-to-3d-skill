// Small, image-local sketch tracer. No geographic or safety inference.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

partial class Admission {
 sealed partial class QuickTrace {
    readonly int w,h,n;
    readonly bool[] wet,deck,road;
    readonly double[] used;
    public int RoadSamples;
    public readonly List<double[][]> Water=new List<double[][]>();
    public QuickTrace(Image src,double ratio,bool scan){
        w=(int)Math.Round(320*Math.Min(1,1/ratio)); h=(int)Math.Round(320*Math.Min(1,ratio));n=w*h;
        wet=new bool[n];deck=new bool[n];road=new bool[n];used=new double[n];
        if(src==null||!scan)return;
        using(var b=new Bitmap(w,h)){
            using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(src,0,0,w,h);}
            for(int i=0;i<n;i++){
                Color c=b.GetPixel(i%w,i/w);
                // Exclude dark ink, shadows and navy map symbols from the cyan range.
                wet[i]=c.B>=96&&c.B-c.R>=23&&c.G-c.R>=15&&c.B>=c.G+2;
                road[i]=!wet[i]&&c.R>=145&&c.R-c.B>23&&c.G-c.B>9&&c.R>=c.G-5;
            }
        }
        // Keep thin warm strokes. Suppress broad warm fills and isolated noise.
        var raw=(bool[])road.Clone();
        for(int i=0;i<n;i++)if(raw[i]){
            int m=0,t=0;
            for(int y=Math.Max(0,i/w-4);y<=Math.Min(h-1,i/w+4);y++)
             for(int x=Math.Max(0,i%w-4);x<=Math.Min(w-1,i%w+4);x++){if(raw[y*w+x])m++;t++;}
            road[i]=m>=4&&m<t*.82;
            if(road[i])RoadSamples++;
        }
        // Bridge ink or pinholes must not silently allow overland travel.
        var srcWet=(bool[])wet.Clone();
        for(int i=0;i<n;i++)if(!srcWet[i]){
            for(int d=1;d<=3;d++){
                if((i%w>=d&&i%w+d<w&&srcWet[i-d]&&srcWet[i+d])||(i/w>=d&&i/w+d<h&&srcWet[i-d*w]&&srcWet[i+d*w])){wet[i]=true;break;}
            }
        }
        Water.AddRange(Shorelines(wet,w,h));
    }
    static double Sq(double x){return x*x;}
    // Iterative polyline reduction with a bounded output.
    public static double[][] Reduce(List<double[]> line,double tol,int limit){
        for(int pass=0;pass<16;pass++,tol*=1.45){
            var keep=new bool[line.Count];keep[0]=keep[line.Count-1]=true;
            var stack=new Stack<int>();stack.Push(0);stack.Push(line.Count-1);
            int count=2;
            while(stack.Count>0&&count<=limit){
                int j=stack.Pop(),i=stack.Pop(),best=-1;
                var p=line[i];double u=line[j][0]-p[0],v=line[j][1]-p[1],len=Math.Max(1e-16,u*u+v*v),max=tol*tol;
                for(int k=i+1;k<j;k++){
                    double x=line[k][0]-p[0],y=line[k][1]-p[1],t=Math.Max(0,Math.Min(1,(x*u+y*v)/len));
                    double r=Sq(x-t*u)+Sq(y-t*v);
                    if(r>max){max=r;best=k;}
                }
                if(best<0)continue;
                keep[best]=true;count++;
                stack.Push(i);stack.Push(best);stack.Push(best);stack.Push(j);
            }
            if(count<=limit)return line.Where((t,k)=>keep[k]).ToArray();
        }
        throw new System.IO.InvalidDataException("Path too intricate, simplify the input diagram.");
    }
    public static IEnumerable<double[][]> Shorelines(bool[] wet,int w,int h,double tolerance=.32){
        int n=w*h;
        int stride=w+1;
        var edges=new Dictionary<int,Stack<int>>();
        Action<int,int> add=(a,b)=>{Stack<int> e;if(!edges.TryGetValue(a,out e))edges[a]=e=new Stack<int>();e.Push(b);};
        for(int k=0;k<n;k++)if(wet[k]){
            int x=k%w,y=k/w,i=y*stride+x;
            if(y==0||!wet[k-w])add(i,i+1);
            if(x==w-1||!wet[k+1])add(i+1,i+stride+1);
            if(y==h-1||!wet[k+w])add(i+stride+1,i+stride);
            if(x==0||!wet[k-1])add(i+stride,i);
        }
        var rings=new List<Tuple<double,List<double[]>>>();
        foreach(int start in edges.Keys){
            while(edges[start].Count>0){
                double area=0;int v=start;
                var loop=new List<double[]>();
                do{
                    int t=edges[v].Pop();
                    loop.Add(new[]{100.0*(v%stride)/w,100.0*(v/stride)/h});
                    area+=(v%stride)*(t/stride)-(t%stride)*(v/stride);
                    v=t;
                }while(v!=start);
                if(area>=Math.Max(24,n*.00036))rings.Add(Tuple.Create(area,loop));
            }
        }
        foreach(var ring in rings.OrderByDescending(r=>r.Item1).Take(24)){
            var v=ring.Item2;v.Add(v[0]);var p=Reduce(v,tolerance,112);
            if(p.Length>=4)yield return p.Take(p.Length-1).ToArray();
        }
    }
    public void Surfaces(List<double[][]> bridges){
        using(var bmp=new Bitmap(w,h)){
            using(var g=Graphics.FromImage(bmp)){
                g.Clear(Color.Black);
                Func<double[][],PointF[]> px=r=>r.Select(a=>new PointF((float)(a[0]*(w-1)/100),(float)(a[1]*(h-1)/100))).ToArray();
                using(var pen=new Pen(Color.Red,3)){
                    foreach(var ring in Water){var p=px(ring);g.FillPolygon(Brushes.Red,p);g.DrawPolygon(pen,p);}
                }
                // A margin from both banks and the deck edge protects the fine-grid validator.
                foreach(var ring in bridges){
                    var p=px(ring);
                    // Inset the long edges only. Closing the two ramps would seal the crossing.
                    for(int i=0;i<2;i++){
                        int j=3-i;
                        double dx=p[j].X-p[i].X,dy=p[j].Y-p[i].Y;
                        double f=Math.Min(.3,1.65/Math.Max(1,Math.Sqrt(dx*dx+dy*dy)));
                        p[i]=new PointF((float)(p[i].X+dx*f),(float)(p[i].Y+dy*f));
                        p[j]=new PointF((float)(p[j].X-dx*f),(float)(p[j].Y-dy*f));
                    }
                    g.FillPolygon(Brushes.Lime,p);
                }
            }
            for(int i=0;i<n;i++){
                var c=bmp.GetPixel(i%w,i/w);wet[i]=c.R>100;deck[i]=c.G>100;
            }
        }
    }
    int Key(double x,double y){return (int)Math.Round(x*(w-1)/100)+w*(int)Math.Round(y*(h-1)/100);}
    public bool Allowed(double x,double y){return x>=0&&x<=100&&y>=0&&y<=100&&!wet[Key(x,y)];}
    public bool Clear(double x,double y){return Allowed(x,y)&&!deck[Key(x,y)];}
    public void Reset(){Array.Clear(used,0,n);}
    // Route on the same paths the viewer receives, after bank clipping.
    // No second image pass. The dry mask, piers and decks remain authoritative.
    byte[] lanes;
    public void UseStreets(List<object[]> lines,double worldWidth){
        int count=lines.Count/2;
        if(count==0)return;
        using(var canvas=new Bitmap(w,h)){
            using(var g=Graphics.FromImage(canvas)){
                g.Clear(Color.Black);
                foreach(var row in lines.Take(count)){
                    var pts=((double[][])row[2]).Select(p=>new PointF(
                        (float)(p[0]*(w-1)/100),(float)(p[1]*(h-1)/100))).ToArray();
                    if(pts.Length<2)continue;
                    float width=(float)Math.Max(2.4,Math.Min(w*.09,D(row[1])*w/worldWidth));
                    using(var pen=new Pen(Color.White,width)){
                        pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
                        pen.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
                        g.DrawLines(pen,pts);
                    }
                }
            }
            lanes=new byte[n];
            for(int i=0;i<n;i++)if(!wet[i]&&canvas.GetPixel(i%w,i/w).R>0)lanes[i]=1;
        }
    }
    // Sample by length, not by how many corners a drawing has. This is
    // agreement with the rendered lanes, not an accuracy score for the image.
    public int LaneShare(double[][] path){
        if(lanes==null)return -1;
        int yes=0,total=0;
        for(int i=1;i<path.Length;i++){
            var p=path[i-1];var q=path[i];
            int m=Math.Max(1,(int)Math.Ceiling(.02*Math.Sqrt(Sq((p[0]-q[0])*w)+Sq((p[1]-q[1])*h))));
            for(int j=0;j<m;j++){
                double t=(j+.5)/m;
                int k=Key(p[0]+t*(q[0]-p[0]),p[1]+t*(q[1]-p[1]));
                if(lanes[k]!=0||deck[k])yes++;
                total++;
            }
        }
        return (int)Math.Round(100.0*yes/Math.Max(1,total));
    }
    // A frontal sign is not a plan-view road. Reserve the two footings,
    // never the clear opening, and remove the false warm-ink attraction
    // of the projected roof. Explicit dash chains retain priority.
    public void Passage(double x,double y,double angle,double width){
        double cx=x*(w-1)*.01,cy=y*(h-1)*.01,span=width*(w-1)*.008;
        if(span<4)return;
        double c=Math.Cos(angle*Math.PI/180),s=-Math.Sin(angle*Math.PI/180);
        int r=(int)Math.Ceiling(span);
        for(int j=Math.Max(0,(int)cy-r);j<=Math.Min(h-1,cy+r);j++)
        for(int i=Math.Max(0,(int)cx-r);i<=Math.Min(w-1,cx+r);i++){
            double a=Math.Abs((i-cx)*c+(j-cy)*s)/span,b=((j-cy)*c-(i-cx)*s)/span;
            int k=j*w+i;
            if(Math.Abs(a-.5)<.085&&Math.Abs(b)<.1)wet[k]=true;
            if(wet[k]||deck[k]||RoadSamples<=24)continue;
            if(a<.65&&b>-.65&&b<.12)road[k]=false;
            if(a<.095&&Math.Abs(b)<.5)road[k]=true;
        }
    }
    int Anchor(double x,double y){
        int source=Key(x,y);
        if(!wet[source])return source;
        int best=-1;double score=Sq(Math.Max(w,h)*.075);
        for(int i=0;i<n;i++)if(!wet[i]){
            double d=Sq(i%w-source%w)+Sq(i/w-source/w);
            if(d<score){score=d;best=i;}
        }
        Require(best>=0,"Choose a dry start/end or describe the crossing with a deck.");return best;
    }
    public sealed class Heap {
        readonly List<KeyValuePair<double,int>> a=new List<KeyValuePair<double,int>>();
        public void Add(double score,int k){
            int i=a.Count;var v=new KeyValuePair<double,int>(score,k);a.Add(v);
            while(i>0&&a[(i-1)/2].Key>score){a[i]=a[(i-1)/2];i=(i-1)/2;}a[i]=v;
        }
        public int Take(){
            if(a.Count==0)return -1;
            int k=a[0].Value;var v=a[a.Count-1];a.RemoveAt(a.Count-1);
            if(a.Count==0)return k;
            int i=0;
            while(2*i+1<a.Count){
                int j=i*2+1;if(j+1<a.Count&&a[j+1].Key<a[j].Key)j++;
                if(a[j].Key>=v.Key)break;a[i]=a[j];i=j;
            }
            a[i]=v;return k;
        }
    }
    public double[][] Route(double x,double y,double u,double v,double[][] via=null,Func<double,double,bool> bank=null){
        int from=Anchor(x,y),to=Anchor(u,v);
        Require(from!=to,"Move endpoints too close together.");
        LastDashes=0;
        if(chains.Count!=0){
            var ink=FollowDashes(from,to);
            if(ink!=null)return ink;
        }
        // Preserve the order of requested intermediate destinations. Share
        // the occupancy grid and arrays; do not penalise a person's own legs.
        var ends=new List<int>();
        if(via!=null)foreach(var p in via)ends.Add(Anchor(p[0],p[1]));
        ends.Add(to);
        var prev=new int[n];var done=new bool[n];var dist=new double[n];
        var q=new List<double[]>();
        for(int leg=0;leg<ends.Count;leg++){
        int destination=ends[leg];
        to=destination;if(from==to)continue;
        Array.Clear(done,0,n);for(int node=0;node<n;node++)dist[node]=double.MaxValue;
        var queue=new Heap();queue.Add(0,from);dist[from]=0;
        int i;
        while((i=queue.Take())>=0){
            if(done[i])continue;done[i]=true;
            if(i==to)break;
            int a=i%w,b=i/w;
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                if(a+dx<0||a+dx>=w||b+dy<0||b+dy>=h)continue;
                int j=i+dx+w*dy;
                if(done[j]||wet[j]||(dx*dy!=0&&(wet[i+dx]||wet[i+w*dy])))continue;
                double price=deck[j]?0.9:lanes!=null?(lanes[j]!=0?1:road[j]?6:10):
                    road[j]?1:RoadSamples>24?19:2;
                double d=dist[i]+(price+used[j])*(dx*dy==0?1:1.41421356);
                if(d>=dist[j])continue;
                prev[j]=i;dist[j]=d;
                double h0=Math.Sqrt(Sq(j%w-to%w)+Sq(j/w-to/w))*.89;
                queue.Add(d+h0,j);
            }
        }
        if(bank!=null&&leg==ends.Count-1){
            double best=dist[to];
            int target=to,r=(int)Math.Floor(.025*Math.Min(w,h));
            for(int cy=Math.Max(0,to/w-r);cy<=Math.Min(h-1,to/w+r);cy++)
            for(int cx=Math.Max(0,to%w-r);cx<=Math.Min(w-1,to%w+r);cx++){
                int cell=cy*w+cx;if(!done[cell]||cell==from||wet[cell]||deck[cell])continue;
                double off=Math.Sqrt(Sq(cx-to%w)+Sq(cy-to/w)),cost=dist[cell]+off*18+12;
                if(off<=r&&cost<best&&bank(100.0*cx/(w-1),100.0*cy/(h-1))){target=cell;best=cost;}
            }
            to=target;
        }
        Require(done[to],"No dry course. Add a bridge spanning both banks or adjust its ends.");
        int first=q.Count;
        for(int k=to;;k=prev[k]){
            if(first!=0&&k==from)break;
            q.Add(new[]{100.0*(k%w)/(w-1),100.0*(k/w)/(h-1)});
            if(k==from)break;
        }
        q.Reverse(first,q.Count-first);from=to;
        }
        // Price already-used corridors more highly so subsequent groups can find other strokes.
        foreach(var p in q){
            int at=Key(p[0],p[1]),r=RoadSamples>24?6:12;
            for(int j=Math.Max(0,at/w-r);j<=Math.Min(h-1,at/w+r);j++)
             for(int k=Math.Max(0,at%w-r);k<=Math.Min(w-1,at%w+r);k++){
                int t=j*w+k;double d=Sq(j-at/w)+Sq(k-at%w);
                if(d<=r*r)used[t]=Math.Max(used[t],deck[t]?(d<6?2.5:0):10*(1-d/(r*r)));
             }
        }
        return Reduce(q,.22,110).Select(t=>new[]{Math.Round(t[0],3),Math.Round(t[1],3)}).ToArray();
    }
 }
}
