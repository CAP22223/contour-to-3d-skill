using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 double[] bounds;
 double[] Coord(object v){
   var p=ArrayOf(v);Require(p.Length>=2,"Invalid vertex");double x=D(p[0]),y=D(p[1]);
   if(S(cfg,"feature_crs")=="EPSG:4326"){
      Require(Math.Abs(x)<=180&&Math.Abs(y)<=90,"Expected longitude followed by latitude");
      if(S(cfg,"map_crs")=="EPSG:3857"){
        if(Math.Abs(y)>85.05112878)return null;
        x=x*20037508.342789244/180;
        y=6378137*Math.Log(Math.Tan(Math.PI/4+y*Math.PI/360));
      }
   }
   double u=(x-bounds[0])/(bounds[2]-bounds[0]),j=(bounds[3]-y)/(bounds[3]-bounds[1]);
   return u<0||j<0||u>1||j>1?null:new[]{u,j};
 }
 static bool Tag(object p,string name){
   object v=V(p,name);return v!=null&&!Object.Equals(v,false)&&!In(Text(v).Trim().ToLowerInvariant(),"no","false","0");
 }
 // Matched footprints are retained as independent rings. A courtyard is never a second building.
 sealed class BlockPart {
    public int[][] Rings;
    public int Id,H,Source,Style;
    public bool Elevated;
 }
 readonly List<BlockPart> blockParts=new List<BlockPart>();
 readonly Dictionary<int,string> blockOrigins=new Dictionary<int,string>();
 readonly Dictionary<string,int> suppressed=new Dictionary<string,int>();
 bool shapeMode;
 void Omit(string group){int n;suppressed.TryGetValue(group,out n);suppressed[group]=n+1;}
 static double ReadUnit(object p,string field,bool metric){
    if(Numeric(V(p,field)))return N(p,field);
    string s=S(p,field).ToLowerInvariant();
    if(metric&&s.EndsWith("m")&&!s.EndsWith("cm")&&!s.EndsWith("mm"))s=s.Substring(0,s.Length-1).Trim();
    double n;return double.TryParse(s,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out n)?n:0;
 }
 static long Wedge(int ax,int ay,int bx,int by,int cx,int cy){
    return (long)(bx-ax)*(cy-ay)-(long)(by-ay)*(cx-ax);
 }
 static long Twice(int[] q){
    long s=0;
    for(int i=0,j=q.Length-2;i<q.Length;j=i,i+=2)s+=(long)q[j]*q[i+1]-(long)q[i]*q[j+1];
    return s;
 }
 static bool Crossings(int[] a,int[] b){
    bool self=Object.ReferenceEquals(a,b);
    for(int i=0;i<a.Length;i+=2){
      int j=(i+2)%a.Length,x=a[i],y=a[i+1],u=a[j],v=a[j+1];
      for(int z=self?i+4:0;z<b.Length;z+=2){
        int t=(z+2)%b.Length;if(self&&i==t)continue;
        int l=b[z],m=b[z+1],s=b[t],h=b[t+1];
        if(Math.Max(x,u)<Math.Min(l,s)||Math.Min(x,u)>Math.Max(l,s)||Math.Max(y,v)<Math.Min(m,h)||Math.Min(y,v)>Math.Max(m,h))continue;
        if(Math.Sign(Wedge(x,y,u,v,l,m))*Math.Sign(Wedge(x,y,u,v,s,h))<=0&&Math.Sign(Wedge(l,m,s,h,x,y))*Math.Sign(Wedge(l,m,s,h,u,v))<=0)return true;
      }
    }
    return false;
 }
 static bool ContainsXY(int[] q,double x,double y){
    bool inside=false;
    for(int i=0,j=q.Length-2;i<q.Length;j=i,i+=2)
      if((q[j+1]>y)!=(q[i+1]>y)&&x<(q[j]-q[i])*(y-q[i+1])/(q[j+1]-q[i+1])+q[i])inside=!inside;
    return inside;
 }
 int[] BlockRing(object raw){
    var pts=ArrayOf(raw);if(pts.Length<4||pts.Length>4096)return null;
    var a=new List<int>();double[] first=null,last=null;
    foreach(var o in pts){
      var uv=Coord(o);if(uv==null)return null;if(first==null)first=uv;last=uv;
      int x=(int)Math.Round(uv[0]*65535),z=(int)Math.Round(uv[1]*65535);
      if(a.Count>=2&&a[a.Count-2]==x&&a[a.Count-1]==z)continue;
      a.Add(x);a.Add(z);
    }
    if(a.Count<8||first[0]!=last[0]||first[1]!=last[1])return null;
    a.RemoveRange(a.Count-2,2);int[] ring=a.ToArray();
    return Twice(ring)==0||Crossings(ring,ring)?null:ring;
 }
 BlockPart ParseBody(object[] raw,object tags,int id){
    if(raw.Length<1||raw.Length>128)return null;
    var rings=raw.Select(BlockRing).ToArray();
    if(rings.Any(q=>q==null)||rings.Sum(q=>q.Length)>12288)return null;
    long twice=Math.Abs(Twice(rings[0]));
    for(int i=1;i<rings.Length;i++){
      var q=rings[i];twice-=Math.Abs(Twice(q));
      if(!ContainsXY(rings[0],q[0],q[1]))return null;
      for(int j=0;j<i;j++){
        var r=rings[j];
        if(Crossings(q,r)||(j>0&&(ContainsXY(q,r[0],r[1])||ContainsXY(r,q[0],q[1]))))return null;
      }
    }
    double area=twice*.5*size[0]*size[1]/(65535.0*65535.0);
    if(area<.25)return null;
    string kind=S(tags,"building");
    int style=In(kind,"church","cathedral","chapel","government","civic","historic","castle")?1:In(kind,"school","university","hospital","public")?2:In(kind,"house","terrace","detached","semidetached_house")?3:0;
    double z=ReadUnit(tags,"height",true),n=ReadUnit(tags,"building:levels",false);int src=0;
    if(!(z>=1&&z<=1000)){
      if(n>=1&&n<=250){z=n*3.1;src=1;}
      else {z=In(kind,"shed","kiosk","garages","garage","hut","service","barn")?3.2:area<45?3.8:area<110?6.4:style==3?7.5:area<400?9.4:area<1300?12.4:15.5;src=2;}
    }
    if(S(tags,"height_basis")=="rendered")src=2;
    return new BlockPart{Id=id,H=(int)Math.Round(z*10),Source=src,Style=style,Rings=rings,Elevated=ReadUnit(tags,"layer",false)>0};
 }
 // Row spans exclude every inner ring. Ignore only single-pixel antialias at a shared shoreline.
 bool BodyDry(BlockPart b,List<Bitmap> layers){
    if(layers.Count==0)return noWater;
    return FootprintDry(b,layers);
 }
 static bool FootprintDry(BlockPart b,List<Bitmap> layers){
    var q=b.Rings[0];int lo=65535,hi=0;
    for(int i=1;i<q.Length;i+=2){lo=Math.Min(lo,q[i]);hi=Math.Max(hi,q[i]);}
    var cuts=new List<double>();
    foreach(var bm in layers){
      double fy=(bm.Height-1)/65535.0,fx=(bm.Width-1)/65535.0;
      if(fy<=0||fx<=0)return false;
      int probes=0;
      for(int j=(int)Math.Ceiling(lo*fy);j<=hi*fy;j++){
        cuts.Clear();double y=j/fy;
        foreach(var ring in b.Rings)for(int i=0,k=ring.Length-2;i<ring.Length;k=i,i+=2)
          if((ring[k+1]>y)!=(ring[i+1]>y))cuts.Add(fx*(ring[i]+(ring[k]-ring[i])*(y-ring[i+1])/(ring[k+1]-ring[i+1])));
        cuts.Sort();
        for(int t=1;t<cuts.Count;t+=2){
          int a=Math.Max(0,(int)Math.Ceiling(cuts[t-1]+.5)),d=Math.Min(bm.Width-1,(int)Math.Floor(cuts[t]-.5));
          for(int p=a;p<=d;p++){
            probes++;
            if(bm.GetPixel(p,j).R>127){
              if(bm.GetPixel(p,Math.Max(0,j-1)).R>127&&bm.GetPixel(p,Math.Min(bm.Height-1,j+1)).R>127&&
                 bm.GetPixel(Math.Max(0,p-1),j).R>127&&bm.GetPixel(Math.Min(bm.Width-1,p+1),j).R>127)return false;
            }
          }
        }
      }
      if(probes==0&&bm.GetPixel((int)Math.Round(q[0]*fx),(int)Math.Round(q[1]*fy)).R>127)return false;
    }
    return true;
 }
 static string RingKey(int[] v){
    int min=0,n=v.Length;
    for(int i=2;i<n;i+=2)if(v[i]<v[min]||(v[i]==v[min]&&v[i+1]<v[min+1]))min=i;
    int sign=Twice(v)>0?1:-1;
    var w=new System.Text.StringBuilder();
    for(int i=0;i<n;i+=2){int j=(min+n+i*sign)%n;w.Append(v[j]).Append(',').Append(v[j+1]).Append(';');}
    return w.ToString();
 }
 void FinalizeBlocks(List<Bitmap> masks,double[][] facilities,Ct3Geometry engine,J stats){
    var metadata=new List<object[]>();var shapes=new List<int[]>();var seen=new HashSet<string>();var ids=new HashSet<int>();
    int[] heights=new int[3];int holes=0,cutChecks=0;
    bool clearance=S(cfg,"building_clearance")=="street-display-v1";
    var trimmed=new List<int>();double reduced=0;
    foreach(var source in blockParts){
       if(!BodyDry(source,masks)){Omit("water");continue;}
       IEnumerable<BlockPart> draw=new[]{source};
       if(!source.Elevated&&engine.SurfaceConflict(source.Rings)){
          if(!clearance||++cutChecks>64||SolidArea(source.Rings)<16){Omit("road");continue;}
          List<BlockPart> clipped;
          try{clipped=DisplayCuts(source,engine);}
          catch(InvalidOperationException){Omit("road");continue;}
          catch(ArgumentException){Omit("road");continue;}
          catch(System.Runtime.InteropServices.COMException){Omit("road");continue;}
          if(clipped.Count==0){Omit("road");continue;}
          trimmed.Add(source.Id);reduced+=SolidArea(source.Rings)-clipped.Sum(x=>SolidArea(x.Rings));
          draw=clipped;
       }
       foreach(var b in draw){
       int[] ring=b.Rings[0];
       if(b!=source&&!BodyDry(b,masks)){Omit("water");continue;}
       if(facilities.Any(p=>b.Rings.Count(q=>ContainsXY(q,p[0]*65535,p[1]*65535))%2!=0)){Omit("facility");continue;}
       if(!seen.Add(RingKey(ring))){Omit("duplicate");continue;}
       ids.Add(b.Id);shapes.Add(ring);holes+=b.Rings.Length-1;heights[b.Source]++;
       metadata.Add(new object[]{b.H,b.Source,b.Id,b.Style,b.Rings.Skip(1).ToArray()});
    }
    }
    if(clearance){
      stats["cut_features"]=trimmed.Distinct().Count();stats["cut_rows"]=trimmed;
      stats["cut_area_m2"]=Math.Round(reduced,2);
      stats["clearance"]="Visual road gaps only (3.8, 5, 8 m). Source polygons unmodified. No verified crossing or clearance.";
    }
    scene["footprints"]=shapes;scene["masses"]=metadata;
    // Piers split by the same vector feature only. Never group unrelated nearby buildings.
    if(blockOrigins.Count>0){
     var parts=new List<object[]>();
     var lengths=blockOrigins.Values.GroupBy(q=>q).ToDictionary(g=>g.Key,g=>g.Count());
     var valid=metadata.Select((m,i)=>new{Id=(int)m[2],Index=i}).Where(o=>blockOrigins.ContainsKey(o.Id));
     foreach(var g in valid.GroupBy(o=>blockOrigins[o.Id])){
       int num=lengths[g.Key];
       if(num<4||num>128||g.Count()!=num||g.Select(q=>q.Id).Distinct().Count()!=num||g.Any(o=>trimmed.Contains(o.Id)))continue;
       parts.Add(new object[]{g.Key.Split('-')[0],g.Select(o=>o.Index).ToArray()});
     }
     if(parts.Count>0)scene["sharedOrigins"]=parts;
    }
    stats["footprints"]=shapes.Count;stats["solid_features"]=ids.Count;stats["solid_parts"]=metadata.Count;
    stats["courtyards"]=holes;stats["tag_height"]=heights[0];stats["by_levels"]=heights[1];stats["indicative"]=heights[2];
    stats["omitted"]=suppressed;
 }
 readonly List<int[]> surfaceLines=new List<int[]>();
 J ConvertScene(J collection,bool allowFacilities){
   bounds=Numbers(V(cfg,"map_extent"));string crs=S(cfg,"map_crs"),fc=S(cfg,"feature_crs");
   var source=V(cfg,"feature_source");var url=S(source,"url");var label=S(source,"label");
   Require(ValidBox(bounds)&&!Blank(url)&&!Blank(label)&&!Restricted(url+" "+label),"Check map extent and authorised vector source");
   Require(In(crs,"EPSG:3857","EPSG:4326","LOCAL_METRES","EPSG:27700")&&(crs==fc||(crs=="EPSG:3857"&&fc=="EPSG:4326")),"Use co-registered vectors or WGS84 vectors for Web Mercator");
   if(In(crs,"LOCAL_METRES","EPSG:27700"))for(int i=0;i<2;i++)Require(Math.Abs((bounds[i+2]-bounds[i])/size[i]-1)<=.005,"Metric bounds disagree with ground size");
   var layer=A(collection,"features");Require(S(collection,"type")=="FeatureCollection"&&layer.Length<=40000,"Provide a cropped GeoJSON FeatureCollection");
   var decks=new List<int[]>();var roads=new List<int[]>();var buildings=new List<int[]>();var pts=new List<J>();var tracks=new List<double[][]>();var airstrips=new List<J>();
   var seen=new HashSet<string>();
   int skipped=0,rowId=0;
   foreach(var f in layer){
      rowId++;
      object p=V(f,"properties"),shape=V(f,"geometry");string type=S(shape,"type");
      if(shape==null||p==null||Tag(p,"construction")||Tag(p,"proposed")||Tag(p,"disused")||Tag(p,"abandoned")||Tag(p,"tunnel")||S(p,"location")=="underground")continue;
      var a=A(shape,"coordinates");string h=S(p,"highway"),w=S(p,"railway"),air=S(p,"aeroway"),house=S(p,"building");
      if(type=="Point"){
        if(!allowFacilities)continue;
        string id=null,anchor=null;
        if(w=="station"&&!In(S(p,"station"),"subway","light_rail")&&S(p,"train")!="no")id="station";
        if(air=="terminal"){id="airport";anchor="terminal";}
        if(air=="control_tower"||S(p,"tower:type")=="air_traffic_control"){id="tower";anchor="tower";}
        if(id==null)continue;
        var uv=Coord(a);if(uv==null){skipped++;continue;}
        string k=id+":"+Math.Round(uv[0],5)+":"+Math.Round(uv[1],5);
        if(seen.Add(k))pts.Add(new J{{"id",id},{"anchor",anchor},{"uv",uv},{"name",S(p,"name")},{"source",label}});
        continue;
      }
      bool road=type=="LineString"&&In(h,"motorway","motorway_link","trunk","trunk_link","primary","primary_link","secondary","secondary_link","tertiary","tertiary_link","residential","living_street","service","unclassified");
      bool rail=allowFacilities&&type=="LineString"&&w=="rail"&&!Tag(p,"service");
      bool runway=allowFacilities&&type=="LineString"&&air=="runway"&&a.Length==2&&Between(p,"width",4,150);
      if(shapeMode&&(type=="Polygon"||type=="MultiPolygon")&&!Blank(house)){
        if(In(house,"no","construction","proposed","ruins","roof","air_shaft","bridge","railway_arch","demolished","destroyed")||ReadUnit(p,"layer",false)<0){Omit("non_body");continue;}
        var polys=type=="Polygon"?new object[]{a}:a;
        if(polys.Length<1||polys.Length>512){skipped++;Omit("geometry");continue;}
        foreach(var poly in polys){
          var part=ParseBody(ArrayOf(poly),p,rowId);
          if(part==null){skipped++;Omit("geometry");continue;}
          string sourceKey=S(p,"tile_feature"),partKey=S(p,"tile_group");
          if(!Blank(partKey)&&partKey.Length<=6&&partKey.All(char.IsDigit)&&!Blank(sourceKey)&&sourceKey.Length<=22&&sourceKey.All(c=>c>='0'&&c<='9')&&sourceKey!="0")
             blockOrigins[rowId]=sourceKey+"-"+partKey;
          blockParts.Add(part);buildings.Add(part.Rings[0]);
        }
        continue;
      }
      bool building=type=="Polygon"&&a.Length==1&&!Blank(house)&&!In(house,"no","construction","proposed","ruins","roof");
      // Only reviewed, closed road-deck polygons count. A line that crosses a river does not prove a bridge.
      bool deck=type=="Polygon"&&a.Length==1&&S(p,"man_made")=="bridge"&&Yes(p,"ct3_road_deck")&&!Blank(S(r,"bridge_evidence"));
      if(!road&&!rail&&!runway&&!building&&!deck)continue;
      if(building||deck)a=ArrayOf(a[0]);
      if(a.Length<2||a.Length>4096){skipped++;continue;}
      var uvList=a.Select(Coord).ToArray();if(uvList.Any(pair=>pair==null)){skipped++;continue;}
      if(rail){tracks.Add(uvList);continue;}
      if(runway){airstrips.Add(new J{{"a",uvList[0]},{"b",uvList[1]},{"width",N(p,"width")}});continue;}
      var q=uvList.SelectMany(u=>u).Select(j=>(int)Math.Round(j*65535)).ToList();
      if(road){
        int tier=h=="service"?0:(In(h.Split('_')[0],"motorway","trunk","primary","secondary")?2:1);
        q.Insert(0,tier);roads.Add(q.ToArray());
        if(shapeMode&&!Tag(p,"bridge")&&!Tag(p,"covered")&&ReadUnit(p,"layer",false)==0)surfaceLines.Add(roads[roads.Count-1]);
      }else{
        if(q.Count<8||q[0]!=q[q.Count-2]||q[1]!=q[q.Count-1]){skipped++;continue;}
        q.RemoveRange(q.Count-2,2);
        if(deck){Require(decks.Count<512&&q.Count<=2048,"Crop the bridge outlines");decks.Add(q.ToArray());}
        else buildings.Add(q.ToArray());
      }
   }
   if(allowFacilities)features=new J{{"locations",pts},{"rail",tracks},{"runways",airstrips},{"sources",new[]{url}}};
   report["excluded_geometry"]=skipped;
   return new J{{"format","ct3-scene-1"},{"scale",65535},{"origin",new J{{"url",url},{"label",label},{"nominalMapSize",size}}},{"roads",roads},{"decks",decks},{"footprints",buildings},{"sites",new int[0][]}};
 }
 static double[] Position(object v){
    var uv=Numbers(v);Require(uv.Length==2&&uv.Min()>=0&&uv.Max()<=1,"Facility outside the map");return uv;
 }
 void CheckTransport(){
   if(features==null)return;
   foreach(var item in A(features,"locations")){
     Position(V(item,"uv"));Require(In(S(item,"id"),"airport","station","tower"),"Unknown facility type");
     if(V(item,"heading")!=null)Require(Numeric(V(item,"heading")),"Invalid facility direction");
   }
   foreach(var rw in A(features,"runways")){
     var a=Position(V(rw,"a"));var b=Position(V(rw,"b"));
     Require(Between(rw,"width",.1,150)&&Dist(size[0]*(a[0]-b[0]),size[1]*(a[1]-b[1]))>N(rw,"width"),"Check runway width and endpoints");
   }
   foreach(var line in A(features,"rail")){
      var points=ArrayOf(line);Require(points.Length>=2,"Invalid rail section");
      foreach(var point in points)Position(point);
   }
   report["transport"]="REVIEWED";
 }
 bool Dry(List<Bitmap> masks,int[] site,Ct3Geometry engine){
    if(masks.Count==0)return noWater;
    var corners=engine.Corners(site);
    foreach(var bm in masks){
       if(bm.GetPixel((int)Math.Round(site[1]*(bm.Width-1.0)/65535),(int)Math.Round(site[2]*(bm.Height-1.0)/65535)).R>127)return false;
       for(int i=0;i<8;i+=2){
         int x=(int)Math.Round(corners[i]/size[0]*(bm.Width-1)),y=(int)Math.Round(corners[i+1]/size[1]*(bm.Height-1));
         if(x<0||y<0||x>=bm.Width||y>=bm.Height||bm.GetPixel(x,y).R>127)return false;
       }
    }
    return true;
 }
 void ReadScene(){
   bool transit=verified&&Yes(r,"transport_verified")&&!Blank(S(r,"transport_evidence"));
   if(!Blank(S(cfg,"transport"))&&transit)features=Read(Src(S(cfg,"transport")));
   bool canRoads=S(report,"roads")=="SOURCE_ONLY",canBuildings=S(report,"buildings")=="FOOTPRINT_REVIEW";
   if(vectorFile==null||!(canRoads||canBuildings||transit)){CheckTransport();return;}
   bool generate=!Blank(S(cfg,"scene_geojson"));
   string chosenMode=S(cfg,"building_mode");
   Require(In(chosenMode,"","footprint","prefab"),"building_mode must be footprint or prefab");
   shapeMode=generate&&canBuildings&&(chosenMode=="footprint"||(chosenMode==""&&In(S(V(r,"goal"),"detail"),"district","building")));
   Require(chosenMode!="footprint"||shapeMode,"Footprint mode requires co-registered, reviewed source GeoJSON");
   var source=Read(vectorFile);scene=generate?ConvertScene(source,transit&&features==null):source;
   if(!generate)Require(!scene.ContainsKey("masses"),"Supply the original reviewed GeoJSON for footprint massing");
   CheckTransport();
   var origin=V(scene,"origin");var refSize=Numbers(V(origin,"nominalMapSize"));
   Require(S(scene,"format")=="ct3-scene-1"&&N(scene,"scale")==65535&&!Blank(S(origin,"label"))&&!Blank(S(origin,"url"))&&refSize.Length==2&&!Restricted(S(origin,"url")+" "+S(origin,"label")),"Missing source or normalized map geometry");
   for(int i=0;i<2;i++)Require(Math.Abs(size[i]-refSize[i])<=.1,"Scene and terrain extents disagree");
   var roads=A(scene,"roads");var outlines=A(scene,"footprints");var proposed=A(scene,"sites");
   if(!generate||!canRoads||roads.Length==0||Blank(S(r,"bridge_evidence")))scene.Remove("decks");
   report["verified_decks"]=A(scene,"decks").Length;
   Require(roads.Length<=50000&&outlines.Length<=60000&&proposed.Length<=50000,"Split this map into smaller geographic tiles");
   Require(canRoads||roads.Length==0,"Review the road source or omit that layer");
   Require(canBuildings||(outlines.Length==0&&proposed.Length==0),"Review footprints or omit unverified buildings");
   Require(outlines.Length==0||size.Max()<=150000,"Keep national overview free of individual buildings. Use separate city sheets.");
   var check=V(r,"site_check");
   if((generate&&outlines.Length>0)||proposed.Length>0)
     Require(Yes(check,"water")&&Yes(check,"roads")&&Yes(check,"footprints")&&!Blank(S(check,"method")),"Verify sites against footprints, water and roads");
   var engine=new Ct3Geometry(size[0],size[1]);
   if(shapeMode){foreach(var line in surfaceLines)engine.Road(Numbers(line));}
   else foreach(var line in roads)engine.Road(Numbers(line));
   var rings=outlines.Select(Numbers).ToArray();
   foreach(var ring in rings)Require(ring.Length>=6&&ring.Length<=8192&&(ring.Length&1)==0&&ring.All(x=>x>=0&&x<=65535&&Math.Floor(x)==x),"Invalid footprint coordinates");
   var sites=new List<int[]>();var used=new HashSet<int>();
   var facilities=A(features,"locations").Select(item=>Position(V(item,"uv"))).ToArray();
   var masks=new List<Bitmap>();
   try{
     if(outlines.Length>0){
       foreach(var q in A(cfg,"water"))masks.Add(new Bitmap(Src(S(q,"mask"))));
       if(!Blank(S(cfg,"route_mask")))masks.Add(new Bitmap(Src(S(cfg,"route_mask"))));
     }
     if(shapeMode){
       var summary=new J{{"lines",roads.Length},{"sites",0},{"received",outlines.Length}};
       FinalizeBlocks(masks,facilities,engine,summary);
       scene["sites"]=sites;report["scene"]=summary;return;
     }
     for(int i=0;i<(generate?rings.Length:proposed.Length);i++){
       int[] q=generate?engine.Fit(rings[i],i):ArrayOf(proposed[i]).Select(Whole).ToArray();
       if(q==null)continue;
       Require(q.Length==6&&q[0]>=0&&q[0]<rings.Length,"Missing source footprint for a proposed building");
       if(used.Contains(q[0])||!Dry(masks,q,engine))continue;
       if(facilities.Any(f=>Dist((f[0]-q[1]/65535.0)*size[0],(f[1]-q[2]/65535.0)*size[1])<25))continue;
       if(engine.Verified(rings[q[0]],q,true)){used.Add(q[0]);sites.Add(q);}
     }
   }finally{foreach(var bmp in masks)bmp.Dispose();}
   scene["sites"]=sites;
   report["scene"]=new J{{"lines",roads.Length},{"footprints",outlines.Length},{"sites",sites.Count}};
 }
}
