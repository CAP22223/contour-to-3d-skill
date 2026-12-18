using System;
using System.IO;
using System.Text.RegularExpressions;

partial class Admission {
 // Format-independent manifest. Script bodies are never evaluated by the controller.
 static class ViewerProtocol {
    const string DataId="ct3Evidence";
    const string Legacy="const mapEvidence=";
    static readonly Regex Banner=new Regex(@"<meta\s+name\s*=\s*[""']ct3-bridge[""']\s+content\s*=\s*[""']([^""']+)[""']\s*/?>",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex EvidenceTag=new Regex(@"<script\s+(?:type\s*=\s*[""']application/json[""']\s+)?id\s*=\s*[""']ct3Evidence[""'](?:\s+type\s*=\s*[""']application/json[""'])?\s*>",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    public static bool Current(string html){
       Match m=Banner.Match(html,0,Math.Min(4096,html.Length));
       if(!m.Success)return false;
       Require(m.Groups[1].Value=="1 live regions layers","Unsupported CT3 viewer protocol. Use the corresponding Skill.");
       return true;
    }
    public static bool Accept(string html) {
       if(Current(html)){
          Require(EvidenceTag.IsMatch(html)&&html.Contains("id=\"terrainCode\"")&&html.Contains("id=\"shapeDlg\""),"Incomplete 2.1 page.");
          return true;
       }
       // 2.0 pages have no manifest. Token-level fallback accepts whitespace.
       Require(html.Contains("id=\"shapeDlg\"")&&html.Contains("id=\"terrainCode\"")&&
           Regex.IsMatch(html,@"\bfunction\s+buildForm\s*\(")&&Regex.IsMatch(html,@"\bfunction\s+quickMesh\s*\("),
           "Use an exported 2.0 or 2.1 map.");
       return false;
    }
    static int DataStart(string html,out int end){
       Match tag=EvidenceTag.Match(html);
       Require(tag.Success,"Missing CT3 map data.");
       int start=tag.Index+tag.Length;
       end=html.IndexOf("</script>",start,StringComparison.OrdinalIgnoreCase);
       Require(end>=start&&end-start<=72*1024*1024,"Invalid CT3 map data.");
       return start;
    }
    public static string Inject(string html,string data){
       Require(Current(html),"Use the matching 2.1 viewer and renderer.");
       int end,start=DataStart(html,out end);
       Require(html.Substring(start,end-start).Trim()=="null","Evidence slot already occupied.");
       return html.Substring(0,start)+data+html.Substring(end);
    }
    public static string Data(string html){
       int start,end;
       if(Current(html))start=DataStart(html,out end);
       else {
          Require(html.Contains("function setupRegion(")&&html.Contains("function makeSiteMesh("),"Re-export this map with region support.");
          start=html.IndexOf(Legacy,StringComparison.Ordinal);
          Require(start>=0,"No geographic metadata.");
          start+=Legacy.Length;
          end=html.IndexOf(";\n",start,StringComparison.Ordinal);
          int cr=html.IndexOf(";\r\n",start,StringComparison.Ordinal);
          if(end<0||(cr>=0&&cr<end))end=cr;
          Require(end>start&&end-start<=72*1024*1024,"Missing valid map evidence.");
       }
       return html.Substring(start,end-start);
    }
 }
}