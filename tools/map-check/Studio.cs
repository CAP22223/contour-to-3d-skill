// Design cues are optional and never used to infer footprints, land cover or a route.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    readonly Dictionary<string,string> motifs=new Dictionary<string,string>();
    bool NoGarden;
    static bool InApron(double[][] p,double x,double y,double rx,double ry){
        // Closed ring vs. rectangle, including total containment and boundary contact.
        bool inside=false;
        for(int i=0,j=p.Length-1;i<p.Length;j=i++){
            var a=p[j];var b=p[i];
            double u=a[0]-x,v=a[1]-y,s=b[0]-x,t=b[1]-y;
            if((v>0)!=(t>0)&&u-v*(s-u)/(t-v)>0)inside=!inside;
            if(Math.Min(u,s)>rx||Math.Max(u,s)<-rx||Math.Min(v,t)>ry||Math.Max(v,t)<-ry)continue;
            if(Math.Abs(u*t-v*s)<=rx*Math.Abs(t-v)+ry*Math.Abs(s-u)+1e-9)return true;
        }
        return inside;
    }
    string ModelHint(string name){
        string t;
        if(motifs.TryGetValue(name,out t))return t;
        if(name=="-"||!sketch)return "";
        return AutoMassing(name);
    }
    internal static string AutoMassing(string name){
        // Restrict the optional suggestion to an unambiguous, complete facility suffix.
        if(new[]{"科学馆","科技馆","天文馆","天象馆","天文台","空间馆","科学中心"}.Any(v=>name.EndsWith(v,StringComparison.Ordinal)))return "dome";
        if(new[]{"海洋馆","水族馆","水族宫","水世界馆","极地馆","海洋博物馆"}.Any(v=>name.EndsWith(v,StringComparison.Ordinal)))return "wave";
        if(new[]{"火车站","车站","站房","钟楼"}.Any(v=>name.EndsWith(v,StringComparison.Ordinal)))return "clock";
        return "";
    }
    // Resolve style only after a single accepted building owns the label.
    void ApplyHint(int owner,string name){
        if(owner<1||owner>put.Count)return;
        string role=ModelHint(name);if(role=="")return;
        var kit=(object[])kits[Text(put[owner-1][0])];
        if(role=="clock")kit[1]="棕";
        var p=(object[])kit[2];
        kit[2]=new object[]{p[0],p[1],role=="clock",role};
    }
    // A drawn entrance and a nearby route end are both required. Never extend a route.
    void PlantBorder(){
        if(NoGarden||!fine||moves.Count>5||extras.Count>=garden)return;
        int raised=0;
        foreach(var m in moves){
            string model=S(m,"model");if(!kits.ContainsKey(model)||Text(ArrayOf(kits[model])[0])!="人")continue;
            var p=(double[][])m["path"];
            double[] d=new double[p.Length];for(int i=1;i<p.Length;i++)d[i]=d[i-1]+Math.Sqrt(Sq(p[i][0]-p[i-1][0])+Sq((p[i][1]-p[i-1][1])*H/W));
            if(d.Last()<15)continue;
            int quota=Math.Min(6,(int)(d.Last()*.13));
            double radius=D(m["size"])*50/W;
            for(int n=0;n<quota&&ArtRoom()&&faces<31800&&raised<7;n++){
                double step=(n+.77)*d.Last()/(quota+.65);
                int k=1;while(k<d.Length-1&&d[k]<step)k++;
                double side=d[k]-d[k-1];
                if(side<=.01)continue;
                double dx=(p[k][0]-p[k-1][0])/side,dy=(p[k][1]-p[k-1][1])*H/W/side;
                double x=p[k-1][0]+(step-d[k-1])*dx,y=p[k-1][1]+(step-d[k-1])*dy*W/H;
                for(int j=0;j<2;j++){
                  double shift=(radius+2.38)*((j+n)%2==0?1:-1);
                  double a=x+dy*shift,b=y-dx*shift*W/H;
                  if(!ClearForArt(a,b,1.45))continue;
                  string key=Kit("花台",n%3==1?"金":"红","B木 0 0 1 8 3 2");
                  if(Add(key,a,b,W*.036,Math.Atan2(dy,dx)*180/Math.PI,true)){
                    extras.Add(put.Count);avoid.Add(new[]{a,b,1.79});raised++;break;
                  }
                }
            }
        }
    }
    void EntryArch(){
        if(!sketch||!fine||NoGarden||quality=="快速"||moves.Count==0||captions.Count==0||forms.Count>=43||put.Count>=110||faces>31700)return;
        foreach(var q in labels){
            string name=Text(q[0]);
            if(!In(name,"南门","北门","东门","西门","正门","校门","园区入口","主入口","大门","入口")||labelOwners.ContainsKey(name))continue;
            double x=D(q[1]),y=D(q[2]);
            if(put.Any(o=>Sq(x-D(o[1]))+Sq((y-D(o[2]))*H/W)<Sq(5+D(o[3])*48/W)))continue;
            double best=Sq(5.9),angle=0,span=0;
            foreach(var m in moves){
                string model=S(m,"model");
                if(!kits.ContainsKey(model)||Text(ArrayOf(kits[model])[0])!="人")continue;
                var path=(double[][])m["path"];
                if(path.Length<2)continue;
                foreach(int i in new[]{0,path.Length-1}){
                    double u=path[i][0]-x,v=(path[i][1]-y)*H/W,d=u*u+v*v;
                    if(d>best)continue;
                    if(d<1){
                        int j=i==0?1:i-1;
                        u=path[j][0]-path[i][0];v=(path[j][1]-path[i][1])*H/W;
                    }
                    if(u*u+v*v<.0001)continue;
                    best=d;angle=Math.Atan2(v,u)*180/Math.PI+90;
                    if(angle>180)angle-=360;
                    span=Math.Min(10,Math.Max(7.2,D(m["size"])*410/W));
                }
            }
            if(span==0||!trace.Free(x,y,span*.51,span*.51*W/H,false)||!trace.Allowed(x,y))continue;
            bool clear=true;
            foreach(var o in blocks.Concat(solidPads))if(InApron((double[][])o[2],x,y,span*.51,span*.51*W/H))clear=false;
            foreach(var o in paintedAreas)if(InApron((double[][])o[1],x,y,span*.51,span*.51*W/H))clear=false;
            if(!clear)continue;
            string arch=Kit("门廊","蓝","MB灰 3.7 0 2 1 1 4;B深蓝 0 0 4.3 10 1.3 .65");
            if(Add(arch,x,y,span*W*.01,angle,true)){
                labelOwners[name]=put.Count;extras.Add(put.Count);
                notes.Add("在手绘入口点放置示意门廊，可隐藏配景。");
            }
            break;
        }
    }
    int InkRole(Contour c){
        int value=0;
        foreach(var q in captions){
            if(q[0]=="楼名"){
                if(c.Encloses(X(q,2),X(q,3)))return 2;
            }else if(c.X>=X(q,2)&&c.X<=X(q,4)&&c.Y>=X(q,3)&&c.Y<=X(q,5))value=1;
        }
        return value;
    }
 }
 sealed partial class Diagram {
    bool studio,planting;
    void DescribeTypes(J s){
        if(!studio||shells.Count==0)return;
        var caps=new Dictionary<int,string>();
        var explicitTints=V(doc,"studioTypes") as J;
        foreach(object[] cmd in Rows(doc,"labels",32).Select(v=>ArrayOf(v))){
            if(cmd.Length!=3)continue;
            string name=Text(cmd[0]),style=explicitTints!=null&&explicitTints.ContainsKey(name)?Text(explicitTints[name]):QuickPlan.AutoMassing(name);
            if(style!="dome"&&style!="wave"||caps.Count>=5)continue;
            int x=Pixel(D(cmd[1]),65536),y=Pixel(D(cmd[2]),65536),target=-1;
            for(int i=0;i<shells.Count;i++){
                if(!ContainsXY(shells[i],x,y))continue;
                if(target>=0){target=-1;break;}
                target=i;
            }
            if(target>=0&&shells[target].Length<=32&&ArrayOf(masses[target][4]).Length==0)caps[target]=style;
        }
        if(caps.Count>0)s["caps"]=caps.Select(t=>new object[]{t.Key,t.Value}).ToArray();
    }
    void StudioSettings(){
        bool auto=object.Equals(V(doc,"classroom"),true)&&A(doc,"blocks").Length>=1;
        studio=paper&&painted&&(doc.ContainsKey("studio")?object.Equals(doc["studio"],true):auto);
        planting=studio&&(!doc.ContainsKey("planting")||object.Equals(doc["planting"],true));
    }
 }
}
