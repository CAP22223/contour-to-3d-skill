// Opt-in focus on the drawing. Map coordinates once at the input boundary;
// every existing recognition pass and the viewer then see the same extent.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class QuickPlan {
    readonly List<double[]> legendCuts=new List<double[]>();
    static double[] ScopeBox(string[] a){
        Require(a.Length==5,a[0]+" 左 上 右 下（原图 0–100）");
        var b=new[]{X(a,1),X(a,2),X(a,3),X(a,4)};
        Require(b[0]<b[2]&&b[1]<b[3],a[0]+" 请按左上、右下给出范围。");
        return b;
    }
    static Rectangle PixelBox(double[] a,Image im){
        return Rectangle.FromLTRB((int)Math.Floor(im.Width*a[0]/100),(int)Math.Floor(im.Height*a[1]/100),
            (int)Math.Ceiling(im.Width*a[2]/100),(int)Math.Ceiling(im.Height*a[3]/100));
    }
    // Only the copy used for recognition is masked. Do not erase the legend
    // from the reference image, and do not make the legend a land feature.
    Image RecognitionImage(string path){
        if(path==null)return null;
        if(legendCuts.Count==0)return Image.FromFile(path);
        using(var im=Image.FromFile(path)){
            Require((long)im.Width*im.Height<=64000000,"Reduce the source image.");
            var copy=new Bitmap(im.Width,im.Height);
            try{
                using(var g=Graphics.FromImage(copy)){
                    g.DrawImageUnscaled(im,0,0);
                    foreach(var mask in legendCuts)g.FillRectangle(Brushes.White,PixelBox(mask,im));
                }
                return copy;
            }catch{copy.Dispose();throw;}
        }
    }
    static string FrameValue(double x){return x.ToString("0.##############",System.Globalization.CultureInfo.InvariantCulture);}
    static void MapFrame(string[] a,double[] box){
        string k=a[0];
        int pos=0,end=a.Length,w=-1,h=-1;
        if(In(k,"识图","草图","课堂","风格","品质","水面","配景","彩稿","透视","识别","底图","铺地","等高线","等高距","楼型","分块","模","叠","房色","排布","地形","地貌","基底"))return;
        if(In(k,"点","楼名","色样","框","水池","水域","广场","草地","沙地","操场")){pos=2;end=4;}
        else if(In(k,"点高","线高","略","坡")){pos=1;end=3;if(k=="坡")w=3;}
        else if(In(k,"沿路","径线","水线","区点","区名","铁轨")){pos=2;if(k=="铁轨")w=1;}
        else if(In(k,"字框","注线","图注","水","场地"))pos=1;
        else if(In(k,"行","桥","围")){pos=2;end=k=="围"?4:6;if(k=="桥")w=6;if(k=="围"){w=4;h=5;}if(k=="行")w=10;}
        else if(In(k,"符号","同类","立面")){pos=3;end=k=="立面"?7:5;if(k!="立面")w=5;}
        else if(k=="主体"){
            Require(a.Length>=5,"主体 类型 名 X Y [宽 色]");
            if(a[1]=="面")pos=4;
            else{pos=3;end=5;w=5;}
        }
        else if(k=="主楼")pos=3;
        else if(BriefRow(k)||In(k,"占地","装饰"))pos=a.Length%2==0?2:1;
        else Require(false,"图域不支持 "+k+" 的坐标格式，可去掉图域使用完整原图，物件请用符号。");
        Require(end<=a.Length&&end>=pos+2&&(end-pos)%2==0,"核对 "+k+" 的坐标。");
        for(int j=pos;j<end;j++){
            int axis=(j-pos)%2;
            double t=(X(a,j)-box[axis])*100/(box[axis+2]-box[axis]);
            Require(t>=-.001&&t<=100.001,k+" 的点落在图域外。请按原图刻度检查取景范围，勿裁掉主体或路线。");
            a[j]=FrameValue(Clamp(t,0,100));
        }
        if(w>=0&&w<a.Length)a[w]=FrameValue(X(a,w)*100/(box[2]-box[0]));
        if(h>=0&&h<a.Length)a[h]=FrameValue(X(a,h)*100/(box[3]-box[1]));
    }
    J FrameBuild(J request,string dir,string img,string plan,string title,string[][] rows){
        var clip=rows.Where(a=>a[0]=="图域").ToArray();
        Require(clip.Length<=1,"同一画面只给一个图域。");
        bool use=clip.Length>0||rows.Any(a=>In(a[0],"图注","主体"));
        if(use)Require(img!=null&&rows.Any(a=>a[0]=="识图"),"图域、图注及主体用于 -Board 手绘入口。");
        string tmp=null;
        double[] box=null;
        try{
            if(clip.Length>0){
                box=ScopeBox(clip[0]);
                Require(File.Exists(img)&&new FileInfo(img).Length<40*1024*1024,"Select a local PNG or JPEG under 40 MiB.");
                using(var src=Image.FromFile(img)){
                    Require((src.RawFormat.Guid==ImageFormat.Png.Guid||src.RawFormat.Guid==ImageFormat.Jpeg.Guid)&&(long)src.Width*src.Height<=64000000,"Use a PNG or JPEG up to 64 MP.");
                    Rectangle r=PixelBox(box,src);
                    Require(r.Width>=32&&r.Height>=32&&Math.Max(r.Width,r.Height)<=6*Math.Min(r.Width,r.Height),"图域需覆盖实际画面，短边至少 32 像素，长宽比不超过 6。");
                    box=new[]{r.Left*100.0/src.Width,r.Top*100.0/src.Height,r.Right*100.0/src.Width,r.Bottom*100.0/src.Height};
                    rows=rows.Where(a=>a[0]!="图域").ToArray();
                    foreach(var row in rows)MapFrame(row,box);
                    tmp=Path.Combine(dir,".frame-"+Guid.NewGuid().ToString("N")+".png");
                    using(var raster=((Bitmap)src).Clone(r,PixelFormat.Format32bppArgb))raster.Save(tmp,ImageFormat.Png);
                }
                img=tmp;
            }
            foreach(var a in rows.Where(v=>v[0]=="图注")){
                var cut=ScopeBox(a);
                Require(legendCuts.Count<12&&(cut[2]-cut[0])*(cut[3]-cut[1])<=3000,"图注只框独立说明，小框最多 12 个，大块留白请用图域。");
                legendCuts.Add(cut);
                a[0]="装饰";
            }
            if(legendCuts.Count>0)notes.Add("识图时排除 "+legendCuts.Count+" 个图注区域，原图对照保留图注。");
            if(box!=null)notes.Add("仅对图域建模，原图对照显示该范围。结果位置按图域内 0–100 记录。");
            var result=BuildScene(request,dir,img,plan,title,rows);
            if(box!=null||legendCuts.Count!=0)result["drawingFrame"]=new J{
                {"sourceBounds",box??new[]{0.0,0.0,100.0,100.0}},{"excludedLocal",legendCuts},{"units","percent"}};
            return result;
        }finally{if(tmp!=null&&File.Exists(tmp))File.Delete(tmp);}
    }
 }
}
