using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    // Infer a paper boundary in the original coordinate system. We never
    // crop, warp or rescale the user's drawing or the agent's annotations.
    sealed class PaperEdge {
        public double m,b;
        public double At(double k){return m*k+b;}
    }
    PaperEdge[] sheet;
    byte[] sheetMask;
    byte backingTone;
    int sheetWidth,sheetHeight;
    bool testedSheet,offSheetRemoved;
    static double Middle(List<double> seq){seq.Sort();return seq[seq.Count/2];}

    // Ignore the corners of rotated sheets when estimating edge directions.
    // Use median slopes from separated samples so stray marks are cheap.
    static PaperEdge EdgeFit(int[] v,int lo,int hi){
        var slopes=new List<double>();
        int span=hi-lo,step=Math.Max(1,span/22);
        for(int i=lo+span/6;i<hi-span/6;i+=step)
            for(int j=i+span/5;j<=hi-span/6;j+=step)slopes.Add((v[j]-v[i])/(double)(j-i));
        if(slopes.Count==0)return null;
        double m=Middle(slopes);
        slopes.Clear();
        for(int i=lo;i<=hi;i++)slopes.Add(v[i]-m*i);
        double b=Middle(slopes);
        if(Math.Abs(m)<=.58&&slopes.Count(d=>Math.Abs(d-b)<=2.25)>=.66*(span+1))
            return new PaperEdge{m=m,b=b};
        // A deep pen-coloured notch can bias the middle sample. Only trust
        // an axis-aligned alternative with stronger support across the side.
        slopes.Clear();
        for(int i=lo;i<=hi;i++)slopes.Add(v[i]);
        b=Middle(slopes);
        return slopes.Count(d=>Math.Abs(d-b)<=1)>=.75*(span+1)?new PaperEdge{b=b}:null;
    }
    void FindSheet(int[] rgb,int w,int h,int[] queue,byte[] mask){
        testedSheet=true;
        var red=new List<double>();var blue=new List<double>();var lum=new List<double>();
        int inset=Math.Max(1,Math.Min(w,h)/42);
        for(int y=inset;y<h-inset;y++)for(int x=inset;x<w-inset;x++){
            if(y!=inset&&x!=inset&&y!=h-1-inset&&x!=w-1-inset)continue;
            int p=rgb[y*w+x],g=(p>>8)&255,r=p>>16,b=p&255;
            red.Add(r-g);blue.Add(b-g);lum.Add((r+2*g+b)/4);
        }
        double dr=Middle(red),db=Middle(blue),light=Middle(lum),tint=Math.Abs(dr)+Math.Abs(db);
        int neutral=(int)Math.Round(light-(dr+db)/4);
        backingTone=PigHue(neutral+(int)dr,neutral,neutral+(int)db);
        int surround=0;
        for(int i=0;i<rgb.Length;i++){
            int p=rgb[i],g=(p>>8)&255,r=p>>16,b=p&255;
            int v=(r+2*g+b)/4;
            bool bg=Math.Abs(v-light)<44&&Math.Abs(r-g-dr)+Math.Abs(b-g-db)<52;
            mask[i]=(byte)(bg?1:0);
            if(bg)surround++;
        }
        // No strong frame on a full-bleed image or a scan on blank paper.
        if(surround<rgb.Length*.11||surround>rgb.Length*.82)return;
        int[] jumps={1,-1,w,-w};
        for(int i=0;i<rgb.Length;i++){
            if(mask[i]!=0)continue;
            int n=1,l=w,r=0,t=h,b=0,paper=0;
            queue[0]=i;mask[i]=2;
            for(int j=0;j<n;j++){
                int a=queue[j],x=a%w,y=a/w;
                l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                int p=rgb[a],g=(p>>8)&255,u=p>>16,v=p&255;
                int value=(u+2*g+v)/4,saturation=Math.Abs(u-g)+Math.Abs(v-g);
                // Paper fibres or pencil shading should be lighter or more
                // neutral than the surrounding material, not just different.
                if(saturation<60&&(value>light+32||saturation<tint-45&&value>light-28))paper++;
                foreach(int jump in jumps){
                    if((jump==-1&&x==0)||(jump==1&&x==w-1))continue;
                    int z=a+jump;
                    if(z<0||z>=rgb.Length||mask[z]!=0)continue;
                    mask[z]=2;queue[n++]=z;
                }
            }
            if(n<rgb.Length*.23||paper<n*.095||r-l<w*.40||b-t<h*.40||l<1||t<1||r>=w-1||b>=h-1)continue;
            int[] left=Enumerable.Repeat(w,h).ToArray(),right=new int[h];
            int[] top=Enumerable.Repeat(h,w).ToArray(),bottom=new int[w];
            for(int j=0;j<n;j++){
                int a=queue[j],x=a%w,y=a/w;
                left[y]=Math.Min(left[y],x);right[y]=Math.Max(right[y],x);
                top[x]=Math.Min(top[x],y);bottom[x]=Math.Max(bottom[x],y);
            }
            var sides=new[]{EdgeFit(left,t,b),EdgeFit(right,t,b),EdgeFit(top,l,r),EdgeFit(bottom,l,r)};
            if(sides.Any(e=>e==null))continue;
            // Four visible corners and background on the far side of each
            // line are required. A clipped outline cannot pass this test.
            bool valid=true;
            double area=0;
            for(int f=0;f<4;f++){
                var e=sides[f];bool vertical=f<2;
                double low=0,high=0;
                for(int k=0;k<2;k++){
                    var opposite=sides[(vertical?2:0)+k];
                    double y=(opposite.m*e.b+opposite.b)/(1-opposite.m*e.m);
                    if(k==0)low=y;else high=y;
                    if(y<1||y>(vertical?h:w)-2)valid=false;
                }
                if(high-low<.38*(vertical?h:w))valid=false;
                int edges=0;
                for(int k=1;k<=31;k++){
                    int y=(int)Math.Round(low+(high-low)*k/32),x=(int)Math.Round(e.At(y));
                    int dir=(f&1)==0?1:-1;
                    if(x<3||x>=(vertical?w:h)-3||y<0||y>=(vertical?h:w))continue;
                    int a=vertical?y*w+x:x*w+y,d=dir*(vertical?1:w);
                    if(mask[a-3*d]==1&&mask[a+2*d]==2)edges++;
                }
                if(edges<19)valid=false;
                if(vertical)area+=(f==0?-1:1)*(high-low)*e.At((low+high)/2);
            }
            if(!valid||n<area*.73||n>area*1.13)continue;
            // Two plausible pages in one photograph have no unique crop.
            if(sheet!=null){sheet=null;return;}
            sheet=sides;sheetWidth=w;sheetHeight=h;sheetMask=mask;
        }
    }

    // Bright repeated pen strokes on a rounded fill of the backing colour
    // are weak evidence of a roof. Leave it for a label or a ground hint.
    static bool PatternedFill(Contour c,byte[] grey,int w,int h){
        if(c.ring.Length<8||GridWalls(c.ring)||RoofArea(c.ring)>.88*BriefSize(c))return false;
        int dx=(int)((c.right-c.left)*w*.01),dy=(int)((c.bottom-c.top)*h*.01);
        if(Math.Min(dx,dy)<36)return false;
        int l=(int)(c.left*w*.01),t=(int)(c.top*h*.01),votes=0;
        if(l<0||t<0||l+dx>w||t+dy>h)return false;
        int pad=Math.Max(3,dy/19);
        for(int k=0;k<9;k++){
            int x=l+dx*(k+4)/16,last=-dy,strokes=0;
            for(int y=dy/6;y<dy-dy/6;y++){
                int i=(t+y)*w+x;
                if(y-last>2*pad&&grey[i]>Math.Max(grey[i-pad*w],grey[i+pad*w])+32){
                    strokes++;last=y;
                }
            }
            if(strokes>=3)votes++;
        }
        return votes>=7;
    }
    // A vote over neighbouring pencil marks sometimes fills a very thin
    // outline, connecting a real roof to the surrounding board. Revisit
    // only the raw pigment of a well-supported frame; never crop the photo.
    void RestoreSheetInk(byte[] hue,byte[] grey,int w,int h,int[] queue,bool[] seen,string[] types,string[][] ops){
        if(sheet==null||shapes.Count>=HouseLimit)return;
        var hist=new int[9];int n=w*h;
        for(int x=0;x<w;x++){hist[hue[x]]++;hist[hue[n-w+x]]++;}
        for(int y=1;y<h-1;y++){hist[hue[y*w]]++;hist[hue[y*w+w-1]]++;}
        byte ink=(byte)Array.IndexOf(hist,hist.Max());
        if(hist[ink]<(w+h-2)*1.5)return;
        // White balance may have neutralised the backing in the hue map.
        if(backingTone!=0&&types[backingTone]==null)foreach(var c in shapes){
            byte tone;
            if(c.ring!=null&&stains.TryGetValue(c,out tone)&&tone==backingTone&&PatternedFill(c,grey,w,h))
                patterned.Add(c);
        }
        if(ink==0||types[ink]!=null&&types[ink]!="楼"||ink==4&&types[ink]==null)return;
        Array.Clear(seen,0,n);
        int[] step={1,-1,w,-w};int recovered=0;
        for(int i=w;i<n-w&&shapes.Count<HouseLimit;i++){
            if(seen[i]||hue[i]!=ink)continue;
            int l=w,t=h,r=0,b=0,q=1,sum=0;seen[i]=true;queue[0]=i;
            for(int j=0;j<q;j++){
                int z=queue[j],x=z%w,y=z/w;sum+=grey[z];
                l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                foreach(int d in step){
                    int k=z+d;
                    if(k<0||k>=n||d==-1&&x==0||d==1&&x==w-1||seen[k]||hue[k]!=ink)continue;
                    // A pencil outline can have the same hue as the fill.
                    if(Math.Abs(grey[k]-grey[z])>22||Math.Abs(grey[k]-grey[i])>22)continue;
                    queue[q++]=k;seen[k]=true;
                }
            }
            int dx=r-l+1,dy=b-t+1;
            if(l<3||t<3||r>=w-3||b>=h-3||q<n*.0016||q>n*.088||q<dx*dy*.50||
               Math.Min(dx,dy)<9||dx>w*.50||dy>h*.59)continue;
            // Require a majority on paper and a genuine portion beyond an
            // edge. Exterior cards, blank backgrounds and shadows stay out.
            int inside=0;
            for(int j=0;j<q;j++){
                double x=(queue[j]%w)*sheetWidth/(double)w,y=(queue[j]/w)*sheetHeight/(double)h;
                if(x>sheet[0].At(y)&&x<sheet[1].At(y)&&y>sheet[2].At(x)&&y<sheet[3].At(x))inside++;
            }
            // Keep the ordinary building aspect limit; a narrow wing
            // additionally needs four inked walls and strong paper support.
            bool narrow=Math.Max(dx,dy)>Math.Min(dx,dy)*4;
            if(inside<q*(narrow?.75:.55)||inside>q*.98)continue;
            int walls=WallSides(hue,grey,ink,w,l,t,dx,dy,sum/q-22);
            if(walls<(narrow?4:3))continue;
            var mask=new bool[(dx+2)*(dy+2)];
            for(int j=0;j<q;j++)mask[(queue[j]/w-t+1)*(dx+2)+queue[j]%w-l+1]=true;
            var ring=StraightFill(mask,dx,dy,w,h,l,t,q);
            if(ring==null)continue;
            // The pigment flood measures the interior. Include one pixel
            // of ink only for a solid, four-sided, visibly outlined roof.
            if(walls==4&&ring.Length==4&&q>.97*dx*dy){
                foreach(var point in ring){
                    point[0]+=point[0]*w<(l+r)*50?-100.0/w:100.0/w;
                    point[1]+=point[1]*h<(t+b)*50?-100.0/h:100.0/h;
                }
                l--;t--;r++;b++;dx+=2;dy+=2;
            }
            if(Math.Max(dx,dy)>6*Math.Min(dx,dy))continue;
            var c=new Contour{ring=ring,left=l*100.0/w,right=(r+1)*100.0/w,top=t*100.0/h,bottom=(b+1)*100.0/h,area=q/(double)n};
            if(shapes.Any(a=>SameSite(a,c))||NearGraphic(c,hue,grey,w,h))continue;
            if(masks.Any(a=>a[0]=="字框"&&c.X>=X(a,1)&&c.X<=X(a,3)&&c.Y>=X(a,2)&&c.Y<=X(a,4)))continue;
            if(ops.Any(a=>a[0]=="忽略框"&&a.Length>=5&&c.X>=X(a,a.Length-4)&&c.X<=X(a,a.Length-2)&&c.Y>=X(a,a.Length-3)&&c.Y<=X(a,a.Length-1)))continue;
            c.localArea=c.area;stains[c]=ink;fillSites.Add(c);shapes.Add(c);recovered++;
        }
        if(recovered>0)pigmentInfo["paperInkRestored"]=recovered;
    }
    // In the uncertain fringe, require a visible strip of backing along
    // the entire contour plus the paper transition behind it. Even one
    // interruption means the shape may genuinely be touching the paper.
    bool BackingGap(Contour c,int side){
        bool vertical=side<2;
        int start=(int)Math.Floor((vertical?c.top*sheetHeight:c.left*sheetWidth)*.01);
        int end=(int)Math.Ceiling((vertical?c.bottom*sheetHeight:c.right*sheetWidth)*.01);
        int dir=(side&1)==0?1:-1;
        if(start<1||end>=(vertical?sheetHeight:sheetWidth)-1||end-start<6)return false;
        for(int y=start;y<=end;y++){
            int x=(int)Math.Round(sheet[side].At(y));
            if(x<2||x>=(vertical?sheetWidth:sheetHeight)-2)return false;
            int z=vertical?y*sheetWidth+x:x*sheetWidth+y;
            if(sheetMask[z-dir*(vertical?1:sheetWidth)]!=1||sheetMask[z]!=2)return false;
        }
        return true;
    }
    readonly HashSet<Contour> patterned=new HashSet<Contour>();
    void KeepOnSheet(){
        if(!testedSheet)return;
        if(sheet==null){
            pigmentInfo["paperBoundary"]="uncertain";
            notes.Add("纸张边界证据不足，沿用完整原图并保留边缘候选。");
            return;
        }
        int protectedCount=0,unconfirmed=0;
        int removed=shapes.RemoveAll(c=>{
            if(c.used||c.crossed||c.ring==null||inkMarks.Contains(c))return false;
            bool anonymous=!explicitSites.Contains(c)&&InkRole(c)==0;
            if(anonymous&&patterned.Contains(c)){unconfirmed++;return true;}
            bool near=false;
            for(int j=0;j<4;j++){
                double min=Double.MaxValue,max=Double.MinValue;
                foreach(var p in c.ring){
                    double x=p[0]*sheetWidth*.01,y=p[1]*sheetHeight*.01;
                    double gap=((j<2?x:y)-sheet[j].At(j<2?y:x))*((j&1)==0?1:-1);
                    min=Math.Min(min,gap);max=Math.Max(max,gap);
                }
                if(anonymous&&(max< -3||max< -1&&BackingGap(c,j)))return true;
                // An apparent tab can run into the sheet. Do not infer a
                // building when even a full strip width is not on paper.
                double width=(j<2?(c.bottom-c.top)*sheetHeight:(c.right-c.left)*sheetWidth)*.01;
                if(anonymous&&width>0&&max>0&&max<width&&-min>2*width&&-min>3*max){
                    unconfirmed++;return true;
                }
                if(min<3)near=true;
            }
            if(near)protectedCount++;
            return false;
        });
        pigmentInfo["paperBoundary"]="separated";
        offSheetRemoved=removed>0;
        pigmentInfo["offPaperCandidates"]=removed-unconfirmed;
        if(unconfirmed>0){
            pigmentInfo["unconfirmedInk"]=unconfirmed;
            notes.Add("有 "+unconfirmed+" 处图案或主要位于纸外的长条暂留平面，请核对用途。");
        }
        pigmentInfo["paperEdgeKept"]=protectedCount;
        if(protectedCount>0)notes.Add("接近纸边或明确指定的候选已保留，边界位置请核对。");
    }
 }
}
