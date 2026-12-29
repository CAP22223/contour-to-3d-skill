// Declarative scene compiler. Produces the original viewer's saved state; no scene
// scripts, external libraries, network fetches, or topic-specific objects.
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Globalization;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 sealed partial class Diagram {
    readonly List<J> shapes=new List<J>(),placed=new List<J>(),trips=new List<J>(),labels=new List<J>();
    readonly Dictionary<string,int> ids=new Dictionary<string,int>{{"car",0},{"bus",1},{"van",2},{"boat",3},{"plane",4}};
    readonly List<int> cost=new List<int>{208,304,208,72,552};
    readonly List<int[]> decks=new List<int[]>();
    readonly List<string> notes=new List<string>();
    readonly string[] pigments="白 黑 灰 银 蓝 青 绿 黄 橙 红 棕 木 紫 粉 金 深蓝".Split(' ');
    int W,H,tw,th,faces,moving,troops,checks;
    double width,depth,lo,hi,step;
    float[] z;
    J doc;
    Bitmap mask;
    static void Keys(J row,string names){
        foreach(string key in row.Keys)Require(names.Split(' ').Contains(key),"Unknown sandbox field: "+key);
    }
    static object[] Rows(J row,string k,int max){
        var a=A(row,k); Require(a.Length<=max,k+" exceeds limit "+max);return a;
    }
    static double Bound(object v,double min,double max,string k){
        Require(Numeric(v)&&D(v)>=min&&D(v)<=max,k+" must be "+min+".."+max);return D(v);
    }
    static double Get(J row,string k,double def,double min,double max){
        return row.ContainsKey(k)?Bound(row[k],min,max,k):def;
    }
    static string Name(string s,int length){
        Require(s.Length>0&&s.Length<=length&&!s.Any(char.IsControl),"Expected a short plain-text name, max "+length);
        return s;
    }
    static Color ColorOf(string s){
        Require(Regex.IsMatch(s,@"^#[a-fA-F0-9]{6}$"),"Use #rrggbb for surface colors");
        return Color.FromArgb(255,Color.FromArgb(Convert.ToInt32(s.Substring(1),16)));
    }
    static double[] PointOf(object value){
        var p=Numbers(value);
        Require(p.Length==2&&p.All(x=>x>=0&&x<=100),"Use [x,y] in 0..100 from top left.");
        return p;
    }
    static double[][] PathOf(object value,int min){
        var a=ArrayOf(value);Require(a.Length>=min&&a.Length<=128,"Expected "+min+"..128 path points.");
        var line=a.Select(PointOf).ToArray();
        for(int i=1;i<line.Length;i++)Require(!line[i].SequenceEqual(line[i-1]),"Remove duplicate adjacent points.");
        return line;
    }
    static string Safe(object value){
        return Json(value).Replace("<","\\u003c").Replace("\u2028","\\u2028").Replace("\u2029","\\u2029");
    }
    static string Picture(Bitmap b,bool jpeg){
        using(var mem=new MemoryStream()){
           b.Save(mem,jpeg?ImageFormat.Jpeg:ImageFormat.Png);
           return Convert.ToBase64String(mem.ToArray());
        }
    }
    static double Square(double x){return x*x;}
    static int Pixel(double percent,int dim){return Math.Max(0,Math.Min(dim-1,(int)Math.Round(percent*(dim-1)/100)));}
    bool Wet(double x,double y){return mask.GetPixel(Pixel(x,tw),Pixel(y,th)).R>127;}
    bool OnDeck(double x,double y){
        x*=655.35;y*=655.35;
        foreach(var ring in decks){
            bool hit=false;
            for(int i=0,j=ring.Length-2;i<ring.Length;j=i,i+=2){
                if((ring[i+1]>y)!=(ring[j+1]>y)&&x<ring[i]+(ring[j]-ring[i])*(y-ring[i+1])/(ring[j+1]-ring[i+1]))hit=!hit;
            }
            if(hit)return true;
        }
        return false;
    }
    // The detailed format stays flat unless the author requests relief.
    void Field(){
        int max=128;
        W=1+Math.Max(24,(int)Math.Round(max*width/Math.Max(width,depth)));
        H=1+Math.Max(24,(int)Math.Round(max*depth/Math.Max(width,depth)));
        z=new float[W*H];
        foreach(object v in Rows(doc,"hills",32)){
            var h=Numbers(v);
            Require(h.Length==4&&h[0]>=0&&h[0]<=100&&h[1]>=0&&h[1]<=100&&h[2]>=1&&h[2]<=150&&Math.Abs(h[3])<=width*.5,"Hill uses [x,y,radius % width, signed height in design metres].");
            for(int i=0;i<z.Length;i++){
                double r2=Square(100.0*(i%W)/(W-1)-h[0])+Square((100.0*(i/W)/(H-1)-h[1])*depth/width);
                z[i]+=(float)(h[3]*Square(Math.Max(0,1-r2/Square(h[2]))));
            }
        }
        if(landscape||autoRelief)Sculpt();
        else for(int i=0;i<z.Length;i++)if(Wet(100.0*(i%W)/(W-1),100.0*(i/W)/(H-1)))z[i]=0;
        lo=z.Min();hi=z.Max();step=Math.Max(.1,Math.Round((hi-lo)/10,2));
        Require(hi-lo<Math.Max(width,depth),"Reduce stacked relief.");
    }
    double Elev(double x,double y){
        x*=(W-1)/100.0;y*=(H-1)/100.0;
        int i=Math.Min(W-2,(int)x),j=Math.Min(H-2,(int)y),k=j*W+i;
        double u=x-i,v=y-j;
        return (1-v)*((1-u)*z[k]+u*z[k+1])+v*((1-u)*z[k+W]+u*z[k+1+W]);
    }
    string[] Ground(Image image){
        int edgePixels=image==null?1024:Math.Min(2048,Math.Max(768,Math.Max(image.Width,image.Height)));
        tw=(int)Math.Round(edgePixels*width/Math.Max(width,depth));th=(int)Math.Round(edgePixels*depth/Math.Max(width,depth));
        using(var baseMap=new Bitmap(tw,th))
        using(var g=Graphics.FromImage(baseMap))
        using(var water=Graphics.FromImage(mask=new Bitmap(tw,th))){
            var background=doc.ContainsKey("ground")?ColorOf(S(doc,"ground")):Color.FromArgb(216,228,202);
            string original=null;
            g.Clear(background);
            if(image!=null){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(image,0,0,tw,th);}
            if(paper){g.Flush();original=Picture(baseMap,true);g.Clear(background);}
            g.SmoothingMode=SmoothingMode.AntiAlias;
            water.Clear(Color.Black);
            Func<double[][],PointF[]> px=pts=>pts.Select(p=>new PointF((float)(p[0]*(tw-1)/100),(float)(p[1]*(th-1)/100))).ToArray();
            foreach(var row in Rows(doc,"areas",48)){
                object[] a=ArrayOf(row);Require(a.Length==2,"Area expects [#rrggbb,points].");
                using(var brush=new SolidBrush(ColorOf(Text(a[0]))))g.FillPolygon(brush,px(PathOf(a[1],3)));
            }
            using(var brush=new SolidBrush(Color.FromArgb(97,167,194))){
                foreach(var row in Rows(doc,"water",24)){
                    var pts=px(PathOf(row,3));water.FillPolygon(Brushes.White,pts);g.FillPolygon(brush,pts);
                }
            }
            foreach(var row in Rows(doc,"lines",paper?192:64)){
                object[] a=ArrayOf(row);Require(a.Length==3,"Line expects [#rrggbb,design metres,points].");
                using(var pen=new Pen(ColorOf(Text(a[0])),(float)Math.Max(1,tw*Bound(a[1],.01,width,"line width")/width))){
                    pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
                    g.DrawLines(pen,px(PathOf(a[2],2)));
                }
            }
            foreach(var row in Rows(doc,"decks",24)){
                var points=PathOf(row,3);
                decks.Add(points.SelectMany(p=>p.Select(x=>Pixel(x,65536))).ToArray());
                using(var brush=new SolidBrush(Color.FromArgb(170,145,106)))g.FillPolygon(brush,px(points));
            }
            g.Flush();water.Flush();
            Blocks();
            PreparePaving(image,baseMap);
#if CT3_FULL
            StreetEdges();
#endif
            Field();
            using(var relief=new Bitmap(W,H))
            using(var contours=new Bitmap(W,H))
            using(var shade=new Bitmap(W,H)){
                for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                    int i=y*W+x;
                    bool wet=Wet(100.0*x/(W-1),100.0*y/(H-1));
                    double r=(z[i]-lo)/Math.Max(.01,hi-lo);
                    int band=(int)Math.Floor((z[i]-lo)/step);
                    bool edge=(x>0&&band!=(int)Math.Floor((z[i-1]-lo)/step))||(y>0&&band!=(int)Math.Floor((z[i-W]-lo)/step));
                    Color sea=Color.FromArgb(99,166,199);
                    relief.SetPixel(x,y,wet?sea:Color.FromArgb((int)(136+r*111),(int)(186+r*37),(int)(137+r*62)));
                    contours.SetPixel(x,y,wet?sea:edge?Color.FromArgb(163,138,104):Color.FromArgb(249,246,236));
                    int l=225+(int)Math.Max(-100,Math.Min(30,160*((x>0?(z[i]-z[i-1])*W/width:0)+(y>0?(z[i]-z[i-W])*H/depth:0))));
                    shade.SetPixel(x,y,Color.FromArgb(l,l,l));
                }
                var result=new List<string>{original??Picture(baseMap,image!=null),Picture(relief,false),Picture(contours,false),Picture(shade,false)};
                if(painted)result.Add(Material(baseMap));
                return result.ToArray();
            }
        }
    }
    // Validate against the workbench's existing compact geometry language.
    public int Form(string id,string parts,Action<string,int,double[]> visit=null){
        Require(Regex.IsMatch(id,@"^[\p{L}\p{N} _·.（）()\-]{1,30}$")&&id.Trim()==id&&!ids.ContainsKey(id),"Use a 1..30 letter or digit model name. Stock names are reserved.");
        Require(parts.Length>0&&parts.Length<=1750,"Use a geometry string of up to 1750 characters for "+id);
        int n=0,chars=0,tri=0;
        foreach(string p in parts.Split(';')){
            var match=Regex.Match(p.Trim(),@"^([MQ]?)([BCEROP])([^\s,]+)\s+([0-9 +\-,.]+)$");
            string msg="Invalid part of "+id+": "+p.Trim().Substring(0,Math.Min(80,p.Trim().Length));
            Require(match.Success&&pigments.Contains(match.Groups[3].Value),msg);
            int k=match.Groups[1].Value=="Q"?4:match.Groups[1].Value=="M"?2:1;
            var v=Regex.Split(match.Groups[4].Value.Trim(),@"[\s,]+").Select(s=>{
                double value;
                Require(double.TryParse(s,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)&&Math.Abs(value)<=10000&&(value==0||Math.Abs(value)>=.001),msg);
                return Math.Round(value,4);
            }).ToArray();
            int m=v.Length,c=0;bool ok=false;
            switch(match.Groups[2].Value){
                case "B":ok=(m==6||m==7)&&v.Skip(3).Take(3).Min()>0;c=44;break;
                case "E":ok=(m==4||m==6)&&v.Skip(3).Min()>0;c=144;break;
                case "C":ok=(m==5||m==6)&&v[3]>=0&&v[4]>=0&&v[3]+v[4]>0&&v[m-1]>0;c=44;break;
                case "O":ok=(m==5||m==6)&&v[3]>v[4]&&v[4]>0&&(m==5||v[5]==0||v[5]==1||v[5]==2);c=192;break;
                case "R":ok=(m==7||m==8)&&v[6]>0&&v[m-1]>=0&&!v.Take(3).SequenceEqual(v.Skip(3).Take(3));c=44;break;
                case "P":
                    if(m==9){
                        double a=v[3]-v[0],b=v[4]-v[1],d=v[5]-v[2],e=v[6]-v[0],f=v[7]-v[1],g=v[8]-v[2];
                        ok=Square(b*g-d*f)+Square(d*e-a*g)+Square(a*f-b*e)>1e-12;
                    }
                    c=1;break;
            }
            Require(ok,msg);
            if(visit!=null)visit(match.Groups[2].Value,k,v);
            n+=k;chars+=k*(p.Length+1+(k>1?m:0));tri+=k*c;
        }
        Require(n<=32&&chars<=1751,"Reduce parts after symmetry for "+id+" (max 32, 1750 chars).");
        return tri;
    }
    J Style(string key,double metres,string env,double yaw,double speed,double altitude){
        int id; Require(ids.TryGetValue(key,out id),"Unknown model "+key);
        if(env=="")env=id==3?"water":id==4?"air":id<3?"land":"fixed";
        Require(In(env,"land","water","air","fixed"),"Expected fixed, land, water or air");
        Require(metres>=.1&&metres<=5000&&yaw>=-180&&yaw<=180,"Use size 0.1..5000 and yaw -180..180");
        Require(speed>=1&&speed<=(env=="air"?1200:env=="water"?120:240),"Speed out of range for "+env);
        return new J{{"id",id},{"env",env},{"amsl",false},{"m",metres},{"angle",yaw},{"speed",speed},{"grade",35},{"alt",altitude}};
    }
    void Models(){
        Require(!doc.ContainsKey("models")||doc["models"] is J,"models needs a name to geometry dictionary.");
        var defs=Map(V(doc,"models"));Require(defs.Count<=48,"Limit of 48 distinct shapes.");
        foreach(var def in defs){
            string parts=Text(def.Value).Trim().TrimEnd(';').Replace('；',';').Replace('，',',').TrimEnd(';');
            int estimate=Form(def.Key,parts);
            if(craft.ContainsKey(def.Key)){
                var spec=ArrayOf(craft[def.Key]);
                Require(spec.Length==3&&FinishCost.ContainsKey(Text(spec[0])),"Unknown detail asset.");
                estimate=FinishCost[Text(spec[0])];
            }
            cost.Add(estimate);
            int id=ids.Count;ids.Add(def.Key,id);
            var form=new J{{"kind","form"},{"name",def.Key},{"size",5},{"site","land"},{"parts",parts}};
            if(craft.ContainsKey(def.Key))form["kit"]=craft[def.Key];
            string data="!"+Json(form);
            shapes.Add(new J{{"id",id},{"name",def.Key},{"data",data},{"bytes",utf8.GetByteCount(data)},{"settings",Style(def.Key,5,"fixed",0,20,25)}});
        }
        foreach(var v in Rows(doc,"put",120)){
            var a=ArrayOf(v);
            Require(a.Length>=4&&a.Length<=7,"put: [model,x,y,size,yaw?,array?,environment?]");
            string name=Text(a[0]);
            var xy=PointOf(new[]{a[1],a[2]});
            double m=D(a[3]),yaw=a.Length>=5?D(a[4]):0;
            var group=a.Length>=6?Numbers(a[5]):new double[]{1,1,0,0};
            Require(group.Length==4&&group[0]>=1&&group[1]>=1&&group[0]*group[1]<=120&&group[0]==Math.Truncate(group[0])&&group[1]==Math.Truncate(group[1]),"Array: [columns,rows,dx,dy], max 120");
            for(int j=0;j<group[1];j++)for(int i=0;i<group[0];i++){
                double x=xy[0]+group[2]*i,y=xy[1]+group[3]*j;
                Require(x>=0&&x<=100&&y>=0&&y<=100,"Array outside the board for "+name);
                var st=Style(name,m,a.Length>=7?Text(a[6]):"",yaw,20,25);
                int id=Whole(st["id"]);
                if(id>=5&&!placed.Any(q=>Whole(q["id"])==id)){
                    shapes[id-5]["settings"]=new J(st);
                    var recipe=Map(json.DeserializeObject(S(shapes[id-5],"data").Substring(1)));
                    if(S(st,"env")=="water")recipe["site"]="water";
                    recipe["size"]=m;string data="!"+Json(recipe);
                    shapes[id-5]["data"]=data;shapes[id-5]["bytes"]=utf8.GetByteCount(data);
                }
                bool wet=Wet(x,y);
                Require(S(st,"env")=="air"||(S(st,"env")=="water"?wet:!wet||OnDeck(x,y)),"Placement conflicts with authored water: "+name);
                faces+=cost[id];Require(placed.Count<120&&faces<=36000,"Reduce placement count or model parts (120 items, 36000 faces).");
                st["u"]=x/100;st["v"]=y/100;st["uid"]=placed.Count+1;st["label"]=name;
                placed.Add(st);
            }
        }
        foreach(var v in Rows(doc,"labels",32)){
            var a=ArrayOf(v);Require(a.Length==3,"Label: [name,x,y]");
            var xy=PointOf(new[]{a[1],a[2]});
            labels.Add(new J{{"name",Name(Text(a[0]),30)},{"local",""},{"x",xy[0]/100},{"y",xy[1]/100}});
        }
    }
    double Length(double[][] line,string env,string name){
        double sum=0;
        for(int j=1;j<line.Length;j++){
            var a=line[j-1];var b=line[j];
            double dx=b[0]-a[0],dy=b[1]-a[1];
            double len=Math.Sqrt(Square(dx*width/100)+Square(dy*depth/100));
            Require(len>.001,"Route points too close: "+name);
            sum+=len;
            int samples=(int)Math.Ceiling(Math.Max(Math.Abs(dx)*tw,Math.Abs(dy)*th)/50);
            checks+=samples;
            Require(checks<=350000,"Reduce the number of long path segments.");
            double prev=0;
            for(int i=0;i<=samples;i++){
                double x=a[0]+dx*i/samples,y=a[1]+dy*i/samples;
                bool wet=Wet(x,y);
                Require(env=="air"||(env=="water"?wet:!wet||OnDeck(x,y)),"Check "+name+" at "+x.ToString("F2")+","+y.ToString("F2")+" against authored water/decks.");
                double alt=Elev(x,y);
                Require(env!="land"||i==0||Math.Abs(alt-prev)*samples<=len*.7,"Reduce slope or reroute "+name+" (35 degree limit).");
                prev=alt;
            }
        }
        return sum;
    }
    void Motion(){
        foreach(object raw in Rows(doc,"moves",12)){
            var r=Map(raw);
            Keys(r,"model name path size yaw speed seconds delay count gap env alt");
            string key=S(r,"model"),name=Name(r.ContainsKey("name")?S(r,"name"):key,24);
            double m=Get(r,"size",5,.1,5000),speed=Get(r,"speed",18,1,1200);
            string env=S(r,"env");if(env=="")env=key=="boat"?"water":key=="plane"?"air":"land";
            Require(env!="fixed","Moving model needs land, water or air.");
            var line=PathOf(V(r,"path"),2);
            double dist=Length(line,env,name);
            if(r.ContainsKey("seconds")){
                Require(!r.ContainsKey("speed"),"Specify speed or seconds, not both.");
                speed=Math.Round(3.6*dist/Get(r,"seconds",0,.1,86400),4);
            }
            var st=Style(key,m,env,Get(r,"yaw",0,-180,180),speed,Get(r,"alt",25,1,20000));
            int id=Whole(st["id"]),count=Whole(Get(r,"count",1,1,12)),delay=Whole(Get(r,"delay",0,0,86400));
            if(id>=5&&!placed.Any(q=>Whole(q["id"])==id)&&!trips.Any(q=>Whole(q["object"])==id))
                shapes[id-5]["settings"]=new J(st);
            double gap=Get(r,"gap",Math.Max(10,Math.Min(1000,m*1.5)),10,1000);
            Require((count-1)*gap<dist,"Route too short for "+name+" count and gap.");
            troops+=count;moving+=cost[id]*count;
            Require(troops<=64&&moving<=32000,"Reduce moving model count or parts.");
            var pts=line.Select(p=>new double[]{p[0]*(W-1)/100,p[1]*(H-1)/100}).ToArray();
            trips.Add(new J{{"name",name},{"legs",new[]{pts}},{"object",id},{"speed",speed},{"rate",playRate},{"count",count},{"gap",gap},{"grade",35},{"at",0},{"style",st},{"depart",32400+delay}});
        }
        if(trips.Count>0&&trips.Min(q=>Whole(q["depart"]))!=32400)notes.Add("Timeline starts at earliest departure, delays are relative.");
    }
    static string Fill(string template,Dictionary<string,string> values){
        foreach(var key in values.Keys)Require(template.IndexOf(key,StringComparison.Ordinal)>=0&&template.IndexOf(key,StringComparison.Ordinal)==template.LastIndexOf(key,StringComparison.Ordinal),"Mismatched viewer template "+key);
        return Regex.Replace(template,string.Join("|",values.Keys.Select(Regex.Escape)),m=>values[m.Value]);
    }
    public int Run(string[] args){
        Require(args.Length==4||args.Length==6,"Usage: -Sandbox scene.json [-Image plan.png] -OutputDirectory new-folder");
        string dir=null,pic=null;
        for(int i=2;i<args.Length;i+=2){
            if(args[i].ToLowerInvariant()=="-image"&&pic==null)pic=Path.GetFullPath(args[i+1]);
            else if(args[i].ToLowerInvariant()=="-outputdirectory"&&dir==null)dir=Path.GetFullPath(args[i+1]);
            else throw new InvalidDataException("Unrecognized option: "+args[i]);
        }
        Require(dir!=null&&!File.Exists(dir)&&(!Directory.Exists(dir)||!Directory.EnumerateFileSystemEntries(dir).Any()),"Use a new or empty -OutputDirectory.");
        var receipt=Export(Read(args[1],4),pic,dir);
        Console.WriteLine(Json(receipt));return 0;
    }
    public J Export(J input,string pic,string dir,bool verifySheet=false,List<J> reviews=null){
        doc=input;
        Keys(doc,"title width height ground hills areas water decks lines labels models put moves landscape style landforms pads blocks credit paper craft beds plazas playRate classroom decorations labelOwners studio planting studioTypes reliefMode pavement oblique wingLabels sheetFrame");
        if(doc.ContainsKey("sheetFrame"))Require(doc["sheetFrame"] is bool,"sheetFrame expects a boolean.");
        DetailSettings();
        Settings();
        string title=doc.ContainsKey("title")?Name(S(doc,"title"),48):"概念沙盘";
        width=Get(doc,"width",300,10,20000);
        if(pic!=null)Require(File.Exists(pic)&&new FileInfo(pic).Length<40*1024*1024,"Expected a PNG/JPEG up to 40 MiB.");
        var evidence=new J();
        string[] images;
        try{
            using(var src=pic==null?null:Image.FromFile(pic)){
                if(src!=null){
                   Require((src.RawFormat.Guid==ImageFormat.Png.Guid||src.RawFormat.Guid==ImageFormat.Jpeg.Guid)&&src.Width>=16&&src.Height>=16&&(long)src.Width*src.Height<=64000000,"Expected PNG/JPEG of 16 pixels or larger, up to 64 MP.");
                   Require(!doc.ContainsKey("height"),"Omit height with -Image. Original aspect ratio is preserved.");
                }
                depth=src==null?Get(doc,"height",width,2,120000):width*src.Height/src.Width;
                paper=src!=null&&((doc.ContainsKey("paper")&&object.Equals(doc["paper"],true))||IsPaper(src));
                if(paper&&!painted){paint="自然";painted=true;}
                Require(Math.Max(depth,width)<=Math.Min(depth,width)*6,"Aspect ratio limited to 6:1.");
                StudioSettings();
                images=Ground(src);
            }
            bool dry=A(doc,"water").Length==0;
            evidence["dry"]=dry;evidence["layers"]=dry?new J[0]:new[]{new J{{"png",Picture(mask,false)},{"z",0}}};
            Layer(evidence);
            Models();Motion();Plant();
        }finally{if(mask!=null)mask.Dispose();}
        Require(placed.Count+trips.Count+labels.Count+A(doc,"areas").Length+A(doc,"hills").Length+A(doc,"lines").Length+A(doc,"water").Length+shapes.Count+shells.Count>0||pic!=null||landscape,"Empty scene. Supply an image or some geometry.");
        var f=new byte[4*z.Length];Buffer.BlockCopy(z,0,f,0,f.Length);
        var data=new J{
          {"sandbox",new J{{"decks",decks}}},{"title",title},{"english","概念沙盘 · 设计尺度与地势仅供演示"},
          {"exag",1},{"angle",0},{"tilt",46},{"light",.32},{"images",images},{"grid",Convert.ToBase64String(f)},{"labels",labels},
          {"mode","sandbox"},{"original",true},{"style",0},{"textureName",pic==null?"设计底图":"原图贴地"},
          {"range",new[]{lo,hi}},{"shape",new[]{H,W}},{"size",new[]{width,depth}},{"step",step},{"water",new object[0]},
          {"meta",new string[0]},{"source",new[]{pic==null?"底板由场景参数生成。":"底图来自本地输入图，按原始长宽比缩放。","地势、水陆、通行面和速度来自场景描述，未进行地理配准。"}}
        };
        Describe(data);
        // Keep a concept label attached to the original object across history and saved pages.
        if(doc.ContainsKey("classroom")||doc.ContainsKey("paper")){
            var owners=V(doc,"labelOwners") as J;
            foreach(var label in labels){
                if(owners!=null&&owners.ContainsKey(S(label,"name"))){
                    int id=Whole(Bound(owners[S(label,"name")],0,placed.Count,"Label owner"));
                    if(id>0){
                        label["item"]=id;
                        var home=placed[id-1];
                        double dx=(D(label["x"])-D(home["u"]))*width,dy=(D(label["y"])-D(home["v"]))*depth;
                        if(A(doc,"wingLabels").Any(n=>Text(n)==S(label,"name"))&&Math.Abs(dx)+Math.Abs(dy)>.0001)
                            label["pinOffset"]=new[]{dx,dy,D(home["angle"]),D(home["m"])};
                    }
                    continue;
                }
                var owner=placed.FirstOrDefault(q=>Math.Abs(D(q["u"])-D(label["x"]))<.00002&&Math.Abs(D(q["v"])-D(label["y"]))<.00002);
                if(owner!=null)label["item"]=owner["uid"];
            }
        }
        if(doc.ContainsKey("classroom"))data["classroom"]=object.Equals(doc["classroom"],true);
        if(doc.ContainsKey("decorations")){
            var idsDecor=Rows(doc,"decorations",120).Select(v=>Whole(Bound(v,1,placed.Count,"Decoration id"))).Distinct().ToArray();
            foreach(int uid in idsDecor)placed[uid-1]["decoration"]=true;
        }
        var models=new J{{"version",2},{"active",shapes.Count==0?0:5},{"items",placed},{"files",shapes},{"stock",new J()}};
        var marks=new J{{"format",1},{"items",new object[0]},{"grid",new[]{W,H}},{"route",false},{"custom",models},{"areaDone",true}};
        if(trips.Count>0)marks["motion"]=new J{{"version",2},{"index",0},{"counter",trips.Count},{"trips",trips},{"parallel",trips.Count>1},
           {"plan",new J{{"sec",0},{"dial",playRate},{"was",trips.Count>1},{"visible",false},{"compact",true}}}};
        string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets");
        string template=File.ReadAllText(Path.Combine(root,"viewer.html"),utf8);
        Require(template.Contains("SANDBOX"),"Use matching sandbox preview viewer assets.");
        // Same initial fit as the footprint layer in viewer/core/camera.js.
        // Set the template default before inserting any user-provided text.
        if(shells.Count==0&&object.Equals(V(doc,"sheetFrame"),true))
            template=template.Replace("urbanView=false;","urbanView=true;");
        var labelsSource=File.ReadAllText(Path.Combine(root,"labels.js"),utf8);
        if(verifySheet)Require(!String.IsNullOrWhiteSpace(labelsSource),"Missing label runtime.");
        var reviewed=WithWalkHints(template,evidence,reviews);
        if(offers.Count>0)reviewed=WithSites(reviewed,evidence,models);
        var parts=new Dictionary<string,string>{
          {"__LABELS__",labelsSource},
          {"__DATA__",Safe(data)},
          {"id=\"ct3Evidence\">null","id=\"ct3Evidence\">"+Safe(evidence)},
          {"id=\"savedMarks\">{\"items\":[],\"route\":false}","id=\"savedMarks\">"+Safe(marks)}
        };
        var html=Fill(reviewed,parts);
        const int limit=5*1024*1024;
        if(reviewed!=template&&utf8.GetByteCount(html)>limit){
            // A diagnostic overlay must never evict the original scene.
            evidence.Remove("walkHints");
            if(evidence.Remove("pendingSites")){
                models["files"]=shapes;
                models["active"]=shapes.Count==0?0:5;
                Repairs.Clear();
                parts["id=\"savedMarks\">{\"items\":[],\"route\":false}"]="id=\"savedMarks\">"+Safe(marks);
            }
            parts["id=\"ct3Evidence\">null"]="id=\"ct3Evidence\">"+Safe(evidence);
            html=Fill(template,parts);
            notes.Add("网页接近大小上限，保留原场景。按回执核对路线和漏放物件，本页省略附加提示与补放模板。");
        }
        ViewerProtocol.Accept(html);
        if(verifySheet)Require(html.TrimEnd().EndsWith("</html>",StringComparison.OrdinalIgnoreCase)
            &&html.Contains("</body>"),"Incomplete offline viewer.");
        byte[] bytes=utf8.GetBytes(html);
        Require(bytes.Length<=limit,"Page exceeds 5 MiB. Reduce scene complexity.");
        Directory.CreateDirectory(dir);
        string file=Path.Combine(dir,"index.html");
        using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write))stream.Write(bytes,0,bytes.Length);
        // For Sheet, compare expected bytes here with the disk hash in Describe.
        string digest;
        if(verifySheet){
            using(var sha=System.Security.Cryptography.SHA256.Create())
                digest=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
        }else digest=Hash(file);
        return new J{{"mode","sandbox"},{"status","READY"},{"viewer","native-2.2"},{"planting",understory},{"output",file},{"bytes",bytes.Length},
          {"models",shapes.Count},{"placed",placed.Count},{"labels",labels.Count},{"routes",trips.Count},{"actors",troops},
          {"blocks",shells.Count},{"courts",courts},{"landscape",TerrainCaption()},{"style",paint},{"paper",paper},{"elevationRange",new[]{lo,hi}},
          {"offline",true},{"measured",false},{"renderChecked",false},{"notes",notes},{"sha256",digest}};
    }
 }
}
