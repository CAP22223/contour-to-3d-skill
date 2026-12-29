using System;
using System.Collections.Generic;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 sealed partial class QuickPlan {
    // Use actual ground polygons: after Surfaces() bridge pixels are walkable.
    // Keep authored flyovers and footbridges. A disconnected deck is a review
    // finding, never grounds for inventing an additional stream.
    void CheckCrossings(string[][] ops){
        if(!colourBrief||decks.Count==0)return;
        var water=trace.Water.Select(p=>GroundPlot(p,true,112)).Where(c=>c!=null).ToArray();
        int id=0;
        foreach(var a in ops.Where(q=>q[0]=="桥")){
            var d=decks[id++];int wet=0;
            for(int j=0;j<=40;j++){
                double t=j*.025;
                double x=((1-t)*(d[0][0]+d[3][0])+t*(d[1][0]+d[2][0]))*.5;
                double y=((1-t)*(d[0][1]+d[3][1])+t*(d[1][1]+d[2][1]))*.5;
                if(water.Any(c=>c.Encloses(x,y)))wet++;
            }
            bool ends=trace.Allowed(X(a,2),X(a,3))&&trace.Allowed(X(a,4),X(a,5));
            var fact=new J{{"kind","bridge"},{"name",a[1]},{"deck",id},{"wetSamples",wet},{"walkableEnds",ends}};
            sceneFacts.Add(fact);
            if(wet==0||wet==41||!ends){
                string reason=wet==0?"桥下未识别到水面":wet==41?"桥面两端均在水中":"桥端没有接到可通行地面";
                fact["review"]=reason;notes.Add("第 "+id+" 座"+reason+"，请核对过桥位置。");
            }
        }
    }
    readonly Dictionary<string[],Contour[]> seededBanks=new Dictionary<string[],Contour[]>();
    // Only use the fallback if several independent water seeds agree on a
    // flat achromatic material and the colour recogniser found no banks.
    // Colour and hand-authored outlines retain precedence.
    void ReadNeutralWater(byte[] grey,byte[] tone,int w,int h,string[][] ops){
        if(tone==null||shores.Count!=0||naturalWater.Count!=0||trace.Water.Count!=0||
           Op(ops,"水面","自动")=="关")return;
        var hints=ops.Where(q=>q[0]=="水框"&&(q.Length==5||q.Length==6))
                     .Select(q=>new{q,b=RegionBounds(q,q.Length-4)}).Where(k=>k.b!=null).ToArray();
        if(hints.Length<2||tone.Count(z=>(z&1)!=0)<.91*tone.Length)return;
        var votes=new int[256];var levels=new Dictionary<string[],int>();
        foreach(var hint in hints){
            var hist=new int[256];var b=hint.b;
            for(int y=0;y<15;y++)for(int x=0;x<15;x++){
                int i=Math.Min(w-1,(int)(w*.01*(b.left+(b.right-b.left)*(x+.5)/15)));
                int j=Math.Min(h-1,(int)(h*.01*(b.top+(b.bottom-b.top)*(y+.5)/15)));
                hist[grey[i+j*w]]++;
            }
            int mode=Array.IndexOf(hist,hist.Max());
            if(mode<55||mode>236||hist.Skip(mode-5).Take(11).Sum()<112)continue;
            levels[hint.q]=mode;
            for(int i=mode-6;i<=mode+6;i++)votes[i]++;
        }
        if(votes.Max()<2)return;
        int level=(int)Math.Round(levels.Values.Where(v=>Math.Abs(v-Array.IndexOf(votes,votes.Max()))<=6).Average());
        int n=w*h;var ink=new bool[n];
        for(int j=1;j<h-1;j++)for(int i=1;i<w-1;i++){
            int t=i+j*w;if(Math.Abs(grey[t]-level)>13)continue;
            int good=0;
            for(int a=-w;a<=w;a+=w)for(int b=-1;b<=1;b++)if(Math.Abs(grey[t+a+b]-level)<=13)good++;
            ink[t]=good>=6;
        }
        if(ink.Count(a=>a)>n*.64)return;
        var marks=hints.Where(a=>levels.ContainsKey(a.q)&&Math.Abs(levels[a.q]-level)<=10).ToArray();
        var seed=new bool[n];
        foreach(var a in marks){
            var c=a.b;
            for(int y=(int)(c.top*h*.01);y<c.bottom*h*.01&&y<h;y++)
            for(int x=(int)(c.left*w*.01);x<c.right*w*.01&&x<w;x++)seed[y*w+x]=true;
        }
        var mask=new bool[n];var queue=new int[n];
        var step=new[]{1,-1,w,-w};
        for(int t=0;t<n;t++){
            if(!seed[t]||!ink[t])continue;
            int m=1,votesHere=0;queue[0]=t;ink[t]=false;
            for(int j=0;j<m;j++){
                int a=queue[j];if(seed[a])votesHere++;
                foreach(int d in step)if(ink[a+d]){ink[a+d]=false;queue[m++]=a+d;}
            }
            if(m<Math.Max(24,n/1000)||votesHere<20)continue;
            for(int j=0;j<m;j++)mask[queue[j]]=true;
        }
        // Decompose across islands, preserving negative space. The existing
        // water format is a union of simple rings and has no hole operator.
        foreach(var a in ops.Where(q=>q[0]=="桥"))UnderBridge(mask,w,h,a);
        // Close narrow pen strokes inside the river. A row of lettering
        // cannot seed a body; this runs only on the accepted components.
        for(int pass=0;pass<2;pass++){
            var next=(bool[])mask.Clone();
            for(int t=w+1;t<n-w-1;t++)if(t%w!=0&&t%w!=w-1){
                int count=0;
                for(int j=-w;j<=w;j+=w)for(int i=-1;i<=1;i++)if(mask[t+j+i])count++;
                next[t]=count>=5;
            }
            mask=next;
        }
        var parts=new List<Contour>();
        SplitWet(mask,0,w,w,h,0,parts);
        if(parts.Count==0||parts.Count>20)return;
        var accepted=marks.Where(a=>parts.Any(c=>InsideFill(a.b,c)>.13)).ToArray();
        if(accepted.Length<2)return;
        foreach(var a in accepted){
            var near=parts.Where(c=>BriefOverlap(a.b,c)>0&&InsideFill(a.b,c)>.01).OrderByDescending(c=>InsideFill(a.b,c)).ToArray();
            if(near.Length>0)seededBanks[a.q]=near;
        }
        foreach(var c in parts){naturalWater.Add(c);shores.Add(c);}
        sceneFacts.Add(new J{{"kind","seeded-water"},{"anchors",accepted.Length},{"rings",parts.Count}});
    }
    static void UnderBridge(bool[] wet,int w,int h,string[] a){
        // Bridge ink can split a single river into two disconnected parts.
        // Join only the short transects with wet evidence on BOTH sides.
        double x=X(a,2)*w/100,y=X(a,3)*h/100,u=X(a,4)*w/100,v=X(a,5)*h/100;
        double dx=u-x,dy=v-y,len=Math.Sqrt(dx*dx+dy*dy);
        if(len<3)return;
        double max=Math.Min(.048,Num(a,6,5,1,25)*.015+.011)*w;
        var original=(bool[])wet.Clone();
        for(double t=0;t<=len;t+=.5){
            Func<int,int> at=k=>{
                // A centreline at n + 0.5 must still visit every row/column.
                // Rounding ties to even skips alternate pixels and cuts a dry seam.
                int i=(int)Math.Floor(x+(t*dx-k*dy)/len+.5),j=(int)Math.Floor(y+(t*dy+k*dx)/len+.5);
                return i<1||j<1||i>=w-1||j>=h-1?0:j*w+i;
            };
            int lo=1,hi=1;
            while(lo<=max&&!original[at(-lo)])lo++;
            while(hi<=max&&!original[at(hi)])hi++;
            if(lo>max||hi>max)continue;
            for(int k=-lo;k<=hi;k++){int p=at(k);if(p!=0)wet[p]=true;}
        }
    }
    static void SplitWet(bool[] mask,int from,int to,int w,int h,int depth,List<Contour> parts){
        var cut=new bool[mask.Length];
        for(int y=0;y<h;y++)Array.Copy(mask,y*w+from,cut,y*w+from,to-from);
        var raw=QuickTrace.Shorelines(cut,w,h,.28).ToArray();
        var rings=raw.Select(p=>GroundPlot(p,true,112)).Where(c=>c!=null&&c.area>.0006).ToArray();
        if(depth<4&&to-from>=14&&rings.Sum(r=>r.area)<.94*cut.Count(z=>z)/mask.Length){
            int mid=(from+to)/2;
            SplitWet(mask,from,mid,w,h,depth+1,parts);
            SplitWet(mask,mid,to,w,h,depth+1,parts);
            return;
        }
        int offending=-1,most=0;
        foreach(var c in rings){
            for(int x=Math.Max(from,(int)(c.left*w*.01))+2;x<Math.Min(to,(int)(c.right*w*.01))-2;x+=3){
                int dry=0;
                for(int y=Math.Max(1,(int)(c.top*h*.01));y<Math.Min(h-1,(int)(c.bottom*h*.01));y+=3)
                    if(!mask[y*w+x]&&!mask[y*w+x-1]&&!mask[y*w+x+1]&&!mask[(y-1)*w+x]&&!mask[(y+1)*w+x]&&
                       c.Encloses(100.0*(x+.5)/w,100.0*(y+.5)/h))dry++;
                if(dry>most){most=dry;offending=x;}
            }
        }
        if(most>Math.Max(4,h/90)&&depth<4&&offending>from+2&&offending<to-2){
            SplitWet(mask,from,offending,w,h,depth+1,parts);
            SplitWet(mask,offending,to,w,h,depth+1,parts);
        }else parts.AddRange(rings);
    }
    void RemoveDecorativeWater(){
        if(nonGround.Count==0)return;
        Func<Contour,bool> off=c=>c!=null&&nonGround.Any(q=>InsideFill(c,q)>.90);
        naturalWater.RemoveAll(c=>off(c));shores.RemoveAll(c=>off(c));
        trace.Water.RemoveAll(p=>off(GroundPlot(p,true,112)));
    }
 }
}
