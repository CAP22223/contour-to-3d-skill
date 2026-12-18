// Agent-side component grammar. Produces ordinary workshop primitives on the existing live channel.
// No binary mesh library, network, UI mode or example-specific model names.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
partial class Admission {
 sealed class Construction {
  static readonly string[] colors={"深蓝","白","黑","灰","银","蓝","青","绿","黄","橙","红","棕","木","紫","粉","金"};
  static readonly string[] baseShapes={"窄体","方体","横体","塔身","立柱","廊柱"};
  static readonly string[] caps={"平顶","弧顶","圆顶","坡顶","尖顶","塔尖"};
  readonly Dictionary<string,string> pref=new Dictionary<string,string>();
  readonly List<string> parts=new List<string>();
  string main="白",shape="",roof="";
  bool Has(string k){return pref.ContainsKey(k);}
  string Color(string k,string d){return Has(k)&&pref[k]!=""?pref[k]:d;}
  void Add(string k,params double[] v){
    parts.Add(k+" "+String.Join(" ",v.Select(t=>t.ToString(CultureInfo.InvariantCulture)).ToArray()));
  }
  static string Alias(string name){
    switch(name){
      case "招牌":case "标牌":case "门牌":return "顶牌";
      case "格窗":case "格子窗":case "窗框":case "玻璃窗格":return "窗格";
      case "窗户":return "窗";
      case "圆柱":return "立柱";
      case "尖塔":return "塔尖";
      case "圆弧顶":return "弧顶";
      case "玻璃窗":return "窗";
      case "表盘":case "钟面":case "时钟":case "四面钟面":return "四面钟";
      case "顶棚":case "檐篷":return "雨棚";
      case "台基":return "底座";
      case "长体":return "横体";
      case "亭体":return "窄体";
      default:return name;
    }
  }
  void Read(string input){
    foreach(string token in Regex.Split(input.Trim(),@"[\s,，、\+＋]+")){
      if(token.Length==0)continue;
      var z=colors.FirstOrDefault(c=>token.StartsWith(c,StringComparison.Ordinal))??"";
      var k=Alias(token.Substring(z.Length).TrimStart('色'));
      if(k.Length==0){Require(z!="","Choose a material.");main=z;continue;}
      if(baseShapes.Contains(k)){Require(shape==""||shape==k,"只选一个主体。");shape=k;if(z!="")main=z;continue;}
      if(caps.Contains(k)){Require(roof==""||roof==k,"只选一种屋顶。");roof=k;}
      else Require(In(k,"底座","玻璃门","门","窗","窗格","顶牌","雨棚","柜台","四面钟","横带","旗杆","栏杆"),"不支持构件「"+k+"」。请用窄体、方体、横体、塔身、立柱或廊柱，加底座、门、玻璃门、窗、窗格、顶牌、雨棚、柜台、四面钟、横带、旗杆、栏杆及屋顶。其它造型用 make。");
      pref[k]=z;
    }
    Require(shape!="","kit 需指定一个主体，如 红 窄体 玻璃门 白顶牌。");
    if(shape=="廊柱")Require(!Has("门")&&!Has("玻璃门")&&!Has("窗")&&!Has("窗格")&&!Has("四面钟"),"敞开廊柱无墙面，可添加柜台或栏杆。");
    if(shape=="立柱")Require(!Has("门")&&!Has("玻璃门")&&!Has("窗")&&!Has("窗格")&&!Has("四面钟")&&!Has("顶牌"),"圆柱使用环带与柱顶。门窗、招牌或四面钟需要平墙。");
    Require(!Has("四面钟")||shape=="塔身"||shape=="窄体"||shape=="方体","四面钟使用方形截面的主体。");
    Require(!Has("四面钟")||(!Has("窗格")&&!Has("顶牌")),"钟面与窗格或顶牌重叠。请分开选择。");
  }
  string Build(string input){
    var sections=Regex.Split(input,"[;；]");Read(sections[0]);
    bool tall=shape=="塔身",slim=shape=="窄体",wide=shape=="横体",post=shape=="立柱",open=shape=="廊柱",dial=Has("四面钟");
    int a=tall?8:slim?22:wide?48:post?10:38,b=wide?27:a;
    int h=tall?110:slim?88:wide?46:post?94:open?56:72;
    int k0=Has("底座")||open?4:0,zTop=h+k0;
    string cap=Color(roof,main);
    if(k0>0)Add("B"+Color("底座",main=="黑"?"灰":"黑"),0,0,2,a*2+(tall?1:6),b*2+(tall?1:6),4);
    if(post)Add("C"+main,0,0,k0+h/2,a,a,h);
    else if(open){
     Add("QB"+main,a-4,b-4,k0+h/2,6,6,h);
     Add("B"+main,0,0,zTop-2,2*a,2*b,4);
    }else Add("B"+main,0,0,k0+h/2,2*a,2*b,h);
    bool grid=Has("窗格"),door=Has("门")||Has("玻璃门"),glazed=Has("玻璃门");
    if(grid||door||Has("窗")){
      int lo=k0+(slim?13:6),hi=zTop-(Has("顶牌")?17:7);
      if(dial)hi=zTop-2*a-7;
      int center=(lo+hi)/2,gh=hi-lo,gw=2*(a-(tall?3:slim?4:8));
      string glass=Color(glazed?"玻璃门":"窗",main=="深蓝"?"青":"深蓝");
      string frame=Color("窗格",main);
      if(grid){
        string t=wide?"B":"QB";int n=wide?3:2;
        Add(t+glass,0,b+1,center,gw,2,gh);
        for(int j=1;j<=n;j++)Add(t+frame,-gw/2+gw*j/(n+1),b+2,center,2,2,gh);
        for(int j=1;j<=2;j++)Add(t+frame,0,b+2,lo+gh*j/3,gw,2,2);
        if(door)Add("B银",gw/2-2,b+3,center-4,2,2,7);
      }else{
        if(door){
          int dw=Math.Max(7,slim?2*a-9:Math.Min(2*a-6,18)),dh=slim?hi-k0-4:Math.Min(hi-k0,30);
          Add("B"+(glazed?glass:Color("门","木")),0,b+1,k0+dh/2,dw,2,dh);
          Add("B银",dw/2-2,b+2,k0+dh/2,2,2,5);
        }
        if(Has("窗")){
          if(a>=30)Add("MB"+glass,(a+9)/2,b+1,center,a-15,2,Math.Max(6,gh-5));
          else if(!door)Add("QB"+glass,0,b+1,center,gw,2,gh);
          else Add("MB"+glass,a+1,0,center,2,b,Math.Max(5,gh-4));
        }
      }
    }
    if(Has("顶牌"))Add((wide||open?"B":"QB")+Color("顶牌","白"),0,b+1,zTop-(open?2:8),2*a-9,2,open?5:9);
    if(Has("横带")){
     int level=k0+h/3;
     if(post)Add("C"+Color("横带","金"),0,0,level,a+1,a+1,4);
     else Add("B"+Color("横带","金"),0,0,level,2*a+2,2*b+2,3);
    }
    if(Has("柜台"))Add("B"+Color("柜台","木"),0,b+3,k0+11,2*a-10,9,22);
    if(Has("栏杆")){
      Require(open,"栏杆适配廊柱。");
      Add("QB"+Color("栏杆","灰"),0,b-4,k0+16,2*a-7,3,3);
      Add("QB"+Color("栏杆","灰"),0,b-4,k0+8,3,3,16);
    }
    if(Has("雨棚"))Add("B"+Color("雨棚","蓝"),0,b+6,zTop-13,2*a+4,17,3);
    if(dial){
     int center=zTop-a-1,rr=a-3;
     Add("B深蓝",0,0,center,a*2+2,a*2+2,a*2+2);
     Add("B金",0,0,center-a-1,a*2+4,a*2+4,2);
     Add("QR金",0,b+1,center,0,b+2,center,rr+1);
     Add("QR"+Color("四面钟","白"),0,b+2,center,0,b+3,center,rr);
     Add("QR黑",0,b+3.18,center,-Math.Max(2,rr*.53),b+3.18,center+rr*.38,.33);
     Add("QR黑",0,b+3.18,center,Math.Max(2,rr*.53),b+3.18,center+rr*.68,.31);
    }
    int head=zTop;
    if(roof!=""){
      Add("B"+(dial?"金":cap),0,0,zTop+1,2*a+4,2*b+4,3);
      head=zTop+2;
      if(roof=="弧顶"||roof=="圆顶"){
        int dz=roof=="弧顶"?Math.Max(a/4,4):a;
        Add("E"+cap,0,0,head,a+1,b+1,dz);head+=dz;
      }else if(roof=="坡顶"){
        int p=a+2,q=b+2,hi=head+Math.Max(8,b/2);
        Add("MP"+cap,p,q,head,p,-q,head,p,0,hi);
        foreach(int v in new[]{q,-q}){
         Add("P"+cap,-p,v,head,p,v,head,p,0,hi);
         Add("P"+cap,-p,v,head,p,0,hi,-p,0,hi);
        }
        head=hi;
      }else if(roof=="尖顶"||roof=="塔尖"){
        int rise=roof=="塔尖"?(tall?37:Math.Max(22,a*2)):a;
        if(wide)Add("C"+cap,0,0,head+rise/2,b,0,rise);
        else if(tall&&roof=="塔尖"){
          Add("QP"+cap,-a-1,b+1,head,a+1,b+1,head,0,0,head+rise*.57);
          Add("B"+Color("窗","灰"),0,0,head+rise*.47,a*.91,b*.91,rise*.31);
          Add("B金",0,0,head+rise*.595,a+1,b+1,1);
          Add("C"+cap,0,0,head+rise*.8,a*.57,.36,rise*.4);
        }else Add("QP"+cap,-a-1,b+1,head,a+1,b+1,head,0,0,head+rise);
        head+=rise;
        if(roof=="塔尖")Add("C金",0,0,head+2,1,0,6);
      }
    }
    if(Has("旗杆")){
      Add("C银",0,0,head+11,1,1,24);
      Add("B"+Color("旗杆","红"),9,0,head+18,18,1,10);
    }
    foreach(var s in sections.Skip(1)){
      var v=s.Trim();if(v=="")continue;
      Require(Regex.IsMatch(v,@"^[MQ]?[BCEROP][\u4E00-\u9FFF]{1,2}\s+[-+0-9., ]+$"),"自定义补件请用 make 几何串。");parts.Add(v);
    }
    int slots=parts.Sum(z=>z[0]=='Q'?4:z[0]=='M'?2:1);
    Require(slots<=32,"展开后 "+slots+" 个零件，超过 32。请减少窗格或附件。");
    return String.Join(";",parts);
  }
  public static string[] Expand(string[] a){
    Require(a.Length>=7&&a.Length<=9,"-Put page.html kit '@地名' 名字 最长边米 [land|water|air50] '颜色 主体 构件 …' [方位角]");
    if(a.Length==7)a=new[]{a[0],a[1],a[2],a[3],a[4],a[5],"land",a[6]};
    Require(a[7].Length<=900&&!a[7].Any(c=>c=='|'||char.IsControl(c)),"构件参数超长或包含非法字符。");
    a[7]=new Construction().Build(a[7]);a[2]="make";return a;
  }
 }
}