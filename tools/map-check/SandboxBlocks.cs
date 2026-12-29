// Concept parcels use the same compact rings and native renderer as the map layer.
// No EPSG, geolocation or source status is inferred from a drawing.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Globalization;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 sealed partial class QuickPlan {
    readonly List<object[]> blocks=new List<object[]>();
    readonly List<object[]> formsLand=new List<object[]>();
    readonly List<string[]> roofColors=new List<string[]>();
    readonly List<object[]> parcels=new List<object[]>();
    bool bulkBuildings;
    // A section is a column of reusable solids. A gap lifts the next course.
    void Stack(string[] a){
        Require(a.Length>=6&&(a.Length-2)%4==0&&a.Length<=98,"叠 name (块灰 width depth height | 柱金 radius topRadius height | 球蓝 width depth height | 空 0 0 height) ...");
        var parts=new List<string>();double baseZ=0;
        Func<double,string> f=x=>R(x).ToString(CultureInfo.InvariantCulture);
        for(int i=2;i<a.Length;i+=4){
            string op=a[i].Substring(0,1),tint=a[i].Substring(1);
            double w=Num(a,i+1,1,0,500),d=Num(a,i+2,1,0,500),h=Num(a,i+3,1,.01,500);
            if(op!="空"){
                Require(palette.Contains(tint)&&In(op,"块","柱","球"),"Invalid stacked solid or color.");
                string k=op=="块"?"B":op=="柱"?"C":"E";double m=k=="E"?.5:1;
                parts.Add(k+tint+" 0 0 "+f(baseZ+h*.5)+" "+f(w*m)+" "+f(d*m)+" "+f(h*m));
            }
            baseZ+=h;
        }
        var id=Simple(a[1]);Require(!forms.ContainsKey(id),"Duplicate component.");Model(id,string.Join(";",parts));
    }
    void Along(string[] a){
        Require(a.Length>=9,"沿 shape name size spacing X Y X Y ...");
        double size=Num(a,3,3,.2,60),gap=Num(a,4,4,.1,100);
        var path=Pairs(a,5);
        string key=Sprite(a[1],In(a[1],"树","林")?"绿":"深蓝");
        double carry=0;
        Label(a[2],path[0][0],path[0][1]);
        for(int i=1;i<path.Length;i++){
            var p=path[i-1];double dx=path[i][0]-p[0],dy=(path[i][1]-p[1])*H/W,len=Math.Sqrt(dx*dx+dy*dy);
            if(len<.001)continue;
            for(;carry<len;carry+=gap){
                if(put.Count>=120||faces+costs[key]>36000){notes.Add("Line shortened at model limit.");return;}
                Add(key,p[0]+dx*carry/len,p[1]+dy*carry/len*W/H,size*W/100,-Math.Atan2(dy,dx)*180/Math.PI,true);
            }
            carry-=len;
        }
    }
    string land="",theme="";
    static double[][] Pairs(string[] a,int i){
        Require(a.Length>=i+4&&(a.Length-i)%2==0,"Use pairs of XY coordinates.");
        var pts=new List<double[]>();
        for(;i<a.Length;i+=2)pts.Add(new[]{X(a,i),X(a,i+1)});
        return pts.ToArray();
    }
    bool sourceOnly;
    void ReadDesign(string[][] ops,bool image){
        sourceOnly=image&&!ops.Any(a=>a.Length==2&&a[0]=="排布"&&a[1]=="允许");
        int buildings=0;
        foreach(var a in ops){
            switch(a[0]){
                case "地形":case "地貌":land=a[1];break;
                case "风格":theme=a[1];break;
                case "台地":formsLand.Add(new object[]{a[0],Num(a,3,12,1,90),Num(a,4,10,0,100),new[]{new[]{X(a,1),X(a,2)}}});break;
                case "山脊":case "河谷":formsLand.Add(new object[]{a[0],Num(a,1,8,1,90),Num(a,2,14,0,100),Pairs(a,3)});break;
                case "街区":{
                    if(sourceOnly){notes.Add("District skipped. Use source outlines or opt into fictional layout.");break;}
                    double x=X(a,2),y=X(a,3),w=Num(a,4,25,1,100),h=Num(a,5,25,1,100);
                    int c=Count(a,6,6,100),r=Count(a,7,5,100);
                    Label(a[1],x,y);
                    District(x,y,c,r,w/c,h/r*H/W,Math.Min(w/c,h/r*H/W)*.8,Num(a,8,0,0,250),"");
                    break;
                }
                case "轮廓":{
                    var outer=Pairs(a,3);Require(outer.Length>=3,"Outline needs 3 or more vertices.");
                    Label(a[1],outer.Average(p=>p[0]),outer.Average(p=>p[1]));
                    blocks.Add(new object[]{Num(a,2,9,.1,500),0,outer});break;
                }
                case "房色":roofColors.Add(a);break;
                case "楼":{
                    var row=palette.Contains(a.Last().TrimEnd('色'))?a.Take(a.Length-1).ToArray():a;
                    buildings+=Count(row,5,1,100)*Count(row,6,1,100);break;
                }
            }
        }
        bulkBuildings=buildings>=20;
        Require(roofColors.Count<=3,"Use at most three source swatches.");
    }
    void District(double x,double y,int c,int r,double sx,double sy,double size,double high,string color){
        Require(parcels.Count+c*r<=40000,"Reduce the district density.");
        double u=Math.Min(sx*.77,size),v=Math.Min(sy*.78,size*.85);
        for(int j=0;j<r;j++)for(int i=0;i<c;i++){
            int k=((i+3)*137+(j+1)*91+(i+11)*(j+5)*223)%103;
            double cx=x+(i-(c-1)*.5)*sx,cy=y+(j-(r-1)*.5)*sy*W/H;
            double w=u*(.79+.21*k/102),h=v*(.85+.15*((k+19)%31)/30)*W/H;
            double z=high>0?high:Clamp(Math.Min(w,h*H/W)*W*.006*(.68+k/125.0),1.8,45);
            int tint=color=="棕"||color=="红"?3:color=="蓝"||color=="深蓝"?1:k%4;
            parcels.Add(new object[]{cx,cy,w,h,R(z),tint});
        }
    }
    void FinishDistricts(string img){
        if(roofColors.Count>0){
            Require(img!=null,"Supply a plan with a solid roof swatch.");
            int budget=65536-blocks.Sum(row=>row.Skip(2).Cast<double[][]>().Sum(r=>r.Length));
            using(var src=Image.FromFile(img))foreach(var a in roofColors){
                int count=blocks.Count;
                foreach(var rings in RoofInk(src,a[1])){
                    int len=rings.Sum(p=>p.Length);
                    if(blocks.Count>=4096||len>budget){notes.Add("Roof outline budget reached.");break;}
                    budget-=len;
                    blocks.Add(new object[]{Num(a,2,9,.1,500),0}.Concat(rings.Cast<object>()).ToArray());
                }
                notes.Add("Source ink candidates (unverified): "+(blocks.Count-count));
            }
        }
        int available=Math.Max(0,2048-blocks.Count),total=parcels.Count,skip=0;
        for(int i=0;i<Math.Min(total,available);i++){
            var a=parcels[(int)Math.Floor((i+.5)*total/Math.Min(total,available))];
            double x=D(a[0]),y=D(a[1]),dx=D(a[2])*.5,dy=D(a[3])*.5;
            if(dx<.035||dy<.035||!trace.Free(x,y,dx,dy)||
               put.Any(q=>Math.Abs(D(q[1])-x)<dx+D(q[3])/W*42&&Math.Abs(D(q[2])-y)<dy+D(q[3])/H*42)){
                skip++;continue;
            }
            double l=R(x-dx),r=R(x+dx),t=R(y-dy),b=R(y+dy);
            blocks.Add(new object[]{a[4],a[5],new[]{new[]{l,t},new[]{r,t},new[]{r,b},new[]{l,b}}});
        }
        if(skip>0||total>available)notes.Add("District: "+skip+" conflicting positions omitted; "+Math.Max(0,total-available)+" above density cap.");
        if(blocks.Count>0)trace.Reserve(blocks);
    }
    void AttachDesign(J doc){
        if(land=="")land=(!sketch&&trace.Water.Count>0)||formsLand.Count>0?"缓丘":"平地";
        if(theme=="")theme=roofColors.Count>0||land=="平地"&&blocks.Count==0?"原图":"自然";
        doc["landscape"]=land;doc["style"]=theme;
        doc["landforms"]=formsLand;doc["blocks"]=blocks;
        doc["pads"]=shifts.Select(a=>new[]{R(a[0]+a[4]),R(a[1]+a[5]),R(a[2]*2),R(a[3]*2)}).ToArray();
    }
    // Explicit flat-color plans only. No automatic extrapolation to real-world roofs.
    IEnumerable<double[][][]> RoofInk(Image image,string hex){
        int color;
        Require(hex.TrimStart('#').Length==6,"Use six hexadecimal digits for roof ink.");
        bool good=int.TryParse(hex.TrimStart('#'),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out color);
        Require(good,"Invalid roof swatch.");
        double s=Math.Min(1,2304.0/Math.Max(image.Width,image.Height));
        int w=Math.Max(1,(int)(s*image.Width)),h=Math.Max(1,(int)(s*image.Height)),n=w*h;
        var present=new bool[n];
        using(var b=new Bitmap(w,h)){
            using(var g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.NearestNeighbor;g.DrawImage(image,0,0,w,h);}
            for(int i=0;i<n;i++){
                var c=b.GetPixel(i%w,i/w);
                present[i]=c.A>190&&Sq(c.R-(color>>16))+Sq(c.G-((color>>8)&255))+Sq(c.B-(color&255))<16*16;
            }
        }
        // Ignore one-pixel ink bridges and isolated compression artifacts.
        var mark=new bool[n];
        for(int i=0;i<n-w-1;i++)if(i%w!=w-1&&present[i]&&present[i+1]&&present[i+w]&&present[i+w+1])
            mark[i]=mark[i+1]=mark[i+w]=mark[i+w+1]=true;
        var tmp=present;present=mark;mark=tmp;Array.Clear(mark,0,n);
        var todo=new int[n];int missed=0;
        for(int k=0;k<n;k++)if(present[k]){
            int start=0,end=1;present[k]=false;todo[0]=k;
            int x0=w,x1=0,y0=h,y1=0;
            while(start<end){
                int i=todo[start++],x=i%w,y=i/w;
                x0=Math.Min(x,x0);x1=Math.Max(x,x1);y0=Math.Min(y,y0);y1=Math.Max(y,y1);
                if(x>0&&present[i-1]){todo[end++]=i-1;present[i-1]=false;}
                if(x<w-1&&present[i+1]){todo[end++]=i+1;present[i+1]=false;}
                if(i>=w&&present[i-w]){todo[end++]=i-w;present[i-w]=false;}
                if(i+w<n&&present[i+w]){todo[end++]=i+w;present[i+w]=false;}
            }
            int dx=x1-x0+1,dy=y1-y0+1;
            if(dx<4||dy<4||end<12||end>n*.55)continue;
            for(int j=0;j<end;j++)mark[todo[j]]=true;
            // Resolve corner contacts only within the current connected component.
            // The shared boundary vertex otherwise has two incompatible successors.
            int initial=end;
            for(int j=0;j<initial;j++){
                int i=todo[j];
                if(i/w==h-1||mark[i+w])continue;
                for(int dir=-1;dir<=1;dir+=2){
                    if(i%w+dir<0||i%w+dir>=w||mark[i+dir]||!mark[i+w+dir])continue;
                    int a=i+dir,b=i+w;
                    int fill=Neighbors(mark,a,w,h)>Neighbors(mark,b,w,h)?a:b;
                    todo[end++]=fill;mark[fill]=true;
                    if(fill==b)break;
                }
            }
            var rings=TraceRoof(mark,todo,end,w,h);
            for(int j=0;j<end;j++)mark[todo[j]]=false;
            if(rings!=null)yield return rings;else missed++;
        }
        if(missed>0)notes.Add("Ambiguous or over-complex roof components skipped: "+missed);
    }
    static int Neighbors(bool[] m,int i,int w,int h){
        return (i%w>0&&m[i-1]?1:0)+(i%w+1<w&&m[i+1]?1:0)+(i>=w&&m[i-w]?1:0)+(i+w<w*h&&m[i+w]?1:0);
    }
    // Pixel-edge loops, clockwise outside in image coordinates. Never fill a bounding box.
    static double[][][] TraceRoof(bool[] mask,int[] pixels,int count,int w,int h,bool grid=false){
        int stride=w+1;
        var next=new Dictionary<int,int>();
        bool ok=true;
        Action<int,int> add=(a,b)=>{if(next.ContainsKey(a))ok=false;else next.Add(a,b);};
        for(int k=0;k<count;k++){
            int i=pixels[k],x=i%w,y=i/w,p=x+y*stride;
            if(y==0||!mask[i-w])add(p,p+1);
            if(x==w-1||!mask[i+1])add(p+1,p+1+stride);
            if(y==h-1||!mask[i+w])add(p+stride+1,p+stride);
            if(x==0||!mask[i-1])add(p+stride,p);
            if(!ok||next.Count>32768)return null;
        }
        var seen=new HashSet<int>();var loops=new List<int[]>();
        foreach(int first in next.Keys){
            if(seen.Contains(first))continue;
            var line=new List<double[]>();int cur=first,prev=-1;
            do{
                int to;if(!seen.Add(cur)||!next.TryGetValue(cur,out to))return null;
                if(prev<0||cur-prev!=to-cur)line.Add(new double[]{cur%stride,cur/stride});
                prev=cur;cur=to;
            }while(cur!=first);
            if(first-prev==next[first]-first)line.RemoveAt(0);
            if(line.Count<3)return null;
            line.Add(line[0]);
            var pts=grid?line.ToArray():QuickTrace.Reduce(line,line.Count<=12 ? .72 : 1.35,129);
            if(pts.Length<4||!grid&&line.Count<=5&&line.Max(q=>q[0])-line.Min(q=>q[0])<=2&&line.Max(q=>q[1])-line.Min(q=>q[1])<=2)continue;
            var r=pts.Take(pts.Length-1).SelectMany(p=>new[]{(int)Math.Round(p[0]*65535/w),(int)Math.Round(p[1]*65535/h)}).ToArray();
            if(Crossings(r,r)||Math.Abs(Twice(r))<=20)return null;
            if(Twice(r)>0)loops.Insert(0,r);else loops.Add(r);
            if(loops.Count>17)return null;
        }
        if(loops.Count==0||Twice(loops[0])<=0)return null;
        for(int i=1;i<loops.Count;i++){
            var p=loops[i];
            if(Twice(p)>=0||!ContainsXY(loops[0],p[0],p[1]))return null;
            for(int j=0;j<i;j++){
                var q=loops[j];
                if(Crossings(p,q)||(j>0&&(ContainsXY(p,q[0],q[1])||ContainsXY(q,p[0],p[1]))))return null;
            }
        }
        // Four fractional percent digits preserve every 16-bit coordinate on reimport.
        return loops.Select(r=>Enumerable.Range(0,r.Length/2).Select(k=>new[]{Math.Round(r[k*2]*100.0/65535,4),Math.Round(r[k*2+1]*100.0/65535,4)}).ToArray()).ToArray();
    }
 }
 sealed partial class QuickTrace {
    public bool Free(double x,double y,double dx,double dy,bool roads=true){
        if(x<dx||x+dx>100||y<dy||y+dy>100)return false;
        int p=Key(x-dx,y-dy),q=Key(x+dx,y+dy);
        for(int j=p/w;j<=q/w;j++)for(int i=p%w;i<=q%w;i++){
            int k=j*w+i;
            if(wet[k]||deck[k]||roads&&road[k])return false;
        }
        return true;
    }
    public void Reserve(List<object[]> blocks){
        using(var canvas=new Bitmap(w,h)){
            using(var g=Graphics.FromImage(canvas)){
                foreach(var row in blocks)using(var f=new GraphicsPath(FillMode.Alternate)){
                    foreach(var ring in row.Skip(2).Cast<double[][]>())
                       f.AddPolygon(ring.Select(a=>new PointF((float)(a[0]*(w-1)/100),(float)(a[1]*(h-1)/100))).ToArray());
                    g.FillPath(Brushes.White,f);
                }
            }
            for(int i=0;i<n;i++)if(canvas.GetPixel(i%w,i/w).R>0)wet[i]=true;
        }
    }
 }
 sealed partial class Diagram {
    readonly List<int[]> shells=new List<int[]>();
    readonly List<object[]> masses=new List<object[]>();
    int courts;
    void Blocks(){
        int verts=0;
        var known=new HashSet<string>();
        var water=A(doc,"water").Length>0?new List<Bitmap>{mask}:null;
        foreach(var raw in Rows(doc,"blocks",4096)){
            var row=ArrayOf(raw);
            Require(row.Length>=3&&row.Length<=19,"blocks: [height,style,outer,hole?...].");
            int high=(int)Math.Round(10*Bound(row[0],.1,1000,"Block height")),tone=Whole(Bound(row[1],0,3,"Block color"));
            var rings=new List<int[]>();
            foreach(var value in row.Skip(2)){
                var pts=PathOf(value,3);verts+=pts.Length;Require(verts<=65536,"Simplify the footprint layer.");
                var p=pts.SelectMany(a=>a.Select(x=>Pixel(x,65536))).ToArray();
                if(p[0]==p[p.Length-2]&&p[1]==p[p.Length-1])p=p.Take(p.Length-2).ToArray();
                Require(p.Length>=6&&Math.Abs(Twice(p))>20&&!Crossings(p,p),"Degenerate or crossing block outline.");
                for(int i=0;i<p.Length;i+=2)Require(p[i]!=p[(i+2)%p.Length]||p[i+1]!=p[(i+3)%p.Length],"Repeated footprint point.");
                if(rings.Count>0){
                    Require(ContainsXY(rings[0],p[0],p[1])&&!rings.Any(v=>Crossings(v,p))&&
                       !rings.Skip(1).Any(v=>ContainsXY(v,p[0],p[1])||ContainsXY(p,v[0],v[1])),"Keep courtyards inside and separate.");
                }
                rings.Add(p);
            }
            int[] top=rings[0];
            if(!known.Add(RingKey(top)))continue;
            if(water!=null&&!FootprintDry(new BlockPart{Rings=rings.ToArray()},water)){
                if(!notes.Contains("Coastal footprints omitted."))notes.Add("Coastal footprints omitted.");
                continue;
            }
            shells.Add(top);courts+=rings.Count-1;
            masses.Add(new object[]{high,2,shells.Count,tone,rings.Skip(1).ToArray()});
        }
    }
    void Layer(J evidence){
        if(shells.Count==0)return;
        var info=new J{{"nominalMapSize",new[]{width,depth}},{"label","概念建筑轮廓"}};
        var layer=new J{{"format","ct3-scene-1"},{"scale",65535},{"origin",info},
          {"footprints",shells},{"masses",masses},{"roads",new object[0]},{"sites",new object[0]}};
        evidence["scene"]=Json(layer);
        evidence["base_pixels"]=new[]{tw,th};
    }
 }
}
