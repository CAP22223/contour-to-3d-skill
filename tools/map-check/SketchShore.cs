// A colour sample or short water box indicates meaning. The image supplies the shore.
using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    readonly List<Contour> shores=new List<Contour>();
    readonly List<Contour> naturalWater=new List<Contour>();
    readonly List<Contour> lagoonInk=new List<Contour>();
    // A coarse extent is a search window. Retry only failed hints, using the
    // same pixels, exclusions and island splitter as the main bank pass.
    Func<Contour,Contour[]> localBanks;
    readonly Dictionary<Contour,Contour[]> islandBanks=new Dictionary<Contour,Contour[]>();
    static Contour[] WindowBanks(Contour q,bool[] wet,byte[] tint,int w,int h,Func<Contour,bool> blocked,ref int fuel,bool inside=false){
        int l=Math.Max(0,(int)(q.left*w*.01)),t=Math.Max(0,(int)(q.top*h*.01));
        int dx=Math.Min(w,(int)Math.Ceiling(q.right*w*.01))-l,dy=Math.Min(h,(int)Math.Ceiling(q.bottom*h*.01))-t;
        int n=dx*dy;
        if(dx<5||dy<5||fuel<n)return new Contour[0];
        fuel-=n;
        var patch=new bool[n];
        int count=0,strong=0;
        for(int j=0;j<dy;j++)for(int i=0;i<dx;i++){
            int k=(t+j)*w+l+i;
            if(!wet[k]||inside&&!q.Encloses(100.0*(l+i+.5)/w,100.0*(t+j+.5)/h))continue;
            patch[j*dx+i]=true;count++;if(tint[k]>=2)strong++;
        }
        if(count<Math.Max(16,n*.006)||strong<count*.36)return new Contour[0];
        var parts=new List<Contour>();
        SplitWet(patch,0,dx,dx,dy,0,parts);
        var accepted=new List<Contour>();
        foreach(var a in parts.OrderByDescending(b=>b.area)){
            // Reject specks, isolated text and existing structures. Preserve
            // narrow channels based on length, not on rectangular fill.
            if(a.area*n<15||Math.Max(a.right-a.left,a.bottom-a.top)<13)continue;
            var ring=a.ring.Select(p=>new[]{(l*100+p[0]*dx)/w,(t*100+p[1]*dy)/h}).ToArray();
            var c=GroundPlot(ring,true,112);
            if(c==null||blocked(c))continue;
            accepted.Add(c);
            if(accepted.Count==8)break;
        }
        return accepted.ToArray();
    }
    int ApplyShore(Contour c,List<Contour> barriers){
        Contour[] split;
        if(islandBanks.TryGetValue(c,out split))return split.Sum(part=>ApplyShore(part,barriers));
        if(!wetPlots.Add(c))return 0;
        barriers.Add(c);
        int removed=shapes.RemoveAll(a=>!a.used&&BriefOverlap(a,c)>0&&
            (InsideFill(a,c)>.50||InsideFill(c,a)>.65&&BriefSize(a)<1.55*BriefSize(c)));
        UseSurface(c,"水域","-");
        return removed;
    }
    // Without a semantic hint, require curved banks or a continuous channel.
    // A rotated rectangular roof still has four corners after simplification.
    static bool NaturalBank(Contour c){
        double x=c.right-c.left,y=c.bottom-c.top,fill=c.area*10000/BriefSize(c);
        if(c.area<.002||Math.Max(x,y)<6||fill>.925)return false;
        var edge=c.ring.ToList();edge.Add(edge[0]);
        var p=QuickTrace.Reduce(edge,Math.Max(.43,.03*Math.Min(x,y)),48);
        if(p.Length<=6)return false;
        double angled=0,perimeter=0;
        for(int i=1;i<p.Length;i++){
            double u=Math.Abs(p[i][0]-p[i-1][0]),v=Math.Abs(p[i][1]-p[i-1][1]);
            double len=Math.Sqrt(u*u+v*v);
            perimeter+=len;
            if(Math.Min(u,v)>.20*len)angled+=len;
        }
        bool channel=Math.Max(x,y)>24&&(Math.Max(x,y)>Math.Min(x,y)*2.6||fill<.55);
        if(perimeter>3.6*Math.Sqrt(x*x+y*y)||!channel&&perimeter*perimeter>26*c.area*10000)return false;
        return angled>perimeter*(channel?.14:.38)&&(channel||fill>.44&&p.Length>=8&&
            (c.area>=.004||perimeter*perimeter<15.5*c.area*10000));
    }
    static bool AlongBluePath(Contour c,string[][] ops){
        foreach(var q in ops.Where(z=>In(z[0],"路经","路迹")&&z.Length>=5)){
            int start=q.Length%2==1?1:2;
            double covered=0;
            for(int i=start+2;i+1<q.Length;i+=2){
                double x=X(q,i-2),y=X(q,i-1),dx=X(q,i)-x,dy=X(q,i+1)-y;
                double len=Math.Sqrt(dx*dx+dy*dy);int n=Math.Max(1,(int)Math.Ceiling(len));
                for(int j=0;j<n;j++)if(c.Encloses(x+dx*(j+.5)/n,y+dy*(j+.5)/n))covered+=len/n;
            }
            if(covered>.42*Math.Max(c.right-c.left,c.bottom-c.top))return true;
        }
        return false;
    }
    // A pen stroke across the middle of a pond can disconnect two curved
    // banks. Keep the gap dry and render the drawn strip, never the whole box.
    readonly List<Tuple<Contour,Contour,double[][]>> crossings=new List<Tuple<Contour,Contour,double[][]>>();
    double[][] BankStrip(Contour a,Contour b,byte[] grey,int w,int h){
        if(Math.Min(a.area,b.area)<.002||Math.Max(a.area,b.area)>Math.Min(a.area,b.area)*3)return null;
        if(a.area*10000>.895*BriefSize(a)||b.area*10000>.895*BriefSize(b))return null;
        bool vert=a.right<b.left||b.right<a.left;
        double l=vert?Math.Max(a.top,b.top):Math.Max(a.left,b.left);
        double r=vert?Math.Min(a.bottom,b.bottom):Math.Min(a.right,b.right);
        double t=vert?Math.Min(a.right,b.right):Math.Min(a.bottom,b.bottom);
        double bot=vert?Math.Max(a.left,b.left):Math.Max(a.top,b.top);
        if(r-l<4||bot-t<.45||bot-t>3.6||r-l<3*(bot-t))return null;
        int ink=0;
        for(int i=0;i<17;i++){
            double along=l+(r-l)*(i+.5)/17,across=(t+bot)*.5;
            int k=(int)((vert?along:across)*h*.01)*w+(int)((vert?across:along)*w*.01);
            if(grey[k]<197)ink++;
        }
        if(ink<12)return null;
        return BriefRing(vert?new Contour{left=t,right=bot,top=l,bottom=r}:new Contour{left=l,right=r,top=t,bottom=bot},0,0);
    }
    void ReadShorelines(byte[] tint,byte[] hue,byte[] grey,string[] types,int w,int h,string[][] ops,double[][][] originalWater,byte[] tone){
        var wet=new bool[tint.Length];
        // Strict blue and very pale cyan must both be coherent at pencil scale.
        // Never classify all blue buildings as water on a coloured plan.
        for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
            int k=y*w+x;
            int n=0,deep=0;
            for(int i=k-w;i<=k+w;i+=w)for(int j=i-1;j<=i+1;j++){
                byte c=tint[j];if(c>0)n++;if(c>1)deep++;
            }
            wet[k]=n>=6||deep>=4;
        }
        // Close pinholes and narrow pen marks, leaving larger crossings dry.
        for(int k=w*3+3;k<wet.Length-w*3-3;k++){
            if(wet[k]||k%w<3||k%w>=w-3)continue;
            for(int d=1;d<=3;d++)if(tint[k+d]*tint[k-d]>0||tint[k+d*w]*tint[k-d*w]>0){wet[k]=true;break;}
        }
        var protectedSites=ops.Where(q=>In(q[0],"楼框","忽略框","场框","绿框","广场框")&&q.Length>=5)
            .Select(q=>RegionBounds(q,q.Length%2==1?1:2)).Where(c=>c!=null).ToArray();
        var hints=ops.Where(q=>q[0]=="水框"&&q.Length>=5).Select(q=>RegionBounds(q,q.Length%2==1?1:2)).Where(c=>c!=null).ToArray();
        // Leave a raster pen's clearance at *confirmed* facades only. A large
        // location hint alone cannot carve a rectangular notch in the bank.
        foreach(var a in shapes.Where(b=>!b.crossed&&b.ring!=null&&RoofHintAt(b,ops,false)&&
            !hints.Any(t=>InsideFill(b,t)>.40))){
            for(int y=Math.Max(0,(int)((a.top-1.4)*h/100));y<h&&y<(a.bottom+1.4)*h/100;y++)
                for(int x=Math.Max(0,(int)((a.left-1.4)*w/100));x<w&&x<(a.right+1.4)*w/100;x++)
                    if(wet[y*w+x]&&WallDistance(a,100.0*(x+.5)/w,100.0*(y+.5)/h,(double)h/w)<.82*Math.Max(w,h)/w)wet[y*w+x]=false;
        }
        var legacy=originalWater.Select(p=>GroundPlot(p,true,112)).Where(c=>c!=null).ToArray();
        string mode=Op(ops,"水面","自动");
        var roofs=ops.Where(q=>q[0]=="楼框"&&q.Length>=5).Select(q=>RegionBounds(q,q.Length%2==1?1:2)).Where(c=>c!=null).ToArray();
        Func<Contour,bool> blocked=c=>protectedSites.Any(b=>BriefOverlap(b,c)>0&&InsideFill(c,b)>.62)||
            roofs.Any(b=>InsideFill(b,c)>.32)||
            RoofHintAt(c,ops,false)||ops.Any(q=>q[0]=="楼名"&&q.Length==4&&c.Encloses(X(q,2),X(q,3)));
        var fine=QuickTrace.Shorelines(wet,w,h).Select(r=>GroundPlot(r,true,112)).Where(c=>c!=null).ToArray();
        int fuel=wet.Length*3;
        var confirmed=new List<Contour>();
        foreach(var c in fine.Concat(legacy)){
            if(c==null||c.area>.60||c.area<.0004)continue;
            if(blocked(c))continue;
            bool coarse=legacy.Contains(c);
            if(coarse&&fine.Any(t=>InsideFill(c,t)>.38))continue;
            int cells=0,blue=0,other=0,definite=0,rich=0,teal=0,green=0;
            for(int j=0;j<17;j++)for(int i=0;i<17;i++){
                double x=c.left+(c.right-c.left)*(i+.5)/17,y=c.top+(c.bottom-c.top)*(j+.5)/17;
                if(!c.Encloses(x,y))continue;
                int k=(int)(y*h*.01)*w+(int)(x*w*.01);
                cells++;if(tint[k]!=0)blue++;if(tint[k]>=2)definite++;if(tint[k]>=3)rich++;
                if(tint[k]==5)teal++;
                if(hue[k]==4&&!wet[k]&&x>c.left+.6&&x<c.right-.6&&y>c.top+.6&&y<c.bottom-.6&&
                   k>w&&k<wet.Length-w&&hue[k+1]==4&&hue[k-1]==4&&hue[k+w]==4&&hue[k-w]==4)green++;
                var s=types[hue[k]];if(s!=null&&s!="水"&&s!="mixed")other++;
            }
            if(cells<6||blue<cells*.60||other>=cells*.35)continue;
            // A perimeter can wrap an island. Only split when the interior
            // contains coherent vegetation, not lettering or a single dry pixel.
            if(mode=="自动"&&!oblique&&green>=Math.Max(3,cells*.015)){
                var pieces=WindowBanks(c,wet,tint,w,h,blocked,ref fuel,true);
                double ratio=pieces.Sum(a=>a.area)/c.area;
                if(pieces.Length>=2&&ratio>.65&&ratio<.99)islandBanks[c]=pieces;
            }
            shores.Add(c);
            // Pale blue-green ponds on illustrated plans have a shared
            // pigment, a broad interior and separate curved banks.
            if(teal>=cells*.44&&blue>=cells*.82&&c.area>.004&&c.ring.Length>=9&&
               c.area*10000<BriefSize(c)*.84&&!shapes.Any(a=>a.crossed&&InsideFill(c,a)>.55))
                lagoonInk.Add(c);
            if(blue>=.83*cells&&definite>=.56*cells&&rich>=.42*cells&&!AlongBluePath(c,ops)&&
               !shapes.Any(a=>a.crossed&&BriefSize(a)<=2.25*BriefSize(c)&&
                   (InsideFill(c,a)>.55||PlotConflict(c.ring,a.ring,.94)))&&
               (legacy.Any(p=>InsideFill(p,c)>.45&&InsideFill(c,p)>.45)||
                 teal>cells*.53&&c.area>.005&&blue>.89*cells))confirmed.Add(c);
        }
        for(int i=0;i<confirmed.Count;i++)for(int j=0;j<i;j++){
            var strip=BankStrip(confirmed[i],confirmed[j],grey,w,h);
            if(strip!=null)crossings.Add(Tuple.Create(confirmed[i],confirmed[j],strip));
        }
        if(mode=="自动")foreach(var c in confirmed){
            if(hints.Any(t=>InsideFill(c,t)>.15||InsideFill(t,c)>.08))continue;
            if(NaturalBank(c)||crossings.Any(pair=>pair.Item1==c||pair.Item2==c))naturalWater.Add(c);
        }
        // A dark pool sometimes bleeds into much paler blue pavement.
        // Retry only an ambiguous seed, keeping the stricter component local.
        Func<Contour,Contour,bool> sprawling=(c,t)=>BriefSize(c)>2.5*BriefSize(t)&&
            c.area*10000<.45*BriefSize(c)&&(c.right-c.left>2.2*(t.right-t.left)||c.bottom-c.top>2.2*(t.bottom-t.top));
        var loose=hints.Where(t=>!shores.Any(c=>InsideFill(c,t)>.46&&InsideFill(t,c)>.28&&!sprawling(c,t))).ToArray();
        if(loose.Length>0){
            var core=new bool[wet.Length];
            for(int k=2*w+2;k<wet.Length-2*w-2;k++)if(wet[k]&&k%w>1&&k%w<w-2){
                int n=0;
                for(int j=k-2*w;j<=k+2*w;j+=w)for(int i=j-2;i<=j+2;i++)if(tint[i]==4)n++;
                core[k]=n>=10;
            }
            foreach(var ring in QuickTrace.Shorelines(core,w,h)){
                var t=GroundPlot(ring,true,112);
                if(t==null||blocked(t))continue;
                var seed=loose.FirstOrDefault(b=>InsideFill(t,b)>.48&&InsideFill(b,t)>.30&&!sprawling(t,b));
                if(seed==null)continue;
                shores.RemoveAll(c=>sprawling(c,seed)&&InsideFill(t,c)>.67&&!naturalWater.Contains(c));
                shores.Add(t);
            }
        }
        // Reconcile the existing low-resolution detector one region at a time.
        // Explicit water swatches were added after the scan and stay authoritative.
        // Auto detections now go through ApplyShore with the same geometry
        // as explicit hints. Forced water retains legacy output outside seeds.
        foreach(var p in originalWater)if(mode=="自动"||legacy.Any(c=>c.ring==p&&hints.Any(t=>
            InsideFill(c,t)>.23||InsideFill(t,c)>.32)))trace.Water.Remove(p);
        if(mode=="自动"&&lagoonInk.Any(t=>hints.Any(b=>InsideFill(b,t)>.37))){
            foreach(var t in lagoonInk.Where(a=>!naturalWater.Contains(a))){
                if(hints.Any(b=>NearSeed(t,b)))naturalWater.Add(t);
            }
        }
        if(mode=="自动"&&tone!=null)ReadRills(tone,hue,types,w,h,blocked,hints,ops);
        RemoveDecorativeWater();
        ReadNeutralWater(grey,tone,w,h,ops);
        if(hints.Length!=0&&!oblique&&mode=="自动"){
            ReadHatchedBanks(tint,grey,hue,w,h,ops,blocked);
            localBanks=q=>WindowBanks(q,wet,tint,w,h,c=>blocked(c)||nonGround.Any(b=>InsideFill(c,b)>.65),ref fuel);
        }
        briefInfo["shoreScan"]=new Dictionary<string,object>{{"legacy",originalWater.Length},{"supported",shores.Count},{"auto",naturalWater.Count},{"turquoise",lagoonInk.Count}};
    }
    // Scattered pencil strokes indicate material, not the shoreline. For
    // unresolved hints only, take the connected light paper bounded by ink.
    // The hint selects a basin but never supplies a single edge to the mesh.
    void ReadHatchedBanks(byte[] tint,byte[] grey,byte[] hue,int w,int h,string[][] ops,Func<Contour,bool> blocked){
        int n=w*h,unit=Math.Min(w,h);
        if(unit<96)return;
        var marks=ops.Where(q=>q[0]=="水框"&&(q.Length==5||q.Length==6)&&!seededBanks.ContainsKey(q))
            .Select(q=>new{q,b=RegionBounds(q,q.Length-4)}).Where(s=>s.b!=null&&ShoreMatch(s.b).Length==0).ToArray();
        if(marks.Length==0)return;
        // Normal shores already resolved above do not pay for a second image scan.
        int blue=0,light=0;
        for(int i=0;i<n;i++){
            if(tint[i]==1||tint[i]==2)blue++;
            if(grey[i]>=233)light++;
            if(blue>=n*.001&&light>=n*.46)break;
        }
        if(blue<n*.001||light<n*.46)return;
        // Thicken strokes just enough to close pencil skips. Stop a little
        // inside the sheet so that open river mouths cannot leak round caps.
        int pad=Math.Max(1,unit/150),rim=Math.Max(pad+1,unit/40);
        var wall=new bool[n];var mask=new bool[n];var queue=new int[n];
        for(int y=pad;y<h-pad;y++)for(int x=pad;x<w-pad;x++){
            int k=y*w+x;
            if(grey[k]>=225||tint[k]==1&&grey[k]>=200)continue;
            for(int j=k-pad*w;j<=k+pad*w;j+=w)for(int i=j-pad;i<=j+pad;i++)wall[i]=true;
        }
        int[] step={-w,-1,1,w};
        for(int y=rim;y<h-rim;y++)for(int x=rim;x<w-rim;x++){
            int k=y*w+x;if(wall[k])continue;
            int m=1,pale=0,ink=0,white=0;
            queue[0]=k;wall[k]=true;
            int l=w,r=0,t=h,b=0;
            for(int j=0;j<m;j++){
                int a=queue[j],u=a%w,v=a/w;
                if(tint[a]==1||tint[a]==2)pale++;else if(tint[a]!=0)ink++;
                if(grey[a]>=235)white++;
                l=Math.Min(l,u);r=Math.Max(r,u);t=Math.Min(t,v);b=Math.Max(b,v);
                foreach(int d in step){
                    int p=a+d;if(wall[p]||p%w<rim||p%w>=w-rim||p/w<rim||p/w>=h-rim)continue;
                    wall[p]=true;queue[m++]=p;
                }
            }
            if(m<.002*n||m>.60*n||white<m*.68||pale<m*.026||ink>pale||pale+ink>m*.55)continue;
            // Require distributed hatching, not a blue word or a single line.
            int[] votes=new int[36];
            for(int j=0;j<m;j++){
                int a=queue[j];if(tint[a]==0||tint[a]>2)continue;
                votes[6*((a/w-t)*6/(b-t+1))+(a%w-l)*6/(r-l+1)]++;
            }
            int left=6,right=-1,top=6,bottom=-1,total=0;
            for(int j=0;j<36;j++)if(votes[j]>=Math.Max(3,pale/80)){
                left=Math.Min(left,j%6);right=Math.Max(right,j%6);
                top=Math.Min(top,j/6);bottom=Math.Max(bottom,j/6);total++;
            }
            if(total<8||right-left<3||bottom-top<3)continue;
            for(int j=0;j<m;j++)mask[queue[j]]=true;
        }
        if(!mask.Any(x=>x))return;
        // Extend the inner edge only where an accepted basin actually exits.
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            if(x<rim||y<rim||x>=w-rim||y>=h-rim)
                mask[y*w+x]=mask[Math.Max(rim,Math.Min(h-rim-1,y))*w+Math.Max(rim,Math.Min(w-rim-1,x))];
        foreach(var op in ops.Where(q=>q[0]=="桥"))UnderBridge(mask,w,h,op);
        // Heal writing and boat glyphs before splitting the water around
        // occupied islands. Never close a gap connected to the dry mainland.
        Array.Clear(wall,0,n);
        for(int k=0;k<n;k++){
            if(mask[k]||wall[k])continue;
            int m=1;queue[0]=k;wall[k]=true;
            bool open=false;int green=0;
            for(int j=0;j<m;j++){
                int a=queue[j];
                if(hue[a]==4)green++;
                if(a<w||a>=n-w||a%w==0||a%w==w-1){open=true;continue;}
                foreach(int d in step){
                    int p=a+d;if(mask[p]||wall[p])continue;
                    wall[p]=true;queue[m++]=p;
                }
            }
            if(!open&&m<.007*n&&green<m*.10)for(int j=0;j<m;j++)mask[queue[j]]=true;
        }
        var accepted=new List<Contour>();var parts=new List<Contour>();
        SplitWet(mask,0,w,w,h,0,parts);
        foreach(var c in parts){
            if(c.area>.68||blocked(c)||nonGround.Any(a=>InsideFill(c,a)>.65)||
               shores.Any(a=>InsideFill(c,a)>.40)||AlongBluePath(c,ops))continue;
            if(!marks.Any(s=>InsideFill(s.b,c)>.14||InsideFill(c,s.b)>.50))continue;
            accepted.Add(c);
        }
        if(accepted.Count==0)return;
        foreach(var s in marks){
            var near=accepted.Where(c=>InsideFill(s.b,c)>.14||InsideFill(c,s.b)>.50)
                .OrderByDescending(c=>InsideFill(s.b,c)).ToArray();
            if(near.Length>0)seededBanks[s.q]=near;
        }
        shores.AddRange(accepted);
        briefInfo["hatchedBanks"]=accepted.Count;
    }
    // A narrow channel can be thinner than the smoothing kernel for ponds.
    // Use the unsmoothed colour evidence and require a series of long, thin
    // reaches connected at their ends. Do not paint across gaps (e.g. bridges).
    void ReadRills(byte[] tone,byte[] hue,string[] types,int w,int h,Func<Contour,bool> blocked,Contour[] hints,string[][] ops){
        int unit=Math.Min(w,h),n=w*h;
        var raw=new bool[n];int count=0;
        for(int i=0;i<n;i++)if((tone[i]&4)!=0&&(types[hue[i]]==null||types[hue[i]]=="水")){
            raw[i]=true;count++;
        }
        if(count<unit*.55)return;
        var wet=(bool[])raw.Clone();
        int[] dirs={1,w,w+1,w-1};
        for(int y=3;y<h-3;y++)for(int x=3;x<w-3;x++){
            int i=x+w*y;if(raw[i])continue;
            foreach(int d in dirs)if(raw[i-d]&&(raw[i+d]||raw[i+2*d])||raw[i+d]&&raw[i-2*d]){wet[i]=true;break;}
        }
        // Across a single diagonal pixel a traced polygon can fold over
        // itself. Close only these shared corners, never an actual gap.
        for(int j=0;j<h-1;j++)for(int x=0;x<w-1;x++){
            int k=j*w+x;
            if(raw[k]&&raw[k+1+w]&&!wet[k+1]&&!wet[k+w])wet[k+1]=true;
            if(raw[k+1]&&raw[k+w]&&!wet[k]&&!wet[k+w+1])wet[k]=true;
        }
        var reaches=new List<Contour>();var ends=new Dictionary<Contour,double[][]>();
        var bodies=naturalWater.Concat(shores.Where(c=>hints.Any(b=>InsideFill(c,b)>.2&&InsideFill(b,c)>.09))).Distinct().ToArray();
        foreach(var ring in QuickTrace.Shorelines(wet,w,h,.15)){
            var c=GroundPlot(ring,true,112);
            if(c==null||c.area>.014||blocked(c)||AlongBluePath(c,ops)||
               bodies.Any(a=>BriefOverlap(a,c)>0&&PlotConflict(a.ring,ring)))continue;
            double[] a0=null,b0=null;double far=0;
            foreach(var p in ring)foreach(var q in ring){
                double d=Sq((p[0]-q[0])*w)+Sq((p[1]-q[1])*h);
                if(d>far){far=d;a0=p;b0=q;}
            }
            double span=.01*Math.Sqrt(far),width=n*c.area/span;
            if(span<unit*.041||span<width*4||width<1.18||width>.034*unit)continue;
            double turn=0;
            foreach(var p in ring)turn=Math.Max(turn,Math.Abs(Cross2(Delta2(p,a0),Delta2(b0,a0)))*n*.0001/span);
            // Rectangular bars and labels do not bend like a stream.
            if(span>unit*.094&&(span<width*7||turn<width*1.18&&span<width*18))continue;
            reaches.Add(c);ends[c]=new[]{a0,b0};
        }
        var keep=new HashSet<Contour>();var seen=new HashSet<Contour>();
        foreach(var seed in reaches){
            if(!seen.Add(seed))continue;
            var chain=new List<Contour>{seed};
            for(int i=0;i<chain.Count;i++)foreach(var b in reaches)
                if(!seen.Contains(b)&&ends[chain[i]].Any(p=>ends[b].Any(q=>Sq((q[0]-p[0])*w)+Sq((q[1]-p[1])*h)<Sq(unit*6.7)))){
                    seen.Add(b);chain.Add(b);
                }
            bool mouth=chain.Any(c=>ends[c].Any(p=>bodies.Any(a=>
                WallDistance(a,p[0],p[1],(double)h/w)*w*.01<unit*.061)));
            Func<Contour,double> length=c=>Math.Sqrt(Sq((c.right-c.left)*w)+Sq((c.bottom-c.top)*h))*.01;
            var trunk=chain.Where(c=>length(c)>unit*.094).ToList();
            // A detached, straight four-sided bar has neither a bend nor a
            // continuation. An explicit water hint still takes precedence.
            if(chain.Count==1&&seed.ring.Length<=5&&seed.area*10000>.88*BriefSize(seed)&&
                 !hints.Any(a=>a.Encloses(seed.X,seed.Y)))continue;
            if(mouth&&trunk.Sum(length)>unit*.165||trunk.Count>=3&&trunk.Sum(length)>unit*.55){
                keep.UnionWith(trunk);
                foreach(var c in chain.Except(trunk))
                    if(trunk.Any(b=>ends[b].Any(p=>ends[c].Any(q=>Sq((q[0]-p[0])*w)+Sq((q[1]-p[1])*h)<Sq(unit*1.7)))))
                        keep.Add(c);
            }
        }
        int before=naturalWater.Count;
        foreach(var c in reaches.Where(c=>keep.Contains(c)).Take(Math.Max(0,24-bodies.Length-hints.Length)))naturalWater.Add(c);
        if(naturalWater.Count>before)briefInfo["rills"]=naturalWater.Count-before;
    }
    static bool NearSeed(Contour c,Contour t){
        double x=t.right-t.left,y=t.bottom-t.top;
        return t.right+x*.48>c.left&&t.left-x*.48<c.right&&t.bottom+y*.48>c.top&&t.top-y*.48<c.bottom&&
            c.area*10000>.18*BriefSize(t)&&c.area*10000<3.5*BriefSize(t);
    }
    static bool AcrossBreak(Contour c,Contour a,Contour seed){
        bool horizontal=a.right-a.left>a.bottom-a.top;
        double gap=horizontal?Math.Max(a.left-c.right,c.left-a.right):Math.Max(a.top-c.bottom,c.top-a.bottom);
        double segment=horizontal?c.right-c.left:c.bottom-c.top;
        double span=horizontal?a.right-a.left:a.bottom-a.top;
        double side=horizontal?a.bottom-a.top:a.right-a.left;
        double overlap=horizontal?Math.Min(c.bottom,a.bottom)-Math.Max(c.top,a.top):
            Math.Min(c.right,a.right)-Math.Max(c.left,a.left);
        return overlap>0&&span>side*2.4&&gap>0&&gap<.45*segment&&gap<.36*side&&segment>span*.07&&
            InsideFill(c,seed)>.78&&c.area>.035*a.area&&c.ring.Length>=6;
    }
    Contour[] ShoreMatch(Contour box){
        double area=BriefSize(box);
        var options=shores.Where(c=>BriefOverlap(c,box)>0&&c.area*10000>=area*.042&&c.area*10000<=area*5)
            .Select(c=>new{c,part=InsideFill(c,box),cover=InsideFill(box,c)})
            .Where(p=>p.part>=.40&&p.cover>=.11||p.cover>=.31&&p.part>=.12||
                p.cover>.075&&p.part>.025&&p.c.area*10000<.43*BriefSize(p.c)&&
                Math.Max(p.c.right-p.c.left,p.c.bottom-p.c.top)>25)
            .OrderByDescending(p=>p.cover*p.part).ToArray();
        if(options.Length==0){
            var nearbyTeal=lagoonInk.Where(c=>NearSeed(c,box)).OrderBy(c=>Sq(c.X-box.X)+Sq(c.Y-box.Y)).FirstOrDefault();
            if(nearbyTeal!=null)return new[]{nearbyTeal};
            // A loose hint can be displaced from a bank. Prefer a nearby broad
            // component to a small blue sign or a second rectangular end cap.
            var nearby=shores.Where(c=>c.area*10000>=.25*area&&c.area*10000<area*6&&
                (InsideFill(box,c)>.055||InsideFill(c,box)>.055)&&NaturalBank(c))
                .OrderByDescending(c=>InsideFill(box,c)+InsideFill(c,box)).FirstOrDefault();
            return nearby==null?new Contour[0]:new[]{nearby};
        }
        var first=options[0];
        return options.Where(p=>p==first||p.part>.73&&p.cover>=first.cover*.21&&p.cover>=.08)
            .Select(p=>p.c).Concat(shores.Where(c=>AcrossBreak(c,first.c,box))).Distinct().Take(4).ToArray();
    }
    static double[] BankPoint(Contour c,Contour box){
        if(c.Encloses(box.X,box.Y))return new[]{box.X,box.Y};
        if(InsideFill(box,c)>.32&&c.Encloses(c.X,c.Y))return new[]{c.X,c.Y};
        double[] best=c.ring[0];double gap=double.NegativeInfinity;
        for(int j=0;j<15;j++)for(int i=0;i<15;i++){
            double x=c.left+(c.right-c.left)*(i+.5)/15,y=c.top+(c.bottom-c.top)*(j+.5)/15;
            if(!c.Encloses(x,y))continue;
            double d=Math.Min(1.2,WallDistance(c,x,y,1))-.25*Math.Sqrt(Sq(x-box.X)+Sq(y-box.Y));
            if(d>gap){best=new[]{x,y};gap=d;}
        }
        return best;
    }
 }
}
