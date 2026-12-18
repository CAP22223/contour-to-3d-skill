// Associate a separately sourced OSM building and its child parts by the Overture building ID.
// Geometry is represented in centimetres, east and south from the requested map centre.
// Accuracy is limited by the published vector tiles, not by these storage units.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class Atlas {
  sealed class DetailRecord {
   public Feature f;public string key,native,label,osm,kind;public bool main;
   public double area,height,score;
   public string[] aliases;
   public List<Feature> parts;
  }
  static bool IsBuilding(Feature f){return f.Type==3&&f.Paths.Count>0&&f.Paths[0].Length>2&&f.T("is_underground")!="True";}
  static double Sized(Feature f){return Math.Abs(f.Paths.Sum(q=>Cross(q)))*.5;}
  static bool HasPoint(Feature f,P x){return f.Paths.Count(t=>Inside(t,x))%2==1;}
  static string DetailName(string s){
    return Regex.Replace(Clean(s,68),@"[|\\/]+"," ").Trim();
  }
  static string SourceId(Feature f){
    var tags=f.T("sources");
    if(f.T("@geometry_source")!="OpenStreetMap"||tags.Length>40000)return "";
    foreach(var entry in JsonReader(tags) as object[]??new object[0]){
      string id=S(entry,"record_id");
      if(Regex.IsMatch(id,@"^[wr][1-9]\d{0,17}(@\d{1,9})?$")&&S(entry,"dataset")=="OpenStreetMap")return id;
    }
    return "";
  }
  static string FeatureLink(string code){
   return "https://www.openstreetmap.org/"+(code[0]=='r'?"relation/":"way/")+code.Split('@')[0].Substring(1);
  }
  static string StyleOf(string names,Feature f,double height,double area){
    if(Regex.IsMatch(names,@"london eye|ferris wheel|observation wheel|摩天轮|伦敦眼|grande roue")&&height>45)return "wheel";
    if(f.T("subtype")=="entertainment"&&height>7&&area>80&&Regex.IsMatch(names,@"arc de triomphe|triumphal arch|arch of |凯旋门|凱旋門|arco di trionfo"))return "arch";
    if(f.T("subtype")=="entertainment"&&Regex.IsMatch(names,@"eiffel|lattice tower|钢塔|铁塔|鐵塔")&&height>95&&area>1900)return "lattice";
    if(Regex.IsMatch(names,@"campanile|bell tower|belfry|glockenturm")&&area<1300&&!Regex.IsMatch(names,@"clock tower|clocktower|big ben|大本钟"))return "bell";
    if(Regex.IsMatch(names,@"clock tower|clocktower|big ben|大本钟|大笨钟|tour de l.horloge")&&area<1100&&height>20)return "clock";
    if(Regex.IsMatch(names,@"鐘樓|钟塔|钟楼")&&area<1100&&height>20)return "bell";
    if(f.T("subtype")=="religious"||In(f.Class,"church","cathedral","abbey","chapel","basilica","mosque","temple")||Regex.IsMatch(names,@"abbey|cathedral|cathédrale|basilica|大教堂|圣母院|修道院"))return "church";
    if(Regex.IsMatch(names,@"palace|palais|palazzo|castle|château|王宫|皇宫|城堡|议会"))return "palace";
    if(height>75&&area<5500)return "tower";
    return "form";
  }
  int[] EncodeRing(P[] r){
    var ar=new int[2*r.Length];
    for(int i=0;i<r.Length;i++){
      ar[2*i]=checked((int)Math.Round((r[i].x-center.x)*ground*100));
      ar[2*i+1]=checked((int)Math.Round((center.y-r[i].y)*ground*100));
    }
    return ar;
  }
  string Roof(Feature f){var s=f.T("roof_shape");return Regex.IsMatch(s,@"^[a-z_]{1,22}$")?s:"";}
  static double Ht(Feature f){return Math.Round(Math.Max(0,Math.Min(950,f.Value("height"))),2);}
  static bool SameWord(string s,string t){return !Blank(s)&&!Blank(t)&&Like(s,t);}
  DetailRecord Consider(Feature f,List<Feature> parts,List<Entry> points){
    var id=f.T("id");if(!Regex.IsMatch(id,@"^[a-z0-9\-]{16,60}$"))return null;
    string raw=DetailName(f.T("@name"));if(Blank(raw))return null;
    double area=Sized(f)*ground*ground;
    if(area<22||area>160000||f.Paths.Count>50||f.Paths.Sum(z=>z.Length)>5000||f.Paths.Count(p=>Cross(p)<0)!=1)return null;
    if(f.Paths[0].Any(p=>!bbox.Has(p)))return null;
    string osm=SourceId(f);if(Blank(osm))return null;
    if(pick.HasValue){
      var ring=f.Paths[0];var mid=new P(.5*(ring.Min(x=>x.x)+ring.Max(x=>x.x)),.5*(ring.Min(x=>x.y)+ring.Max(x=>x.y)));
      var z=pick.Value;
      if(!z.Has(mid)&&!ring.Any(z.Has)&&!HasPoint(f,new P((z.a+z.c)*.5,(z.b+z.d)*.5)))return null;
    }
    var names=new List<string>{raw};
    string cn="";
    if(!Blank(f.T("names"))&&f.T("names").Length<30000){
      var nm=Map(V(JsonReader(f.T("names")),"common"));
      cn=Simplified(DetailName(S(nm,"zh")));
      names.Add(cn);names.Add(DetailName(S(nm,"en")));
    }
    bool contains=HasPoint(f,center);
    var point=points.FirstOrDefault(e=>HasPoint(f,e.point)&&
       ((e.score>900&&e.point.Dist(center)*ground<=30&&contains)||names.Any(v=>SameWord(v,e.english)||SameWord(v,e.name)||SameWord(v,e.local))));
    bool found=!Blank(point.key);
    bool main=!overlay&&contains&&((found&&point.score>900)||names.Any(v=>SameWord(v,title)||SameWord(v,subject)));
    if(found){names.Add(point.name);names.Add(point.english);names.Add(point.local);}
    if(main){names.Add(title);names.Add(subject);}
    names=names.Where(s=>!Blank(s)&&s.Length<=66).Select(DetailName).Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToList();
    string label=DetailName(main?title:found&&RegexZh(point.name)?point.name:(!Blank(cn)&&cn.Length<=34)?cn:raw);
    double top=Ht(f);
    if(parts!=null)top=Math.Max(top,parts.Where(k=>Sized(k)*ground*ground>=1).Select(Ht).DefaultIfEmpty(0).Max());
    bool tower=top>50&&f.Value("num_floors")>10;
    var words=String.Join(" ",names).ToLowerInvariant();
    bool incidental=Regex.IsMatch(words,@"\b(sofitel|hotel|hostel|ibis|hostellerie|restaurant|shop|café|motel|boutique|store|school|gym|garage|parkplatz|parking|apartments|résidence)\b|hôtel (?!de ville)|酒店|旅馆|公寓|停车场|合唱团|小学|商店|vent(ilation)? shaft|visitor entrance|turnstile|security booth|guardhouse|toilets?|substation|warehouse|gatehouse|通风井|安检|岗亭|洗手间|配电站|变电站");
    if(incidental&&!main)return null;
    string style=incidental?"form":StyleOf(words,f,top,area);
    bool major=style!="form"||In(f.Class,"museum","library","theatre","city_hall","university","stadium","train_station","hospital","opera_house","government","train_station","civic","monastery","public")||
      Regex.IsMatch(words,@"museum|monument|memorial|museum|gallery|theat(re|er)|opera|stadium|gare de |biblioth|town hall|city hall|government|parliament|assembly|supreme court|abbazia|national |townhall|monastery|博物馆|纪念|图书馆|剧院|体育馆|美术馆|市政厅|大会堂");
    bool residence=In(f.T("subtype"),"residential","shed","farm","outbuilding")||In(f.Class,"apartments","detached","terrace","shed","garage");
    bool civic=In(f.T("subtype"),"civic","religious","entertainment","education","transportation","military","sports","health");
    if(!main&&((!major&&!tower&&!civic&&!found&&area<3200)||(residence&&!major&&!found)||(area<160&&!major&&!found)||(!major&&!civic&&!tower&&area<850)))return null;
    if(!main&&((!major&&!tower&&!civic&&residence)||(!major&&!tower&&!civic&&area<2800&&!found)||(!major&&!tower&&!found&&area<670)))return null;
    double score=(main?10000:0)+(found?700:0)+(major?300:0)+(civic?90:0)+Math.Log(area)*8+Math.Min(180,top)+Math.Min(60,parts==null?0:parts.Count);
    return new DetailRecord{f=f,key=id,label=label,native=raw,main=main,osm=osm,kind=style,area=area,height=top,score=score,aliases=names.ToArray(),parts=parts??new List<Feature>()};
  }
  double PartScore(Feature part,double high){
    double a=Sized(part)*ground*ground,h=Ht(part);
    return Math.Sqrt(Math.Min(6000,a))*Math.Pow(Math.Max(.08,h/Math.Max(1,high)),.6)+(h>=high-.2?30:0)+(Roof(part).Length>0&&Roof(part)!="flat"?2:0);
  }
  J Plan(DetailRecord r){
    var f=r.f;double eave=f.Value("height");
    var shapes=new List<object>();var ids=new List<string>();
    int points=0;
    foreach(var a in r.parts.OrderByDescending(v=>PartScore(v,r.height))){
      double area=Sized(a)*ground*ground,hi=Ht(a),lo=Math.Round(Math.Max(0,a.Value("min_height")),2);
      if(area<1.1||hi<1.0||hi>930||lo>=hi||a.Paths.Count!=1||a.Paths[0].Length>1100||a.Paths[0].Any(p=>!bbox.Has(p)))continue;
      string source=SourceId(a);if(Blank(source)||ids.Contains(source))continue;
      var t=a.Paths[0];
      if(points+t.Length>(r.main||r.kind=="church"||r.kind=="palace"?2100:900))continue;
      var xy=Average(t);
      if(!Inside(f.Paths[0],xy)&&PointLine(xy,f.Paths[0])>2/ground)continue;
      points+=t.Length;
      shapes.Add(new object[]{lo,hi,Roof(a),Math.Max(0,Math.Min(hi-lo,a.Value("roof_height"))),EncodeRing(t)});
      ids.Add(source);
      if(shapes.Count>=(r.main||r.kind=="church"||r.kind=="palace"?84:30))break;
    }
    string origin=FeatureLink(r.osm);
    var packet=new J{{"gid",r.key},{"name",r.label},{"aliases",r.aliases},{"source",origin},{"ref",r.osm},{"main",r.main},{"type",r.kind},{"use",f.T("subtype")},{"area",Math.Round(r.area,1)},
      {"h",r.height},{"baseH",Math.Round(Math.Max(0,Math.Min(940,eave)),1)},{"estimated",r.height<1||f.T("@height_source")!="OpenStreetMap"&&r.height==Ht(f)},{"levels",Math.Min(160,Math.Max(0,f.Value("num_floors")))},
      {"roof",Roof(f)},{"cap",Math.Min(Math.Max(0,f.Value("roof_height")),r.height)},{"rings",f.Paths.Select(EncodeRing).ToArray()},{"parts",shapes},{"partRefs",ids}};
    return packet;
  }
  J CreateCatalog(SurveyDownloads s,J status){
    var byId=new Dictionary<string,Feature>();
    var sections=new Dictionary<string,List<Feature>>();
    var labels=choices.Where(e=>e.key.StartsWith("poi/",StringComparison.Ordinal)&&bbox.Has(e.point)).OrderByDescending(e=>e.score).Take(768).ToList();
    foreach(var t in s.tiles){
     foreach(var f in ReadTile(t.data,t.x,t.y,true)){
      if(!IsBuilding(f))continue;
      string id=f.T("id");
      if(Blank(id)||f.Paths[0].Length>6000)continue;
      if(f.Layer=="building"&&Blank(f.T("@name")))continue;
      if(!f.Paths[0].Any(p=>bbox.Has(p)))continue;
      // PMTiles supplies buffered tile edges. Reject a clipped fragment at a buffer seam.
      if(f.Paths[0].Any(p=>{double x=(p.x+half)/span-t.x,y=(half-p.y)/span-t.y;return x<=-.0078||y<=-.0078||x>=1.0078||y>=1.0078;}))continue;
      Feature was;if(!byId.TryGetValue(id,out was)||Sized(f)>Sized(was))byId[id]=f;
     }
    }
    foreach(var k in byId.Values.Where(x=>x.Layer=="building_part")){
      string id=k.T("building_id");if(Blank(id)||!byId.ContainsKey(id))continue;
      List<Feature> set;if(!sections.TryGetValue(id,out set))sections[id]=set=new List<Feature>();
      set.Add(k);
    }
    var all=new List<DetailRecord>();
    foreach(var f in byId.Values.Where(x=>x.Layer=="building")){
     List<Feature> parts;sections.TryGetValue(f.T("id"),out parts);
     var v=Consider(f,parts,labels);if(v!=null)all.Add(v);
    }
    if(all.Count(r=>r.main)>1){
      foreach(var r in all)r.main=false;
      status["ambiguous"]=true;
    }
    int budget=0;var packets=new List<J>();var detailRefs=new List<J>();
    foreach(var r in all.OrderByDescending(a=>a.score).ThenBy(a=>a.key)){
      var k=Plan(r);int n=Json(k).Length;if(n+budget>535000||n>85000)continue;
      budget+=n;packets.Add(k);
      detailRefs.Add(new J{{"name",r.label},{"gid",r.key},{"url",FeatureLink(r.osm)},{"osm_version",r.osm},{"height_m",r.height},{"type",r.kind},{"main",r.main},{"parts",A(k,"parts").Length}});
      if(packets.Count>=112)break;
    }
    int targets=detailMode=="main"?packets.Count(p=>Yes(p,"main")):detailMode=="all"?packets.Count:0;
    status["available"]=packets.Count;status["targets"]=targets;status["omitted"]=all.Count-packets.Count;
    trace["landmark_index"]=detailRefs;
    if(packets.Count==0){status["reason"]="No unambiguous named building in this area.";return null;}
    if(targets==0&&detailMode=="main")status["reason"]="No unique matching main building. Keep source context and report this limitation.";
    else if(detailMode!="catalog")status["action"]="The offline viewer builds the source-linked models when opened. Targets count is a plan, not a rendered-model count.";
    var top=packets.FirstOrDefault(p=>Yes(p,"main"));if(top!=null)status["primary"]=new J{{"name",S(top,"name")},{"source",S(top,"source")},{"height",N(top,"h")}};
    return new J{{"v",1},{"mode",detailMode},{"edition",s.release},{"unit",Math.Round(span/4096.0*ground,4)},{"items",packets},{"omitted",all.Count-packets.Count}};
  }
 }
}
