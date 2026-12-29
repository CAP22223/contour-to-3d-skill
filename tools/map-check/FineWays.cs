// Reuse the flood-fill scratch space of the district pass. Small independent
// ink islands are usually lettering and building frames, not carriageways.
using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    bool fineNetwork;
    // At a T or a cross, snapping each end to a different corner leaves a
    // hollow diamond. Share one centre if three or more traces point into it.
    void MeetForks(List<object[]> ways,byte[] l,int w,int h){
        var tips=new List<double[]>();
        foreach(var a in ways){
            var p=(double[][])a[2];
            foreach(int j in new[]{0,p.Length-1}){
                var t=p[j];var q=p[j==0?2:j-2];
                double dx=(t[0]-q[0])*w,dy=(t[1]-q[1])*h;
                double norm=Math.Max(.01,Math.Sqrt(dx*dx+dy*dy));
                tips.Add(new[]{t[0]*w*.01,t[1]*h*.01,dx/norm,dy/norm,D(a[1])*w/W});
            }
        }
        var taken=new bool[tips.Count];
        for(int i=0;i<tips.Count;i++){
            if(taken[i])continue;
            var p=tips[i];var group=new List<int>();
            double r=p[4]*1.25,x=p[0]+p[2]*r,y=p[1]+p[3]*r;
            for(int j=0;j<tips.Count;j++){
                if(taken[j])continue;
                var q=tips[j];
                double dx=x-q[0],dy=y-q[1],len=dx*q[2]+dy*q[3];
                if(len<-.22*r||len>r*2.15||Math.Abs(dx*q[3]-dy*q[2])>r*.94)continue;
                if(group.Any(k=>k/2==j/2))continue;
                group.Add(j);
            }
            if(group.Count<3||!group.Contains(i))continue;
            x=group.Average(k=>tips[k][0]);y=group.Average(k=>tips[k][1]);
            int u=(int)x,v=(int)y;
            if(u<0||v<0||u>=w||v>=h||l[u+v*w]<194)continue;
            if(group.Any(k=>(x-tips[k][0])*tips[k][2]+(y-tips[k][1])*tips[k][3]<-.10*r))continue;
            var mid=new[]{R(100*x/w),R(100*y/h)};
            foreach(int k in group){
                var a=ways[k/2];var vtx=((double[][])a[2]).ToList();
                vtx.Insert(k%2==0?0:vtx.Count,mid);a[2]=vtx.ToArray();taken[k]=true;
            }
        }
    }
    byte[] roadInk;int roadW,roadH;
    bool IsIsland(Contour c){
        // A thin closed median has road outlines around nearly the whole rim.
        // Require both the thin-ink signal and close parallel road geometry.
        int thin=0,near=0,first=-1;bool split=false;
        foreach(var p in c.ring){
            int x=(int)Math.Round(roadW*p[0]/100),y=(int)Math.Round(roadH*p[1]/100);
            bool found=false;
            for(int j=Math.Max(0,y-3);j<=Math.Min(roadH-1,y+3)&&!found;j++)
                for(int i=Math.Max(0,x-3);i<=Math.Min(roadW-1,x+3);i++)
                    if(roadInk[j*roadW+i]==170){found=true;break;}
            if(!found)continue;
            thin++;
            for(int k=0;k<streets.Count/2;k++){
                var a=streets[k];
                if(Distance((double[][])a[2],p[0],p[1])<D(a[1])*136/W){if(first<0)first=k;else if(k!=first)split=true;near++;break;}
            }
        }
        return split&&thin>=c.ring.Length*.80&&near>=c.ring.Length*.72;
    }
    void ResolveStreets(){
        if(roadInk==null)return;
        int islands=shapes.RemoveAll(IsIsland);
        roadInk=null;
        int cnt=streets.Count/2;
        for(int i=cnt-1;i>=0;i--){
            var p=(double[][])streets[i][2];
            int hits=0;
            foreach(var t in p)if(shapes.Any(c=>t[0]>c.left&&t[0]<c.right&&t[1]>c.top&&t[1]<c.bottom&&c.Encloses(t[0],t[1])))hits++;
            if(hits*2<=p.Length)continue;
            streets.RemoveAt(i+cnt);streets.RemoveAt(i);cnt--;
        }
        urbanSummary["roadPairs"]=cnt;
        urbanSummary["roadIslands"]=islands;
        urbanSummary["roadSource"]="thin-pairs";
    }
    void FindFineWays(byte[] l,int w,int h,bool[] pending,int[] q){
        int len=l.Length,unit=Math.Max(w,h),n=0,light=0;
        var thin=new byte[len];
        for(int i=0;i<len;i++){pending[i]=l[i]<194;thin[i]=255;}
        for(int i=0;i<len;i++){
            if(!pending[i])continue;
            int x0=w,y0=h,x1=0,y1=0,count=1;
            pending[i]=false;q[0]=i;
            for(int j=0;j<count;j++){
                int idx=q[j],x=idx%w,y=idx/w;
                x0=Math.Min(x,x0);x1=Math.Max(x,x1);y0=Math.Min(y,y0);y1=Math.Max(y,y1);
                for(int yy=Math.Max(0,y-1);yy<=Math.Min(h-1,y+1);yy++)
                for(int t=yy*w+Math.Max(0,x-1),end=yy*w+Math.Min(w-1,x+1);t<=end;t++)
                    if(pending[t]){q[count++]=t;pending[t]=false;}
            }
            int span=Math.Max(x1-x0,y1-y0);
            if(span<unit*.018)continue;
            int edge=0;
            if(span<unit*.074){
                for(int j=0;j<count;j++){
                    int x=q[j]%w,y=q[j]/w;
                    if(x<=x0+2||x>=x1-2||y<=y0+2||y>=y1-2)edge++;
                }
                if(edge>.64*count&&Math.Min(x1-x0,y1-y0)>.18*span&&count>=1.4*(x1-x0+y1-y0))continue;
            }
            for(int j=0;j<count;j++){
                int p=q[j],x=p%w,y=p/w;
                if(x<2||x>=w-2||y<2||y>=h-2)continue;
                int ink=Math.Min(4*255-l[p-1]-l[p-2]-l[p+1]-l[p+2],
                                 4*255-l[p-w]-l[p-2*w]-l[p+w]-l[p+2*w]);
                int weight=255-l[p]+ink;
                if(weight>570)continue;
                if(weight<=411){thin[p]=170;light++;}
                else thin[p]=215;
                n++;
            }
        }
        if(n<=unit*.75||n>=len*.08)return;
        if(!denseAuto||light<unit*.68||light<n*.22)
            for(int j=0;j<len;j++)if(thin[j]==215)thin[j]=170;
        TracePairs(thin,w,h,true,true);
        if(fineNetwork){roadInk=thin;roadW=w;roadH=h;}
    }
 }
}