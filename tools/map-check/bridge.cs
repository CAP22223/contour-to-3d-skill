using System;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Threading;

partial class Admission{
 // Each process creates only its own short-lived file. Never overwrite an existing file.
 static FileStream Lease(string path){
   return new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read|FileShare.Delete,4096,FileOptions.DeleteOnClose);
 }
 static void SendText(FileStream f,string s){
   byte[] bytes=utf8.GetBytes(s);
   f.Position=0;f.Write(bytes,0,bytes.Length);f.SetLength(bytes.Length);f.Flush();
 }
 static string ReadText(string path,int limit=6400){
   try{
    if(!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return "";
    using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
     if(f.Length<1||f.Length>limit)return "";
     byte[] b=new byte[(int)f.Length];return f.Read(b,0,b.Length)==b.Length?utf8.GetString(b):"";
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
   return "";
 }
 static string Pending(string feed,string key){
    string msg=ReadText(feed,7020000);
    if(!msg.StartsWith(key+"|",StringComparison.Ordinal))return "";
    msg=msg.Substring(key.Length+1);var parts=msg.Split('|');
    if(parts.Length==4&&parts[1]=="survey"&&parts[0].Length==12&&parts[0].All(Uri.IsHexDigit)&&parts[2].Length<=12&&parts[2].All(Char.IsDigit)&&parts[3].StartsWith("~")&&parts[3].Length<1800000&&!parts[3].Any(Char.IsControl))return msg;
    if(parts.Length==4&&parts[1]=="buildings"&&parts[0].Length==12&&parts[0].All(Uri.IsHexDigit)&&parts[2].Length==64&&parts[2].All(Uri.IsHexDigit)&&parts[3].StartsWith("~")&&!parts[3].Any(Char.IsControl))return msg;
    if(parts.Length==8&&parts[1]=="anchor"&&parts[0].Length==12&&parts[0].All(Uri.IsHexDigit)
         &&parts.Take(7).All(q=>q.Length<=4096&&!q.Any(Char.IsControl))&&parts[7].StartsWith("~")&&!parts[7].Any(Char.IsControl))return msg;
    if(parts.Length<2||parts.Length>8||parts[0].Length!=12||!In(parts[1],"make","remake","undo","move","tint","edit","tool")||parts.Any(k=>k.Length>4096||k.Any(char.IsControl)))return "";
    return msg;
 }
 static void Reply(Stream output,byte[] bytes,string type,bool ok){
   byte[] head=Encoding.ASCII.GetBytes("HTTP/1.1 "+(ok?"200 OK":"404 Not Found")+"\r\nContent-Type: "+type+"; charset=utf-8\r\nContent-Length: "+bytes.Length+"\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n");
   output.Write(head,0,head.Length);output.Write(bytes,0,bytes.Length);
 }
 static bool Draft(string dest,StreamReader reader,int count){
   if(count<1||count>25165824)return false;
   var buf=new char[count];
   if(reader.ReadBlock(buf,0,count)!=count)return false;
   string s=new string(buf);
   if(s=="-"){if(File.Exists(dest))File.Delete(dest);return true;}
   if(!s.StartsWith("{\"key\":\"ct3:v2:",StringComparison.Ordinal)||!s.EndsWith("}"))return false;
   var tmp=dest+"."+Guid.NewGuid().ToString("N");
   Directory.CreateDirectory(Path.GetDirectoryName(dest));
   try{
     using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
       var v=Encoding.ASCII.GetBytes(s);f.Write(v,0,v.Length);f.Flush(true);
     }
     if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
     return true;
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }

 static string ExtractLayer(string file,bool payload){
   var f=new FileInfo(Path.GetFullPath(file));
   Require(f.Exists&&f.Extension.Equals(".html",StringComparison.OrdinalIgnoreCase)&&f.Length<=134217728&&(f.Attributes&FileAttributes.ReparsePoint)==0,"Select a local map from this edition.");
   string s=File.ReadAllText(f.FullName,Encoding.UTF8);
   int start=s.IndexOf("const mapEvidence={",StringComparison.Ordinal);
   string prefix="\"bodyKey\":\"";
   int at=start<0?-1:s.IndexOf(prefix,start,StringComparison.Ordinal);
   Require(at>=0&&s.Length-at>prefix.Length+76,"Live building updates require a verified map built in footprint mode with this edition.");
   at+=prefix.Length;
   string key=s.Substring(at,64);
   const string gap="\",\"scene\":\"";
   Require(key.All(Uri.IsHexDigit)&&s.IndexOf(gap,at+64,StringComparison.Ordinal)==at+64,"Invalid building-layer header.");
   if(!payload)return key;
   int input=at+64+gap.Length,end=s.IndexOf('"',input);
   Require(end>input&&end-input<4193600,"Split this district or rebuild the map. Live layer limit: 4 MiB.");
   string data=s.Substring(input,end-input);
   Require(System.Text.RegularExpressions.Regex.IsMatch(data,@"^~[0-9]{1,8}\.[A-Za-z0-9+/]+={0,2}\z"),"Malformed scene block.");
   return key+"|"+data;
 }
 static string SendAndWait(string feed,string session,string key,string id,string command,int timeout){
    using(var send=Lease(feed)){
     SendText(send,key+"|"+id+"|"+command);
     var watch=Stopwatch.StartNew();
     while(watch.ElapsedMilliseconds<(timeout)){
      Thread.Sleep(50);
      string answer=ReadText(session);
      if(answer.StartsWith(key+"|"+id+"|",StringComparison.Ordinal)){
       var z=answer.Split('|');
       string detail=z.Length>3?utf8.GetString(Convert.FromBase64String(z[3])):"";
       if(z[2]=="ok")return detail;
       if(z[2]=="error"){Console.OutputEncoding=new UTF8Encoding(false);throw new ArgumentException("Rejected: "+(detail.Length>0?detail:"Check placement, name or cancellation."));}
      }
     }
     throw new ArgumentException("Unconfirmed. Check the open workspace before retrying.");
    }
 }
 static int Studio(string[] a){
   if(a[0]=="-Refine")return RegionData.Offline(a);
   Require(a.Length>=2,"Specify the HTML generated by the Quick Build Skill.");
   var file=Path.GetFullPath(a[1]);string session=file+".ct3session",feed=file+".ct3cmd";
   Require(Path.GetExtension(file).Equals(".html",StringComparison.OrdinalIgnoreCase)&&File.Exists(file),"Select a local .html map.");
   if(a[0].Equals("-Put",StringComparison.OrdinalIgnoreCase)){
    if(a.Length>=3&&a[2]=="kit")a=Construction.Expand(a);
    Require(a.Length>=3&&a.Length<=9,"Use -Put map.html anchor 'model.glb' 'landmark' 'auto' 'sourceURL' 'geojson:file.geojson', kit '@point' 'name' 4 'parts', or tool status.");
    Require(In(a[2],"make","remake","undo","move","tint","edit","tool","buildings","anchor","fetch"),"Bad operation.");
    foreach(var k in a.Skip(2))Require(k.Length<=1750&&!k.Any(c=>char.IsControl(c)||c=='|'),"Bad argument.");
    if((a[2]=="anchor"&&a.Length==8||a[2]=="tool"&&a.Length>=5&&In(a[3],"align","locate"))&&a.Last().StartsWith("geojson:",StringComparison.Ordinal)){
      a[a.Length-1]=ReadBoundary(a.Last().Substring(8));
    }
    Require(utf8.GetByteCount(String.Join("|",a.Skip(2).ToArray()))<=6300,"Command too long. Split the path and send tool append.");
    string key=ReadText(session).Split('|')[0];
    Require(key.Length==32&&key.All(Uri.IsHexDigit),"No live workspace. Open the selected page with -Live first.");
    string id=Guid.NewGuid().ToString("N").Substring(0,12);
    string command=String.Join("|",a.Skip(2).ToArray());
    if(a[2]=="anchor")command=AnchorMessage(a);
    if(a[2]=="buildings"){
      Require(a.Length==4,"Use -Put live.html buildings reviewed-new-map.html.");
      string layer=ExtractLayer(a[3],true);
      Require(layer.StartsWith(ExtractLayer(file,false)+"|",StringComparison.Ordinal),"Different map, evidence, roads or grid. Keep the live map unchanged.");
      command="buildings|"+layer;
    }
    if(a[2]=="fetch"){
      Require(a.Length==4||a.Length==5,"Use -Put scene.html fetch revision [node|system] after confirming online use.");
      string scope=SendAndWait(feed,session,key,Guid.NewGuid().ToString("N").Substring(0,12),"tool|scope",5100);
      command=RegionData.Download(file,scope,a[3],a.Length==5?a[4]:"system");
    }
    string detail=SendAndWait(feed,session,key,id,command,(a[2]=="anchor"||a[2]=="fetch")?9500:5100);
    Console.OutputEncoding=new UTF8Encoding(false);
    Console.WriteLine("Applied: "+a[2]+". "+(a[2]=="anchor"?"Original page updated. Stop here unless the user asked for export. ":"")+(detail.Length>0?detail:"The browser confirmed this operation."));return 0;
   }
   Require(new FileInfo(file).Length<=134217728,"The current live-session page limit is 128 MiB.");
   var html=File.ReadAllText(file,Encoding.UTF8);
   Require(html.Contains("function buildForm("),"Use the Open Studio version of the exported map.");
   Require(html.Contains("id=\"shapeDlg\"")&&html.Contains("function quickMesh(")&&html.Contains("id=\"terrainCode\""),"Use an HTML exported by the Quick Build preview.");
   using(var notify=Lease(session)){
   string sid=Guid.NewGuid().ToString("N");SendText(notify,sid);
   var listener=new TcpListener(IPAddress.Loopback,0);listener.Start(4);
   try{
    var address="127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port;
    string path="/"+Guid.NewGuid().ToString("N")+"/",url="http://"+address+path;
    var page=new UTF8Encoding(false).GetBytes(html);
    string draftId;
    using(var hash=System.Security.Cryptography.SHA256.Create()){
     draftId=BitConverter.ToString(hash.ComputeHash(utf8.GetBytes(file+"\n"+Hash(file)))).Replace("-","");
    }
    var draftFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ContourTo3D","Drafts",draftId+".json");
    Console.WriteLine(url);Console.Out.Flush();
    if(a.Length==3&&a[2]=="-Open")Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
    var last=DateTime.UtcNow;
    while((DateTime.UtcNow-last).TotalMinutes<10){
     if(!listener.Pending()){System.Threading.Thread.Sleep(35);continue;}
     using(var c=listener.AcceptTcpClient()){
      c.ReceiveTimeout=1800;c.SendTimeout=4200;
      try{
       var io=c.GetStream();var rd=new StreamReader(io,Encoding.ASCII,false,1024,true);
       var head=(rd.ReadLine()??"").Split(' ');string line;bool host=false,own=false;int size=0;
       for(int n=0;n<48&&!String.IsNullOrEmpty(line=rd.ReadLine());n++){
        if(line.Equals("Host: "+address,StringComparison.OrdinalIgnoreCase))host=true;
        if(line.Equals("Origin: http://"+address,StringComparison.OrdinalIgnoreCase))own=true;
        if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase))int.TryParse(line.Substring(15).Trim(),out size);
       }

       string req=host&&head.Length==3&&head[1].StartsWith(path,StringComparison.Ordinal)?head[1]:"";
       if(req==path&&head[0]=="GET"){last=DateTime.UtcNow;Reply(io,page,"text/html",true);}
       else if(req==path+"draft"&&head[0]=="GET"){
         var f=new FileInfo(draftFile);
         Reply(io,f.Exists&&f.Length<=25165824?File.ReadAllBytes(draftFile):new byte[0],"text/plain",true);
       }else if(req==path+"draft"&&head[0]=="POST"&&own){
         bool ok=Draft(draftFile,rd,size);Reply(io,new byte[0],"text/plain",ok);
       }else if(req==path+"changes"&&head[0]=="GET"){
         last=DateTime.UtcNow;string msg=Pending(feed,sid);
         Reply(io,utf8.GetBytes(msg),"text/plain",true);
       }else if(req!=""&&head[0]=="POST"){
         bool ok=false;string msg=Pending(feed,sid);
         if(msg.Length>12){
           string id=msg.Substring(0,12),target=path+id+"/";
           if(own&&(req==target+"ok"||req==target+"error")&&size>=0&&size<=5900){
            string data="";
            if(size>0){
             var buf=new char[size];if(rd.ReadBlock(buf,0,size)!=size)continue;
             data=new string(buf);
             try{Convert.FromBase64String(data);}catch(FormatException){continue;}
            }
            SendText(notify,sid+"|"+id+"|"+req.Substring(target.Length)+(data==""?"":"|"+data));ok=true;
           }
         }
         Reply(io,new byte[0],"text/plain",ok);
       }else Reply(io,new byte[0],"text/plain",false);
      }catch(IOException){}catch(SocketException){}catch(UnauthorizedAccessException){}
     }
    }
   }finally{listener.Stop();}
   }
   return 0;
 }
}