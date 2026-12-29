// A user-authored diagram is a separate kind of input. It never passes GIS review.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Globalization;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 static double[] CPoint(object obj){
   var p=Numbers(obj);
   Require(p.Length==2 && p.All(x=>x>=0 && x<=1),"Use [x,y] fractions in 0..1, measured from top left.");
   return p;
 }
 static J CLayout(J layout) {
   foreach(string k in layout.Keys) Require(In(k,"stage","food","medical","gates","paths","objects","trees","width_m","size","water","focus"),"Unknown layout field "+k);
   foreach(string k in new[]{"stage","food","medical","focus"})if(layout.ContainsKey(k)) CPoint(layout[k]);
   if(layout.ContainsKey("size"))Require(Between(layout,"size",0.35,1.6),"size must be in 0.35..1.6");
   if(layout.ContainsKey("width_m"))Require(Between(layout,"width_m",1,100000),"Enter a positive design width in metres (1–100000)");
   foreach(string k in new[]{"trees","water"})if(layout.ContainsKey(k))Require(layout[k] is bool,"Use true or false for "+k);
   var gates=A(layout,"gates");var paths=A(layout,"paths");
   Require(gates.Length<=8 && paths.Length<=8,"Maximum eight routes.");
   Require(gates.Length==0 || paths.Length==0,"Provide paths or gates. A path begins at its own gate.");
   foreach(var g in gates) CPoint(g);
   foreach(var path in paths){
     var points=ArrayOf(path);
     Require(points.Length>=2 && points.Length<=96,"A path needs 2–96 points.");
     double[] prev=null;
     foreach(var point in points){
       var p=CPoint(point);
       Require(prev==null || !prev.SequenceEqual(p),"Remove duplicate adjacent points.");
       prev=p;
     }
   }
   var objects=A(layout,"objects");Require(objects.Length<=96,"Maximum 96 objects.");
   foreach(var obj in objects){
      CPoint(V(obj,"at"));
      Require(In(S(obj,"type"),"hall","tower","tent","tree","pin","house","booth","flag"),"Unknown object type");
      Require(S(obj,"name").Length<=30,"Limit a label to 30 characters.");
      if(Map(obj).ContainsKey("size"))Require(Between(obj,"size",0.1,5),"Use object size in 0.1..5.");
      if(Map(obj).ContainsKey("angle"))Require(Between(obj,"angle",-360,360),"Use angle in degrees.");
   }
   return layout;
 }
 static int Concept(string[] args) {
   Require(args.Length>=2,"Usage: map-check.exe -Concept plan.png [-Preset festival|expo|plain] [-Title name] [-Layout plan.json] -OutputDirectory new-folder");
   var path=Path.GetFullPath(args[1]);
   Require(File.Exists(path)&&new FileInfo(path).Length<=40*1024*1024,"Expected a PNG or JPEG up to 40 MiB.");
   var flags=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   for(int i=2;i<args.Length;i+=2){
      string key=args[i].ToLowerInvariant();
      Require(i+1<args.Length&&In(key,"-title","-preset","-layout","-outputdirectory")&&!flags.ContainsKey(key),"Invalid concept argument "+args[i]);
      flags[key]=args[i+1];
   }
   string preset=flags.ContainsKey("-preset")?flags["-preset"].ToLowerInvariant():"plain";
   Require(In(preset,"festival","expo","plain"),"Choose festival, expo or plain.");
   var title=flags.ContainsKey("-title")?flags["-title"].Trim():preset=="festival"?"音乐节沙盘":preset=="expo"?"会展沙盘":"场地沙盘";
   Require(title.Length>0 && title.Length<=52 && !title.Any(char.IsControl),"Choose a title of 1–52 characters.");
   var layout=CLayout(flags.ContainsKey("-layout")?Read(flags["-layout"],1):new J());
   string dir=Path.GetFullPath(flags.ContainsKey("-outputdirectory")?flags["-outputdirectory"]:"concept");
   Require(!File.Exists(dir)&&(!Directory.Exists(dir)||!Directory.EnumerateFileSystemEntries(dir).Any()),"Choose an empty or new output directory.");
   string image;int w,h;
   using(var src=Image.FromFile(path)){
     Require(src.RawFormat.Guid==ImageFormat.Png.Guid||src.RawFormat.Guid==ImageFormat.Jpeg.Guid,"Use a PNG or JPEG image.");
     Require(src.Width>=32&&src.Height>=32&&(long)src.Width*src.Height<=64000000,"Use a 32 px or larger image under 64 megapixels.");
     Require(Math.Max(src.Width,src.Height)<=Math.Min(src.Width,src.Height)*6,"Use a map with aspect ratio between 1:6 and 6:1.");
     double factor=Math.Min(1.0,2048.0/Math.Max(src.Width,src.Height));
     w=(int)Math.Round(src.Width*factor);h=(int)Math.Round(src.Height*factor);
     using(var bmp=new Bitmap(w,h,PixelFormat.Format24bppRgb))
     using(var mem=new MemoryStream()){
       using(var g=Graphics.FromImage(bmp)){
         g.Clear(Color.White); g.InterpolationMode=InterpolationMode.HighQualityBicubic;
         g.DrawImage(src,new Rectangle(0,0,w,h));
       }
       using(var pars=new EncoderParameters(1)){
         pars.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,82L);
         bmp.Save(mem,ImageCodecInfo.GetImageEncoders().Single(x=>x.FormatID==ImageFormat.Jpeg.Guid),pars);
       }
       image=Convert.ToBase64String(mem.ToArray());
     }
   }
   string tpl;
   using(var res=Assembly.GetExecutingAssembly().GetManifestResourceStream("Concept.gz"))
   using(var reader=new StreamReader(new GZipStream(res,CompressionMode.Decompress),utf8)) tpl=reader.ReadToEnd();
   var config=new J{{"version",1},{"title",title},{"preset",preset},{"layout",layout},{"w",w},{"h",h}};
   var data=Convert.ToBase64String(utf8.GetBytes(Json(config)));
   string html=tpl.Replace("__CONFIG_B64__",data).Replace("__PLAN_B64__",image);
   Directory.CreateDirectory(dir);
   var file=Path.Combine(dir,"index.html");
   using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write)){
     var bytes=utf8.GetBytes(html);output.Write(bytes,0,bytes.Length);
   }
   Console.WriteLine(Json(new J{{"mode","concept"},{"preset",preset},{"output",file},{"bytes",new FileInfo(file).Length},
     {"image",new[]{w,h}},{"sha256",Hash(file)},{"offline",true},{"measured",false},
     {"status","Concept page packaged. Ready to deliver. Layout is illustrative only; no measured heights, safety or navigation claims."}}));
   return 0;
 }
}
