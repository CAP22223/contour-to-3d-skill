// Read a plan as a collection of filled shapes. The sketch and its colours
// are evidence of boundaries, not of the particular use of an unknown building.
using System;
using System.Collections.Generic;
using System.Linq;
partial class Admission {
 sealed partial class QuickPlan {
    readonly HashSet<Contour> fillSites=new HashSet<Contour>();
    static int[] CutMarks(int[] widths,int length){
        // A step or a courtyard makes a jump in the occupied scan length.
        // Join a few adjacent jumps made by the same pencil edge.
        var cuts=new List<int>{0};
        int min=Math.Max(3,(int)Math.Round(length*.037));
        for(int i=1;i<widths.Length;){
            int s=i;int change=widths[i]-widths[i-1];i++;
            if(Math.Abs(change)<2)continue;
            int sum=change,moment=change*s;
            while(i<widths.Length&&i-s<=3){
                int d=widths[i]-widths[i-1];if(Math.Sign(d)!=Math.Sign(change))break;
                moment+=i*d;sum+=d;i++;
            }
            if(Math.Abs(sum)<min)continue;
            int u=(int)Math.Round((double)moment/sum);
            if(u-cuts.Last()>=3&&widths.Length-u>=3)cuts.Add(u);
        }
        cuts.Add(widths.Length);return cuts.ToArray();
    }
    static double[][] StraightFill(bool[] mask,int dx,int dy,int w,int h,int l,int t,int count){
        int stride=dx+2;
        int[] cols=new int[dx],rows=new int[dy];
        for(int y=0;y<dy;y++)for(int x=0;x<dx;x++)if(mask[(y+1)*stride+x+1]){rows[y]++;cols[x]++;}
        var xs=CutMarks(cols,dy);var ys=CutMarks(rows,dx);
        int nx=xs.Length-1,ny=ys.Length-1;
        if(nx*ny>144)return null;
        int middle=0,extent=0,coarse=nx+2;
        var small=new bool[(nx+2)*(ny+2)];var pix=new int[nx*ny];int n=0;
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++){
            int taken=0,size=(xs[i+1]-xs[i])*(ys[j+1]-ys[j]);
            for(int y=ys[j];y<ys[j+1];y++)for(int x=xs[i];x<xs[i+1];x++)if(mask[(y+1)*stride+x+1])taken++;
            if(taken*2<size)continue;
            middle+=taken;extent+=size;
            int p=(j+1)*coarse+i+1;small[p]=true;pix[n++]=p;
        }
        if(n==0||middle<.89*(count+extent-middle))return null;
        var rings=TraceRoof(small,pix,n,coarse,ny+2,true);
        if(rings==null||rings.Length!=1)return null;
        var a=rings[0].Select(p=>new[]{(int)Math.Round(p[0]*coarse*.01)-1,(int)Math.Round(p[1]*(ny+2)*.01)-1}).ToArray();
        var pts=new List<double[]>();
        for(int i=0;i<a.Length;i++){
            var p=a[(i+a.Length-1)%a.Length];var v=a[i];var q=a[(i+1)%a.Length];
            if(p[0]==v[0]&&v[0]==q[0]||p[1]==v[1]&&v[1]==q[1])continue;
            pts.Add(new[]{R((l+xs[v[0]])*100.0/w),R((t+ys[v[1]])*100.0/h)});
        }
        if(pts.Count<4||pts.Count>16)return null;
        var packed=pts.SelectMany(p=>p.Select(v=>(int)Math.Round(v*655.35))).ToArray();
        if(Crossings(packed,packed)||Math.Abs(Twice(packed))<320)return null;
        // A disconnected island must not disappear in an outer-ring fit.
        if(Math.Abs(Twice(packed))*w*(double)h/(2*65535.0*65535)<.88*extent)return null;
        return pts.ToArray();
    }
    // An area score measured on occupied cells also works for U, T, and C plans
    // whose box centre is outside the actual building.
    static double InsideFill(Contour a,Contour b){
        if(BriefOverlap(a,b)<=0)return 0;
        int n=0,hits=0;
        for(int y=0;y<11;y++)for(int x=0;x<11;x++){
            double u=a.left+(a.right-a.left)*(x+.5)/11,v=a.top+(a.bottom-a.top)*(y+.5)/11;
            if(a.Encloses(u,v)){n++;if(b.Encloses(u,v))hits++;}
        }
        return hits/(double)Math.Max(1,n);
    }
    void RecoverFills(byte[] col,byte[] grey,byte[] cool,int w,int h,string[] types,string[][] ops){
        if(oblique||ops.Any(a=>In(a[0],"分块","同类","线高","点高","等高距"))||col.Count(z=>z!=0)<col.Length*.018)return;
        int n=col.Length;int[] hist=new int[256];
        for(int i=0;i<n;i++)if(col[i]==0)hist[grey[i]]++;
        int bg=245,left=hist.Sum()*3/10;
        for(int i=255;i>=0;i--)if((left-=hist[i])<0){bg=i;break;}
        bool greenUnknown=types[4]==null&&col.Count(z=>z==4)<n*.056;
        byte[] tone=new byte[n],fill=new byte[n];
        for(int i=0;i<n;i++){
            byte c=col[i];
            if(c==0){if(grey[i]<bg-43&&grey[i]>38)tone[i]=(byte)(cool[i]==1?6:9);continue;}
            string kind=types[c];
            if(kind!=null&&kind!="楼"||kind==null&&c==4&&!greenUnknown)continue;
            // Varying crayon pressure often shifts blue-grey to blue.
            tone[i]=(byte)(c==7?6:c);
        }
        // Join graphite and blue-grey shading where neutral pixels break up
        // otherwise continuous cool pencil strokes. Do not reclassify a road.
        for(int i=2*w+2;i<n-2*w-2;i++)if(tone[i]==9){
            int near=0;for(int y=i-2*w;y<=i+2*w;y+=w)for(int j=-2;j<=2;j++)if(col[y+j]==6||col[y+j]==7)near++;
            if(near>=3)tone[i]=6;
        }
        int[] votes=new int[10];
        for(int y=2;y<h-2;y++)for(int x=2;x<w-2;x++){
            int k=y*w+x;
            Array.Clear(votes,0,10);
            for(int v=k-2*w;v<=k+2*w;v+=w)for(int j=-2;j<=2;j++)votes[tone[v+j]]++;
            byte c=tone[k];int best=10;
            for(byte z=1;z<=9;z++)if(votes[z]>best){best=votes[z];c=z;}
            if(c!=0&&votes[c]>=10)fill[k]=c;
        }
        // Repair narrow dark seams within a single coloured roof. Never close an
        // opening with another colour, or connect a pair across a broad walkway.
        for(int z=3*w+3;z<n-3*w-3;z++){
            if(fill[z]!=0||col[z]==4)continue;
            for(int d=1;d<=w;d+=w-1){
                byte c=fill[z-d];if(c==0||c==9)continue;
                int side=d==1?w:1;
                int end=fill[z+d]==c?z+d:z+2*d;
                if(fill[end]!=c||end!=z+d&&(fill[z+d]!=0||col[z+d]==4))continue;
                // A corner contact or a single diagonal pen mark is not a seam.
                if(fill[z-d-side]==c&&fill[end-side]==c&&fill[z-d+side]==c&&fill[end+side]==c){
                    fill[z]=c;if(end==z+2*d)fill[z+d]=c;break;
                }
            }
        }
        // A thin ink stroke between neighboring pads should not join their footprints.
        Array.Clear(tone,0,n);
        for(int i=w+1;i<n-w-1;i++){
            byte c=fill[i];
            if(c!=0&&fill[i-1]==c&&fill[i+1]==c&&fill[i-w]==c&&fill[i+w]==c)
                tone[i]=tone[i-1]=tone[i+1]=tone[i-w]=tone[i+w]=c;
        }
        fill=tone;
        int[] work=new int[n],step={1,-1,w,-w};
        var candidates=new List<Contour>();
        int screened=0,unit=Math.Min(w,h);
        for(int i=w;i<n-w&&screened<384;i++){
            byte v=fill[i];if(v==0)continue;
            int l=w,t=h,r=0,b=0,q=1;
            fill[i]=0;work[0]=i;
            for(int j=0;j<q;j++){
                int z=work[j],x=z%w,y=z/w;
                l=Math.Min(x,l);r=Math.Max(x,r);t=Math.Min(y,t);b=Math.Max(y,b);
                foreach(int d in step)if(fill[z+d]==v){fill[z+d]=0;work[q++]=z+d;}
            }
            int dx=r-l+1,dy=b-t+1;
            double fraction=q/(double)(dx*dy);
            // Inspect the already separated footprint before the default area cut.
            if(ReadPlanInk&&v!=4&&v!=9&&fraction>=.31&&q>=n*.004&&q<=n*.27&&
               dx<=w*.72&&dy<=h*.73&&Math.Min(dx,dy)>=10&&Math.Max(dx,dy)<6*Math.Min(dx,dy))
                SavePaintRoof(v,w,h,work,q,l,t,dx,dy);
            if(q<n*.00085||q>n*.092||Math.Min(dx,dy)<Math.Max(6,unit*.018)||fraction<.26||
               Math.Max(dx,dy)>Math.Min(dx,dy)*7||dx>w*.49||dy>h*.55)continue;
            if(v==9&&(fraction<.57||q<n*.002||dx>w*.38||dy>h*.42))continue;
            screened++;
            int s=dx+2;var mask=new bool[(dy+2)*s];var ids=new int[mask.Length];
            for(int j=0;j<q;j++){int z=work[j];mask[(z/w-t+1)*s+z%w-l+1]=true;}
            for(int y=1;y<dy;y++)for(int x=1;x<dx;x++){
                int p=y*s+x;
                if(mask[p]==mask[p+s+1]&&mask[p+1]==mask[p+s]&&mask[p]!=mask[p+1])mask[mask[p]?p+1:p]=true;
            }
            int count=0;for(int j=0;j<mask.Length;j++)if(mask[j])ids[count++]=j;
            double direction=WallDirection(mask,dx,dy);
            var ring=direction==0?StraightFill(mask,dx,dy,w,h,l,t,count):null;
            bool straight=ring!=null;
            if(!straight&&v==9&&direction==0)continue;
            var a=straight?new Contour{ring=ring,left=100.0*l/w,right=100.0*(r+1)/w,top=100.0*t/h,bottom=100.0*(b+1)/h,area=(double)count/n}:
                MakeRing(mask,ids,count,s,dy+2,w,h,l,t,dx,dy,0,false);
            if(a==null||!straight&&((direction==0?fraction<.42:fraction<.30)||a.area<.0016))continue;
            if(masks.Any(z=>z[0]=="字框"&&a.X>=X(z,1)&&a.X<=X(z,3)&&a.Y>=X(z,2)&&a.Y<=X(z,4)))continue;
            if(shapes.Any(z=>z.crossed&&BriefOverlap(a,z)>.5*BriefSize(a)))continue;
            a.localArea=Math.Max(.002,a.area);
            if(!straight){
                double[][] before=a.ring;
                Plumb(a,direction);
                if((v==9||fraction<.42||v==4&&greenUnknown)&&a.ring==before)continue;
            }
            if(v==4&&greenUnknown){
                // An isolated, sharply stepped green silhouette among other
                // buildings can be a roof. Leave lawns and playing fields flat.
                if(a.ring.Length<8||a.area<.002||Math.Abs(RoofArea(a.ring)/(10000*a.area)-1)>.11||
                   RoofArea(a.ring)>.85*BriefSize(a))continue;
            }
            // Ink gives a sharper edge when it encloses essentially the same
            // shape. Use both directions so a box cannot fill a real recess.
            var border=shapes.FirstOrDefault(z=>!stains.ContainsKey(z)&&!z.crossed&&!z.used&&
                BriefOverlap(a,z)>.83*BriefSize(a)&&BriefSize(z)<1.25*BriefSize(a)&&
                InsideFill(a,z)>.93&&InsideFill(z,a)>.86);
            if(border!=null){
                var c=new Contour{ring=border.ring,left=border.left,right=border.right,top=border.top,bottom=border.bottom,
                    area=border.area,localArea=a.localArea};
                Plumb(c,direction);
                double ratio=RoofArea(c.ring)/RoofArea(a.ring);
                if(c.ring.Length==a.ring.Length&&ratio>1.008&&ratio<1.155&&
                   (c.ring!=border.ring||GridWalls(c.ring)))a=c;
            }
            stains[a]=v;candidates.Add(a);
        }
        if(greenUnknown&&candidates.Count(a=>stains[a]!=4)<3)candidates.RemoveAll(a=>stains[a]==4);
        if(candidates.Count==0)return;
        foreach(var original in candidates.OrderByDescending(c=>c.area)){
            var a=original;
            if(fillSites.Count>=HouseLimit)break;
            foreach(var other in fillSites.Where(z=>BriefOverlap(a,z)>0&&PlotConflict(a.ring,z.ring))){
                if(InsideFill(a,other)>.12)continue;
                var joined=a.ring.Select(p=>new[]{p[0],p[1]}).ToArray();
                // Quantization can place opposite edges one pixel apart. Snap
                // to a shared wall instead of deleting the smaller building.
                for(int axis=0;axis<2;axis++){
                    int cross=1-axis;
                    double tol=205.0/(axis==0?w:h);
                    for(int j=0;j<other.ring.Length;j++){
                        var p=other.ring[j];var q=other.ring[(j+1)%other.ring.Length];
                        if(p[axis]!=q[axis])continue;
                        for(int k=0;k<joined.Length;k++){
                            var v=joined[k];double previous=v[axis];
                            if(Math.Abs(previous-p[axis])>tol||v[cross]<Math.Min(p[cross],q[cross])-tol||
                               v[cross]>Math.Max(p[cross],q[cross])+tol)continue;
                            // Keep the opposite end of this wall in line.
                            var lo=joined[(k+joined.Length-1)%joined.Length];var hi=joined[(k+1)%joined.Length];
                            if(lo[axis]==previous)lo[axis]=p[axis];
                            if(hi[axis]==previous)hi[axis]=p[axis];
                            v[axis]=p[axis];
                        }
                    }
                }
                for(int j=joined.Length-1;j>=0&&joined.Length>3;j--){
                    var p=joined[(j+1)%joined.Length];var q=joined[j];
                    if(Sq(p[0]-q[0])+Sq(p[1]-q[1])<.06)joined=joined.Where((ignored,index)=>index!=j).ToArray();
                }
                if(!PlotConflict(joined,other.ring)&&RoofArea(joined)>.82*RoofArea(a.ring)&&
                    !joined.Where((p,j)=>Sq(p[0]-joined[(j+1)%joined.Length][0])+Sq(p[1]-joined[(j+1)%joined.Length][1])<.05).Any()){
                    var packed=joined.SelectMany(p=>p.Select(z=>(int)Math.Round(z*655.35))).ToArray();
                    if(!Crossings(packed,packed))a.ring=joined;
                }
            }
            if(fillSites.Any(z=>BriefOverlap(a,z)>0&&PlotConflict(a.ring,z.ring))){
                if(a.ring.Length!=4)continue;
                // On an oblique seam the axis-aligned snap above cannot help.
                // Slide one edge of a four-corner neighbour along its side
                // rails. Reject an appreciable cut or a new intersection.
                var fitted=FitOutline(a,fillSites.Where(z=>BriefOverlap(a,z)>0).OrderByDescending(z=>z.area));
                if(fitted==null||RoofArea(fitted.ring)<.84*RoofArea(a.ring))continue;
                stains[fitted]=stains[a];a=fitted;
            }
            if(shapes.Any(z=>!stains.ContainsKey(z)&&z.area>a.area*1.8&&InsideFill(a,z)>.8&&InsideFill(z,a)<.47&&RoofArea(z.ring)<.9*BriefSize(z)))continue;
            shapes.RemoveAll(z=>!fillSites.Contains(z)&&!z.used&&!z.crossed&&BriefOverlap(z,a)>0&&
                (InsideFill(z,a)>.44||InsideFill(a,z)>.48||BriefOverlap(z,a)>.75*BriefSize(z)&&z.area<a.area*.45));
            if(shapes.Count>=HouseLimit)continue;
            fillSites.Add(a);shapes.Add(a);
        }
        // Keep the previous deterministic order for candidates with equal rank.
        var ordered=shapes.OrderByDescending(c=>fillSites.Contains(c)).ToArray();
        shapes.Clear();shapes.AddRange(ordered);
        foreach(var s in shapes)if(!fillSites.Contains(s)&&stains.ContainsKey(s)){
            Plumb(s);
            // A small pigment fleck on a large drawing used to get the area
            // boost of a whole building. Keep selectable marks and confirmed
            // swatches, but don't auto-extrude unconfirmed handwriting.
            if(fillSites.Count>=3&&stains[s]<types.Length&&types[stains[s]]==null&&s.area<.00085&&
               fillSites.Count(f=>f.area>s.area*4)>=3)s.localArea=s.area;
        }
        pigmentInfo["filledOutlines"]=fillSites.Count;
    }
    static double RoofArea(double[][] a){
        double v=0;for(int i=0,j=a.Length-1;i<a.Length;j=i++)v+=a[j][0]*a[i][1]-a[j][1]*a[i][0];
        return Math.Abs(v)*.5;
    }
 }
}
