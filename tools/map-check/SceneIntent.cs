// The reader supplies meaning. Only an actual placement or an appropriate
// geometric footprint counts; decorative trees and matching labels do not.
using System;
using System.Collections.Generic;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    sealed class Subject {
        public string name,kind,color;
        public double x,y;
        public Contour plot;
        public ViewMark mark;
        public int surface;
        public string why;
    }
    readonly List<Subject> subjects=new List<Subject>();
    readonly Dictionary<string,string> assemblies=new Dictionary<string,string>();
    // Expand before frame mapping and validation. Every copy has an ordinary
    // subject record, label, collision check and share of both existing caps.
    static IEnumerable<string[]> ExpandSubjects(string[] a){
        if(a[0]!="一组"){yield return a;yield break;}
        Require(a.Length>=8&&a.Length<=28&&a.Length%2==0,"一组 类型 名 宽 X1 Y1 X2 Y2 …，给 2–12 对坐标。");
        string key=Simple(a[2]);
        Require(key!="-"&&key.Length<=18,"同组名称请用 1–18 个字，尾部预留编号。");
        for(int i=4;i<a.Length;i+=2)
            yield return new[]{"主体",a[1],key+(i/2-1),a[i],a[i+1],a[3]};
    }
    // Geometry recipes for explicit object types only. Never match labels,
    // place names or drawing files. Mirror repeated parts in the workbench.
    static string LandmarkShape(string kind,string tint){
        switch(kind){
        case "灯塔":
            return ("C灰 0 0 .2 3 3 .4;C白 0 0 1.45 2.6 2.1 2.1;C色 0 0 3.5 2.1 1.9 2;C白 0 0 5.5 1.9 1.7 2;"+
                "C色 0 0 7.5 1.7 1.5 2;C白 0 0 9 1.5 1.4 1;C深蓝 0 0 9.7 2.4 2.4 .4;C金 0 0 10.7 1.4 1.4 1.6;"+
                "C色 0 0 12.1 2.2 .15 1.2;C深蓝 0 0 13 .1 .1 .8;B棕 0 2.36 1.2 .8 .34 1.8;QC深蓝 1.15 1.15 10.6 .08 .08 1.58").Replace("色",tint);
        case "帆船":
            return ("E棕 0 0 .62 5 1.4 .62;E白 0 0 1 5.2 1.5 .34;B木 0 0 1.27 8 1.63 .13;C棕 -.5 0 4 .08 .08 6;C棕 2.3 0 3 .08 .08 4.5;"+
                "B色 -1 0 2.7 4.5 .13 1.8;B色 -1 0 4.5 3.7 .13 1.5;B色 -1 0 5.85 2.9 .13 .96;B金 2.5 0 2.5 2.2 .12 1.5;"+
                "B色 2.5 0 4 1.6 .12 1.15;B红 .04 0 6.93 1.3 .12 .55;B棕 -.9 0 3.7 5 .12 .12;B棕 -.9 0 5.34 4.3 .12 .12;"+
                "B金 0 0 1.05 9.84 1.95 .13;B棕 2.55 0 1.47 2.36 1.48 .52;B金 2.55 0 1.78 2.48 1.68 .15;B棕 -.9 0 6.44 3.3 .12 .1;"+
                "B金 2.8 0 5.18 1.08 .13 .36;B棕 2.48 0 3.33 2.39 .11 .09;B棕 2.48 0 4.64 1.91 .11 .09;B棕 -4.36 0 1.19 3 .12 .12").Replace("色",tint);
        case "教堂":
            return ("B灰 0 0 .2 15 11 .4;B白 0 0 2.7 8 11 5;B白 0 -2 2 15 5 4;B深蓝 0 0 5.25 8.5 11.5 .5;B色 0 -2 4 15.5 5.4 .7;"+
                "C白 0 -1 6.4 3.75 3.75 2.2;C金 0 -1 7.5 4 4 .4;E色 0 -1 7.7 3.7 3.7 4.6;C金 0 -1 12.25 1 1 .5;C白 0 -1 13 .64 .64 1.3;"+
                "C金 0 -1 14 .8 0 1.4;B棕 0 5.55 1.5 1.8 .2 3;B金 0 0 4.7 8.2 11.2 .3;B灰 0 5.62 .33 5.9 1.4 .66;E棕 0 5.55 2.82 .9 .2 .77;"+
                "E深蓝 0 5.58 3.98 .65 .09 .65;MB深蓝 1.88 5.52 2.74 .5 .1 2.44;MB白 4.5 4.7 4 3.35 3.35 7.25;MB金 4.5 4.7 7.07 3.72 3.72 .39;"+
                "MB深蓝 4.5 4.7 8.18 2.98 2.98 1.86;MB白 4.5 4.7 9.3 3.72 3.72 .47;MB白 4.5 4.7 10.51 2.7 2.7 2.23;"+
                "MC色 4.5 4.7 13.95 2.28 .05 4.46;MB深蓝 4.5 6.4 3.72 .6 .07 2.79").Replace("色",tint);
        case "城堡":
            return ("B灰 0 0 .25 11 9 .5;B白 0 0 2.1 10 8 3.6;B色 0 0 4 11 8.4 .6;B白 0 0 5.2 6 5 2.5;C色 0 0 8.3 4.6 0 4;"+
                "B棕 0 4.1 1.5 1.55 .25 3;MC白 4.5 -3.4 3 1.7 1.7 6;MC色 4.5 -3.4 7.9 2.1 0 3.9;MC金 4.5 -3.4 5.6 1.92 1.92 .4;"+
                "MB深蓝 4.5 -1.7 3.8 .39 .12 1.5;MC白 4.5 3.4 3 1.7 1.7 6;MC色 4.5 3.4 7.9 2.1 0 3.9;MC金 4.5 3.4 5.6 1.92 1.92 .4;"+
                "MB深蓝 4.5 5.1 3.8 .39 .12 1.5;B金 0 0 5.9 6.5 5.5 .38;E棕 0 4.1 2.8 .78 .24 .88;MB深蓝 1.8 4.1 2.6 .56 .12 1.5;"+
                "C金 0 0 10.9 .1 .1 2.3;B色 .9 0 11.5 1.8 .09 1").Replace("色",tint);
        default:return null;
        }
    }
    // Pure geometry. Never select parts from a caption, place, filename or subject name.
    static string Assemble(string tint,string words){
        var opts=new HashSet<string>();
        var vocabulary="方身 圆身 扁身 柱身 四脚 双脚 高架 平顶 尖顶 顶球 天线 双翼 圆头 长颈 双耳 双角 长尾".Split(' ');
        Require(words.Length<=32&&words.Length>0,"用短形词组合主体。");
        for(int i=0;i<words.Length;i+=2){
            string word=words.Substring(i,Math.Min(2,words.Length-i));
            Require(vocabulary.Contains(word)&&opts.Add(word),"不支持或重复的形词 "+word+"。可改用主体 拼。");
        }
        Func<string,bool> has=opts.Contains;
        Require(vocabulary.Take(4).Count(has)==1&&vocabulary.Skip(4).Take(3).Count(has)<=1&&
                !(has("平顶")&&has("尖顶")),"选一种身形，支脚和屋顶各至多一种。");
        double h=has("高架")?5:has("四脚")||has("双脚")?2:0;
        double z=h+(has("扁身")?1:2),roof=2*z-h;
        var parts=new List<string>();
        if(h>0){
            foreach(string y in has("双脚")?new[]{"0"}:new[]{"1.25","-1.25"})
                parts.Add("MB色 1.05 "+y+" "+R(h*.5+.35)+" .68 .78 "+R(h+.7));
        }
        if(has("方身"))parts.Add("B色 0 0 "+R(z)+" 4 6 4");
        else if(has("柱身"))parts.Add("C色 0 0 "+R(z)+" 2.4 2.4 4");
        else parts.Add("E色 0 0 "+R(z)+" 2 3 "+R(z-h));
        if(has("平顶")){parts.Add("B银 0 0 "+R(roof)+" 4.7 6.5 .5");roof+=.25;}
        if(has("尖顶")){parts.Add("C深蓝 0 0 "+R(roof+1)+" 3.2 .05 2.5");roof+=2.25;}
        if(has("顶球")){parts.Add("E金 0 0 "+R(roof+1)+" 1.35");roof+=2.35;}
        if(has("天线"))parts.Add("R灰 0 0 "+R(roof-.3)+" 0 0 "+R(roof+2)+" .15");
        if(has("双翼"))parts.Add("MB色 3.2 0 "+R(z)+" 3.6 2.2 .45");
        if(has("长尾"))parts.Add("R色 0 -2 "+R(z)+" 0 -5 "+R(z+1.5)+" .32");
        if(has("圆头")||has("长颈")||has("双耳")||has("双角")){
            double head=z+(has("长颈")?5:1.2);
            parts.Add("R色 0 1.6 "+R(z)+" 0 3 "+R(head)+" .76");
            parts.Add("E色 0 3 "+R(head)+" 1.48 1.6 1.42");
            parts.Add("MB黑 .72 4.33 "+R(head+.28)+" .31 .25 .31");
            if(has("双耳"))parts.Add("MB色 1.24 2.75 "+R(head+1)+" 1 .7 1.15");
            if(has("双角"))parts.Add("MB木 .62 3 "+R(head+1.7)+" .33 .33 1.6");
        }
        return string.Join("+",parts).Replace("色",tint);
    }
    void ReadSubject(string[] a,List<string[]> ops){
        Require(a.Length>=5&&subjects.Count<32,"主体 类型 名 X Y [宽 色]，最多 32 项。");
        var s=new Subject{kind=a[1],name=Simple(a[2])};
        subjects.Add(s);
        Require(s.name!="-","请给主体一个短名称。");
        if(s.kind=="面"){
            Require(a.Length>=10&&a.Length<=36&&a.Length%2==0,"主体 面 名 #RRGGBB X Y ...，给 3–16 个顺序顶点。");
            Require(System.Text.RegularExpressions.Regex.IsMatch(a[3],"^#[A-Fa-f0-9]{6}$"),"主体面的颜色用 #RRGGBB。");
            var pts=Enumerable.Range(0,(a.Length-4)/2).Select(i=>new[]{X(a,4+i*2),X(a,5+i*2)}).ToArray();
            if(pts[0].SequenceEqual(pts.Last()))pts=pts.Take(pts.Length-1).ToArray();
            s.plot=GroundPlot(pts,true);
            Require(s.plot!=null,"主体面 "+s.name+" 需要不自交且有面积的轮廓。");
            s.color=a[3];s.x=s.plot.X;s.y=s.plot.Y;
            if(!s.plot.Encloses(s.x,s.y)){
                // A concave patch can have its bounding centre outside.
                var anchor=pts.SelectMany(p=>pts.Select(q=>new[]{(p[0]+q[0])*.5,(p[1]+q[1])*.5}))
                    .FirstOrDefault(p=>s.plot.Encloses(p[0],p[1]))??pts[0];
                s.x=anchor[0];s.y=anchor[1];
            }
            return;
        }
        s.x=X(a,3);s.y=X(a,4);
        if(In(s.kind,"楼体","水域","地表","道路","待定")){
            Require(a.Length==5,"主体 "+s.kind+" 名 X Y 只需要一个位置。");
            return;
        }
        string surface=null;
        if(a.Length>=7&&In(a.Last(),"陆上","水上","随图")){
            surface=a.Last();a=a.Take(a.Length-1).ToArray();
            Require(!In(s.kind,"门","楼","馆","塔","树","林","柱","台","穹","廊","篷","兵","人")||surface=="陆上",
                "实体建筑、树和行人需放在陆上，水上符号请用组合或自定义模型。");
        }
        string type=s.kind,tint=In(type,"树","林")?"绿":type=="门"?"金":type=="教堂"?"青":
            In(type,"灯塔","城堡")?"红":type=="帆船"?"白":"蓝";
        if(type=="组"){
            // A generic static symbol has no transport or habitat semantics.
            // Respect explicit site requirements. Structures remain land-only.
            if(surface==null)surface="自动";
            Require(a.Length>=8,"主体 组 名 X Y 宽 色 形词");
            tint=a[6].TrimEnd('色');
            Require(palette.Contains(tint),"请使用工作台颜色。");
            string form=Assemble(tint,string.Concat(a.Skip(7)));
            if(!assemblies.TryGetValue(form,out type)){
                type="组合件"+subjects.Count;
                assemblies.Add(form,type);
                ops.Add(new[]{"模",type}.Concat(form.Split(' ')).ToArray());
            }
        }else if(type=="拼"){
            Require(a.Length>=7,"主体 拼 名 X Y 宽 构件+构件");
            // Reuse the ordinary model parser, budgets and bounds checks.
            type="拼件"+subjects.Count;
            ops.Add(new[]{"模",type}.Concat(a.Skip(6)).ToArray());
        }else{
            Require(a.Length==6||a.Length==7,"主体 类型 名 X Y 宽 [颜色]");
            if(a.Length==7)tint=a[6].TrimEnd('色');
            Require(palette.Contains(tint),"请使用工作台颜色。");
        }
        s.mark=new ViewMark{type=type,name=s.name,x=s.x,y=s.y,u=s.x,v=s.y,
            span=Num(a,5,0,.15,90),source="subject",tint=tint,surface=surface};
        marks3d.Add(s.mark);
    }
    // Identical closed outlines can start at any vertex and run in either
    // direction. Compare the ordered edges without changing the saved ring.
    static bool SamePlotRing(double[][] a,double[][] b){
        int n=b.Length;
        if(a.Length!=n)return false;
        for(int start=0;start<n;start++){
            if(a[start][0]!=b[0][0]||a[start][1]!=b[0][1])continue;
            bool forward=true,reverse=true;
            for(int j=1;j<n&&(forward||reverse);j++){
                var p=a[(start+j)%n];var q=a[(start+n-j)%n];
                forward=forward&&p[0]==b[j][0]&&p[1]==b[j][1];
                reverse=reverse&&q[0]==b[j][0]&&q[1]==b[j][1];
            }
            if(forward||reverse)return true;
        }
        return false;
    }
    void PlaceSubjects(){
        if(subjects.Count==0)return;
        foreach(var s in subjects){
            var c=s.plot;
            if(c==null)continue;
            if(paintedAreas.Count>=48)s.why="地表预算不足";
            else if(paintedAreas.Any(a=>SamePlotRing((double[][])a[1],c.ring)))
                s.why="重复轮廓";
            else if(trace.Water.Any(poly=>poly.Length>2&&new Contour{ring=poly}.Encloses(s.x,s.y)))
                s.why="地块中心与水域冲突";
            else{
                paintedAreas.Add(new object[]{s.color,c.ring});s.surface=paintedAreas.Count;
                // Preserve explicit buildings, water and fine objects inside a larger site.
                shapes.RemoveAll(a=>!a.used&&!explicitSites.Contains(a)&&a.ring!=null&&BriefOverlap(a,c)>0&&
                                  InsideFill(a,c)>.60&&InsideFill(c,a)>.50);
                avoid.Add(new[]{s.x,s.y,Extent(c)*50/W});
                Label(s.name,s.x,s.y);
            }
        }
    }
    static bool OnSubject(double[][] ring,Subject s){
        return ring!=null&&ring.Length>=3&&new Contour{ring=ring}.Encloses(s.x,s.y);
    }
    void AuditSubjects(J result){
        if(subjects.Count==0)return;
        var rows=new List<J>();int done=0;
        foreach(var s in subjects){
            int index=0;string evidence="";bool ok=false;
            if(s.mark!=null){
                index=s.mark.placed;
                ok=index>0&&index<=put.Count&&Text(put[index-1][0])==s.mark.actual&&
                    Math.Abs(D(put[index-1][1])-s.x)<.002&&Math.Abs(D(put[index-1][2])-s.y)<.002&&
                    (put[index-1].Length>6&&Text(put[index-1][6])=="water")==s.mark.floating;
                evidence="put";s.why=s.mark.problem;
            }else if(s.kind=="面"){
                index=s.surface;evidence="areas";
                ok=index>0&&index<=paintedAreas.Count&&object.ReferenceEquals(paintedAreas[index-1][1],s.plot.ring);
            }else if(s.kind=="楼体"){
                foreach(var group in new[]{blocks,solidPads}){
                    evidence=object.ReferenceEquals(group,blocks)?"blocks":"pads";
                    index=group.FindIndex(a=>OnSubject((double[][])a[2],s)&&!a.Skip(3).OfType<double[][]>().Any(r=>OnSubject(r,s)))+1;
                    if(index>0)break;
                }
                ok=index>0;
            }else if(s.kind=="水域"){
                evidence="water";index=trace.Water.FindIndex(a=>OnSubject(a,s))+1;ok=index>0;
            }else if(s.kind=="地表"){
                evidence="areas";index=paintedAreas.FindIndex(a=>OnSubject((double[][])a[1],s))+1;ok=index>0;
            }else if(s.kind=="道路"){
                evidence="lines";index=streets.FindIndex(a=>Distance((double[][])a[2],s.x,s.y)<=D(a[1])*50/W+.08)+1;
                ok=index>0;
            }else s.why="原图含义待确认";
            var row=new J{{"name",s.name},{"kind",s.kind},{"at",new[]{s.x,s.y}},{"present",ok}};
            if(s.mark!=null&&s.mark.surface!=null){
                row["binding"]=s.mark.surface;
                if(ok)row["surface"]=s.mark.floating?"water":"land";
            }
            if(ok){done++;row["collection"]=evidence;row["oneBasedIndex"]=index;}
            else{
                s.why=s.why??"指定位置没有相应几何";
                row["reason"]=s.why;
                if(s.mark==null||s.mark.problem==null)notes.Add("主体 "+s.name+"（"+s.kind+"）"+s.why+"，请复核。");
            }
            rows.Add(row);
        }
        result["subjectAudit"]=new J{{"requested",subjects.Count},{"present",done},{"items",rows}};
        if(done<rows.Count)result["reviewSubject"]=true;
    }
 }
}
