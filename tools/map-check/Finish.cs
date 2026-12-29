// Optional miniature finish. Coordinates always come from the plan.
using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 static readonly Dictionary<string,int> FinishCost=new Dictionary<string,int>{
    {"屋",3400},{"门廊",800},{"花台",590},{"水塔",940},{"椅",156},{"灯",196},{"篷",762},{"人",386},{"树",246},{"林",620},{"轨",925}
 };
 sealed partial class QuickPlan {
    bool fine;
    readonly J kits=new J();
    readonly List<object[]> groundPaths=new List<object[]>(),solidPads=new List<object[]>();
    readonly List<double[]> plazas=new List<double[]>();
    string Kit(string kind,string tint,string fallback,object extra=null){
        string k="细"+tint+kind+(extra==null?"":(kits.Count+1).ToString());
        if(kits.ContainsKey(k))return k;
        k=Model(k,fallback);
        kits.Add(k,new object[]{kind,tint,extra});
        costs[k]=FinishCost[kind];
        return k;
    }
    string Finished(string type,string tint){
        string parts=DetailParts(type,tint);
        return parts==null?null:Kit(type,tint,parts);
    }
    string DetailParts(string type,string tint){
        switch(type){
            case "水塔":return "C灰 0 0 3 1 .8 6;C蓝 0 0 7 2 2 3;C红 0 0 9 2.2 0 1";
            case "椅":return "B木 0 0 1 6 2 1";
            case "灯":return "C深蓝 0 0 3 .25 .17 6;E金 0 0 6 1";
            case "篷":case "人":case "树":case "林":return Shape(type,tint);
        }
        return null;
    }
    int mainCount;
    void FeatureBuilding(string[] a){
        var p=Pairs(a,3);
        if(p.First().SequenceEqual(p.Last()))p=p.Take(p.Length-1).ToArray();
        var ring=p.SelectMany(q=>q.Select(coord=>(int)Math.Round(coord*655.35))).ToArray();
        Require(p.Length>=3&&p.Length<=16&&Math.Abs(Twice(ring))>300&&!Crossings(ring,ring),"Main building needs 3 to 16 distinct corners without intersections.");
        double x0=p.Min(q=>q[0]),x1=p.Max(q=>q[0]),y0=p.Min(q=>q[1]),y1=p.Max(q=>q[1]);
        double x=(x0+x1)/2,y=(y0+y1)/2,size=Math.Max(W*(x1-x0),H*(y1-y0))*.01;
        double height=Num(a,2,14,.1,250);
        Require(size>=4&&height<=size*.6,"For tall narrow landmarks use a tower. Main building eaves must be at most 60 percent of span.");
        var norm=p.Select(q=>new[]{R((q[0]-x)*W*.01/size),R((q[1]-y)*H*.01/size)}).ToArray();
        for(int i=0;i<p.Length;i++){
            var v=norm[i];var u=norm[(i+1)%p.Length];
            Require(Sq(v[0]-u[0])+Sq(v[1]-u[1])>.0001,"Merge short edges of a main building.");
            for(int j=0;j<=50;j++){
                var a0=p[i];var b=p[(i+1)%p.Length];double t=j*.02;
                Require(trace.Allowed(a0[0]+(b[0]-a0[0])*t,a0[1]+(b[1]-a0[1])*t),"Move the building off the water.");
            }
        }
        Require(trace.Allowed(x,y),"Choose a dry anchor for this building.");
        string role=ModelHint(a[1]);
        bool clock=role==""?!sketch:role=="clock";
        string roof=clock?"棕":new[]{"蓝","棕","绿","灰"}[mainCount%4];
        var key=Kit("屋",roof,"B木 0 0 1 8 7 2",new object[]{norm,R(height/size),clock});
        if(role!="")((object[])kits[key])[2]=new object[]{norm,R(height/size),clock,role};
        mainCount++;
        Add(key,x,y,size);Label(a[1],x,y);
        solidPads.Add(new object[]{height,0,p});
    }
    void Track(string[] a){
        double wide=Num(a,1,2.4,.5,10)*W*.01;
        var pts=Pairs(a,2);
        Require(pts.Length<=17,"Use at most 16 spans per railway.");
        for(int i=1;i<pts.Length;i++){
            var x=pts[i-1];var y=pts[i];double dx=(y[0]-x[0])*W*.01,dy=(y[1]-x[1])*H*.01;
            double length=Math.Sqrt(dx*dx+dy*dy);
            Require(length>=wide,"Merge short railway spans.");
            int pieces=(int)Math.Ceiling(length/(wide*18));
            for(int k=0;k<pieces;k++){
                double mid=(k+.5)/pieces;
                double ratio=wide/(length/pieces);
                string key=Kit("轨","灰","B灰 0 0 .1 8 1 .2",R(ratio));
                Add(key,x[0]+(y[0]-x[0])*mid,x[1]+(y[1]-x[1])*mid,Math.Max(wide,length/pieces),Math.Atan2(dy,dx)*180/Math.PI);
            }
        }
        groundPaths.Add(new object[]{"轨",wide,pts});
    }
    void FinishArt(J doc,bool rawImage){
        if(!fine)return;
        if(theme=="原图"&&!rawImage)doc["style"]="自然";
        doc["craft"]=kits;
        doc["beds"]=groundPaths;
        doc["plazas"]=plazas;
        // A single pedestrian route uses walking speed and an explicit playback multiplier.
        if(moves.Count==1){
            var m=moves.First();string key=S(m,"model");
            if(kits.ContainsKey(key)&&Text(ArrayOf(kits[key])[0])=="人"){
                double goal=D(m["speed"]);
                if(goal>=10){
                    int rate=new[]{2,5,10,30,100}.OrderBy(r=>Math.Abs(Math.Log(goal/r/4.6))).First();
                    m["speed"]=R(Clamp(goal/rate,3.4,5.5));doc["playRate"]=rate;
                }
            }
        }
    }
 }
 sealed partial class Diagram {
    bool fine;
    int playRate=1;
    J craft;
    void DetailSettings(){
        fine=doc.ContainsKey("craft");
        craft=Map(V(doc,"craft"));
        Require(craft.Count<=48,"Too many decorative assets.");
        playRate=Whole(Get(doc,"playRate",1,1,100));
        Require(new[]{1,2,5,10,30,100}.Contains(playRate),"Use a supported playback multiplier.");
    }
    void Dress(Bitmap bmp){
        using(var g=Graphics.FromImage(bmp)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            var rand=new Random(7181);
            float scale=(float)(tw/width);
            Func<double[],PointF> at=p=>new PointF((float)(p[0]*tw*.01),(float)(p[1]*th*.01));
            // Keep gradients in the texture, not in the live draw loop.
            if(A(doc,"water").Length==0){
                using(var dot=new SolidBrush(Color.FromArgb(52,248,236,171)))
                using(var grass=new Pen(Color.FromArgb(50,56,84,52),.9f)){
                    for(int i=0;i<tw*th/170;i++){
                        int x=rand.Next(tw),y=rand.Next(th);
                        if(IsPaved((x+.5)/tw,(y+.5)/th))continue;
                        if(i%4==0)g.FillEllipse(dot,x,y,2.3f,1.8f);
                        else g.DrawLine(grass,x,y,x+1,y-2);
                    }
                }
            }
            foreach(var item in Rows(doc,"plazas",32)){
                var a=Numbers(item);Require(a.Length==4&&a.All(f=>f>=0&&f<=100),"Invalid plaza.");
                float x=(float)(a[0]*tw*.01),y=(float)(a[1]*th*.01),rx=(float)(a[2]*tw*.005),ry=(float)(a[3]*th*.005);
                if(rx<2||ry<2)continue;
                using(var shape=new GraphicsPath()){
                    shape.AddEllipse(x-rx,y-ry,rx*2,ry*2);
                    using(var fill=new PathGradientBrush(shape)){
                        fill.CenterColor=Color.FromArgb(255,222,191,146);
                        fill.SurroundColors=new[]{Color.FromArgb(0,210,181,141)};
                        fill.Blend=new Blend{Positions=new float[]{0,.08f,.24f,.9f,1},Factors=new float[]{0,.34f,.9f,1,1}};
                        g.FillPath(fill,shape);
                    }
                }
                using(var speck=new SolidBrush(Color.FromArgb(53,138,99,65)))
                for(int n=0;n<Math.Min(4600,rx*ry/36);n++){
                    double a0=rand.NextDouble()*6.283,r=Math.Sqrt(rand.NextDouble())*.91;
                    g.FillEllipse(speck,x+(float)(rx*r*Math.Cos(a0)),y+(float)(ry*r*Math.Sin(a0)),1+rand.Next(4),2);
                }
            }
            Action<PointF[],float,Color> stroke=(p,w,t)=>{
                using(var pen=new Pen(t,Math.Max(1,w))){
                    pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;g.DrawLines(pen,p);
                }
            };
            foreach(var item in Rows(doc,"moves",12)){
                var m=Map(item);string name=S(m,"model");
                if(!craft.ContainsKey(name)||Text(ArrayOf(craft[name])[0])!="人")continue;
                var p=PathOf(m["path"],2).Select(at).ToArray();
                float w=(float)Math.Min(width*.031,Get(m,"size",6,.1,5000)*1.18)*scale;
                if(studio)Promenade(g,p,w);
                stroke(p,w*1.22f,Color.FromArgb(55,94,67,40));
                stroke(p,w*1.09f,Color.FromArgb(160,202,170,123));
                stroke(p,w,Color.FromArgb(233,237,210,165));
                stroke(p,w*.64f,Color.FromArgb(130,246,224,186));
            }
            foreach(var item in Rows(doc,"beds",16)){
                var a=ArrayOf(item);
                Require(a.Length==3&&Text(a[0])=="轨","Invalid track bed.");
                var p=PathOf(a[2],2).Select(at).ToArray();float w=(float)Bound(a[1],.1,width,"bed width")*scale;
                stroke(p,w*1.43f,Color.FromArgb(130,104,93,73));
                stroke(p,w*1.21f,Color.FromArgb(255,154,146,124));
                stroke(p,w*.98f,Color.FromArgb(255,121,115,98));
            }
        }
    }
 }
}
