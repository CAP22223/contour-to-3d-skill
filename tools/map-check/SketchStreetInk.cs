// Road widths and directions come from repeated sections across paired pen lines.
using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    sealed class Band {
        public double x,y,size;
        public Band(double u,double v,double d){x=u;y=v;size=d;}
    }
    sealed class Street {
        public double[] a,b;
        public double span;
        public int links;
        public double[][] Points {get{return new[]{a,b};}}
    }
    readonly List<Street> drawnRoads=new List<Street>();
    readonly List<Street> roadTips=new List<Street>();
    readonly Dictionary<double[][],object[]> streetNames=new Dictionary<double[][],object[]>();
    static double Middle(IEnumerable<double> values){
        var a=values.OrderBy(x=>x).ToArray();return a[a.Length/2];
    }
    // Fit in raster coordinates. Each section needs neutral shading BETWEEN
    // its edges and lighter paper beyond. A hollow rectangle is insufficient.
    void FindBands(byte[] grey,byte[] tone,int w,int h,string[][] ops){
        int unit=Math.Min(w,h);
        var excluded=ops.Where(q=>In(q[0],"忽略框","场框","水框","楼框")&&q.Length>=5)
           .Select(q=>RegionBounds(q,q.Length%2==1?1:2)).Where(p=>p!=null).ToArray();
        for(int axis=0;axis<2;axis++){
            bool flip=axis==1;int count=flip?h:w,len=flip?w:h,stride=flip?1:w;
            var samples=new List<Band>();
            for(int x=0;x<count;x+=2){
                int k=flip?x*w:x;
                int last=-1;
                for(int t=4;t<len-4;t++){
                    int i=k+t*stride,v=grey[i];
                    if(v>206||v>grey[i-stride]||v>=grey[i+stride]||
                       grey[i-2*stride]-v<18||grey[i+2*stride]-v<18)continue;
                    int s=last;last=t;
                    int gap=t-s;
                    if(s<0||gap<Math.Max(8,unit*.021)||gap>unit*.128)continue;
                    int sum=0,neutral=0;
                    for(int j=s+2;j<t-1;j++){sum+=grey[k+j*stride];neutral+=tone[k+j*stride]&1;}
                    double mid=(double)sum/(gap-3);
                    if(neutral<(gap-3)*.85||mid<122||mid<Math.Max(v,grey[k+s*stride])+21)continue;
                    int flank=Math.Min(8,Math.Min(s,t>=len-8?len-1-t:8));
                    double a=0,b=0;
                    for(int j=2;j<=flank;j++){a+=grey[k+(s-j)*stride];b+=grey[k+(t+j)*stride];}
                    a/=flank-1;b/=flank-1;
                    if(Math.Max(a,b)<mid+8||Math.Min(a,b)<mid-7||(a+b)*.5<mid+6)continue;
                    double y=(t+s)*.5;
                    if(excluded.Any(c=>c.Encloses((flip?y:x)*100/w,(flip?x:y)*100/h)))continue;
                    samples.Add(new Band(x,y,gap));
                }
            }
            if(samples.Count<unit*.056||samples.Count>count*3)continue;
            for(int f=0;f<8;f++){
                var set=StrongBand(samples,unit);
                if(set==null)break;
                var keys=new HashSet<Band>(set);samples.RemoveAll(z=>keys.Contains(z));
                double sx=set.Average(p=>p.x),sy=set.Average(p=>p.y);
                double slope=set.Sum(p=>(p.x-sx)*(p.y-sy))/set.Sum(p=>Sq(p.x-sx));
                double d=Middle(set.Select(p=>p.size)),start=set.First().x,end=set.Last().x;
                if(end-start<Math.Max(unit*.21,d*3.3)||set.Count<(end-start)*.198||
                   set.Average(p=>Math.Abs(p.y-sy-(p.x-sx)*slope))>Math.Max(1.7,d*.095))continue;
                if(start<d*.74||start<d*1.26&&sy-sx*slope<d*.53)start=0;
                if(count-end<d*.74||count-end<d*1.26&&sy+(count-sx)*slope<d*.53)end=count;
                Func<double,double[]> pt=t=>{
                    double y=sy+(t-sx)*slope+.5;
                    return new[]{Clamp(100*(flip?y:t)/w,0,100),Clamp(100*(flip?t:y)/h,0,100)};
                };
                drawnRoads.Add(new Street{a=pt(start),b=pt(end),span=d*100/w/Math.Sqrt(1+slope*slope)});
            }
            // A short access spur needs both pencil borders all the way to
            // a proven junction. A short isolated line is never a street.
            foreach(var a in samples){
                var seq=new List<Band>{a};Band last=a;
                foreach(var b in samples){
                    if(b.x<=last.x)continue;
                    if(b.x-last.x>3)break;
                    if(Math.Abs(b.y-last.y)>2.75||Math.Abs(a.size-b.size)>a.size*.15)continue;
                    seq.Add(b);last=b;
                }
                if(seq.Count<6||last.x-a.x<a.size*.40||last.x-a.x>2.1*a.size||a.size<unit*.035)continue;
                double slope=(last.y-a.y)/(last.x-a.x);
                if(seq.Max(p=>Math.Abs(p.y-a.y-slope*(p.x-a.x)))>1.3)continue;
                Func<Band,double[]> pos=p=>new[]{100*(flip?p.y:p.x)/w,100*(flip?p.x:p.y)/h};
                roadTips.Add(new Street{a=pos(a),b=pos(last),span=100*Middle(seq.Select(p=>p.size))/w/Math.Sqrt(1+slope*slope)});
                if(roadTips.Count>=120)break;
            }
        }
    }
    // Bounded deterministic consensus; gaps for street names and crossings.
    static List<Band> StrongBand(List<Band> src,int unit){
        if(src.Count<unit*.055)return null;
        int step=1+src.Count/44,best=(int)(unit*.054);List<Band> win=null;
        for(int i=0;i<src.Count;i+=step)for(int j=i+1;j<src.Count;j+=step){
            Band a=src[i],b=src[j];
            if(b.x-a.x<unit*.125||Math.Abs(b.y-a.y)>(b.x-a.x)*1.05||Math.Abs(b.size-a.size)>.38*a.size)continue;
            double m=(b.y-a.y)/(b.x-a.x),d=(a.size+b.size)*.5,eps=Math.Max(2.8,.15*d);
            int hits=0;double prev=-1;List<Band> row=null;
            foreach(Band t in src){
                if(t.x==prev||Math.Abs(t.size-d)>.35*d||Math.Abs(t.y-a.y-m*(t.x-a.x))>eps)continue;
                if(row==null||t.x-prev>Math.Max(.177*unit,2.45*d)){row=new List<Band>();hits=0;}
                row.Add(t);prev=t.x;
                if(++hits>best){best=hits;win=row;}
            }
        }
        return win;
    }
    static double Cross2(double[] p,double[] q){return p[0]*q[1]-p[1]*q[0];}
    static double[] Delta2(double[] a,double[] b){return new[]{a[0]-b[0],a[1]-b[1]};}
    double StreetLen(double[] d){return Math.Sqrt(Sq(d[0])+Sq(d[1]*H/W));}
    bool NearEnd(Street s,double t){
        return Math.Max(-t,t-1)*StreetLen(Delta2(s.a,s.b))<s.span*1.87;
    }
    void JoinStreet(Street s,double t,double[] j){
        s.links++;
        if(t<.5&&t*StreetLen(Delta2(s.a,s.b))<s.span*.48)s.a=j;
        if(t>=.5&&(1-t)*StreetLen(Delta2(s.a,s.b))<s.span*.48)s.b=j;
    }
    void CloseNetwork(){
        // A handwritten street name can interrupt both outlines. Join the two
        // pieces only if both edge pairs extrapolate into the same corridor.
        for(int i=0;i<drawnRoads.Count;i++)for(int j=drawnRoads.Count-1;j>i;j--){
            var a=drawnRoads[i];var b=drawnRoads[j];
            var u=Delta2(a.b,a.a);var v=Delta2(b.b,b.a);
            if(StreetLen(u)<.01||StreetLen(v)<.01||Math.Abs(Cross2(u,v))*H/W>.10*StreetLen(u)*StreetLen(v))continue;
            if(StreetLen(Delta2(a.a,b.b))<StreetLen(Delta2(a.b,b.a))){var hold=b;b=a;a=hold;}
            double span=(a.span+b.span)*.5;
            var gap=Delta2(b.a,a.b);
            if(StreetLen(gap)>span*3.25||Math.Abs(a.span-b.span)>span*.26||
               Math.Max(Math.Abs(Cross2(u,gap))/StreetLen(u),Math.Abs(Cross2(v,gap))/StreetLen(v))*H/W>span*.38)continue;
            drawnRoads[i]=new Street{a=a.a,b=b.b,span=span};drawnRoads.RemoveAt(j);
        }
        for(int i=1;i<drawnRoads.Count;i++)for(int j=0;j<i;j++){
            var a=drawnRoads[i];var b=drawnRoads[j];
            var u=Delta2(a.b,a.a);var v=Delta2(b.b,b.a);var delta=Delta2(b.a,a.a);
            double den=Cross2(u,v);
            if(Math.Abs(den)*H/W<StreetLen(u)*StreetLen(v)*.36||Math.Abs(den)<.001)continue;
            double x=Cross2(delta,v)/den,y=Cross2(delta,u)/den;
            if(!NearEnd(a,x)||!NearEnd(b,y))continue;
            var joint=new[]{a.a[0]+u[0]*x,a.a[1]+u[1]*x};
            if(joint.Any(t=>t<0||t>100))continue;
            JoinStreet(a,x,joint);JoinStreet(b,y,joint);
        }
    }
    double RoadMatch(Street road,double[][] hint){
        var d=Delta2(road.b,road.a);double score=0;
        for(int i=0;i<9;i++){
            double t=(i+.5)/9;
            score+=Math.Min(2.5,Distance(hint,road.a[0]+t*d[0],road.a[1]+t*d[1])/road.span);
        }
        return score/9;
    }
    void ResolveDrawnRoads(){
        if(drawnRoads.Count==0)return;
        int count=streets.Count/2;
        if(count==0&&drawnRoads.Count<2)return;
        var outline=new List<object[]>();var fill=new List<object[]>();
        var skip=new HashSet<double[][]>();var extra=new List<Street>();
        CloseNetwork();
        foreach(var road in drawnRoads){
            var hint=streets.Take(count).Select(l=>(double[][])l[2]).Select(l=>new{line=l,cost=RoadMatch(road,l)})
                .OrderBy(s=>s.cost).FirstOrDefault();
            bool supported=hint!=null&&hint.cost<1.12;
            if(!supported&&(road.links==0||!drawnRoads.Any(s=>s.links>=2)))continue;
            extra.Add(road);
            if(supported)skip.Add(hint.line);
        }
        // A hint can describe a long loop. A single matching side is not
        // permission to discard the rest of the user's path.
        foreach(var line in skip.ToArray()){
            double length=0,covered=0;
            for(int i=1;i<line.Length;i++){
                var p=line[i-1];var v=Delta2(line[i],p);
                double size=StreetLen(v);
                if(size<.001)continue;
                int n=Math.Max(1,(int)Math.Ceiling(size/2));length+=size;
                for(int j=0;j<n;j++){
                    double f=(j+.5)/n;
                    if(extra.Any(road=>Distance(road.Points,p[0]+v[0]*f,p[1]+v[1]*f)<road.span*1.45))covered+=size/n;
                }
            }
            if(covered<.74*length){
                skip.Remove(line);
                extra.RemoveAll(road=>RoadMatch(road,line)<1.12&&!skip.Any(other=>RoadMatch(road,other)<1.12));
            }
        }
        foreach(var main in extra.ToArray())if(main.links>=2){
            var v=Delta2(main.b,main.a);
            foreach(var tip in roadTips.OrderByDescending(t=>StreetLen(Delta2(t.a,t.b)))){
                var u=Delta2(tip.b,tip.a);var delta=Delta2(main.a,tip.a);
                double den=Cross2(u,v);
                if(Math.Abs(den)*H/W<StreetLen(u)*StreetLen(v)*.81||Math.Abs(den)<.001||
                   tip.span>main.span*1.08||tip.span<main.span*.39)continue;
                double x=Cross2(delta,v)/den,y=Cross2(delta,u)/den;
                if(y<.12||y>.88||x>=0&&x<=1)continue;
                double gap=Math.Max(-x,x-1)*StreetLen(u);
                if(gap<main.span*.36||gap>main.span*.85)continue;
                var end=x<0?tip.b:tip.a;
                var begin=new[]{main.a[0]+y*v[0],main.a[1]+y*v[1]};
                if(extra.Any(d=>d!=main&&Distance(d.Points,end[0],end[1])<tip.span))continue;
                extra.Add(new Street{a=begin,b=end,span=tip.span});
            }
        }
        if(count+extra.Count>96){extra.Clear();skip.Clear();}
        if(extra.Count==0)return;
        for(int i=0;i<count;i++){
            if(skip.Contains((double[][])streets[i][2]))continue;
            outline.Add(streets[i]);fill.Add(streets[i+count]);
        }
        int index=outline.Count;
        foreach(var road in extra){
            double width=road.span*W/100;var points=road.Points;
            outline.Add(new object[]{"#AC9676",R(width),points});
            fill.Add(new object[]{"#F1E1BE",R(width*.90),points});
        }
        var lines=outline.Skip(index).Select(r=>(double[][])r[2]).ToList();
        foreach(var p in skip)if(streetNames.ContainsKey(p)){
            var label=streetNames[p];SnapName(label,lines);
            streetNames[lines.OrderBy(line=>Distance(line,D(label[1]),D(label[2]))).First()]=label;
        }
        briefInfo["inkRoads"]=extra.Count;briefInfo["refitPaths"]=skip.Count;
        streets.Clear();streets.AddRange(outline);streets.AddRange(fill);
    }
    // Reconcile after all surface commands, including late manual water and
    // explicit bridges. Keep authored colours and widths on every fragment.
    void ProtectStreetBanks(){
        if(streets.Count==0||trace.Water.Count==0)return;
        var grid=new BankGrid(trace.Water,decks,H/W);
        var outline=new List<object[]>();var fill=new List<object[]>();
        int count=streets.Count/2,adjusted=0,omitted=0;
        for(int i=0;i<count;i++){
            var edge=streets[i];var core=streets[count+i];var path=(double[][])edge[2];
            var dry=grid.Fit(path,D(edge[1])*100/W);
            if(dry.Count!=1||dry[0]!=path)adjusted++;
            foreach(var route in dry){
                if(outline.Count>=96-(count-i-1)){omitted++;break;}
                outline.Add(new object[]{edge[0],edge[1],route});
                fill.Add(new object[]{core[0],core[1],route});
            }
            if(dry.Count>0&&dry[0]!=path&&streetNames.ContainsKey(path))SnapName(streetNames[path],dry);
        }
        if(omitted>0)notes.Add("岸线分段超过道路上限，请缩小范围核对。");
        if(adjusted>0){
            briefInfo["bankCorrections"]=adjusted;
            briefInfo["drySegments"]=outline.Count;
            notes.Add(adjusted+" 条道路与水面冲突，已按岸线调整或截断，过河处请核对桥位。");
        }
        streets.Clear();streets.AddRange(outline);streets.AddRange(fill);
    }
    void SnapName(object[] label,List<double[][]> lines){
        double x=D(label[1]),y=D(label[2]),best=Double.MaxValue;
        foreach(var p in lines)for(int i=1;i<p.Length;i++){
            var a=p[i-1];var d=Delta2(p[i],a);
            double t=Clamp(((x-a[0])*d[0]+(y-a[1])*d[1]*Sq(H/W))/Math.Max(.00001,Sq(d[0])+Sq(d[1]*H/W)),0,1);
            double u=a[0]+d[0]*t,v=a[1]+d[1]*t,s=Sq(x-u)+Sq((y-v)*H/W);
            if(s<best){label[1]=R(u);label[2]=R(v);best=s;}
        }
    }
 }
}
