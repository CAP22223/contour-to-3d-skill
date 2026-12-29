// A small, opt-in sketch vocabulary; never used on the survey/DEM or live-map path.
using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Globalization;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickTrace {
    public double[] LongestLine(double[] start){
        var line=chains.Where(c=>c.Count>=4).OrderByDescending(c=>c.Count).FirstOrDefault();
        double mx=100.0/Math.Max(1,iw-1),my=100.0/Math.Max(1,ih-1);
        if(start!=null){
            double d=Double.PositiveInfinity;
            foreach(var row in chains){
                double s=Math.Min(row.First().Dist(start[0]/mx,start[1]/my),row.Last().Dist(start[0]/mx,start[1]/my));
                if(s<d){d=s;line=row;}
            }
            if(d>Math.Max(iw,ih)*.115)return null;
        }
        if(line==null)return null;
        var a=line.First();var b=line.Last();
        bool guess=ReverseLine(line);
        bool flip=start==null?guess:a.Dist(start[0]/mx,start[1]/my)>b.Dist(start[0]/mx,start[1]/my);
        if(!Directed||guess!=flip)a.Tip=b.Tip=null;
        else if(flip)b.Tip=null;else a.Tip=null;
        if(flip){var tmp=a;a=b;b=tmp;}
        // A nearby letter may extend the first dash. Prefer an explicit
        // start inside the first two strokes only if it fits markedly better.
        if(start!=null&&line.Count>=6){
            double px=start[0]/mx,py=start[1]/my;
            var near=line[flip?line.Count-2:1];
            if(near.Dist(px,py)<a.Dist(px,py)*.55&&near.Dist(px,py)<near.Dist(a.X,a.Y)*.55)a=near;
        }
        return new[]{a.X*mx,a.Y*my,b.X*mx,b.Y*my};
    }
 }
 sealed partial class QuickPlan {
    bool school,autoInk,sketch;
    // Draw in field coordinates first. A long diagonal track can have an
    // almost square image bounding box, which must not control its radii.
    Func<double[],double[]> FieldPlane(Contour site,out Contour local){
        local=site;
        if(!angledSites.Contains(site))return null;
        var p=site.ring;
        Func<int,int,double> len=(i,j)=>Math.Sqrt(Sq((p[i][0]-p[j][0])*W)+Sq((p[i][1]-p[j][1])*H));
        double w=(len(0,1)+len(3,2))/(2.0*W),h=(len(0,3)+len(1,2))/(2.0*H);
        if(w<.01||h<.01)return null;
        // Project the unit square onto the four ground points. GroundPlot
        // already checked convexity. Parallel edges yield an affine map.
        double ax=p[1][0]-p[2][0],ay=p[1][1]-p[2][1],bx=p[3][0]-p[2][0],by=p[3][1]-p[2][1];
        double dx=p[0][0]-p[1][0]+p[2][0]-p[3][0],dy=p[0][1]-p[1][1]+p[2][1]-p[3][1];
        double det=ax*by-ay*bx;
        if(Math.Abs(det)<1e-8)return null;
        double g=(dx*by-dy*bx)/det,k=(ax*dy-ay*dx)/det;
        local=new Contour{right=w,bottom=h};
        return pt=>{
            double u=Math.Min(1,Math.Max(0,pt[0]/w)),v=Math.Min(1,Math.Max(0,pt[1]/h));
            double d=1+g*u+k*v;
            for(int i=0;i<2;i++)
                pt[i]=R(((1-u-v)*p[0][i]+u*(1+g)*p[1][i]+v*(1+k)*p[3][i])/d);
            return pt;
        };
    }
    // Shallow edge pixels of blue pencil marks can pass the blue threshold.
    // Retain broad fills and long streams; reject short non-filled marks only
    // in opt-in sketch mode. The measured-map and raw-mask paths are unchanged.
    static bool InkFragment(double[][] polygon){
        double x0=100,y0=100,x1=0,y1=0,twice=0;
        var prev=polygon.Last();
        foreach(var p in polygon){
            x0=Math.Min(x0,p[0]);x1=Math.Max(x1,p[0]);
            y0=Math.Min(y0,p[1]);y1=Math.Max(y1,p[1]);
            twice+=prev[0]*p[1]-p[0]*prev[1];prev=p;
        }
        double dx=x1-x0,dy=y1-y0;
        return Math.Max(dx,dy)<=8&&Math.Abs(twice)<dx*dy*.84&&Math.Abs(twice)<14;
    }
    string quality="标准";
    int garden,autoHouses,unresolved;
    readonly List<Contour> shapes=new List<Contour>();
    readonly List<object[]> paintedAreas=new List<object[]>();
    readonly List<int> extras=new List<int>();
    readonly List<double[]> avoid=new List<double[]>();
    readonly List<object> picked=new List<object>();
    static string Fmt(double n){return R(n).ToString(CultureInfo.InvariantCulture);}
    static string[] OutlineArgs(Contour c,string name,double height,string command){
        return new[]{command,name,Fmt(height)}.Concat(c.ring.SelectMany(p=>p.Select(Fmt))).ToArray();
    }
    static string Op(string[][] ops,string key,string defaultChoice){
        var a=ops.LastOrDefault(o=>o[0]==key);
        return a==null?defaultChoice:a[1];
    }
    void SketchOptions(string[][] ops,bool hasImage){
        var room=Op(ops,"课堂","关");
        Require(In(room,"开","关","自动"),"课堂 开/关/自动");
        school=room!="关";
        var mode=Op(ops,"草图",room=="自动"||ops.Any(v=>Annotation(v[0]))?"自动":ops.Any(a=>a[0]=="框"||a[0]=="同类"||SurfaceType(a[0]))?"指定":"关");
        Require(In(mode,"指定","自动","关"),"草图 自动/指定/关");
        autoInk=mode=="自动";sketch=mode!="关";
        Require(!sketch||hasImage,"草图需要一张 PNG 或 JPEG。纯文字用 课堂 开。");
        Require(!sketch||Op(ops,"识别","开")!="关","草图模式与识别关闭冲突。");
        quality=Op(ops,"品质",fine?"精细":"标准");
        Require(In(quality,"草模","快速","标准","精细"),"品质 草模/快速/标准/精细");
        string greenery=Op(ops,"配景","关");
        Require(In(greenery,"少","开","适中","关"),"配景 关/少/适中");
        NoGarden=ops.Any(a=>a[0]=="配景"&&a.Length==2&&a[1]=="关");
        garden=greenery=="关"?0:greenery=="少"?8:18;
        bool simple=quality=="草模";
        if(simple)garden=0;
        if(!simple&&(sketch&&quality!="快速"||garden>0)||ops.Any(a=>In(a[0],"灯","椅","水塔")||a[0]=="同类"))fine=true;
    }
    // One interior point assigns meaning to a hand-drawn boundary. The same
    // ring feeds height, water exclusion, rendering and the source comparison.
    static bool SurfaceType(string key){return In(key,"水池","水域","草地","广场","沙地","操场");}
    void UseSurface(Contour c,string key,string name){
        bool water=key=="水池"||key=="水域";
        // Small coloured marks and hatching inside a confirmed region belong
        // to that region. Do not allow them to create additional water bodies.
        trace.Water.RemoveAll(poly=>!anchoredWater.Contains(poly)&&poly.All(p=>c.Near(p[0],p[1],.75))&&
            (c.Encloses(poly.Average(p=>p[0]),poly.Average(p=>p[1]))||poly.Count(p=>c.Encloses(p[0],p[1]))>poly.Length/2));
        if(water){
            if(trace.Water.Count>=24){unresolved++;Record(c,"水域超限");return;}
            trace.Water.Add(c.ring);
        }else{
            if(paintedAreas.Count>=48){unresolved++;Record(c,"区域超限");return;}
            string color=key=="草地"?"#A2CA75":key=="沙地"?"#EDD099":key=="操场"?"#BE7954":"#E4CDAA";
            paintedAreas.Add(new object[]{color,c.ring});
            avoid.Add(new[]{c.X,c.Y,Extent(c)*50/W});
        }
        Label(name,c.X,c.Y);Record(c,water?"水域":key);
    }
    // Use a single semantic hint to style a group. Never place on a synthetic grid.
    // A small and a large sample of the same hand-drawn group need not
    // meet the strict threshold directly. Require an intermediate peer,
    // matching fill and aspect, and proximity. Do not grow a chain recursively.
    static double Spread(double a,double b){return Math.Max(a,b)/Math.Min(a,b);}
    static bool Peer(Contour a,Contour b,bool fringe){
        double aw=a.right-a.left,ah=a.bottom-a.top,bw=b.right-b.left,bh=b.bottom-b.top;
        if(Math.Min(Math.Min(aw,ah),Math.Min(bw,bh))<=0||Math.Min(a.area,b.area)<=0)return false;
        double w=Spread(aw,bw),h=Spread(ah,bh),r=Spread(a.area,b.area);
        if(!fringe)return w<=1.45&&h<=1.45&&r<=1.961;
        double A=a.area*(bw*bh),B=b.area*(aw*ah);
        return w<=1.48&&h<=1.48&&r<=2.17&&Spread(aw*bh,bw*ah)<1.21&&
            Math.Min(A,B)>.81*Math.Max(A,B)&&Math.Abs(a.X-b.X)<=4.7*Math.Max(aw,bw)&&
            Math.Abs(a.Y-b.Y)<=4.7*Math.Max(ah,bh);
    }
    void MatchFamily(string[] a,List<string[]> list){
        Require(sketch&&(a.Length==5||a.Length==6),"同类 造型 名 X Y [宽]");
        Require(SurfaceType(a[1])||In(a[1],"篷","树","灯","椅","旗","水塔","楼","柱"),"同类可用篷/树/灯/椅/旗/水塔/楼/柱。");
        double x=X(a,3),y=X(a,4);
        if(colourBrief&&a[1]=="树"){SelectTrees(a,list,x,y);return;}
        var seed=shapes.Where(p=>!p.used&&!p.crossed&&p.Near(x,y,1.2)).OrderBy(p=>p.Encloses(x,y)?p.area:1+Sq(p.X-x)+Sq(p.Y-y)).FirstOrDefault();
        if(seed==null){unresolved++;notes.Add("未匹配同类 "+a[2]+"，请核对样本位置。");return;}
        var colors=a[1]=="篷"?new[]{"红","青","橙","蓝"}:new[]{a[1]=="树"?"绿":a[1]=="椅"?"木":"蓝"};
        var peers=shapes.Where(c=>!c.used&&!c.crossed&&SamePigment(c,seed)&&Peer(c,seed,false)).ToList();
        int n=0;
        foreach(var c in shapes.OrderBy(p=>p==seed?0:1).ThenBy(p=>p.top).ThenBy(p=>p.left)){
            if(c.used||c.crossed||!SamePigment(c,seed))continue;
            if(!peers.Contains(c)&&!(Peer(c,seed,true)&&peers.Any(b=>b!=seed&&Peer(c,b,false))))continue;
            c.used=true;
            if(n>=24||!SurfaceType(a[1])&&!trace.Clear(c.X,c.Y)){unresolved++;Record(c,"待核对");continue;}
            if(SurfaceType(a[1])){UseSurface(c,a[1],n==0?a[2]:"-");n++;continue;}
            double w=Num(a,5,Math.Max(.25,Math.Min(c.right-c.left,(c.bottom-c.top)*H/W)),.15,90);
            list.Add(new[]{a[1],n==0?a[2]:"-",Fmt(c.X),Fmt(c.Y),Fmt(w),colors[n%colors.Length]});
            Record(c,"同类"+a[1]);n++;
        }
    }
    string[][] ExpandSketch(string[][] ops,Image src,bool scan){
        ParseAnnotations(ops);
        if(autoInk&&scan&&src!=null&&boardMode!="地形")ReadNeighborhoods(src,ops);
        if(sketch&&boardMode!="地形"){
            GatherOutlines(src);
            RestoreHalls(src);
            ResolveStreets();
            if(contourActive&&denseAuto&&Text(reliefInfo["source"])=="monochrome"&&masks.Count==0){
                var recovered=SketchRooms(src);
                int first=shapes.Count;
                foreach(var c in recovered){
                    if(shapes.Count>=HouseLimit)break;
                    if(!DistrictFrame(c,0,0,1,1,1,1)&&!shapes.Any(s=>SameSite(c,s)))shapes.Add(c);
                }
                urbanSummary["recovered"]=shapes.Count-first;
            }
        }
        var blue=Op(ops,"水面","自动");
        Require(In(blue,"自动","开","关"),"水面 自动/开/关");
        if(blue=="关")trace.Water.Clear();
        else if(sketch&&blue=="自动")trace.Water.RemoveAll(InkFragment);
        // Classification below also checks the wet mask. Rebuild after ink removal
        // so a rejected pen mark cannot prevent placement on a dry area.
        if(colourBrief){ReadPigment(src,ops);ops=ApplyBrief(WithPaths(ops),src);localBanks=null;KeepOnSheet();}
        if(boardMode=="地形")shapes.Clear();
        if(ReadPlanInk)SettleNames();
        if(sketch||blue=="关")trace.Surfaces(decks);
        var list=new List<string[]>();
        foreach(var a in ops.OrderBy(p=>p[0]=="略"?-1:p[0]=="同类"?1:0)){
            string key=a[0];
            if(Annotation(key)||In(key,"课堂","草图","配景","品质","水面","等高线","点高","线高","等高距"))continue;
            if(key=="略"){
                Require(sketch&&a.Length==3,"略 X Y");
                double x=X(a,1),y=X(a,2);
                foreach(var q in shapes.Where(c=>c.Near(x,y,.75)))q.used=true;
                avoid.Add(new[]{x,y,3.0});continue;
            }
            if(key=="同类"){MatchFamily(a,list);continue;}
            if(SurfaceType(key)){
                Require(sketch&&a.Length==4,"区域名称后给名和内部一点，如 水池 湖 30 50");
                double x=X(a,2),y=X(a,3);
                var c=shapes.Where(p=>!p.used&&!p.crossed&&p.Near(x,y,1.2)).OrderBy(p=>p.Encloses(x,y)?p.area:1+Sq(p.X-x)+Sq(p.Y-y)).FirstOrDefault();
                if(c==null){unresolved++;notes.Add("未匹配"+key+" "+a[1]+"，请检查闭合线与内部点。");continue;}
                c.used=true;UseSurface(c,key,a[1]);continue;
            }
            if(key=="框"){
                Require(sketch&&(a.Length==4||a.Length==5),"框 名 X Y [高度]");
                double x=X(a,2),y=X(a,3);
                var c=shapes.Where(p=>!p.used&&p.Near(x,y,denseAuto?.48:2)).OrderBy(p=>p.Encloses(x,y)?p.area:1+Sq(p.X-x)+Sq(p.Y-y)).FirstOrDefault();
                if(c==null){unresolved++;notes.Add("未匹配外框 "+a[1]+"，可改用轮廓坐标。");continue;}
                c.used=true;
                double high=Num(a,4,DefaultHeight(c),.1,250);
                bool detail=UseDetail(c)&&high<=Extent(c)*.59&&list.Count(o=>o[0]=="主楼")<(quality=="精细"?7:5);
                list.Add(OutlineArgs(c,a[1],high,detail?"主楼":"轮廓"));
                Record(c,"指定");continue;
            }
            if(key=="虚线"){
                Require(a.Length==2||a.Length==3||a.Length==4||a.Length==6,"虚线 名 [人数 秒数 [起X 起Y]]");
                var line=src==null||!scan?null:trace.LongestLine(a.Length==6?new[]{X(a,4),X(a,5)}:null);
                if(line==null){unresolved++;notes.Add("未找到相连的虚线。请核对起点、描深断线或指定路线。");continue;}
                list.Add(new[]{"行",a[1],Fmt(line[0]),Fmt(line[1]),Fmt(line[2]),Fmt(line[3]),"1",
                    Count(a,2,1,12).ToString(),Fmt(Num(a,3,18,2,3600)),"人","2.1"});
                if(a.Length!=6)notes.Add(trace.Directed?"虚线终点按双翼箭头判定，请对照原图。":"图中未找到明确的终点箭头。方向暂按端点位置推定，请在虚线参数中给出起点。");
                continue;
            }
            list.Add(a);
        }
        return list.ToArray();
    }
    double Extent(Contour c){return Math.Max((c.right-c.left)*W,(c.bottom-c.top)*H)/100;}
    double DefaultHeight(Contour c){return Math.Min(26,Math.Max(3,Extent(c)*.23));}
    bool UseDetail(Contour c){
        if(quality=="草模"||quality=="快速"||!fine||faces+3400>30000||forms.Count>=40||put.Count>=100)return false;
        if(Extent(c)<5||c.area<.0034)return false;
        return (quality=="精细"||sketch&&quality=="标准")&&c.ring.Length<=16;
    }
    object[] Record(Contour c,string kind){
        if(captions.Count>0&&In(kind,"立体外框","轮廓","指定","同类楼"))built.Add(c);
        var record=new object[]{kind,c.left,c.top,c.right,c.bottom,c.ring.Length};
        picked.Add(record);return record;
    }
    bool HitsExisting(Contour c){
        if(angledSites.Contains(c)||oblique&&explicitSites.Contains(c)||fillSites.Contains(c)||groupedRoofs.Contains(c))
            return blocks.Concat(solidPads).Any(q=>PlotConflict(c.ring,(double[][])q[2]));
        foreach(var q in put){
            if(c.Near(D(q[1]),D(q[2]),.8))return true;
        }
        foreach(var q in blocks.Concat(solidPads)){
            var points=(double[][])q[2];
            if(c.Near(points.Average(p=>p[0]),points.Average(p=>p[1]),1)||
               c.X>points.Min(p=>p[0])&&c.X<points.Max(p=>p[0])&&c.Y>points.Min(p=>p[1])&&c.Y<points.Max(p=>p[1]))return true;
        }
        foreach(var p in plazas)if(Sq((c.X-p[0])/Math.Max(.01,p[2]*.5))+Sq((c.Y-p[1])/Math.Max(.01,p[3]*.5))<1)return true;
        return groundPaths.Any(q=>Distance((double[][])q[2],c.X,c.Y)<D(q[1])*100/W+1.5);
    }
    bool InkWater(Contour c){
        if(trace.Water.Count==0)return false;
        int total=0,wet=0;
        for(int j=0;j<7;j++)for(int i=0;i<7;i++){
            double x=c.left+(c.right-c.left)*(i+.5)/7,y=c.top+(c.bottom-c.top)*(j+.5)/7;
            if(!c.Encloses(x,y))continue;
            total++;if(!trace.Allowed(x,y))wet++;
        }
        return total>5&&wet>=total*.7;
    }
    // All auto footprints have been accepted as masses before any of them
    // become models. A facade budget cannot veto a neighbouring footprint.
    void FinishSketchRoofs(List<Tuple<Contour,object[],object[]>> eligible){
        int usedDetail=0;
        foreach(var item in eligible){
            var c=item.Item1;
            int limit=quality=="精细"?5:3;
#if CT3_FULL
            if(DetailPlan&&c.area>=.0055)limit=quality=="精细"?7:6;
#endif
            if(usedDetail>=limit||!UseDetail(c))continue;
            var mass=item.Item2;
            FeatureBuilding(OutlineArgs(c,"-",D(mass[0]),"主楼"));
            // The mesh uses local coordinates. Keep its pad in exact plan
            // coordinates for paving, caption matching and coverage checks.
            solidPads[solidPads.Count-1][2]=mass[2];
            blocks.Remove(mass);
            item.Item3[0]="立体外框";
            usedDetail++;
        }
    }
    void PutSketch(){
        if(!sketch)return;
        var eligible=new List<Tuple<Contour,object[],object[]>>();
        var built=new List<Contour>();
        var sorted=shapes.Select(c=>new {c,role=InkRole(c)}).OrderByDescending(x=>x.role==2);
        int unassigned=0;
        foreach(var tag in sorted){
            var c=tag.c;
            if(c.used)continue;
            if(c.crossed){Record(c,"疑似划除");avoid.Add(new[]{c.X,c.Y,Extent(c)*50/W});continue;}
            if(tag.role!=2&&inkMarks.Contains(c)&&!explicitSites.Contains(c))continue;
            if((!autoInk&&!explicitSites.Contains(c))||HitsExisting(c))continue;
            if(InkWater(c)){Record(c,"水域");continue;}
            if(plotFirst&&!explicitSites.Contains(c)&&!captions.Any(q=>NamesFootprint(c,q))){unassigned++;continue;}
            if(!trace.Clear(c.X,c.Y)||!c.ring.All(p=>trace.Clear(p[0],p[1]))||c.area>.38||(c.localArea>0?c.localArea:c.area)<.0016||
               autoHouses>=HouseLimit){Record(c,"待核对");unresolved++;continue;}
            bool detail=tag.role!=1&&UseDetail(c);
            double height=DefaultHeight(c);
            if(urbanSummary!=null&&shapes.Count>=20&&tag.role!=2){
                // Footprint-based massing; no real-world storey count is asserted.
                double heightClass=Math.Cos(Math.Floor(c.X/13)*3.6+Math.Floor(c.Y/19)*1.8);
                height=Math.Round(Math.Max(1.9,height*(.76+.116*heightClass+.064*Math.Sin(57*c.X+c.Y))),3);
            }
            // Check edges before accepting a concave outline. Never move it to fake a fit.
            bool dry=true;
            for(int i=0;i<c.ring.Length&&dry;i++){
                var u=c.ring[i];var v=c.ring[(i+1)%c.ring.Length];
                if(Sq((u[0]-v[0])*W/100)+Sq((u[1]-v[1])*H/100)<Sq(Extent(c)*.014))detail=false;
                for(int j=0;j<=50;j++)
                    if(!trace.Clear(u[0]+(v[0]-u[0])*j*.02,u[1]+(v[1]-u[1])*j*.02)){dry=false;break;}
            }
            if(!dry){Record(c,"待核对");unresolved++;continue;}
            double[][] hole;
            var mass=new object[]{height,tag.role==1?3:0,c.ring};
            if(innerYards.TryGetValue(c,out hole)&&hole.All(p=>c.Encloses(p[0],p[1]))&&!PlotEdges(c.ring,hole,.03)){
                detail=false;
                mass=new object[]{height,tag.role==1?3:0,c.ring,hole};
            }
            blocks.Add(mass);
            built.Add(c);
            var record=Record(c,"轮廓");
            if(detail)eligible.Add(Tuple.Create(c,mass,record));
            autoHouses++;
        }
        LinkWalks(built);
        FinishSketchRoofs(eligible);
        int cancelled=shapes.Count(c=>!c.used&&c.crossed);
        if(cancelled>0)notes.Add("疑似划除 "+cancelled+" 处，已留空。请对照原图。");
        if(plotFirst){
            briefInfo["unassignedGround"]=unassigned;
            if(unassigned>0)notes.Add("地块图中 "+unassigned+" 个未指定的闭合轮廓未建楼。");
        }else if(autoHouses>0)notes.Add("未指定用途的闭合外框按示意楼体处理。");
        if(colourBrief&&autoInk&&!oblique&&explicitSites.Count>0)CheckSubjectCoverage();
    }
    bool reviewSubject;
    // A coarse box can graze a much larger traced roof and suppress all its
    // wings. Verify the union of built footprints, never their bounding boxes.
    // Only consider large, stepped outlines left after surface and paper masks.
    void CheckSubjectCoverage(){
        foreach(var c in shapes.Where(a=>!a.used&&!a.crossed&&!inkMarks.Contains(a)&&
                !explicitSites.Contains(a)&&!innerYards.ContainsKey(a)&&a.ring!=null&&
                a.ring.Length>=6&&a.ring.Length<=24&&a.area>=.025&&a.area<=.30)
                .OrderByDescending(a=>a.area).Take(4)){
            double area=RoofArea(c.ring),box=BriefSize(c);
            if(area<250||area<box*.40||area>box*.90||InkWater(c))continue;
            // Require a real recess. Ignore oval tracks, convex plots and
            // small pencil jitter along a straight wall, in either winding.
            double lo=0,hi=0;
            var r=c.ring;
            for(int k=0;k<r.Length;k++){
                double turn=PlotSide(r[k],r[(k+1)%r.Length],r[(k+2)%r.Length]);
                lo=Math.Min(lo,turn);hi=Math.Max(hi,turn);
            }
            if(lo>-.02*box||hi<.02*box)continue;
            // A partial building hint must run into this outline. For a thin
            // trace require substantial shared ink, not just adjacent bounds.
            if(!explicitSites.Any(a=>a.ring!=null&&BriefOverlap(c,a)>0&&
                PlotConflict(c.ring,a.ring)&&(fillSites.Contains(c)||CoversWing(c,a))))continue;
            var roofs=blocks.Concat(solidPads).Select(b=>new Contour{ring=(double[][])b[2]})
                .Where(b=>b.ring.Max(p=>p[0])>c.left&&b.ring.Min(p=>p[0])<c.right&&
                          b.ring.Max(p=>p[1])>c.top&&b.ring.Min(p=>p[1])<c.bottom).ToArray();
            int total=0,covered=0;
            for(int j=0;j<13;j++)for(int i=0;i<13;i++){
                double x=c.left+(c.right-c.left)*(i+.5)/13,y=c.top+(c.bottom-c.top)*(j+.5)/13;
                if(!c.Encloses(x,y))continue;
                total++;if(roofs.Any(b=>b.Encloses(x,y)))covered++;
            }
            if(total<50||covered*2>=total)continue;
            reviewSubject=true;
            notes.Insert(0,"主体轮廓疑似漏建（从原图左上角起，横向 "+Math.Round(c.left)+"%–"+Math.Round(c.right)+
                "%，纵向 "+Math.Round(c.top)+"%–"+Math.Round(c.bottom)+"%）。楼体覆盖估计不足一半，请对照原图复核。");
            break;
        }
    }
    double Distance(double[][] pts,double x,double y){
        double best=Double.PositiveInfinity;
        for(int i=1;i<pts.Length;i++){
            double a=x-pts[i-1][0],b=(y-pts[i-1][1])*H/W,u=pts[i][0]-pts[i-1][0],v=(pts[i][1]-pts[i-1][1])*H/W;
            double t=Clamp((a*u+b*v)/Math.Max(.00001,u*u+v*v),0,1);
            best=Math.Min(best,Sq(a-u*t)+Sq(b-v*t));
        }
        return Math.Sqrt(best);
    }
    void BoardData(J doc){
        // Filtering can leave only detailed roofs. Preserve the building
        // framing without adding placeholder masses or moving any vertices.
        if(offSheetRemoved&&blocks.Count==0&&autoHouses>0)doc["sheetFrame"]=true;
        if(school)doc["classroom"]=true;
        if(oblique)doc["oblique"]=true;
        if(sketch&&paving!="关"&&baseMode!="关"&&(blocks.Count>0||solidPads.Count>0||siteBounds.Count>0)){
            doc["pavement"]=new object[]{paving,solidPads.Select(q=>q[2]).ToArray(),baseMode,siteBounds.ToArray()};
            if(colourBrief)briefInfo["paving"]=paving;
        }
        if(streets.Count>0)doc["lines"]=streets;
        if(contourActive)doc["reliefMode"]="relative";
        if(sketch){
            bool design=quality!="草模"&&(captions.Count>0||motifs.Count>0||blocks.Count>=8||colourBrief);
            doc["studio"]=design;
            if(motifs.Count>0)doc["studioTypes"]=motifs;
            if(design)doc["planting"]=!NoGarden&&(!oblique||garden>0);
        }
        if(labelOwners.Count>0)doc["labelOwners"]=labelOwners;
        if(wingLabels.Count>0)doc["wingLabels"]=wingLabels.ToArray();
        if(paintedAreas.Count>0)doc["areas"]=paintedAreas.ToArray();
        if(extras.Count>0)doc["decorations"]=extras.ToArray();
    }
    string LayoutSummary(){
        // Describe exactly what was built, not what the caption might imply.
        var recurring=put.Take(put.Count-extras.Count).Select(ArtKind)
            .Where(k=>k!=""&&k!="轨").GroupBy(k=>k).Select(g=>g.Key+"×"+g.Count()).ToList();
        if(groundPaths.Count!=0)recurring.Add("铁轨×"+groundPaths.Count);
        return String.Join(" ",recurring);
    }
    void ReportSketch(J result){
        if(sketch||school||garden>0){
            result["classroom"]=school;
            if(reliefInfo!=null)result["contourRelief"]=reliefInfo;
            if(levelInfo!=null)result["sketchLevels"]=levelInfo;
            if(pigmentInfo!=null)result["pigment"]=pigmentInfo;
            if(colourBrief)result["brief"]=briefInfo;
            if(urbanSummary!=null)result["districtScan"]=urbanSummary;
            if(resolved.Count>0)result["labelAssignments"]=resolved;
            if(columns*rows>1)result["tileGrid"]=new[]{columns,rows};
            if(autoAprons>0)result["pavedGroups"]=autoAprons;
            result["modelsSummary"]=LayoutSummary();
            result["sketch"]=new J{{"auto",autoInk},{"regions",shapes.Count},{"inferred",autoHouses},{"boxes",picked},
                {"unresolved",unresolved},{"decor",extras.Count},{"quality",quality}};
        }
    }
 }
}
