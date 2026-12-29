// A temporary low-resolution mask, baked into the ordinary ground texture.
// No meshes, new browser controls, network requests or runtime passes.
using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
partial class Admission {
 sealed partial class Diagram {
    byte[] pavingMask;
    int pwGround,phGround;
    bool IsPaved(double u,double v){
        if(pavingMask==null)return false;
        int x=(int)Math.Min(pwGround-1,Math.Max(0,u*pwGround)),y=(int)Math.Min(phGround-1,Math.Max(0,v*phGround));
        return pavingMask[y*pwGround+x]>0;
    }
    void PreparePaving(Image original,Bitmap plan){
        if(!paper||!doc.ContainsKey("pavement")||original==null)return;
        var option=ArrayOf(doc["pavement"]);
        Require(option.Length==2||option.Length==4,"Expected paving style and outlines.");
        string material=Text(option[0]);
        int m=material=="水泥"?1:material=="石砖"||material=="砖石"?2:material=="红砖"?3:0;
        double scale=384.0/Math.Max(tw,th);
        int w=pwGround=(int)Math.Round(tw*scale),h=phGround=(int)Math.Round(th*scale);
        int size=Math.Min(w,h);
        var sites=new List<PointF[]>();
        foreach(var shell in shells){
            var ring=new PointF[shell.Length/2];
            for(int j=0;j<ring.Length;j++)ring[j]=new PointF(shell[2*j]*(w-1)/65535f,shell[2*j+1]*(h-1)/65535f);
            sites.Add(ring);
        }
        var features=ArrayOf(option[1]);
        Require(features.Length<=128,"Too many paving footprints.");
        foreach(var f in features){
            var poly=PathOf(f,3);
            sites.Add(poly.Select(p=>new PointF((float)(p[0]*(w-1)*.01),(float)(p[1]*(h-1)*.01))).ToArray());
        }
        if(sites.Count==0&&(option.Length==2||ArrayOf(option[3]).Length==0))return;
        int count=w*h;
        var mask=new byte[count*4];var pixels=new byte[count*4];
        using(var canvas=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(canvas))
            using(var rim=new Pen(Color.Silver))
            using(var outside=new Pen(Color.Gray)){
                g.Clear(Color.Black);rim.LineJoin=outside.LineJoin=LineJoin.Round;
                outside.Width=size*.112f;
                foreach(var ring in sites)g.DrawPolygon(outside,ring);
                foreach(var ring in sites){
                    float extent=Math.Min(ring.Max(p=>p.X)-ring.Min(p=>p.X),ring.Max(p=>p.Y)-ring.Min(p=>p.Y));
                    rim.Width=Math.Max(3,Math.Min(size*.061f,size*.023f+extent*.30f));
                    g.DrawPolygon(rim,ring);
                }
                foreach(var ring in sites)g.FillPolygon(Brushes.White,ring);
            }
            var rect=new Rectangle(0,0,w,h);
            var data=canvas.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{Marshal.Copy(data.Scan0,mask,0,mask.Length);}finally{canvas.UnlockBits(data);}
            using(var g=Graphics.FromImage(canvas)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(original,0,0,w,h);}
            data=canvas.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{Marshal.Copy(data.Scan0,pixels,0,pixels.Length);}finally{canvas.UnlockBits(data);}
        }
        // Integral sums only sample material outside walls. Grass, stream and
        // sports areas drawn explicitly in the plan are composited separately.
        int stride=w+1;
        int[] cover=new int[stride*(h+1)],green=new int[cover.Length],warm=new int[cover.Length],gray=new int[cover.Length];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int j=(y*w+x)*4,i=(y+1)*stride+x+1,r=pixels[j+2],g=pixels[j+1],b=pixels[j];
            bool outside=mask[j]<255;
            cover[i]=cover[i-1]+cover[i-stride]-cover[i-stride-1]+(mask[j]>=192?1:0);
            green[i]=green[i-1]+green[i-stride]-green[i-stride-1]+(outside&&g-r>10&&g-b>11?1:0);
            gray[i]=gray[i-1]+gray[i-stride]-gray[i-stride-1]+(outside&&g>=110&&g<198&&Math.Abs(g-r)<10&&Math.Abs(g-b)<11?1:0);
            warm[i]=warm[i-1]+warm[i-stride]-warm[i-stride-1]+(outside&&r>109&&r-g>24&&g-b>=9&&r-b<124?1:0);
        }
        byte[] greens=new byte[count];
        pavingMask=new byte[count];int radius=Math.Max(3,(int)(size*.037));
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int k=x+w*y,edge=mask[k*4];

