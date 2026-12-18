using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 readonly Dictionary<string,J> refs=new Dictionary<string,J>(StringComparer.OrdinalIgnoreCase);
 readonly List<J> checks=new List<J>();
 readonly List<J> embedded=new List<J>();
 static bool ValidBox(double[] box){return box.Length==4&&box[2]>box[0]&&box[3]>box[1];}
 static bool Restricted(string source){return Regex.IsMatch(source,@"amap\.com|gaode|高德|gcj|bd[-_ ]?09",RegexOptions.IgnoreCase);}
 static double Dist(double x,double y){return Math.Sqrt(x*x+y*y);}
 void ReadReferences(){
   var hashes=new HashSet<string>();
   if(!Blank(S(cfg,"texture")))hashes.Add(stamps["file:"+S(cfg,"texture")]);
   foreach(var v in A(cfg,"reference_maps")){
     var item=Map(v);string id=S(item,"id"),key=S(item,"file");
     Require(Regex.IsMatch(id,@"^[a-zA-Z0-9_-]{1,48}$")&&!refs.ContainsKey(id)&&!Blank(S(item,"title"))&&!Blank(S(item,"source"))&&!Blank(S(item,"role")),"Supply distinct reference id, title, file, role and source");
     refs[id]=item;int[] dims=Dims(Src(key));
     var check=new J{{"id",id},{"title",S(item,"title")},{"role",S(item,"role")},{"source",S(item,"source")},{"crs",S(item,"crs")},{"pixels",dims},{"status","VISUAL_ONLY"},{"embed",false}};
     if(!hashes.Add(stamps["file:"+key])){check["status"]="DUPLICATE";check["note"]="Same bytes, not independent evidence";}
     else check["note"]=Align(item,dims,check);
     checks.Add(check);
   }
   report["references"]=checks;
 }
 string Align(J item,int[] dims,J info){
   if(S(item,"mode")=="visual")return "Visual comparison only.";
   if(Restricted(S(item,"source")+" "+S(item,"crs"))||S(item,"role")=="amap")return "Visual only. Check coordinate system and licensing.";
   double[] mat;double max=0;
   if(S(item,"mode")=="extent"){
     var a=Numbers(V(cfg,"map_extent"));var b=Numbers(V(item,"extent"));
     if(Blank(S(item,"crs"))||S(item,"crs")!=S(cfg,"map_crs")||!Yes(item,"north_up")||!ValidBox(a)||!ValidBox(b))return "Match north-up CRS and extents.";
     double x=(px[0]-1)/(a[2]-a[0]),y=(px[1]-1)/(a[3]-a[1]);
     max=Dist(x*Math.Max(Math.Abs(a[0]-b[0]),Math.Abs(a[2]-b[2])),y*Math.Max(Math.Abs(a[3]-b[3]),Math.Abs(a[1]-b[1])));
     mat=new[]{(b[2]-b[0])*x/(dims[0]-1),0,0,(b[3]-b[1])*y/(dims[1]-1),(b[0]-a[0])*x,(a[3]-b[3])*y};
   }else if(S(item,"mode")=="anchors"){
     var points=A(item,"points").Select(Numbers).ToArray();
     if(points.Length<6||points.Length>200)return "Use 3 fitting points and 3 or more independent checks.";
     var seenA=new HashSet<string>();var seenB=new HashSet<string>();
     foreach(var row in points){
       if(row.Length!=4||row.Min()<0||row[0]>dims[0]-1||row[1]>dims[1]-1||row[2]>px[0]-1||row[3]>px[1]-1)return "Check pixel centres and image bounds.";
       if(!seenA.Add(row[0]+"/"+row[1])||!seenB.Add(row[2]+"/"+row[3]))return "Use distinct checks.";
     }
     double[] o=points[0],p=points[1],q=points[2];double x=p[0]-o[0],y=p[1]-o[1],u=q[0]-o[0],v=q[1]-o[1],det=x*v-y*u;
     if(Math.Abs(det)<.12*(dims[0]-1)*(dims[1]-1))return "Spread first 3 points across the map.";
     mat=new double[6];
     for(int i=0;i<2;i++){
       double h=p[i+2]-o[i+2],k=q[i+2]-o[i+2];
       mat[i]=(h*v-k*y)/det;mat[i+2]=(x*k-u*h)/det;mat[i+4]=o[i+2]-mat[i]*o[0]-mat[i+2]*o[1];
     }
     if(mat[0]*mat[3]-mat[2]*mat[1]<=0)return "Reflected or degenerate transform.";
     var test=points.Skip(3).ToArray();
     for(int i=0;i<2;i++)if(test.Max(j=>j[i])-test.Min(j=>j[i])<.32*dims[i])return "Spread independent checks across the reference.";
     foreach(var t in test)max=Math.Max(max,Dist(mat[0]*t[0]+mat[2]*t[1]+mat[4]-t[2],mat[1]*t[0]+mat[3]*t[1]+mat[5]-t[3]));
   }else return "Unknown alignment method.";
   info["affine"]=mat;info["max_px"]=max;
   if(max>2)return "Residual over two base pixels. Request better alignment.";
   info["status"]="ALIGNED";return "Check features, sources, conflicts and reuse rights.";
 }
 void ReviewReferences(){
   foreach(var entry in checks){
     string id=S(entry,"id");var refItem=refs[id];var review=V(V(r,"references"),id);
     if(S(entry,"status")=="ALIGNED"&&Yes(review,"checked")&&!Blank(S(review,"evidence"))&&Yes(review,"conflicts_resolved")){
       entry["status"]="REVIEWED";entry["note"]=S(review,"evidence");var d=(int[])entry["pixels"];
       if(Yes(refItem,"embed")&&Yes(review,"reuse")&&d.Max()<=4096&&(long)d[0]*d[1]<=8388608&&embedded.Count<3&&In(Path.GetExtension(S(refItem,"file")).ToLowerInvariant(),".png",".jpg",".jpeg")){
         entry["embed"]=true;embedded.Add(entry);
       }
     }
     if(Yes(refItem,"required")&&S(entry,"status")!="REVIEWED")missing.Add("registered replacement for "+id);
   }
   foreach(var id in A(r,"overlay_references"))
     if(!checks.Any(m=>S(m,"id")==Text(id)&&S(m,"status")=="REVIEWED"))missing.Add("verified overlay reference "+Text(id));
 }
}