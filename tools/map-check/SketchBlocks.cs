// Offline neighbourhood paving in the existing 384px work buffer.
// A wave starts at building footprints; roads, fields and water stop its growth.
// Fill between buildings in one connected region without spanning open countryside.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
partial class Admission {
 sealed partial class QuickPlan {
    string baseMode="自动";
    readonly List<object[]> siteBounds=new List<object[]>();
    string[][] SiteOptions(string[][] rows){
        baseMode=Op(rows,"基底","自动");
        Require(In(baseMode,"自动","楼周","街区","关"),"基底 自动/楼周/街区/关");
        foreach(var a in rows.Where(q=>q[0]=="地块")){
            Require(siteBounds.Count<24&&a.Length>=6&&a.Length<=34&&a.Length%2==0&&
                In(a[1],"石砖","砖石","水泥","红砖","自动"),"地块 材质 左 上 右 下，或沿边界写 3–16 个点");
            var ring=Enumerable.Range(0,(a.Length-2)/2).Select(i=>new[]{X(a,2+i*2),X(a,3+i*2)}).ToArray();
            if(ring.Length==2)ring=new[]{ring[0],new[]{ring[1][0],ring[0][1]},ring[1],new[]{ring[0][0],ring[1][1]}};
            double area=0;var prev=ring.Last();
            foreach(var p in ring){area+=prev[0]*p[1]-prev[1]*p[0];prev=p;}
            Require(Math.Abs(area)>.2,"地块需要沿边界提供非零面积。");
            siteBounds.Add(new object[]{a[1],ring});
        }
        return rows.Where(q=>q[0]!="基底"&&q[0]!="地块").ToArray();
    }
 }
 sealed partial class Diagram {
    int joinedSites,sharedPaving;
    public int PavedGroups {get{return joinedSites;}}
    public double AddedPaving {get{return pavingMask==null?0:Math.Round(100.0*sharedPaving/pavingMask.Length,3);}}
    int parcels,parcelCells;
    public int RoadParcels {get{return parcels;}}
    public double ParcelCover {get{return pavingMask==null?0:Math.Round(100.0*parcelCells/pavingMask.Length,3);}}
    public double PavedCover {get{return pavingMask==null?0:Math.Round(100.0*pavingMask.Count(t=>t!=0)/pavingMask.Length,3);}}
    // Resolve the street enclosure before inferring a surface. An expanded
    // line is a temporary flood barrier, never an invented road in the output.
    void StreetParcels(List<PointF[]> sites,byte[] mask,byte[] blocked,int material,int[] queue,int[] dirs){
        if(sites.Count<5||A(doc,"lines").Length==0)return;
        int w=pwGround,h=phGround,n=w*h,unit=Math.Min(w,h);
        var roads=new List<PointF[]>();
        foreach(var item in Rows(doc,"lines",192)){
            var line=ArrayOf(item);
            if(Text(line[0])!="#AC9676")continue;
            roads.Add(PathOf(line[2],2).Select(p=>new PointF((float)(p[0]*(w-1)*.01),(float)(p[1]*(h-1)*.01))).ToArray());
        }
        if(roads.Count==0)return;
        var buf=new byte[n*4];var seen=new byte[n];var roots=new byte[n];
        foreach(var ring in sites){
            int x=(int)ring.Average(p=>p.X),y=(int)ring.Average(p=>p.Y);
            if(x>=0&&x<w&&y>=0&&y<h)roots[x+w*y]++;
        }
        using(var img=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(img))
            using(var pen=new Pen(Color.White,Math.Max(3f,unit*.094f))){
                g.Clear(Color.Black);
                pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
                foreach(var line in roads)g.DrawLines(pen,line);
            }
            var data=img.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{Marshal.Copy(data.Scan0,buf,0,buf.Length);}finally{img.UnlockBits(data);}
        }
        for(int k=0;k<n;k++)if(buf[4*k]!=0)seen[k]=1;
        for(int k=0;k<n;k++){
            if(seen[k]!=0)continue;
            int count=1,homes=0,built=0;bool border=false;
            queue[0]=k;seen[k]=2;
            for(int j=0;j<count;j++){
                int i=queue[j];homes+=roots[i];if(mask[i*4]==255)built++;
                if(i%w==0||i%w==w-1||i<w||i>=n-w){border=true;continue;}
                foreach(int jump in dirs)if(seen[i+jump]==0){seen[i+jump]=2;queue[count++]=i+jump;}
            }
            if(border||count<n*.035||homes<4||built<count*.075||count>n*.85)continue;
            parcels++;
            for(int j=0;j<count;j++)seen[queue[j]]=3;
        }
        if(parcels==0)return;
        // Extend the block toward its streets. Green, water, sports and path
        // masks override it, including features fully inside a built cluster.
        int next=0;
        for(int k=0;k<n;k++)if(seen[k]==3)queue[next++]=k;
        int start=0;
        for(int d=0;d<=unit*.039;d++){
            int end=next;
            for(;start<end;start++){
                int i=queue[start];
                if(blocked[i]==0&&pavingMask[i]==0){
                    pavingMask[i]=(byte)(material>0?material:4);sharedPaving++;parcelCells++;
                }
                if(i%w==0||i%w==w-1||i<w||i>=n-w)continue;
                foreach(int jump in dirs)if(seen[i+jump]==1){seen[i+jump]=3;queue[next++]=i+jump;}
            }
        }
    }
    static int BaseFinish(string type){
        return type=="红砖"?3:type=="水泥"?1:type=="石砖"||type=="砖石"?2:0;
    }
    void MergeSites(Bitmap plan,List<PointF[]> sites,byte[] mask,byte[] greenBarriers,object[] option,int defaultMat){
        int w=pwGround,h=phGround,n=w*h,small=Math.Min(w,h);
        var manual=option.Length>3?ArrayOf(option[3]):new object[0];
        string mode=option.Length>2?Text(option[2]):"自动";
        if(mode=="楼周"||mode=="关")return;
        Require(manual.Length<=24,"Too many explicit districts.");
        byte[] buf=new byte[n*4];
        using(var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(bmp)){
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(plan,new Rectangle(0,0,w,h),0,0,plan.Width,plan.Height,GraphicsUnit.Pixel);
            }
            var rect=new Rectangle(0,0,w,h);
            var data=bmp.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{Marshal.Copy(data.Scan0,buf,0,buf.Length);}finally{bmp.UnlockBits(data);}
            // Only the paper base is eligible. Leave classified surfaces untouched.
            for(int i=0;i<n;i++){
                if(buf[4*i]!=202||buf[4*i+1]!=228||buf[4*i+2]!=216)greenBarriers[i]=1;
                if(greenBarriers[i]!=0)pavingMask[i]=0;
            }
            if(manual.Length>0){
                using(var g=Graphics.FromImage(bmp)){
                    g.Clear(Color.Black);
                    foreach(var row in manual){
                        var obj=ArrayOf(row);Require(obj.Length==2,"Invalid district.");
                        int v=BaseFinish(Text(obj[0]));if(v==0)v=defaultMat==0?2:defaultMat;
                        var poly=PathOf(obj[1],3).Select(p=>new PointF((float)(p[0]*w*.01),(float)(p[1]*h*.01))).ToArray();
                        using(var brush=new SolidBrush(Color.FromArgb(0,0,v)))g.FillPolygon(brush,poly);
                    }
                }
                data=bmp.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{Marshal.Copy(data.Scan0,buf,0,buf.Length);}finally{bmp.UnlockBits(data);}
                for(int i=0;i<n;i++)if(buf[i*4]!=0&&greenBarriers[i]==0){
                    if(pavingMask[i]==0)sharedPaving++;
                    pavingMask[i]=buf[4*i];
                }
                joinedSites=manual.Length;return;
            }
        }
        if(sites.Count<2)return;
        var dist=new byte[n];var todo=new int[n];int count=0;
        var dirs=new[]{-1,1,-w,w};
        int limit=Math.Max(3,(int)(small*(mode=="街区"?.133:sites.Count>=100?.058:.093)));
        for(int i=0;i<n;i++)if(mask[4*i]==255&&greenBarriers[i]==0){dist[i]=1;todo[count++]=i;}
        for(int j=0;j<count;j++){
            int t=todo[j];if(dist[t]>limit)continue;
            foreach(int dir in dirs){
                int u=t+dir;
                if(u<0||u>=n||dir==-1&&t%w==0||dir==1&&u%w==0||greenBarriers[u]!=0||dist[u]!=0)continue;
                dist[u]=(byte)(dist[t]+1);todo[count++]=u;
            }
        }
        // A single house keeps its own apron even if the polygon has multiple wings.
        var centers=new int[n];
        foreach(var ring in sites){
            int x=(int)Math.Round(ring.Average(p=>p.X)),y=(int)Math.Round(ring.Average(p=>p.Y));
            int k=x+y*w;
            if(k>=0&&k<n&&dist[k]>0)centers[k]++;
            else foreach(var p in ring){
                k=(int)Math.Round(p.X)+(int)Math.Round(p.Y)*w;
                if(k>=0&&k<n&&dist[k]>0){centers[k]++;break;}
            }
        }
        var seen=new bool[n];int curb=Math.Max(2,(int)(small*.037));
        for(int start=0;start<n;start++){
            if(seen[start]||dist[start]==0)continue;
            int homes=0,walls=0,loX=w,loY=h,hiX=0,hiY=0,stone=0,brick=0,concrete=0;
            count=1;todo[0]=start;seen[start]=true;
            var left=Enumerable.Repeat(w,h).ToArray();var right=new int[h];
            var top=Enumerable.Repeat(h,w).ToArray();var bottom=new int[w];
            for(int j=0;j<count;j++){
                int k=todo[j];homes+=centers[k];
                if(dist[k]==1)walls++;
                if(pavingMask[k]==1)concrete++;else if(pavingMask[k]==2)stone++;else if(pavingMask[k]==3)brick++;
                if(dist[k]<=curb){
                    int x=k%w,y=k/w;
                    if(x<loX)loX=x;if(y<loY)loY=y;if(x>hiX)hiX=x;if(y>hiY)hiY=y;
                    left[y]=Math.Min(left[y],x);right[y]=Math.Max(right[y],x);
                    top[x]=Math.Min(top[x],y);bottom[x]=Math.Max(bottom[x],y);
                }
                foreach(int dir in dirs){
                    int u=k+dir;
                    if(u<0||u>=n||dir==-1&&k%w==0||dir==1&&u%w==0||seen[u]||dist[u]==0)continue;
                    seen[u]=true;todo[count++]=u;
                }
            }
            if(homes<2||walls<12)continue;
            long area=(long)(hiX-loX+1)*(hiY-loY+1);
            bool compact=area<=walls*(mode=="街区"?12:6)&&(homes<=15||area<=walls*4);
            int finish=defaultMat>0?defaultMat:concrete>stone+brick?1:brick>stone+concrete?3:2;
            joinedSites++;
            for(int j=0;j<count;j++){
                int t=todo[j],x=t%w,y=t/w;
                if(x<loX||x>hiX||y<loY||y>hiY)continue;
                if(!compact&&dist[t]>curb&&!(x>=left[y]&&x<=right[y])&&!(y>=top[x]&&y<=bottom[x]))continue;
                if(pavingMask[t]==0)sharedPaving++;
                pavingMask[t]=(byte)finish;
            }
        }
        StreetParcels(sites,mask,greenBarriers,defaultMat,todo,dirs);
    }
 }
}
