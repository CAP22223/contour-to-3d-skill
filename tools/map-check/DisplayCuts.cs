// Render-only cutouts on sourced footprints. No change to the geographic source or routing graph.
// WPF Geometry is part of Windows .NET Framework and is loaded only for a confirmed conflict.
using System;
using System.Linq;
using System.Collections.Generic;
using G=System.Windows.Media;
using P2=System.Windows.Point;
partial class Admission {
 double SolidArea(int[][] rings){
    return (Math.Abs(Twice(rings[0]))-rings.Skip(1).Sum(q=>Math.Abs(Twice(q))))*(size[0]*size[1]*.5/(65535.0*65535.0));
 }
 List<BlockPart> DisplayCuts(BlockPart b,Ct3Geometry engine){
    var parts=new List<BlockPart>();
    double dx=size[0]/65535.0,dy=size[1]/65535.0;
    double minX=1e10,minY=1e10,maxX=-1e10,maxY=-1e10;
    G.PathGeometry zone=new G.PathGeometry();zone.FillRule=G.FillRule.EvenOdd;
    foreach(int[] ring in b.Rings){
       var fig=new G.PathFigure{IsClosed=true,IsFilled=true,StartPoint=new P2(ring[0]*dx,ring[1]*dy)};
       for(int j=0;j<ring.Length;j+=2){
         double x=ring[j]*dx,y=ring[j+1]*dy;
         minX=Math.Min(x,minX);minY=Math.Min(y,minY);maxX=Math.Max(x,maxX);maxY=Math.Max(y,maxY);
         if(j>0)fig.Segments.Add(new G.LineSegment(new P2(x,y),true));
       }
       zone.Figures.Add(fig);
    }
    var groups=new[]{new G.PathGeometry(),new G.PathGeometry(),new G.PathGeometry()};
    int n=0;
    foreach(var line in surfaceLines){
      int tier=line[0];if(tier<0||tier>=3)continue;
      for(int j=3;j+1<line.Length;j+=2){
        double ax=line[j-2]*dx,ay=line[j-1]*dy,bx=line[j]*dx,by=line[j+1]*dy;
        if(Math.Min(ax,bx)>maxX+5||Math.Min(ay,by)>maxY+5||Math.Max(ax,bx)<minX-5||Math.Max(ay,by)<minY-5)continue;
        if(++n>1500)return parts;
        var linePath=new G.PathFigure{IsClosed=false,IsFilled=false,StartPoint=new P2(ax,ay)};
        linePath.Segments.Add(new G.LineSegment(new P2(bx,by),true));groups[tier].Figures.Add(linePath);
      }
    }
    if(n==0)return parts;
    // The margins are symbolic display widths, never a claim about measured road width.
    double[] widths={3.8,5.0,8.0};
    for(int k=0;k<groups.Length;k++)if(groups[k].Figures.Count>0){
      var pen=new G.Pen(G.Brushes.Black,widths[k]){StartLineCap=G.PenLineCap.Square,EndLineCap=G.PenLineCap.Square,LineJoin=G.PenLineJoin.Bevel};
      var ribbon=groups[k].GetWidenedPathGeometry(pen,.01,G.ToleranceType.Absolute);
      zone=G.Geometry.Combine(zone,ribbon,G.GeometryCombineMode.Exclude,null,.01,G.ToleranceType.Absolute);
    }
    var rings=new List<int[]>();
    foreach(var fig in zone.GetFlattenedPathGeometry(.01,G.ToleranceType.Absolute).Figures){
       var coords=new List<int>();
       Action<P2> add=pt=>{
         int u=(int)Math.Round(pt.X/dx),v=(int)Math.Round(pt.Y/dy);
         if(u<0||u>65535||v<0||v>65535)throw new InvalidOperationException("Out of bounds");
         if(coords.Count>=2&&coords[coords.Count-2]==u&&coords[coords.Count-1]==v)return;
         coords.Add(u);coords.Add(v);
       };
       add(fig.StartPoint);
       foreach(var segment in fig.Segments){
         var ls=segment as G.LineSegment;var ps=segment as G.PolyLineSegment;
         if(ls!=null)add(ls.Point);else if(ps!=null){foreach(P2 pt in ps.Points)add(pt);}
         else return parts;
       }
       int l=coords.Count;if(l>2&&coords[l-2]==coords[0]&&coords[l-1]==coords[1])coords.RemoveRange(l-2,2);
       if(coords.Count<6)continue;
       if(coords.Count>8192||rings.Count>128)return parts;
       int[] a=coords.ToArray();if(Twice(a)==0)continue;
       if(Crossings(a,a))return parts;
       rings.Add(a);
    }
    var sorted=rings.OrderByDescending(ring=>Math.Abs(Twice(ring))).ToList();
    var sets=new List<List<int[]>>();
    foreach(var ring in sorted){
      var owner=sets.LastOrDefault(g=>g.Count(x=>ContainsXY(x,ring[0],ring[1]))%2==1);
      if(owner==null)sets.Add(new List<int[]>{ring});
      else {
        if(owner.Any(other=>Crossings(other,ring)))return parts;
        owner.Add(ring);
      }
    }
    double before=SolidArea(b.Rings);
    foreach(var set in sets){
       int[][] group=set.ToArray();double area=SolidArea(group);
       if(area<4||area<before*.001||engine.SurfaceConflict(group))continue;
       parts.Add(new BlockPart{Id=b.Id,H=b.H,Source=b.Source,Style=b.Style,Rings=group});
    }
    double after=parts.Sum(part=>SolidArea(part.Rings));
    if(parts.Count>24||after<before*.15||after>=before)parts.Clear();
    return parts;
 }
}