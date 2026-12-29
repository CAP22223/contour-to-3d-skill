// Bounded design relief. No picture luminance is interpreted as elevation.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Linq;
using J=System.Collections.Generic.Dictionary<string,object>;

partial class Admission {
 sealed partial class Diagram {
    string terrain,paint;
    bool landscape,painted,paper,autoRelief;
    string TerrainCaption(){return autoRelief?"等高线相对地形":terrain;}
    float[] shore,river;
    void Settings(){
        terrain=doc.ContainsKey("landscape")?S(doc,"landscape"):"平地";
        paint=doc.ContainsKey("style")?S(doc,"style"):"原图";
        Require(In(terrain,"平地","缓丘","山地","河谷","台地"),"地形 平地/缓丘/山地/河谷/台地");
        Require(In(paint,"原图","自然","沙岩","暮色"),"风格 原图/自然/沙岩/暮色");
        landscape=terrain!="平地"||A(doc,"landforms").Length>0;
        painted=paint!="原图";
        autoRelief=doc.ContainsKey("reliefMode")&&S(doc,"reliefMode")=="relative"&&terrain=="平地"&&A(doc,"hills").Length>0;
    }
    void Describe(J data){
        var s=(J)data["sandbox"];
        if(studio){s["studio"]=true;s["planting"]=planting;DescribeTypes(s);}
        if(fine){s["fine"]=true;data["light"]=.62;}
        if(doc.ContainsKey("style")||landscape||shells.Count>0){
            s["paint"]=paint;s["land"]=TerrainCaption();
            data["source"]=new[]{"概念沙盘 · "+TerrainCaption()+" · "+paint+(doc.ContainsKey("credit")?" · "+Name(S(doc,"credit"),240):""),
             "平面图和设计参数生成，未进行地理配准。起伏、水岸、高度、房区和行进速度均为示意。"};
        }
        if(autoRelief){
            data["english"]="手绘等高线 · 相对起伏";
            data["exag"]=1.12;
        }else if(landscape){
            data["english"]="设计地形 · 高度与距离均为示意";
            data["exag"]=1.12;
        }
        if(painted){
            data["style"]=4;data["tilt"]=38;data["angle"]=-12;
            if(fine){
                bool styled=paper&&doc.ContainsKey("decorations");
                data["tilt"]=styled?(width>=depth?36:42):44;
                data["angle"]=styled?(width>=depth?-14:-9):7;
                if(studio&&paper&&shells.Count>=20){data["angle"]=-13;data["tilt"]=33;}
            }
            s["material"]=true;
            if(paper){s["paper"]=true;data["textureName"]="沙盘设色";}
        }
        // The plan is already foreshortened. Restrict further foreshortening at first view.
        if(paper&&doc.ContainsKey("oblique")&&object.Equals(doc["oblique"],true)){
            data["angle"]=0;data["tilt"]=65;s["oblique"]=true;
        }
    }
    static double Sat(double f){return f<0?0:f>1?1:f;}
    static double Smooth(double f){f=Sat(f);return f*f*(3-2*f);}
    static double Hash2(int x,int y){
        unchecked{uint h=((uint)x*374761393u+(uint)y*668265263u+9187u);h=(h^(h>>13))*1274126177u;return (h^(h>>16))/4294967295.0;}
    }
    static double Noise(double x,double y){
        int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
        double a=Smooth(x-i),b=Smooth(y-j);
        return (Hash2(i,j)*(1-a)+Hash2(i+1,j)*a)*(1-b)+(Hash2(i,j+1)*(1-a)+Hash2(i+1,j+1)*a)*b;
    }
    // Two raster sweeps compute a bounded distance field, also used for a slope envelope.
    void Envelope(float[] val,double k){
        float dx=(float)(k*width/(W-1)),dy=(float)(k*depth/(H-1)),dg=(float)Math.Sqrt(dx*dx+dy*dy);
        for(int sign=1;sign>=-1;sign-=2){
            for(int i=0;i<val.Length;i++){
                int a=sign>0?i:val.Length-i-1,b=a-sign*W;
                bool left=(a%W-sign+W)%W==a%W-sign,right=a%W+sign>=0&&a%W+sign<W;
                float m=val[a];
                if(left)m=Math.Min(m,val[a-sign]+dx);
                if(b>=0&&b<val.Length){
                    m=Math.Min(m,val[b]+dy);
                    if(left)m=Math.Min(m,val[b-sign]+dg);
                    if(right)m=Math.Min(m,val[b+sign]+dg);
                }
                val[a]=m;
            }
        }
    }
    void Banks(){
        shore=new float[z.Length];river=new float[z.Length];
        for(int i=0;i<z.Length;i++){
            double x=100.0*(i%W)/(W-1),y=100.0*(i/W)/(H-1);
            bool wet=Wet(x,y);
            shore[i]=wet?0:100000;river[i]=wet?100000:0;
        }
        Envelope(shore,1);Envelope(river,1);
    }
    void Grade(double x,double y,double a,double b,double apron,double fixedZ,bool round,bool blendCorners=false){
        int l=Pixel(x-(a+apron)*100/width,W),r=Pixel(x+(a+apron)*100/width,W);
        int t=Pixel(y-(b+apron)*100/depth,H),d=Pixel(y+(b+apron)*100/depth,H);
        double h=fixedZ;
        if(double.IsNaN(h)){
            h=Elev(x,y);
            for(int j=t;j<=d;j++)for(int k=l;k<=r;k++){
                double u=Math.Abs(k*width/(W-1)-x*.01*width),v=Math.Abs(j*depth/(H-1)-y*.01*depth);
                if(u<=a&&v<=b)h=Math.Min(h,Math.Max(0,shore[j*W+k]-width/(W-1))*.32);
            }
        }
        for(int j=t;j<=d;j++)for(int k=l;k<=r;k++){
            double u=Math.Abs(k*width/(W-1)-x*.01*width),v=Math.Abs(j*depth/(H-1)-y*.01*depth);
            double dist=round?Math.Sqrt(u*u+v*v)-a:Math.Max(u-a,v-b);
            if(blendCorners&&dist>0)dist=Math.Sqrt(Square(Math.Max(0,u-a))+Square(Math.Max(0,v-b)));
            int i=j*W+k;
            z[i]+=(float)((h-z[i])*Smooth(1-dist/apron));
        }
    }
    void Sculpt(){
        Banks();
        double scale=Math.Min(depth,width),cell=Math.Max(width/(W-1),depth/(H-1));
        double gain=terrain=="平地"?0:terrain=="山地"?0.124:terrain=="河谷"?0.082:terrain=="台地"?0.062:.05;
        if(gain>0)for(int i=0;i<z.Length;i++){
            double u=(i%W)*width/(W-1)/scale,v=(i/W)*depth/(H-1)/scale;
            double a=Noise(u*3.7+1,v*3.7+2),b=Noise(u*8.3,v*8.3),c=Noise(u*17.1,v*17.1);
            double n=.72*a+.21*b+.07*c;
            if(terrain=="山地")n=.6*n+.4*(1-Math.Abs(a*2-1));
            if(terrain=="台地")n=.18+.72*Smooth((n-.35)*4.5);
            if(terrain=="河谷"&&shore[i]>scale*2)n*=Smooth(4*Math.Abs(u-.5-.065*Math.Sin(v*6.28)));
            z[i]+=(float)(gain*scale*(.18+.82*n)*Smooth(shore[i]/(scale*(terrain=="河谷"?0.21:.1))));
        }
        foreach(var v in Rows(doc,"landforms",32)){
            var f=ArrayOf(v);Require(f.Length==4,"Landform requires kind, radius, height, points.");
            string kind=Text(f[0]);Require(In(kind,"台地","河谷","山脊"),"Unknown landform.");
            var p=PathOf(f[3],kind=="台地"?1:2);
            double rad=Bound(f[1],1,100,"Radius")*width*.01,amt=Bound(f[2],0,width*.5,"Elevation");
            if(kind=="台地"){Grade(p[0][0],p[0][1],rad,rad,rad*.45,amt,true);continue;}
            Require(p.Length<=32,"Simplify the ridge or valley.");
            for(int i=0;i<z.Length;i++){
                double x=width*(i%W)/(W-1),y=depth*(i/W)/(H-1),best=rad*rad;
                for(int j=1;j<p.Length;j++){
                    double ax=x-p[j-1][0]*.01*width,ay=y-p[j-1][1]*.01*depth;
                    double dx=(p[j][0]-p[j-1][0])*.01*width,dy=(p[j][1]-p[j-1][1])*.01*depth;
                    double q=Sat((ax*dx+ay*dy)/(dx*dx+dy*dy));
                    best=Math.Min(best,Square(ax-dx*q)+Square(ay-dy*q));
                }
                z[i]+=(float)((kind=="河谷"?-amt:amt)*Smooth(1-Math.Sqrt(best)/rad));
            }
        }
        foreach(var v in Rows(doc,"pads",48)){
            var p=Numbers(v);
            Require(p.Length==4&&p.All(t=>t>=0&&t<=100),"Pad [x,y,w,h] in 0..100");
            Grade(p[0],p[1],p[2]*width*.005+cell,p[3]*depth*.005+cell,cell*4,double.NaN,false);
        }
        foreach(var v in Rows(doc,"put",120)){
            var p=ArrayOf(v);if(p.Length<4)continue;
            if(p.Length>=7&&Text(p[6])=="water")continue;
            var key=Text(p[0]);
            if(autoRelief&&craft.ContainsKey(key)&&Text(ArrayOf(craft[key])[0])=="屋")continue;
            if(key.StartsWith("栏")||key.EndsWith("人")||key.EndsWith("兵")||key.EndsWith("树")||key.EndsWith("旗")||fine&&(key.StartsWith("细灰轨")||key.EndsWith("林")))continue;
            double r=Bound(p[3],.1,5000,"Size")*.52;
            if(r<cell*.7)continue;
            double cx=Bound(p[1],0,100,"X"),cy=Bound(p[2],0,100,"Y");
            // A low hill can meet a wall gradually. Small ambient props do not need a cut terrace.
            bool soften=paper&&fine&&doc.ContainsKey("decorations");
            if(soften&&craft.ContainsKey(key)){
                string kind=Text(ArrayOf(craft[key])[0]);
                if(kind=="灯"||kind=="椅")continue;
            }
            double blend=soften?Math.Max(cell*3,Math.Min(scale*.095,r*.92)):cell*2;
            Grade(cx,cy,r,r,blend,double.NaN,false,soften);
        }
        // Each diagonal and axis step is bounded. Bilinear interpolation stays below 35 degrees.
        for(int i=0;i<z.Length;i++){
            double x=100.0*(i%W)/(W-1),y=100.0*(i/W)/(H-1);
            if(shore[i]<=cell||OnDeck(x,y))z[i]=0;
            else if(shore[i]<90000)z[i]=(float)Math.Max(0,Math.Min(z[i],(shore[i]-cell)*.36));
        }
        Envelope(z,.39);
    }
    double Sample(float[] field,double x,double y){
        int a=Math.Min(W-2,(int)x),b=Math.Min(H-2,(int)y),i=b*W+a;
        double u=x-a,v=y-b;
        return (1-v)*((1-u)*field[i]+u*field[i+1])+v*((1-u)*field[i+W]+u*field[i+W+1]);
    }
    static byte Byte(double v){return (byte)Math.Max(0,Math.Min(255,v));}
    // Single baked surface shared by software and WebGL. Editable units keep dynamic contact shadows.
    string Material(Bitmap map){
        if(shore==null)Banks();
        bool warm=paint=="沙岩",night=paint=="暮色";
        int[] low=night?new[]{71,106,113}:warm?new[]{186,141,96}:new[]{90,137,111};
        int[] high=night?new[]{139,143,166}:warm?new[]{245,216,165}:new[]{200,199,145};
        if(fine&&!warm&&!night){low=new[]{140,167,115};high=new[]{109,146,87};}
        if(studio&&!warm&&!night){
            low=new[]{150,178,117};high=new[]{115,157,91};
        }
        bool district=studio&&shells.Count>=20&&!warm&&!night&&paper;
        if(district){low=new[]{159,185,124};high=new[]{114,154,117};}
        int[] coast=night?new[]{118,144,159}:warm?new[]{234,202,145}:new[]{196,196,141};
        int[] deep=night?new[]{24,52,89}:warm?new[]{37,104,126}:new[]{33,104,142};
        int[] shallow=night?new[]{68,155,172}:warm?new[]{88,177,164}:new[]{93,188,181};
        using(var output=new Bitmap(tw,th,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(output))g.DrawImageUnscaled(map,0,0);
            var data=output.LockBits(new Rectangle(0,0,tw,th),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try{
                var row=new byte[tw*4];
                double sx=(W-1.0)/(tw-1),sy=(H-1.0)/(th-1),unit=Math.Min(width,depth),dx=width/(W-1),dy=depth/(H-1);
                for(int j=0;j<th;j++){
                    var addr=IntPtr.Add(data.Scan0,data.Stride*j);
                    Marshal.Copy(addr,row,0,row.Length);
                    double y=j*sy;
                    for(int i=0;i<tw;i++){
                        int p=i*4,r=row[p+2],g=row[p+1],b=row[p];
                        bool water=r==97&&g==167&&b==194;
                        if(parcels>0){
                            if(r==241&&g==225&&b==190||r==172&&g==150&&b==118){
                                int tone=r==241?143:96;
                                row[p]=Byte(tone+10);row[p+1]=Byte(tone+6);row[p+2]=Byte(tone-2);
                                continue;
                            }
                            if(r==152&&g==190&&b==116||r==162&&g==202&&b==117){
                                double tone=12*(Hash2(i,j)-.5)+20*(Noise(i*32.0/tw,j*32.0/th)-.5);
                                row[p]=Byte(87+tone);row[p+1]=Byte(160+tone);row[p+2]=Byte(99+tone);
                                continue;
                            }
                            if(r==239&&g==243&&b==219||r==116&&g==161&&b==107)continue;
                        }
                        if(pavingMask!=null&&r==216&&g==228&&b==202){
                            int kind=pavingMask[(j*phGround/th)*pwGround+i*pwGround/tw];
                            if(kind>0){PavePixel(row,p,i,j,kind);continue;}
                        }
                        if(!water&&(r==162&&g==202&&b==117||r==170&&g==145&&b==106||r>148&&r-b>25&&g-b>9&&r>=g-6||Math.Max(r,Math.Max(g,b))<53))continue;
                        double x=i*sx;
                        double grain=(Hash2(i,j)-.5)*6;
                        if(water){
                            double d=Sample(river,x,y),mix=Smooth(d/(unit*.038));
                            double line=10*Math.Max(0,1-Math.Abs(d/unit-.009)*250);
                            for(int k=0;k<3;k++)row[p+2-k]=Byte(shallow[k]+(deep[k]-shallow[k])*mix+grain*.35+line);
                            continue;
                        }
                        double h=Sample(z,x,y),u=Sample(z,Math.Min(W-1,x+1),y),v=Sample(z,x,Math.Min(H-1,y+1));
                        double slope=((u-h)/dx*.9+(v-h)/dy*.68);
                        double altitude=(h-lo)/Math.Max(1,hi-lo);
                        double texture=Noise(i*width/tw/unit*28,j*depth/th/unit*28)-.5;
                        double d2=Sample(shore,x,y),edge=Smooth(1-d2/(unit*.022));
                        double t=Sat(.19+.67*altitude+texture*.34);
                        if(fine){texture=.5*texture+Noise(i*width/tw/unit*86,j*depth/th/unit*86)-.5;t=Sat(t+texture*.26);}
                        double light=studio?Math.Max(.76,Math.Min(1.23,1.00+slope*.56)):Math.Max(.68,Math.Min(1.28,.995+slope*.69));
                        if(district){
                            // The ground is baked once. The same metres-per-texel on both axes
                            // keeps brush density stable on portrait and landscape sheets.
                            double aspect=(u-h)/dx*.82+(v-h)/dy*.57;
                            light=Math.Max(.70,Math.Min(1.3,1.014+aspect*.79));
                            t=Sat(.13+.74*altitude+texture*.22);
                            if(autoRelief&&hi-lo>.01){
                                double f=altitude*9,frac=f-Math.Floor(f);
                                double rate=(Math.Abs(u-h)+Math.Abs(v-h))/(hi-lo);
                                double line=Math.Min(.11,rate*9*sx*1.16);
                                if(altitude>.05&&altitude<.96&&line>.002&&Math.Min(frac,1-frac)<line)light*=.925;
                            }
                        }
                        double ink=Sat(.34+Math.Abs(r-g)*.004+(r<85?0.13:0));
                        if(!doc.ContainsKey("ground")&&r==216&&g==228&&b==202)ink=.07;
                        for(int k=0;k<3;k++){
                            double land=low[k]+(high[k]-low[k])*t;
                            land+=(coast[k]-land)*edge;
                            row[p+2-k]=Byte((land*(1-ink)+row[p+2-k]*ink)*light+grain+texture*11);
                        }
                    }
                    Marshal.Copy(row,0,addr,row.Length);
                }
            }finally{output.UnlockBits(data);}
            if(pavingMask==null&&district&&A(doc,"water").Length==0&&A(doc,"areas").Length==0)Paving(output);
            if(studio&&!warm&&!night)Lawn(output);
            if(fine)Dress(output);
            return Picture(output,true);
        }
    }
 }
}
