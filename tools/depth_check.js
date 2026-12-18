() => {
 const w=innerWidth,h=innerHeight,cv=document.createElement('canvas');cv.width=w;cv.height=h;
 const g=cv.getContext('2d',{willReadFrequently:true}),dp=depthPass,record={};
 const a={nx:41,ny:41,point:()=>[0,0,center],scene:{visibleAt:()=>true}};
 const dx=(.5+ox)*w,dy=(.506+oy)*h,f=6,el=15*Math.PI/180,ce=Math.cos(el),se=Math.sin(el);
 const coat=['#a96437','#b59361','#b87623','#ba7031','#ba8931'];
 function hash(){
   const bytes=new Uint32Array(g.getImageData(0,0,w,h).data.buffer);
   let n=0;for(const px of bytes)n=Math.imul(n^px,16777619);
   return (n>>>0).toString(16)
 }
 function start(s=1,top=false){
  g.clearRect(0,0,w,h);dp.begin({f,se:top?1:se,ce:top?0:ce,c:s,s:0,x0:0,y0:0},true)
 }
 function unit(name,y,color='蓝',z=0,env='fixed'){
   const m=quickMesh({kind:'form',size:26,site:'land',name:'测试',parts:'B'+color+' 0 0 13 13 8 26'});
   dp.unit(a,m,{id:7,m:26,angle:0,env},{p:[0,y,center+z],tilt:0},[name],false)
 }
 function building(y,voids=[]){
  const loop=[[-8,y-4,center],[8,y-4,center],[8,y+4,center],[-8,y+4,center]];
  const h={fid:1,geo:[0,y,center],shell:{top:center,loops:[loop,...voids],k:0},z:26};
  dp.house(h,coat,'#2277ff',true)
 }
 function check(ok,msg){if(!ok)throw Error(msg)}
 const at=()=>dp.at(dx,dy-12*ce*f)?.[0]||'none';
 for(const s of [1,-1]){
   for(const mixed of [false,true]){
     const all=[];
     for(const rev of [false,true]){
       start(s);const ab=[()=>unit('north',-10),()=>mixed?building(10):unit('south',10,'红')];
       for(const fn of rev?ab.reverse():ab)fn();
       dp.finish(g);
       all.push([at(),hash()])
     }
     check(all[0][1]===all[1][1],'order '+s+JSON.stringify(all));
     check(all[0][0]===all[1][0]&&all[0][0]===(s===1?(mixed?'roof':'south'):'north'),'pick '+s+JSON.stringify(all));
     record[(mixed?'shell':'models')+s]=all;
   }
 }
 for(const d of [1,-1]){
   start(d);building(0);dp.finish(g);dp.startActors();
   unit('vehicle',-10,'绿',0,'land');dp.finishActors(g);
   const seen=at();check(seen===(d===1?'roof':'vehicle'),'vehicle '+seen);
   record['actor'+d]=seen
 }
 start(1,true);
 const holes=[[[-4,-2,center],[-4,2,center],[4,2,center],[4,-2,center]]];
 building(0,holes);dp.finish(g);
 check(!dp.at(dx,dy)&&dp.at(dx+6*f,dy)?.[0]==='roof','inner void');
 record.courtyard=true;
 start();
 let sampled=0,raised=0;
 a.point=(u,v)=>{const x=(u/40-.5)*D.size[0],y=(v/40-.5)*D.size[1];sampled++;const z=2+.25*x+3*Math.max(0,1-Math.abs(x)/2);raised=Math.max(raised,z);return[x,y,center+z]};
 unit('slope',0);dp.finish(g);
 check(raised>4&&sampled>16,'undersampled');
 const checkEdge=[];
 for(const i of [-5,-2,1,3,5]){
   const z=a.point((i/D.size[0]+.5)*40,20)[2]-center;
   const pos=dy+(4*se-(z*height*relief+1)*ce)*f;
   const p=dp.at(dx+i*f,pos);checkEdge.push(p?.[0]||null)
 }
 check(checkEdge.every(q=>q==='slope'),'floating base '+checkEdge);
 record.slope={samples:sampled,contact_tests:checkEdge.length,highest:raised};refresh();return record
}