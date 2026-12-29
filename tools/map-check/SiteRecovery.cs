// Failed anchors are optional workbench recipes. They do not consume placed
// object ids or change the geometry, terrain or route planning of other items.
using System;
using System.Collections.Generic;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    void OfferSites(){
        foreach(var v in marks3d){
            if(v.problem==null||v.placed!=0||v.feet==null||v.name=="-"||v.name=="")continue;
            if(v.problem.Contains("上限")||v.problem.Contains("预算"))continue;
            if(v.surface=="水上"&&trace.Water.Count==0)continue;
            bool custom=forms.ContainsKey(v.type);
            string detail=fine&&!custom?DetailParts(v.type,v.tint):null;
            if(!custom&&detail==null&&In(v.type,"灯","椅","水塔"))continue;
            string parts=v.type=="门"?PortalParts(v.tint):detail??Shape(v.type,v.tint);
            double size=R(W*v.span*(v.segment&&v.type=="门"?1.25:1)/100);
            if(size<.1||size>5000)continue;
            var recipe=new J{{"kind","form"},{"size",size},{"parts",parts},{"site",v.surface=="水上"||v.floating?"water":"land"}};
            if(detail!=null)recipe["kit"]=new object[]{v.type,v.tint,null};
            viewer.offers.Add(new SiteOffer{label=Simple(v.name),recipe=recipe,yaw=R(v.angle),
                foot=v.feet,reason=v.problem,x=R((v.x+v.u)*.5),y=R((v.y+v.v)*.5)});
        }
        if(viewer.offers.Count==0)return;
        foreach(var v in marks3d)
            if(v.placed>0&&v.feet.Length>0)viewer.siteFeet[v.actual]=v.feet;
        viewer.siteBlocks=explicitSites.Select(c=>c.ring).Concat(blocks.Concat(solidPads).Select(c=>(double[][])c[2])).Distinct().ToArray();
    }
 }
 sealed class SiteOffer {
    public J recipe;
    public double[][] foot;
    public string label,reason;
    public double x,y,yaw;
 }
 sealed partial class Diagram {
    public readonly List<SiteOffer> offers=new List<SiteOffer>();
    public readonly List<J> Repairs=new List<J>();
    public double[][][] siteBlocks;
    public readonly Dictionary<string,double[][]> siteFeet=new Dictionary<string,double[][]>();
    static double[][] PackedFeet(double[][] feet){
        return feet.Select(p=>new[]{Math.Round(p[0],5),Math.Round(p[1],5)}).ToArray();
    }
    string WithSites(string template,J evidence,J models){
        var files=shapes.ToList();
        var pending=new List<J>();
        foreach(var offer in offers){
            if(files.Count>=48||placed.Count>=120)break;
            int id=files.Count+5;
            string name="补放·"+offer.label;
            if(name.Length>30)name=name.Substring(0,30);
            if(ids.ContainsKey(name))name="补放"+id+"·"+offer.label.Substring(0,Math.Min(22,offer.label.Length));
            if(ids.ContainsKey(name))continue;
            var recipe=offer.recipe;
            string key="补放"+id;
            while(ids.ContainsKey(key))key+="·";
            if(key.Length>30)continue;
            int costForm=Form(key,S(recipe,"parts"));
            if(recipe.ContainsKey("kit"))costForm=FinishCost[Text(ArrayOf(recipe["kit"])[0])];
            if(faces+costForm>36000)continue;
            ids.Add(name,id);
            recipe["name"]=name;
            string data="!"+Json(recipe);
            var settings=Style(name,D(recipe["size"]),S(recipe,"site")=="water"?"water":"fixed",offer.yaw,20,25);
            settings["label"]=offer.label;
            files.Add(new J{{"id",id},{"name",name},{"data",data},{"bytes",utf8.GetByteCount(data)},{"settings",settings}});
            var item=new J{{"id",id},{"asset",name},{"label",offer.label},{"site",recipe["site"]},
                {"feet",PackedFeet(offer.foot)}};
            int slot=labels.FindIndex(l=>S(l,"name")==offer.label&&Math.Abs(D(l["x"])*100-offer.x)<.002&&Math.Abs(D(l["y"])*100-offer.y)<.002);
            if(slot>=0&&!pending.Any(p=>p.ContainsKey("pin")&&Whole(p["pin"])==slot))item["pin"]=slot;
            pending.Add(item);
            Repairs.Add(new J{{"label",offer.label},{"reason",offer.reason},{"asset",name},{"site",recipe["site"]}});
        }
        if(pending.Count==0)return template;
        models["files"]=files;
        models["active"]=pending[0]["id"];
        // Each placed type uses one normalized stencil, independent of the
        // number, angle, position and scale of its instances.
        var occupied=siteFeet.Where(p=>ids.ContainsKey(p.Key))
            .Select(p=>new object[]{ids[p.Key],p.Key,PackedFeet(p.Value)}).ToArray();
        evidence["pendingSites"]=new J{{"items",pending},{"blocks",siteBlocks},{"decks",V(doc,"decks")},{"occupied",occupied}};
        // The stock property editor and picker validate a settings-only copy.
        // Pass the edited uid to the check without changing the reusable model settings.
        template=SiteCall(template,"t.travel.locate(n,i.u*(t.nx-1),i.v*(t.ny-1),true)","i.uid");
        template=SiteCall(template,"t.travel.locate(P,...i,true)","I?M()?.uid:null");
        return AttachEditor(template,"SiteRecovery.js");
    }
    static string SiteCall(string template,string call,string uid){
        int at=template.IndexOf(call,StringComparison.Ordinal);
        if(at<0||at!=template.LastIndexOf(call,StringComparison.Ordinal))return template;
        return template.Insert(at+call.Length-1,","+uid);
    }
 }
}
