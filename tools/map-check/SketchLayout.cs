// Small, deterministic layout pass for optional scene dressing.
// All distances on this pass are expressed in percent of the board width.
// It cannot edit the traced geometry. No title, label meaning or source filename is used.
using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    string ArtKind(object[] item){
        string id=Text(item[0]);
        return kits.ContainsKey(id)?Text(ArrayOf(kits[id])[0]):"";
    }

    // A shared patch of paving is meaningful only for a compact group.
    // Wet surfaces, buildings, railway beds and explicitly marked areas take priority.
    int autoAprons;
    void MarketAprons(){
        if(!sketch||!fine||garden<18||plazas.Count!=0||quality=="快速")return;
        var stock=put.Where(z=>ArtKind(z)=="篷").Select(a=>new[]{D(a[1]),D(a[2]),D(a[3])*100/W}).ToList();
        while(stock.Count>=3&&autoAprons<4){
            var group=new List<double[]>{stock[0]};stock.RemoveAt(0);
            for(int i=0;i<group.Count;i++){
                var a=group[i];
                for(int j=stock.Count-1;j>=0;j--){
                    var b=stock[j];
                    if(Sq(a[0]-b[0])+Sq((a[1]-b[1])*H/W)>Sq((a[2]+b[2])*1.58))continue;
                    group.Add(b);stock.RemoveAt(j);
                }
            }
            if(group.Count<3)continue;
            double l=group.Min(p=>p[0]),r=group.Max(p=>p[0]),t=group.Min(p=>p[1]),b0=group.Max(p=>p[1]);
            double x=(l+r)/2,y=(t+b0)/2,unit=group.Average(p=>p[2]);
            foreach(double margin in new[]{1.14,.89,.62}){
                double rx=(r-l)/2+unit*margin,ry=(b0-t)/2+unit*margin*W/H;
                if(rx*ry>690||!trace.Free(x,y,rx,ry,false))continue;
                if(groundPaths.Concat(streets.Take(streets.Count/2)).Any(a=>Distance((double[][])a[2],x,y)<Math.Max(rx,ry*H/W)+D(a[1])*55/W))continue;
                if(paintedAreas.Any(a=>InApron((double[][])a[1],x,y,rx,ry)))continue;
                plazas.Add(new[]{R(x),R(y),R(2*rx),R(2*ry)});autoAprons++;break;
            }
        }
    }
    bool ClearForArt(double x,double y,double r){
        if(!trace.Free(x,y,r,r*W/H))return false;
        foreach(var a in avoid)if(Sq(x-a[0])+Sq((y-a[1])*H/W)<Sq(r+a[2]+.65))return false;
        foreach(var m in moves)if(Distance((double[][])m["path"],x,y)<r+Math.Max(1.8,D(m["size"])*58/W))return false;
        foreach(var m in groundPaths.Concat(streets.Take(streets.Count/2)))if(Distance((double[][])m[2],x,y)<r+D(m[1])*73/W+.42)return false;
        foreach(var a in plazas)if(Sq((x-a[0])/(a[2]*.5+r))+Sq((y-a[1])/(a[3]*.5+r*W/H))<1)return false;
        return true;
    }
    bool ArtRoom(){
        return extras.Count<garden&&put.Count<116&&forms.Count<43&&faces<33700;
    }
    bool Ornament(string type,string tint,double x,double y,double size,double angle){
        // Do not accidentally instantiate a user-defined shape that shares a builtin name.
        if(!ArtRoom()||forms.ContainsKey(type))return false;
        double rad=size*(type=="灯"?.19:type=="树"?.385:type=="林"?.55:.52);
        if(!ClearForArt(x,y,rad))return false;
        // Reuse the same projected crown across repeated instances of each species.
        if(type=="树"||type=="林")angle=tint=="青"?22:0;
        string id=Sprite(type,tint);
        if(!Add(id,x,y,size*W/100,angle,true))return false;
        extras.Add(put.Count);avoid.Add(new[]{x,y,rad});
        return true;
    }
    // Stations along the actual polyline, independent of the number or spacing of ink strokes.
    void Wayside(){
        var foot=moves.Where(m=>kits.ContainsKey(S(m,"model"))&&Text(ArrayOf(kits[S(m,"model")])[0])=="人").ToList();
        if(foot.Count==0)return;
        int quota=garden<12?2:5;
        for(int j=0;j<Math.Max(16,foot.Count*2)&&extras.Count<quota&&ArtRoom();j++){
            var m=foot[j%foot.Count];var p=(double[][])m["path"];
            var length=new double[p.Length];
            for(int k=1;k<p.Length;k++)
                length[k]=length[k-1]+Math.Sqrt(Sq(p[k][0]-p[k-1][0])+Sq((p[k][1]-p[k-1][1])*H/W));
            double d=length.Last()*(.09+.82*((.36+(j/foot.Count)*.38196601125)%1));
            int q=1;while(q<length.Length-1&&length[q]<d)q++;
            double span=length[q]-length[q-1];
            if(span<.01)continue;
            double u=(p[q][0]-p[q-1][0])/span,v=(p[q][1]-p[q-1][1])*H/W/span;
            double x=p[q-1][0]+u*(d-length[q-1]),y=p[q-1][1]+v*(d-length[q-1])*W/H;
            bool seat=extras.Count%2==0;
            double angle=Math.Atan2(v,u)*180/Math.PI;
            for(int side=0;side<2;side++){
                double offset=((side+j)%2==0?1:-1)*(seat?4.15:3.38);
                double facing=offset>0?angle:angle>0?angle-180:angle+180;
                if(Ornament(seat?"椅":"灯",seat?"棕":"蓝",x+v*offset,y-u*offset*W/H,seat?3.5:3.9,facing))break;
            }
        }
    }
    // Pairs of clustered trees frame the back and sides. Single trees fill only
    // remaining sites, using smaller silhouettes in the foreground.
    void Surroundings(){
        if(garden==0||put.Count+blocks.Count+moves.Count+trace.Water.Count+hills.Count+formsLand.Count+paintedAreas.Count==0)return;
        MarketAprons();
        foreach(var item in put){
            string kind=ArtKind(item);
            // Traced walls and polylines have precise occupancy. A circle based on
            // the full length of one rail segment would hide too much free space.
            if(kind=="轨"||kind=="屋")continue;
            avoid.Add(new[]{D(item[1]),D(item[2]),D(item[3])*53/W});
        }
        foreach(var label in labels)avoid.Add(new[]{D(label[1]),D(label[2]),1.5});
        if(sketch)foreach(var c in shapes)if(!c.used&&!c.crossed&&!autoInk)
            avoid.Add(new[]{c.X,c.Y,Extent(c)*54/W});
        Wayside();
        if(captions.Count>0&&garden>=12&&quality!="快速")PlantBorder();
        double scale=Math.Min(1,Math.Max(.4,H/W*1.34));
        if(urbanSummary!=null&&blocks.Count>=20)scale*=.51;
        int initial=extras.Count,groves=quality=="快速"||!fine?0:garden<12?3:8;
        int count=0;
        double phase=((H/W)*.17+put.Sum(a=>D(a[1])+D(a[2]))*.0031+trace.Water.Count*.073)%1;
        for(int i=1;i<=240&&ArtRoom()&&count<groves;i++){
            double x=5.5+89*((i*.61803398875+phase)%1),y=7+83*((i*.41421356237+phase*.47)%1);
            if(y>30&&x>19&&x<81||y>78)continue;
            double size=scale*(6.55+1.85*((i*.7658)%1));
            if(!Ornament("林",count%3==2?"青":"绿",x,y,size,0))continue;
            count++;
            if(count<groves&&i<96){
                double bearing=6.283*((i*.832)%1);
                for(int k=0;k<6;k++,bearing+=1.047){
                    double nx=x+1.115*size*Math.Cos(bearing),ny=y+1.115*size*Math.Sin(bearing)*W/H;
                    if(ny>77||ny>32&&nx>22&&nx<78)continue;
                    if(Ornament("林",count%4==3?"青":"绿",nx,ny,size*.89,0)){count++;break;}
                }
            }
        }
        for(int i=1;i<=330&&ArtRoom();i++){
            double x=4+92*((i*.754877666+phase*.6)%1),y=5+90*((i*.569840291+phase)%1);
            if(x>24&&x<76&&y>31&&y<73&&i<150)continue;
            double size=scale*(4.1+2.25*((i*.3951)%1))*(y>73?.82:1)*(i>210?.76:1);
            string tint=extras.Count-initial==groves+1?"金":i%4==0?"青":"绿";
            Ornament("树",tint,x,y,size,0);
        }
    }
 }
}
