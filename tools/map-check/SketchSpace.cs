// Read evidence only from the untouched paper. Never validate a route
// against a lane we just drew. Shared by both editions, only for 沿路.
using System;
using System.Collections.Generic;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    PaperRoads corridors;
    readonly Dictionary<string[],double[][]> routeInk=new Dictionary<string[],double[][]>();
    sealed class PaperRoads {
        readonly PaperField f;
        readonly int w,h,radius;
        readonly byte[] support,penalty;
        readonly byte[] grey;
        readonly int[] parent;
        readonly float[] dist;
        public readonly List<double[]> gates=new List<double[]>();
        public PaperRoads(PaperField src,byte[] hue,IEnumerable<Contour> closed){
            f=src;grey=f.luminance;w=f.w/2;h=f.h/2;radius=Math.Max(5,f.unit/32);
            support=new byte[w*h];penalty=new byte[w*h];
            parent=new int[w*h];dist=new float[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int k=x+w*y,i=2*(x+f.w*y);
                penalty[k]=(byte)(grey[i]<100?18:f.blue!=null&&f.blue[i]>=2?17:
                    f.edge[i]>=15?8:hue[i]==4?4:0);
            }
            // Explicit footprints, confirmed channel pieces, and other exclusions.
            foreach(var c in closed){
                if(c.ring==null)continue;
                for(int y=Math.Max(0,(int)(c.top*h/100)-1);y<h&&y<=c.bottom*h/100+1;y++)
                for(int x=Math.Max(0,(int)(c.left*w/100)-1);x<w&&x<=c.right*w/100+1;x++)
                    if(c.Encloses(100.0*(2*x+.5)/f.w,100.0*(2*y+.5)/f.h))penalty[x+y*w]=255;
            }
            Ridges();FindGates();
        }
        // Cross-sections of a path must persist in the direction of travel.
        // Repeated strokes in a word give pairs at one point but not over a run.
        void Ridges(){
            int pitch=f.w;
            for(int d=0;d<12;d++){
                double a=d*Math.PI/12,dx=Math.Cos(a),dy=Math.Sin(a);
                Func<double,double,int> offset=(s,t)=>(int)Math.Round(s*dx-t*dy)+pitch*(int)Math.Round(s*dy+t*dx);
                for(int r=3;r<=radius;r++){
                    int margin=(int)Math.Ceiling(r*1.7)+3;
                    int[] slices=new int[5],left=new int[5],right=new int[5];
                    for(int t=-2;t<=2;t++){
                        double along=t*Math.Max(3,r*.63);
                        slices[t+2]=offset(along,0);
                        left[t+2]=offset(along,-r);right[t+2]=offset(along,r);
                    }
                    int stride=Math.Abs(dy)>.7?1:pitch;
                    for(int y=(margin+1)/2;y<h-margin/2;y++)for(int x=(margin+1)/2;x<w-margin/2;x++){
                        int k=y*w+x;
                        if(penalty[k]>=8||support[k]>=97)continue;
                        int i=2*(y*pitch+x);
                        if(f.edge[i+left[2]]<7||f.edge[i+right[2]]<7)continue;
                        int count=0,power=0;
                        for(int t=0;t<5;t++){
                            int l=i+left[t],u=i+right[t],m=i+slices[t];
                            int v=Math.Min(Math.Max(f.edge[l],Math.Max(f.edge[l-stride],f.edge[l+stride])),
                                Math.Max(f.edge[u],Math.Max(f.edge[u-stride],f.edge[u+stride])));
                            if(v>=7&&f.edge[m]<13&&grey[m]>100){count++;power+=Math.Min(20,v);}
                        }
                        if(count>=3)support[k]=(byte)Math.Max((int)support[k],(count*20+power)/2);
                    }
                }
            }
        }
        // Inspect all four margins. Require a crosspiece above a clear throat,
        // two converging jambs continuing inward, and a second bar with bracing.
        void FindGates(){
            int reach=Math.Max(18,f.unit/8);
            for(int side=0;side<4;side++){
                int span=side<2?f.w:f.h,deep=side<2?f.h:f.w;
                int right=side<2?1:f.w,inward=side<2?f.w:1;
                int start=(side%2==0?0:(deep-1)*inward);
                if(side%2!=0)inward=-inward;
                for(int off=4;off<Math.Min(deep/4,reach);off++)
                for(int x=2*radius+4;x<span-2*radius-4;x++){
                    int j=start+off*inward+x*right;
                    int white=grey[j+7*inward];
                    if(white<125||white-grey[j]<45||white-grey[j-right*2]<30||white-grey[j+right*2]<30)continue;
                    for(int r=5;r<=radius;r++){
                        int hits=0;
                        for(int i=-r;i<=r;i++)if(grey[j+i*right]<white-32)hits++;
                        if(hits<1.78*r)break;
                        // The line ends must continue into an open passage.
                        // A dense hedge, word, striped ornament or fence alone fails.
                        int paired=0,count=Math.Max(4*r,f.unit/10);
                        for(int drift=-2;drift<=2;drift++){
                            int clear=0;
                            for(int t=3;t<=count;t+=2){
                                int m=j+inward*t+right*(t*drift/16);
                                if(grey[m]<white-28)continue;
                                int l=0,u=0,busy=0;
                                for(int v=r-2;v<=r+2;v++){
                                    l=Math.Max(l,(int)f.edge[m-v*right]);u=Math.Max(u,(int)f.edge[m+v*right]);
                                }
                                for(int v=2-r;v<=r-2;v++)if(Math.Abs(grey[m]-grey[m+v*right])>13)busy++;
                                if(busy<r*.42&&Math.Min(l,u)>8)clear++;
                            }
                            paired=Math.Max(paired,clear);
                        }
                        if(paired<.32*count)continue;
                        int depth=Math.Min(off-1,r+1);
                        for(int t=4;t<=depth;t++){
                            int cross=0,inner=0,open=0;
                            for(int u=1-r;u<r;u++){
                                int m=j+u*right;
                                if(grey[m-inward*t]<white-29)cross++;
                                int v=(int)Math.Round(.5*t*(1+u/(double)r));
                                if(grey[m-inward*v]<white-27&&grey[m-inward*(t-v)]<white-27)inner++;
                                if(grey[m-inward*(t/2)]>white-44)open++;
                            }
                            if(cross<r*1.25||inner<r*.85||open<r*.3)continue;
                            int y0=j/f.w,x0=j%f.w;
                            if(penalty[(y0/2)*w+x0/2]==255)continue;
                            var p=f.Pos(x0,y0);
                            if(!gates.Any(b=>Distance(p,b)<2*radius))gates.Add(p);
                            break;
                        }
                    }
                }
            }
        }
        public double Distance(double[] a,double[] b){
            return Math.Sqrt(Sq((a[0]-b[0])*f.w)+Sq((a[1]-b[1])*f.h))*.01;
        }
        public double Segment(double[] a,double[] b,double[] p){
            double x=(p[0]-a[0])*f.w,y=(p[1]-a[1])*f.h;
            double dx=(b[0]-a[0])*f.w,dy=(b[1]-a[1])*f.h;
            double t=Clamp((x*dx+y*dy)/Math.Max(.01,dx*dx+dy*dy),0,1);
            return Math.Sqrt(Sq(x-t*dx)+Sq(y-t*dy))/f.unit;
        }
        public bool FollowsBend(List<double[]> line,double[] p){
            if(line==null||Fraction(line)<.62)return false;
            for(int j=1;j<line.Count;j++)if(Segment(line[j-1],line[j],p)<=6.6)return true;
            return false;
        }
        int Key(double[] p){
            return (int)Clamp(Math.Round((p[0]*f.w*.01-.5)/2),0,w-1)+w*(int)Clamp(Math.Round((p[1]*f.h*.01-.5)/2),0,h-1);
        }
        public bool NearInk(double[] p){
            int k=Key(p),x=k%w,y=k/w;
            for(int a=Math.Max(0,y-1);a<=Math.Min(h-1,y+1);a++)
            for(int b=Math.Max(0,x-1);b<=Math.Min(w-1,x+1);b++)if(support[a*w+b]>=54)return true;
            return false;
        }
        // A rough control point can lie beside a pencil lane. Only snap
        // unlabelled bends a short way, never an explicit destination.
        public double[] Bend(double[] p){
            int at=Key(p),x=at%w,y=at/w,r=Math.Max(2,radius/2),selected=at;
            double best=Math.Max(58,(int)support[at]);
            for(int j=Math.Max(0,y-r);j<=Math.Min(y+r,h-1);j++)
            for(int i=Math.Max(0,x-r);i<=Math.Min(x+r,w-1);i++){
                int u=i+j*w;
                double value=support[u]-penalty[u]-4*Math.Sqrt(Sq(x-i)+Sq(y-j));
                if(value>best){best=value;selected=u;}
            }
            return selected==at?p:f.Pos(2*(selected%w),2*(selected/w));
        }
        // One pass over the unchanged drawing. Keep point offsets so the editor
        // can display a gap inside a long edge without inserting new vertices.
        public sealed class Gap {
            public double start,end,lo,hi;
        }
        public double Fraction(IList<double[]> pts,List<Gap> gaps=null){
            double yes=0,total=0;
            Gap open=null;
            for(int i=1;i<pts.Count;i++){
                var a=pts[i-1];var b=pts[i];double step=Distance(a,b);
                int n=Math.Max(1,(int)Math.Ceiling(step/2));
                for(int k=0;k<n;k++){
                    double t=(k+.5)/n;
                    if(NearInk(new[]{a[0]*(1-t)+b[0]*t,a[1]*(1-t)+b[1]*t})){
                        yes+=step/n;open=null;
                    }else if(gaps!=null){
                        if(open==null){
                            open=new Gap{start=total+k*step/n,lo=i-1+k/(double)n};
                            gaps.Add(open);
                        }
                        open.end=total+(k+1)*step/n;open.hi=i-1+(k+1)/(double)n;
                    }
                }
                total+=step;
            }
            if(gaps!=null){
                gaps.RemoveAll(g=>g.end-g.start<Math.Max(12,Math.Max(.025*f.unit,total*.05)));
                foreach(var g in gaps){g.start*=100/total;g.end*=100/total;}
            }
            return yes/Math.Max(.01,total);
        }
        public List<double[]> Join(double[] a,double[] b){
            int start=Key(a),end=Key(b);
            double span=Distance(a,b);
            if(span<12||penalty[start]==255||penalty[end]==255)return null;
            var heap=new QuickTrace.Heap();
            for(int i=0;i<dist.Length;i++)dist[i]=float.MaxValue;
            dist[start]=0;heap.Add(0,start);
            while(true){
                int at=heap.Take();
                if(at<0)return null;
                if(at==end)break;
                if(dist[at]<0)continue;
                int x=at%w,y=at/w;float cost=dist[at];dist[at]=-1;
                for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++){
                    int nx=x+u,ny=y+v,k=at+u+v*w;
                    if(nx<0||nx>=w||ny<0||ny>=h||dist[k]<0||penalty[k]==255)continue;
                    double price=1+5.8*(1-support[k]*.01)+penalty[k];
                    double m=cost+price*(u*v==0?1:1.414214);
                    if(m>=dist[k]||m>span*6)continue;
                    dist[k]=(float)m;parent[k]=at;
                    heap.Add(m+Math.Sqrt(Sq(nx-end%w)+Sq(ny-end/w)),k);
                }
            }
            var path=new List<double[]>{b};
            for(int t=parent[end];t!=start;t=parent[t])path.Add(f.Pos((t%w)*2,(t/w)*2));
            path.Add(a);path.Reverse();
            double length=0;
            for(int i=1;i<path.Count;i++)length+=Distance(path[i-1],path[i]);
            if(length>span*1.85||Fraction(path)<.47)return null;
            return QuickTrace.Reduce(path,.48,48).ToList();
        }
    }
    void PrepareWalks(PaperField f,string[][] ops,Contour[] skip,byte[] hue){
        if(walkOps.Count==0||f.unit<128)return;
        corridors=new PaperRoads(f,hue,skip.Concat(naturalWater).Concat(shores));
        briefInfo["gateCandidates"]=corridors.gates.ToArray();
    }
    static double[] Spot(string[] a,int i){return new[]{X(a,i),X(a,i+1)};}
    bool SourceWalk(string[] a,string[][] ops,List<J> audit){
        if(corridors==null)return false;
        var move=walkOps[a];
        var points=new List<double[]>();
        for(int k=2;k<a.Length;k+=2)points.Add(Spot(a,k));
        var labels=ops.Where(v=>v[0]=="点"&&v.Length==4).ToList();
        var entrances=labels.Where(v=>In(v[1],"入口","主入口","大门","入口处","Entrance","entrance")).ToList();
        var first=points[0];
        string[] entry=entrances.Count==1?entrances[0]:null;
        var gates=corridors.gates;
        bool change=false;
        if(entry!=null&&walkOps.Count==1&&corridors.Distance(first,Spot(entry,2))<15&&
           !marks3d.Any(t=>t.type=="门")&&!ops.Any(v=>v[0]=="桥"||v[0]=="虚线")){
            if(gates.Count==1&&corridors.Distance(gates[0],first)>16&&corridors.Distance(gates[0],points.Last())>22){
                // A new entrance invalidates the old approach, not named stops.
                // A landmark may have been marked between two sparse turns.
                // Match the polyline, not just vertices. Only admit the closest
                // projection of each label, excluding the two trip endpoints.
                int k=points.Count-1;
                double[] landmark=null;
                foreach(var q in labels.Where(v=>v!=entry)){
                    var pos=Spot(q,2);
                    if(corridors.Distance(pos,first)<16||corridors.Distance(pos,points.Last())<16)continue;
                    int closest=1;double margin=5.5;
                    for(int j=1;j<points.Count;j++){
                        double off=corridors.Segment(points[j-1],points[j],pos);
                        if(off<margin){margin=off;closest=j;}
                    }
                    if(margin>=5.5)continue;
                    int next=closest;
                    if(closest>1&&corridors.Distance(pos,points[closest-1])<corridors.Distance(pos,points[closest]))next--;
                    if(next<k){k=next;landmark=pos;}
                }
                if(landmark!=null&&corridors.Distance(landmark,points[k])>=16)points[k]=landmark;
                points.RemoveRange(1,k-1);points[0]=gates[0];change=true;
            }else if(gates.Count>1)notes.Add("原图上有多个可能的入口，保留给定起点，请核对。");
        }
        int relaxed=0;
        for(int k=1;k<points.Count-1;k++){
            if(labels.Any(v=>corridors.Distance(Spot(v,2),points[k])<14))continue;
            if(change&&corridors.FollowsBend(corridors.Join(points[k-1],points[k+1]),points[k])){
                points.RemoveAt(k--);relaxed++;continue;
            }
            points[k]=corridors.Bend(points[k]);
        }
        var line=new List<double[]>();
        int accepted=0,bridged=0;
        for(int i=1;i<points.Count;i++){
            var p=points[i-1];var q=points[i];
            if(corridors.Distance(p,q)<.01)continue;
            var seg=corridors.Join(p,q);
            if(seg==null){
                if(i==1&&change){
                    notes.Add("候选门与首段小路的连接证据不足，保留原起点，请核对入口。");
                    return false;
                }
                seg=new List<double[]>{p,q};bridged++;
            }else accepted++;
            line.AddRange(line.Count==0?seg:seg.Skip(1));
        }
        if(accepted==0||line.Count<2||corridors.Fraction(line)<.46){
            if(change)notes.Add("候选门与参观路线无法可靠连通，保留原起点，请复核。");
            return false;
        }
        if(change){
            entry[2]=move[2]=Fmt(points[0][0]);entry[3]=move[3]=Fmt(points[0][1]);
            briefInfo["entranceChange"]=new J{{"from",first},{"to",points[0]}};
            notes.Add("发现与通道相接的门形，起点和入口标记移至原图 "+move[2]+", "+move[3]+"。请核对。");
        }
        stops[move]=points.Skip(1).Take(points.Count-2).ToArray();
        var row=new List<string>{"路经","-"};
        var middle=QuickTrace.Reduce(line,.41,58);
        routeInk.Add(move,middle);
        foreach(var p in middle){row.Add(Fmt(p[0]));row.Add(Fmt(p[1]));}
        derivedWays.Add(row.ToArray());
        audit.Add(new J{{"kind","沿路"},{"seeds",a.Length/2-1},{"corridorLegs",accepted},{"softBends",relaxed},{"uncertain",bridged}});
        if(bridged>0)notes.Add(a[1]+" 有 "+bridged+" 段缺少连续路缘，按提示点示意连接。");
        return true;
    }
 }
 sealed partial class QuickTrace {
    // Reuse the reset traffic grid for a soft centreline preference. Keep all
    // existing wet, solid and dash constraints. Only affect this one visitor.
    public void PreferMiddle(double[][] points){
        if(lanes==null)return;
        for(int i=0;i<n;i++)used[i]=1.7;
        for(int k=1;k<points.Length;k++){
            int a=Key(points[k-1][0],points[k-1][1]),b=Key(points[k][0],points[k][1]);
            double dx=b%w-a%w,dy=b/w-a/w;
            int steps=(int)(2*Math.Max(Math.Abs(dx),Math.Abs(dy)))+1;
            for(int j=0;j<=steps;j++){
                int i=(int)Math.Round(a%w+dx*j/steps)+w*(int)Math.Round(a/w+dy*j/steps);
                if(lanes[i]!=0)used[i]=0;
            }
        }
    }
 }
}