            int x0=Math.Max(0,x-radius),x1=Math.Min(w,x+radius+1),y0=Math.Max(0,y-radius),y1=Math.Min(h,y+radius+1);
            int area=(x1-x0)*(y1-y0),a=y0*stride+x0,b=y0*stride+x1,c=y1*stride+x0,d=y1*stride+x1;
            int filled=cover[a]+cover[d]-cover[b]-cover[c];
            int grass=green[a]+green[d]-green[b]-green[c];
            int cold=gray[a]+gray[d]-gray[b]-gray[c];
            int rust=warm[a]+warm[d]-warm[b]-warm[c];
            if(edge<255&&grass>area*.22){
                // Keep local foliage. Do not grow a lawn several metres beyond
                // a recorded plant bed when the neighbouring paper is neutral.
                int p=k*4;
                if(grass>area*.54||pixels[p+1]>pixels[p+2]+6&&pixels[p+1]>pixels[p]+7){
                    greens[k]=1;continue;
                }
            }
            if(edge==0)continue;
            if(edge<192&&(filled<area*.14||filled<area*.36&&cold<area*.46&&rust<area*.45))continue;
            // Avoid assigning a real material to ambiguous white paper.
            pavingMask[k]=(byte)(m>0?m:rust>area*.38?3:cold>area*.23?1:2);
        }
        // Use one finish per connected apron. Small marks at a facade are not
        // evidence of a separate patch of brick or cement.
        if(m!=0){if(option.Length==4)MergeSites(plan,sites,mask,greens,option,m);return;}
        var queue=new int[count];
        int[] jumps={-w,w,-1,1};
        for(int start=0;start<count;start++){
            if(pavingMask[start]==0||pavingMask[start]>3)continue;
            int n=1,neutral=0,brick=0;
            queue[0]=start;pavingMask[start]+=8;
            for(int j=0;j<n;j++){
                int k=queue[j];
                if(pavingMask[k]==9)neutral++;
                if(pavingMask[k]==11)brick++;
                foreach(int jump in jumps){
                    int q=k+jump;
                    if(q<0||q>=count||pavingMask[q]==0||pavingMask[q]>3)continue;
                    if(jump==-1&&k%w==0||jump==1&&q%w==0)continue;
                    pavingMask[q]+=8;queue[n++]=q;
                }
            }
            byte finish=(byte)(brick>n*.22?11:neutral>n*.12?9:10);
            for(int j=0;j<n;j++)pavingMask[queue[j]]=finish;
        }
        for(int i=0;i<count;i++)pavingMask[i]&=7;
        if(option.Length==4)MergeSites(plan,sites,mask,greens,option,m);
    }
    // Staggered stone joints with deterministic variation, drawn at texture resolution.
    void PavePixel(byte[] row,int pos,int x,int y,int type){
        int cell=Math.Max(5,Math.Min(tw,th)/75);
        if(type==4){
            int unit=cell*3;
            double value=(Hash2(x/unit,y/unit)-.5)*6+(Hash2(x,y)-.5)*4;
            if(x%unit==0||y%unit==0)value-=12;
            row[pos+2]=Byte(220+value);row[pos+1]=Byte(218+value);row[pos]=Byte(207+value);
#if CT3_FULL
            if(kerb!=null)EdgeTint(row,pos,x,y);
#endif
            return;
        }
        int height=type==1?cell*2:cell,widthPx=cell*2;
        int j=y/height,xx=x+(type==1?0:j%2*cell),i=xx/widthPx;
        double tint=(Hash2(i,j)-.5)*(type==1?6:11)+(Hash2(x,y)-.5)*5;
        if(xx%widthPx==0||y%height==0)tint-=type==1?12:17;
        else if(xx%widthPx==1||y%height==1)tint+=5;
        row[pos+2]=Byte((type==1?192:type==2?199:188)+tint);
        row[pos+1]=Byte((type==1?193:type==2?190:153)+tint);
        row[pos]=Byte((type==1?188:type==2?174:126)+tint);
#if CT3_FULL
        if(kerb!=null)EdgeTint(row,pos,x,y);
#endif
    }
 }
}
