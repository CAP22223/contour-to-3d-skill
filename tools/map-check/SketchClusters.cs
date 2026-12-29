// Recover repeated small silhouettes without lowering the general area floor.
using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    readonly List<Contour> smallRoofs=new List<Contour>();
    readonly HashSet<Contour> groupedRoofs=new HashSet<Contour>();
    // Rotate the recovered core rather than its axis-aligned bounding box.
    // The erosion margin is returned only where the roof pigment supports it.
    static Contour FitCore(int[] cloud,int n,int w,int h,int inset,byte[] grey,byte[] tone){
        int unit=Math.Min(w,h);
        double best=Double.MaxValue,cos=1,sin=0,x=0,y=0,dx=0,dy=0;
        for(int a=0;a<30;a++){
            double c=Math.Cos(a*Math.PI/60),s=Math.Sin(a*Math.PI/60);
            double lo=w+h,hi=-lo,top=lo,end=hi;
            for(int i=0;i<n;i++){
                int u=cloud[i]%w,v=cloud[i]/w;
                double px=u*c+v*s,py=v*c-u*s;
                lo=Math.Min(lo,px);hi=Math.Max(hi,px);top=Math.Min(top,py);end=Math.Max(end,py);
            }
            double box=(hi-lo+1)*(end-top+1);
            if(box>=best)continue;
            best=box;cos=c;sin=s;x=(lo+hi)/2;y=(top+end)/2;dx=(hi-lo+1)/2;dy=(end-top+1)/2;
        }
        if(n<best*.55||Math.Max(dx,dy)>3.75*Math.Min(dx,dy)||Math.Min(dx,dy)<unit*.0048)return null;
        // Pare back corners touched by small fences, chimneys or shadows.
        // Refit if the core has a sparse fringe but a dense inner rectangle.
        if(n<.76*best){
            var px=new double[n];var py=new double[n];
            for(int i=0;i<n;i++){
                int u=cloud[i]%w,v=cloud[i]/w;
                px[i]=u*cos+v*sin;py[i]=v*cos-u*sin;
            }
            Array.Sort(px);Array.Sort(py);
            int z=(int)(n*.051);
            double ax=Math.Max(x-dx,px[z]-.09*dx),bx=Math.Min(x+dx,px[n-1-z]+.09*dx);
            double ay=Math.Max(y-dy,py[z]-.09*dy),by=Math.Min(y+dy,py[n-1-z]+.09*dy);
            x=(ax+bx)/2;y=(ay+by)/2;dx=(bx-ax)/2;dy=(by-ay)/2;
        }
        dx+=inset*.80;dy+=inset*.80;
        double cx=x*cos-y*sin+.5,cy=x*sin+y*cos+.5;
        Func<double,double,double[]> point=(u,v)=>new[]{cx+u*dx*cos-v*dy*sin,cy+u*dx*sin+v*dy*cos};
        int count=0,face=0,inside=0,rim=0,light=0;
        for(int i=-6;i<=6;i++)for(int j=-6;j<=6;j++){
            if(Math.Max(Math.Abs(i),Math.Abs(j))==5)continue;
            var p=point(i/4.75,j/4.75);
            if(p[0]<0||p[0]>=w||p[1]<0||p[1]>=h)continue;
            int k=(int)p[1]*w+(int)p[0];
            if(Math.Abs(i)==6||Math.Abs(j)==6){rim++;light+=grey[k];}
            else{count++;inside+=grey[k];if(grey[k]<126&&(tone[k]&2)!=0)face++;}
        }
        if(count<76||rim<32||face<.71*count||light/rim-inside/count<17)return null;
        return GroundPlot(new[]{point(-1,-1),point(1,-1),point(1,1),point(-1,1)}
            .Select(p=>new[]{R(Clamp(100*p[0]/w,0,100)),R(Clamp(100*p[1]/h,0,100))}).ToArray());
    }
    void ReadSmallRoofs(byte[] grey,byte[] tone,int w,int h,string[][] ops){
        var ignore=ops.Where(q=>In(q[0],"忽略框","场框","广场框")&&q.Length>=5)
            .Select(q=>RegionBounds(q,q.Length%2==1?1:2)).Where(c=>c!=null).ToArray();
        int n=w*h,unit=Math.Min(w,h),inset=Math.Max(1,unit/195);
        int[] steps={-1,1,w,-w},queue=new int[n];
        var mask=new byte[n];int dark=0;
        for(int k=0;k<n;k++)if(grey[k]<=109&&(tone[k]&2)!=0)dark++;
        if(dark<.005*n||dark>.38*n)return;
        var found=new List<Contour>();
        // Alternative cuts are only useful around an established settlement.
        foreach(int cutoff in new[]{98,109,119,104}){
            if(cutoff==119&&found.Count<6)break;
            for(int k=0;k<n;k++)mask[k]=(byte)(grey[k]<=cutoff&&(tone[k]&2)!=0?1:0);
            // Break fine hatching and text. Fully filled roofs have stable cores.
            for(int i=0;i<inset;i++){
                for(int k=w+1;k<n-w-1;k++)if(mask[k]>i&&mask[k-1]>i&&mask[k+1]>i&&mask[k-w]>i&&mask[k+w]>i&&
                    mask[k-w-1]>i&&mask[k-w+1]>i&&mask[k+w-1]>i&&mask[k+w+1]>i)mask[k]++;
            }
            for(int k=w+1;k<n-w-1;k++)if(mask[k]>inset){
                int count=1;queue[0]=k;mask[k]=0;
                for(int j=0;j<count;j++)foreach(int d in steps){
                    int z=queue[j]+d;if(mask[z]<=inset)continue;
                    queue[count++]=z;mask[z]=0;
                }
                if(count<Math.Max(18,n*.000145)||count>n*.0048)continue;
                var site=FitCore(queue,count,w,h,inset,grey,tone);
                if(site==null||site.area>.0054||ignore.Any(c=>c.Encloses(site.X,site.Y))||
                   found.Any(c=>BriefOverlap(c,site)>0&&PlotConflict(c.ring,site.ring))||
                   shapes.Any(c=>c.crossed&&c.Near(site.X,site.Y,.15)))continue;
                if(found.Any(c=>BriefOverlap(c,site)>0&&PlotConflict(c.ring,site.ring)))continue;
                found.Add(site);
            }
        }
        if(found.Count<6)return;
        foreach(var a in found){
            int near=found.Count(b=>a!=b&&b.area<3.5*a.area&&a.area<3.5*b.area&&
                 Sq((a.X-b.X)*w/unit)+Sq((a.Y-b.Y)*h/unit)<Sq(26));
            if(near>=2||near==1&&a.area>.0025&&found.Count>=10)smallRoofs.Add(a);
        }
        if(smallRoofs.Count<6)smallRoofs.Clear();
    }
    // Substantial observed ink inside a nearby estimate takes precedence
    // over unsupported empty space. Never alter an explicit polygon.
    Contour LocalRoof(Contour box,List<Contour> placed){
        return smallRoofs.Where(c=>!groupedRoofs.Contains(c)&&box.area<.006&&
            c.area<box.area*2.1&&box.area<c.area*4&&
            Sq((c.X-box.X)/(box.right-box.left))+Sq((c.Y-box.Y)/(box.bottom-box.top))<.69&&
            !placed.Any(t=>PlotConflict(t.ring,c.ring))&&!trace.Water.Any(p=>PlotConflict(p,c.ring)))
            .OrderBy(c=>Sq(c.X-box.X)+Sq(c.Y-box.Y)).FirstOrDefault();
    }
    void AddClusterSites(){
        if(smallRoofs.Count==0)return;
        int inferred=0;
        foreach(var a in smallRoofs){
            if(groupedRoofs.Contains(a)||shapes.Any(c=>!c.used&&c.ring!=null&&BriefOverlap(c,a)>0&&
                (c.crossed||explicitSites.Contains(c)||c.area>=.0016&&!inkMarks.Contains(c))&&PlotConflict(c.ring,a.ring))||
                trace.Water.Any(p=>PlotConflict(p,a.ring)))continue;
            groupedRoofs.Add(a);shapes.Add(a);inferred++;
        }
        briefInfo["smallRoofs"]=inferred;
        briefInfo["alignedRoofs"]=groupedRoofs.Count-inferred;
    }
 }
}
