using System;
using System.Linq;
using System.Collections.Generic;
partial class Admission {
 sealed partial class QuickPlan {
    bool DetailPlan {get{return ReadPlanInk&&fine&&quality!="快速"&&quality!="草模";}}
    // The public scene schema stays unchanged: each optional style travels
    // with its editable kit. Legacy readers still have the same plan and height.
    void StyleVerifiedPlan(){
        viewer.Precision=true;
        int styled=0;
        for(int index=0;index<put.Count;index++){
            string id=Text(put[index][0]);
            if(!kits.ContainsKey(id))continue;
            var k=(object[])kits[id];
            if(Text(k[0])!="屋")continue;
            var data=(object[])k[2];
            if(data.Length!=3||object.Equals(data[2],true))continue;
            string name=labelOwners.Where(p=>object.Equals(p.Value,index+1)).Select(p=>p.Key).FirstOrDefault()??"";
            if(motifs.ContainsKey(name))continue;
            string role="";
            if(new[]{"宿舍","公寓","宿舍楼","住宅楼","住宿楼","住宿区","住宅区"}.Any(x=>name.EndsWith(x,StringComparison.Ordinal)))role="residence";
            else if(new[]{"体育馆","礼堂","剧场","展厅","会堂","演艺厅","厂房","车间","仓库"}.Any(x=>name.EndsWith(x,StringComparison.Ordinal)))role="hall";
            else if(new[]{"图书馆","教学楼","艺术楼","学校","教学区","办公楼","实验楼","行政楼","综合楼"}.Any(x=>name.EndsWith(x,StringComparison.Ordinal)))role="academic";
            // Alternate roof finishes on unclassified traced buildings. The
            // paint treatment is decorative and never assigned as a name.
            if(role==""&&Text(k[1])=="棕")continue;
            if(role=="")role="stone";
            k[2]=new object[]{data[0],data[1],data[2],"plan-"+role};
            styled++;
        }
        briefInfo["detailedFacades"]=styled;
    }
 }
 sealed partial class Diagram {
    public bool Precision;
    byte[] kerb;
    // Distance in texture-mask space is evaluated once when exporting the
    // base, not per animation frame. Water and path pixels keep precedence.
    void StreetEdges(){
        if(!Precision||pavingMask==null)return;
        int w=pwGround,h=phGround;
        kerb=new byte[w*h];
        for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
            int i=y*w+x;
            if(pavingMask[i]==0)continue;
            if(pavingMask[i-1]==0||pavingMask[i+1]==0||pavingMask[i-w]==0||pavingMask[i+w]==0)kerb[i]=1;
            else if(x>=2&&y>=2&&x<w-2&&y<h-2&&
                (pavingMask[i-2]==0||pavingMask[i+2]==0||pavingMask[i-w*2]==0||pavingMask[i+w*2]==0))kerb[i]=2;
        }
    }
    void EdgeTint(byte[] row,int p,int x,int y){
        byte a=kerb[(y*phGround/th)*pwGround+x*pwGround/tw];if(a==0)return;
        double r=a==1?-.23:.07;
        for(int k=0;k<3;k++)row[p+k]=Byte(row[p+k]*(1+r));
    }
 }
}
