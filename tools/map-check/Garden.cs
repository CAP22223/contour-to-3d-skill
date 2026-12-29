// A bounded placement mask keeps optional planting away from user geometry.
// Placements use the ordinary kit editor and can be hidden, moved and saved.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class Diagram {
    // Ground detail is baked once, so the classroom renderer never redraws individual blades.
    // A narrow paved surround follows the source ring. Bake contact shade
    // once, with a width cap independent of the number of polygon vertices.
    void Paving(Bitmap surface){
        var path=new GraphicsPath();
        using(path)
        using(var g=Graphics.FromImage(surface))
        using(var line=new Pen(Color.FromArgb(53,77,89,51),1)){
            float unit=Math.Min(tw,th);
            line.LineJoin=LineJoin.Round;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            foreach(var shell in shells){
                var pts=new PointF[shell.Length/2];
                for(int j=0;j<pts.Length;j++)pts[j]=new PointF(shell[2*j]*tw/65535f,shell[2*j+1]*th/65535f);
                path.AddPolygon(pts);
            }
            line.Width=Math.Max(2,unit*.009f);g.DrawPath(line,path);
            line.Width*=.82f;line.Color=Color.FromArgb(173,218,207,176);g.DrawPath(line,path);
            line.Width*=.58f;line.Color=Color.FromArgb(64,106,85,65);g.DrawPath(line,path);
        }
    }
    void Lawn(Bitmap surface){
        if(A(doc,"water").Length+A(doc,"areas").Length>0)return;
        var rng=new Random(241);
        using(var g=Graphics.FromImage(surface))
        using(var straw=new Pen(Color.FromArgb(73,255,236,160),1.32f))
        using(var shade=new Pen(Color.FromArgb(56,43,92,48),1.35f)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int n=Math.Min(3800,tw*th/670);
            for(int k=0;k<n;k++){
                int x=rng.Next(tw),y=rng.Next(th);
                float h=(float)(1.2+2.7*rng.NextDouble());
                if(IsPaved((x+.5)/tw,(y+.5)/th))continue;
                if(k%3==0){g.DrawLine(shade,x-2,y,x,y-1); g.DrawLine(straw,x,y,x+1,y-h);}
                else{g.DrawLine(shade,x,y,x-1,y-h);g.DrawLine(straw,x+1,y,x+3,y-h*.74f);}
            }
        }
    }
    static void Promenade(Graphics g,PointF[] p,float w){
        using(var border=new Pen(Color.FromArgb(67,105,88,60),w*1.7f)){
            border.StartCap=border.EndCap=LineCap.Round;border.LineJoin=LineJoin.Round;
            g.DrawLines(border,p);
            border.Width=w*1.53f;border.Color=Color.FromArgb(245,232,212,172);g.DrawLines(border,p);
            border.Width=w*1.39f;border.Color=Color.FromArgb(232,194,161,117);g.DrawLines(border,p);
            foreach(var a in new[]{p.First(),p.Last()}){
                using(var lo=new SolidBrush(Color.FromArgb(170,160,126,83)))
                using(var hi=new SolidBrush(Color.FromArgb(249,244,220,169))){
                    g.FillEllipse(lo,a.X-w,a.Y-w,2*w,2*w);
                    g.FillEllipse(hi,a.X-.93f*w,a.Y-.93f*w,1.86f*w,1.86f*w);
                }
            }
            border.Width=Math.Max(.9f,w*.023f);border.Color=Color.FromArgb(120,126,92,61);
            float s=w;
            for(int k=1;k<p.Length;k++){
                var a=p[k-1];var b=p[k];float dx=b.X-a.X,dy=b.Y-a.Y;
                float len=(float)Math.Sqrt(dx*dx+dy*dy);
                if(len<.02f)continue;
                dx/=len;dy/=len;
                for(;s<len;s+=Math.Max(1,w*.35f)){
                    float x=a.X+s*dx,y=a.Y+s*dy;
                    g.DrawLine(border,x-.72f*w*dy,y+.72f*w*dx,x+.72f*w*dy,y-.72f*w*dx);
                }
                s-=len;
            }
        }
    }
    int understory;
    void Plant(){
        if(!planting||placed.Count>=106||shapes.Count>44||faces>=32000||width<20||depth<20)return;
        int count=shells.Count;
        bool town=count>=20;
        double dim=Math.Min(width,depth),unit=Math.Max(width,depth)/660;
        int w=(int)Math.Ceiling(width/unit),h=(int)Math.Ceiling(depth/unit);
        int target=town?Math.Min(68,28+count/3):Math.Max(0,32-placed.Count(p=>V(p,"decoration")!=null));
        if(!town)target=Math.Max(0,target-A(doc,"decorations").Length);
        if(target==0)return;
        using(var field=new Bitmap(w,h))
        using(var g=Graphics.FromImage(field)){
            var ink=Brushes.Black;
            g.Clear(Color.White);
            Func<double[][],PointF[]> px=r=>r.Select(p=>new PointF((float)(p[0]*w*.01),(float)(p[1]*h*.01))).ToArray();
            Action<PointF[],double> line=(p,r)=>{
                using(var pen=new Pen(Color.Black,(float)Math.Max(1,r/unit))){
                    pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLines(pen,p);
                }
            };
            Action<double,double,double> block=(x,y,r)=>g.FillEllipse(ink,(float)(x-r),(float)(y-r),(float)(2*r),(float)(2*r));
            foreach(var top in shells){
                int n=top.Length/2;var p=new PointF[n];
                for(int i=0;i<n;i++)p[i]=new PointF(top[2*i]*w/65535f,top[2*i+1]*h/65535f);
                g.FillPolygon(ink,p);
            }
            foreach(var k in new[]{"areas","water","decks","lines","beds","moves","plazas"}){
                foreach(var v in A(doc,k)){
                    if(k=="moves"){var m=Map(v);line(px(PathOf(m["path"],2)),Math.Max(dim*.055,D(m["size"])*1.7));continue;}
                    if(k=="plazas"){var r=Numbers(v);if(r.Length==4)g.FillEllipse(ink,(float)((r[0]-.5*r[2])*w*.01),(float)((r[1]-.5*r[3])*h*.01),(float)(r[2]*w*.01),(float)(r[3]*h*.01));continue;}
                    if(k=="lines"||k=="beds"){var a=ArrayOf(v);line(px(PathOf(a[2],2)),D(a[1])*1.14);continue;}
                    g.FillPolygon(ink,px(PathOf(k=="areas"?ArrayOf(v)[1]:v,3)));
                }
            }
            foreach(var p in labels)block(D(p["x"])*w,D(p["y"])*h,dim*.026/unit);
            foreach(var p in placed){
                double x=D(p["u"])*w,y=D(p["v"])*h,r=D(p["m"])/unit;
                var m=V(craft,Text(p["label"]));
                if(m!=null&&Text(ArrayOf(m)[0])=="屋"){
                    var s=ArrayOf(ArrayOf(m)[2]);
                    var ring=ArrayOf(s[0]).Select(q=>Numbers(q)).ToArray();
                    double angle=D(p["angle"])*Math.PI/180,d=Math.Cos(angle)*r,f=Math.Sin(angle)*r;
                    var poly=ring.Select(a=>new PointF((float)(x+a[0]*d-a[1]*f),(float)(y+a[0]*f+a[1]*d))).ToArray();
                    g.FillPolygon(ink,poly);
                    using(var pen=new Pen(Color.Black,(float)(dim*.044/unit)))g.DrawPolygon(pen,poly);
                }else block(x,y,r*.58);
            }
            g.Flush();
            // A summed occupancy table gives one constant-cost clearance query per candidate.
            int step0=w+1;
            var occ=new int[step0*(h+1)];
            var bits=field.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try{
                var row=new byte[4*w];
                for(int j=0;j<h;j++){
                    System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(bits.Scan0,bits.Stride*j),row,0,row.Length);
                    int sum=0;
                    for(int i=1;i<=w;i++){if(row[4*i-4]<200||IsPaved((i-.5)/w,(j+.5)/h))sum++;occ[(j+1)*step0+i]=occ[j*step0+i]+sum;}
                }
            }finally{field.UnlockBits(bits);}
            var sites=new List<double[]>();
            var kits=new Dictionary<string,int>();
            var rng=new Random(4817);
            for(int p=0;p<2000&&sites.Count<target&&placed.Count<112&&faces<33100;p++){
                double x=(.026+.948*rng.NextDouble())*w,y=(.04+.918*rng.NextDouble())*h;
                bool edge=y<h*.24||x<w*.13||x>w*.87,grove=town?(p%4==1||edge&&p%3==2):edge&&p%3!=2;
                double m=dim*(town?.030:.047)*(.78+.54*rng.NextDouble())*(grove?1.25:.91);
                if(!town&&y>h*.67)m*=.8;
                m=Math.Max(.3,Math.Min(m,480));
                double r=m*(grove?.61:.42)/unit+.65;
                if(!edge&&!town&&p<60&&x<w*.85&&x>w*.16)continue;
                int x0=(int)(x-r),y0=(int)(y-r),x1=(int)(x+r)+1,y1=(int)(y+r)+1;
                if(x-r<1||y-r<1||x1>=w||y1>=h)continue;
                if(occ[y1*step0+x1]-occ[y0*step0+x1]-occ[y1*step0+x0]+occ[y0*step0+x0]!=0)continue;
                if(sites.Any(q=>(q[0]-x)*(q[0]-x)+(q[1]-y)*(q[1]-y)<(q[2]+r)*(q[2]+r)))continue;
                if(Wet(100*x/w,100*y/h))continue;
                string type=grove?"林":"树",tint=(sites.Count%8==5&&!grove)?"金":p%3==0?"青":"绿";
                string tag=type+tint,modelName="配景"+tag;
                int id;
                if(!kits.TryGetValue(tag,out id)){
                    if(shapes.Count>=47||ids.ContainsKey(modelName))continue;
                    id=ids.Count;ids.Add(modelName,id);kits.Add(tag,id);
                    cost.Add(FinishCost[type]);
                    object profile=null;
#if CT3_FULL
                    if(Precision&&tint=="青")profile="cypress";
                    else if(Precision&&tint=="金")profile="broad";
#endif
                    string data="!"+Json(new J{{"kind","form"},{"name",modelName},{"size",m},{"site","land"},
                        {"parts","C木 0 0 2 .3 .3 4;E绿 0 0 5 2.8"},{"kit",new object[]{type,tint,profile}}});
                    shapes.Add(new J{{"id",id},{"name",modelName},{"data",data},{"bytes",utf8.GetByteCount(data)},
                        {"settings",Style(modelName,m,"fixed",0,20,25)}});
                }
                var st=Style(modelName,m,"fixed",tint=="青"?22:0,20,25);
                st["u"]=x/w;st["v"]=y/h;st["uid"]=placed.Count+1;st["label"]=modelName;st["decoration"]=true;
                sites.Add(new[]{x,y,r});placed.Add(st);faces+=cost[id];understory++;
            }
        }
    }
 }
}
