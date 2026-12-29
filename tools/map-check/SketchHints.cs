// Sparse meaning and endpoints from the reader, geometry from the same input
// raster used by the existing sketch pipeline. Output is native editable data.
using System;
using System.Collections.Generic;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    bool ReadGroundInk {get{return ReadPlanInk||boardMode!=null&&boardMode!="地形"&&colourBrief&&!oblique;}}
    readonly List<string[]> hints2d=new List<string[]>(),derivedWays=new List<string[]>();
    readonly HashSet<double[][]> anchoredWater=new HashSet<double[][]>();
    readonly Dictionary<string[],double[][]> stops=new Dictionary<string[],double[][]>();
    readonly Dictionary<string[],string[]> walkOps=new Dictionary<string[],string[]>();
    void AddChannel(Contour c){
        naturalWater.Add(c);anchoredWater.Add(c.ring);
    }
    void ReadAnchors(List<string[]> ops){
        int n=0;
        foreach(var a in ops.Where(x=>In(x[0],"沿路","水线","区点","径线")).ToArray()){
            bool area=a[0]=="区点";
            Require(boardMode!="地形"&&Op(ops.ToArray(),"彩稿","开")!="关"&&Op(ops.ToArray(),"透视","关")!="开",
                    "位置提示用于平面或混合图，请保留彩稿识别。");
            Require(a.Length%2==0&&a.Length>=(area?4:6)&&a.Length<=(area?50:26),
                    "沿路、径线、水线需要名称和 2 至 12 个点。区点需要地表类别和 1 至 24 个点。");
            if(area)Require(In(a[1],"草地","绿地","沙地","广场"),"区点使用绿地、沙地或广场。");
            if(a[0]=="水线")Require(Op(ops.ToArray(),"水面","自动")!="关","水面关闭时不能指定水线。");
            for(int i=2;i<a.Length;i++)X(a,i);
            int j=a.Length-2;n+=j/2;
            Require(n<=96&&hints2d.Count<24,"每张图最多给 96 个位置提示和 24 组提示。");
            hints2d.Add(a);ops.Remove(a);
            if(a[0]=="沿路"){
                var move=new[]{"行",a[1],a[2],a[3],a[j],a[j+1],"1","1","24","人","1.9"};
                ops.Add(move);
                walkOps.Add(a,move);
                stops.Add(move,Enumerable.Range(0,(j-4)/2).Select(k=>new[]{X(a,k*2+4),X(a,k*2+5)}).ToArray());
            }
        }
    }
    string[][] WithPaths(string[][] ops){
        if(hints2d.Count==0)return ops;
        Require(briefInfo.ContainsKey("geometry"),"原图不适合直接循迹。请用平面图或明确写出轮廓。");
        return ops.Concat(derivedWays).ToArray();
    }
    // For a pair of rough anchors compare a narrow family of cross sections.
    // A marking can drift between anchors, but cannot jump to a remote feature.
    sealed class PaperField {
        public int w,h,unit;
        public byte[] luminance,blue,edge;
        public int At(double x,double y){
            int u=(int)Math.Round(x),v=(int)Math.Round(y);
            return u>=0&&u<w&&v>=0&&v<h?u+w*v:-1;
        }
        public double[] Pos(double x,double y){
            return new[]{R(Clamp(100*(x+.5)/w,0,100)),R(Clamp(100*(y+.5)/h,0,100))};
        }
        public void Edges(byte[] hue){
            edge=new byte[w*h];int r=Math.Max(2,unit/136);
            int[] axes={1,w,w-1,w+1};
            for(int y=r;y<h-r;y++)for(int i=y*w+r;i<(y+1)*w-r;i++){
                int value=0;
                foreach(int step in axes){
                    int d=r*step;
                    value=Math.Max(value,Math.Min(luminance[i-d],luminance[i+d])-luminance[i]);
                }
                // Suppress coloured hatching. Retain hard pencil boundaries.
                if(hue[i]==4)value-=15;
                edge[i]=(byte)Math.Max(0,Math.Min(255,value));
            }
        }
        double Lane(double x,double y,double nx,double ny){
            int k=At(x,y);if(k<0)return -6;
            double l=0,r=0,best=0;
            int radius=Math.Max(4,(int)(unit*.023));
            for(int d=2;d<=radius;d++){
                int i=At(x+nx*d,y+ny*d),j=At(x-nx*d,y-ny*d);
                if(i<0||j<0)break;
                double p=Math.Max(edge[i],(luminance[k]-luminance[i])*.86);
                double q=Math.Max(edge[j],(luminance[k]-luminance[j])*.86);
                best=Math.Max(best,Math.Min(p,q));
                best=Math.Max(best,Math.Min(l,q)*.83);best=Math.Max(best,Math.Min(r,p)*.83);
                l=p;r=q;
            }
            return Math.Min(1.4,best/19)-Math.Min(1,edge[k]/18.0)-(blue!=null&&blue[k]!=0?.7:0);
        }
        public List<double[]> Follow(double[] p,double[] q,bool water,out int hits,out int gap,out int samples){
            double sx=p[0]*w*.01-.5,sy=p[1]*h*.01-.5,dx=(q[0]-p[0])*w*.01,dy=(q[1]-p[1])*h*.01;
            double len=Math.Max(.0001,Math.Sqrt(dx*dx+dy*dy)),nx=-dy/len,ny=dx/len;
            int steps=(int)Math.Max(2,Math.Ceiling(len/1.55)),half=(int)Math.Min(unit*(water?.115:.065),len*.31+2);
            int span=half*2+1,end=half;
            var prev=new double[span];var next=new double[span];
            var back=new short[span*(steps+1)];var strength=new bool[back.Length];
            for(int j=0;j<span;j++)prev[j]=-.18*Sq(j-half);
            for(int i=0;i<=steps;i++){
                double t=(double)i/steps,x=sx+dx*t,y=sy+dy*t;
                for(int j=0;j<span;j++){
                    double d=j-half,u=x+d*nx,v=y+d*ny;
                    int k=At(u,v);double reward;
                    if(k<0)reward=-8;
                    else if(!water)reward=Lane(u,v,nx,ny);
                    else reward=blue[k]>=2?2.6:blue[k]>0?1.65:0;
                    int id=i*span+j;
                    strength[id]=reward>(water?1.25:.45);
                    int a=Math.Max(0,j-3);double best=-1e20;
                    for(int z=a;z<=Math.Min(j+3,span-1);z++){
                        double m=prev[z]-.17*Sq(j-z);
                        if(m>best){best=m;back[id]=(short)z;}
                    }
                    next[j]=best+reward-Sq(d/Math.Max(half,1))*(water?.56:.75);
                }
                var tmp=prev;prev=next;next=tmp;
            }
            if(water)for(int j=0;j<span;j++)if(prev[j]-.14*Sq(j-half)>prev[end]-.14*Sq(end-half))end=j;
            var line=new List<double[]>();int skip=0;gap=hits=0;samples=steps+1;
            for(int i=steps;i>=0;i--){
                double t=(double)i/steps;int id=i*span+end;
                line.Add(Pos(sx+dx*t+nx*(end-half),sy+dy*t+ny*(end-half)));
                if(strength[id]){hits++;skip=0;}else gap=Math.Max(gap,++skip);
                end=back[id];
            }
            line.Reverse();
            // Reject isolated lettering peaks without erasing true bends.
            var copy=line.ToArray();
            for(int i=1;i<steps;i++){
                int r=Math.Min(Math.Min(i,steps-i),water?2:4);
                double x=0,y=0;
                for(int j=i-r;j<=i+r;j++){x+=copy[j][0];y+=copy[j][1];}
                line[i]=new[]{R(x/(2*r+1)),R(y/(2*r+1))};
            }
            if(!water){line[0]=p;line[line.Count-1]=q;}
            return line;
        }
    }
    // One polygon per continuous piece. Never use a colour box around a bend.
    Contour Strip(List<double[]> path,int w,int h){
        var line=QuickTrace.Reduce(path,.44,38);var sides=new List<double[]>();
        double width=Math.Max(1.6,Math.Min(w,h)*.0046);
        foreach(int sign in new[]{1,-1}){
            for(int t=0;t<line.Length;t++){
                int k=sign>0?t:line.Length-1-t;
                var a=line[Math.Max(0,k-1)];var b=line[Math.Min(line.Length-1,k+1)];
                double x=(b[0]-a[0])*w,y=(b[1]-a[1])*h,dist=Math.Max(1e-8,Math.Sqrt(x*x+y*y));
                sides.Add(new[]{R(Clamp(line[k][0]-sign*100*y/dist*width/w,0,100)),R(Clamp(line[k][1]+sign*100*x/dist*width/h,0,100))});
            }
        }
        return GroundPlot(sides.ToArray(),true,80);
    }
    // Find the enclosed cells once for all the seeds. The smaller second
    // closing radius preserves narrow gaps between adjacent plots.
    static bool[] Spread(bool[] ink,int w,int h,int radius,int[] buf){
        for(int y=0;y<h;y++){
            int n=0;
            for(int x=-radius;x<w;x++){
                if(x+radius<w&&ink[y*w+x+radius])n++;
                if(x>radius&&ink[y*w+x-radius-1])n--;
                if(x>=0)buf[y*w+x]=n;
            }
        }
        var wide=new bool[ink.Length];
        for(int x=0;x<w;x++){
            int n=0;
            for(int y=-radius;y<h;y++){
                if(y+radius<h)n+=buf[(y+radius)*w+x];
                if(y>radius)n-=buf[(y-radius-1)*w+x];
                if(y>=0)wide[y*w+x]=n>0;
            }
        }
        return wide;
    }
    void SeedPlots(PaperField f,int[] buf,Contour[] skip,List<J> audit){
        int w=f.w,h=f.h;
        var cells=new List<Contour>();
        foreach(int level in new[]{11,17}){
            var ink=new bool[w*h];
            for(int i=0;i<ink.Length;i++)ink[i]=f.edge[i]>=level;
            var barrier=Spread(ink,w,h,Math.Max(1,f.unit/(level==11?177:235)),buf);
            // Peel off the outside, then coalesce enclosed areas to ignore text.
            int head=0,tail=0;
            Action<int> offer=i=>{if(!barrier[i]){buf[tail++]=i;barrier[i]=true;}};
            for(int y=0;y<h;y++){offer(y*w);offer(y*w+w-1);}
            for(int x=0;x<w;x++){offer(x);offer(x+w*(h-1));}
            while(head<tail){
                int i=buf[head++];int x=i%w;
                if(x>0)offer(i-1);if(x<w-1)offer(i+1);
                if(i>=w)offer(i-w);if(i<w*(h-1))offer(i+w);
            }
            for(int i=0;i<ink.Length;i++)ink[i]=!barrier[i];
            var inner=Spread(ink,w,h,Math.Max(1,f.unit/255),buf);
            foreach(var ring in QuickTrace.Shorelines(inner,w,h,.68)){
                var c=GroundPlot(ring,true,112);
                if(c==null||c.area<.0013||c.area>.35||c.area*10000<BriefSize(c)*.27||
                    c.left<=.05||c.top<=.05||c.right>=99.95||c.bottom>=99.95||
                    skip.Any(v=>BriefOverlap(c,v)>0&&InsideFill(c,v)>.28))continue;
                cells.Add(c);
            }
        }
        var taken=new List<Contour>();int missed=0;
        foreach(var q in hints2d.Where(t=>t[0]=="区点")){
            int matched=0;
            for(int j=2;j<q.Length;j+=2){
                double x=X(q,j),y=X(q,j+1);
                var c=cells.Where(p=>p.Near(x,y,2.6)).Select(p=>new{p,
                    score=(p.Encloses(x,y)?0:WallDistance(p,x,y,H/W)+1.15)+.018*Math.Sqrt(
                        Sq(p.X-x)+Sq((p.Y-y)*H/W))-.12*Math.Min(.9,p.area*10000/BriefSize(p))})
                    .Where(v=>v.score<3.8).OrderBy(v=>v.score).Select(v=>v.p).FirstOrDefault();
                if(c==null||paintedAreas.Count>=48){missed++;continue;}
                matched++;
                if(taken.Any(t=>t==c||BriefOverlap(t,c)>0&&(InsideFill(t,c)>.62||InsideFill(c,t)>.62)))continue;
                string color=q[1]=="广场"?"#DED6C8":q[1]=="沙地"?"#E7CB98":taken.Count%2==0?"#B4CF69":"#589B61";
                paintedAreas.Add(new object[]{color,c.ring});taken.Add(c);
                shapes.RemoveAll(a=>!a.used&&a.ring!=null&&BriefOverlap(a,c)>0&&InsideFill(a,c)>.6&&
                    InsideFill(c,a)>.50&&!skip.Any(s=>BriefOverlap(s,a)>0&&InsideFill(a,s)>.25));
            }
            audit.Add(new J{{"kind","区点"},{"seeds",(q.Length-2)/2},{"matched",matched},{"plots",taken.Count}});
        }
        if(missed>0)notes.Add(missed+" 个地表提示附近没有可信的闭合边界，保留原有底图判断。");
    }
    // Outlets have to start at a confirmed body. Collect thin pieces using a
    // short dilation for grouping only; the geometry uses the original ink.
    void OutletPieces(PaperField f,int[] buf,Contour[] basins,Contour[] skip,byte[] hue,string[] types){
        if(basins.Length==0)return;
        int w=f.w,h=f.h,n=w*h,unit=f.unit;
        var candidates=new bool[n];
        for(int i=0;i<n;i++)if(f.blue[i]>0&&(types[hue[i]]==null||types[hue[i]]=="水")){
            double x=(i%w+.5)*100/w,y=(i/w+.5)*100/h;
            if(!skip.Any(t=>t.Near(x,y,0)&&t.Encloses(x,y))&&
                !basins.Any(t=>t.Near(x,y,.5)&&(t.Encloses(x,y)||WallDistance(t,x,y,(double)h/w)<.46)))candidates[i]=true;
        }
        var body=Spread(candidates,w,h,Math.Max(1,unit/138),buf);
        var parts=new List<int[]>();int[] dir={1,-1,w,-w};
        Func<int,int,double> dist=(a,b)=>Math.Sqrt(Sq(a%w-b%w)+Sq(a/w-b/w));
        Func<int,double[]> coord=i=>f.Pos(i%w,i/w);
        for(int k=0;k<n&&parts.Count<128;k++)if(body[k]){
            int count=1,pen=0,strong=0,a=-1,b=-1;
            buf[0]=k;body[k]=false;
            for(int j=0;j<count;j++){
                int i=buf[j];
                if(candidates[i]){if(a<0)a=i;pen++;if(f.blue[i]==2)strong++;}
                foreach(int d in dir){
                    int v=i+d;if(v<0||v>=n||!body[v]||Math.Abs(v%w-i%w)>1)continue;
                    buf[count++]=v;body[v]=false;
                }
            }
            if(pen<unit*.03||strong<pen*.18)continue;
            for(int sweep=0;sweep<2;sweep++){
                b=a;double most=0;
                for(int i=0;i<count;i++)if(candidates[buf[i]]){
                    double d=dist(b,buf[i]);if(d>most){most=d;a=buf[i];}
                }
            }
            double length=dist(a,b),width=pen/length;
            if(length<.036*unit||width<.65||width>unit*.019||length<6.5*width)continue;
            var start=coord(a);var end=coord(b);
            if(naturalWater.Any(t=>t.Encloses(start[0],start[1])&&t.Encloses(end[0],end[1])))continue;
            parts.Add(new[]{a,b});
        }
        var reached=new List<int[]>();int added=0;
        for(int pass=0;pass<10&&added<12;pass++){
            int before=added;
            foreach(var pair in parts){
                if(reached.Contains(pair))continue;
                double length=dist(pair[0],pair[1]);
                bool linked=false,continuation=false;
                foreach(int i in pair){
                    var p=coord(i);int j=pair[0]+pair[1]-i;
                    if(length>.057*unit&&basins.Any(t=>WallDistance(t,p[0],p[1],(double)h/w)*.01*w<.039*unit)){
                        linked=true;break;
                    }
                    foreach(var r in reached)foreach(int v in r){
                        int z=r[0]+r[1]-v;double gap=dist(i,v);
                        if(gap<.063*unit&&gap<.84*Math.Min(length,dist(v,z))&&
                           dist(v,j)>.90*length+gap*.24&&dist(i,z)>.90*dist(z,v)+gap*.24){
                            linked=true;
                            double dot=((j%w-i%w)*(i%w-v%w)+(j/w-i/w)*(i/w-v/w));
                            if(dot>gap*length*.85)continuation=true;
                        }
                    }
                }
                if(!linked)continue;
                int ok,breaks,m;
                var path=f.Follow(coord(pair[0]),coord(pair[1]),true,out ok,out breaks,out m);
                if(ok<.49*m||breaks>Math.Max(5,m*.30)||path.Any(x=>skip.Any(s=>s.Encloses(x[0],x[1]))))continue;
                var c=Strip(path,w,h);
                if(c==null||c.ring.Length<=4&&!continuation||skip.Any(t=>InsideFill(c,t)>.13))continue;
                if(naturalWater.Count>=Math.Max(0,23-basins.Length))break;
                reached.Add(pair);
                if(naturalWater.Any(t=>BriefOverlap(t,c)>0&&(InsideFill(c,t)>.50||
                   path.Count(x=>t.Encloses(x[0],x[1]))>.45*path.Count)))continue;
                AddChannel(c);added++;
            }
            if(before==added)break;
        }
        if(added!=0)briefInfo["outletPieces"]=added;
    }
    // On a sketch a shoreline is usually approximate. Keep exact destinations
    // for explicit moves and permit alternatives only at a new tributary mouth.
    Func<double,double,bool> BankTargets(double x,double y){
        if(anchoredWater.Count==0)return null;
        double scale=H/W;
        if(!anchoredWater.Any(poly=>WallDistance(new Contour{ring=poly},x,y,scale)<2.1))return null;
        var pond=wetPlots.Where(t=>!anchoredWater.Contains(t.ring)&&t.ring!=null&&t.area>.001)
            .OrderBy(t=>WallDistance(t,x,y,scale)).FirstOrDefault();
        if(pond==null)return null;
        double dist=WallDistance(pond,x,y,scale);
        if(dist>3.5)return null;
        return (u,v)=>!pond.Encloses(u,v)&&WallDistance(pond,u,v,scale)<=Math.Max(.9,dist+.35);
    }
    void ResolveAnchors(string[][] ops,byte[] grey,byte[] tint,byte[] hue,string[] types,int w,int h,int[] queue){
        if(hints2d.Count==0&&tint==null)return;
        var f=new PaperField{w=w,h=h,unit=Math.Min(w,h),luminance=grey,blue=tint};
        var skip=ops.Where(a=>In(a[0],"楼框","装饰","忽略框","占地")&&a.Length>=5)
            .Select(q=>RegionBounds(q,q.Length%2==1?1:2)).Where(c=>c!=null).ToArray();
        if(tint!=null&&!hints2d.Any(a=>a[0]=="水线")){
            var basins=ops.Where(a=>a[0]=="水框"&&(a.Length==5||a.Length==6))
                .Select(a=>RegionBounds(a,a.Length-4)).Where(c=>c!=null).SelectMany(c=>ShoreMatch(c))
                .Where(a=>a.area>.0011).Distinct().ToArray();
            OutletPieces(f,queue,basins,skip,hue,types);
        }
        if(hints2d.Count==0)return;
        if(hints2d.Any(a=>a[0]=="水线"))Require(f.blue!=null,"水线需要短边足够清晰的原图。");
        f.Edges(hue);
        var audit=new List<J>();briefInfo["geometry"]=audit;
        PrepareWalks(f,ops,skip,hue);
        foreach(var a in hints2d.Where(q=>q[0]!="区点")){
            if(a[0]=="沿路"&&SourceWalk(a,ops,audit))continue;
            bool water=a[0]=="水线";int found=0,total=0,interpolated=0;
            var pts=new List<double[]>();
            for(int j=2;j<a.Length-2;j+=2){
                var p=new[]{X(a,j),X(a,j+1)};var q=new[]{X(a,j+2),X(a,j+3)};
                if(p[0]==q[0]&&p[1]==q[1])continue;
                int hit,gap,n;
                var path=f.Follow(p,q,water,out hit,out gap,out n);
                found+=hit;total+=n;
                if(water){
                    if(hit<n*.40||gap>Math.Max(7,Math.Min(n*.52,f.unit*.080))){interpolated++;continue;}
                    var part=Strip(path,w,h);
                    if(part==null||naturalWater.Count>=20||skip.Any(s=>InsideFill(part,s)>.14)||path.Any(x=>skip.Any(s=>s.Encloses(x[0],x[1])))){interpolated++;continue;}
                    if(!naturalWater.Any(s=>InsideFill(part,s)>.65)&&!shores.Any(s=>InsideFill(part,s)>.78))AddChannel(part);
                }else{
                    if(hit<n*.33||gap>Math.Max(10,n*.67)){path=new List<double[]>{p,q};interpolated++;}
                    pts.AddRange(pts.Count==0?path:path.Skip(1));
                }
            }
            if(!water&&pts.Count>1){
                var way=new List<string>{"路经",a[0]=="沿路"?"-":a[1]};
                foreach(var p in QuickTrace.Reduce(pts,.53,58)){way.Add(Fmt(p[0]));way.Add(Fmt(p[1]));}
                derivedWays.Add(way.ToArray());
            }
            if(interpolated>0)notes.Add(a[1]+(water?" 有 "+interpolated+" 段缺少连续水色或与建筑冲突，未补画。":" 有 "+interpolated+" 段路缘不清，按提示点示意连接。"));
            audit.Add(new J{{"kind",a[0]},{"seeds",(a.Length-2)/2},{"support",found},{"samples",total},{"uncertain",interpolated}});
        }
        if(hints2d.Any(a=>a[0]=="区点"))SeedPlots(f,queue,skip,audit);
    }
 }
}
