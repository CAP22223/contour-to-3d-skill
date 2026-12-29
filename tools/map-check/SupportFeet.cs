using System;
using System.Linq;
using System.Collections.Generic;

partial class Admission {
 sealed partial class QuickPlan {
    // Parse through the workbench validator. Probe the lowermost face, never
    // the bounding rectangle of roofs, crowns or empty arches.
    sealed class FootSketch {
        double l=double.MaxValue,r=double.MinValue,b=double.MaxValue,t=double.MinValue,
               bottom=double.MaxValue,top=double.MinValue;
        readonly List<double[]> probes=new List<double[]>();
        void Include(double x,double y,double z){
            l=Math.Min(l,x);r=Math.Max(r,x);b=Math.Min(b,y);t=Math.Max(t,y);
            bottom=Math.Min(bottom,z);top=Math.Max(top,z);
        }
        public void Part(string kind,int copies,double[] p){
            for(int k=0;k<copies;k++){
                Action<double,double,double,bool> vertex=(x,y,level,test)=>{
                    if(copies==2&&k==1)x=-x;
                    else for(int i=0;i<k;i++){double old=x;x=-y;y=old;}
                    Include(x,y,level);
                    if(test)probes.Add(new[]{x,y,level});
                };
                double u=p[0],v=p[1],h=p[2],a=p[3];
                if(kind=="P"||kind=="R"){
                    for(int i=0;i<(kind=="P"?9:6);i+=3)vertex(p[i],p[i+1],p[i+2],false);
                    continue;
                }
                double d=p.Length==4?a:p[4],z=p.Length>=6?p[5]:kind=="C"?d:a;
                if(kind=="O"){z=a+d;a=d=z;}
                if(kind=="B"){a*=.5;d*=.5;z*=.5;}
                if(kind=="C"){z*=.5;d=a;}
                double angle=kind=="B"&&p.Length==7?p[6]*Math.PI/180:0;
                var co=Math.Cos(angle);var si=Math.Sin(angle);
                vertex(u,v,h-z,kind!="O");
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                    if(i==0&&j==0)continue;
                    double x=i*a*co-j*d*si,y=j*d*co+i*a*si;
                    vertex(u+x,v+y,h+z,false);
                    if(kind=="B"||kind=="C"&&i*j==0)
                        vertex(u+x*.82,v+y*.82,h-z,true);
                    if(kind=="C"&&p.Length==6)vertex(u+i*p[4],v+j*p[4],h+z,false);
                }
            }
        }
        public double[][] Result(){
            double size=Math.Max(top-bottom,Math.Max(r-l,t-b));
            if(size<.0001)return new double[0][];
            return probes.Where(p=>p[2]-bottom<=size*.0001).Select(p=>
                new[]{(p[0]-(l+r)*.5)/size,(p[1]-(t+b)*.5)/size}).ToArray();
        }
    }
    readonly Dictionary<string,double[][]> footCache=new Dictionary<string,double[][]>();
    double[][] SupportFeet(ViewMark v){
        if(!forms.ContainsKey(v.type)&&In(v.type,"水塔","椅","灯"))return new double[0][];
        string parts=v.type=="门"?PortalParts(v.tint):Shape(v.type,v.tint);
        double[][] feet;
        if(!footCache.TryGetValue(parts,out feet)){
            var f=new FootSketch();
            viewer.Form("测点",parts,f.Part);
            footCache[parts]=feet=f.Result();
        }
        return feet;
    }
    // Work in map-width units for both axes. Only the support probes and
    // centre are claimed, never the empty area under a roof or arch.
    sealed class FootClaim {
        public readonly double x,y,width;
        public readonly double[][] points;
        public FootClaim(ViewMark v,double x,double y,double width,double aspect){
            this.x=x;this.y=y*aspect;this.width=width;
            double a=v.angle*Math.PI/180,c=width*Math.Cos(a),s=width*Math.Sin(a);
            points=v.feet.Select(p=>new[]{x+c*p[0]-s*p[1],this.y-s*p[0]-c*p[1]}).ToArray();
        }
        bool Near(double u,double z,double radius2){
            return Sq(x-u)+Sq(y-z)<radius2;
        }
        // Same symmetric contact rule as SiteRecovery.js. Reject coincident
        // supports with a much tighter tolerance than the anchor clearance.
        public bool Conflicts(FootClaim q){
            if(!Near(q.x,q.y,Sq(.8*(width+q.width))))return false;
            double size=Math.Min(width,q.width),r=Sq(.20*size),foot=Sq(.01*size);
            if(Near(q.x,q.y,r))return true;
            foreach(var b in q.points)if(Near(b[0],b[1],r))return true;
            foreach(var p in points){
                if(q.Near(p[0],p[1],r))return true;
                foreach(var b in q.points)
                    if(Sq(p[0]-b[0])+Sq(p[1]-b[1])<foot)return true;
            }
            return false;
        }
    }
    string FootConflict(ViewMark v,FootClaim claim,Dictionary<string,object> fact){
        bool tentative=false;
        foreach(var p in claim.points){
            double u=p[0],z=p[1]*W/H;
            if(u<0||z<0||u>100||z>100)return "支点超出地图";
            if(v.floating){
                if(decks.Any(d=>new Contour{ring=d}.Encloses(u,z)))return "支点压到桥面";
                if(trace.Allowed(u,z)&&!trace.Water.Any(d=>new Contour{ring=d}.Encloses(u,z))){
                    if(givenWater.Any(q=>q.Encloses(claim.x,claim.y*W/H)))return "支点离开水面";
                    tentative=true;
                }
            }else if(WaterSupport(u,z)){
                if(!In(v.surface,"自动","随图")||givenWater.Any(q=>q.Encloses(u,z)))return "支点落入水域";
                tentative=true;
            }
            if(explicitSites.Any(q=>q.Encloses(u,z))||
               blocks.Concat(solidPads).Any(q=>InApron((double[][])q[2],u,z,.04,.04)))
                return "支点与已确认建筑重叠";
        }
        // An estimated shore can be off by several brush widths. A soft
        // symbol with a valid centre keeps its position and a review note.
        if(tentative){
            fact["supportReview"]="部分支点跨推断岸线";
            notes.Add(v.name+" 的中心落点有效，部分支点跨推断岸线，请核对。");
        }
        return null;
    }
 }
}
