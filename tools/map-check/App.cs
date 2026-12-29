// Offline evidence gate and lightweight scene packer. No network, script hosts or third-party runtimes.
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using J=System.Collections.Generic.Dictionary<string,object>;
using System.Reflection;
[assembly:AssemblyTitle("Contour to 3D | Map check")]
[assembly:AssemblyDescription("Verify terrain inputs and package an offline interactive map")]
[assembly:AssemblyProduct("Contour to 3D Skill")]
[assembly:AssemblyVersion("1.1.0.0")]
partial class Admission {
 static readonly UTF8Encoding utf8=new UTF8Encoding(false,true);
 static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=128*1024*1024,RecursionLimit=64};
 static string Text(object v){return v as string??"";}
 static bool Blank(string v){return String.IsNullOrWhiteSpace(v);}
 static J Map(object value){return value as J??new J();}
 static object V(object d,string k){object v;return d is J && ((J)d).TryGetValue(k,out v)?v:null;}
 static string S(object d,string k){return Text(V(d,k)).Trim();}
 static bool Yes(object d,string k){return Object.Equals(V(d,k),true);}
 static bool In(string value,params string[] list){return list.Contains(value);}
 static object[] ArrayOf(object v){
   if(v==null)return new object[0];if(v is object[])return (object[])v;
   Require(v is IList,"Expected a JSON array");return ((IList)v).Cast<object>().ToArray();
 }
 static object[] A(object d,string k){return ArrayOf(V(d,k));}
 static bool Numeric(object n){
   if(!(n is double||n is int||n is long||n is decimal||n is float))return false;
   double q=Convert.ToDouble(n);return !Double.IsNaN(q)&&!Double.IsInfinity(q);
 }
 static double D(object n){Require(Numeric(n),"Use numeric values, not strings or flags");return Convert.ToDouble(n);}
 static double N(object d,string k){return D(V(d,k));}
 static bool Between(object d,string k,double lo,double hi){return Numeric(V(d,k))&&N(d,k)>=lo&&N(d,k)<=hi;}
 static int Whole(object n){double x=D(n);Require(x>=Int32.MinValue&&x<=Int32.MaxValue&&x==Math.Truncate(x),"Expected integer");return (int)x;}
 static double[] Numbers(object input){return ArrayOf(input).Select(D).ToArray();}
 static string Json(object v){return json.Serialize(v);}
 static void Require(bool value,string message){if(!value)throw new InvalidDataException(message);}
 static J Read(string path,int max=16){
   Require(new FileInfo(path).Length<=max*1048576L,"Crop or simplify the source file: "+Path.GetFileName(path));
   object obj=json.DeserializeObject(File.ReadAllText(path,utf8));Require(obj is J,"Expected JSON object in "+Path.GetFileName(path));return (J)obj;
 }
 static string Hash(string f){using(var stream=File.OpenRead(f))using(var algo=SHA256.Create())return BitConverter.ToString(algo.ComputeHash(stream)).Replace("-","");}
 static int[] Dims(string file){using(var image=Image.FromFile(file)){Require(image.Width>=2&&image.Height>=2,"Image too small");return new[]{image.Width,image.Height};}}
 static int[] Npy(string path){
   using(var b=new BinaryReader(File.OpenRead(path))){
     Require(b.ReadByte()==147&&Encoding.ASCII.GetString(b.ReadBytes(5))=="NUMPY","Invalid NPY");
     int v=b.ReadByte();b.ReadByte();Require(v>=1&&v<=3,"Unsupported NPY version");
     int n=v==1?b.ReadUInt16():b.ReadInt32();Require(n>=10 && n<=65536,"Invalid NPY header length");
     string header=Encoding.ASCII.GetString(b.ReadBytes(n));
     var m=Regex.Match(header,@"'shape'\s*:\s*\((\d+),\s*(\d+),?\)");
     var f=Regex.Match(header,@"'descr'\s*:\s*'[<|>=]([fiu])([1248])'");
     Require(m.Success&&f.Success,"DEM must be a single numeric band");
     int h=Int32.Parse(m.Groups[1].Value),w=Int32.Parse(m.Groups[2].Value),bytes=Int32.Parse(f.Groups[2].Value);
     Require(w>=2&&h>=2&&checked((long)w*h*bytes)==b.BaseStream.Length-b.BaseStream.Position,"Incomplete DEM");return new[]{w,h};
   }
 }
 readonly string here=AppDomain.CurrentDomain.BaseDirectory;
 J cfg,r,goal,features,scene;
 J report=new J{{"terrain","REVIEW"},{"roads","OFF"},{"buildings","OFF"},{"transport","OFF"},{"intent","ASK_GOAL"},{"next_step","Ask for desired use and closest viewing distance first. Then request only missing maps."}};
 Dictionary<string,string> stamps=new Dictionary<string,string>(StringComparer.Ordinal),paths=new Dictionary<string,string>(StringComparer.Ordinal);
 List<string> missing=new List<string>();
 string project,folder,kind,reviewFile,reviewHash,vectorFile;
 double[] size,mpp;
 int[] px,grid;
 bool noWater,hasWater,verified;
 int labelCount;
 string Src(string name){
   Require(!Blank(name)&&!Path.IsPathRooted(name)&&!name.Contains(":"),"Use a project-relative source path");
   string key="file:"+name;
   if(paths.ContainsKey(key))return paths[key];
   string file=Path.GetFullPath(Path.Combine(folder,name));
   Require(file.StartsWith(folder,StringComparison.OrdinalIgnoreCase)&&File.Exists(file),"Missing or outside project: "+name);
   for(string item=file;item!=null&&item.Length>=folder.Length;item=Path.GetDirectoryName(item))
     Require((File.GetAttributes(item)&FileAttributes.ReparsePoint)==0,"Use real project files for the inputs");
   paths[key]=file;stamps[key]=Hash(file);return file;
 }
 void CheckUnchanged(){
   foreach(var kv in paths)Require(Hash(kv.Value)==stamps[kv.Key],"Source changed during generation. Discard output: "+kv.Key);
   if(reviewFile!=null)Require(Hash(reviewFile)==reviewHash,"Review changed during generation. Discard output");
 }
 void Inspect(){
   paths["project"]=project;stamps["project"]=Hash(project);cfg=Read(project);
   size=Numbers(V(cfg,"size_m"));
   Require(size.Length==2&&size.Min()>0&&size.Max()/size.Min()<25,"Supply two positive metric dimensions or split a long strip");
   var sources=A(cfg,"sources");Require(sources.Any(v=>!Blank(Text(v))||!Blank(S(v,"label"))||!Blank(S(v,"url"))),"Document data sources or identify a synthetic example");
   var modes=new[]{"dem","raster","lines"}.Where(k=>V(cfg,k)!=null).ToArray();
   Require(modes.Length==1,"Choose one elevation source. A colour image alone is insufficient");
   kind=modes[0];if(!Blank(S(cfg,"texture")))px=Dims(Src(S(cfg,"texture")));
   if(kind=="dem"){
     var dem=Src(S(cfg,"dem"));grid=dem.EndsWith(".npy",StringComparison.OrdinalIgnoreCase)?Npy(dem):Dims(dem);
     px=px??grid;
     Require(!Yes(cfg,"native_grid")||((long)grid[0]*grid[1]<=1200000&&grid.Max()<=2400),"Split this DEM or lower output resolution");
   }else{
     var levels=new HashSet<double>();
     if(kind=="raster"){
       Require(px!=null,"Calibrated scans need an image");
       var seen=new Dictionary<string,double>();
       foreach(var seed in A(V(cfg,"raster"),"seeds")){
          var p=ArrayOf(seed);Require(p.Length>=3&&D(p[0])>=0&&D(p[1])>=0&&D(p[0])<px[0]&&D(p[1])<px[1],"Invalid contour seed");
          string key=D(p[0])+"/"+D(p[1]);double z=D(p[2]);
          Require(!seen.ContainsKey(key)||seen[key]==z,"Conflicting contour seeds");seen[key]=z;levels.Add(z);
       }
     }else{
       var fc=Read(Src(S(cfg,"lines")),64);Require(S(fc,"type")=="FeatureCollection","Expected GeoJSON contours");
       string key=Blank(S(cfg,"field"))?"elevation":S(cfg,"field");
       foreach(object f in A(fc,"features")){
         var g=V(f,"geometry");string type=S(g,"type");
         Require(In(type,"LineString","MultiLineString"),"Invalid contour geometry");
         object z=V(V(f,"properties"),key);
         object[] parts=type=="LineString"?new[]{V(g,"coordinates")}:A(g,"coordinates");
         foreach(var part in parts){
           var line=ArrayOf(part);Require(line.Length>=2,"Empty contour line");
           foreach(var pt in line){
             var v=ArrayOf(pt);Require(v.Length>=2&&Numeric(v[0])&&Numeric(v[1]),"Invalid contour coordinate");
             if(z==null){Require(v.Length>2,"Missing contour elevation");z=v[2];}
             if(v.Length>2&&V(V(f,"properties"),key)==null)Require(D(v[2])==D(z),"Unequal elevations on one contour");
           }
         }
         levels.Add(D(z));
       }
       if(px==null)px=A(cfg,"pixels").Select(Whole).ToArray();
     }
     Require(levels.Count>=3,"Calibrate at least three distinct contour levels, or supply a DEM");
   }
   Require(px!=null&&px.Length==2&&px.Min()>1,"Missing primary image dimensions");
   mpp=new[]{size[0]/(px[0]-1),size[1]/(px[1]-1)};
   var water=A(cfg,"water");hasWater=water.Length>0||!Blank(S(cfg,"route_mask"));
   foreach(var b in water){
     Require(Numeric(V(b,"level_m")),"Verify water levels");
     Require(Dims(Src(S(b,"mask"))).SequenceEqual(px),"Water mask dimensions differ from map");
   }
   if(!Blank(S(cfg,"route_mask"))){
     Require(water.Length==0,"Do not combine route_mask with water");
     Require(Dims(Src(S(cfg,"route_mask"))).SequenceEqual(px),"Route mask dimensions differ from map");
   }
   if(!Blank(S(cfg,"transport")))Src(S(cfg,"transport"));
   object labels=V(cfg,"labels");
   if(labels is string){
     labels=json.DeserializeObject(File.ReadAllText(Src(Text(labels)),utf8));if(labels is J)labels=V(labels,"labels");
   }
   if(labels!=null)labelCount=ArrayOf(labels).Count(v=>!Blank(S(v,"name"))||!Blank(S(v,"local")));
   report["method"]=kind;report["image_pixels"]=px;report["dem_pixels"]=grid;report["metres_per_pixel"]=mpp;report["input_sha256"]=stamps;
   ReadReferences();
   Require(Blank(S(cfg,"scene_geojson"))||Blank(S(cfg,"scene_layers")),"Do not stack overlapping scene sources");
   foreach(string k in new[]{"scene_geojson","scene_layers"})if(!Blank(S(cfg,k)))vectorFile=Src(S(cfg,k));
 }
 void Review(){
   reviewHash=Hash(reviewFile);r=Read(reviewFile);goal=Map(V(r,"goal"));
   foreach(var pair in stamps)Require(String.Equals(S(V(r,"input_sha256"),pair.Key),pair.Value,StringComparison.OrdinalIgnoreCase),"Missing review or changed input: "+pair.Key);
   string detail=S(goal,"detail");
   Require(Yes(goal,"confirmed")&&!Blank(S(goal,"purpose"))&&!Blank(S(goal,"evidence"))&&In(detail,"overview","district","building"),
     "ASK_GOAL - Confirm intended use and closest viewing distance before requesting maps. Do not assume a lower level.");
   report["intent"]=detail;
   foreach(string k in new[]{"north_up","rectified","aligned","legend_checked","elevation_checked","water_checked"})Require(Yes(r,k),"Verify "+k+" from source evidence");
   Require(S(r,"elevation_unit")=="m"&&!Blank(S(r,"scale_evidence"))&&!Blank(S(r,"elevation_evidence")),"Need metric scale and elevation evidence");
   string scale=S(r,"scale_method");Require(In(scale,"georeferenced","measured","synthetic"),"Check scale method");
   if(scale=="synthetic")Require(Regex.IsMatch(Json(V(cfg,"sources")),"synthetic|simulation",RegexOptions.IgnoreCase),"Identify synthetic data in sources");
   if(scale=="measured"){
      var tested=new HashSet<string>();
      foreach(var line in A(r,"check_distances")){
        string axis=S(line,"axis");int i=axis=="x"?0:1;double n=N(line,"pixels"),metres=N(line,"metres");
        Require(In(axis,"x","y")&&n>=50&&metres>0&&n<=px[i]-1&&Math.Abs(n*mpp[i]/metres-1)<=.03,"Check measured distances in X and Y within 3 percent");tested.Add(axis);
      }
      Require(tested.Count==2,"Provide independent X and Y reference distances");
   }
   Require(kind!="dem"||Between(r,"valid_fraction",.95,1),"Check no-data and crop to at least 95 percent valid DEM");
   if(detail!="overview"&&!Yes(goal,"detail_checked"))missing.Add("resolution at the requested zoom");
   if(detail=="building"&&(!Between(goal,"position_tolerance_m",1e-8,Double.MaxValue)||!Between(goal,"verified_error_m",0,N(goal,"position_tolerance_m"))||Blank(S(goal,"accuracy_source"))))
      missing.Add("independent positional accuracy within requested tolerance");
   if(Yes(goal,"requires_exact_models"))missing.Add("as-built geometry and heights. Generic building prefabs do not meet this goal");
   if(V(r,"unresolved_conflicts")!=null&&!Object.Equals(V(r,"unresolved_conflicts"),false))missing.Add("resolve conflicting sources or omit disputed features");
   ReviewReferences();
   verified=Yes(r,"overlay_verified")&&Between(r,"registration_error_px",0,2);noWater=!hasWater&&Yes(r,"no_water_in_extent");
   if(verified){
     if(!Blank(S(r,"road_evidence"))&&In(S(r,"road_origin"),"source_vectors","reviewed_trace"))report["roads"]="SOURCE_ONLY";
     if(!Blank(S(r,"building_evidence"))&&S(r,"building_origin")=="source_vectors")report["buildings"]="FOOTPRINT_REVIEW";
     if(!Blank(S(r,"building_evidence"))&&S(r,"building_origin")=="reviewed_trace"&&Between(r,"typical_short_side_px",8,Double.MaxValue))report["buildings"]="CANDIDATES_ONLY";
   }
   ReadScene();
   var need=new HashSet<string>(A(goal,"required_layers").Select(Text));
   if(detail=="building")need.Add("buildings");
   foreach(string key in need){
     bool ok;
     switch(key){
       case "terrain":ok=true;break;
       case "roads":ok=A(scene,"roads").Length>0;break;
       case "buildings":ok=A(scene,"sites").Length>0||A(scene,"masses").Length>0;break;
       case "airport":ok=A(features,"locations").Any(x=>S(x,"id")=="airport");break;
       case "runway":ok=A(features,"runways").Length>0;break;
       case "station":ok=A(features,"locations").Any(x=>S(x,"id")=="station");break;
       case "rail":ok=A(features,"rail").Length>0;break;
       case "water":ok=hasWater;break;
       case "route":ok=hasWater||noWater;break;
       case "labels":ok=labelCount>0;break;
       default:throw new InvalidDataException("Unknown required layer: "+key);
     }
     if(!ok)missing.Add(key);
   }
   Require(missing.Count==0,"ASK_FOR_MAPS - "+String.Join(", ",missing)+". Ask for matching evidence or explicit approval of a revised goal.");
   report["terrain"]="PASS";report["next_step"]="Ready only for the reviewed scope";
 }
 // Optional reading aid for one uncalibrated drawing. No crop, correction or
 // resampling of the original supplied to Board. Never enters the viewer.
 // No recursive discovery. Ambiguous projects still require an explicit source.
 static string GuideSource(string[] args){
  Require(args.Length==2||args.Length==3,"-Board -Guide [image.jpg]");
  if(args.Length==3)return Path.GetFullPath(args[2]);
  var images=Directory.EnumerateFiles(Directory.GetCurrentDirectory())
   .Where(x=>In(Path.GetExtension(x).ToLowerInvariant(),".jpg",".jpeg",".png",".webp",".bmp",".gif",".tif",".tiff",".heic",".pdf",".svg",".dem",".asc",".geotiff"))
   .Take(2).ToArray();
  Require(images.Length==1,"请指定唯一原图 -Board -Guide 原图.jpg。多图或测绘数据按配准与准入流程处理。");
  return images[0];
 }
 static string GuideArgument(string path){
  string root=Directory.GetCurrentDirectory().TrimEnd('\\')+"\\";
  if(path.StartsWith(root,StringComparison.OrdinalIgnoreCase))path=".\\"+path.Substring(root.Length);
  return "'"+Regex.Replace(path,@"['\u2018\u2019\u201a\u201b]","'$0")+"'";
 }
 static int BoardGuide(string[] args){
  string file=GuideSource(args);
  Require(File.Exists(file)&&In(Path.GetExtension(file).ToLowerInvariant(),".jpg",".jpeg",".png"),"Use one source JPEG or PNG.");
  using(var src=Image.FromFile(file)){
   Require(src.Width>=2&&src.Height>=2,"Image too small");
   const int margin=34;
   double ratio=Math.Min(2,1536.0/Math.Max(src.Width,src.Height));
   int w=Math.Max(1,(int)Math.Round(src.Width*ratio)),h=Math.Max(1,(int)Math.Round(src.Height*ratio));
   using(var b=new Bitmap(w+2*margin,h+2*margin))
   using(var g=Graphics.FromImage(b))
   using(var pen=new Pen(Color.FromArgb(98,27,85,154),1))
   using(var font=new Font(FontFamily.GenericSansSerif,14,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var align=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
    g.Clear(Color.White);
    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
    g.DrawImage(src,new Rectangle(margin,margin,w,h),0,0,src.Width,src.Height,GraphicsUnit.Pixel);
    pen.DashPattern=new float[]{4,6};
    for(int i=0;i<=100;i+=5){
     int x=margin+(int)Math.Round(i*(w-1)/100.0),y=margin+(int)Math.Round(i*(h-1)/100.0);
     if(i%10==0){
      if(w>=320||i%50==0){
       g.DrawLine(pen,x,margin,x,margin+h-1);
       foreach(int v in new[]{margin/2,h+margin+margin/2})g.DrawString(i.ToString(),font,Brushes.MidnightBlue,x,v,align);
      }
      if(h>=240||i%50==0){
       g.DrawLine(pen,margin,y,margin+w-1,y);
       foreach(int u in new[]{margin/2,w+margin+margin/2})g.DrawString(i.ToString(),font,Brushes.MidnightBlue,u,y,align);
      }
     }else{
      if(w>=320)foreach(int v in new[]{margin-5,h+margin})g.DrawLine(Pens.SlateGray,x,v,x,v+4);
      if(h>=240)foreach(int u in new[]{margin-5,w+margin})g.DrawLine(Pens.SlateGray,u,y,u+4,y);
     }
    }
    var folder=Directory.CreateDirectory(".ct3-guides");
    string guide=Path.Combine(folder.FullName,Guid.NewGuid().ToString("N")+".jpg");
    using(var stream=new FileStream(guide,FileMode.CreateNew,FileAccess.Write))b.Save(stream,System.Drawing.Imaging.ImageFormat.Jpeg);
    Console.WriteLine("Read once: "+guide);
    Console.WriteLine("读图一次。左上 0 0，右下 100 100。下一次直接运行下行，只替换引号中的场景，用分号分隔。");
    Console.WriteLine("& "+GuideArgument(Assembly.GetExecutingAssembly().Location)+" -Board '标题;草图 自动;按图填写' "+GuideArgument(file));
    Console.WriteLine("水框 名 左 上 右 下｜桥 名 岸X Y 对岸X Y 宽｜主体 类型 名 X Y 宽｜一组 类型 名 宽 X Y X Y …（宽只写一次，之后全是坐标对）｜径线 - X Y X Y …｜沿路 名 X Y X Y …。直路只写两端，弯路加转折，桥写岸端。");
   }
  }
  return 0;
 }
 static int Main(string[] args){
  Console.OutputEncoding=utf8;System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
  try{
            // Leave reviewed project admission and all legacy entry points intact.
            if(args.Length>0&&String.Equals(args[0],"-Board",StringComparison.OrdinalIgnoreCase)){
                if(args.Length>=2&&String.Equals(args[1],"-Guide",StringComparison.OrdinalIgnoreCase))return BoardGuide(args);
                if(args.Length==2&&In(args[1].ToLowerInvariant(),"--help","-help","-h","/?","help")){
                    Console.WriteLine("手绘图可先用 -Board -Guide [原图.jpg] 返回一张读图参考，实际建模仍使用原图。仅当前文件夹恰好一张图时可省略路径。");
                    Console.WriteLine("主体 类型 名 X Y 宽；一组 类型 名 宽 X Y X Y …（同类 2–12 处）。教堂、城堡、灯塔、帆船可直接使用，帆船需水面。桥给两岸端点。");
                    Console.WriteLine("map-check.exe -Board '标题;识图 自动;点 起点 12 80;点 终点 65 30;路经 - 12 80 12 30 65 30;行 访客 12 80 65 30 1 1 18 人 1.8' 原图.jpg [新目录]");
                    Console.WriteLine("图上左上 0 0，右下 100 100。根据原图换坐标。一次命令内可组合以下内容，各段用分号分隔。");
                    Console.WriteLine("识图 自动/平面/混合/地形。默认可编辑，课堂 开 才进入展示模式。标定工程用 -Board -Project，沿用原核验。");
                    Console.WriteLine("点 名 X Y 只标地名。路经 名 X1 Y1 X2 Y2 ... 画路。行 名 起X 起Y 终X 终Y 路数 每路人数 秒数 人 尺寸 创建可播放行人。");
                    Console.WriteLine("楼框/绿框/水框/场框/装饰 名 左 上 右 下。立面 门 名 左柱X Y 右柱X Y 金。桥 名 岸X Y 岸X Y 宽。名称省略用 -。");
                    Console.WriteLine("普通单图读一次后直接生成，无需测试文件。核对退出码 0、READY、PASS、Delivery link 并带上局限。");
                    return 0;
                }
                if(args.Length>1&&String.Equals(args[1],"-Project",StringComparison.OrdinalIgnoreCase))
                    args=args.Skip(1).ToArray();
                else return QuickPlan.Board(args);
            }
            if(args.Length>0&&String.Equals(args[0],"-Sheet",StringComparison.OrdinalIgnoreCase))return QuickPlan.Sheet(args);
   if(args.Length>0&&String.Equals(args[0],"-Sketch",StringComparison.OrdinalIgnoreCase))return QuickPlan.Sketch(args);
   if(args.Length>0&&String.Equals(args[0],"-Quick",StringComparison.OrdinalIgnoreCase))return QuickPlan.Run(args);
   if(args.Length>0&&String.Equals(args[0],"-Sandbox",StringComparison.OrdinalIgnoreCase))return new Diagram().Run(args);
   if(args.Length>0&&String.Equals(args[0],"-Concept",StringComparison.OrdinalIgnoreCase))return Concept(args);
   if(args.Length>0&&args[0]=="-RoofCandidates")return RoofCandidates(args);
   if(args.Length>0&&In(args[0],"-Place","-Drawing","-Overlay"))return new Atlas().Run(args);
   if(args.Length==3&&args[0]=="-Receipt")return Receipts.Read(Path.GetFullPath(args[1]),args[2]);
   if(args.Length>0&&(args[0]=="-Live"||args[0]=="-Put"||args[0]=="-Refine"))return Studio(args);
   var opt=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   foreach(string a in args)if(a=="--help"||a=="/?"||a=="-Help"){
     Console.WriteLine("map-check.exe -Board 'Title;识图 自动|平面|地形|混合' image [new-folder] | -Board -Project project.json -Review review.json -Build -OutputDirectory new-folder");
     Console.WriteLine("map-check.exe -Sheet 'title;optional labels' [image] [new-folder]   (one coloured floor plan; do not trace buildings by hand)");
     Console.WriteLine("map-check.exe -Sketch 'plan' [image] [new-folder] | quick.ps1 'plan' [image] [new-folder] | map-check.exe -Quick request.json\nmap-check.exe -Sandbox scene.json [-Image plan.png] -OutputDirectory new-folder   (native editable conceptual viewer)");
     Console.WriteLine("map-check.exe -Concept plan.png [-Preset plain|festival|expo] [-Layout layout.json] [-Title name] -OutputDirectory new-folder\nmap-check.exe -Place title [-Page en:Article] [-Need labels,roads,buildings,water] -OutputDirectory new-folder\nmap-check.exe -Drawing design.json | -Overlay registered.json -OutputDirectory new-folder\nmap-check.exe -Project project.json [-Review review.json] [-Build -OutputDirectory new-folder] [-KeepTextures]");return 0;}
   for(int i=0;i<args.Length;i++){
     string k=args[i].TrimStart('-').ToLowerInvariant();
     Require(In(k,"project","review","outputdirectory","build","keeptextures")&&!opt.ContainsKey(k),"Invalid option "+args[i]);
     if(In(k,"build","keeptextures"))opt[k]="true";else{Require(++i<args.Length,"Missing argument");opt[k]=args[i];}
   }
   Require(opt.ContainsKey("project"),"Specify -Project project.json");
   var app=new Admission();app.project=Path.GetFullPath(opt["project"]);app.folder=Path.GetDirectoryName(app.project).TrimEnd('\\')+"\\";
   app.Inspect();
   if(opt.ContainsKey("review")){app.reviewFile=Path.GetFullPath(opt["review"]);app.Review();}
   if(opt.ContainsKey("build")){
     Require(opt.ContainsKey("review"),"Review required before build");
     Require(opt.ContainsKey("outputdirectory"),"Specify a new output directory");
     app.Build(Path.GetFullPath(opt["outputdirectory"]).TrimEnd('\\'),opt.ContainsKey("keeptextures"));
   }
   Console.WriteLine(Json(app.report));return 0;
  }catch(Exception e){Console.Error.WriteLine("MAP BLOCKED - "+e.Message);return 2;}
 }
}
