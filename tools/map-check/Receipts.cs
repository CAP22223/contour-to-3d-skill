using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

partial class Admission {
 // Only the in-process server writes this 16-element window. The lease expires
 // with the session. Store no submitted command, file contents or URL token.
 sealed class Receipts {
    readonly Dictionary<string,string> replies=new Dictionary<string,string>();
    readonly Queue<string> recent=new Queue<string>();
    readonly FileStream log;
    public Receipts(FileStream stream){log=stream;}
    public void Track(string id){
       if(replies.ContainsKey(id))return;
       while(recent.Count>=16)replies.Remove(recent.Dequeue());
       recent.Enqueue(id);replies.Add(id,"pending|");
       Flush();
    }
    void Flush(){SendText(log,String.Join("\n",recent.Select(id=>id+"|"+replies[id]).ToArray()));}
    public bool Complete(string id,string state,string data){
       string saved;
       if(!replies.TryGetValue(id,out saved))return false;
       if(saved!="pending|")return saved==state+"|"+data;
       replies[id]=state+"|"+data;Flush();return true;
    }
    public static int Read(string file,string id){
       Require(id.Length==12&&id.All(Uri.IsHexDigit),"Invalid command ID.");
       string text=ReadText(file+".ct3receipts",100000);
       string entry=text.Split('\n').FirstOrDefault(line=>line.StartsWith(id+"|",StringComparison.Ordinal));
       Require(entry!=null,"Receipt unavailable, expired or never delivered. Inspect page state before retrying.");
       var cols=entry.Split('|');
       Require(cols.Length==3&&In(cols[1],"pending","ok","error"),"Receipt still updating. Query again.");
       Console.OutputEncoding=new UTF8Encoding(false);
       string detail=cols[2]==""?"":utf8.GetString(Convert.FromBase64String(cols[2]));
       Console.WriteLine(id+" "+cols[1]+" "+detail);
       return cols[1]=="ok"?0:cols[1]=="pending"?3:2;
    }
 }
 static bool ReadAck(StreamReader reader,int size,out string data){
    data="";
    if(size<0||size>5900)return false;
    var buf=new char[size];
    if(reader.ReadBlock(buf,0,size)!=size)return false;
    data=new string(buf);
    try{Convert.FromBase64String(data);return true;}catch(FormatException){return false;}
 }
 static bool CommitAck(Receipts receipts,FileStream notify,string sid,string suffix,StreamReader reader,int size,string feed){
    int split=suffix.IndexOf('/');
    if(split!=12)return false;
    string id=suffix.Substring(0,12),state=suffix.Substring(13),data;
    if(!In(state,"ok","error")||!ReadAck(reader,size,out data))return false;
    if(!receipts.Complete(id,state,data))return false;
    if(Pending(feed,sid).StartsWith(id+"|",StringComparison.Ordinal))SendText(notify,sid+"|"+id+"|"+state+(data.Length==0?"":"|"+data));
    return true;
 }
}