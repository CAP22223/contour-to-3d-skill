// Short declarative instructions -> compatible scene data. Never executes model-supplied code.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 sealed partial class QuickPlan {
    const double W=600;
    double H;
    QuickTrace trace;
    Diagram viewer=new Diagram();
    readonly List<object[]> put=new List<object[]>(),labels=new List<object[]>();
    readonly List<J> moves=new List<J>();
    readonly List<double[][]> decks=new List<double[][]>();
    readonly List<double[]> hills=new List<double[]>();
    readonly List<string> notes=new List<string>();
    readonly J forms=new J();
    readonly Dictionary<string,int> costs=new Dictionary<string,int>();
    readonly HashSet<string> names=new HashSet<string>();
    readonly string[] palette="白 黑 灰 银 蓝 青 绿 黄 橙 红 棕 木 紫 粉 金 深蓝".Split(' ');
    int faces,mobile,actors,skipped,thinned;
    static double Sq(double d){return d*d;}
    static double Clamp(double d,double a,double b){return Math.Max(a,Math.Min(b,d));}
    static double R(double d){return Math.Round(d,3);}
    static double Num(string[] a,int i,double def,double lo,double hi){
        if(i>=a.Length)return def;
        double d;
        Require(double.TryParse(a[i],NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out d)&&d>=lo&&d<=hi,"Check "+a[0]+" field "+i+" ("+lo+".."+hi+").");
        return d;
    }
    static double X(string[] a,int i){Require(i<a.Length,"Missing coordinates for "+a[0]);return Num(a,i,0,0,100);}
    static int Count(string[] a,int i,int def,int cap){return Whole(Num(a,i,def,1,cap));}
    static string Simple(string s){
        string v=Regex.Replace(s,@"[^\p{L}\p{N}_·.（）()\-]","");
        Require(v.Length>0,"Provide a short object name.");return v.Substring(0,Math.Min(20,v.Length));
    }
    void LabelLevels(){
        if(levelInfo==null)return;
        int added=0;
        foreach(var p in ((List<J>)levelInfo["anchors"]).Where(a=>(bool)a["accepted"]&&(string)a["kind"]!="等高距").OrderBy(a=>(string)a["kind"]=="点高"?0:1)){
            var xy=(double[])p[p.ContainsKey("stroke")?"stroke":"xy"];
            if(labels.Any(a=>Sq(D(a[1])-xy[0])+Sq(D(a[2])-xy[1])<49))continue;
            Label(Fmt(D(p["value_m"]))+" m",xy[0],xy[1]);
            if(++added>=6)break;
        }
    }
    void Label(string s,double x,double y){
        if(s=="-"||labels.Count>=24||!names.Add(s))return;
        labels.Add(new object[]{Simple(s),R(x),R(y)});
    }
    string Color(string[] a,string def){
        string s=a.Last().TrimEnd('色');
        return palette.Contains(s)?s:def;
    }
    // Geometry is made from stock workbench solids. Local dimensions and colors
    // are reusable, while the plan supplies all positions, names and groupings.
    string Shape(string kind,string tint){
        switch(kind){
        case "人":return "MB黑 .34 0 .75 .46 .72 1.5;C色 0 0 1.56 .87 .62 .94;C深蓝 0 0 2.43 .66 .85 1.23;C金 0 0 1.98 .71 .7 .18;C色 0 0 3 .99 .6 .61;C木 0 0 3.78 .56 .57 .89;C黑 0 0 4.21 .68 .49 .44;C色 0 0 4.52 .5 .15 .27".Replace("色",tint);
        case "兵":return "MB黑 .34 0 .71 .49 .69 1.42;C色 0 0 1.52 .83 .59 1;C深蓝 0 0 2.39 .59 .86 1.23;C金 0 0 1.96 .71 .7 .15;C色 0 0 2.99 1 .62 .5;C木 0 0 3.69 .52 .56 .91;C黑 0 0 4.18 .76 .37 .6;C色 0 0 4.65 .35 .13 .58;R棕 .98 0 .25 .98 0 5.42 .085;C银 .98 0 5.75 .18 0 .71;B色 -.75 .26 2.16 .79 .65 1.6;B金 -.75 .26 2.29 .86 .71 .19".Replace("色",tint);
        case "旗":return "B灰 0 0 .28 1.5 1.5 .56;C金 0 0 .65 .52 .31 .26;R棕 0 0 0 0 0 7 .115;R金 -.2 0 6.65 3 0 6.65 .08;B色 1.45 0 5 2.56 .12 3.16;B金 1.45 0 3.76 2.62 .14 .14;B白 1.45 0 5.36 .23 .17 1.55;B白 1.45 0 5.54 1.31 .2 .21;C金 0 0 7.15 .25 0 .74".Replace("色",tint);
        case "树":return "C棕 0 0 1 .36 .25 2;C色 0 0 2.4 1.9 0 3;C色 0 0 3.55 1.54 0 3.2;C绿 0 0 4.7 1.1 0 3".Replace("色",tint);
        case "林":return "C棕 -1 -1 1 .28 .19 2;C色 -1 -1 2.6 1.64 .25 3.5;C绿 -1 -1 4.5 1.31 0 3.8;C棕 .8 1.15 .9 .22 .15 1.8;C绿 .8 1.15 2.8 1.67 0 4;C色 1.63 -.92 1.8 1.14 0 3.5".Replace("色",tint);
        case "岩":return "B灰 0 0 .85 4.4 3 1.7 16;C银 -.64 .2 1.98 1.76 1.02 1.5;C灰 1.42 -.69 1.16 1.53 .81 1.92;C灰 .7 1.1 .56 1.62 1 .94";
        case "廊":return "B灰 0 0 .2 10 4 .4;MB棕 4.45 0 2.58 .33 .33 4.8;MB木 1.55 0 2.58 .33 .33 4.8;B棕 0 0 4.88 10.06 .46 .31;B色 0 0 5.15 10.12 4.57 .26;B金 0 0 5.34 10 .26 .11".Replace("色",tint);
        case "馆":return "B灰 0 0 .28 10 7.6 .56;B白 0 0 3 8.9 6.2 5.3;B深蓝 0 0 3 9.12 6.3 3.92;MB银 3.9 0 3 .3 6.81 5;MB银 2.45 0 3 .3 6.81 5;MB银 1 0 3 .32 6.81 5;B色 0 0 5.74 10.35 7.8 .54;B金 0 0 5.41 10.4 7.82 .15;B白 0 0 6.28 7.3 4 .57;B色 0 0 6.59 7.55 4.25 .12".Replace("色",tint);
        case "穹":return "C灰 0 0 .44 4.5 4.3 .88;C白 0 0 2.5 4 4 3.75;C棕 0 0 4.51 4.3 4.3 .38;E色 0 0 4.66 4.2 4.2 2.95;C金 0 0 7.95 .41 .05 1.36;QB深蓝 0 3.9 2.55 1 .36 2.25".Replace("色",tint);
        case "篷":return "B棕 0 0 .21 8 6.2 .42;B白 0 0 1.38 7.6 6 2.05;B色 0 0 2.48 8.52 6.65 .3;P色 -4.35 -3.45 2.55 4.35 -3.45 2.55 2.6 0 5.4;P色 -4.35 -3.45 2.55 2.6 0 5.4 -2.6 0 5.4;P色 4.35 3.45 2.55 -4.35 3.45 2.55 -2.6 0 5.4;P色 4.35 3.45 2.55 -2.6 0 5.4 2.6 0 5.4;MP白 4.35 -3.45 2.55 4.35 3.45 2.55 2.6 0 5.4;B金 0 0 5.42 5.8 .21 .22;B棕 0 0 1.38 2.25 6.25 1.92;MB色 1.24 0 1.49 .29 6.38 2;MR白 2.61 0 5.43 4.35 -3.46 2.55 .083;MR白 2.61 0 5.43 4.35 3.46 2.55 .083".Replace("色",tint);
        case "楼":return "B灰 0 0 .38 10 7.3 .76;B银 0 0 .86 9.3 6.8 .23;B白 0 0 2.54 8.8 6 3.23;MB棕 4.18 0 2.5 .36 6.3 3.3;MB深蓝 2.5 0 2.57 1.8 6.11 1.52;MB金 2.5 0 2.48 1.84 6.17 .14;B棕 0 0 2.32 1.86 6.22 2.87;B棕 0 0 4.21 9.93 6.94 .42;B色 0 0 4.52 11 8 .39;P深蓝 -5.5 -4 4.65 5.5 -4 4.65 3.68 0 7.57;P深蓝 -5.5 -4 4.65 3.68 0 7.57 -3.68 0 7.57;P深蓝 5.5 4 4.65 -5.5 4 4.65 -3.68 0 7.57;P深蓝 5.5 4 4.65 -3.68 0 7.57 3.68 0 7.57;MP深蓝 5.5 -4 4.65 5.5 4 4.65 3.68 0 7.57;B金 0 0 7.6 8.75 .28 .24;MR色 3.68 0 7.6 5.56 4 4.71 .14;MR色 3.68 0 7.6 5.56 -4 4.71 .14;MB金 4.16 0 7.84 .22 .26 .54".Replace("色",tint);
        case "塔":return "B灰 0 0 .54 6.3 6.3 1.08;B银 0 0 3.78 5.32 5.32 5.54;QB深蓝 0 2.65 3.6 .56 .32 1.9;B灰 0 0 6.32 6.25 6.25 .85;B深蓝 0 0 6.96 7 7 .42;B棕 0 0 8.2 5.08 5.08 2.3;QB黑 0 2.55 8.29 2.32 .22 1.28;QB金 0 2.6 8.19 .26 .23 1.29;B色 0 0 9.51 7.6 7.6 .48;QP深蓝 -3.81 -3.81 9.72 3.81 -3.81 9.72 0 0 13.6;QR色 0 0 13.55 3.9 3.9 9.78 .12;C金 0 0 13.76 .43 .11 1.2".Replace("色",tint);
        case "台":return "B灰 0 0 .7 10 7 1.4;B色 0 0 1.6 9.6 6.6 .55;MB棕 4.2 0 4 1 5.8 5;B深蓝 0 2 4 8 .6 4;B色 0 0 6.8 10.5 7 .7".Replace("色",tint);
        case "柱":return "C"+tint+" 0 0 2 1 1 4";
        case "球":return "E"+tint+" 0 0 1 1";
        case "块":return "B"+tint+" 0 0 1 3 2 2";
        default:
            if(forms.ContainsKey(kind))return Text(forms[kind]);
            string parts=LandmarkShape(kind,tint);
            Require(parts!=null,"Unknown shape "+kind+". Use basic geometry or define it with 模.");
            return parts;
        }
    }
    string Model(string key,string parts){
        if(forms.ContainsKey(key)){
            if(Text(forms[key])==parts)return key;
            key=key+"_"+(forms.Count+1);
        }
        Require(forms.Count<48,"Reduce distinct shapes to 48.");
        costs[key]=viewer.Form(key,parts);forms[key]=parts;return key;
    }
    bool Add(string key,double x,double y,double size,double angle=0,bool optional=false,bool floating=false){
        if(x<0||x>100||y<0||y>100||(floating?!WaterSupport(R(x),R(y)):!trace.Allowed(x,y))||put.Count>=120||faces+costs[key]>36000){
            if(optional){skipped++;return false;}
            Require(!floating,"Water model needs a verified water anchor.");
            Require(put.Count<120&&faces+costs[key]<=36000,"Core objects exceed the board budget. Reduce the groups.");
            bool ok=false;
            for(double r=.5;r<=6&&!ok;r+=.5)for(int k=0;k<16;k++){
                double u=x+r*Math.Cos(k*Math.PI/8),v=y+r*Math.Sin(k*Math.PI/8);
                if(trace.Clear(u,v)){x=u;y=v;ok=true;break;}
            }
            Require(ok,"Place "+key+" closer to dry land.");
            notes.Add("Adjusted position on land: "+key);
        }
        faces+=costs[key];
        if(floating)put.Add(new object[]{key,R(x),R(y),R(size),R(angle),new[]{1,1,0,0},"water"});
        else put.Add(new object[]{key,R(x),R(y),R(size),R(angle)});
        return true;
    }
    void Bridge(string[] a){
        double x=X(a,2),y=X(a,3),u=X(a,4),v=X(a,5);
        double dx=(u-x)*W/100,dy=(v-y)*H/100,len=Math.Sqrt(dx*dx+dy*dy);
        Require(len>1,"Specify two different ends for the crossing.");
        double wide=Num(a,6,5,1,25)*W/100;
        double r=wide/len*50,ex=dx/len*2,ey=dy/len*W*2/H;
        double nx=dy*r/W,ny=-dx*r/H;
        Func<double,double,double[]> pt=(t,s)=>new[]{R(Clamp(t==0?x-ex+s*nx:u+ex+s*nx,0,100)),R(Clamp(t==0?y-ey+s*ny:v+ey+s*ny,0,100))};
        decks.Add(new[]{pt(0,-1),pt(1,-1),pt(1,1),pt(0,1)});
        Label(a[1],(x+u)/2,(y+v)/2);
    }
    void Rails(string[] a){
        double x=X(a,2),y=X(a,3),u=X(a,4),v=X(a,5);
        double dx=(u-x)*W/100,dy=(v-y)*H/100,len=Math.Sqrt(dx*dx+dy*dy),wide=Num(a,6,5,1,25)*W/100;
        var rail=new List<string>();
        double edge=R(wide*.47);
        rail.Add("MB棕 "+edge+" 0 .42 1.4 "+R(len)+" .84");
        rail.Add("MB木 "+edge+" 0 2.25 1.2 "+R(len)+" .57");
        for(int j=0;j<5;j++){
            double pos=R(len*(.238*j-.476));
            rail.Add("MB棕 "+edge+" "+pos+" 1.42 1.44 1.44 2.84");
            rail.Add("MB金 "+edge+" "+pos+" 2.95 1.58 1.58 .27");
        }
        string k=Model("栏"+(forms.Count+1),string.Join(";",rail));
        Add(k,(x+u)/2,(y+v)/2,Math.Max(wide,len),Math.Atan2(dx,dy)*180/Math.PI);
    }
    // Translate an enclosure as one rigid group. Preserve corners, opening, contents and nearby route ends.
    readonly List<double[]> shifts=new List<double[]>();
    void Align(ref double x,ref double y,bool moving=false){
        foreach(var a in shifts){
            double dx=Math.Abs(x-a[0]),dy=Math.Abs(y-a[1]);
            bool gate=moving&&Math.Abs(x-a[6])<=3&&Math.Abs(y-a[7])<=3;
            if(!gate&&(dx>a[2]||dy>a[3]))continue;
            x+=a[4];y+=a[5];
            if(gate){x=a[6]+a[4];y=a[7]+a[5];}
            break;
        }
    }
    void Fit(ref double x,ref double y,double w,double h,int side){
        double a=w*.5,b=h*.5,m=Math.Min(.8,Math.Min(a,b*H/W)*.06);
        double best=double.MaxValue,bx=0,by=0;
        double gx=x+(side==1?a:side==3?-a:0),gy=y+(side==2?b:side==0?-b:0);
        for(int r=0;r<=20;r++){
            if(r*.5>=best)break;
            for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++){
                if(Math.Max(Math.Abs(i),Math.Abs(j))!=r)continue;
                double score=Math.Sqrt(i*i+j*j)*.5+Math.Abs(side%2==0?i:j)*.48;
                if(score>=best)continue;
                double cx=x+i*.5,cy=y+j*.5;
                if(cx<a||cy<b||cx+a>100||cy+b>100)continue;
                bool ok=true;
                for(int t=0;t<=56&&ok;t++){
                    double f=t/28.0-1;
                    for(int sign=-1;sign<=1;sign+=2){
                        if(!trace.Allowed(cx+a*f,cy+sign*b)||!trace.Allowed(cx+sign*a,cy+b*f)||
                           !trace.Allowed(cx+a*f,cy+sign*(b+m*W/H))||!trace.Allowed(cx+sign*(a+m),cy+b*f)){ok=false;break;}
                    }
                }
                if(ok){best=score;bx=i*.5;by=j*.5;}
            }
        }
        Require(best<double.MaxValue,"Enclosure needs more land. Shrink it or move its centre.");
        shifts.Add(new[]{x,y,a,b,bx,by,gx,gy});
        if(best>0){x+=bx;y+=by;notes.Add("Bank clearance: enclosure shifted as one group.");}
    }
    void Enclose(string[] a){
        double x=X(a,2),y=X(a,3),w=Num(a,4,22,5,94),h=Num(a,5,w*W/H,5,94);
        string dir=a.Length>6?a[6]:"南";if(palette.Contains(dir))dir="南";
        int side=Array.IndexOf(new[]{"北","东","南","西"},dir);Require(side>=0,"Use 北 东 南 西 for opening.");
        Fit(ref x,ref y,w,h,side);
        string c=Color(a,"深蓝");
        string tower=Model(c+"塔",Shape("塔",c)),wall=Model("围边","B灰 0 0 .42 10 1.95 .84;B银 0 0 2.02 10 1.48 2.64;B灰 0 0 3.53 10 1.87 .44;B深蓝 0 0 3.81 10 1.92 .14;MB白 3.84 0 4.24 1.5 1.58 .78;MB白 1.29 0 4.24 1.5 1.58 .78");
        double scale=Math.Min(w*W,h*H)/100;
        Label(a[1],x,y);
        for(int i=0;i<4;i++){
            double sx=i==1||i==2?1:-1,sy=i>=2?1:-1;
            double cx=x+sx*w/2,cy=y+sy*h/2;
            Add(tower,cx,cy,scale*.36);
            double full=i%2==0?w*W/100:h*H/100;
            int segments=(int)Clamp(Math.Round(full/(scale*.23)),4,8);
            if(i==side&&segments%2==0)segments++;
            for(int j=0;j<segments;j++){
                double t=(j+.5)/segments;
                if(i==side&&j==segments/2){
                    Add(Model(c+"门","MB灰 4.18 0 .47 2.42 4.8 .94;MB银 4.07 0 2.69 2.03 4.15 4.21;B灰 0 0 4.99 10.5 4.55 .97;B深蓝 0 0 5.65 11.22 5.24 .4;B棕 0 0 6.72 8.65 4.12 1.83;MB黑 2.9 0 6.77 1.55 4.23 1.15;B金 0 0 6.74 2.6 4.31 .81;B色 0 0 7.82 11.35 6.62 .42;P深蓝 -5.7 -3.32 8 5.7 -3.32 8 3.52 0 10.83;P深蓝 -5.7 -3.32 8 3.52 0 10.83 -3.52 0 10.83;P深蓝 5.7 3.32 8 -5.7 3.32 8 -3.52 0 10.83;P深蓝 5.7 3.32 8 -3.52 0 10.83 3.52 0 10.83;MP深蓝 5.7 -3.32 8 5.7 3.32 8 3.52 0 10.83;B金 0 0 10.9 8.8 .32 .24;MR色 3.52 0 10.83 5.78 3.4 8.1 .14;MR色 3.52 0 10.83 5.78 -3.4 8.1 .14;MC红 4.93 0 7.26 .33 .32 .83".Replace("色",c)),
                        cx-(i%2==0?sx*w*t:0),cy-(i%2==1?sy*h*t:0),Math.Max(full/segments*1.2,scale*.33),i%2*90);
                }else Add(wall,cx-(i%2==0?sx*w*t:0),cy-(i%2==1?sy*h*t:0),full/segments*1.02,i%2*90);
            }
        }
    }
    string Sprite(string type,string tint){
        if(forms.ContainsKey(type))return type;
        if(fine){var kit=Finished(type,tint);if(kit!=null)return kit;}
        return Model(tint+type,Shape(type,tint));
    }
    void Place(string[] a,bool copies){
        string k=a[0];int start=k=="列"||k=="阵"?1:0;
        Require(a.Length>=4+start,"Use shape name X Y size.");
        string type=a[start],label=a[start+1];
        string c=Color(a,In(type,"树","林")?"绿":In(type,"人","兵","篷","旗")?"红":"蓝");
        if(palette.Contains(a.Last().TrimEnd('色')))a=a.Take(a.Length-1).ToArray();
        double x=X(a,start+2),y=X(a,start+3),sz=Num(a,start+4,4,.15,90);
        Align(ref x,ref y);
        int cols=Count(a,start+5,1,100),rows=Count(a,start+6,1,100);
        double gap=Num(a,start+7,0,0,100);
        if(gap==0)gap=sz*1.18;
        if(type=="楼"&&cols*rows>1&&sourceOnly){if(!copies)notes.Add("Building array skipped. Use original outlines or opt into fictional layout.");return;}
        if(type=="楼"&&!forms.ContainsKey(type)&&(cols*rows>=10||bulkBuildings&&cols*rows>1)){
            if(!copies){Label(label,x,y);District(x,y,cols,rows,gap,gap,sz,0,c);}
            return;
        }
        // Preserve the chosen grid, fitting the built-in footprint inside each cell.
        if(cols*rows>1&&!forms.ContainsKey(type)){
            double ratio=type=="人"||type=="兵"?1.45:type=="旗"||type=="树"||type=="柱"?1.65:.93;
            sz=Math.Max(.15,Math.Min(sz,gap*ratio));
        }
        // A tree may coincide with a facade in an oblique drawing. The footprint takes priority.
        if(oblique&&cols*rows==1&&In(type,"树","林","岩")&&explicitSites.Any(o=>o.Encloses(x,y))){
            if(!copies&&label!="-")Label(label,x,y);
            return;
        }
        string key=Sprite(type,c);
        if(!copies){
            Label(label,x,y);
            if(cols*rows==1){Add(key,x,y,sz*W/100);return;}
            return;
        }
        if(cols*rows==1)return;
        int total=cols*rows;
        int budget=Math.Min(total,Math.Min(120-put.Count,(36000-faces)/costs[key]));
        if(budget<total)thinned+=total-budget;
        for(int i=0;i<budget;i++){
            int j=(int)Math.Floor((i+.5)*total/budget);
            double dx=(j%cols-(cols-1)*.5)*gap,dy=(j/cols-(rows-1)*.5)*gap*W/H;
            bool garden=In(type,"林","岩","树");
            double jitter=garden?gap*.15:0;
            double px=x+dx+jitter*Math.Sin(j*31.33),py=y+dy+jitter*Math.Cos(j*43.91)*W/H;
            if(garden&&!trace.Free(px,py,sz*.2,sz*.2*W/H)){skipped++;continue;}
            Add(key,px,py,sz*W/100*(garden?.91+.17*Math.Sin(j*4.6):1),garden?j*137%360-180:0,true);
        }
    }
    bool paper;
    readonly List<int> inkMatches=new List<int>();
    readonly List<J> walkReview=new List<J>();
    void Move(string[] a){
        double x=X(a,2),y=X(a,3),u=X(a,4),v=X(a,5);
        Align(ref x,ref y,true);Align(ref u,ref v,true);
        int n=Count(a,6,1,6),per=Count(a,7,3,12);
        Require(moves.Count+n<=12,"Use at most 12 routes.");
        double duration=Num(a,8,32,2,3600);
        string type=a.Length>9?a[9]:"人";
        var colors=new[]{"红","金","紫","青","橙","蓝"};
        double size=Num(a,10,n>1?2.18:2.9,.3,15)*W/100;
        trace.Reset();
        double[][] middle;
        if(routeInk.TryGetValue(a,out middle))trace.PreferMiddle(middle);
        for(int i=0;i<n;i++){
            string key=Sprite(type,colors[i]);
            // Give groups separate lanes at shared endpoints when possible.
            double d=(i-(n-1)*.5)*1.12,dx=(u-x)*W,dy=(v-y)*H,r=Math.Max(.01,Math.Sqrt(dx*dx+dy*dy));
            double ox=-d*dy/r,oy=d*dx/r*W/H;
            double[][] stopsForMove;stops.TryGetValue(a,out stopsForMove);
            var bank=stopsForMove==null?null:BankTargets(u,v);
            var p=trace.Route(Clamp(x+ox,0,100),Clamp(y+oy,0,100),Clamp(u+ox,0,100),Clamp(v+oy,0,100),stopsForMove,bank);
            if(bank!=null&&Sq(p.Last()[0]-u)+Sq((p.Last()[1]-v)*H/W)>.18)
                notes.Add("支流靠近终点，参观路线改在同一水域的可达岸边结束。");
            inkMatches.Add(trace.LastDashes);
            double len=0;
            for(int k=1;k<p.Length;k++)len+=Math.Sqrt(Sq((p[k][0]-p[k-1][0])*W/100)+Sq((p[k][1]-p[k-1][1])*H/100));
            double gap=Math.Max(10,size*1.04);
            int count=Math.Min(per,Math.Min((int)Math.Ceiling(len/gap),Math.Min(64-actors,(32000-mobile)/costs[key])));
            Require(count>0,"Reduce moving unit counts or geometry.");
            if(count<per)thinned+=per-count;
            actors+=count;mobile+=count*costs[key];
            int delay=(int)Math.Floor(Math.Min(2,duration*.07)*i);
            double speed=R(Clamp(len*3.6/Math.Max(1,duration-delay),1,240));
            string title=Simple(a[1])+(n>1?" "+(i+1):"");
            if(boardMode!=null){
                int share=trace.LaneShare(p);
                string via=trace.LastDashes>0?"dashes":share>=0?"street":trace.RoadSamples>24?"ink":"schematic";
                walkReview.Add(new J{{"route",title},{"source",via},{"onDrawnPathPct",share<0?(object)null:share}});
                if(stopsForMove!=null&&corridors!=null)ReviewInk(a,p,walkReview.Last(),title);
                if(via=="street"&&share<95)
                    notes.Add(title+" 约 "+(100-share)+"% 的路线在沙盘路面以外，请核对接入点或绕行处。");
            }
            moves.Add(new J{{"model",key},{"name",title},{"size",R(size)},{"speed",speed},{"delay",delay},{"path",p},{"count",count},{"gap",R(gap)}});
        }
    }
    static void WriteFile(string path,string s){
        using(var fs=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
            var b=utf8.GetBytes(s);fs.Write(b,0,b.Length);
        }
    }
    void Preview(string path,string img){
        int w=(int)Math.Round(880*W/Math.Max(W,H)),h=(int)Math.Round(880*H/Math.Max(W,H));
        using(var bmp=new Bitmap(w,h))
        using(var g=Graphics.FromImage(bmp)){
            g.Clear(System.Drawing.Color.FromArgb(230,238,232));
            if(img!=null&&!paper)using(var image=Image.FromFile(img))g.DrawImage(image,0,0,w,h);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Func<double[],PointF> point=p=>new PointF((float)(p[0]*w/100),(float)(p[1]*h/100));
            foreach(var ar in paintedAreas)
                using(var brush=new SolidBrush(ColorTranslator.FromHtml((string)ar[0])))g.FillPolygon(brush,((double[][])ar[1]).Select(point).ToArray());
            foreach(var p in trace.Water)g.FillPolygon(Brushes.SteelBlue,p.Select(point).ToArray());
            foreach(var p in decks)g.FillPolygon(Brushes.Tan,p.Select(point).ToArray());
            foreach(var b in blocks.Concat(solidPads)){
                using(var poly=new GraphicsPath(FillMode.Alternate)){
                    foreach(var ring in b.Skip(2).Cast<double[][]>())poly.AddPolygon(ring.Select(point).ToArray());
                    g.FillPath(Brushes.DimGray,poly);
                }
            }
            int serial=0;
            foreach(var q in put){
                bool extra=extras.Contains(++serial);
                float size=(float)Clamp(D(q[3])/W*w*.18,2,10);
                var pt=point(new[]{D(q[1]),D(q[2])});
                g.FillEllipse(extra?Brushes.SeaGreen:Brushes.MidnightBlue,pt.X-size,pt.Y-size,2*size,2*size);
                g.DrawEllipse(Pens.White,pt.X-size,pt.Y-size,2*size,2*size);
            }
            var cols=new[]{System.Drawing.Color.RoyalBlue,System.Drawing.Color.OrangeRed,System.Drawing.Color.SeaGreen,System.Drawing.Color.DarkViolet};
            for(int i=0;i<moves.Count;i++){
                var pts=((double[][])moves[i]["path"]).Select(point).ToArray();
                using(var pen=new Pen(System.Drawing.Color.White,6))g.DrawLines(pen,pts);
                using(var pen=new Pen(cols[i%cols.Length],3))g.DrawLines(pen,pts);
            }
            using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))bmp.Save(stream,ImageFormat.Png);
        }
    }
    J Build(J request,string dir){
        string img=S(request,"image");
        if(img.Length==0)img=null;
        string plan=S(request,"plan").Trim(' ',';','；');
        Require(plan.Length>0&&plan.Length<=8000,"Use a compact plan of up to 8000 characters.");
        string[] lines=Regex.Split(plan,@"[;；\r\n]+").Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
        Require(lines.Length>=2&&lines[0].Length<=48,"Expected a title followed by commands.");
        string title=lines[0];
        return FrameBuild(request,dir,img,plan,title,lines.Skip(1).Select(s=>Regex.Split(s,@"[\s,，]+")).SelectMany(ExpandSubjects).ToArray());
    }
    J BuildScene(J request,string dir,string img,string plan,string title,string[][] rows0){
        var ops=ReadSceneInput(rows0,img!=null);
        fine=ops.Any(a=>a[0]=="品质"&&a.Length>1&&a[1]=="精细"||In(a[0],"主楼","铁轨","场地"));
        foreach(var a in ops)Require(a.Length>=2,"Incomplete plan row: "+a[0]);
        ops=PrepareBrief(SiteOptions(ops));
        SketchOptions(ops,img!=null);
        if(img!=null){
            img=Path.GetFullPath(img);
            Require(File.Exists(img)&&new FileInfo(img).Length<40*1024*1024,"Select a local PNG or JPEG under 40 MiB.");
        }
        using(var src=RecognitionImage(img)){
            if(src!=null)Require((long)src.Width*src.Height<=64000000,"Reduce the source image.");
            H=src==null?W:W*src.Height/src.Width;
            Require(H>=W/6&&H<=W*6,"Use an aspect ratio up to 6:1.");
            bool scan=!ops.Any(a=>a[0]=="识别"&&a[1]=="关");
            trace=new QuickTrace(src,H/W,scan);
            paper=src!=null&&(sketch||IsPaper(src)||ops.Any(a=>a[0]=="底图"&&a[1]=="草稿"));
            if(scan&&src!=null&&ops.Any(a=>a[0]=="行"||a[0]=="虚线"))trace.ReadDashes(src);
            // Selecting individual buildings must not disable terrain in the same drawing.
            bool contourOption=ops.Any(op=>op[0]=="等高线");
            if(contourOption)Require(sketch&&src!=null&&scan,"等高线用于手绘草图 自动、指定或课堂 自动。");
            if(sketch&&scan&&src!=null&&(autoInk||contourOption||ops.Any(op=>In(op[0],"点高","线高","等高距"))))
                ReadSketchRelief(src,ops);
            ReadSketchLevels(ops);
            if(src!=null&&scan&&colourBrief)ops=ResolveViews(ops,src);
            ops=ExpandSketch(ops,src,scan);
        }
        foreach(var a in ops){
            if(a[0]=="叠")Stack(a);
            else if(a[0]=="模"){
                Require(a.Length>=4,"模 name parts");
                var s=Simple(a[1]);Require(!forms.ContainsKey(s),"Duplicate model: "+s);
                Model(s,string.Join(" ",a.Skip(2)).Replace('+',';').TrimEnd(';'));
            }else if(a[0]=="桥")Bridge(a);
            else if(a[0]=="坡"){
                hills.Add(new[]{X(a,1),X(a,2),Num(a,3,16,1,100),Num(a,4,8,-100,100)});
            }else if(a[0]=="水"){
                Require(a.Length>=7&&a.Length%2==1,"水 requires at least three coordinate pairs");
                var p=new List<double[]>();for(int k=1;k<a.Length;k+=2)p.Add(new[]{X(a,k),X(a,k+1)});
                trace.Water.Add(p.ToArray());
            }
        }
        trace.Surfaces(decks);
        CheckCrossings(ops);
        foreach(var a in ops.Where(op=>op[0]=="围"))Enclose(a);
        ReadDesign(ops,img!=null);
        var groups=new List<string[]>();
        foreach(var a in ops){
            switch(a[0]){
                case "叠":break;
                case "主楼":FeatureBuilding(a);break;
                case "铁轨":Track(a);break;
                case "场地":plazas.Add(new[]{X(a,1),X(a,2),X(a,3),X(a,4)});break;
                case "底图":Require(a[1]=="草稿","Use 底图 草稿 to exclude paper from the ground.");break;
                case "沿":Along(a);break;
                case "地形":case "地貌":case "风格":case "山脊":case "河谷":case "台地":case "街区":case "轮廓":case "房色":case "排布":break;
                case "模":case "行":case "坡":case "水":case "识别":break;
                case "桥":Rails(a);break;
                case "围":break;
                case "点":{double x=X(a,2),y=X(a,3);Align(ref x,ref y);Label(a[1],x,y);break;}
                default:Place(a,false);groups.Add(a);break;
            }
        }
        foreach(var a in groups)Place(a,true);
        ProtectStreetBanks();
        PlaceSubjects();
        PlaceViews();
        PutSketch();
        FinishDistricts(img);
        BindCaptions();
        LabelLevels();
        if(solidPads.Count>0)trace.Reserve(solidPads);
        if(boardMode!=null&&ops.Any(a=>a[0]=="行"))trace.UseStreets(streets,W);
        foreach(var a in ops.Where(op=>op[0]=="行"))Move(a);
        if(sketch&&put.Count+blocks.Count+moves.Count+trace.Water.Count+formsLand.Count+hills.Count+decks.Count+plazas.Count+paintedAreas.Count+streets.Count==0)
            Require(false,"没有找到可建模的区域。请描深外框或指定物件与位置。");
        if(!NoGarden&&garden==0&&fine&&sketch&&captions.Count>0&&quality=="标准"&&moves.Count>0)garden=18;
        EntryArch();
        Surroundings();
        if(skipped+thinned>0)notes.Add("Array or fleet reduced: "+thinned+" above budget/length, "+skipped+" outside usable surface.");
        if(inkMatches.Any(n=>n==0)&&trace.RoadSamples<25&&(boardMode==null||streets.Count==0))notes.Add("No matching dash chain or warm path for one or more routes. Schematic movement.");
        var doc=new J{{"title",title},{"width",W},{"models",forms},{"labels",labels},{"put",put},{"moves",moves},{"water",trace.Water},{"decks",decks},{"hills",hills}};
        BoardData(doc);
        AttachDesign(doc);
        FinishArt(doc,img!=null&&!paper);
#if CT3_FULL
        if(DetailPlan)StyleVerifiedPlan();
#endif
        if(paper)doc["paper"]=true;
        if(request.ContainsKey("credit"))doc["credit"]=S(request,"credit");
        if(boardMode!=null)OfferSites();
        J result=viewer.Export(doc,img,dir,verifySheet,walkReview);
        if(viewer.Repairs.Count!=0){
            result["reposition"]=viewer.Repairs;
            notes.Insert(0,"可补放 "+viewer.Repairs.Count+" 个模型。打开「工具 → 放置模型」，选择「补放」项，再点「放到地图」选新位置。");
        }
        if(sceneFacts.Count!=0)result["sceneChecks"]=sceneFacts;
        if(walkReview.Count!=0)result["walkReview"]=walkReview;
        if(boardMode!=null){
            bool relief=contourActive||hills.Count>0||formsLand.Count>0;
            bool objects=put.Count+blocks.Count+streets.Count+paintedAreas.Count+moves.Count>0;
            result["board"]=new J{{"requested",boardMode},{"detected",relief?(objects&&boardMode!="地形"?"混合":"地形"):"平面"},
                {"relativeRelief",relief},{"editor",!school},{"input","drawing"},{"metric",false}};
            if(!relief&&In(boardMode,"地形","混合"))notes.Add("没有可靠的高程依据，未恢复起伏。请补清晰的等高线或使用带标定的工程。");
        }
        if(colourBrief){
            briefInfo["visibleLabels"]=labels.Select(a=>Text(a[0])).ToArray();
            briefInfo["pavingGroups"]=viewer.PavedGroups;
            briefInfo["addedPavingPct"]=viewer.AddedPaving;
            briefInfo["roadParcels"]=viewer.RoadParcels;
            briefInfo["parcelFillPct"]=viewer.ParcelCover;
            briefInfo["pavedPct"]=viewer.PavedCover;
            briefInfo["onlyLabels"]=((List<J>)briefInfo["regions"]).Where(a=>S(a,"source")=="point-only"&&S(a,"name")!="-").Select(a=>S(a,"name")).ToArray();
        }
        var saved=File.ReadAllText((string)result["output"],utf8);
        Require(saved.Contains("id=\"savedMarks\"")&&saved.Contains("id=\"ct3Evidence\"")&&
            (moves.Count==0||saved.Contains("id=\"mbPlay\"")),"Missing viewer controls in the delivered file.");
        result["validation"]="Native viewer, saved objects, bounds, terrain, route continuity, water/deck checks passed";
        result["paths"]=moves.Select(m=>{
            var path=(double[][])m["path"];
            return new J{{"name",m["name"]},{"from",path.First()},{"to",path.Last()},
                {"minX",path.Min(p=>p[0])},{"maxX",path.Max(p=>p[0])},{"count",m["count"]}};
        }).ToArray();
        result["parallel"]=moves.Count>1;
        WriteFile(Path.Combine(dir,"scene.json"),Json(doc));
        try{Preview(Path.Combine(dir,"preview.png"),img);}catch(Exception){notes.Add("Top view not available. Use index.html.");}
        ReportSketch(result);
        AuditSubjects(result);
        if(sketch)result["pointLabels"]=String.Join("、",ops.Where(q=>q[0]=="点"&&q[1]!="-").Select(q=>Simple(q[1])).Take(24));
        result["quick"]=true;
        if(reviewSubject)result["reviewSubject"]=true;
        notes.AddRange((List<string>)result["notes"]);
        result["notes"]=notes;
        result["waterPolygons"]=trace.Water.Count;
        result["roadSamples"]=trace.RoadSamples;
        result["dashes"]=inkMatches;
        if(fine)result["playRate"]=doc.ContainsKey("playRate")?doc["playRate"]:1;
        result["budget"]=new[]{faces,mobile};
        result["planChars"]=plan.Length;
        result["layoutOnly"]=true;
        return result;
    }
    // One flat, coloured plan. Identity hints and boundaries are independent.
    // The ordinary Sketch command remains the only geometry/export pipeline.
    public static int Sheet(string[] args){
        if(args.Length==1)args=new[]{"-Sheet","手绘沙盘"};
        Require(args.Length<=4,"Use -Sheet 'title;optional hints' [image] [new-folder]");
        if(args.Length<3)Require(Directory.EnumerateFiles(Directory.GetCurrentDirectory()).Any(p=>
            In(Path.GetExtension(p).ToLowerInvariant(),".png",".jpg",".jpeg")),"请提供一张手绘平面图。");
        var rows=args[1].Split(new[]{';','；','\n'},StringSplitOptions.RemoveEmptyEntries)
            .Select(x=>x.Trim()).Where(x=>x.Length>0).ToList();
        if(rows.Count==0)rows.Add("手绘沙盘");
        var flags=rows.Skip(1).Select(x=>Regex.Split(x,@"[\s,，]+")[0]).ToList();
        if(!flags.Contains("透视"))rows.Insert(1,"透视 关");
        if(!flags.Contains("彩稿"))rows.Insert(1,"彩稿 开");
        args[1]=String.Join(";",rows);
        if(args.Length>=3)Require(args[2]!="-"&&!String.IsNullOrWhiteSpace(args[2]),"请为 -Sheet 指定原图。纯文字场景请用 -Sketch。");
        return Sketch(args,true);
    }
    // Both entry points use the same manifest and the same checks. -Sketch is
    // for a single agent call; -Quick keeps the full machine-readable receipt.
    public static int Sketch(string[] args,bool sheet=false){
        Require(args.Length>=2&&args.Length<=4,"Use -Sketch 'plan' [image or -] [new-folder]");
        string img=args.Length>=3?args[2]:"";
        if(img=="-")img="";
        else if(String.IsNullOrEmpty(img)){
            var choices=Directory.EnumerateFiles(Directory.GetCurrentDirectory())
                .Where(p=>In(Path.GetExtension(p).ToLowerInvariant(),".png",".jpg",".jpeg")).Take(2).ToArray();
            Require(choices.Length<=1,"多张图片时请指定其中一张，或改用 batch.ps1。");
            if(choices.Length==1)img=choices[0];
        }
        if(img.Length>0){
            img=Path.GetFullPath(img);
            Require(File.Exists(img),"请确认原图路径。");
        }
        string root=Path.GetFullPath(args.Length>=4?args[3]:"sandbox").TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        Require(root.Length>3,"请使用一个新的输出目录。");
        string dir=root;
        for(int i=2;Directory.Exists(dir)||File.Exists(dir);i++){
            Require(i<=999,"请另选输出目录。");dir=root+"-"+i;
        }
        Directory.CreateDirectory(dir);
        string req=Path.Combine(dir,"request.json");
        WriteFile(req,Json(new J{{"image",img},{"plan",args[1]}}));
        return Run(new[]{"-Sketch",req},sheet);
    }
    bool verifySheet;
    static string Describe(J r,bool sheet){
        var receipt=new StringWriter();
        string file=S(r,"output");
        Require(S(r,"status")=="READY"&&new FileInfo(file).Length==Whole(r["bytes"])&&Hash(file)==S(r,"sha256"),"HTML integrity check failed.");
        receipt.WriteLine("READY | "+file);
        receipt.WriteLine("PASS | 离线网页已写入并核验。独立物件 "+r["placed"]+"，轮廓楼体 "+r["blocks"]+"，地名 "+r["labels"]+"，水域 "+r["waterPolygons"]+"，路线 "+r["routes"]+"，移动单位 "+r["actors"]+"。");
        if(r.ContainsKey("brief")){
            var brief=Map(r["brief"]);
            receipt.WriteLine("已显示名称 "+String.Join("、",(string[])brief["visibleLabels"]));
            receipt.WriteLine("按图估建 "+brief["approximated"]+"，补充道路 "+brief["paths"]+"，连片铺装 "+brief["pavingGroups"]+"。");
            var pins=(string[])brief["onlyLabels"];
            if(pins.Length>0)receipt.WriteLine("仅标位置 "+String.Join("、",pins)+"，已保留名称。");
            if(!sheet)receipt.WriteLine("首稿校验完成。交付下方离线网页，估算和仅标位置对象随链接说明。");
        }else if(r.ContainsKey("sketch")){
            var sk=Map(r["sketch"]);
            if(S(r,"modelsSummary")!="")receipt.WriteLine("细节模型 "+S(r,"modelsSummary"));
            if(S(r,"pointLabels")!="")receipt.WriteLine("点位标签（仅标注） "+S(r,"pointLabels"));
            receipt.WriteLine("课堂 "+(object.Equals(r["classroom"],true)?"开":"关")+"，配景 "+sk["decor"]+"，待核对 "+sk["unresolved"]+"。");
            if(r.ContainsKey("labelAssignments")){
                var matched=((List<J>)r["labelAssignments"]).Where(v=>Yes(v,"shown")).Select(v=>S(v,"name")+"("+((double[][])v["members"]).Length+"栋)");
                if(matched.Any())receipt.WriteLine("图上标注 "+String.Join("、",matched));
            }
            var boxes=((List<object>)sk["boxes"]).Take(20).Select(row=>{
                var xy=(object[])row;
                return xy[0]+"@"+Math.Round((D(xy[1])+D(xy[3]))/2)+","+Math.Round((D(xy[2])+D(xy[4]))/2);
            });
            if(boxes.Any())receipt.WriteLine("识别区域 "+String.Join(" ",boxes));
        }
        if(Whole(r["routes"])>0){
            receipt.WriteLine("路线起终点 "+Json(r["paths"])+" 匹配虚线 "+Json(r["dashes"]));
            if(r.ContainsKey("playRate"))receipt.WriteLine("播放倍率 "+r["playRate"]+"x");
        }
        if(r.ContainsKey("subjectAudit")){
            var summary=Map(r["subjectAudit"]);
            receipt.WriteLine("按指令核对主体几何 "+summary["present"]+"/"+summary["requested"]+"。仅核对声明的项目。");
        }
        if(r.ContainsKey("board")){
            var board=Map(r["board"]);
            receipt.WriteLine("沙盘 "+board["detected"]+"，"+(Yes(board,"editor")?"原生编辑":"课堂展示")+"，手绘输入不作实测量算。");
        }
        foreach(var note in ((List<string>)r["notes"]).Distinct().Take(!sheet&&r.ContainsKey("brief")?3:Int32.MaxValue))receipt.WriteLine("提示 "+note);
        if(sheet)receipt.WriteLine(Yes(r,"reviewSubject")?
            r.ContainsKey("subjectAudit")?"PASS | 网页已核验，存在遗漏或未确认的主体。交付时列明未完成项。":
            "PASS | 网页文件已核验。识图有遗漏风险，交付时必须说明上述漏建位置。无可靠依据不要补楼。":
            "PASS | 场景、网页结构、落盘内容和校验值已核对。按下方链接交付，附上估建与缺失项。");
        receipt.WriteLine("Delivery link: [index.html]("+file.Replace((char)92,'/').Replace("%","%25").Replace(" ","%20").Replace("#","%23").Replace("(","%28").Replace(")","%29")+")");
        return receipt.ToString().TrimEnd();
    }
    public static int Run(string[] args,bool sheet=false){
        Require(args.Length==2,"Use -Quick request.json in a new directory.");
        string request=Path.GetFullPath(args[1]),dir=Path.GetDirectoryName(request),outFile=Path.Combine(dir,"result.json");
        Require(File.Exists(request)&&!Directory.EnumerateFileSystemEntries(dir).Any(x=>!String.Equals(x,request,StringComparison.OrdinalIgnoreCase)),"Use a new directory with only request.json.");
        string message,response;
        try{
            var result=new QuickPlan{verifySheet=sheet}.Build(Read(request,1),dir);
            message=Json(result);
            response=args[0]=="-Sketch"?Describe(result,sheet):message;
        }catch(Exception e){
            var failure=Json(new J{{"status","BLOCKED"},{"reason",e.Message}});
            WriteFile(outFile,failure);
            Console.WriteLine(failure);
            return 2;
        }
        WriteFile(outFile,message);
        Console.WriteLine(response);
        return 0;
    }
 }
}
