using System;
using System.IO;
using System.Globalization;
using System.Linq;
partial class Admission {
 // Only a requested local model or a single WGS84 outline is read. No path,
 // external material URL or executable is ever sent to the map.
 static FileInfo AnchorFile(string name,bool ring){
   Require(!String.IsNullOrWhiteSpace(name)&&!name.StartsWith(@"\\")&&!name.StartsWith("//"),"Select a local file.");
   var f=new FileInfo(Path.GetFullPath(name));
   string ext=f.Extension.ToLowerInvariant();
   Require((ring?In(ext,".geojson",".json"):In(ext,".glb",".obj"))&&f.Exists&&
        (f.Attributes&FileAttributes.ReparsePoint)==0&&!f.FullName.StartsWith(@"\\")&&f.Name.Length<=180&&
        f.FullName.IndexOf(':',2)<0&&f.Length>0&&f.Length<=(ring?131072:5242880),
        ring?"Use a local WGS84 Polygon GeoJSON file up to 128 KiB.":"Select one local static OBJ or GLB up to 5 MiB.");
   return f;
 }
 static string ReadBoundary(string name){
   var f=AnchorFile(name,true);var doc=Read(f.FullName,1);
   if(S(doc,"type")=="FeatureCollection"){
     Require(A(doc,"features").Length==1,"Select a single building footprint.");doc=Map(A(doc,"features")[0]);
   }
   if(S(doc,"type")=="Feature")doc=Map(V(doc,"geometry"));
   var coords=A(doc,"coordinates");
   Require(S(doc,"type")=="Polygon"&&coords.Length==1,"A single exterior footprint is required. Do not silently drop inner courtyards.");
   var ring=ArrayOf(coords[0]).Select(Numbers).ToArray();
   Require(ring.Length>=4&&ring.Length<=97&&ring.All(p=>p.Length>=2&&p.Length<=3&&Math.Abs(p[0])<=180&&Math.Abs(p[1])<=85.051129)&&
     ring[0][0]==ring.Last()[0]&&ring[0][1]==ring.Last()[1],"Expected a closed WGS84 exterior ring of 3-96 unique [longitude,latitude] pairs.");
   return "ll:"+String.Join(";",ring.Take(ring.Length-1).Select(p=>p[0].ToString("0.########",CultureInfo.InvariantCulture)+","+p[1].ToString("0.########",CultureInfo.InvariantCulture)).ToArray());
 }
 static string AnchorMessage(string[] a){
    Require(a.Length==5||a.Length==6||a.Length==8,"Use -Put map.html anchor model.obj landmark [auto] [sourceURL geojson:footprint.geojson].");
    var f=AnchorFile(a[3],false);
    string data=Deflate(File.ReadAllBytes(f.FullName));
    return String.Join("|",new[]{"anchor",f.Name,a[4],a.Length>=6?a[5]:"auto",a.Length==8?a[6]:"",a.Length==8?a[7]:"",data});
 }
}