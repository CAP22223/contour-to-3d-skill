using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.IO.Compression;
using System.Diagnostics;
using System.Text.RegularExpressions;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 static string Deflate(byte[] bytes){
   using(var stream=new MemoryStream()){
      using(var zip=new DeflateStream(stream,CompressionLevel.Optimal,true))zip.Write(bytes,0,bytes.Length);
      return "~"+bytes.Length+"."+Convert.ToBase64String(stream.ToArray());
   }
 }
 // Difference the IEEE-754 bit patterns as integers, never heights as numbers.
 // Unsigned wrap + ZigZag + byte planes are reversible for every Float32 bit.
 static string ElevationBlock(byte[] raw) {
    string best=Deflate(raw);
    if(raw.Length%4!=0 || raw.Length>67108864 || !BitConverter.IsLittleEndian)return best;
    int n=raw.Length/4; byte[] planes=new byte[raw.Length];uint prior=0;
    unchecked{
     for(int i=0;i<n;i++){
      uint v=BitConverter.ToUInt32(raw,4*i);
      int delta=(int)(v-prior); prior=v;
      uint enc=(uint)((delta<<1)^(delta>>31));
      planes[i]=(byte)enc;planes[n+i]=(byte)(enc>>8);planes[2*n+i]=(byte)(enc>>16);planes[3*n+i]=(byte)(enc>>24);
     }
    }
    string alt=Deflate(planes);
    return alt.Length<best.Length?"^"+alt.Substring(1):best;
 }
 // Indexed, lossless storage for the rendered contour channel only. Leave the
 // source map and embedded auxiliary references alone. Unknown formats fall back.
 static string IndexedContour(string encoded) {
    if(encoded.Length<88000||!encoded.StartsWith("iVBOR",StringComparison.Ordinal)||!BitConverter.IsLittleEndian)return encoded;
    try{
     using(var stream=new MemoryStream(Convert.FromBase64String(encoded),false))
     using(var bmp=new Bitmap(stream)){
       int w=bmp.Width,h=bmp.Height;
       if(w<=0||h<=0||(long)w*h>6500000)return encoded;
       int n=w*h;
       int[] pixels=new int[n];
       var buf=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
       try{
          if(buf.Stride!=4*w)return encoded;
          System.Runtime.InteropServices.Marshal.Copy(buf.Scan0,pixels,0,n);
       }finally{bmp.UnlockBits(buf);}
       var ids=new Dictionary<int,int>(6144);
       var colors=new List<int>();var ix=new byte[2*n];
       for(int i=0;i<n;i++){
         int pixel=pixels[i],id;
         if(!ids.TryGetValue(pixel,out id)){
            if(colors.Count>=65536||(pixel>>24)!=-1)return encoded;
            id=colors.Count;ids.Add(pixel,id);
            colors.Add((pixel&unchecked((int)0xff00ff00))|((pixel>>16)&255)|((pixel&255)<<16));
         }
         ix[i]=(byte)id;ix[n+i]=(byte)(id>>8);
       }
       int m=colors.Count;
       byte[] raw=new byte[12+4*m+2*n];
       Buffer.BlockCopy(new int[]{w,h,m},0,raw,0,12);
       Buffer.BlockCopy(colors.ToArray(),0,raw,12,m*4);
       Buffer.BlockCopy(ix,0,raw,12+4*m,2*n);
       string alt=Deflate(raw);
       if(alt.Length<encoded.Length*.95)return "!"+alt.Substring(1);
     }
    }catch(ArgumentException){}catch(FormatException){}catch(System.Runtime.InteropServices.ExternalException){}
    return encoded;
 }
 static string CompressImage(string encoded,long quality){
   if(encoded.Length<87000)return encoded;
   try{
    byte[] bytes=Convert.FromBase64String(encoded);
    using(var input=new MemoryStream(bytes,false))using(var result=new MemoryStream())using(var im=Image.FromStream(input)){
      if(Image.IsAlphaPixelFormat(im.PixelFormat))return encoded;
      var encoder=ImageCodecInfo.GetImageEncoders().FirstOrDefault(c=>c.MimeType=="image/jpeg");if(encoder==null)return encoded;
      using(var options=new EncoderParameters(1)){
        options.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,quality);
        im.Save(result,encoder,options);
      }
      if(result.Length<.95*bytes.Length)return Convert.ToBase64String(result.ToArray());
    }
   }catch(ArgumentException){}catch(System.Runtime.InteropServices.ExternalException){}
   return encoded;
 }
 string Optimize(string page,bool keepTextures){
   var changed=new List<int>();report["optimized_textures"]=changed;
   // Never apply lossy encoding to masks, elevations, or the contours channel.
   var m=Regex.Match(page,@"""images""\s*:\s*\[");
   if(!keepTextures&&m.Success){
     int start=m.Index+m.Length,end=page.IndexOf(']',start);
     Require(end>start,"Incomplete viewer imagery");
     string[] items=page.Substring(start,end-start).Split(',');
     foreach(int i in new[]{0,1,2,3}){
       if(i>=items.Length||(i==0&&(kind!="dem"||S(goal,"detail")=="building"||Yes(r,"lossless_primary"))))continue;
       string data=items[i].Trim().Trim('"');if(!Regex.IsMatch(data,@"^[a-zA-Z0-9+/=]+$"))continue;
       string reduced=i==2?IndexedContour(data):CompressImage(data,i==0?91:i==3?94:90);
       if(reduced.Length<data.Length){items[i]="\""+reduced+"\"";changed.Add(i);}
     }
     page=page.Substring(0,start)+String.Join(",",items)+page.Substring(end);
   }
   var g=Regex.Match(page,@"""grid""\s*:\s*""([A-Za-z0-9+/=]{120,})""");
   if(g.Success){
      var gv=g.Groups[1];string cv=ElevationBlock(Convert.FromBase64String(gv.Value));
      if(cv.Length<gv.Length)page=page.Substring(0,gv.Index)+cv+page.Substring(gv.Index+gv.Length);
   }
   return page;
 }
 string Blob(string name){return Convert.ToBase64String(File.ReadAllBytes(Src(name)));}
 string Evidence(){
   var masks=new List<J>();var extra=new List<J>();
   foreach(var item in A(cfg,"water"))masks.Add(new J{{"png",Blob(S(item,"mask"))},{"z",N(item,"level_m")},{"kind",S(item,"kind")}});
   if(!Blank(S(cfg,"route_mask")))masks.Add(new J{{"png",Blob(S(cfg,"route_mask"))}});
   foreach(var check in embedded){
      string id=S(check,"id");
      extra.Add(new J{{"id",id},{"image",Blob(S(refs[id],"file"))}});
   }
   var proof=new J{{"roads",S(r,"road_evidence")},{"buildings",S(r,"building_evidence")},{"transport",S(r,"transport_evidence")}};
   var evidence=new J{{"layers",masks},{"dry",noWater},{"verified",proof},{"registration",V(r,"registration_error_px")},{"references",checks},{"base_pixels",px},{"texture_refs",extra}};
   // Keep a location identity independent of mesh resolution and JPEG optimization.
   var frame=new J();string imgKey="file:"+S(cfg,"texture");
   if(stamps.ContainsKey(imgKey))frame["image"]=stamps[imgKey];
   var extent=Numbers(V(cfg,"map_extent"));var crs=S(cfg,"map_crs").Trim().ToUpperInvariant();
   if(ValidBox(extent)&&System.Text.RegularExpressions.Regex.IsMatch(crs,@"^EPSG:[1-9]\d{2,5}$")){
     frame["crs"]=crs;frame["box"]=extent;
   }
   if(frame.Count>0)evidence["frame"]=frame;
   if(crs=="EPSG:3857"&&A(cfg,"site_index").Length>0){
     var rows=A(cfg,"site_index");
     Require(rows.Length<=256&&Json(rows).Length<62000,"Place index too large.");
     evidence["sites"]=rows;
   }
   if(crs=="EPSG:3857"&&V(cfg,"landmark_catalog")!=null){
     var survey=Map(V(cfg,"landmark_catalog"));
     Require(A(survey,"items").Length<=128&&Json(survey).Length<950000,"Reduce the map area for landmark details.");
     evidence["landmarkCatalog"]=survey;
   }
   if(features!=null)evidence["features"]=features;
   if(scene!=null){
      string v=Json(scene);string compressed=Deflate(utf8.GetBytes(v));
      if(shapeMode&&A(scene,"masses").Length>0){
        // Versioned binding excludes only building geometry. Changing any map, mask, route graph,
        // ground grid, projection, facility or validation source requires a different page.
        string binding=Json(new object[]{"footprint-live-v1",crs,extent,size,frame,px,features,proof,noWater,
          V(cfg,"site_index"),
          V(scene,"origin"),V(scene,"roads"),V(scene,"decks"),V(cfg,"water"),V(cfg,"route_mask"),V(cfg,"sources"),
          stamps.Where(z=>z.Key!="project"&&z.Key!="file:"+S(cfg,"scene_geojson")).OrderBy(z=>z.Key).ToArray()});
        using(var hash=System.Security.Cryptography.SHA256.Create()){
          evidence["bodyKey"]=BitConverter.ToString(hash.ComputeHash(utf8.GetBytes(binding))).Replace("-","");
        }
      }
      evidence["scene"]=shapeMode||compressed.Length<v.Length?compressed:v;
   }
   return Json(evidence).Replace("<","\\u003c").Replace("\u2028","\\u2028").Replace("\u2029","\\u2029");
 }
 // The online source and registered overlays already contain numeric DEM samples.
 // Only these pre-gridded inputs can opt into the small native renderer in Full.
 bool pregridded=false;
 string gridEngine="";
 void Build(string target,bool keep){
    Require(!String.IsNullOrWhiteSpace(target)&&!Directory.Exists(target)&&!File.Exists(target)&&!String.IsNullOrEmpty(Path.GetFileName(target)),"Use a new output directory");
    string exe=Path.Combine(here,"terrain.exe");Require(File.Exists(exe),"Keep terrain.exe beside the map checker");
    if(pregridded){
      string grid=Path.Combine(here,"terrain-grid.exe");
      if(File.Exists(grid)){
        Require(Hash(grid)=="05BCB575E6BD89FA09E6AF6449DABB17F43A1F8D9ACB26E6E917D26A9ABA41ED","The supplied grid renderer has changed. Verify the release package.");
        exe=grid;
      }
      gridEngine=Path.GetFileName(exe);
    }
    CheckUnchanged();
    string tmp=Path.Combine(Path.GetDirectoryName(target),".ct3-build-"+Guid.NewGuid().ToString("N"));
    // A sandboxed agent may read the project but not write outside its workspace.
    // Probe only the chosen output parent. No fallback path or permission changes.
    string parent=Path.GetDirectoryName(tmp);
    if(Directory.Exists(parent)){
      try{
        using(var probe=new FileStream(tmp+".check",FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){}
      }catch(UnauthorizedAccessException){
        throw new InvalidDataException("输出目录不可写。请在当前项目中、project.json 旁指定一个新的输出文件夹。Output is not writable. Choose a new folder within this project.");
      }catch(IOException e){
        throw new InvalidDataException("无法准备输出目录，请核对路径和可用空间。Output check failed. "+e.Message);
      }
    }
    var start=new ProcessStartInfo(exe,"build \""+project+"\" -o \""+tmp+"\""){WorkingDirectory=here,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
    using(var p=Process.Start(start)){
      var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();p.WaitForExit();
      if(p.ExitCode!=0){string text=error.Result+"\n"+output.Result;
        if(text.Contains("basic_string")&&!Directory.Exists(tmp))
          throw new InvalidDataException("未能创建输出。请先核对当前项目的可写范围，在 project.json 旁选择新目录。Check project output access. Terrain engine reported basic_string.");
        throw new InvalidDataException("Terrain engine failed. "+text.Substring(0,Math.Min(1024,text.Length)));}
    }
    var dest=Path.Combine(tmp,"index.html");const string token="/*EVIDENCE*/null";
    string original=File.ReadAllText(dest,utf8);
    Require(original.Contains("const mapEvidence="+token)&&original.Contains("scene.drape.init()"),"Keep both supplied viewer and engine in the same Skill folder");
    string page=Optimize(original,keep);string evidence=Evidence();
    page=page.Replace("const mapEvidence="+token,"const mapEvidence="+evidence);
    CheckUnchanged();
    File.WriteAllText(dest,page,utf8);
    report["html_bytes"]=new FileInfo(dest).Length;
    report["ground_rendering"]="terrain-uv-depth-v1";
    File.WriteAllText(Path.Combine(tmp,"admission.json"),Json(report),utf8);
    Directory.Move(tmp,target);
 }
}