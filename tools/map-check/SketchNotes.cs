// Optional separation of handwritten labels from the buildings they denote.
// The calling vision agent supplies the text; recognition is not an OCR guess.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    readonly List<string[]> captions=new List<string[]>(), masks=new List<string[]>();
    readonly List<Contour> built=new List<Contour>();
    readonly J labelOwners=new J();
    readonly List<string> wingLabels=new List<string>();
    readonly List<J> resolved=new List<J>();
    int columns=1,rows=1,inkTolerance,inkColour=-1;
    int HouseLimit {get{return Math.Min(512,48*columns*rows);}}
    static bool Annotation(string k){return In(k,"楼名","区名","字框","注线","分块","楼型");}
    void ParseAnnotations(string[][] ops){
        bool haveGrid=false;
        foreach(var q in ops.Where(v=>Annotation(v[0]))){
            string k=q[0];Require(sketch,"标注和分块需要草图 自动或课堂 自动。");
            if(k=="楼型"){
                Require(q.Length==3&&In(q[2],"圆顶","波拱","钟楼","普通"),"楼型 名称 圆顶/波拱/钟楼/普通");
                string label=Simple(q[1]);Require(label!="-"&&!motifs.ContainsKey(label),"请给楼型指定唯一楼名。");
                motifs[label]=q[2]=="圆顶"?"dome":q[2]=="波拱"?"wave":q[2]=="钟楼"?"clock":"plain";
            }else if(k=="分块"){
                Require(!haveGrid&&(q.Length==3||q.Length==5||q.Length==4&&q[3]=="黑笔"),"分块 列数 行数 [#建筑线色 容差] 只写一次");
                haveGrid=true;columns=Count(q,1,1,6);rows=Count(q,2,1,6);
                Require(columns*rows<=24,"一次至多 24 块。");
                if(q.Length==4)inkColour=-2;
                if(q.Length==5){
                    Require(System.Text.RegularExpressions.Regex.IsMatch(q[3],"^#[0-9A-Fa-f]{6}$"),"建筑线色用 #RRGGBB。");
                    inkColour=Convert.ToInt32(q[3].Substring(1),16);inkTolerance=Whole(Num(q,4,40,0,110));
                }
            }else if(k=="楼名"){
                Require(q.Length==4,"楼名 名 目标楼内X 目标楼内Y");
                X(q,2);X(q,3);captions.Add(q);
            }else{
                int i=k=="区名"?2:1;
                Require(q.Length==i+4,"区名 名 左 上 右 下，字框 左 上 右 下，注线 起X 起Y 终X 终Y。");
                double a=X(q,i),b=X(q,i+1),c=X(q,i+2),d=X(q,i+3);
                Require(k=="注线"?(a!=c||b!=d):(a<c&&b<d),"核对标注坐标。矩形按左上、右下给出。");
                if(k=="区名")captions.Add(q);else masks.Add(q);
            }
        }
    }
    // Operate on a bounded working tile. Never paint over the original or the route layer.
    void KeepPen(Bitmap image){
        int w=image.Width,h=image.Height;
        var b=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
        try{
            byte[] row=new byte[w*4];
            int r=inkColour>>16,g=inkColour>>8&255,blue=inkColour&255;
            for(int y=0;y<h;y++){
                IntPtr ptr=IntPtr.Add(b.Scan0,b.Stride*y);
                Marshal.Copy(ptr,row,0,row.Length);
                for(int i=0;i<row.Length;i+=4){
                    bool keep=Math.Abs(row[i]-blue)<=inkTolerance&&Math.Abs(row[i+1]-g)<=inkTolerance&&Math.Abs(row[i+2]-r)<=inkTolerance;
                    if(inkColour==-3)keep=HousePen(row[i+2],row[i+1],row[i],wallThreshold);
                    if(inkColour==-2){
                        int high=Math.Max(row[i],Math.Max(row[i+1],row[i+2]));
                        keep=high<108&&high-Math.Min(row[i],Math.Min(row[i+1],row[i+2]))<48;
                    }
                    row[i]=row[i+1]=row[i+2]=keep?(byte)0:(byte)255;
                }
                Marshal.Copy(row,0,ptr,row.Length);
            }
        }finally{image.UnlockBits(b);}
    }
    // A district's enclosing frame can otherwise swallow every enclosed building before classification.
    bool DistrictFrame(Contour c,int x,int y,int tw,int th,int w,int h){
        double l=(x*100.0+c.left*tw)/w,t=(y*100.0+c.top*th)/h;
        double r=(x*100.0+c.right*tw)/w,b=(y*100.0+c.bottom*th)/h;
        foreach(var m in captions){
            if(m[0]!="区名")continue;
            double u=X(m,2),v=X(m,3),p=X(m,4),q=X(m,5);
            double hit=Math.Max(0,Math.Min(p,r)-Math.Max(l,u))*Math.Max(0,Math.Min(q,b)-Math.Max(t,v));
            if(hit>.66*((r-l)*(b-t)+(p-u)*(q-v)-hit))return true;
        }
        return false;
    }
    IEnumerable<Contour> ReadPaper(Image src){
        bool districts=captions.Any(c=>c[0]=="区名");
        if(rows*columns==1&&inkColour==-1&&masks.Count==0)
            return Outlines(src,districts?(Func<Contour,bool>)(c=>DistrictFrame(c,0,0,1,1,1,1)):null,null,
                ReadPlanInk&&captions.Any(q=>q[0]=="楼名")?(Func<Contour,bool>)(c=>
                    captions.Any(q=>q[0]=="楼名"&&c.Encloses(X(q,2),X(q,3)))):null);
        int w=src.Width,h=src.Height;
        Require(w/columns>=64&&h/rows>=64,"分块太细，请减少行列。");
        int pad=(int)Math.Ceiling(Math.Min((double)w/columns,(double)h/rows)*.13);
        var all=new List<Contour>();
        for(int j=0;j<rows;j++)for(int i=0;i<columns;i++){
            int x0=(int)Math.Round(i*w/(double)columns),x1=(int)Math.Round((i+1)*w/(double)columns);
            int y0=(int)Math.Round(j*h/(double)rows),y1=(int)Math.Round((j+1)*h/(double)rows);
            int x=Math.Max(0,x0-pad),y=Math.Max(0,y0-pad),tw=Math.Min(w,x1+pad)-x,th=Math.Min(h,y1+pad)-y;
            Require((long)tw*th<=16000000,"单块超过 1600 万像素，请增加分块数量。");
            using(var tile=new Bitmap(tw,th,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(tile)){
                    g.Clear(System.Drawing.Color.White);
                    g.DrawImage(src,new Rectangle(0,0,tw,th),x,y,tw,th,GraphicsUnit.Pixel);
                    foreach(var m in masks){
                        float a=(float)(X(m,1)*w/100-x),b=(float)(X(m,2)*h/100-y),
                              c=(float)(X(m,3)*w/100-x),d=(float)(X(m,4)*h/100-y);
                        if(m[0]=="注线"){
                            float small=Math.Min(w,h);
                            using(var pen=new Pen(System.Drawing.Color.White,Math.Max(3,small*.005f)))g.DrawLine(pen,a,b,c,d);
                            // Mask the head as well as the shaft. The point must be inside the building.
                            float rad=(float)Math.Min(small*.011,.35*Math.Sqrt(Sq(a-c)+Sq(b-d)));
                            g.FillEllipse(Brushes.White,c-rad,d-rad,2*rad,2*rad);
                        }else g.FillRectangle(Brushes.White,a,b,c-a,d-b);
                    }
                }
                if(inkColour!=-1)KeepPen(tile);
                Func<Contour,bool> skip=null;
                if(districts)skip=c=>DistrictFrame(c,x,y,tw,th,w,h);
                var tips=masks.Where(m=>m[0]=="注线").Select(m=>new PointF(
                    (float)((X(m,3)*w*.01-x)/tw),(float)((X(m,4)*h*.01-y)/th))).ToArray();
                foreach(var a in Outlines(tile,skip,tips)){
                    // Border context is shared, but only the tile containing the centre may own a ring.
                    double u=x+a.X*tw/100,v=y+a.Y*th/100;
                    if(u<x0||u>=x1||v<y0||v>=y1)continue;
                    if((x>0&&a.left<.2)||(y>0&&a.top<.2)||(x+tw<w&&a.right>99.8)||(y+th<h&&a.bottom>99.8))continue;
                    foreach(var p in a.ring){p[0]=R((x*100.0+p[0]*tw)/w);p[1]=R((y*100.0+p[1]*th)/h);}
                    a.left=R((100.0*x+a.left*tw)/w);a.right=R((100.0*x+a.right*tw)/w);
                    a.top=R((100.0*y+a.top*th)/h);a.bottom=R((100.0*y+a.bottom*th)/h);
                    a.localArea=a.area;a.area*=((double)tw*th)/(w*(double)h);
                    all.Add(a);
                }
            }
        }
        return all;
    }
    // A leader can be offset from its estimated coordinates. Open the filled outline
    // at a small radius, retaining only the dominant core that contains the target.
    // Leave ambiguous, divided and heavily eroded buildings unchanged.
    static Contour PruneLeader(SumGrid filled,bool[] wall,int[] queue,int n,int pw,int ph,
        int w,int h,int l,int t,int sw,int sh,int radius,PointF tip){
        int dx=(int)(tip.X*w)-l+1,dy=(int)(tip.Y*h)-t+1;
        if(dx<0||dx>=pw||dy<0||dy>=ph||!wall[dy*pw+dx])return null;
        int pad=Math.Max(2,Math.Min(15,(int)Math.Round(.044*Math.Min(sw,sh))));
        int d=radius+pad,need=(2*d+1)*(2*d+1);
        var core=new bool[wall.Length];int inside=0;
        for(int i=0;i<n;i++){
            int id=queue[i];
            if(filled.Sum(id%pw,id/pw,d)==need){core[id]=true;inside++;}
        }
        if(inside<n*.36)return null;
        int biggest=0,best=-1;int[] tmp=new int[core.Length];
        for(int i=0;i<core.Length;i++)if(core[i]){
            int count=Grow(core,i,pw,ph,tmp);
            if(count>biggest){best=i;biggest=count;}
        }
        if(biggest<inside*.83||best<0)return null;
        // Reuse the original mask as a boundary. This pass can only remove ink.
        for(int i=0;i<n;i++){
            int id=queue[i];core[id]=filled.Sum(id%pw,id/pw,d)==need;
        }
        int m=Grow(core,best,pw,ph,tmp);
        var a=new int[core.Length];for(int i=0;i<m;i++)a[tmp[i]]=1;
        var sums=new SumGrid(a,pw);var clean=new bool[wall.Length];int kept=0;
        for(int i=0;i<n;i++){
            int id=queue[i];
            if(sums.Sum(id%pw,id/pw,pad)==0)continue;
            clean[id]=true;tmp[kept++]=id;
        }
        if(kept<n*.64||kept>=n||!clean[dy*pw+dx])return null;
        var c=MakeRing(clean,tmp,kept,pw,ph,w,h,l,t,sw,sh,radius,false);
        if(c==null||!c.Encloses(tip.X*100,tip.Y*100))return null;
        c.left=c.ring.Min(p=>p[0]);c.right=c.ring.Max(p=>p[0]);
        c.top=c.ring.Min(p=>p[1]);c.bottom=c.ring.Max(p=>p[1]);
        return c;
    }
    // Captions are resolved only against accepted, dry buildings. No nearest-neighbour
    // fallback: an unreadable arrow or empty group should be reviewed, not invented.
    static bool NamesFootprint(Contour c,string[] q){
        double x=X(q,2),y=X(q,3);
        return q[0]=="区名"?c.X>=x&&c.X<=X(q,4)&&c.Y>=y&&c.Y<=X(q,5):c.Encloses(x,y);
    }
    void BindCaptions(){
        if(captions.Count==0)return;
        var used=new HashSet<Contour>();
        foreach(var q in captions){
            bool group=q[0]=="区名";string name=Simple(q[1]);
            double x=X(q,2),y=X(q,3),r=group?X(q,4):x,b=group?X(q,5):y;
            var found=built.Where(a=>NamesFootprint(a,q)).ToList();
            string why=found.Count==0?"没有匹配的楼体":!group&&found.Count>1?"指向重叠楼体":
                !group&&used.Contains(found[0])?"同一栋楼已有名称":names.Contains(name)?"重名，请加编号":
                labels.Count>=24?"超出 24 个首页地名上限":name=="-"?"名称为空":"";
            double u=R((x+r)/2),v=R((y+b)/2);
            bool pin=colourBrief&&found.Count==0&&name!="-"&&!names.Contains(name)&&labels.Count<24;
            if(why==""){
                int owner=0;
                if(!group){
                    var house=found[0];used.Add(house);
                    double cx=(house.ring.Min(p=>p[0])+house.ring.Max(p=>p[0]))*.5;
                    double cy=(house.ring.Min(p=>p[1])+house.ring.Max(p=>p[1]))*.5;
                    owner=1+put.FindIndex(p=>ArtKind(p)=="屋"&&Math.Abs(D(p[1])-cx)<.002&&Math.Abs(D(p[2])-cy)<.002);
                    if(owner>0&&!house.Encloses(cx,cy))wingLabels.Add(name);
                }
                ApplyHint(owner,name);
                labelOwners[name]=owner;
                Label(name,u,v);
            }else if(pin){
                labelOwners[name]=0;Label(name,u,v);
                notes.Add(name+" 没有匹配的楼体，仅保留位置。");
                ((List<J>)briefInfo["regions"]).Add(new J{{"name",name},{"kind",q[0]},{"source","point-only"}});
            }else{unresolved++;notes.Add("标注待核对 "+name+" · "+why+"。");}
            resolved.Add(new J{{"name",name},{"kind",group?"area":"building"},{"anchor",new[]{u,v}},
                {"shown",why==""||pin},{"issue",why},{"members",found.Select(c=>new[]{c.left,c.top,c.right,c.bottom}).ToArray()}});
        }
    }
 }
}
