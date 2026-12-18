using System;
using System.Collections.Generic;
public class Ct3Geometry {
 const double S=65535.0;
 double w,h;
 Dictionary<long,List<double[]>> grid=new Dictionary<long,List<double[]>>();
 Dictionary<long,List<double[]>> occupied=new Dictionary<long,List<double[]>>();
 public Ct3Geometry(double x,double y){w=x/S;h=y/S;}
 static long cell(int x,int y){return ((long)x<<32)+(long)y;}
 static int bin(double a){return (int)Math.Floor(a/80);}
 static double[] bounds(double[] v) {
   double x=double.PositiveInfinity,y=x,a=-x,b=-y;
   for(int i=0;i<v.Length;i+=2){x=Math.Min(x,v[i]);y=Math.Min(y,v[i+1]);a=Math.Max(a,v[i]);b=Math.Max(b,v[i+1]);}
   return new double[]{x,y,a,b};
 }
 static IEnumerable<long> cells(double[] v) {
   var b=bounds(v);
   for(int i=bin(b[0]-2);i<=bin(b[2]+2);i++)
   for(int j=bin(b[1]-2);j<=bin(b[3]+2);j++)yield return cell(i,j);
 }
 static void add(Dictionary<long,List<double[]>> d,double[] v) {
   foreach(long k in cells(v)){List<double[]> a;if(!d.TryGetValue(k,out a))d[k]=a=new List<double[]>();a.Add(v);}
 }
 public void Road(double[] line) {
  if(line.Length<5||line.Length%2!=1||line[0]<0||line[0]>2||Math.Floor(line[0])!=line[0])throw new Exception("Bad road vector");
  check(line,1);if(w*65535>150000||h*65535>150000)return;
  for(int i=1;i<line.Length-2;i+=2){
    double x=line[i]*w,y=line[i+1]*h,ex=line[i+2]*w,ey=line[i+3]*h;
    int slices=(int)(Math.Max(Math.Abs(ex-x),Math.Abs(ey-y))/80)+1;
    for(int j=0;j<slices;j++){
      double dx=(ex-x)/slices,dy=(ey-y)/slices;
      add(grid,new double[]{x+dx*j,y+dy*j,x+dx*(j+1),y+dy*(j+1)});
    }
  }
 }
 static void check(double[] a,int k){
  for(int i=k;i<a.Length;i++)if(!(a[i]>=0&&a[i]<=S&&Math.Floor(a[i])==a[i]))throw new Exception("Out of range map geometry");
 }
 double[] polygon(double[] a){
   if(a.Length<6||a.Length%2>0||a.Length>8192)throw new Exception("Invalid footprint");
   check(a,0);double[] b=(double[])a.Clone();for(int i=0;i<a.Length;i+=2){b[i]*=w;b[i+1]*=h;}return b;
 }
 static bool inside(double[] v,double x,double y){
   bool yes=false;
   for(int i=0,j=v.Length-2;i<v.Length;j=i,i+=2)
    if((v[i+1]>y)!=(v[j+1]>y)&&x<(v[j]-v[i])*(y-v[i+1])/(v[j+1]-v[i+1])+v[i])yes=!yes;
   return yes;
 }
 static bool clip(double u,double d,double r,ref double t0,ref double t1) {
   if(Math.Abs(d)<1e-10)return Math.Abs(u)<=r;
   double a=(-r-u)/d,b=(r-u)/d;t0=Math.Max(t0,Math.Min(a,b));t1=Math.Min(t1,Math.Max(a,b));
   return t0<=t1;
 }
 static bool crosses(double[] v,double x,double y,double c,double s,double a,double b){
  for(int i=0,j=v.Length-2;i<v.Length;j=i,i+=2){
   double dx=v[i]-x,dy=v[i+1]-y,p=v[j]-v[i],q=v[j+1]-v[i+1],t0=0,t1=1;
   if(clip(c*dx+s*dy,c*p+s*q,a,ref t0,ref t1)&&clip(-s*dx+c*dy,-s*p+c*q,b,ref t0,ref t1))return true;
  }return false;
 }
 public double[] Corners(int[] site){
  if(site.Length!=6||site[1]<0||site[1]>65535||site[2]<0||site[2]>65535||site[3]<-62833||site[3]>62833||site[4]<5||site[5]<5||site[4]>1000||site[5]>1000)throw new Exception("Invalid site dimensions");
  double x=site[1]*w,y=site[2]*h,t=site[3]*.0001,a=site[4]*.05,b=site[5]*.05,c=Math.Cos(t),s=Math.Sin(t);
  return new double[]{x-a*c+b*s,y-a*s-b*c,x+a*c+b*s,y+a*s-b*c,x+a*c-b*s,y+a*s+b*c,x-a*c-b*s,y-a*s+b*c};
 }
 // Only the independently indexed at-grade centre lines participate in footprint checks.
 public bool SurfaceConflict(int[][] rings){
   if(grid.Count==0)return false;
   var polys=new List<double[]>();
   foreach(var ring in rings){
     double[] q=new double[ring.Length];
     for(int i=0;i<q.Length;i+=2){q[i]=ring[i]*w;q[i+1]=ring[i+1]*h;}polys.Add(q);
   }
   var outer=polys[0];var b=bounds(outer);var seen=new HashSet<double[]>();
   if((b[2]-b[0])*(b[3]-b[1])>25000000)return true;
   foreach(long k in cells(outer)){
     List<double[]> candidates;if(!grid.TryGetValue(k,out candidates))continue;
     foreach(var v in candidates){
       if(!seen.Add(v)||Math.Min(v[0],v[2])>b[2]||Math.Max(v[0],v[2])<b[0]||Math.Min(v[1],v[3])>b[3]||Math.Max(v[1],v[3])<b[1])continue;
       double dx=v[2]-v[0],dy=v[3]-v[1];int n=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(dx*dx+dy*dy)/.6));
       for(int j=0;j<=n;j++){
         double x=v[0]+dx*j/n,y=v[1]+dy*j/n;
         if(!inside(outer,x,y))continue;
         bool inner=false;
         for(int i=1;i<polys.Count;i++)if(inside(polys[i],x,y)){inner=true;break;}
         if(inner)continue;
         // Touching a wall after metre-to-grid quantization is not a crossing.
         bool edge=false;
         foreach(var q in polys){
           for(int a=0,z=q.Length-2;a<q.Length;z=a,a+=2){
             double vx=q[a]-q[z],vy=q[a+1]-q[z+1],u=x-q[z],p=y-q[z+1];
             double t=Math.Min(1,Math.Max(0,(u*vx+p*vy)/Math.Max(1e-12,vx*vx+vy*vy)));
             if((u-vx*t)*(u-vx*t)+(p-vy*t)*(p-vy*t)<.1225){edge=true;break;}
           }
           if(edge)break;
         }
         if(!edge)return true;
       }
     }
   }
   return false;
 }
 public bool Verified(double[] outline,int[] site,bool record){
   double[] v=polygon(outline),rect=Corners(site);
   double x=site[1]*w,y=site[2]*h,t=site[3]*.0001,a=site[4]*.05,b=site[5]*.05,c=Math.Cos(t),s=Math.Sin(t);
   if(!inside(v,x,y)||crosses(v,x,y,c,s,a-.01,b-.01))return false;
   for(int i=0;i<8;i+=2)if(!inside(v,rect[i],rect[i+1]))return false;
   foreach(long k in cells(rect)){
     List<double[]> l;
     if(grid.TryGetValue(k,out l))foreach(var f in l)if(crosses(f,x,y,c,s,a+1.0,b+1.0))return false;
     if(occupied.TryGetValue(k,out l))foreach(var f in l)if(crosses(f,x,y,c,s,a,b)||inside(f,x,y))return false;
   }
   if(record)add(occupied,rect);
   return true;
 }
 public int[] Fit(double[] shape,int id) {
   double[] v=polygon(shape);double length=0,theta=0,area=0;
   for(int i=0,j=v.Length-2;i<v.Length;j=i,i+=2){
     double u=v[i]-v[j],q=v[i+1]-v[j+1],z=u*u+q*q;
     if(z>length){length=z;theta=Math.Atan2(q,u);}
     area+=v[i]*v[j+1]-v[j]*v[i+1];
   }
   area=Math.Abs(area)*.5;if(area<45||area>1900)return null;
   double c=Math.Cos(theta),s=Math.Sin(theta);double[] r=new double[v.Length];
   for(int i=0;i<v.Length;i+=2){r[i]=c*v[i]+s*v[i+1];r[i+1]=c*v[i+1]-s*v[i];}
   var b=bounds(r);double dx=b[2]-b[0],dy=b[3]-b[1],xc=(b[0]+b[2])*.5,yc=(b[1]+b[3])*.5;
   if(dx*dy>area*1.65||Math.Max(dx,dy)>55||Math.Min(dx,dy)<5.5||Math.Max(dx,dy)>Math.Min(dx,dy)*2.6)return null;
   int x=(int)Math.Round((xc*c-yc*s)/w),y=(int)Math.Round((xc*s+yc*c)/h);
   if(dx<dy)theta+=Math.PI/2;
   foreach(var shrink in new double[]{.91,.82,.74,.65,.57}){
     var q=new int[]{id,x,y,(int)Math.Round(theta*1e4),(int)(Math.Max(dx,dy)*shrink*10),(int)(Math.Min(dx,dy)*shrink*10)};
     if(q[5]<50)break;if(Verified(shape,q,false))return q;
   }
   return null;
 }
}