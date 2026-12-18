// Subset of the Mapbox vector-tile 2.1 format needed for district previews.
// Bounds are checked before allocation. No third-party decoders or managed packages.
using System;
using System.Text;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using J=System.Collections.Generic.Dictionary<string,object>;
partial class Admission {
 sealed partial class Atlas {
  sealed class PB {
    byte[] b; int i,end;
    public PB(byte[] buf,int start,int last){b=buf;i=start;end=last;}
    public PB(byte[] buf):this(buf,0,buf.Length){}
    public bool More{get{return i<end;}}
    void Need(int n){if(n<0||n>end-i)throw new InvalidDataException("Invalid vector tile length.");}
    public ulong Var(){
      ulong n=0;
      for(int sh=0;sh<64;sh+=7){
        Need(1);int v=b[i++];if(sh==63&&v>1)break;
        n|=(ulong)(v&127)<<sh;if(v<128)return n;
      }
      throw new InvalidDataException("Invalid vector tile integer.");
    }
    public int Nat(){return checked((int)Var());}
    public int Delta(){uint u=checked((uint)Var());return (int)(u>>1)^-(int)(u&1);}
    public string Str(){int n=Nat();Need(n);Require(n<=262144,"Oversized vector text.");string s=utf8.GetString(b,i,n);i+=n;return s;}
    public PB Sub(){int n=Nat();Need(n);i+=n;return new PB(b,i-n,i);}
    public void Skip(int tag){
      int n=0;switch(tag&7){
       case 0:Var();return;case 1:n=8;break;case 2:n=Nat();break;case 5:n=4;break;
       default:throw new InvalidDataException("Unsupported vector tile encoding.");
      }
      Need(n);i+=n;
    }
    public object Val(){
      int tag=Nat();
      switch(tag){
        case 10:return Str();case 21:Need(4);return (double)BitConverter.ToSingle(b,i);
        case 25:Need(8);return BitConverter.ToDouble(b,i);
        case 32:return unchecked((long)Var());case 40:return (long)Var();
        case 48:return Delta();case 56:return Var()!=0;default:return null;
      }
    }
  }
  sealed class Feature {
    public string Layer,Key;public J Tags;public int Type; public List<P[]> Paths;
    public string T(string name){object o;return Tags.TryGetValue(name,out o)?Convert.ToString(o,CultureInfo.InvariantCulture):"";}
    public string Class{get{return T("class");}}
    public string Sub{get{return T("subclass");}}
    public double Value(string name,double fallback=0){double d;return double.TryParse(T(name),NumberStyles.Float,CultureInfo.InvariantCulture,out d)&&!Double.IsInfinity(d)&&!Double.IsNaN(d)?d:fallback;}
  }
  static readonly HashSet<string> keysNeeded=new HashSet<string>{"class","subclass","brunnel","service","name","name:zh","name:zh-Hans","name:en","name:latin","rank","level","ref","render_height","render_min_height","hide_3d","layer","access","indoor","tunnel","oneway","intermittent","localrank","network","colour"};
  static readonly HashSet<string> layerNames=new HashSet<string>{"building","transportation","water","waterway","landcover","park","poi","place","transportation_name","aeroway"};
  int tileCount,vertexBudget=3000000,featureBudget=245000;
  IEnumerable<Feature> ReadTile(byte[] bytes,int tx,int ty,bool detail=false){
    var layers=detail?SurveyLayers:layerNames;
    var attributes=detail?SurveyKeys:keysNeeded;
    PB doc=new PB(bytes);
    while(doc.More){
      int j=doc.Nat();if(j!=26){doc.Skip(j);continue;}
      var blob=doc.Sub();var names=new List<string>();var values=new List<object>();var seq=new List<PB>();int extent=4096;string layer="";
      while(blob.More){
        int tag=blob.Nat();
        if(tag==10){layer=blob.Str();if(!layers.Contains(layer))break;}
        else if(tag==18){Require(--featureBudget>=0,"Too many vector objects. Reduce the extent.");seq.Add(blob.Sub());}
        else if(tag==26){Require(names.Count<2048,"Invalid vector dictionary.");names.Add(blob.Str());}
        else if(tag==34){Require(values.Count<150000,"Too many vector attributes.");values.Add(blob.Sub().Val());}
        else if(tag==40)extent=blob.Nat();else blob.Skip(tag);
      }
      if(!layers.Contains(layer))continue;
      Require(extent>=256&&extent<=65536,"Unexpected tile resolution.");
      double step=span/extent;
      foreach(var f in seq){
        string id="";var bag=new J();int type=0;PB geometry=null;
        while(f.More){
          int tag=f.Nat();
          if(tag==8)id=f.Var().ToString(CultureInfo.InvariantCulture);
          else if(tag==18){
            var pairs=f.Sub();
            while(pairs.More){
              int a=pairs.Nat(),b=pairs.Nat();Require(a<names.Count&&b<values.Count,"Bad vector tags.");
              if(attributes.Contains(names[a]))bag[names[a]]=values[b];
            }
          }else if(tag==24)type=f.Nat();
          else if(tag==34)geometry=f.Sub();else f.Skip(tag);
        }
        if(geometry==null||type<1||type>3)continue;
        if((layer=="poi"||layer=="place"||layer=="transportation_name")&&!bag.ContainsKey("name")&&!bag.ContainsKey("name:en"))continue;
        int x=0,y=0;
        List<P[]> paths=new List<P[]>();List<P> current=null;
        while(geometry.More){
          int word=geometry.Nat(),cmd=word&7,n=word>>3;
          Require(n>0&&n<1000000,"Invalid geometry length.");
          if(cmd==7){Require(current!=null&&n==1,"Invalid polygon end.");continue;}
          Require((cmd==1||cmd==2)&&(vertexBudget-=n)>=0,"Invalid geometry or area too dense.");
          for(int k=0;k<n;k++){
            if(cmd==1){
              if(current!=null)paths.Add(current.ToArray());
              current=new List<P>();
            }
            x=checked(x+geometry.Delta());y=checked(y+geometry.Delta());
            Require(current!=null&&Math.Abs((long)x)<=extent*5&&Math.Abs((long)y)<=extent*5,"Invalid tile coordinates.");
            current.Add(new P(tx*span+x*step-half,half-ty*span-y*step));
          }
        }
        if(current!=null)paths.Add(current.ToArray());
        if(paths.Count>0)yield return new Feature{Type=type,Layer=layer,Key=id,Tags=bag,Paths=paths};
      }
    }
  }
 }
}
