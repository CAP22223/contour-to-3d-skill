// One-pass, image-relative semantic hints. No OCR package, scene template or per-school rules.
using System;
using System.Linq;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    string paving="自动";
    bool colourBrief;
    string perspectiveMode="自动";
    bool oblique;
    readonly HashSet<Contour> explicitSites=new HashSet<Contour>();
    readonly J briefInfo=new J();
    static bool BriefRow(string k){return In(k,"楼框","场框","绿框","水框","忽略框","路经","路迹","广场框");}
    string[][] PrepareBrief(string[][] ops){
        perspectiveMode=Op(ops,"透视","自动");
        Require(In(perspectiveMode,"自动","开","关"),"透视 自动/开/关");
        ops=ops.Where(q=>q[0]!="透视").ToArray();
        paving=Op(ops,"铺地","自动");
        Require(In(paving,"自动","关","水泥","石砖","砖石","红砖"),"铺地 自动/关/水泥/石砖/红砖");
        ops=ops.Where(q=>q[0]!="铺地").ToArray();
        string enabled=Op(ops,"彩稿","关");
        Require(In(enabled,"开","关","自动"),"彩稿 开/关");
        colourBrief=enabled!="关"||perspectiveMode=="开"||ops.Any(q=>BriefRow(q[0])||q[0]=="色样");
        if(!colourBrief)return ops.Where(a=>a[0]!="彩稿").ToArray();
        Require(Op(ops,"草图","自动")!="关","彩稿需要草图 自动或指定。");
        var list=ops.Where(a=>a[0]!="彩稿").ToList();
        if(!list.Any(q=>In(q[0],"草图","课堂")))list.Add(new[]{"课堂","自动"});
        if(!list.Any(q=>q[0]=="草图"))list.Add(new[]{"草图","自动"});
        if(Op(ops,"草图","自动")=="自动"&&!list.Any(q=>In(q[0],"等高线","点高","线高","等高距")))list.Add(new[]{"等高线","关"});
        return list.ToArray();
    }
    double[][] BriefRing(Contour c,double margin,int round){
        double x=(c.right-c.left)*.5,y=(c.bottom-c.top)*.5;
        double rx=x*(1-margin),ry=y*(1-margin);
        if(round==0)return new[]{new[]{c.X-rx,c.Y-ry},new[]{c.X+rx,c.Y-ry},new[]{c.X+rx,c.Y+ry},new[]{c.X-rx,c.Y+ry}};
        var points=new List<double[]>();
        double dx=Math.Min(rx,ry*H/W),dy=dx*W/H;
        for(int j=0;j<4;j++)for(int i=0;i<=round;i++){
            double a=(j+(double)i/round)*Math.PI/2;
            double u=c.X+(j==0||j==3?1:-1)*(rx-dx)+dx*Math.Cos(a);
            double v=c.Y+(j<2?1:-1)*(ry-dy)+dy*Math.Sin(a);
            var p=new[]{R(u),R(v)};
            if(!points.Any(p0=>p0[0]==p[0]&&p0[1]==p[1]))points.Add(p);
        }
        return points.ToArray();
    }
    double[][] PlotRing(Func<double[],double[]> project,Contour box,double margin,int round){
        var pts=BriefRing(box,margin,round);
        if(project!=null)foreach(var p in pts)project(p);
        return pts;
    }
    readonly HashSet<Contour> angledSites=new HashSet<Contour>();
    readonly HashSet<Contour> wetPlots=new HashSet<Contour>();
    // Record only the intersection of a semantic hint and a matched bank.
    // A raw rectangle or naturally blue patch alone never opts a symbol in.
    readonly List<Tuple<Contour,Contour>> confirmedBasins=new List<Tuple<Contour,Contour>>();
    void BriefSurface(Contour box,string k,string name){
        if(k=="忽略框"||k=="场框"&&name=="-")return;
        if(k=="水框"){UseSurface(box,"水域",name);return;}
        if(paintedAreas.Count>=48){unresolved++;return;}
        if(k=="场框"&&paintedAreas.Count<=42){
            Contour court;
            var project=FieldPlane(box,out court);
            bool track=TrackName(name);
            if(track){
                paintedAreas.Add(new object[]{"#B8614A",PlotRing(project,court,0,6)});
                paintedAreas.Add(new object[]{"#F5DAB6",PlotRing(project,court,.092,6)});
                paintedAreas.Add(new object[]{"#B8614A",PlotRing(project,court,.111,6)});
            }
            paintedAreas.Add(new object[]{"#EFF3DB",PlotRing(project,court,track?.185:0,track?6:0)});
            paintedAreas.Add(new object[]{name.Contains("篮球")?"#CA8860":"#74A16B",PlotRing(project,court,track?.21:.04,track?6:0)});
            var stripe=new Contour{left=court.left,right=court.right,top=court.top,bottom=court.bottom};
            if((court.right-court.left)*W>(court.bottom-court.top)*H){stripe.left=court.X-.08;stripe.right=court.X+.08;}
            else{stripe.top=court.Y-.08;stripe.bottom=court.Y+.08;}
            paintedAreas.Add(new object[]{"#EFF3DB",PlotRing(project,stripe,track?.21:.04,0)});
            var center=new[]{court.X,court.Y};
            if(project!=null)project(center);
            avoid.Add(new[]{center[0],center[1],Extent(box)*50/W});
            Label(name,center[0],center[1]);
        }else UseSurface(box,k=="广场框"?"广场":k=="场框"?"操场":"草地",name);
    }
    static double BriefOverlap(Contour a,Contour b){
        return Math.Max(0,Math.Min(a.right,b.right)-Math.Max(a.left,b.left))*Math.Max(0,Math.Min(a.bottom,b.bottom)-Math.Max(a.top,b.top));
    }
    static double BriefSize(Contour a){return Math.Max(.0001,(a.right-a.left)*(a.bottom-a.top));}
    static double PlotSide(double[] a,double[] b,double[] p){
        return (b[0]-a[0])*(p[1]-a[1])-(b[1]-a[1])*(p[0]-a[0]);
    }
    static Contour GroundPlot(double[][] xy,bool traced=false,int pointLimit=16){
        if(xy.Length<3||xy.Length>pointLimit)return null;
        double area=0;
        for(int j=0;j<xy.Length;j++){
            var a=xy[j];var b=xy[(j+1)%xy.Length];
            area+=a[0]*b[1]-b[0]*a[1];
            if(!traced&&PlotSide(a,b,xy[(j+2)%xy.Length])<=.00001)return null;
        }
        if(traced){
            int[] packed=xy.SelectMany(p=>p.Select(v=>(int)Math.Round(v*655.35))).ToArray();
            if(Crossings(packed,packed))return null;
            area=Math.Abs(area);
        }
        if(area<.35)return null;
        return new Contour{ring=xy,left=xy.Min(p=>p[0]),right=xy.Max(p=>p[0]),top=xy.Min(p=>p[1]),
            bottom=xy.Max(p=>p[1]),area=area*.00005,localArea=Math.Max(.002,area*.00005)};
    }
    bool ObliqueSheet(string[][] ops){
        if(perspectiveMode!="自动")return perspectiveMode=="开";
        // A bent or courtyard footprint is common on flat plans. Extra vertices
        // alone say nothing about perspective. Look for multiple sloping sides.
        foreach(var q in ops.Where(p=>In(p[0],"楼框","场框")&&(p.Length==9||p.Length==10))){
            int start=q.Length-8,slopes=0;
            for(int j=0;j<4;j++){
                int a=start+j*2,b=start+((j+1)%4)*2;
                double dx=Math.Abs(X(q,a)-X(q,b)),dy=Math.Abs(X(q,a+1)-X(q,b+1));
                if(Math.Min(dx,dy)>.10*Math.Max(dx,dy))slopes++;
            }
            if(slopes>=3)return true;
        }
        if(shapes.Count<12||ops.Any(q=>In(q[0],"分块","同类","等高距","线高","点高")))return false;
        var boxes=new List<double>();int fits=0;
        foreach(var q in ops.Where(q=>q[0]=="楼框"&&(q.Length==6||q.Length==5))){
            int i=q.Length-4;
            var b=new Contour{left=X(q,i),top=X(q,i+1),right=X(q,i+2),bottom=X(q,i+3)};
            if(b.left>=b.right||b.top>=b.bottom)continue;
            boxes.Add(BriefSize(b));
            if(shapes.Any(a=>BriefOverlap(a,b)>.31*(BriefSize(a)+BriefSize(b))))fits++;
        }
        if(boxes.Count<3||shapes.Count<boxes.Count*4||fits*2>=boxes.Count)return false;
        boxes.Sort();double expected=boxes[boxes.Count/2];
        return shapes.Count(c=>BriefSize(c)<expected*.20)>shapes.Count*.55;
    }
    // Test the actual edges rather than a rotated building's bounding box.
    // An inward probe distinguishes shared boundaries from overlapping interiors.
    static bool PlotEdges(double[][] a,double[][] b,double gap){
        double sign=0;
        for(int j=0;j<a.Length;j++)sign+=PlotSide(a[j],a[(j+1)%a.Length],b[0]);
        for(int j=0;j<a.Length;j++){
            var u=a[j];var v=a[(j+1)%a.Length];
            double dx=v[0]-u[0],dy=v[1]-u[1];
            double x=(u[0]+v[0])*.5-Math.Sign(sign)*dy*1e-6;
            double y=(u[1]+v[1])*.5+Math.Sign(sign)*dx*1e-6;
            bool inside=false;
            for(int k=0;k<b.Length;k++){
                var p=b[k];var q=b[(k+1)%b.Length];
                if(PlotSide(u,v,p)*PlotSide(u,v,q)<-1e-10&&PlotSide(p,q,u)*PlotSide(p,q,v)<-1e-10)return true;
                if((p[1]>y)!=(q[1]>y)&&x<p[0]+(q[0]-p[0])*(y-p[1])/(q[1]-p[1]))inside=!inside;
                if(gap>0){
                    double t=Clamp(((p[0]-u[0])*dx+(p[1]-u[1])*dy)/Math.Max(.0000001,dx*dx+dy*dy),0,1);
                    if(Sq(p[0]-u[0]-t*dx)+Sq(p[1]-u[1]-t*dy)<gap*gap)return true;
                }
            }
            if(inside)return true;
        }
        return false;
    }
    static bool PlotConflict(double[][] a,double[][] b,double gap=0){
        return PlotEdges(a,b,gap)||PlotEdges(b,a,gap);
    }
    // Move both ends of one edge along their own side rails. Keep four corners
    // and the original perspective. A concave authored ring is never deformed.
    Contour FitOutline(Contour box,IEnumerable<Contour> obstacles){
        var c=box;
        foreach(var f in obstacles){
            double gap=wetPlots.Contains(f)?.88*Math.Max(W,H)/Math.Min(W,H):0;
            if(f.right+gap<=c.left||f.left>=c.right+gap||f.bottom+gap<=c.top||f.top>=c.bottom+gap||
                !PlotConflict(c.ring,f.ring,gap))continue;
            if(c.ring.Length!=4)return null;
            Contour best=null;
            for(int side=0;side<4;side++){
                double low=0,high=.36;
                for(int step=0;step<10;step++){
                    double t=step==0?high:(low+high)*.5;
                    var p=(double[][])c.ring.Clone();
                    for(int j=0;j<2;j++){
                        int k=(side+j)%4;
                        var a=c.ring[k];var b=c.ring[(side+3-j)%4];
                        p[k]=new[]{R(a[0]+t*(b[0]-a[0])),R(a[1]+t*(b[1]-a[1]))};
                    }
                    if(PlotConflict(p,f.ring,gap)){
                        if(step==0)break;
                        low=t;
                    }else{
                        high=t;
                        var candidate=GroundPlot(p);
                        if(candidate!=null&&candidate.area>=box.area*.72&&(best==null||candidate.area>best.area))best=candidate;
                    }
                }
            }
            if(best==null)return null;
            c=best;
        }
        return c;
    }
    // Keep the largest convex piece outside each obstruction. Never translate
    // a building, expand it beyond the original footprint, or split one into many.
    Contour TrimPlot(Contour box,IEnumerable<Contour> barriers,bool traced=false){
        var current=box;
        foreach(var f in barriers){
            if(BriefOverlap(current,f)<=0)continue;
            if(shores.Contains(f)&&!PlotConflict(current.ring,f.ring,.48))continue;
            Contour best=null;var ring=f.ring;
            for(int j=0;j<ring.Length;j++){
                var a=ring[j];var b=ring[(j+1)%ring.Length];
                // QuickTrace rasterises banks with a three-pixel pen at 320 px.
                // Leave room for the pen and for rounding on the shorter axis.
                double gap=wetPlots.Contains(f)?.88*Math.Max(W,H)/Math.Min(W,H):.48;
                double pad=Math.Sqrt(Sq(a[0]-b[0])+Sq(a[1]-b[1]))*gap;
                var points=new List<double[]>();var prev=current.ring.Last();double v=PlotSide(a,b,prev)+pad;
                foreach(var p in current.ring){
                    double u=PlotSide(a,b,p)+pad;
                    if(u*v<0){
                        double t=v/(v-u);
                        points.Add(new[]{R(prev[0]+(p[0]-prev[0])*t),R(prev[1]+(p[1]-prev[1])*t)});
                    }
                    if(u<=0)points.Add(p);
                    prev=p;v=u;
                }
                Contour cut=GroundPlot(points.ToArray(),traced);
                if(cut!=null&&shores.Contains(f)&&PlotConflict(cut.ring,ring,gap-.03))continue;
                if(cut!=null&&cut.area>=box.area*.18&&Math.Min(cut.right-cut.left,cut.bottom-cut.top)>=1&&
                    (best==null||best.area<cut.area))best=cut;
            }
            if(best==null)return null;
            if(best.area<current.area-.0000001)current=best;
        }
        return current;
    }
    // Only shorten an estimated rectangle. Traced rings are never transformed.
    // Keep the largest dry slice, on the original site, including a bank margin.
    Contour DryEstimate(Contour original,IEnumerable<Contour> barriers){
        var c=original;
        foreach(var f in barriers){
            const double pad=.85;
            if(f.left>c.right+pad||f.right<c.left-pad||f.top>c.bottom+pad||f.bottom<c.top-pad)continue;
            if(shores.Contains(f)){
                if(c.ring==null)c.ring=BriefRing(c,0,0);
                c=FitOutline(c,new[]{f});
                if(c==null)return null;
                continue;
            }
            var options=new[]{
                new Contour{left=c.left,right=f.left-pad,top=c.top,bottom=c.bottom},
                new Contour{left=f.right+pad,right=c.right,top=c.top,bottom=c.bottom},
                new Contour{left=c.left,right=c.right,top=c.top,bottom=f.top-pad},
                new Contour{left=c.left,right=c.right,top=f.bottom+pad,bottom=c.bottom}
            };
            c=options.Where(p=>p.right-p.left>1&&p.bottom-p.top>1&&BriefSize(p)>=BriefSize(original)*.30)
                .OrderByDescending(BriefSize).FirstOrDefault();
            if(c==null)return null;
        }
        if(c!=original){
            c.area=BriefSize(c)*.0001;c.localArea=Math.Max(.002,c.area);
            c.ring=BriefRing(c,0,0);
        }
        return c;
    }
    // Only an authored centreline running inside most of the long axis can
    // disqualify an anonymous strip. A short crossing or a parallel street
    // beside a labelled building provides no such evidence.
    bool FollowsPath(Contour c,double[][] path){
        if(c.used||c.crossed||c.ring==null||explicitSites.Contains(c)||InkRole(c)!=0)return false;
        double dx=c.right-c.left,dy=c.bottom-c.top;
        bool wide=dx*W>=dy*H;
        if(Math.Max(dx*W,dy*H)<2.8*Math.Min(dx*W,dy*H)||RoofArea(c.ring)<.69*dx*dy)return false;
        int hits=0;
        for(int j=1;j<=11;j++){
            double x=wide?c.left+dx*j/12:c.X,y=wide?c.Y:c.top+dy*j/12;
            if(c.Encloses(x,y)&&Distance(path,x,y)<(wide?dy*H/W:dx)*.32)hits++;
        }
        return hits>=9;
    }
    void BriefStreet(string[] q){
        int i=q.Length%2==0?2:1;
        if(q.Length<i+4||q.Length>i+128||streets.Count>=192){unresolved++;return;}
        var path=new List<double[]>();
        for(;i<q.Length;i+=2){
            double x=X(q,i),y=X(q,i+1);
            if(path.Count==0||path.Last()[0]!=x||path.Last()[1]!=y)path.Add(new[]{x,y});
        }
        if(path.Count<2){unresolved++;return;}
        var pts=path.ToArray();
        if(q.Length%2==0&&q[1]!="-"){
            int j=pts.Length/2;
            Label(Simple(q[1]),(pts[j-1][0]+pts[j][0])*.5,(pts[j-1][1]+pts[j][1])*.5);
            if(labels.Count>0&&Text(labels.Last()[0])==Simple(q[1]))streetNames[pts]=labels.Last();
        }
        double width=(oblique?.024:.015)*Math.Min(W,H);
        streets.Insert(streets.Count/2,new object[]{oblique?"#8D9B9C":"#AC9676",R(width),pts});
        streets.Add(new object[]{oblique?"#D6DFDE":"#F1E1BE",R(width*.81),pts});
    }
    // Several estimates can refer to different wings of one traced roof.
    // Resolve them together before any estimate can displace that roof.
    // Never union the rectangles: require exactly one supporting polygon
    // per hint and broad joint coverage of its actual, possibly concave area.
    bool OnRoof(Contour site,Contour yard,double x,double y){
        return site.Encloses(x,y)&&(yard==null||!yard.Encloses(x,y));
    }
    Contour InnerSpace(Contour c){
        double[][] ring;
        return innerYards.TryGetValue(c,out ring)?new Contour{ring=ring}:null;
    }
    bool CoversWing(Contour roof,Contour hint){
        if(BriefOverlap(roof,hint)<.68*BriefSize(hint))return false;
        var yard=InnerSpace(roof);
        int hits=0;
        for(int y=0;y<9;y++)for(int x=0;x<9;x++)
            if(OnRoof(roof,yard,hint.left+(x+.5)*(hint.right-hint.left)/9,
                      hint.top+(y+.5)*(hint.bottom-hint.top)/9))hits++;
        return hits>=56;
    }
    Dictionary<string[],Tuple<Contour,double,double>> WingHints(string[][] ops){
        var result=new Dictionary<string[],Tuple<Contour,double,double>>();
        foreach(var group in ops.Where(q=>q[0]=="楼框"&&q.Length==6&&q[1]!="-").GroupBy(q=>q[1])){
            if(group.Count()<2)continue;
            var hits=new Dictionary<Contour,List<string[]>>();
            foreach(var q in group){
                double l=X(q,2),t=X(q,3),r=X(q,4),b=X(q,5);
                if(r-l<.35||b-t<.35||(r-l)*(b-t)>3800)continue;
                var box=new Contour{left=l,top=t,right=r,bottom=b};
                var candidates=shapes.Where(c=>!c.used&&!c.crossed&&!inkMarks.Contains(c)&&CoversWing(c,box)).Take(2).ToArray();
                if(candidates.Length!=1)continue;
                var roof=candidates[0];
                if(!hits.ContainsKey(roof))hits.Add(roof,new List<string[]>());
                hits[roof].Add(q);
            }
            foreach(var pair in hits){
                if(pair.Value.Count<2)continue;
                var a=pair.Key;
                var boxes=pair.Value.Select(q=>new Contour{left=X(q,2),top=X(q,3),right=X(q,4),bottom=X(q,5)}).ToArray();
                var yard=InnerSpace(a);
                // Pick the same interior anchor even if the agent reverses the hints.
                double best=Double.MaxValue,cx=0,cy=0;
                int total=0,covered=0;
                var votes=new int[boxes.Length];
                for(int y=0;y<13;y++)for(int x=0;x<13;x++){
                    double u=a.left+(a.right-a.left)*(x+.5)/13,v=a.top+(a.bottom-a.top)*(y+.5)/13;
                    if(!OnRoof(a,yard,u,v))continue;
                    total++;bool inside=false;
                    for(int j=0;j<boxes.Length;j++)if(boxes[j].Near(u,v,0)){votes[j]++;inside=true;}
                    if(!inside)continue;
                    covered++;
                    double d=Sq(x-6)+Sq(y-6);
                    if(d<best){best=d;cx=u;cy=v;}
                }
                if(total>=12&&covered>=total*.77&&votes.All(n=>n>=3)){
                    // A second name for this footprint needs normal review.
                    if(result.Values.Any(v=>v.Item1==a))continue;
                    var match=Tuple.Create(a,cx,cy);
                    foreach(var q in pair.Value)result[q]=match;
                }
            }
        }
        return result;
    }
    // A title/legend border may surround several separately marked items,
    // or be split across two consecutive fragments of the same margin.
    bool MarginalFrame(Contour c,Contour[] ignored,string[][] ops){
        if(c.used||c.crossed||c.ring==null||InkRole(c)==2||explicitSites.Contains(c)||
            c.left>2&&c.top>2&&c.right<98&&c.bottom<98||BriefSize(c)>480||
            RoofArea(c.ring)<.52*BriefSize(c)||RoofHintAt(c,ops,false))return false;
        double w=c.right-c.left,h=c.bottom-c.top;
        var parts=ignored.Where(a=>BriefOverlap(a,c)>.18*Math.Min(BriefSize(a),BriefSize(c))).ToArray();
        if(parts.Length>=2&&parts.Sum(a=>BriefOverlap(a,c))>.30*BriefSize(c)&&
            parts.Count(a=>a.X>=c.left-1&&a.X<=c.right+1&&a.Y>=c.top-1&&a.Y<=c.bottom+1)>=2)return true;
        if(c.ring.Length<6&&stains.ContainsKey(c))return false;
        var column=ignored.Where(a=>Math.Abs(a.X-c.X)<.20*w&&Math.Abs(a.right-a.left-w)<.31*w).ToArray();
        var row=ignored.Where(a=>Math.Abs(a.Y-c.Y)<.20*h&&Math.Abs(a.bottom-a.top-h)<.31*h).ToArray();
        return column.Any(a=>a.top<c.top&&a.bottom>=c.top-.45)&&column.Any(a=>a.bottom>c.bottom&&a.top<=c.bottom+.45)
            || row.Any(a=>a.left<c.left&&a.right>=c.left-.45)&&row.Any(a=>a.right>c.right&&a.left<=c.right+.45);
    }
    string[][] ApplyBrief(string[][] ops,System.Drawing.Image src){
        var info=new List<J>();
        var anchors=new List<Contour>();
        var estimates=new Dictionary<Contour,J>();
        var barriers=new List<Contour>();
        int before=shapes.Count,filtered=0,matched=0,approx=0,lines=streets.Count;
        briefInfo["perspective"]=oblique;
        briefInfo["perspectiveMode"]=perspectiveMode;
        var ignored=ops.Where(p=>p[0]=="忽略框"&&(p.Length==5||p.Length==6)).Select(p=>RegionBounds(p,p.Length-4)).ToArray();
        if(ignored.Length>1){
            int removed=shapes.RemoveAll(c=>MarginalFrame(c,ignored,ops));
            filtered+=removed;briefInfo["marginFrames"]=removed;
        }
        bool localSites=oblique&&ops.Any(q=>q[0]=="楼框");
        if(localSites&&!ops.Any(q=>In(q[0],"框","同类","分块"))){
            // Ink outside an explicit perspective inventory often depicts a
            // facade, windows or lettering. Only retain separately named sites.
            filtered+=shapes.RemoveAll(c=>InkRole(c)!=2);
        }
        bool surfaces=false;
        foreach(var shore in naturalWater){
            filtered+=ApplyShore(shore,barriers);
            surfaces=true;
        }
        Dictionary<string[],Tuple<Contour,double,double>> wings=null;
        var wingOwners=new HashSet<Contour>();
        foreach(string[] q in ops.Where(a=>BriefRow(a[0])).OrderBy(a=>a[0]=="楼框"?2:a[0]=="绿框"?1:0)){
            string k=q[0];
            if(k=="路经"||k=="路迹"){BriefStreet(q);continue;}
            int i=q.Length%2==1?1:2;
            int corners=(q.Length-i)/2;
            bool quad=In(k,"楼框","场框","水框","绿框")&&corners==4;
            bool poly=k=="楼框"&&corners>=5&&corners<=12;
            Require(corners==2||quad||poly,"区域参数为 名 左 上 右 下。楼框支持 4–12 个地面角点，场框、水框、绿框支持 4 个角点。");
            string name=i==1?"-":Simple(q[1]);
            Contour box;
            if(quad||poly){
                var pts=Enumerable.Range(0,corners).Select(j=>new[]{X(q,i+2*j),X(q,i+2*j+1)}).ToArray();
                if(quad&&PlotSide(pts[0],pts[1],pts[2])<0)Array.Reverse(pts,1,3);
                box=GroundPlot(pts,poly);
                if(box==null){unresolved++;notes.Add(name+(poly?" 地面外轮廓自交或退化，已略过。":" 四个地面角点未围成凸四边形，已略过。"));continue;}
                angledSites.Add(box);
            }else{
                double x=X(q,i),y=X(q,i+1),xx=X(q,i+2),yy=X(q,i+3);
                if(Math.Abs(xx-x)<.35||Math.Abs(yy-y)<.35){unresolved++;continue;}
                box=new Contour{left=Math.Min(x,xx),right=Math.Max(x,xx),top=Math.Min(y,yy),bottom=Math.Max(y,yy)};
                box.area=BriefSize(box)*.0001;box.localArea=Math.Max(.002,box.area);
                box.ring=BriefRing(box,0,0);
            }
            var row=new J{{"kind",k},{"name",name},{"extent",new[]{box.left,box.top,box.right,box.bottom}}};
            if(oblique&&!quad&&k=="场框"&&name!="-"&&src!=null){
                var fit=FitTrack(src,box,name);
                if(fit!=null){box=fit;quad=true;angledSites.Add(box);row["source"]="track-fit";}
            }
            if(quad||poly)row["corners"]=box.ring;
            info.Add(row);
            if(k!="楼框"){
                if(oblique&&k=="水框"&&Op(ops,"水面","")!="开"){
                    double wide=box.right-box.left,high=box.bottom-box.top;
                    bool band=(box.left<7||box.right>93||box.top<7||box.bottom>93)&&Math.Max(wide,high)>42&&Math.Max(wide,high)>Math.Min(wide,high)*2.7;
                    if(name.Contains("云")||name.Contains("道路")||name.EndsWith("路")||name=="-"&&(band||box.bottom<20)){
                        row["source"]="ambiguous-water";continue;
                    }
                }
                if(k=="场框"&&name=="-"){row["source"]="unknown";continue;}
                if(k=="绿框"&&!quad&&!oblique){
                    var green=paintedAreas.Where(p=>(string)p[0]=="#98BE74").Select(p=>GroundPlot((double[][])p[1],true,112))
                        .Where(p=>p!=null&&InsideFill(p,box)>.31&&InsideFill(box,p)>.31&&
                            (p.Encloses(box.X,box.Y)||box.Encloses(p.X,p.Y)||InsideFill(p,box)>.6))
                        .OrderByDescending(p=>InsideFill(p,box)*InsideFill(box,p)).FirstOrDefault();
                    if(green!=null){
                        // Preserve the original dry-limit estimate for neighbouring
                        // buildings. Only the visible lawn follows the actual fill.
                        barriers.Add(box);
                        filtered+=shapes.RemoveAll(a=>!a.used&&InsideFill(a,green)>.65&&!RoofHintAt(a,ops,false));
                        var at=BankPoint(green,box);Label(name,at[0],at[1]);
                        row["source"]="green-ink";surfaces=true;continue;
                    }
                }
                if(k=="绿框"&&oblique){
                    box=TrimPlot(box,barriers);
                    if(box==null){row["source"]="occluded";continue;}
                }
                if(k=="水框"&&!quad){
                    Contour[] coast;
                    if(!seededBanks.TryGetValue(q,out coast))coast=ShoreMatch(box);
                    bool retry=coast.Length==0&&localBanks!=null;
                    if(retry)coast=localBanks(box);
                    if(coast.Length>0){
                        foreach(var polygon in coast){
                            confirmedBasins.Add(Tuple.Create(box,polygon));
                            if(retry&&wetPlots.Any(p=>BriefOverlap(p,polygon)>0&&InsideFill(polygon,p)>.90))continue;
                            filtered+=ApplyShore(polygon,barriers);
                        }
                        var anchor=BankPoint(coast[0],box);
                        if(name!="-"&&InsideFill(box,coast[0])<.15){
                            row["checkWaterLabel"]=true;
                            notes.Add(name+" 的位置提示与岸线重叠较少，请对照原图核对名称和范围。");
                        }
                        Label(name,anchor[0],anchor[1]);
                        row["source"]=retry?"local-shoreline":"shoreline";row["parts"]=coast.Length;
                        surfaces=true;continue;
                    }
                    if(retry){
                        row["source"]="point-only";unresolved++;
                        if(name!="-")Label(name,box.X,box.Y);
                        notes.Add((name=="-"?"一处水域":name)+" 未找到可靠岸线，未将范围框铺成水面。");
                        continue;
                    }
                    row["source"]="water-estimate";
                    notes.Add("一处水域缺少连续岸线，范围按读图框估计。");
                }
                if(k=="水框")wetPlots.Add(box);
                if(k=="水框"||k=="场框"||k=="绿框")barriers.Add(box);
                // Coarse lawn and sports boxes can straddle adjacent wings.
                // Preserve distinct non-green stepped roofs crossing its edge.
                var keep=(k=="绿框"||k=="场框")&&!quad&&!oblique?new HashSet<Contour>(fillSites.Where(a=>
                    stains[a]!=4&&a.ring.Length>=6&&BriefOverlap(a,box)>0&&
                    RoofArea(a.ring)<BriefSize(a)*.89&&InsideFill(a,box)<(k=="场框"?.95:.84))):null;
                if(k=="场框"&&keep!=null&&keep.Count>0){
                    var clipped=FitOutline(box,keep.OrderByDescending(a=>a.area));
                    if(clipped!=null&&clipped!=box){
                        barriers[barriers.Count-1]=box=clipped;
                        row["extentUsed"]=new[]{box.left,box.top,box.right,box.bottom};
                        row["source"]="trimmed-field";
                    }
                }
                filtered+=shapes.RemoveAll(a=>fillSites.Contains(a)?(keep==null||!keep.Contains(a))&&InsideFill(a,box)>.5:
                    BriefOverlap(a,box)/BriefSize(a)>.54||BriefOverlap(a,box)/BriefSize(box)>.84&&BriefSize(a)<BriefSize(box)*1.6);
                if(k=="绿框"||oblique&&In(k,"水框","场框")){
                    for(int j=shapes.Count-1;j>=0;j--){
                        var a=shapes[j];
                        if(a.crossed||a.used||BriefOverlap(a,box)<=0||keep!=null&&keep.Contains(a)||fillSites.Contains(a)&&InsideFill(a,box)<.14)continue;
                        var cut=TrimPlot(a,new[]{box},true);
                        // A lawn may sit in a concavity or courtyard. An approximate
                        // box must not remove a whole wing of a traced planar site.
                        if(!oblique&&(cut==null||BriefSize(cut)<BriefSize(a)*.60))continue;
                        if(cut==null){shapes.RemoveAt(j);filtered++;continue;}
                        if(cut==a)continue;
                        a.left=cut.left;a.top=cut.top;a.right=cut.right;a.bottom=cut.bottom;
                        a.ring=cut.ring;a.area=cut.area;a.localArea=cut.localArea;
                    }
                }
                BriefSurface(box,k,name);surfaces=true;continue;
            }
            if(!quad&&!poly&&openPlots.Any(a=>a.Encloses(box.X,box.Y)&&
                BriefOverlap(a,box)>.65*BriefSize(box)&&BriefOverlap(a,box)>.33*BriefSize(a))){
                row["source"]="point-only";row["reason"]="uncertain-ground";
                if(name!="-")Label(name,box.X,box.Y);
                continue;
            }
            if(!oblique){
                if(wings==null)wings=WingHints(ops);
                Tuple<Contour,double,double> shared;
                if(wings.TryGetValue(q,out shared)){
                    var roof=shared.Item1;
                    if(wingOwners.Contains(roof)){
                        matched++;row["source"]="shared-outline";continue;
                    }
                    if(shapes.Contains(roof)){
                        shapes.Remove(roof);anchors.Add(roof);explicitSites.Add(roof);wingOwners.Add(roof);
                        roof.localArea=Math.Max(.002,roof.localArea);
                        captions.Add(new[]{"楼名",name,Fmt(shared.Item2),Fmt(shared.Item3)});
                        matched++;row["source"]="shared-outline";continue;
                    }
                }
            }
            if(box.area>.38||!quad&&!poly&&anchors.Any(a=>BriefOverlap(a,box)>.75*Math.Max(BriefSize(a),BriefSize(box)))){
                row["source"]="skipped";unresolved++;continue;
            }
            // An imprecise campus caption spanning individual wings must not merge them.
            Contour supported;
            if(ReadPlanInk&&!roofSupport.ContainsKey(q)&&!quad&&!poly&&name!="-"){
                var single=SingleWing(q,box,ops);
                if(single!=null)roofSupport[q]=single;
            }
            if(ReadPlanInk&&roofSupport.TryGetValue(q,out supported)&&shapes.Contains(supported)&&
               !anchors.Concat(barriers).Any(z=>PlotConflict(z.ring,supported.ring))){
                shapes.Remove(supported);anchors.Add(supported);explicitSites.Add(supported);
                matched++;row["source"]="paint-supported";row["cornersUsed"]=supported.ring;
                if(name!="-")captions.Add(new[]{"楼名",name,Fmt(box.X),Fmt(box.Y)});
                continue;
            }
            if(!oblique&&!poly&&!quad&&fillSites.Count>0){
                // Rectangle hints are locations. Several on touching wings
                // must not fragment one continuous, well-supported building.
                if(name=="-"){
                    var wing=shapes.Concat(anchors).FirstOrDefault(a=>(fillSites.Contains(a)||stains.ContainsKey(a))&&!a.crossed&&
                        BriefSize(a)>1.32*BriefSize(box)&&InsideFill(box,a)>.38);
                    if(wing!=null){
                        explicitSites.Add(wing);matched++;row["source"]="part-of-fill";continue;
                    }
                }
                var parts=shapes.Where(a=>fillSites.Contains(a)&&!a.used&&!a.crossed&&BriefSize(a)>.032*BriefSize(box)&&InsideFill(a,box)>.61).ToArray();
                if(parts.Length>1&&parts.Sum(a=>a.area)*10000>.26*BriefSize(box)){
                    foreach(var wing in parts)explicitSites.Add(wing);
                    if(name!="-")captions.Add(new[]{"区名",name,Fmt(box.left),Fmt(box.top),Fmt(box.right),Fmt(box.bottom)});
                    row["source"]="fill-parts";row["count"]=parts.Length;matched++;continue;
                }
            }
            var members=shapes.Where(a=>!a.crossed&&!a.used&&!anchors.Contains(a)&&BriefOverlap(a,box)>.70*BriefSize(a)
                &&BriefSize(a)>.055*BriefSize(box)&&BriefSize(a)<.57*BriefSize(box)).ToArray();
            if(!quad&&!poly&&!oblique&&members.Length>=2&&members.Sum(a=>BriefOverlap(a,box))>.32*BriefSize(box)){
                foreach(var wing in members)explicitSites.Add(wing);
                if(name!="-")captions.Add(new[]{"区名",name,Fmt(box.left),Fmt(box.top),Fmt(box.right),Fmt(box.bottom)});
                matched++;row["source"]="wings";continue;
            }
            var found=shapes.Where(a=>!quad&&!poly&&!oblique&&!a.crossed&&!a.used&&!anchors.Contains(a))
                .Select(a=>new{a,score=BriefOverlap(a,box)/Math.Max(.001,BriefSize(a)+BriefSize(box)-BriefOverlap(a,box))})
                .Where(p=>p.score>=.42).OrderByDescending(p=>p.score).FirstOrDefault();
            // Reuse the ordinary constrained estimate and report it as approximate.
            // Never close a polygon, an unlabelled site, or a proven solid footprint.
            if(found!=null&&name!="-"&&outlinedSites.Contains(found.a)&&!found.a.Encloses(box.X,box.Y)
                &&DryEstimate(box,barriers)==box){
                found=null;
                row["outlineOnly"]=true;
            }
            var c=quad||poly?FitOutline(box,barriers.Concat(anchors)):oblique?TrimPlot(box,barriers.Concat(anchors)):found==null?DryEstimate(box,barriers):found.a;
            if(found==null&&!poly&&!quad&&smallRoofs.Count>0){
                var local=LocalRoof(box,anchors);
                if(local!=null){
                    groupedRoofs.Add(local);anchors.Add(local);explicitSites.Add(local);
                    matched++;row["source"]="cluster-ink";row["cornersUsed"]=local.ring;
                    if(name!="-")captions.Add(new[]{"楼名",name,Fmt(local.X),Fmt(local.Y)});
                    continue;
                }
            }
            if(c==null){
                row["source"]="point-only";
                Label(name,box.X,box.Y);
                if(name!="-")notes.Add(name+" 与已有地物重叠，仅保留位置。");
                continue;
            }
            if(found==null){
                approx++;row["source"]=poly?"ground-outline":quad?(c==box?"ground-quad":"trimmed-quad"):c==box?"agent-box":"trimmed-box";
                Contour patch=null;
                if(!quad&&!poly&&patchRoofs.TryGetValue(q,out patch)&&
                   !barriers.Concat(anchors).Any(other=>PlotConflict(other.ring,patch.ring))){
                    c=patch;row["source"]="local-paint";row["cornersUsed"]=patch.ring;
                }
                if(quad||poly){angledSites.Add(c);row["cornersUsed"]=c.ring;}
                if(c!=box)row["extentUsed"]=new[]{c.left,c.top,c.right,c.bottom};
                if(!oblique&&!quad&&!poly&&fillSites.Count>0&&c!=patch)estimates[c]=row;
            }
            else{matched++;row["source"]="traced";shapes.Remove(c);}
            filtered+=shapes.RemoveAll(a=>!anchors.Contains(a)&&BriefOverlap(a,box)/BriefSize(a)>.65&&BriefSize(a)<BriefSize(box)*1.6&&
                (!fillSites.Contains(a)||InsideFill(a,c)>.38));
            anchors.Add(c);explicitSites.Add(c);c.localArea=Math.Max(.002,c.localArea);
            if(name!="-"){
                double u=c.X,v=c.Y;
                if(!c.Encloses(u,v)){
                    for(int m=1;m<10&&!c.Encloses(u,v);m++)for(int n=1;n<10;n++){
                        u=c.left+(c.right-c.left)*m*.1;v=c.top+(c.bottom-c.top)*n*.1;
                        if(c.Encloses(u,v))break;
                    }
                }
                captions.Add(new[]{"楼名",name,Fmt(u),Fmt(v)});
            }
        }
        // Where nearly every prompted footprint misses the ink, the page may be
        // a perspective sketch. Reject unsupported fragments at a very different
        // scale, unless a local caption, grouped district or palette confirms them.
        int fragments=0;
        if(approx>=3&&matched*4<matched+approx&&before>=12&&anchors.Count>0&&
            !ops.Any(q=>In(q[0],"色样","分块","同类","等高距","点高","线高"))){
            double typical=anchors.Select(BriefSize).OrderBy(x=>x).ElementAt(anchors.Count/2);
            fragments=shapes.RemoveAll(c=>!explicitSites.Contains(c)&&InkRole(c)==0&&
                (BriefSize(c)<typical*.16||c.area<typical*.000006));
        }
        briefInfo["lowConfidenceFragments"]=fragments;
        if(oblique&&barriers.Count+anchors.Count>0)
            filtered+=shapes.RemoveAll(c=>!explicitSites.Contains(c)&&barriers.Concat(anchors).Any(b=>BriefOverlap(c,b)>.08*BriefSize(c)&&(!shores.Contains(b)||InsideFill(c,b)>.08)));
        // An estimated rectangle grazing a neighbouring roof should yield
        // to the painted outline, not knock the whole neighbour out.
        foreach(var entry in estimates){
            var c=entry.Key;
            if(c.ring.Length!=4)continue;
            // A named compound can have several distinct roof polygons.
            // Let its major wings constrain nearby estimates just like a
            // single matched anchor. Tiny annexes should not move a block.
            var adjusted=FitOutline(c,explicitSites.Where(a=>fillSites.Contains(a)&&
                (anchors.Contains(a)||a.area>.22*c.area)&&BriefOverlap(c,a)>0&&InsideFill(c,a)<.21)
                .OrderByDescending(a=>a.area).ThenBy(a=>a.top).ThenBy(a=>a.left));
            // A small rectangle estimated by the reader can graze a much
            // larger adjacent wing even when no prompt named that neighbour.
            // Only trim the estimated rectangle. Authored corners stay fixed.
            if(ReadPlanInk&&adjusted==c){
                var near=shapes.Where(a=>fillSites.Contains(a)&&!a.used&&!a.crossed&&
                    !innerYards.ContainsKey(a)&&a.ring.Length>=6&&a.area>.025&&
                    BriefOverlap(c,a)>0&&RoofArea(a.ring)>1.45*RoofArea(c.ring)&&InsideFill(c,a)<.18);
                var inset=FitOutline(c,near.OrderByDescending(a=>a.area));
                if(inset!=null&&inset!=c&&inset.area>=.84*c.area&&inset.Encloses(c.X,c.Y))adjusted=inset;
            }
            if(adjusted==null||adjusted==c)continue;
            c.left=adjusted.left;c.right=adjusted.right;c.top=adjusted.top;c.bottom=adjusted.bottom;
            c.ring=adjusted.ring;c.area=adjusted.area;
            entry.Value["source"]="trimmed-box";
            entry.Value["extentUsed"]=new[]{c.left,c.top,c.right,c.bottom};
        }
        shapes.InsertRange(0,anchors);
        AddClusterSites();
        if(ReadGroundInk&&lines==0)ResolveDrawnRoads();
        if(ReadPlanInk&&streets.Count>lines){
            // BriefStreet appends one centreline per path to the second half.
            var paths=streets.Skip((streets.Count+lines)/2).Select(q=>(double[][])q[2]).ToArray();
            int count=shapes.RemoveAll(c=>paths.Any(p=>FollowsPath(c,p)));
            if(count>0){filtered+=count;briefInfo["roadStrips"]=count;}
        }
        foreach(var pair in crossings)if(wetPlots.Contains(pair.Item1)&&wetPlots.Contains(pair.Item2)&&paintedAreas.Count<48)
            paintedAreas.Add(new object[]{"#B09A82",pair.Item3});
        briefInfo["regions"]=info;briefInfo["before"]=before;briefInfo["filtered"]=filtered;
        briefInfo["traced"]=matched;briefInfo["approximated"]=approx;
        briefInfo["paths"]=(streets.Count-lines)/2;briefInfo["surfaces"]=surfaces;
        if(approx>0)notes.Add(approx+" 处按读图估框建模，边界为近似。");
        return ops.Where(q=>!BriefRow(q[0])&&q[0]!="色样").ToArray();
    }
 }
}
