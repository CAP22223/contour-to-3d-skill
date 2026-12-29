// Relative, uncalibrated sketch relief. Project a few nested ink bands onto the
// existing hill vocabulary so -Sandbox replay and offline rendering stay unchanged.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    J reliefInfo;
    bool contourActive;
    void ReadSketchRelief(Image src,string[][] ops){
        string mode=Op(ops,"等高线","自动");
        Require(In(mode,"开","关","自动"),"等高线 开/关/自动");
        if(mode=="关"||ops.Any(a=>In(a[0],"地形","地貌","坡","山脊","台地","河谷")))return;
        int w,h;
        bool[] mono;
        var ink=ReliefInk(src,mode=="开",out w,out h,out mono);
        if(w<60||h<60)return;
        if(!FitRelief(ink,w,h,false)&&mono!=null)FitRelief(mono,w,h,true);
        contourActive=hills.Count!=0;
        if(contourActive){
            if(ops.Any(a=>a[0]=="线高"||a[0]=="点高")){
                levelInk=(string)reliefInfo["source"]=="warm"?ink:mono;
                levelW=w;levelH=h;
            }
            notes.Add("按套叠线向内升高，地形仅示意相对起伏。");
        }
        else if(mode=="开")notes.Add("未识别可靠的套叠等高线，未自动加坡。");
    }
    static bool[] ReliefInk(Image src,bool grey,out int w,out int h,out bool[] mono){
        double f=Math.Min(1,640.0/Math.Max(src.Width,src.Height));
        w=Math.Max(1,(int)Math.Round(src.Width*f));h=Math.Max(1,(int)Math.Round(src.Height*f));
        bool[] warm=new bool[w*h];mono=grey?new bool[w*h]:null;
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b)){
                g.Clear(System.Drawing.Color.White);
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.DrawImage(src,0,0,w,h);
            }
            var data=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,b.PixelFormat);
            try{
                byte[] row=new byte[4*w];
                for(int y=0;y<h;y++){
                    Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                    for(int i=0;i<row.Length;i+=4){
                        int blue=row[i],green=row[i+1],red=row[i+2],j=y*w+i/4;
                        warm[j]=red-blue>=26&&red-green>=9&&green+4>=blue&&blue<217;
                        if(grey)mono[j]=Math.Max(red,Math.Max(green,blue))<182&&
                            Math.Max(Math.Abs(red-blue),Math.Abs(red-green))<29;
                    }
                }
            }finally{b.UnlockBits(data);}
        }
        return warm;
    }
    // Ignore labels, fills, through-lines and repeated rectangular buildings.
    // Only keep angular fragments in colour if they could be parts of a curve.
    static bool CleanBands(bool[] ink,int w,int h,bool mono){
        int side=Math.Min(w,h),total=ink.Count(p=>p);
        if(total<side||total>ink.Length*(mono ? .28 : .18))return false;
        var q=new int[ink.Length];var kept=new bool[ink.Length];
        int span=0;
        double axisX=0,axisY=0;
        for(int i=0;i<ink.Length;i++){
            if(!ink[i])continue;
            int n=1,l=w,r=0,t=h,b=0;ink[i]=false;q[0]=i;
            for(int k=0;k<n;k++){
                int x=q[k]%w,y=q[k]/w;
                l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                for(int j=Math.Max(0,y-1);j<=Math.Min(h-1,y+1);j++)
                for(int a=Math.Max(0,x-1);a<=Math.Min(w-1,x+1);a++){
                    int u=j*w+a;if(ink[u]){ink[u]=false;q[n++]=u;}
                }
            }
            int dx=r-l+1,dy=b-t+1;
            if(Math.Max(dx,dy)<side*.042||n>dx*dy*.62)continue;
            if(l<2&&r>=w-2||t<2&&b>=h-2)continue;
            if(mono&&(Math.Min(dx,dy)<side*.075||n<(dx+dy)*.68))continue;
            int corners=0;
            double sx=0,sy=0,xx=0,yy=0,xy=0;
            for(int j=0;j<n;j++){
                int x=q[j]%w,y=q[j]/w;
                sx+=x;sy+=y;xx+=x*x;yy+=y*y;xy+=x*y;
                if(Math.Min(x-l,r-x)<.095*dx&&Math.Min(y-t,b-y)<.095*dy)
                    corners|=1<<((x-l>dx/2?1:0)+(y-t>dy/2?2:0));
            }
            if(corners==15)continue;
            xx-=sx*sx/n;yy-=sy*sy/n;xy-=sx*sy/n;
            int reach=Math.Max(dx,dy);
            axisX+=reach*(xx-yy)/(xx+yy);
            axisY+=reach*2*xy/(xx+yy);
            span+=reach;
            for(int j=0;j<n;j++)kept[q[j]]=true;
        }
        // An almost uniform line direction indicates hatching or parallel paths.
        if(span<side*.45||axisX*axisX+axisY*axisY>Sq(span*.9))return false;
        Array.Copy(kept,ink,ink.Length);
        return true;
    }
    // Lower angular quantiles bridge short occlusions without closing arbitrary
    // gaps across streets. A single stroke or a solid patch is not a hillside.
    static int[][] SightLines(int extent,int N){
        var directions=new int[N][];
        for(int i=0;i<N;i++){
            double a=Math.PI*2*i/N,cs=Math.Cos(a),sn=Math.Sin(a),d=Math.Max(Math.Abs(cs),Math.Abs(sn));
            var p=directions[i]=new int[extent*2];
            for(int j=1;j<extent;j++){p[2*j]=(int)Math.Round(j*cs/d);p[2*j+1]=(int)Math.Round(j*sn/d);}
        }
        return directions;
    }
    static void CrossingsByDirection(bool[] ink,int w,int h,int u,int v,int[][] directions,int[] count){
        for(int k=0;k<directions.Length;k++){
            int n=0,last=-3;
            var ray=directions[k];
            for(int s=0;s<ray.Length/2;s++){
                int x=u+ray[s*2],y=v+ray[s*2+1];
                if((uint)x>=w||(uint)y>=h)break;
                if(ink[y*w+x]){if(s-last>2)n++;last=s;}
            }
            count[k]=n;
        }
        Array.Sort(count);
    }
    static double[] BandDepth(bool[] ink,int w,int h,int cols,int rows,bool grey){
        const int N=16;
        var directions=SightLines(Math.Max(w,h),N);
        var vals=new double[cols*rows];var count=new int[N];
        for(int i=0;i<vals.Length;i++){
            int u=(i%cols)*(w-1)/(cols-1),v=(i/cols)*(h-1)/(rows-1);
            CrossingsByDirection(ink,w,h,u,v,directions,count);
            // A cell touching a band lies midway between the two levels.
            double value=(count[1]+count[2]+count[3]+count[4])*.25-(ink[v*w+u] ? .5 : 0);
            vals[i]=Clamp(value,0,12);
        }
        if(vals.Count(z=>z>=1.65)<Math.Max(6,vals.Length*(grey ? .012 : .004))||
           vals.Count(z=>z>=.9)<vals.Length*.025)return null;
        // Smooth the relative gradation before fitting, to avoid terraces.
        var tmp=new double[vals.Length];
        for(int k=0;k<4;k++){
            for(int i=0;i<vals.Length;i++){
                int x=i%cols,y=i/cols;
                tmp[i]=.5*vals[i]+.125*(vals[x==0?i:i-1]+vals[x+1==cols?i:i+1]+
                      vals[y==0?i:i-cols]+vals[y+1==rows?i:i+cols]);
            }
            var v=tmp;tmp=vals;vals=v;
        }
        return vals;
    }
    sealed class ReliefBasis {
        public double x,y,r,norm,weight;
        public float[] z;
        public double Dot(double[] f){
            double s=0;
            for(int i=0;i<z.Length;i++)s+=z[i]*f[i];
            return s;
        }
    }
    bool FitRelief(bool[] ink,int w,int h,bool mono){
        if(!CleanBands(ink,w,h,mono))return false;
        double size=100*H/W,shorter=Math.Min(100,size);
        int nx=1+Math.Max(12,(int)Math.Round(54*W/Math.Max(W,H))),
            ny=1+Math.Max(12,(int)Math.Round(54*H/Math.Max(W,H)));
        var err=BandDepth(ink,w,h,nx,ny,mono);
        if(err==null)return false;
        double peak=err.Max();
        if(peak<1.55)return false;
        // A compact positive fit, with no pits and no dependency on matrix libraries.
        var atoms=new List<ReliefBasis>();
        for(double r=shorter*.14;r<=Math.Min(150,shorter*1.45);r*=1.55){
            int cols=(int)Math.Ceiling(100/r*1.65),rows=(int)Math.Ceiling(size/r*1.65);
            for(int b=0;b<rows;b++)for(int a=0;a<cols;a++){
                var c=new ReliefBasis{x=(a+.5)*100/cols,y=(b+.5)*100/rows,r=r,z=new float[err.Length]};
                for(int i=0;i<err.Length;i++){
                    double x=(i%nx)*100.0/(nx-1)-c.x,y=((i/nx)*100.0/(ny-1)-c.y)*size*.01;
                    float z=c.z[i]=(float)Sq(Math.Max(0,1-(x*x+y*y)/(r*r)));c.norm+=z*z;
                }
                if(c.norm>.1&&c.Dot(err)>0)atoms.Add(c);
            }
        }
        var picked=new List<ReliefBasis>();
        double total=err.Sum(z=>z*z);
        for(int n=0;n<32;n++){
            ReliefBasis best=null;double score=total*.00035;
            foreach(var c in atoms){
                double s=c.Dot(err);
                if(s>0&&s*s>score*c.norm){score=s*s/c.norm;best=c;}
            }
            if(best==null)break;
            picked.Add(best);atoms.Remove(best);
            for(int turn=0;turn<3;turn++)for(int t=picked.Count-1;t>=0;t--){
                var c=picked[t];double change=Math.Max(-c.weight,c.Dot(err)/c.norm);
                c.weight+=change;
                for(int i=0;i<err.Length;i++)err[i]-=c.z[i]*change;
            }
        }
        double stride=Math.Min(.042,.153/peak)*Math.Min(W,H);
        foreach(var c in picked.Where(a=>a.weight>.015))
            hills.Add(new[]{R(c.x),R(c.y),R(c.r),R(c.weight*stride)});
        if(hills.Count==0)return false;
        reliefInfo=new J{{"source",mono?"monochrome":"warm"},{"relative",true},
            {"components",hills.Count},{"bandDepth",R(peak)},{"fitError",R(Math.Sqrt(err.Sum(z=>z*z)/total))}};
        return true;
    }
 }
}