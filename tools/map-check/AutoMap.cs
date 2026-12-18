// Local generation entry points. No shell plug-ins or runtime downloads.
// The online path contacts fixed HTTPS services, the drawing path never calls a network API.
using System;
using System.IO;
using System.Text;
using System.Net;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Threading.Tasks;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class Atlas {
  const double half=20037508.342789244,rad=6378137.0;
  const int Z=14, DEMZ=13, cells=1<<Z;
  const double span=2*half/cells;
  static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
  struct P {
    public double x,y;
    public P(double a,double b){x=a;y=b;}
    public static P Geo(double lon,double lat){
      Require(Math.Abs(lon)<=180&&Math.Abs(lat)<84,"Outside the supported geographic range.");
      return new P(half*lon/180,rad*Math.Log(Math.Tan(Math.PI*.25+lat*Math.PI/360)));
    }
    public double Lat(){return Math.Atan(Math.Sinh(y/rad))*180/Math.PI;}
    public double Lon(){return x/half*180;}
    public double[] XY(){return new double[]{x,y};}
    public double[] LL(){return new double[]{Lon(),Lat()};}
    public double Dist(P b){return Math.Sqrt((x-b.x)*(x-b.x)+(y-b.y)*(y-b.y));}
  }
  struct Box {
    public double a,b,c,d;
    public Box(double w,double s,double e,double n){a=w;b=s;c=e;d=n;}
    public bool Has(P p){return p.x>=a&&p.x<=c&&p.y>=b&&p.y<=d;}
    public double W{get{return c-a;}}
    public double H{get{return d-b;}}
    public double[] All(){return new double[]{a,b,c,d};}
    public Box Cut(Box box){return new Box(Math.Max(a,box.a),Math.Max(b,box.b),Math.Min(c,box.c),Math.Min(d,box.d));}
  }
  Box bbox;P center;double metresX,metresY,ground,registration;
  int w,h; string title,mode,work,output,image,subject="",pageUrl="";
  bool local,overlay;int wet,demCount;
  string[] required;
  readonly List<J> sources=new List<J>(),logbook=new List<J>(),pins=new List<J>(),geo=new List<J>();
  readonly J trace=new J(); readonly Stopwatch elapsed=Stopwatch.StartNew();
  readonly Dictionary<string,string> opt=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  string Start(string file){return Path.Combine(work,file);}
  string Opt(string key,string fallback=""){return opt.ContainsKey(key)?opt[key]:fallback;}
  static string Clean(string s,int limit){
    s=Regex.Replace((s??"").Trim(),@"[\x00-\x1F\x7F<>]"," ");
    return s.Length>limit?s.Substring(0,limit):s;
  }
  static double DecimalText(string s){
    double n;Require(double.TryParse(s,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,Inv,out n)&&!Double.IsInfinity(n)&&!Double.IsNaN(n),"Expected numbers in decimal notation.");return n;
  }
  static void Write(string f,object v){File.WriteAllText(f,Json(v),utf8);}
  void Cite(string label,string url){
    sources.Add(new J{{"label",Clean(label,235)},{"url",url}});
  }
  static string ContentHash(byte[] buf){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(buf)).Replace("-","");}
  readonly object guard=new object(); int netBytes=0;
  // Optional TLS transport for agents with Node and no Schannel credential in their worker.
  // Fixed script and fixed source hosts. Arguments are sent as ASCII input, never as code.
  string nodeExe;
  void Client(){
    string choice=Opt("Client","system").ToLowerInvariant();
    Require(In(choice,"node","system"),"Use -Client system or -Client node.");
    if(choice=="node"){
      string cwd=Path.GetFullPath(Environment.CurrentDirectory).TrimEnd('\\')+"\\";
      foreach(string d0 in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
        string d=d0.Trim().Trim('"');
        if(!Regex.IsMatch(d,@"^[a-zA-Z]:[\\/]"))continue;
        try{
          string file=Path.GetFullPath(Path.Combine(d,"node.exe"));
          if(!file.StartsWith(cwd,StringComparison.OrdinalIgnoreCase)&&File.Exists(file)){
            nodeExe=file;break;
          }
        }catch(ArgumentException){}catch(NotSupportedException){}
      }
    }
    trace["transport"]=nodeExe==null?"Windows HTTPS":"Node HTTPS";
  }
  const string fetchScript=
    "const https=require('node:https'),z=require('node:zlib');"+
    "let s='';process.stdin.setEncoding('ascii');process.stdin.on('data',x=>s+=x);"+
    "process.stdin.on('end',()=>{const [url,lim,part]=s.trim().split(' ');"+
    "const fail=v=>{process.stderr.write(v);process.exit(2)};"+
    "const timer=setTimeout(()=>fail('TIMEOUT'),13500);timer.unref();"+
    "const req=https.get(url,{rejectUnauthorized:true,agent:false,headers:{...(part?{Range:part}:{}),'User-Agent':'ContourTo3D-MapSkill/2.0 (Windows; user-requested offline district map)','Accept-Encoding':'gzip, deflate'}},r=>{"+
    "if(r.statusCode!==(part?206:200))return fail('HTTP '+r.statusCode);if(part&&!(r.headers['content-range']||'').startsWith('bytes '+part.slice(6)+'/'))return fail('BAD RANGE');"+
    "const enc=r.headers['content-encoding'],src=enc==='gzip'||enc==='deflate'?r.pipe(z.createUnzip()):r;"+
    "let n=0;src.on('data',b=>{n+=b.length;if(n>Number(lim))fail('LIMIT')});"+
    "r.on('error',()=>fail('RECEIVE'));src.on('error',()=>fail('DECODE'));src.pipe(process.stdout);"+
    "});req.on('error',e=>fail(e.code||'ERROR'));});";
  byte[] AgentDownload(string uri,string host,string kind,int max,long start,long offset){
    var info=new ProcessStartInfo(nodeExe,"-e \""+fetchScript+"\"");
    info.UseShellExecute=false;info.CreateNoWindow=true;
    info.RedirectStandardInput=info.RedirectStandardOutput=info.RedirectStandardError=true;
    info.EnvironmentVariables.Remove("NODE_OPTIONS");
    info.EnvironmentVariables["NODE_TLS_REJECT_UNAUTHORIZED"]="1";
    for(int tries=0;tries<2;tries++){
      using(var p=Process.Start(info))using(var ms=new MemoryStream()){
        byte[] input=Encoding.ASCII.GetBytes(uri+" "+max.ToString(Inv)+(offset<0?"":" bytes="+offset.ToString(Inv)+"-"+(offset+max-1).ToString(Inv))+"\n");
        p.StandardInput.BaseStream.Write(input,0,input.Length);p.StandardInput.Close();
        var b=new byte[16384];int k;
        while((k=p.StandardOutput.BaseStream.Read(b,0,b.Length))>0){
          lock(guard){netBytes+=k;Require(netBytes<=46000000,"Reduce the requested area.");}
          Require(ms.Length+k<=max&&elapsed.Elapsed.TotalSeconds<85,"Response too large or too slow.");
          ms.Write(b,0,k);
        }
        string problem=p.StandardError.ReadToEnd().Trim();
        if(!p.WaitForExit(16000)){p.Kill();throw new InvalidDataException("Map client timed out.");}
        if(p.ExitCode!=0){
          if(tries==0&&In(problem,"HTTP 502","HTTP 503","HTTP 504","TIMEOUT","ECONNRESET")){System.Threading.Thread.Sleep(450);continue;}
          if(!Regex.IsMatch(problem,"^[A-Z0-9_ ]{1,64}$"))problem="TLS client unavailable";
          throw new InvalidDataException("Cannot get "+kind+" from "+host+" ("+problem+"). Verify the source and permitted HTTPS access.");
        }
        byte[] body=ms.ToArray();Require(body.Length>0,"Empty "+kind+" response.");
        lock(guard){logbook.Add(new J{{"kind",kind},{"url",uri},{"offset",offset},{"sha256",ContentHash(body)},{"bytes",body.Length},{"elapsed_ms",elapsed.ElapsedMilliseconds-start}});}
        return body;
      }
    }
    throw new InvalidDataException("Unavailable source.");
  }
  byte[] Download(string uri,string kind,int max,long offset=-1){
    Require(!local,"Offline original mode never downloads data.");
    string host=new Uri(uri).Host;
    Require(host==DetailHost||host=="tiles.openfreemap.org"||host=="s3.amazonaws.com"||Regex.IsMatch(host,@"^[a-z]{2,3}\.wikipedia\.org$"),"Unexpected map host.");
    var start=elapsed.ElapsedMilliseconds;
    if(nodeExe!=null)return AgentDownload(uri,host,kind,max,start,offset);
    for(int attempt=0;attempt<2;attempt++){
      var req=(HttpWebRequest)WebRequest.Create(uri);req.AllowAutoRedirect=false;
      if(offset>=0)req.AddRange(offset,checked(offset+max-1));
      req.Timeout=12000;req.ReadWriteTimeout=12000;
      req.UserAgent="ContourTo3D-MapSkill/2.0 (Windows; user-requested offline district map)";
      if(offset<0)req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
      req.ServicePoint.ConnectionLimit=3;
      try{
        using(var resp=(HttpWebResponse)req.GetResponse()){
          Require(resp.StatusCode==(offset>=0?HttpStatusCode.PartialContent:HttpStatusCode.OK)&&resp.ContentLength<=max,"Unexpected response downloading "+kind);
          if(offset>=0)Require((resp.Headers["Content-Range"]??"").StartsWith("bytes "+offset.ToString(Inv)+"-"+(offset+max-1).ToString(Inv)+"/",StringComparison.Ordinal),"Unexpected building range.");
          using(var src=resp.GetResponseStream())using(var buffer=new MemoryStream()){
            var b=new byte[16384];int k;
            while((k=src.Read(b,0,b.Length))>0){
              lock(guard){netBytes+=k;Require(netBytes<=46000000,"Reduce the area. Offline acquisition exceeds the transfer budget.");}
              Require(buffer.Length+k<=max&&elapsed.Elapsed.TotalSeconds<85,"Response too large or too slow, try a smaller area.");
              buffer.Write(b,0,k);
            }
            byte[] body=buffer.ToArray();Require(body.Length>0,"Empty "+kind+" response.");
            lock(guard){logbook.Add(new J{{"kind",kind},{"url",uri},{"offset",offset},{"sha256",ContentHash(body)},{"bytes",body.Length},{"elapsed_ms",elapsed.ElapsedMilliseconds-start}});}
            return body;
          }
        }
      }catch(WebException ex){
        using(var rr=ex.Response as HttpWebResponse){
         var code=rr==null?0:(int)rr.StatusCode;
         if(attempt==0&&(code==502||code==503||code==504||ex.Status==WebExceptionStatus.Timeout)){System.Threading.Thread.Sleep(450);continue;}
         throw new InvalidDataException("Cannot get "+kind+" from "+host+" ("+(code==0?ex.Status.ToString():code.ToString())+"). "+(kind=="locator"?"Supply the exact -Page language:Title or a confirmed -Center longitude,latitude.":"Check network access or use the offline original workflow."));
        }
      }
    }
    throw new InvalidDataException("Unavailable source.");
  }
  J Remote(string url,string purpose){
   return Map(JsonReader(utf8.GetString(Download(url,purpose,1200000))));
  }
  static object JsonReader(string s){return json.DeserializeObject(s);}
  void Locate(){
    title=Clean(Opt("Place"),70);Require(!Blank(title),"Give the subject of this map.");
    Require(!(opt.ContainsKey("center")&&opt.ContainsKey("page")),"Choose a single locator.");
    if(opt.ContainsKey("center")){
      string[] ll=Opt("center").Split(',');Require(ll.Length==2,"Use -Center longitude,latitude.");
      center=P.Geo(DecimalText(ll[0]),DecimalText(ll[1]));
      string evidence=Opt("centerSource");Uri src;
      Require(evidence=="user"||(Uri.TryCreate(evidence,UriKind.Absolute,out src)&&src.Scheme=="https"&&Blank(src.UserInfo)&&!Restricted(evidence)),"Cite -CenterSource with an HTTPS source or 'user' for user-supplied coordinates.");
      Cite("Map centre · "+title,evidence=="user"?"":evidence);
      trace["center_source"]=evidence;subject=title;
    }else{
      string spec=Opt("Page",(Regex.IsMatch(title,@"[\u3400-\u9FFF]")?"zh:":"en:")+title);
      int sep=spec.IndexOf(':');Require(sep==2||sep==3,"Use -Page en:Title or zh:Title.");
      string lang=spec.Substring(0,sep).ToLowerInvariant(),entry=spec.Substring(sep+1).Trim().Replace(' ','_');
      Require(Regex.IsMatch(lang,@"^[a-z]{2,3}$")&&entry.Length>=1&&entry.Length<=120&&!entry.Contains("/")&&!entry.Contains(":")&&!entry.Contains(".."),"Specify a single landmark title.");
      string host="https://"+lang+".wikipedia.org",segment=Uri.EscapeDataString(entry);
      var meta=Remote(host+"/api/rest_v1/page/summary/"+segment,"locator");
      var pos=V(meta,"coordinates");Require(S(meta,"type")=="standard"&&Numeric(V(pos,"lat"))&&Numeric(V(pos,"lon"))&&!Blank(S(meta,"title")),"Ambiguous or ungeocoded place. Confirm landmark, region and coordinates.");
      center=P.Geo(N(pos,"lon"),N(pos,"lat"));subject=Clean(S(meta,"title"),72);
      pageUrl=host+"/wiki/"+segment;Cite("Wikipedia · "+subject+" · locator",pageUrl);
      trace["locator"]=new J{{"page",subject},{"qid",S(meta,"wikibase_item")},{"center",center.LL()}};
    }
    metresX=DecimalText(Opt("width","1200"));metresY=DecimalText(Opt("height",Math.Round(metresX*2/3).ToString(Inv)));
    ground=Math.Cos(center.Lat()*Math.PI/180);double dx=metresX/ground*.5,dy=metresY/ground*.5;
    bbox=new Box(center.x-dx,center.y-dy,center.x+dx,center.y+dy);
    double mul=Math.Min(2.0,2160/Math.Max(metresX,metresY));
    w=(int)Math.Round(metresX*mul);h=(int)Math.Round(metresY*mul);
    registration=Math.Sqrt(.5);
  }
  void CheckBounds(){
    Require(metresX>=180&&metresY>=150&&metresX<=4000&&metresY<=4000&&metresX*metresY<=10000000&&Math.Max(metresX,metresY)/Math.Min(metresX,metresY)<=3.2,
      "Use a district of 180-4000 m width, 150-4000 m height, <=10 square km and aspect <=3.2. Use a sourced overview for a region.");
    Require(bbox.a> -half+100&&bbox.c<half-100&&Math.Abs(center.Lat())<=78&&w>=160&&h>=150,"Split a polar, cross-dateline or undersampled area.");
    Require(ground>0&&Math.Abs(Math.Cos(new P(0,bbox.d).Lat()*Math.PI/180)/ground-1)<.005,"Scale varies across area, use a smaller extent.");
    trace["center_lon_lat"]=center.LL();trace["extent_3857"]=bbox.All();trace["size_m"]=new[]{metresX,metresY};
  }
  class Tile{
    public int x,y,z;public bool dem;public byte[] data;public string uri;
    public Tile(int ix,int iy,int zoom,string template,bool terrain){
     x=ix;y=iy;z=zoom;dem=terrain;
     uri=template.Replace("{z}",z.ToString()).Replace("{x}",x.ToString()).Replace("{y}",y.ToString());
    }
  }
  List<Tile> Collect(){
    const string index="https://tiles.openfreemap.org/planet";
    var tileMeta=Remote(index,"tile catalog");
    var urls=A(tileMeta,"tiles");
    Require(urls.Length>0&&N(tileMeta,"maxzoom")>=Z,"Vector catalog has no detailed tiles.");
    string template=Text(urls[0]);
    Require(Regex.IsMatch(template,@"^https://tiles\.openfreemap\.org/planet/[A-Za-z0-9_-]+/\{z\}/\{x\}/\{y\}\.pbf$"),"Unsupported OpenFreeMap catalog.");
    var set=new List<Tile>();
    for(int lev=0;lev<2;lev++){
      int z=lev==0?Z:DEMZ;double part=half*2/(1<<z),margin=lev==0?0:part/256;
      int left=(int)Math.Floor((bbox.a+half-margin)/part),right=(int)Math.Floor((bbox.c+half+margin)/part);
      int top=(int)Math.Floor((half-bbox.d-margin)/part),bottom=(int)Math.Floor((half-bbox.b+margin)/part);
      int total=(right-left+1)*(bottom-top+1);
      Require(total<=(lev==0?16:9),"Too many tiles. Ask for a smaller district.");
      string tpl=lev==0?template:"https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png";
      for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++)set.Add(new Tile(x,y,z,tpl,lev==1));
    }
    try{
      Parallel.ForEach(set,new ParallelOptions{MaxDegreeOfParallelism=3},t=>{ t.data=Download(t.uri,t.dem?"Terrarium DEM":"OpenFreeMap MVT",t.dem?500000:6000000); });
    }catch(AggregateException e){throw e.Flatten().InnerExceptions[0];}
    Cite("OpenFreeMap","https://openfreemap.org/");Cite("© OpenMapTiles","https://www.openmaptiles.org/");
    Cite("© OpenStreetMap contributors · ODbL","https://www.openstreetmap.org/copyright");
    Cite("Mapzen Terrain Tiles · S3","https://registry.opendata.aws/terrain-tiles/");
    Cite("EU-DEM / Copernicus · UK terrain © Environment Agency copyright and/or database right 2015. All rights reserved · USGS · full source credits","https://github.com/tilezen/joerd/blob/master/docs/attribution.md");
    trace["vector_catalog"]=template;
    return set;
  }

  static void GridFile(string file,int nx,int ny,Func<int,int,double> sample){
    using(var b=new BinaryWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write))){
      string header="{'descr': '<f4', 'fortran_order': False, 'shape': ("+ny+", "+nx+"), }";
      header=header.PadRight(((header.Length+11+63)/64)*64-11,' ')+"\n";
      b.Write((byte)147);b.Write(Encoding.ASCII.GetBytes("NUMPY"));b.Write((byte)1);b.Write((byte)0);
      b.Write((ushort)header.Length);b.Write(Encoding.ASCII.GetBytes(header));
      for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){
        double m=sample(x,y);Require(m>=-12000&&m<=12000,"Invalid elevation samples.");b.Write((float)m);
      }
    }
  }
  string heightEvidence;
  void Terrain(List<Tile> set){
    var heights=new Dictionary<int,double[]>();
    foreach(var t in set.Where(x=>x.dem)){
      using(var buf=new MemoryStream(t.data))using(var bm=new Bitmap(buf)){
        Require(bm.Width==256&&bm.Height==256&&bm.RawFormat.Guid==ImageFormat.Png.Guid,"Unexpected terrain tile.");
        var vals=new double[65536];
        for(int y=0;y<256;y++)for(int x=0;x<256;x++){
          Color c=bm.GetPixel(x,y);double v=c.R*256+c.G+c.B/256.0-32768;
          Require(c.A==255&&v>=-11500&&v<=8910,"Missing terrain tile samples. Supply a verified DEM.");
          vals[256*y+x]=v;
        }
        heights[t.y*16384+t.x]=vals;demCount++;
      }t.data=null;
    }
    Func<int,int,double> get=(x,y)=>heights[(y>>8)*16384+(x>>8)][(y&255)*256+(x&255)];
    double step=(half*2)/((1<<DEMZ)*256);
    int nx=Math.Max(17,(int)Math.Ceiling(bbox.W/step)+1),ny=Math.Max(17,(int)Math.Ceiling(bbox.H/step)+1);
    Require(nx*ny<1000000&&nx<=1800&&ny<=1800,"Use a smaller area at this latitude.");
    double lo=1e6,hi=-1e6;
    GridFile(Start("surface.npy"),nx,ny,(i,j)=>{
      double u=(bbox.a+half+bbox.W*i/(nx-1))/step-.5,v=(half-bbox.d+bbox.H*j/(ny-1))/step-.5;
      int x=(int)u,y=(int)v;double r=u-x,t=v-y;
      double z=(get(x,y)*(1-r)+get(x+1,y)*r)*(1-t)+(get(x,y+1)*(1-r)+get(x+1,y+1)*r)*t;
      lo=Math.Min(z,lo);hi=Math.Max(z,hi);return z;
    });
    trace["terrain_range_m"]=new[]{lo,hi};trace["terrain_sample_interval_m"]=Math.Round(ground*step,3);
    heightEvidence="Mapzen Terrarium zoom 13, RGB decoded in metres; all samples valid. Pixel-centred bilinear grid, source spacing varies. No building or survey elevation is inferred.";
  }
  static string RelativeFile(string spec,string path,bool png){
    Require(!Blank(path)&&!Path.IsPathRooted(path)&&!path.Contains(":")&&!path.Split('\\','/').Contains(".."),"Supply a relative path beside the project.");
    string baseDir=Path.GetDirectoryName(Path.GetFullPath(spec)),f=Path.GetFullPath(Path.Combine(baseDir,path));
    Require(f.StartsWith(baseDir.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase)&&File.Exists(f)&&new FileInfo(f).Length<32000000,"Missing or oversized local map.");
    for(string g=f;!String.Equals(g,baseDir,StringComparison.OrdinalIgnoreCase);g=Path.GetDirectoryName(g))
     Require((File.GetAttributes(g)&FileAttributes.ReparsePoint)==0,"Use original local files.");
    if(png)Require(String.Equals(Path.GetExtension(f),".png",StringComparison.OrdinalIgnoreCase),"Use a lossless PNG.");
    return f;
  }
  static void ValidateImage(string file){
    using(var b=new Bitmap(file)){
      Require(b.RawFormat.Guid==ImageFormat.Png.Guid&&b.Width>=100&&b.Height>=100&&b.Width<=6144&&b.Height<=6144&&(long)b.Width*b.Height<=12000000,"Flat PNG required, 100 to 6144 px per side, <=12 MP.");
    }
  }
  J spec;
  string specFile="";
  void ImageInput(){
    specFile=Opt(mode);
    spec=Read(Path.GetFullPath(specFile),1);
    image=RelativeFile(specFile,S(spec,"texture"),true);ValidateImage(image);
    int[] wh=Dims(image);w=wh[0];h=wh[1];title=Clean(S(spec,"title"),65);
    Require(!Blank(title),"Give the map a title.");
    trace["image_sha256"]=Hash(image);
    foreach(object a in A(spec,"labels")){
      var pt=Numbers(V(a,"xy"));string name=Clean(S(a,"name"),55);
      Require(pins.Count<64&&!Blank(name)&&pt.Length==2&&pt[0]>=0&&pt[1]>=0&&pt[0]<w&&pt[1]<h,"Check map label and pixel position.");
      pins.Add(new J{{"name",name},{"local",Clean(S(a,"local"),60)},{"xy",pt}});
    }
    if(overlay){
      Require(Yes(spec,"allow_online")&&S(spec,"kind")=="real"&&Yes(spec,"north_up")&&Yes(spec,"rectified")&&S(spec,"crs")=="EPSG:3857","Need permission to supplement a real, north-up rectified Web Mercator map.");
      string credit=Clean(S(spec,"credit"),180),evidence=Clean(S(spec,"alignment_source"),200);
      Require(!Blank(credit)&&!Blank(evidence)&&!Restricted(credit+" "+evidence),"Supply a compatible authorised image credit and alignment source.");
      var box=Numbers(V(spec,"bounds_wgs84"));
      Require(box.Length==4&&box[0]<box[2]&&box[1]<box[3],"Use west, south, east, north WGS84 bounds.");
      var sw=P.Geo(box[0],box[1]);var ne=P.Geo(box[2],box[3]);bbox=new Box(sw.x,sw.y,ne.x,ne.y);
      center=new P((sw.x+ne.x)/2,(sw.y+ne.y)/2);ground=Math.Cos(center.Lat()*Math.PI/180);
      metresX=bbox.W*ground;metresY=bbox.H*ground;
      Require(Math.Abs((w-1)*bbox.H/((h-1)*bbox.W)-1)<.025,"Mismatch between pixel aspect and supplied extent.");
      List<P> checks=new List<P>();double maxError=0;
      foreach(var o in A(spec,"controls")){
        var t=Numbers(o);Require(t.Length==4&&t[0]>=0&&t[1]>=0&&t[0]<w&&t[1]<h&&checks.Count<32,"Use x,y,lon,lat for each control.");
        var loc=P.Geo(t[2],t[3]);double u=(loc.x-bbox.a)*(w-1)/bbox.W,v=(bbox.d-loc.y)*(h-1)/bbox.H;
        maxError=Math.Max(maxError,new P(t[0],t[1]).Dist(new P(u,v)));checks.Add(new P(t[0]/(w-1),t[1]/(h-1)));
      }
      double spread=0;
      foreach(var i in checks)foreach(var j in checks)foreach(var k in checks)
       spread=Math.Max(spread,Math.Abs((j.x-i.x)*(k.y-i.y)-(k.x-i.x)*(j.y-i.y)));
      Require(checks.Count>=3&&spread>=.075&&maxError<=2,"Supply at least three spread, independent controls; residual must not exceed 2 pixels.");
      trace["control_max_px"]=maxError;trace["registration_source"]=evidence;registration=Math.Max(maxError,Math.Sqrt(.5));
      string creditUrl=S(spec,"credit_url");Uri sourceUrl;
      Require(Blank(creditUrl)||(Uri.TryCreate(creditUrl,UriKind.Absolute,out sourceUrl)&&sourceUrl.Scheme=="https"&&Blank(sourceUrl.UserInfo)&&!Restricted(creditUrl)&&creditUrl.Length<=1024),"Use a public HTTPS credit link.");
      trace["control_count"]=checks.Count;Cite(credit,creditUrl??"");
      trace["control_pairs"]=A(spec,"controls");
    }else{
      Require(S(spec,"kind")=="fictional"&&Yes(spec,"design_confirmed"),"Only use -Drawing for an explicitly fictional map. For real-world inputs use -Project, evidence and measured control.");
      double[] size=Numbers(V(spec,"size_m"));Require(size.Length==2&&size[0]>0&&size[1]>0&&size.Max()<=2000000,"Provide design dimensions in metres.");
      Require(Math.Abs((w-1)*size[1]/((h-1)*size[0])-1)<=.035||Yes(spec,"anisotropic_scale_confirmed"),"Design scale and original aspect disagree.");
      metresX=size[0];metresY=size[1];ground=1;
      bbox=new Box(0,0,metresX,metresY);registration=0;
      heightEvidence=Clean(S(spec,"relief_basis"),196);
      Require(!Blank(heightEvidence),"Give the design source for fictional height, including explicit consent for a flat or illustrative surface.");
      Cite("Synthetic · 虚构地图 · "+title+" · 设定尺寸与高度","");Cite(heightEvidence,"");
      trace["synthetic"]=true;
      string route=S(spec,"water_mask");
      bool waterPlane=spec.ContainsKey("water_level_m");
      double surface=waterPlane?D(spec["water_level_m"]):0;
      Require(!waterPlane||(!Blank(route)&&Math.Abs(surface)<=12000),"A level water plane requires a mask.");
      bool[] wetDesign=waterPlane?new bool[w*h]:null;
      if(!Blank(route)){
        Require(!Yes(spec,"no_water"),"Do not combine no_water with a water mask.");
        string f=RelativeFile(specFile,route,true);ValidateImage(f);
        Require(Dims(f).SequenceEqual(wh),"Water mask must match the original image.");
        using(var m=new Bitmap(f)){
          for(int y=0;y<h;y++)for(int x=0;x<w;x++){
           Color z=m.GetPixel(x,y);
           Require(z.A==255&&(z.R==0||z.R==255)&&z.G==z.R&&z.B==z.R,"Use an opaque binary mask, white for water.");
           if(z.R==255){wet++;if(waterPlane)wetDesign[x+y*w]=true;}
          }
        }
        Require(wet>0&&wet<w*h,"Check drawing water mask.");File.Copy(f,Start("water-mask.png"));
      }else Require(Yes(spec,"no_water"),"Supply a confirmed water mask or confirm no water in this design.");
      var pts=A(spec,"height_points").Select(Numbers).ToArray();
      bool flat=S(spec,"relief")=="flat";
      Require(!(flat&&waterPlane&&surface!=0),"Flat designs use a zero water level.");
      if(waterPlane)trace["water_level_m"]=surface;
      Require(flat?pts.Length==0:(S(spec,"relief")=="anchors"&&pts.Length>=3&&pts.Length<=96),"Choose flat or use 3 to 96 design anchors [x,y,z_m].");
      var visited=new HashSet<string>();
      foreach(var p in pts){
       Require(p.Length==3&&p[0]>=0&&p[0]<w&&p[1]>=0&&p[1]<h&&Math.Abs(p[2])<=12000&&visited.Add(p[0].ToString(Inv)+","+p[1].ToString(Inv)),"Invalid or duplicate elevation control.");
      }
      if(!flat)Require(pts.Select(p=>p[2]).Distinct().Count()>=2&&pts.Any(t=>Math.Abs((t[0]-pts[0][0])*(pts[1][1]-pts[0][1])-(t[1]-pts[0][1])*(pts[1][0]-pts[0][0]))>1),"Use non-collinear design controls with distinct elevations.");
      bool keepDryAbove=waterPlane&&!pts.Any(p=>p[2]<surface&&!wetDesign[(int)Math.Round(p[0])+w*(int)Math.Round(p[1])]);
      int nx=Math.Max(17,(int)Math.Round(177.0*w/Math.Max(w,h))),ny=Math.Max(17,(int)Math.Round(177.0*h/Math.Max(w,h)));
      GridFile(Start("surface.npy"),nx,ny,(x,y)=>{
        if(flat)return 0;
        double px=x*1.0*(w-1)/(nx-1),py=y*1.0*(h-1)/(ny-1),sum=0,weights=0;
        if(waterPlane&&wetDesign[(int)Math.Round(px)+w*(int)Math.Round(py)])return surface;
        foreach(var p in pts){
          double dx=(px-p[0])*metresX/(w-1),dy=(py-p[1])*metresY/(h-1),d=dx*dx+dy*dy;
          if(d<1e-10)return p[2];double wt=1/(d*Math.Sqrt(d));sum+=p[2]*wt;weights+=wt;
        }
        return keepDryAbove?Math.Max(surface,sum/weights):sum/weights;
      });
      trace["design_controls"]=pts.Length;
    }
  }

  void Generate(){
    if(!Blank(image)){
      File.Copy(image,Start("map.png"));
      Require(Hash(Start("map.png"))==S(trace,"image_sha256"),"The source image changed during preparation.");
    }
    Require(File.Exists(Start("surface.npy"))&&File.Exists(Start("map.png")),"Incomplete map preparation.");
    bool hasGeo=geo.Count>0,waterOk=wet>0?File.Exists(Start("water-mask.png")):(local?Yes(spec,"no_water"):tileCount>0);
    bool terrainOk=local?Yes(spec,"design_confirmed"):demCount>0;
    bool aligned=local?image!=null:(tileCount>0&&registration<=2);
    bool north=local||(!overlay||Yes(spec,"north_up"));
    Require(waterOk&&terrainOk&&aligned&&north&&!Blank(heightEvidence),"Incomplete evidence.");
    string subtitle=local?"虚构地图 · 设定尺度 · "+(S(spec,"relief")=="flat"?"平面":"插值地形"):overlay?"原图配准 · 在线补充 · 楼高为示意":"街区导览 · "+(Like(title,subject)?"":subject+" · ")+"楼高为示意";
    string texture="map.png";
    var config=new J{{"title",title},{"subtitle",subtitle},{"size_m",new[]{metresX,metresY}},{"dem","surface.npy"},{"texture",texture},{"texture_size",Math.Min(3072,Math.Max(w,h))},
      {"native_grid",true},{"exaggeration",1.0},{"azimuth",12},{"tilt",48},{"interval_m",5},{"lighting",.095},{"style",0},
      {"map_extent",bbox.All()},{"map_crs",local?"LOCAL_METRES":"EPSG:3857"},{"sources",sources},{"labels",pins}};
    if(districtCatalog!=null)config["landmark_catalog"]=districtCatalog;
    if(trace.ContainsKey("site_index"))config["site_index"]=trace["site_index"];
    if(wet>0)config["route_mask"]="water-mask.png";
    if(hasGeo){
     config["scene_geojson"]="features.geojson";config["feature_crs"]="EPSG:3857";
     config["feature_source"]=new J{{"label","OpenFreeMap · © OpenMapTiles · © OpenStreetMap contributors"},{"url","https://www.openstreetmap.org/copyright"}};
     config["building_mode"]="footprint";config["building_clearance"]="street-display-v1";
    }
    string evidence=local?"Synthetic design scale and elevations in metres. Original texture and supplied design controls share pixel space. No real geolocation.":"Web Mercator XYZ. Extent in EPSG:3857 converted to tangent ground dimensions at centre latitude. Features, terrain and pixels share this affine extent. Registration is computational only.";
    string detail=local?"overview":"district";
    var goal0=new J{{"purpose",local?"Original fictional map display":"Requested offline interactive district map, approximate visualisation"},{"confirmed",true},{"detail",detail},{"detail_checked",aligned},{"evidence",evidence},{"required_layers",required}};
    var audit=new J{{"goal",goal0},{"north_up",north},{"rectified",local||!overlay||Yes(spec,"rectified")},{"aligned",aligned},{"legend_checked",terrainOk&&waterOk},{"water_checked",waterOk},{"elevation_checked",terrainOk},
      {"elevation_unit","m"},{"scale_method",local?"synthetic":"georeferenced"},{"scale_evidence",evidence},{"elevation_evidence",heightEvidence},{"valid_fraction",1.0},
      {"overlay_verified",hasGeo&&aligned},{"registration_error_px",registration},{"no_water_in_extent",wet==0&&waterOk},
      {"provenance",local?"Explicit fictional design and pixel anchors":"Automatic source and registration checks. Not a manual survey."}};
    if(hasGeo){
      audit["road_origin"]="source_vectors";audit["building_origin"]="source_vectors";
      audit["road_evidence"]="Clipped OpenMapTiles transportation paths. Tunnels and non-road paths omitted, not a routing survey.";
      audit["building_evidence"]="OpenMapTiles building sections. Areas under 4 square metres, off-ground sections and duplicates are excluded. Heights and road clearances are symbolic. Roads can cut display masses, not source footprints.";
      audit["site_check"]=new J{{"roads",tileCount>0},{"footprints",geo.Count>0},{"water",waterOk},{"method","Check the footprint polygons against all registered water pixels, duplicates and non-elevated motor roads before rendering. Rejected sections are counted in the report."}};
    }
    Write(Start("project.json"),config);
    var app=new Admission();app.project=Start("project.json");app.folder=work+"\\";
    app.Inspect();audit["input_sha256"]=app.stamps;
    app.reviewFile=Start("review.json");Write(app.reviewFile,audit);
    app.Review();
    trace["review_ms"]=elapsed.ElapsedMilliseconds;trace["layers"]=app.report;
    Require(S(app.report,"terrain")=="PASS","Sources require review.");
    app.pregridded=true;app.Build(output,false);
    trace["grid_engine"]=app.gridEngine;
    long pageBytes=new FileInfo(Path.Combine(output,"index.html")).Length;
    Require(pageBytes>65000&&new FileInfo(Path.Combine(output,"terrain.glb")).Length>32,"Incomplete offline map.");
    trace["time_ms"]=elapsed.ElapsedMilliseconds;trace["stage"]="ready";
    var sv=Map(V(app.report,"scene"));
    var summary=new J{{"status","READY"},{"mode",mode},{"title",title},{"index",Path.Combine(output,"index.html")},{"labels",pins.Select(x=>S(x,"name")).ToArray()},
      {"size_m",new[]{Math.Round(metresX,3),Math.Round(metresY,3)}},{"topic",subject},{"map_bytes",pageBytes},{"verified_files",new[]{"index.html","terrain.glb","report.json","admission.json"}},{"building_sources",V(sv,"solid_features")},{"display_cuts",V(sv,"cut_features")},{"parts",V(sv,"solid_parts")},{"courtyards",V(sv,"courtyards")},{"roads",V(sv,"lines")},{"water",wet>0},{"online_requests",logbook.Count},{"elapsed_ms",elapsed.ElapsedMilliseconds},
      {"scope",local?"Fictional design; not measured":"District preview. Render heights and mapped sections are indicative. No validated bridge crossings or exact building counts."}};
    if(trace.ContainsKey("landmark_status"))summary["landmarks"]=trace["landmark_status"];
    trace["summary"]=new J(summary);Map(trace["summary"])["index"]="index.html";trace["download_bytes"]=netBytes;trace["downloads"]=logbook;
    Write(Path.Combine(output,"sources.json"),trace);
    string evidencePath=Path.Combine(output,"materials");
    Require(Path.GetDirectoryName(work)==Path.GetDirectoryName(output)&&Path.GetFileName(work).StartsWith(".ct3-map-")&&!Directory.Exists(evidencePath),"Invalid output folder.");
    Directory.Move(work,evidencePath);
    Console.WriteLine(Json(summary));
  }
  public int Run(string[] args){
    mode=args[0].Substring(1);
    local=mode=="Drawing";overlay=mode=="Overlay";
    Require(args.Length%2==0&&args.Length>=4,"Provide -Place name, -Drawing file.json or -Overlay file.json, and -OutputDirectory new_folder.");
    for(int i=0;i<args.Length;i+=2){
      string k=args[i].TrimStart('-');
      Require(args[i].StartsWith("-")&&(i==0||In(k.ToLowerInvariant(),"outputdirectory","need")||(!local&&In(k.ToLowerInvariant(),"client","detail"))||(!local&&!overlay&&In(k.ToLowerInvariant(),"page","width","height","center","centersource")))&&!opt.ContainsKey(k)&&!Blank(args[i+1]),"Unexpected or repeated map option "+k);
      opt.Add(k,args[i+1]);
    }
    detailMode=Opt("Detail",local||overlay?"off":"catalog").ToLowerInvariant();
    Require(In(detailMode,"main","all","catalog","off"),"Use -Detail main, all, catalog or off.");
    string dest=Opt("OutputDirectory");
    Require(!Blank(dest)&&!dest.StartsWith(@"\\")&&!dest.StartsWith("//"),"Specify a new local output folder.");
    output=Path.GetFullPath(dest).TrimEnd('\\');
    Require(!Directory.Exists(output)&&!File.Exists(output)&&!Blank(Path.GetDirectoryName(output))&&Path.GetFileName(output).Length>0,"Choose a new folder. Do not overwrite an existing map.");
    required=Opt("Need",local?"terrain":"terrain,labels").ToLowerInvariant().Split(',').Select(x=>x.Trim()).Concat(new[]{"terrain"}).Distinct().ToArray();
    Require(required.All(z=>In(z,"terrain","labels","buildings","roads","water","route")),"Use a quoted comma list with terrain,labels,roads,water,buildings.");
    trace["mode"]=mode;trace["utc"]=DateTime.UtcNow.ToString("o");trace["required"]=required;
    work=Path.Combine(Path.GetDirectoryName(output),".ct3-map-"+Guid.NewGuid().ToString("N").Substring(0,12));
    Require(!Directory.Exists(work),"Temporary directory collision.");
    Directory.CreateDirectory(work);
    try{
      if(!local){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;Client();}
      if(local||overlay)ImageInput();else Locate();
      trace["locator_ms"]=elapsed.ElapsedMilliseconds;
      if(!local){
       CheckBounds();
       var details=BeginSurvey();
       var tiles=Collect();
       trace["network_ms"]=elapsed.ElapsedMilliseconds;
       Terrain(tiles);Objects(tiles);Cartography();
       FinishSurvey(details);
       trace["projection_ms"]=elapsed.ElapsedMilliseconds;
      }
      Generate();
      return 0;
    }finally{
      if(Directory.Exists(work)&&Path.GetFileName(work).StartsWith(".ct3-map-")&&Path.GetDirectoryName(work)==Path.GetDirectoryName(output)&&(File.GetAttributes(work)&FileAttributes.ReparsePoint)==0){
       foreach(string name in new[]{"surface.npy","features.geojson","water-mask.png","map.png","project.json","review.json"}){
        string f=Start(name);if(File.Exists(f))File.Delete(f);
       }
       if(!Directory.EnumerateFileSystemEntries(work).Any())Directory.Delete(work,false);
      }
    }
  }
 }
}
