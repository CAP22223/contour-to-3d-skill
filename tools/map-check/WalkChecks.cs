// Report uncertainty, never alter an approved scene or override a water/solid veto.
using System;
using System.Collections.Generic;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    void ReviewInk(string[] move,double[][] path,J review,string name){
        var gaps=trace.LastDashes==0?new List<PaperRoads.Gap>():null;
        int n=(int)Math.Round(100*corridors.Fraction(path,gaps));
        review["nearSourceEdgesPct"]=n;
        if(n<70&&gaps!=null)notes.Add(name+" 仅约 "+n+"% 的路线附近有连续双边笔迹，请对照原图复核，其余为示意。");

        // Read the original request, not the bend- or gate-adjusted command.
        // Both it and the actual polyline are in the same cropped frame.
        var source=walkOps.First(k=>k.Value==move).Key;
        var checks=new List<J>();
        int last=path.Length-1;
        for(int i=2;i<source.Length;i+=2){
            var goal=Spot(source,i);
            bool start=i==2,end=i+2==source.Length;
            int edge=start?0:last;
            double delta;
            if(start||end){
                delta=corridors.Segment(path[edge],path[edge],goal);
            }else{
                delta=Double.MaxValue;
                for(int j=1;j<=last;j++){
                    double d=corridors.Segment(path[j-1],path[j],goal);
                    if(d<delta){edge=j-1;delta=d;}
                }
            }
            // Bind only to a single gate at the requested contact, never a
            // different entrance elsewhere on the drawing.
            var gate=(start||end)?marks3d.Where(g=>g.type=="门"&&
                corridors.Segment(new[]{g.x,g.y},g.segment?new[]{g.u,g.v}:new[]{g.x,g.y},goal)<=1.5).Take(2).ToArray():null;
            bool missing=gate!=null&&gate.Length==1&&gate[0].problem!=null;
            if(!missing&&delta<3)continue;
            string label=start?"起点":end?"终点":"第 "+(i/2-1)+" 个途经点";
            string message=label+(missing?"的门未放置，"+gate[0].problem:"与给定位置有偏移");
            checks.Add(new J{{"kind",missing?"gate":"offset"},{"message",message},{"goal",goal},
                {"lo",edge},{"hi",start||end?edge:edge+1},{"offsetPctShortSide",R(delta)}});
            if(missing)checks.Last()["gateName"]=gate[0].name;
        }
        if(gaps!=null)foreach(var g in gaps.OrderByDescending(v=>v.end-v.start).Take(3).OrderBy(v=>v.start)){
            int x=(int)Math.Floor(g.start),y=Math.Min(100,(int)Math.Ceiling(g.end));
            checks.Add(new J{{"kind","edge"},{"lo",R(g.lo)},{"hi",R(g.hi)},{"fromPct",x},{"toPct",y},
                {"message","全程 "+x+"%–"+y+"% 路缘不清"}});
        }
        if(checks.Count==0)return;
        review["checks"]=checks;
        notes.Add(name+" · "+S(checks[0],"message")+"。到「编辑节点」对照原图，局部改线。");
    }
 }
 sealed partial class Diagram {
    // Keep review data independent of the editable motion schema. The viewer
    // already preserves ct3Evidence and terrainCode during offline Save As.
    string WithWalkHints(string template,J evidence,List<J> reviews){
        if(reviews==null||!reviews.Any(v=>v.ContainsKey("checks")))return template;
        Require(reviews.Count==trips.Count,"Route review count mismatch.");
        var hints=new List<J>();
        for(int i=0;i<trips.Count;i++){
            if(!reviews[i].ContainsKey("checks"))continue;
            var pts=((double[][][])trips[i]["legs"])[0];
            hints.Add(new J{{"name",trips[i]["name"]},{"path",pts.Select(p=>new[]{Math.Round(p[0],3),Math.Round(p[1],3)})},
                {"checks",reviews[i]["checks"]}});
        }
        evidence["walkHints"]=hints;
        return AttachEditor(template,"WalkHints.js");
    }
    static string AttachEditor(string template,string module){
        const string slot="<script id=\"terrainCode\">";
        // There is a second, quoted copy of the opening tag inside Save As.
        int at=template.IndexOf(slot,StringComparison.Ordinal);
        Require(at>=0,"Missing offline editor entry.");
        using(var stream=typeof(Diagram).Assembly.GetManifestResourceStream(module))
        using(var reader=new System.IO.StreamReader(stream,utf8))
            return template.Insert(at+slot.Length,reader.ReadToEnd()+"\n");
    }
 }
}
