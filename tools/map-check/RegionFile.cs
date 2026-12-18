// A scope file is data only. Check the association against the original page before
// asking for public building tiles. No user file, labels or custom objects leave the PC.
using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Net;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class Atlas {
  Box? pick;
  public J FromRegion(double[] box,double[] extent,double[] uv,string client,object[] labels){
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
    opt.Add("Client",client);Client();mode="region";detailMode="catalog";title="";overlay=true;
    center=new P((box[0]+box[2])*.5,(box[1]+box[3])*.5);
    ground=Math.Cos(center.Lat()*Math.PI/180);
    Require(Math.Abs(center.Lat())<=78&&box[0]> -half&&box[2]<half&&box[1]> -half&&box[3]<half,"Outside supported geographic frame.");
    var region=new Box(extent[0],extent[1],extent[2],extent[3]);
    pick=region;
    Require(region.W*ground>=5&&region.H*ground>=5&&region.W*ground<=3000&&region.H*ground<=3000&&region.W*region.H*ground*ground<=6200000,"Choose a smaller district: 5 to 3000 m per side and at most 6.2 square km.");
    double pad=170/ground;
    bbox=new Box(extent[0]-pad,extent[1]-pad,extent[2]+pad,extent[3]+pad).Cut(new Box(box[0],box[1],box[2],box[3]));
    metresX=bbox.W*ground;metresY=bbox.H*ground;
    foreach(var item in labels.Take(256)){
      var q=ArrayOf(item);if(q.Length<7||!Text(q[5]).StartsWith("poi/")||!Numeric(q[3])||!Numeric(q[4])||!Numeric(q[6]))continue;
      double u=D(q[3]),v=D(q[4]);
      if(u<0||v<0||u>1||v>1)continue;
      choices.Add(new Entry{key=Text(q[5]),point=new P(box[0]+(box[2]-box[0])*u,box[3]-(box[3]-box[1])*v),name=Clean(Text(q[0]),66),local=Clean(Text(q[2]),66),english=Clean(Text(q[1]),66),score=D(q[6])>=0&&D(q[6])<32?980:700});
    }
    FinishSurvey(BeginSurvey());
    var ret=V(trace,"landmark_status");
    Require(districtCatalog!=null,"No identified buildings: "+S(ret,"reason"));
    districtCatalog["area"]=uv;
    return districtCatalog;
  }
 }
 static class RegionData {
  static string Read(string path,string ext,int limit){
    Require(!Blank(path)&&!path.StartsWith(@"\\")&&!path.StartsWith("//")&&Path.GetExtension(path).Equals(ext,StringComparison.OrdinalIgnoreCase),"Use a local "+ext+" file.");
    var text=ReadText(Path.GetFullPath(path),limit);
    Require(!Blank(text),"File missing, too large, or not a regular local file.");return text;
  }
  static J Parse(string raw){
    var m=json.DeserializeObject(raw) as J;Require(m!=null,"Expected a JSON object.");return m;
  }
  const string meta="const mapEvidence=",tag="id=\"savedMarks\">";
  static J ReadEvidence(string html){
    Require(html.Contains("function setupRegion(")&&html.Contains("function makeSiteMesh("),"Re-export this map using a build with landmark selection.");
    int start=html.IndexOf(meta,StringComparison.Ordinal);
    Require(start>=0,"No geographic metadata.");
    int a=start+meta.Length,z=html.IndexOf(";\n",a,StringComparison.Ordinal),z2=html.IndexOf(";\r\n",a,StringComparison.Ordinal);
    if(z<0||(z2>=0&&z2<z))z=z2;
    Require(z>a&&z-a<=72*1024*1024,"Missing valid map evidence.");
    return Parse(html.Substring(a,z-a));
  }
  static J Check(string html,string input,bool fetch,string client,out double[] uv,out J region){
    var data=ReadEvidence(html);region=Parse(input);
    var frame=V(data,"frame");
    var map=S(data,"bodyKey");if(Blank(map))map=S(frame,"image");
    Require(S(region,"kind")=="ct3-region-v1"&&S(frame,"crs")=="EPSG:3857"&&S(region,"crs")=="EPSG:3857"&&Yes(region,"ground")&&map.Length==64&&map.All(Uri.IsHexDigit)&&S(region,"mapKey")==map,"Region does not belong to this georeferenced map.");
    var b=Numbers(V(frame,"box"));uv=Numbers(V(region,"uv"));
    Require(b.Length==4&&b[0]<b[2]&&b[1]<b[3]&&uv.Length==4&&uv.All(x=>x>=0&&x<=1)&&uv[0]<uv[2]&&uv[1]<uv[3],"Invalid geographic frame or UV region.");
    double w=b[2]-b[0],h=b[3]-b[1];
    double[] box={b[0]+uv[0]*w,b[3]-uv[3]*h,b[0]+uv[2]*w,b[3]-uv[1]*h};
    var ext=Numbers(V(region,"bounds"));
    Require(ext.Length==4&&Enumerable.Range(0,4).All(i=>Math.Abs(ext[i]-box[i])<.01),"Exported bounds do not match the selected frame.");
    if(fetch)return new Atlas().FromRegion(b,box,uv,client,A(data,"sites"));
    return V(data,"landmarkCatalog") as J;
  }
  public static string Download(string file,string scope,string revision,string client){
    double[] uv;J r;
    Require(In(client,"system","node")&&revision.Length<=10&&revision.All(Char.IsDigit)&&SRevision(Parse(scope))==revision,"Selection changed. Read scope again before fetching.");
    var q=Check(Read(file,".html",134217728),scope,true,client,out uv,out r);
    string payload=Convert.ToBase64String(utf8.GetBytes(Json(q)));
    Require(payload.Length<1799900,"Select a smaller area.");
    return "survey|"+revision+"|~"+payload;
  }
  static string SRevision(J region){return Convert.ToInt32(N(region,"revision")).ToString();}
  public static int Offline(string[] a){
    Require((a.Length==6||a.Length==8&&a[6]=="-Online"&&In(a[7],"node","system"))&&a[2]=="-Region"&&a[4]=="-Out","Use -Refine map.html -Region selection.json -Out another.html [-Online node|system].");
    bool online=a.Length==8;
    string path=a[5];Require(!Blank(path)&&!path.StartsWith(@"\\")&&!path.StartsWith("//")&&Path.GetExtension(path).Equals(".html",StringComparison.OrdinalIgnoreCase)&&!File.Exists(path),"Use a new local .html output path.");
    var html=Read(a[1],".html",134217728);
    string input=Read(a[3],".json",65536);
    double[] uv;J r;
    var source=Check(html,input,online,online?a[7]:"",out uv,out r);
    int p=html.IndexOf(tag,StringComparison.Ordinal);Require(p>=0,"Invalid saved page.");p+=tag.Length;
    int end=html.IndexOf("</script>",p,StringComparison.Ordinal);
    Require(end>=p&&end-p<30*1024*1024,"Invalid saved page content.");
    var state=Parse(html.Substring(p,end-p));
    var extra=A(state,"areaExtras").ToList();
    if(online){
      Require(extra.Count<10&&Json(extra).Length+Json(source).Length<=1350000,"Additional catalogue is full. Use a smaller map.");
      extra.Add(source);state["areaExtras"]=extra;
    }
    Require(source!=null||extra.Count>0,"No local building catalogue. When approved, append -Online node or -Online system to fetch public outlines for this selection only.");
    state["areaSeed"]="scope";state["areaDone"]=false;state["areaBox"]=uv;
    string updated=html.Substring(0,p)+Json(state).Replace("<","\\u003c")+html.Substring(end);
    Require(utf8.GetByteCount(updated)<=134217728,"Page exceeds workspace size limit.");
    using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var wr=new StreamWriter(f,new UTF8Encoding(false))){wr.Write(updated);}
    Console.OutputEncoding=new UTF8Encoding(false);
    Console.WriteLine(Json(new J{{"state","READY"},{"webpage",Path.GetFileName(path)},{"online",online},{"uv",uv},{"action","Open the new page to assemble the matching models. The source page was not modified."}}));
    return 0;
  }
 }
}