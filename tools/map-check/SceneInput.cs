using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 sealed partial class QuickPlan {
    // A drawn icon has a contact point or baseline, not a building footprint.
    // Lower it into ordinary editable workbench objects, never into a bitmap.
    sealed class ViewMark {
        public string type,name,tint,source;
        public double x,y,u,v,span,angle;
        public bool segment,floating;
        public double[][] feet;
        public string surface;
        public int placed;
        public string actual,problem;
    }
    readonly List<ViewMark> marks3d=new List<ViewMark>();
    readonly List<Contour> givenWater=new List<Contour>();
    readonly List<J> sceneFacts=new List<J>();
    readonly HashSet<string[]> literalPlans=new HashSet<string[]>();
    readonly List<Contour> nonGround=new List<Contour>();
    string boardMode;
    bool plotFirst;
    public static int Board(string[] args){
        Require(args.Length==3||args.Length==4,"-Board '标题;识图 自动' 原图 [新目录]");
        Require(!Blank(args[2])&&args[2]!="-","请指定要读取的原图。真实资料请用 -Board -Project。");
        // Never swallow the first anchor command as a missing title.
        if(System.Text.RegularExpressions.Regex.IsMatch(args[1],@"^\s*(?:沿路|径线|区点|水线)[\s,，]+[^\s,，;；]+[\s,，]+[0-9]"))
            args[1]="手绘沙盘;"+args[1];
        if(!System.Text.RegularExpressions.Regex.IsMatch(args[1],@"[;；\r\n]\s*识图[\s,，]"))
            args[1]=args[1].TrimEnd(';','；')+";识图 自动";
        return Sketch(args,true);
    }
    string[][] BoardOptions(List<string[]> commands,bool image){
        var modes=commands.Where(a=>a[0]=="识图").ToArray();
        if(modes.Length==0)return commands.ToArray();
        Require(image&&modes.Length==1&&modes[0].Length==2&&In(modes[0][1],"自动","地形","平面","混合"),"请指定一种识图方式，自动、地形、平面或混合。");
        boardMode=modes[0][1];commands.Remove(modes[0]);
        // Keep the common relief, ink, water and road passes. Only the
        // interpretation of an unclaimed closed outline changes.
        var ground=commands.FirstOrDefault(a=>a.Length==2&&a[0]=="草图"&&a[1]=="地块");
        if(ground!=null){
            Require(commands.Count(a=>a[0]=="草图")==1&&boardMode!="地形","草图 地块用于平面或混合图，请只选一种草图方式。");
            plotFirst=true;ground[1]="自动";
        }
        ReadAnchors(commands);
        Func<string,bool> has=k=>commands.Any(a=>a[0]==k);
        if(!has("课堂"))commands.Add(new[]{"课堂","关"});
        if(!has("草图"))commands.Add(new[]{"草图","自动"});
        if(!has("透视"))commands.Add(new[]{"透视","关"});
        if(!has("彩稿"))commands.Add(new[]{"彩稿",boardMode=="地形"?"关":"开"});
        bool heightHints=In(boardMode,"地形","混合")||has("点高")||has("线高")||has("等高距");
        if(!has("等高线")&&commands.Any(a=>a[0]=="草图"&&a.Length>1&&
            (a[1]=="自动"||a[1]=="指定"&&heightHints)))
            commands.Add(new[]{"等高线",boardMode=="平面"?"关":heightHints?"开":"自动"});
        if(boardMode=="地形"){
            Require(!has("楼框")&&!has("同类")&&!has("街区")&&marks3d.Count==0,
                    "同时需要地形和建筑物件时，请改用 识图 混合。");
            if(!has("配景"))commands.Add(new[]{"配景","关"});
        }
        return commands.ToArray();
    }

    string[][] ReadSceneInput(string[][] rows,bool image){
        // Group annotation-only exclusions. Keep every box, never trim the
        // user's structural commands or silently drop a route to meet a cap.
        int masks=rows.Count(a=>In(a[0],"忽略框","装饰")&&(a.Length==5||a.Length==6));
        Require(rows.Length<=89||image&&rows.Length<=144&&rows.Length-masks+1<=89,
                "Use at most 89 commands; group only annotation masks (144 rows total).");
        if(rows.Length>89)sceneFacts.Add(new J{{"kind","annotation-group"},{"kept",masks}});
        var kept=new List<string[]>();
        foreach(var raw in rows){
            var a=raw;
            // Natural names sometimes contain spaces. Only join words before
            // the first coordinate; never reinterpret numeric polygon vertices.
            if(In(a[0],"楼框","绿框","场框","水框","忽略框","占地","装饰")&&a.Length>6){
                double value;int i=1;
                while(i<a.Length&&!double.TryParse(a[i],out value))i++;
                if(i>2&&a.Length-i>=4&&(a.Length-i)%2==0)
                    a=new[]{a[0],string.Join("·",a.Skip(1).Take(i-1))}.Concat(a.Skip(i)).ToArray();
            }
            if(a[0]=="主体"){ReadSubject(a,kept);continue;}
            if(a[0]=="水"&&a.Length>=7&&a.Length%2==1)
                givenWater.Add(new Contour{ring=Enumerable.Range(0,(a.Length-1)/2).Select(i=>Spot(a,1+i*2)).ToArray()});
            if(a[0]=="立面"||a[0]=="符号"){
                bool segment=a[0]=="立面";
                int last=segment?7:6;
                Require(a.Length==last||a.Length==last+1,"立面 类型 名称 左脚X Y 右脚X Y [色] 或 符号 类型 名称 X Y 大小 [色]");
                string type=Simple(a[1]),name=Simple(a[2]);
                string fallback=In(type,"树","林")?"绿":type=="门"?"金":"蓝";
                string tint=a.Length>last?a[last].TrimEnd('色'):fallback;
                Require(palette.Contains(tint),"Unsupported colour for "+name);
                double x=X(a,3),y=X(a,4),u=segment?X(a,5):x,v=segment?X(a,6):y;
                marks3d.Add(new ViewMark{type=type,name=name,tint=tint,x=x,y=y,u=u,v=v,
                    span=segment?0:Num(a,5,0,.15,90),segment=segment,source=segment?"baseline":"symbol"});
                continue;
            }
            if(a[0]=="装饰"){
                Require(image&&(a.Length==5||a.Length==6),"装饰 [名] 左 上 右 下");
                a[0]="忽略框";
                var c=RegionBounds(a,a.Length-4);
                if(c!=null)nonGround.Add(c);
            }
            if(a[0]=="占地"){a[0]="楼框";literalPlans.Add(a);}
            kept.Add(a);
        }
        Require(marks3d.Count<=48,"Use up to 48 anchored objects.");
        return BoardOptions(kept,image);
    }
    // Compatibility for older annotated plans: require ink evidence of a
    // lintel above two independent supports, with a clear passage. A name alone
    // or a filled rectangular gatehouse stays on the original footprint path.
    static bool PortalName(string s){
        return In(s,"门","正门","门廊","大门","校门","山门","城门","牌坊","东门","西门","南门","北门","主入口","入口","园区入口","gate","Gate");
    }
    ViewMark ReadSupports(Image src,Contour box,string name){
        const int w=80,h=52;
        double wide=box.right-box.left,high=box.bottom-box.top;
        if(wide*src.Width<1400||high*src.Height<1000||wide>40||high>42)return null;
        bool[,] ink=new bool[w,h];
        using(var bm=new Bitmap(w,h)){
            using(var g=Graphics.FromImage(bm)){
                g.Clear(System.Drawing.Color.White);
                g.DrawImage(src,new RectangleF(0,0,w,h),new RectangleF((float)(box.left*src.Width/100),
                    (float)(box.top*src.Height/100),(float)(wide*src.Width/100),(float)(high*src.Height/100)),GraphicsUnit.Pixel);
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var c=bm.GetPixel(x,y);
                ink[x,y]=(c.R+2*c.G+c.B)<666||c.GetSaturation()>.32f&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))>47;
            }
        }
        int best=0,top=-1;
        for(int y=1;y<31;y++){
            int n=0;for(int x=1;x<w-1;x++)if(ink[x,y])n++;
            if(n>best){best=n;top=y;}
        }
        if(best<.53*w)return null;
        int through=0;
        for(int y=27;y<h-4;y++)for(int x=29;x<51;x++)if(ink[x,y])through++;
        if(through>75)return null;
        var strokes=new List<double[]>();
        for(int x=2;x<w-2;x++){
            int support=0,foot=0;
            for(int y=24;y<h;y++){
                if(!ink[x-1,y]&&!ink[x,y]&&!ink[x+1,y])continue;
                if(y<45)support++;
                foot=y;
            }
            if(support>=13&&foot>=39)strokes.Add(new[]{(double)x,(double)foot});
        }
        var l=strokes.Where(p=>p[0]<29).ToArray();var r=strokes.Where(p=>p[0]>=51).ToArray();
        if(l.Length<2||r.Length<2||l.Length>20||r.Length>20)return null;
        double x1=l.Average(p=>p[0]),x2=r.Average(p=>p[0]);
        if(x2-x1<36)return null;
        Func<double,double> px=x=>box.left+wide*(x+.5)/w,py=y=>box.top+high*(y+.5)/h;
        return new ViewMark{type="门",name=name,tint="金",source="ink-supports",segment=true,
            x=px(x1),y=py(l.Average(p=>p[1])),u=px(x2),v=py(r.Average(p=>p[1]))};
    }
    string[][] ResolveViews(string[][] ops,Image src){
        var kept=new List<string[]>();
        foreach(var a in ops){
            if(a[0]=="楼框"&&a.Length==6&&!literalPlans.Contains(a)&&PortalName(a[1])){
                var b=RegionBounds(a,2);
                var v=b==null?null:ReadSupports(src,b,a[1]);
                if(v!=null&&marks3d.Count<48){
                    marks3d.Add(v);
                    kept.Add(new[]{"忽略框","-",a[2],a[3],a[4],a[5]});
                    continue;
                }
            }
            kept.Add(a);
        }
        return kept.ToArray();
    }

    string OpenPortal(string tint){return Model("门廊"+tint,PortalParts(tint));}
    static string PortalParts(string tint){
        // Same editable solids as 模. Two mirrored footings, clear span,
        // three roof courses. No ground-level box across the opening.
        string s="MB灰 4 0 .18 1.02 1.35 .36;MB棕 4 0 1.96 .69 .88 3.24;MB色 4 0 .51 .77 .94 .18;"+
            "MB棕 4 0 3.54 1.13 1.16 .36;B木 0 0 3.83 9.45 1.15 .36;B棕 0 0 4.1 10 2.24 .2;"+
            "B色 0 0 4.37 9.78 2.08 .35;B色 0 0 4.69 9.38 1.31 .3;B棕 0 0 4.92 9.12 .5 .18";
        return s.Replace("色",tint);
    }
    // The trace raster deliberately expands banks for routes. A flagged
    // object must also be inside a real polygon, not just that safety margin.
    bool WaterSupport(double x,double y){
        if(trace.Allowed(x,y)||decks.Any(d=>new Contour{ring=d}.Encloses(x,y)))return false;
        foreach(var p in trace.Water){
            var c=new Contour{ring=p};
            if(c.Encloses(x,y)&&WallDistance(c,x,y,H/W)>.10)return true;
        }
        return false;
    }
    void PlaceViews(){
        var claims=new List<FootClaim>();
        foreach(var v in marks3d){
            // Respect same-named custom models after all 模 declarations are loaded.
            if(!forms.ContainsKey(v.type)){
                if(v.type=="帆船"&&v.surface==null)v.surface="水上";
                if(In(v.type,"教堂","灯塔","城堡"))
                    Require(v.surface==null||v.surface=="陆上","建筑需放在陆地。");
            }
            double dx=v.u-v.x,dy=(v.v-v.y)*H/W;
            double x=(v.x+v.u)*.5,y=(v.y+v.v)*.5;
            if(v.segment){
                v.span=Math.Sqrt(dx*dx+dy*dy);
                v.angle=-Math.Atan2(dy,dx)*180/Math.PI;
            }
            Require(v.span>=.15&&v.span<=90,"Check the baseline or size for "+v.name);
            bool open=v.type=="门";
            double width=v.span*(open&&v.segment?1.25:1);
            v.feet=SupportFeet(v);
            var fact=new J{{"kind",v.type},{"name",v.name},{"source",v.source},{"contact",new[]{R(v.x),R(v.y),R(v.u),R(v.v)}},{"size",R(width)},{"angle",R(v.angle)}};
            sceneFacts.Add(fact);
            string reason=null;
            if(v.surface=="自动"&&WaterSupport(R(x),R(y))&&confirmedBasins.Any(b=>
                b.Item1.Encloses(x,y)&&b.Item2.Encloses(x,y)&&WallDistance(b.Item2,x,y,H/W)>width*.15)){
                v.floating=true;fact["binding"]="matched-water";
            }
            if(v.surface=="水上"||v.surface=="随图"){
                v.floating=WaterSupport(R(x),R(y));
                if(!v.floating&&v.surface=="水上")reason="落点缺少有效水面或位于桥上";
                fact["binding"]=v.surface;
            }
            // The central anchor remains mandatory. A gate has two piers,
            // not a solid across its opening. Other facades keep their line.
            for(int j=0;reason==null&&j<=(v.segment&&!open?12:0);j++){
                double t=open?.5:j/12.0,u=v.x+dx*t,z=v.y+(v.v-v.y)*t;
                if(!v.floating&&!trace.Allowed(u,z)){reason="落点与水域冲突";break;}
                if(explicitSites.Any(c=>c.Encloses(u,z))||blocks.Concat(solidPads).Any(c=>InApron((double[][])c[2],u,z,.04,.04))){
                    reason="落点与已确认建筑重叠";break;
                }
            }
            var claim=new FootClaim(v,x,y,width,H/W);
            if(reason==null)reason=FootConflict(v,claim,fact);
            if(reason==null&&claims.Any(claim.Conflicts))reason="与已放物件重叠";
            if(reason==null&&forms.Count>=48)reason="模型种类已到上限";
            if(reason==null){
                string key=open?OpenPortal(v.tint):Sprite(v.type,v.tint);
                if(Add(key,x,y,width*W/100,v.angle,true,v.floating)){
                    if(open)trace.Passage(x,y,v.angle,width);
                    if(v.name!="-"&&!names.Contains(v.name)&&labels.Count<24){
                        Label(v.name,x,y);labelOwners[v.name]=put.Count;
                    }
                    v.placed=put.Count;v.actual=key;
                    fact["object"]=put.Count;fact["model"]=key;
                    // Remove only unclaimed glyph ink. Explicit buildings always win.
                    int n=shapes.RemoveAll(c=>!c.used&&!explicitSites.Contains(c)&&
                        BriefSize(c)<width*width*W/H*1.45&&
                        (c.Encloses(x,y)||v.segment&&UnderGlyph(c,v,x,y)));
                    fact["iconParts"]=n;
                    claims.Add(claim);continue;
                }
                reason="场景模型预算不足";
            }
            v.problem=reason;fact["review"]=reason;unresolved++;Label(v.name,x,y);
            notes.Add((v.name=="-"?v.type:v.name)+" "+reason+"，未放置模型，请复核。");
        }
    }
    bool UnderGlyph(Contour c,ViewMark v,double x,double y){
        double t=v.angle*Math.PI/180,dx=c.X-x,dy=(c.Y-y)*H/W;
        double along=dx*Math.Cos(t)-dy*Math.Sin(t),up=-dx*Math.Sin(t)-dy*Math.Cos(t);
        return Math.Abs(along)<v.span*.61&&up>=-.04*v.span&&up<v.span*.65;
    }
 }
}
