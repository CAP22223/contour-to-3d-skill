using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    J pigmentInfo;
    readonly Dictionary<Contour,byte> stains=new Dictionary<Contour,byte>();
    readonly List<Contour> plantMarks=new List<Contour>();
    bool SamePigment(Contour c,Contour s){
        if(!colourBrief||c==s)return true;
        byte a,b;
        return stains.TryGetValue(c,out a)&&stains.TryGetValue(s,out b)&&a==b;
    }
    void SelectTrees(string[] op,List<string[]> list,double x,double y){
        var seed=plantMarks.Where(c=>!c.used&&c.Near(x,y,1.4)).OrderBy(c=>Sq(x-c.X)+Sq(y-c.Y)).FirstOrDefault();
        if(seed==null){unresolved++;notes.Add("没有相符的树木色块，跳过批量配树。");return;}
        int n=0;
        foreach(var c in plantMarks.Where(c=>!c.used&&SamePigment(c,seed)&&Peer(c,seed,false)).OrderBy(c=>c==seed?0:1)){
            if(n>=24)break;
            if(!trace.Clear(c.X,c.Y)||shapes.Any(b=>b.Encloses(c.X,c.Y)))continue;
            c.used=true;
            double s=Num(op,5,Math.Max(.25,Math.Min(c.right-c.left,(c.bottom-c.top)*H/W)),.15,90);
            list.Add(new[]{"树",n++==0?op[2]:"-",Fmt(c.X),Fmt(c.Y),Fmt(s),"绿"});
            Record(c,"同类树");
        }
    }
    // Quantise chroma instead of pigment density. Keep light and dark blue strokes distinct
    // from neutral shadows and brown paper even when the pencil is very light.
    static byte PigHue(int r,int g,int b){
        int hi=Math.Max(r,Math.Max(g,b)),lo=Math.Min(r,Math.Min(g,b)),d=hi-lo;
        if(hi<47||d<19||d<hi*.115)return 0;
        if(hi==r){
            if(g-b>d*.70)return 3;
            if(g-b>d*.22)return 2;
            if(b-g>d*.35)return 8;
            return 1;
        }
        if(hi==g)return (byte)(b-r>d*.62?5:4);
        if(r-g>d*.21)return 8;
        return (byte)(g-r>d*.24?6:7);
    }
    // A thin band of paint may trace as an open U instead of the whole building.
    // Match only named single-building boxes, using the existing colour pass.
    readonly HashSet<Contour> outlinedSites=new HashSet<Contour>();
    static bool HasPaperCentre(Contour c,byte[] hue,byte[] grey,int w,int h){
        if(c.left<0||c.top<0||c.right>100||c.bottom>100)return false;
        double x=c.left*(w-1)/100,y=c.top*(h-1)/100;
        double dx=(c.right-c.left)*(w-1)/100,dy=(c.bottom-c.top)*(h-1)/100;
        if(dx<16||dy<16)return false;
        const int steps=16;
        int empty=0;
        var sides=new int[4];
        for(int i=0;i<steps;i++){
            double t=.15+.70*(i+.5)/steps;
            int u=(int)Math.Round(x+t*dx),v=(int)Math.Round(y+t*dy);
            for(int j=0;j<steps;j++){
                int k=v*w+(int)Math.Round(x+(.18+.64*(j+.5)/steps)*dx);
                if(hue[k]==0&&grey[k]>185)empty++;
            }
            for(int side=0;side<4;side++){
                bool horizontal=side<2;
                double length=horizontal?dy:dx;
                double edge=(horizontal?y:x)+(side%2)*length;
                int radius=(int)Math.Min(12,Math.Ceiling(.14*length));
                int last=Math.Min((horizontal?h:w)-1,(int)Math.Round(edge)+radius);
                for(int z=Math.Max(0,(int)Math.Round(edge)-radius);z<=last;z++){
                    int k=horizontal?z*w+u:v*w+z;
                    if(hue[k]!=0&&grey[k]<220){sides[side]++;break;}
                }
            }
        }
        return empty>=steps*steps*.55&&sides.Min()>=steps*.75;
    }
    void ReadPigment(Image src,string[][] ops){
        int w=(int)Math.Round(560.0*src.Width/Math.Max(src.Width,src.Height)),h=(int)Math.Round(560.0*src.Height/Math.Max(src.Width,src.Height));
        int N=w*h,unit=Math.Min(w,h);
        byte[] hue=new byte[N],col=new byte[N],grey=new byte[N],cool=new byte[N];
        byte[] tone=ReadGroundInk&&unit>=96?new byte[N]:null;
        bool channels=tone!=null&&boardMode!=null&&Op(ops,"水面","自动")!="关"&&
            (ops.Any(a=>a[0]=="水框")||hints2d.Any(a=>a[0]=="水线"));
        byte[] threadInk=channels?new byte[N]:null;
        var originalWater=trace.Water.ToArray();
        byte[] tint=Op(ops,"水面","自动")!="关"||ops.Any(a=>a[0]=="水框"&&a.Length<=6)?new byte[N]:null;
        int[] paper=InkPage(ops)&&unit>=96?new int[(w/2)*(h/2)]:null;
        using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(bmp)){g.Clear(System.Drawing.Color.White);g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;g.DrawImage(src,0,0,w,h);}
            var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{
                byte[] buf=new byte[w*4];
                // Estimate paper cast on sparse, warm or cool pages using neutral midtones only.
                int[] cast=new int[89*89];int peak=0,mode=0,midtones=0;
                for(int y=1;y<h;y+=3){
                    Marshal.Copy(IntPtr.Add(bits.Scan0,bits.Stride*y),buf,0,buf.Length);
                    for(int i=0;i<w;i+=3){
                        int g=buf[i*4+1],r=buf[i*4+2]-g,b=buf[i*4]-g;
                        if(g>85&&g<242&&Math.Abs(r)<=42&&Math.Abs(b)<=42){
                            midtones++;
                            int idx=44+r+(44+b)*89;
                            if(++cast[idx]>peak){peak=cast[idx];mode=idx;}
                        }
                    }
                }
                int cr=0,cb=0;
                if(peak>midtones*.017&&midtones>N*.05){
                    cr=mode%89-44;cb=mode/89-44;
                    if(Math.Abs(cr-cb)<12||Math.Abs(cr-cb)>40){cr=0;cb=0;}
                }
                for(int y=0;y<h;y++){
                    Marshal.Copy(IntPtr.Add(bits.Scan0,bits.Stride*y),buf,0,buf.Length);
                    for(int i=0;i<w;i++){
                        int z=i*4,g=buf[z+1],r=buf[z+2],b=buf[z];
                        if(paper!=null&&(y&1)==1&&(i&1)==1)
                            paper[(y/2)*(w/2)+i/2]=(r<<16)|(g<<8)|b;
                        int ratio=Math.Min(170,Math.Min(g,Math.Max(0,251-g)*5));
                        hue[y*w+i]=PigHue(r-cr*ratio/170,g,b-cb*ratio/170);
                        grey[y*w+i]=(byte)((r+g*2+b)/4);
                        if(tone!=null)tone[y*w+i]=(byte)((Math.Max(r,Math.Max(b,g))-Math.Min(r,Math.Min(g,b))<=22?1:0)|
                            (r>=g-4&&g>=b-5&&r-b>=4?2:0)|
                            (g>=74&&b>=70&&g-r>25&&b-r>23&&Math.Abs(b-g)*100<58*Math.Max(g-r,b-r)?4:0));
                        if(tint!=null&&b>=96&&b>=g&&g-r>=6&&b-r>=12)
                            tint[y*w+i]=(byte)(b-r>=23&&g-r>=15&&b-g>=2?(b-r>=60&&b-g>=25?4:b-r>=40?3:2):1);
                        else if(tint!=null&&b>=96&&g>b&&b-r>=25&&(g-b)*3<g-r)
                            tint[y*w+i]=5; // turquoise ink, not yellow-green vegetation
                        // Low chroma under the outline can join stronger ink,
                        // but does not seed a water area by itself.
                        if(threadInk!=null&&b>=55&&b>=g-5&&g-r>=3&&b-r>=7)
                            threadInk[y*w+i]=(byte)(b-r>=16&&g-r>=10?2:1);
                        if(b>=r-4&&b>=g-4)cool[y*w+i]=1;
                    }
                }
            }finally{bmp.UnlockBits(bits);}
        }
        // Voting joins pencil hatching across one-pixel gaps. It also removes thin lines.
        int[] votes=new int[9];
        for(int y=2;y<h-2;y++)for(int x=2;x<w-2;x++){
            Array.Clear(votes,0,9);int i=x+y*w;
            for(int j=-2;j<=2;j++)for(int k=-2;k<=2;k++)votes[hue[i+j*w+k]]++;
            int best=0,n=10;
            for(int j=1;j<9;j++)if(votes[j]>n){best=j;n=votes[j];}
            col[i]=(byte)best;
        }
        var types=new string[9];int swatches=0;
        foreach(var a in ops.Where(p=>p[0]=="色样")){
            Require(a.Length==4&&In(a[1],"楼","绿地","树","水","忽略","路"),"色样 楼/绿地/树/水/路/忽略 X Y");
            int x=(int)R(X(a,2)*(w-1)*.01),y=(int)R(X(a,3)*(h-1)*.01);
            byte shade=col[y*w+x];if(shade==0)shade=hue[y*w+x];
            if(shade>0){
                if(types[shade]!=null&&types[shade]!=a[1]){types[shade]="mixed";notes.Add("相近色样表示不同用途，改用局部框判断。");}
                else types[shade]=a[1];
                swatches++;
            }else notes.Add("色样过淡，未指定颜色用途。");
        }
        bool[] used=new bool[N];
        int[] queue=new int[N],step={1,-1,w,-w};
        var pitches=new List<Contour>();
        var largeRoofs=new List<Contour>();
        var areas=new List<Contour>();int passes=0,ground=0;
        for(int i=2*w;i<N-2*w;i++){
            byte v=col[i];if(v==0||used[i])continue;
            int l=w,t=h,r=0,b=0,n=1;
            queue[0]=i;used[i]=true;
            for(int j=0;j<n;j++){
                int q=queue[j],x=q%w,y=q/w;
                if(x<l)l=x;if(x>r)r=x;if(y<t)t=y;if(y>b)b=y;
                foreach(int off in step)if(!used[q+off]&&col[q+off]==v){used[q+off]=true;queue[n++]=q+off;}
            }
            int dx=r-l+1,dy=b-t+1;
            double factor=(double)n/(dx*dy),a0=(double)n/N;
            string kind=types[v]==null||types[v]=="mixed"?(v==4?"绿地":"楼"):types[v];
            if(kind=="忽略"||kind=="路"||dx<unit*.014||dy<unit*.014||n<Math.Max(30,N*.00025)||n>N*.28||factor<.30||++passes>512)continue;
            if(kind=="楼"&&(Math.Max(dx,dy)>6*Math.Min(dx,dy)||dx>w*.50||dy>h*.59||factor<.40||a0<.00064&&factor<.5))continue;
            if(kind=="楼"&&a0>.088&&(a0>.16||factor<.80||!InkPage(ops)||
                WallSides(col,grey,v,w,l,t,dx,dy,80)<3))continue;
            int tw=dx+2,th=dy+2;
            var mask=new bool[tw*th];var pix=new int[tw*th];
            for(int j=0;j<n;j++){int z=queue[j];int u=(z/w-t+1)*tw+(z%w-l+1);mask[u]=true;}
            // Resolve diagonal self touches. TraceRoof requires one outgoing edge per corner.
            for(int y=1;y<dy;y++)for(int x=1;x<dx;x++){
                int u=x+y*tw;
                if(mask[u]==mask[u+tw+1]&&mask[u+1]==mask[u+tw]&&mask[u]!=mask[u+1])mask[mask[u]?u+1:u]=true;
            }
            int count=0;
            for(int j=0;j<mask.Length;j++)if(mask[j])pix[count++]=j;
            var c=MakeRing(mask,pix,count,tw,th,w,h,l,t,dx,dy,0,false);
            if(c==null)continue;
            c.localArea=Math.Max(c.area,.002);
            if(masks.Any(q=>q[0]=="字框"&&c.X>=X(q,1)&&c.X<=X(q,3)&&c.Y>=X(q,2)&&c.Y<=X(q,4)))continue;
            if(ops.Any(q=>q[0]=="忽略框"&&(q.Length==5||q.Length==6)&&c.X>=X(q,q.Length-4)&&c.X<=X(q,q.Length-2)&&c.Y>=X(q,q.Length-3)&&c.Y<=X(q,q.Length-1)))continue;
            if((kind=="绿地"||kind=="树")&&a0<.006&&factor>.38){
                stains[c]=v;plantMarks.Add(c);
            }
            if(kind=="树")continue;
            if(kind=="绿地"||kind=="水"){
                if(kind=="绿地"&&a0>.007&&a0<.19&&factor>.54&&pitches.Count<8){
                    var pitch=FindPitch(col,grey,w,h,l,t,dx,dy);
                    if(pitch!=null)pitches.Add(pitch);
                }
                if(types[v]!=null)shapes.RemoveAll(a=>BriefOverlap(a,c)/BriefSize(a)>.75);
                if(kind=="绿地"&&a0>.0035&&paintedAreas.Count<18){paintedAreas.Add(new object[]{"#98BE74",c.ring});ground++;}
                if(kind=="水"&&Op(ops,"水面","自动")!="关"&&a0>.003&&trace.Water.Count<24)trace.Water.Add(c.ring);
                continue;
            }
            if(shapes.Any(z=>SameSite(c,z))||areas.Any(z=>SameSite(c,z)))continue;
            stains[c]=v;
            if(a0>.088)largeRoofs.Add(c);else areas.Add(c);
        }
        int cap=Math.Max(0,HouseLimit-shapes.Count);
        int tail=shapes.Count;
        shapes.AddRange(areas.OrderByDescending(z=>z.area).Take(cap));
        oblique=ObliqueSheet(ops);
        // Extra-large fills can be open spaces. Only infer a missing hall
        // when another distinct, smaller roof confirms the same pigment.
        // A provided footprint has priority. Work independently of scan order.
        if(!oblique)foreach(var a in largeRoofs){
            if(shapes.Count>=HouseLimit)break;
            if(!areas.Any(z=>stains[z]==stains[a]&&z.area>.008&&z.area<=.048))continue;
            if(RoofHintAt(a,ops,false))continue;
            shapes.Insert(tail,a);
        }
        pigmentInfo=new J{{"candidates",passes},{"accepted",shapes.Count-tail},{"swatches",swatches},{"green",ground}};
        RecoverFills(col,grey,cool,w,h,types,ops);
        ReadGraphics(hue,grey,w,h,types,ops);
        if(!oblique&&InkPage(ops)&&shapes.Count>0){
            MarkRibbonParts(col,w,h,types,used,queue,step,cool);
            ReadGroundGaps(col,hue,grey,w,h,types,queue,step,cool,ops);
        }
        if(!oblique&&paper!=null){
            FindSheet(paper,w/2,h/2,queue,cool);
            RestoreSheetInk(hue,grey,w,h,queue,used,types,ops);
        }
        if(!oblique&&ops.Any(q=>q.Length==6&&q[0]=="楼框"&&q[1]!="-"))
            foreach(var c in shapes)
                if(c.ring!=null&&RoofArea(c.ring)<BriefSize(c)*.5&&!c.Encloses(c.X,c.Y)&&HasPaperCentre(c,hue,grey,w,h))
                    outlinedSites.Add(c);
        if(!oblique&&InkPage(ops))foreach(var pitch in pitches)AddPitch(pitch,ops,col,w,h);
        if(ReadPlanInk){
            linkInk=hue;linkW=w;linkH=h;
            ReadRoofSupport(ops,hue,grey,w,h);
        }
        if(tint!=null)ReadShorelines(tint,hue,grey,types,w,h,ops,originalWater,tone);
        if(tone!=null){
            FindBands(grey,tone,w,h,ops);
            if(ReadPlanInk)ReadSmallRoofs(grey,tone,w,h,ops);
        }
        if(ReadGroundInk)ResolveAnchors(ops,grey,threadInk,hue,types,w,h,queue);
        if(ReadPlanInk&&InkPage(ops)){
            foreach(var q in ops.Where(p=>p[0]=="楼框"&&p.Length==6&&p[1]!="-").Take(96)){
                var guess=RegionBounds(q,2);
                if(guess==null||roofSupport.ContainsKey(q))continue;
                var fit=LocalPaint(guess,col,grey,w,h,types);
                if(fit!=null)patchRoofs[q]=fit;
            }
        }
    }
 }
}
