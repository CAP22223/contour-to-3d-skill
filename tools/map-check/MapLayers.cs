using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Globalization;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class Atlas {
  static double Cross(P[] points){
    double s=0;P a=points[0];
    for(int i=2;i<points.Length;i++)s+=(points[i-1].x-a.x)*(points[i].y-a.y)-(points[i].x-a.x)*(points[i-1].y-a.y);
    return s;
  }
  static double Halfspace(P p,int k,Box b){return k==0?p.x-b.a:k==1?b.c-p.x:k==2?p.y-b.b:b.d-p.y;}
  static P Restrict(P p,Box b){return new P(Math.Max(b.a,Math.Min(b.c,p.x)),Math.Max(b.b,Math.Min(b.d,p.y)));}
  static P Lerp(P a,P b,double u){return new P(a.x+(b.x-a.x)*u,a.y+(b.y-a.y)*u);}
  static P[] ClipRing(P[] poly,Box b){
    if(poly.Length<3)return null;
    for(int k=0;k<4;k++){
      P prev=poly[poly.Length-1];double f=Halfspace(prev,k,b);var q=new List<P>();
      foreach(P cur in poly){
        double d=Halfspace(cur,k,b);
        if((f>=0)!=(d>=0))q.Add(Lerp(prev,cur,f/(f-d)));
        if(d>=0)q.Add(cur);prev=cur;f=d;
      }
      if(q.Count<3)return null;
      poly=q.ToArray();
    }
    var pts=new List<P>();
    foreach(P v in poly){P r=Restrict(v,b);if(pts.Count==0||pts[pts.Count-1].Dist(r)>1e-4)pts.Add(r);}
    if(pts.Count>1&&pts[pts.Count-1].Dist(pts[0])<1e-4)pts.RemoveAt(pts.Count-1);
    return pts.Count>=3?pts.ToArray():null;
  }
  static IEnumerable<P[]> Segments(P[] pts,Box box){
    var q=new List<P>();
    for(int i=1;i<pts.Length;i++){
      P a=pts[i-1],b=pts[i];double lo=0,hi=1;
      for(int k=0;k<4;k++){
        double u=Halfspace(a,k,box),v=Halfspace(b,k,box);
        if(u<0&&v<0){lo=1;hi=0;break;}
        if(u<0)lo=Math.Max(lo,u/(u-v));
        if(v<0)hi=Math.Min(hi,u/(u-v));
      }
      if(lo>=hi)continue;
      P x=Restrict(Lerp(a,b,lo),box),y=Restrict(Lerp(a,b,hi),box);
      if(x.Dist(y)<.0001)continue;
      if(q.Count>0&&q[q.Count-1].Dist(x)>.001){yield return q.ToArray();q.Clear();}
      if(q.Count==0)q.Add(x);q.Add(y);
    }
    if(q.Count>=2)yield return q.ToArray();
  }
  struct Entry{
    public P point; public string name,local,key,english; public double score;
  }
  readonly List<Entry> choices=new List<Entry>();
  class Area{public Feature f;public List<P[]> loops=new List<P[]>();public double area,height;public string style="yes";}
  class Way{public Feature f;public P[] pts;public string highway;public bool bridge;public int rank;}
  readonly List<Area> blocks=new List<Area>(),waterShapes=new List<Area>(),parks=new List<Area>();
  readonly List<Way> streets=new List<Way>();
  static bool Inside(P[] ring,P p){
    bool hit=false;
    for(int j=ring.Length-1,i=0;i<ring.Length;j=i++){
      P a=ring[i],b=ring[j];if((a.y>p.y)!=(b.y>p.y)&&(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x>p.x)hit=!hit;
    }return hit;
  }
  static bool Fits(Area g,P p){return g.loops.Count(r=>Inside(r,p))%2!=0;}
  static P Average(P[] path){return new P(path.Average(t=>t.x),path.Average(t=>t.y));}
  static P Middle(P[] line){
    double total=0;
    for(int i=1;i<line.Length;i++)total+=line[i].Dist(line[i-1]);
    double t=total*.5;
    for(int i=1;i<line.Length;i++){double l=line[i].Dist(line[i-1]);if(t<=l)return Lerp(line[i-1],line[i],t/Math.Max(.00001,l));t-=l;}
    return line[0];
  }
  PointF Pix(P p){return new PointF((float)((p.x-bbox.a)*(w-1)/bbox.W),(float)((bbox.d-p.y)*(h-1)/bbox.H));}
  double[] Pixel(P p){var z=Pix(p);return new[]{Math.Round(z.X,3),Math.Round(z.Y,3)};}
  P FromPixel(double[] p){return new P(bbox.a+bbox.W*p[0]/(w-1),bbox.d-bbox.H*p[1]/(h-1));}
  static bool Like(string a,string b){return !Blank(a)&&!Blank(b)&&String.Equals(a.Trim().Replace('_',' '),b.Trim().Replace('_',' '),StringComparison.OrdinalIgnoreCase);}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="LCMapStringW",ExactSpelling=true)]
  static extern int MapScript(int area,uint flags,string source,int length,StringBuilder dest,int size);
  static string Simplified(string label){
    if(Blank(label)||!RegexZh(label))return label;
    var result=new StringBuilder(2*label.Length+4);
    int length=MapScript(2052,0x02000000,label,-1,result,result.Capacity);
    return length>0&&length<=result.Length+1?result.ToString(0,length-1):label;
  }
  static P LabelAlong(P[] line,double fraction){
    double total=0;for(int i=1;i<line.Length;i++)total+=line[i].Dist(line[i-1]);
    double t=total*fraction;
    for(int i=1;i<line.Length;i++){double l=line[i].Dist(line[i-1]);if(t<=l)return Lerp(line[i-1],line[i],t/Math.Max(.00001,l));t-=l;}
    return line[0];
  }
  void RecordLabel(Feature f,P p,int score){
    if(!bbox.Has(p)||score==0)return;
    string cn=Clean(f.T("name:zh-Hans"),43);if(Blank(cn))cn=Clean(f.T("name:zh"),43);
    string native=Clean(f.T("name"),52),en=Clean(f.T("name:en"),52);
    cn=Simplified(cn);
    string main=Blank(cn)?(Blank(native)?en:native):cn;
    if(Blank(main)||main.Length>42)return;
    bool match=(new[]{cn,en,native}).Any(q=>Like(q,subject)||Like(q,title));
    double dist=center.Dist(p)*ground;
    if(match&&dist<Math.Min(200,Math.Max(metresX,metresY)*.2))score=1000;
    if(!match&&dist<32)return;
    string latin=main==native?en:native;
    choices.Add(new Entry{point=p,name=main,english=en,local=Like(latin,main)?"":latin,key=f.Layer+"/"+f.Key,score=score-dist/Math.Max(metresX,metresY)*25});
  }
  static double PointLine(P p,P[] line){
    double best=double.MaxValue;
    for(int i=1;i<line.Length;i++){
      P a=line[i-1],b=line[i];double dx=b.x-a.x,dy=b.y-a.y;
      double u=((p.x-a.x)*dx+(p.y-a.y)*dy)/Math.Max(1e-18,dx*dx+dy*dy);
      best=Math.Min(best,p.Dist(Lerp(a,b,Math.Max(0,Math.Min(1,u)))));
    }
    return best;
  }
  void FindPins(Bitmap mask){
    // A named bridge's approach can bear its name. Require both a water intersection and a bridge centreline.
    var spans=streets.Where(s=>s.bridge).Select(s=>s.pts).ToList();
    trace["discarded_linear_label_positions"]=choices.RemoveAll(e=>{
      bool bridge=e.key.StartsWith("transportation_name/",StringComparison.Ordinal);
      if(!bridge&&!e.key.StartsWith("waterway/",StringComparison.Ordinal))return false;
      var pt=Pix(e.point);
      if(mask.GetPixel(Math.Min(w-1,Math.Max(0,(int)Math.Round(pt.X))),Math.Min(h-1,Math.Max(0,(int)Math.Round(pt.Y)))).R<128)return true;
      if(bridge)return !spans.Any(s=>PointLine(e.point,s)*ground<18);
      return spans.Any(s=>PointLine(e.point,s)*ground<26);
    });
    var refs=new List<object>();
    Entry named=choices.OrderByDescending(e=>e.score).FirstOrDefault(e=>e.score>900);
    if(!overlay){
      bool known=named.score>900;
      P where=known?named.point:center;
      string display=known&&RegexZh(named.name)?named.name:title;
      if(known&&RegexZh(title))display=title;
      string native=known?(Blank(named.local)?named.name:named.local):subject;
      pins.Add(new J{{"name",display},{"local",Like(native,display)?"":native},{"xy",Pixel(where)}});
      refs.Add(new J{{"name",display},{"lon_lat",where.LL()},{"source",known?named.key:"locator"},{"delta_m",Math.Round(center.Dist(where)*ground,2)}});
      trace["anchor_status"]=known?"poi_near_locator":"locator_only";
    }
    foreach(var e in choices.OrderByDescending(i=>i.score)){
      if(pins.Count>=6)break;
      if(e.score>900||e.point.Dist(center)*ground<38)continue;
      var xy=Pixel(e.point);
      if(xy[0]<.035*w||xy[0]>.965*w||xy[1]<.035*h||xy[1]>.965*h)continue;
      if(pins.Any(v=>Like(S(v,"name"),e.name)||Like(S(v,"local"),e.local)||Like(S(v,"name"),e.local)||Like(S(v,"local"),e.name)||FromPixel(Numbers(V(v,"xy"))).Dist(e.point)*ground<Math.Min(98,.12*Math.Min(metresX,metresY))))continue;
      pins.Add(new J{{"name",e.name},{"local",e.local},{"xy",xy}});
      refs.Add(new J{{"name",e.name},{"source",e.key},{"lon_lat",e.point.LL()}});
    }
    trace["anchors"]=refs;
    // Extra named POIs are searchable, never visible as new UI labels. Count names
    // in the entire input before limiting the compact local index.
    var sites=choices.Where(e=>e.key.StartsWith("poi/",StringComparison.Ordinal))
       .OrderByDescending(e=>e.score).GroupBy(e=>e.key).Select(g=>g.First()).ToList();
    var names=sites.SelectMany(e=>new[]{e.name,e.local,e.english}.Where(k=>!Blank(k)).Distinct(StringComparer.OrdinalIgnoreCase))
        .GroupBy(k=>k,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.Count(),StringComparer.OrdinalIgnoreCase);
    var index=new List<object>();
    foreach(var e in sites.Take(256)){
     bool main=!overlay&&e.key==named.key&&named.score>900;
     string alias=Blank(e.english)||Like(e.english,e.local)||Like(e.english,e.name)?"":e.english;
     bool ambiguous=new[]{e.name,e.local,alias}.Any(n=>!Blank(n)&&names.ContainsKey(n)&&names[n]>(Like(e.name,n)||Like(e.local,n)?1:0));
     double dx=main?Math.Round(center.Dist(e.point)*ground,2):-1;
     var pos=Pixel(e.point);
     index.Add(new object[]{e.name,e.local,alias,Math.Round(pos[0]/(w-1),9),Math.Round(pos[1]/(h-1),9),e.key,dx,ambiguous,
        names[e.name],Blank(e.local)?0:names[e.local],Blank(alias)?0:names[alias]});
    }
    if(index.Count>0)trace["site_index"]=index;
  }
  static bool RegexZh(string s){return s.Any(c=>c>=0x3400&&c<=0x9fff);}
  void Objects(List<Tile> set){
    foreach(var t in set.Where(x=>!x.dem)){
      var clip=bbox.Cut(new Box(-half+t.x*span,half-(t.y+1)*span,-half+(t.x+1)*span,half-t.y*span));
      tileCount++;
      foreach(var f in ReadTile(t.data,t.x,t.y)){
        string cl=f.Class,sub=f.Sub,bridge=f.T("brunnel");
        if(bridge=="tunnel"||f.Value("layer")<0||f.Value("level")<0||f.T("indoor")=="1")continue;
        if(f.Type==3){
          var bag=f.Layer=="building"?blocks:f.Layer=="water"?waterShapes:(f.Layer=="landcover"&&In(cl,"grass","wood","farmland","park","wetland"))?parks:null;
          if(bag==null)continue;
          if(bag==blocks&&(f.Value("render_min_height")>0||In(f.T("hide_3d"),"True","true","1")))continue;
          Area piece=null;
          foreach(var path in f.Paths){
            if(path.Length<3)continue;
            bool outer=Cross(path)<0;
            if(outer)piece=null;
            if(!outer&&piece==null)continue;
            var cut=ClipRing(path,clip);if(cut==null)continue;
            double area=Math.Abs(Cross(cut))*.5*ground*ground;
            if(area<.15||(outer&&bag==blocks&&area<4))continue;
            if(outer){
              piece=new Area{f=f,area=area,height=f.Value("render_height")};bag.Add(piece);
            }else{
              if(!Inside(piece.loops[0],cut[0]))continue;
              piece.area-=area;
            }
            piece.loops.Add(cut);
          }
        }else if(f.Type==2){
          if(f.Layer=="waterway"||f.Layer=="transportation_name"){
            bool river=f.Layer=="waterway"&&cl=="river";
            bool bridgeName=f.Layer=="transportation_name"&&In(cl,"primary","secondary","trunk","tertiary")&&System.Text.RegularExpressions.Regex.IsMatch(f.T("name"),@"\b(bridge|pont|ponte|puente)\b|桥|橋",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if(river||bridgeName)foreach(var path in f.Paths)foreach(var s in Segments(path,clip))if(s[0].Dist(s[s.Length-1])*ground>45){
              if(river){RecordLabel(f,LabelAlong(s,.25),153);RecordLabel(f,LabelAlong(s,.75),152);RecordLabel(f,Middle(s),129);}
              else RecordLabel(f,Middle(s),System.Text.RegularExpressions.Regex.IsMatch(f.T("name"),@"(bridge|桥|橋)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)?148:80);
            }
            continue;
          }
          if(f.Layer!="transportation"||In(f.T("access"),"no","private")||!In(cl,"motorway","trunk","primary","secondary","tertiary","minor","service","track","path","rail"))continue;
          bool walk=cl=="path"&&In(sub,"footway","pedestrian","cycleway","path");
          if(cl=="path"&&!walk)continue;
          string hway=cl=="minor"?"residential":cl=="track"?"service":cl;
          int rank=walk?-1:cl=="rail"?-2:In(cl,"minor","track","service")?0:cl=="tertiary"?1:2;
          foreach(var path in f.Paths)foreach(var s in Segments(path,clip)){
            if(s.Length>4096||s.Length<2)continue;
            streets.Add(new Way{f=f,pts=s,highway=hway,rank=rank,bridge=bridge=="bridge"});
          }
        }else if(f.Type==1&&(f.Layer=="poi"||f.Layer=="place")){
          int score=0;
          if(In(cl,"castle","attraction","museum","monument","viewpoint","aquarium","stadium","place_of_worship","town_hall","theatre","university","college","gallery","lighthouse","embassy"))score=70;
          if(In(cl,"attraction","castle","museum","monument"))score=95;
          if(In(cl,"hospital","library","park","railway","ferry_terminal","aerodrome","information","lodging"))score=28;
          if(f.Layer=="place")score=cl=="city"?75:45;
          if(!Blank(f.T("name:zh")))score+=32;
          if(In(cl,"castle","place_of_worship")&&!Blank(f.T("name:zh")))score+=33;
          if(System.Text.RegularExpressions.Regex.IsMatch(f.T("name"),@"\b(Abbey|Cathedral|National|Palace|Parliament|Citadel|Basilica|Gare)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase)&&In(cl,"castle","monument","place_of_worship","museum","university","attraction"))score+=39;
          if(sub=="bus_stop"||cl=="bus"||sub=="platform")score=0;
          if(ptname(f)&&Like(f.T("name"),subject))score=130;
          if(score>0)foreach(var q in f.Paths)foreach(var p in q)if(clip.Has(p))RecordLabel(f,p,score);
        }
      }
      t.data=null;
    }
    Require(tileCount>0&&blocks.Count<=11000&&streets.Count<=22000,"District too dense. Request a smaller extent.");
  }
  bool ptname(Feature f){return !In(f.Class,"bus","gate","entrance","information")&&f.Sub!="bus_stop";}

  static GraphicsPath DrawPath(Area a,Func<P,PointF> pixel){
    GraphicsPath result=new GraphicsPath(FillMode.Alternate);
    foreach(var r in a.loops)if(r.Length>=3)result.AddPolygon(r.Select(pixel).ToArray());
    return result;
  }
  static Color Rgb(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
  static void Paint(Graphics g,GraphicsPath p,int colour){using(var b=new SolidBrush(Rgb(colour)))g.FillPath(b,p);}
  static void Stroke(Graphics g,PointF[] line,double width,int colour){
    using(Pen pen=new Pen(Rgb(colour),(float)width)){
      pen.LineJoin=LineJoin.Round;pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;g.DrawLines(pen,line);
    }
  }
  void AddFeature(string type,object coords,J properties){
    geo.Add(new J{{"type","Feature"},{"geometry",new J{{"type",type},{"coordinates",coords}}},{"properties",properties}});
  }
  static double[][] Closed(P[] ring){return ring.Concat(ring.Take(1)).Select(p=>p.XY()).ToArray();}
  static double[][][] Polygon(Area b){return b.loops.Select(q=>Closed(q)).ToArray();}
  int discarded=0;
  void Cartography(){
    // Use the source data for each road, river and building. Never jitter or fill gaps.
    var buildings=new List<Area>();
    var occupancy=new Dictionary<long,List<Area>>();
    foreach(Area a in blocks.OrderByDescending(b=>b.height).ThenByDescending(b=>b.area)){
      if(a.area<4)continue;
      var outer=a.loops[0];var mid=Average(outer);
      int ix=(int)((mid.x-bbox.a)*ground/30),iy=(int)((mid.y-bbox.b)*ground/30);
      long pos=ix+iy*65536L;
      List<Area> seen;
      if(!occupancy.TryGetValue(pos,out seen)){seen=new List<Area>();occupancy.Add(pos,seen);}
      if(seen.Any(q=>q.area>.57*a.area&&q.area<1.75*a.area&&Average(q.loops[0]).Dist(mid)*ground<Math.Min(4,Math.Sqrt(a.area)*.26)&&Fits(q,mid))){
       discarded++;continue;
      }
      seen.Add(a);buildings.Add(a);
    }
    double px=(w-1)/metresX;
    using(var mask=new Bitmap(w,h,PixelFormat.Format24bppRgb))
    using(var map=new Bitmap(w,h,PixelFormat.Format24bppRgb)){
     using(var g=Graphics.FromImage(map))
     using(var m=Graphics.FromImage(mask)){
      m.Clear(Color.Black);m.SmoothingMode=SmoothingMode.None;
      g.Clear(Rgb(0xf4f1ea));g.SmoothingMode=SmoothingMode.AntiAlias;
      if(!overlay)foreach(var park in parks)using(var p=DrawPath(park,Pix))Paint(g,p,park.f.Class=="wood"?0xabccb6:0xcde0c4);
      foreach(var a in waterShapes)using(var p=DrawPath(a,Pix)){
        m.FillPath(Brushes.White,p);if(!overlay)Paint(g,p,0x8ac9db);
      }
      // Keep identity per decoded feature, never join identical numeric IDs from separate tiles.
      var groups=blocks.GroupBy(a=>a.f).Where(q=>q.Count()>=4&&q.Count()<=128)
        .Select((q,i)=>new{Feature=q.Key,Id=i+1}).ToDictionary(k=>k.Feature,k=>k.Id);
      // Keep a thin outline of each source roof under its 3D shape.
      foreach(var a in buildings){
        if(!overlay)using(var p=DrawPath(a,Pix)){Paint(g,p,0xc5ced5);using(var pen=new Pen(Rgb(0xa8b6bf),.8f))g.DrawPath(pen,p);}
        var info=new J{{"building",a.style},{"tile_feature",a.f.Key},{"height_basis","rendered"}};
        if(groups.ContainsKey(a.f))info["tile_group"]=groups[a.f].ToString(Inv);
        if(a.height>=1&&a.height<=1000)info["height"]=Math.Round(a.height,1).ToString(Inv);
        AddFeature("Polygon",Polygon(a),info);
      }
      var sorted=streets.OrderBy(s=>s.bridge?9:s.rank).ThenBy(s=>s.rank).ToList();
      for(int pass=0;pass<2;pass++)foreach(var s in sorted){
        int rank=s.rank;bool onRoad=rank>=0;
        if(onRoad&&pass==0){
           J props=new J{{"highway",s.highway},{"tile_feature",s.f.Key}};
           if(s.bridge)props["bridge"]="yes";
           if(s.f.Value("layer")>0)props["layer"]=s.f.Value("layer");
           AddFeature("LineString",s.pts.Select(p=>p.XY()).ToArray(),props);
        }
        if(overlay)continue;
        var line=s.pts.Select(Pix).ToArray();
        double weight=(rank==2?8:rank==1?6:rank==0?3.8:rank==-2?2.2:1.6)*px;
        weight=Math.Min(26,Math.Max(1.15,weight));
        if(pass==0){
          if(onRoad||rank==-2)Stroke(g,line,weight+Math.Max(1.2,px),s.bridge?0x686d74:rank==-2?0x9a9794:0xc1c4c6);
          else Stroke(g,line,weight,0xffffff);
        }else if(onRoad||rank==-2)Stroke(g,line,weight,rank==2?0xfff5dd:rank==-2?0xe1dbd0:0xffffff);
      }
     }
     if(!overlay)map.Save(Start("map.png"),ImageFormat.Png);
     var info0=mask.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
     try{
       byte[] buf=new byte[3*w];
       for(int y=0;y<h;y++){
         Marshal.Copy(IntPtr.Add(info0.Scan0,y*info0.Stride),buf,0,buf.Length);
         for(int i=0;i<buf.Length;i+=3)if(buf[i]>127)wet++;
       }
     }finally{mask.UnlockBits(info0);}
     FindPins(mask);
     if(wet>0)mask.Save(Start("water-mask.png"),ImageFormat.Png);
    }
    trace["water_pixels"]=wet;trace["water_features"]=waterShapes.Count;trace["source_roof_parts"]=blocks.Count;
    trace["stacked_candidates_removed"]=discarded;trace["bridge_centrelines"]=streets.Count(x=>x.rank>=0&&x.bridge);
    trace["road_lines"]=streets.Count(x=>x.rank>=0);
    trace["unverified_bridge_decks"]="No crossing permissions inferred from centre lines.";
    if(geo.Count>0)Write(Start("features.geojson"),new J{{"type","FeatureCollection"},{"features",geo}});
  }
 }
}
