// Bounded, independent paper passes for dense drawings only. Geometry stays in the source frame.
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
    int wallThreshold;
    J urbanSummary;
    readonly List<object[]> streets=new List<object[]>();
    static bool HousePen(int r,int g,int b,int cut){
        int hi=Math.Max(r,Math.Max(g,b)),lo=Math.Min(r,Math.Min(g,b));
        return hi<cut&&hi-lo<46||b>=r&&b>g&&b<cut+24&&b-r<77&&g<cut;
    }
    void ReadNeighborhoods(Image src,string[][] ops){
        bool manual=ops.Any(a=>a[0]=="分块");
        if(manual&&columns*rows==1&&!contourActive)return;
        double sc=Math.Min(1,1600.0/Math.Max(src.Width,src.Height));
        int w=(int)Math.Round(src.Width*sc),h=(int)Math.Round(src.Height*sc);
        if(w<128||h<128)return;
        var lum=new byte[w*h];var hist=new int[256];
        using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(bmp)){
                g.Clear(System.Drawing.Color.White);
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(src,new Rectangle(0,0,w,h),0,0,src.Width,src.Height,GraphicsUnit.Pixel);
            }
            var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,bmp.PixelFormat);
            try{
                var row=new byte[4*w];
                for(int j=0;j<h;j++){
                    Marshal.Copy(IntPtr.Add(bits.Scan0,bits.Stride*j),row,0,row.Length);
                    for(int i=0;i<w;i++){
                        int r=row[4*i+2],g=row[4*i+1],b=row[4*i],v=255;
                        if(HousePen(r,g,b,195))v=Math.Max(Math.Max(r,g),Math.Min(b,Math.Max(r,g)+28));
                        lum[i+j*w]=(byte)v;hist[v]++;
                    }
                }
            }finally{bmp.UnlockBits(bits);}
        }
        // Sample the darkest quartile of architectural ink rather than the paper colour.
        int dark=hist.Take(173).Sum(),at=0,low=0;
        if(dark<w*h*.0008)return;
        for(;low<172;low++){at+=hist[low];if(at*4>=dark)break;}
        wallThreshold=Math.Min(174,Math.Max(108,low+54));
        var free=new bool[lum.Length];var queue=new int[free.Length];
        for(int i=0;i<free.Length;i++)free[i]=lum[i]>=wallThreshold;
        var spans=new List<int>();int mask=0;
        for(int i=0;i<free.Length;i++){
            if(!free[i])continue;
            int n=Grow(free,i,w,h,queue);
            if(n<Math.Max(48,w*h*.00014)||n>w*h*.024)continue;
            int x0=w,y0=h,x1=0,y1=0;
            for(int a=0;a<n;a++){
                int x=queue[a]%w,y=queue[a]/w;
                x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);
            }
            int dx=x1-x0+1,dy=y1-y0+1;
            if(x0*y0==0||x1==w-1||y1==h-1||Math.Min(dx,dy)<6||Math.Max(dx,dy)>4*Math.Min(dx,dy)||n<dx*dy*.40)continue;
            spans.Add(Math.Min(dx,dy));
            mask|=1<<Math.Min(8,(x0+x1)*3/(2*w)+3*((y0+y1)*3/(2*h)));
        }
        int coverage=0;
        for(int m=mask;m>0;m>>=1)coverage+=m&1;
        bool crowded=spans.Count>=18&&coverage>=4||spans.Count>=36&&coverage>=2;
        // Labelled plan sheets can have a small street grid next to open
        // space. Do not require relief as a proxy for the detail pass.
        bool grid=contourActive||boardMode!=null&&spans.Count>=9&&
            ops.Any(a=>a[0]=="楼名")&&!ops.Any(a=>a[0]=="楼框");
        if(!(crowded||grid||columns*rows>1))return;
        if(!manual&&(crowded||spans.Count>=9&&grid)){
            spans.Sort();
            double tile=Math.Min(w,h)*.53;
            if(spans.Count>50&&spans[spans.Count/4]<Math.Min(w,h)*.024)tile*=.71;
            tile=Math.Max(160,Math.Min(tile,Math.Max(w,h)*.41));
            columns=Math.Min(6,Math.Max(1,(int)Math.Round(w/tile)));
            rows=Math.Min(6,Math.Max(1,(int)Math.Round(h/tile)));
            while(columns*rows>24){if(columns>=rows)columns--;else rows--;}
        }
        denseAuto=!manual&&crowded&&columns*rows>=3;
        if(denseAuto&&spans.Count>=60&&columns*rows<=6&&w>=1000){
            columns++;rows++;
        }
        if(!manual&&(crowded||grid))inkColour=-3;
        if((crowded||columns*rows>1)&&quality!="草模")FindStreetPairs(src,lum,w,h,free,queue);
        urbanSummary=new J{{"tiles",new[]{columns,rows}},{"automatic",!manual},{"wallCut",inkColour==-3?wallThreshold:0},{"roadPairs",streets.Count/2},{"closedCues",spans.Count}};
    }
    bool denseAuto;
    static bool SameSite(Contour c,Contour a){
        double dx=Math.Min(c.right,a.right)-Math.Max(c.left,a.left);
        double dy=Math.Min(c.bottom,a.bottom)-Math.Max(c.top,a.top);
        if(dx<=0||dy<=0)return false;
        double s=(c.right-c.left)*(c.bottom-c.top),t=(a.right-a.left)*(a.bottom-a.top);
        if(dx*dy>.24*Math.Min(s,t))return true;
        return c.Encloses(a.X,a.Y)||a.Encloses(c.X,c.Y);
    }
    void GatherOutlines(Image src){
        shapes.AddRange(ReadPaper(src));
        if(!denseAuto||shapes.Count>=480)return;
        // One bounded finer pass for short or interrupted strokes. Preserve the first
        // pass's geometry and reject cut, overlapping or poorly supported in-fills.
        var sizes=shapes.Where(c=>!c.crossed).Select(c=>c.area).OrderBy(area=>area).ToArray();
        if(sizes.Length<12)return;
        double nominal=sizes[sizes.Length/2];
        int x=columns,y=rows;
        columns=Math.Min(columns+1,6);rows=Math.Min(rows+1,6);
        if(columns*rows>20||src.Width<columns*100||src.Height<rows*100){columns=x;rows=y;return;}
        int start=shapes.Count;
        foreach(var c in ReadPaper(src)){
            if(shapes.Count>=512)break;
            if(c.crossed||c.area<nominal*.39||c.area>nominal*2.45||
               c.area*10000<(c.right-c.left)*(c.bottom-c.top)*.39||shapes.Any(a=>SameSite(c,a)))continue;
            shapes.Add(c);
        }
        urbanSummary["extraScan"]=new[]{columns,rows};
        urbanSummary["additional"]=shapes.Count-start;
        columns=x;rows=y;
    }
    // Track marks as pairs over many scan lines. A lone line, closed box or short label
    // cannot become a street. Limit gaps and check for competing orientations.
    sealed class Lane {
        public List<double[]> pts=new List<double[]>();
        public int last;public double mid,wide,slope;
    }
    // Cool, desaturated double-strokes can be darker than the building pen.
    // Isolate those marks, then apply the same bidirectional width tracker.
    void FindStreetPairs(Image src,byte[] l,int w,int h,bool[] pending,int[] q){
        var cool=new byte[w*h];int marks=0;
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b)){
                g.Clear(System.Drawing.Color.White);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(src,0,0,w,h);
            }
            var data=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,b.PixelFormat);
            try{
                var row=new byte[4*w];
                for(int y=0;y<h;y++){
                    Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                    for(int i=0;i<w;i++){
                        int B=row[i*4],G=row[i*4+1],R=row[i*4+2];
                        bool stroke=B-R>=13&&B-G>=10&&B-R<78&&R>41&&R<213&&R-G<8;
                        if(stroke)marks++;
                        cool[y*w+i]=stroke?(byte)182:(byte)255;
                    }
                }
            }finally{b.UnlockBits(data);}
        }
        if(marks>Math.Max(w,h)*.45&&marks<cool.Length*.075)TracePairs(cool,w,h,true);
        if(streets.Count==0)TracePairs(l,w,h,false);
        if(streets.Count<=2&&wallThreshold<=150&&(!contourActive||Text(reliefInfo["source"])!="monochrome"))FindFineWays(l,w,h,pending,q);
    }
    void TracePairs(byte[] l,int w,int h,bool blue,bool finePen=false){
        var ways=new List<object[]>();
        int unit=Math.Max(w,h);
        for(int axis=0;axis<2;axis++){
            int n=axis==0?w:h,k=axis==0?h:w;
            var open=new List<Lane>();var done=new List<Lane>();
            int step=finePen?Math.Max(2,unit/620):Math.Max(3,unit/(blue?415:188)),reach=Math.Max(4,unit/180);
            for(int u=0;u<n;u+=step){
                for(int j=open.Count-1;j>=0;j--){
                    var a=open[j];
                    if(u-a.last<=step*(blue?9:5))continue;
                    done.Add(a);open.RemoveAt(j);
                }
                var edges=new List<double>();int start=-1;
                for(int v=0;v<=k;v++){
                    int val=v==k?255:l[axis==0?u+v*w:v+u*w];
                    if(val>=wallThreshold&&val<194){if(start<0)start=v;continue;}
                    if(start<0)continue;
                    int near=0;
                    for(int q=Math.Max(0,start-2);q<Math.Min(k,v+2);q++)
                        if(l[axis==0?u+q*w:q+u*w]<wallThreshold)near++;
                    if(near==0&&v-start<=reach)edges.Add(.5*(start+v-1));
                    start=-1;
                }
                if(edges.Count>90)continue;
                for(int j=1;j<edges.Count;j++){
                    double wide=edges[j]-edges[j-1],mid=.5*(edges[j]+edges[j-1]);
                    if(wide<Math.Max(4,unit*(finePen?.004:.005))||wide>unit*(finePen?.020:blue?.023:.035))continue;
                    double best=1e5;Lane pick=null;
                    foreach(var a in open){
                        int skip=u-a.last;if(skip==0)continue;
                        double gap=Math.Abs(a.mid+a.slope*skip-mid);
                        if(gap>skip*(a.pts.Count<3?1.15:.64)+1.4||Math.Abs(a.mid-mid)>1.12*skip+2||Math.Abs(a.wide-wide)>.29*wide+1.2)continue;
                        double err=gap+Math.Abs(a.wide-wide)*.7;
                        if(err<best){pick=a;best=err;}
                    }
                    if(pick==null){pick=new Lane();open.Add(pick);pick.wide=wide;}
                    else pick.slope=.45*pick.slope+.55*(mid-pick.mid)/(u-pick.last);
                    pick.pts.Add(new[]{(double)u,mid,wide});pick.mid=mid;pick.last=u;pick.wide=.75*pick.wide+.25*wide;
                }
            }
            done.AddRange(open);
            foreach(var a in done.OrderByDescending(b=>b.pts.Count)){
                var p=a.pts;int count=p.Count;
                if(count<(finePen?9:blue?10:14)||ways.Count>=(finePen?96:14))break;
                double run=p.Last()[0]-p[0][0];
                if(run<n*(finePen?.019:blue?.068:.21)||count*step<run*(finePen?.57:blue?.46:.62))continue;
                // A crossing sometimes provides the final pair of a trace, bending one
                // endpoint away from its neighbours. Drop that one inconsistent sample.
                for(int edge=0;edge<2;edge++){
                    if(edge==1)p.Reverse();
                    if(Math.Abs((p[1][1]-p[0][1])/(p[1][0]-p[0][0])-(p[3][1]-p[1][1])/(p[3][0]-p[1][0]))>.49)p.RemoveAt(0);
                    if(edge==1)p.Reverse();
                }
                count=p.Count;
                double avg=p.Average(q=>q[2]);
                if(p.Average(q=>Math.Abs(q[2]-avg))>avg*(blue?.245:.21))continue;
                var list=new List<double[]>();
                for(int i=0;i<count;i+=2){
                    var window=p.Skip(Math.Max(0,i-2)).Take(Math.Min(5,count-Math.Max(0,i-2)));
                    double x=i==0||i>=count-2?p[i][0]:window.Average(q=>q[0]);
                    double y=i==0||i>=count-2?p[i][1]:window.Average(q=>q[1]);
                    list.Add(new[]{R((axis==0?x:y)*100/w),R((axis==0?y:x)*100/h)});
                }
                foreach(int e in new[]{0,list.Count-1}){
                    int i=axis,j=1-i; double limit=e==0?0:100;
                    var p0=list[e];var p1=list[e==0?2:e-2];
                    if(Math.Abs(p0[i]-limit)<1.9&&Math.Abs(p0[i]-p1[i])>.05){
                        p0[j]=R(Clamp(p0[j]+(limit-p0[i])*(p0[j]-p1[j])/(p0[i]-p1[i]),0,100));p0[i]=limit;
                    }
                }
                double ratio=list.Count(q=>ways.Any(e=>Distance((double[][])e[2],q[0],q[1])<avg*85/w))/(double)list.Count;
                if(ratio>(finePen?.57:blue?.56:.28))continue;
                double size=Math.Max(.12,Math.Min(W*.03,avg*W/w/Math.Sqrt(1+Sq((p.Last()[1]-p[0][1])/run))));
                ways.Add(new object[]{"#B49772",R(size*1.03),list.ToArray()});
            }
        }
        // Continue only along the same direction at a short, occluded crossing.
        for(int i=ways.Count-1;i>=0;i--){
            var left=(double[][])ways[i][2];
            for(int j=0;j<ways.Count;j++){
                if(i==j)continue;
                var right=(double[][])ways[j][2];
                var e=left.Last();var b=right[0];
                double d=Math.Sqrt(Sq(e[0]-b[0])+Sq((e[1]-b[1])*H/W));
                if(d>1.8*Math.Max(D(ways[i][1]),D(ways[j][1]))*100/W)continue;
                var a=left[left.Length-4];var f=right[3];
                double r=(e[0]-a[0])*(f[0]-b[0])+(e[1]-a[1])*(f[1]-b[1]);
                if(r<=0||Sq(r)<.70*(Sq(e[0]-a[0])+Sq(e[1]-a[1]))*(Sq(f[0]-b[0])+Sq(f[1]-b[1])))continue;
                var mid=new[]{R((e[0]+b[0])/2),R((e[1]+b[1])/2)};
                if(Distance(new[]{a,f},mid[0],mid[1])>1.3)continue;
                var pieces=left.Take(left.Length-1).Concat(new[]{mid}).Concat(right.Skip(1)).ToArray();
                if(pieces.Length>180)continue;
                ways[j][2]=pieces;ways.RemoveAt(i);break;
            }
        }
        if(finePen){
            if(ways.Sum(t=>((double[][])t[2]).Length)<unit*.10)return;
            streets.Clear();fineNetwork=true;
        }
        if(finePen)MeetForks(ways,l,w,h);
        if(blue)JoinCrossings(ways,l,w,h);
        foreach(var a in ways){
            var pts=(double[][])a[2];
            if(pts.Length>128||finePen&&pts.Length>3)
                a[2]=QuickTrace.Reduce(pts.ToList(),Math.Max(.055,100.0/unit),128);
        }
        streets.AddRange(ways);
        foreach(var a in ways)streets.Add(new object[]{"#F1E1BE",R(D(a[1])*.81),a[2]});
    }
    // Join only close tips with actual strokes on both sides of the gap.
    // Do not create an inferred street between separate groups of buildings.
    void JoinCrossings(List<object[]> ways,byte[] l,int w,int h){
        int joinLimit=fineNetwork?3*ways.Count:32;
        var links=new List<object[]>();
        foreach(var a in ways){
            var pts=(double[][])a[2];double width=D(a[1])*w/W;
            foreach(int end in new[]{0,pts.Length-1}){
                var p=pts[end];var q=pts[end==0?2:end-2];
                double vx=(p[0]-q[0])*w,vy=(p[1]-q[1])*h;
                double span=Math.Sqrt(vx*vx+vy*vy);
                double best=width*(fineNetwork?12.5:5.75);double[] other=null;
                foreach(var b in ways){
                    if(a==b)continue;
                    foreach(var t in (double[][])b[2]){
                        double x=(t[0]-p[0])*w*.01,y=(t[1]-p[1])*h*.01;
                        double r=Math.Sqrt(x*x+y*y);
                        if(r>=best)continue;
                        if(r>width*.85&&x*vx+y*vy<(r>width*4.65&&fineNetwork?.83:.28)*r*span)continue;
                        best=r;other=t;
                    }
                }
                if(other==null||best<width*(fineNetwork?.22:.38))continue;
                double dx=(other[0]-p[0])*w*.01/best,dy=(other[1]-p[1])*h*.01/best;
                int left=0,right=0;
                for(int j=1;j<12;j++){
                    double u=p[0]*w*.01+dx*best*j/12,v=p[1]*h*.01+dy*best*j/12;
                    for(int k=-1;k<=1;k+=2){
                        for(double dist=width*.18;dist<=width*1.08;dist+=.69){
                            int x=(int)Math.Round(u-k*dy*dist),y=(int)Math.Round(v+k*dx*dist);
                            if((uint)x<w&&(uint)y<h&&l[x+y*w]<194){
                                if(k<0)left++;else right++;break;
                            }
                        }
                    }
                }
                // Longer continuations need line evidence on BOTH margins almost everywhere.
                if(best>width*4.65&&fineNetwork&&Math.Min(left,right)<10)continue;
                if(left+right<9||best>width*2.2&&Math.Min(left,right)<4){
                    if(!fineNetwork||best>width*2.5||Math.Max(left,right)<5)continue;
                }
                if(links.Any(x=>((double[][])x[2])[0]==other&&((double[][])x[2])[1]==p))continue;
                links.Add(new object[]{a[0],a[1],new[]{p,other}});
                if(links.Count+ways.Count>=joinLimit)break;
            }
            if(links.Count+ways.Count>=joinLimit)break;
        }
        if(!fineNetwork){ways.AddRange(links);return;}
        // Put the short extension into its parent line instead of emitting
        // an extra pair of objects for every junction.
        var tails=new Dictionary<double[],double[]>();
        foreach(var a in links){var p=(double[][])a[2];tails[p[0]]=p[1];}
        foreach(var a in ways){
            var p=(double[][])a[2];double[] head,tail;
            tails.TryGetValue(p.First(),out head);tails.TryGetValue(p.Last(),out tail);
            if(head==null&&tail==null)continue;
            var list=p.ToList();
            if(head!=null)list.Insert(0,head);
            if(tail!=null)list.Add(tail);
            a[2]=list.ToArray();
        }
    }
 }
}
