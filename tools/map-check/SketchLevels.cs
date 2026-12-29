// Optional readings transcribed by the agent. Connect them to drawn bands,
// not to a guessed sea-level datum or a metres-per-pixel estimate.
using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    J levelInfo;bool[] levelInk;int levelW,levelH;
    sealed class Reading {
        public double x,y,z;public int band;public bool spot;
        public J row;
    }
    static bool LevelNumber(string s,out double n){
        return double.TryParse(s,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,out n)&&Math.Abs(n)<=100000;
    }
    // A label may lie in the margin beside a stroke. Ignore it if it is too far.
    bool TieLevel(Reading p,int[][] rays,double radius=.024){
        if(levelInk==null)return false;
        int x=(int)Math.Round(p.x*(levelW-1)*.01),y=(int)Math.Round(p.y*(levelH-1)*.01);
        if(!p.spot){
            int rad=Math.Max(3,(int)(radius*Math.Min(levelW,levelH))),d=rad*rad+1,u=-1,v=-1;
            for(int j=Math.Max(0,y-rad);j<=Math.Min(levelH-1,y+rad);j++)
            for(int i=Math.Max(0,x-rad);i<=Math.Min(levelW-1,x+rad);i++){
                if(!levelInk[j*levelW+i])continue;
                int d2=(x-i)*(x-i)+(y-j)*(y-j);
                if(d2<d){u=i;v=j;d=d2;}
            }
            if(u<0)return false;
            x=u;y=v;p.x=R(x*100.0/(levelW-1));p.y=R(y*100.0/(levelH-1));
            p.row["stroke"]=new[]{p.x,p.y};
        }
        var count=new int[rays.Length];
        CrossingsByDirection(levelInk,levelW,levelH,x,y,rays,count);
        // Labels can interrupt several successive contours in the same
        // direction. Ignore the lowest ~30% of rays. The remaining low
        // quantile still avoids rays crossing the far side of a ridge.
        int band=count[count.Length*3/10];
        if(band<1||band>12)return false;
        p.band=band+(p.spot?1:0);p.row["band"]=band;
        return true;
    }
    static bool Supports(Reading p,double step,double offset){
        double diff=(p.z-offset)/step-p.band;
        return p.spot?diff>=-.99&&diff<=.16:Math.Abs(diff)<.08;
    }
    // Require one dominant consistent group. Never infer spacing from duplicate
    // labels or from independent spot heights without contour labels.
    static Reading[] ConfirmLevels(List<Reading> points,ref double step,out double offset){
        var best=new Reading[0];offset=0;
        var slopes=new List<double>();
        if(step>0)slopes.Add(step);
        else {
            // Keep the candidate set bounded on dense sheets with many
            // different labels on the same band. Check all inputs below.
            var lines=points.Where(p=>!p.spot).GroupBy(p=>p.band)
                .SelectMany(g=>g.OrderBy(p=>p.z).Skip(Math.Max(0,(g.Count()-2)/2)).Take(2)).ToArray();
            foreach(var a in lines)foreach(var b in lines)
                if(b.band>a.band&&b.z>a.z)slopes.Add((b.z-a.z)/(b.band-a.band));
        }
        double selected=0;
        foreach(double s in slopes.Distinct()){
            foreach(var a in points.OrderBy(p=>p.spot)){
                double baseZ=a.z-a.band*s;
                var subset=points.Where(p=>Supports(p,s,baseZ)).ToArray();
                if(subset.Length<=best.Length||subset.Select(p=>p.band).Distinct().Count()<(step>0?2:3))continue;
                if(subset.Max(p=>p.z)-subset.Min(p=>p.z)<s*.5)continue;
                best=subset;selected=s;offset=baseZ;
            }
        }
        if(best.Length*2<=points.Count)return new Reading[0];
        if(selected>0)step=selected;
        return best;
    }
    void NudgeLevels(Reading[] anchors,double step,double offset){
        // Only change amplitudes, keeping the exact footprint, hill count and
        // scene protocol. Bound every adjustment in case an anchor is misplaced.
        double scale=Math.Min(W,H)*Math.Min(.042,.153/(double)reliefInfo["bandDepth"]);
        double[] init=hills.Select(t=>t[3]).ToArray();
        var basis=new double[hills.Count];
        for(int pass=0;pass<3;pass++)foreach(var a in anchors){
            double norm=.2,sum=0;
            for(int k=0;k<hills.Count;k++){
                double[] h=hills[k];
                double d=Sq(a.x-h[0])+Sq((a.y-h[1])*H/W);
                basis[k]=Sq(Math.Max(0,1-d/Sq(h[2])));
                norm+=Sq(basis[k]);sum+=basis[k]*h[3];
            }
            double change=(((a.z-offset)/step-.5)*scale-sum)*.56/norm;
            for(int k=0;k<hills.Count;k++)
                hills[k][3]=Clamp(hills[k][3]+basis[k]*change,init[k]*.76,Math.Min(W*.49,init[k]*1.24));
        }
        foreach(var h in hills)h[3]=R(h[3]);
    }
    void ReadSketchLevels(string[][] ops){
        var rows=ops.Where(a=>In(a[0],"等高距","线高","点高")).ToArray();
        if(rows.Length==0)return;
        var pts=new List<Reading>();var gaps=new List<Reading>();var log=new List<J>();
        bool badStep=false;double step=0;
        var rays=SightLines(Math.Max(levelW,levelH),32);
        foreach(var a in rows){
            bool interval=a[0]=="等高距";int i=interval?1:3;
            var item=new J{{"kind",a[0]},{"accepted",false}};log.Add(item);
            if(a.Length<=i||a.Length>i+2||a.Length==i+2&&(a[i+1].Length!=1||"mM米".IndexOf(a[i+1][0])<0)){
                item["reason"]="缺少位置或数值";if(interval)badStep=true;continue;
            }
            string token=String.Concat(a.Skip(i));double z;
            if(token.Length<2||"mM米".IndexOf(token[token.Length-1])<0||
                !LevelNumber(token.Substring(0,token.Length-1),out z)||interval&&z<=0){
                item["reason"]="核对数值和米制单位";if(interval)badStep=true;continue;
            }
            item["value_m"]=z;
            if(interval){
                if(step!=0&&step!=z)badStep=true;
                step=z;continue;
            }
            var p=new Reading{row=item,z=z,spot=a[0]=="点高"};
            if(!LevelNumber(a[1],out p.x)||!LevelNumber(a[2],out p.y)||p.x<0||p.y<0||p.x>100||p.y>100){
                item["reason"]="位置应在原稿范围内";continue;
            }
            item["xy"]=new[]{p.x,p.y};
            if(!TieLevel(p,rays)){
                if(!p.spot&&!item.ContainsKey("stroke"))gaps.Add(p);
                item["reason"]="未找到相邻有效圈层";continue;
            }
            pts.Add(p);
        }
        foreach(var p in pts)if(pts.Any(q=>q!=p&&Sq(p.x-q.x)+Sq(p.y-q.y)<.32&&p.z!=q.z))
            p.row["reason"]="相同位置标高冲突";
        var unique=pts.Where(a=>!a.row.ContainsKey("reason")).GroupBy(a=>new{a.band,a.z,a.spot}).Select(g=>g.First()).ToList();
        bool supplied=step>0;double off=0;
        var fit=badStep?new Reading[0]:ConfirmLevels(unique,ref step,out off);
        bool ok=fit.Length>0;
        foreach(var p in pts){
            if(p.row.ContainsKey("reason"))continue;
            if(ok&&Supports(p,step,off))p.row["accepted"]=true;
            else p.row["reason"]=badStep?"等高距冲突":unique.Count<2?"缺少可互证的标高":"标高与圈层未通过一致性检查";
        }
        foreach(var t in log.Where(a=>(string)a["kind"]=="等高距")){
            if(ok)t["accepted"]=true;
            else t["reason"]=badStep?"等高距冲突或无效":"间距缺少可靠定位";
        }
        if(ok)NudgeLevels(pts.Where(a=>(bool)a.row["accepted"]).GroupBy(a=>new{a.x,a.y}).Select(g=>g.First()).ToArray(),step,off);
        // A wide handwritten number can interrupt a contour. Only confirm
        // the nearest stroke using a fit already established independently.
        // Never use a recovered value to change the fit or sculpt the surface.
        if(ok&&levelInk!=null&&(string)reliefInfo["source"]=="warm"&&
            fit.Where(a=>!a.spot).Select(a=>a.band).Distinct().Count()>=3){
            foreach(var p in gaps){
                double x=p.x,y=p.y;
                if(gaps.Any(a=>a.z!=p.z&&Sq(a.x-x)+Sq(a.y-y)<.32))continue;
                if(!TieLevel(p,rays,.05)||!Supports(p,step,off))continue;
                if(pts.Any(a=>a.z!=p.z&&Sq(a.x-p.x)+Sq(a.y-p.y)<.32))continue;
                p.row.Remove("reason");p.row["recovered"]=true;p.row["accepted"]=true;
                p.row["gap_pct"]=R(100*Math.Sqrt(Sq((p.x-x)*levelW*.01)+Sq((p.y-y)*levelH*.01))/Math.Min(levelW,levelH));
                pts.Add(p);
            }
        }
        int n=pts.Count(a=>(bool)a.row["accepted"]),rejected=log.Count(a=>!(bool)a["accepted"]&&(string)a["kind"]!="等高距");
        levelInfo=new J{{"mode",ok?"relative-adjusted":"unchanged"},{"accepted",n},{"rejected",rejected},
            {"interval_m",badStep||step<=0?null:(object)step},{"intervalSource",badStep?"conflict":supplied?"read":ok?"inferred":"none"},
            {"anchors",log},{"relative",true}};
        notes.Add(ok?"已核对 "+n+" 处标高，按可靠读数约束相对起伏，未设绝对高程与水平比例。":"标高缺少可靠互证，保留原地形。");
        if(rejected>0)notes.Add("有 "+rejected+" 处标高未采用，请检查原稿。");
    }
 }
}