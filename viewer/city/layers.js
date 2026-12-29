function setupScene(a,stored){
 const src=a.mask||{},fac=src.features||{},bd=JSON.parse(src.scene?.[0]==='~'?new TextDecoder().decode(unpackCT3(src.scene)):src.scene||'null');
 const flags={roads:true,houses:true,transport:true,...stored},side=$('scenePanel'),quick=$('quickLayers');
 groundOrigin=bd?.origin||null;
 const ratio=65535,W=D.size[0],H=D.size[1],toGeo=(x,z)=>a.point(x*(a.nx-1)/ratio,z*(a.ny-1)/ratio);
 const roads=[[],[],[]],houses=[],footprints=[],sites=fac.locations||[];
 const boxes=new Map(),totals={roads:0,houses:0,outlines:0};
 const models=sceneModels[1],bounds={};
 for(const k of Object.keys(models)){
    const v=models[k][0];bounds[k]=[0,1,2].map(j=>Math.max(...v.map(q=>q[j]))-Math.min(...v.map(q=>q[j])))
 }
 function validPoint(x){return Number.isInteger(x)&&x>=0&&x<=ratio}
 function strip(flat,start){
  if(!Array.isArray(flat)||flat.length<start+4||(flat.length-start)%2||!flat.every(validPoint))throw Error('图层坐标无效');
  const pts=[];
  for(let i=start;i<flat.length;i+=2)pts.push(toGeo(flat[i],flat[i+1]));
  let x=0,y=0,h=0;for(const p of pts){x+=p[0];y+=p[1];h+=p[2]}
  const center=[x/pts.length,y/pts.length,h/pts.length];let r=0,dz=0;
  for(const p of pts){r=Math.max(r,Math.hypot(p[0]-center[0],p[1]-center[1]));dz=Math.max(dz,Math.abs(p[2]-center[2]))}
  return{pts,center,r,dz}
 }
 // Reuse the map camera for source polygons, including voids. Positions are metres.
 const hitBrush=document.createElement('canvas').getContext('2d');
 let surfaceCount=bd?.masses?.length||0;
 let featureCount=surfaceCount?new Set(bd.masses.map(m=>m[2])).size:0;
 function makeShell(fid,m,paths=footprints,bins=boxes,list=houses){
   const [dm,src,ref,k,voids]=m,outer=paths[fid];
   if(!outer||!(dm>0&&dm<=10000)||!Array.isArray(voids)||voids.length>127)throw Error('建筑图层格式无效');
   const loops=[outer.pts,...voids.map(q=>strip(q,0).pts)];
   let x0=Infinity,x1=-Infinity,y0=Infinity,y1=-Infinity,top=-Infinity;
   for(const q of outer.pts){
     x0=Math.min(x0,q[0]);x1=Math.max(x1,q[0]);y0=Math.min(y0,q[1]);y1=Math.max(y1,q[1]);top=Math.max(top,q[2])
   }
   // Orient all exteriors consistently. Interior sides must face the void.
   for(let index=0;index<loops.length;index++){
     const q=loops[index];let area=0;
     for(let i=0,j=q.length-1;i<q.length;j=i++)area+=q[j][0]*q[i][1]-q[i][0]*q[j][1];
     if((area>0)!==(index===0))q.reverse()
   }
   outer.courts=loops.slice(1);
   let cx=0,cy=0,longest=0;
   for(const f of [.5,.25,.75,.1,.9,.38,.62]){
     const y=y0+(y1-y0)*f,cuts=[];
     for(const loop of loops)for(let i=0,j=loop.length-1;i<loop.length;j=i++){
       const a=loop[j],b=loop[i];
       if(a[1]>y!==b[1]>y)cuts.push(a[0]+(b[0]-a[0])*(y-a[1])/(b[1]-a[1]))
     }
     cuts.sort((a,b)=>a-b);
     for(let j=0;j+1<cuts.length;j+=2)if(cuts[j+1]-cuts[j]>longest){cx=(cuts[j]+cuts[j+1])*.5;cy=y;longest=cuts[j+1]-cuts[j]}
   }
   if(!longest){cx=outer.pts[0][0];cy=outer.pts[0][1]}
   const geo=toGeo((cx/W+.5)*ratio,(cy/H+.5)*ratio);
   const span=Math.min(225,Math.max(96,Math.min(W,H)/60)),key=Math.floor(cx/span)+','+Math.floor(cy/span);
   const block=bins.get(key)||[];if(!block.length)bins.set(key,block);
   const shape={loops,top,src,ref,k,cx:(x0+x1)/2,cy:(y0+y1)/2};
   const h={fid,geo,w:x1-x0,d:y1-y0,z:dm*.1,heading:0,block,shell:shape,id:'footprint',radius:Math.hypot(x1-x0,y1-y0)};
   block.push(h);list.push(h)
 }
 // Roof and visible wall faces share vertices. The floor is sampled at each corner.
 const swatches=[
  ['#879caf','#9cacba','#a4b2bd','#94a9ba','#b0b7be','#8297a9'],
  ['#768692','#788a9c','#697d8c'],['#94a8ae','#8fa2b7','#889ea7'],['#a77d69','#9d806d','#8093a1']
 ];
 const skin=D.sandbox?.paint;
 if(D.sandbox?.material){
   const tone=skin==='暮色'?['#465974','#58798a','#62788d','#ad795c','#34495d','#4e6381']:
     skin==='沙岩'?['#d59e7b','#b97a59','#ae6950','#87614d','#cb8860','#e6c79c']:
     ['#637b86','#617688','#78918a','#9a715d','#b77d5c','#597181'];
   for(let k=0;k<4;k++)swatches[k]=[tone[k],tone[(k+1)%6],tone[(k+2)%6],tone[k],tone[(k+3)%6]]
 }
 const stone=skin==='暮色'?['#465578','#6c7690','#8e9bb1','#bfc4d1','#e0dfda']:['#9aa7b2','#b7c2c8','#d1d5d6','#e7e7df','#fff9ea'];
 const sand=['#988a72','#b9a892','#d8c8ac','#ede1c8','#fff3d9'];
 function drawBody(g,h,cs,sn,se,lift,xref,yref,base,detail,preview=false,terrainLift=lift){
   g.lineJoin='round';g.setLineDash([]);
   const q=h.shell,coat=q.k===1?sand:stone,roofs=swatches[q.k]||swatches[0],color=roofs[h.fid%roofs.length];
   const upper=(q.top-base)*terrainLift+h.z*lift,high=h.z*lift,facade=detail&&high>13;
   const size=Math.hypot(cs,sn),trim=detail&&size>1.15;
   const lid=new Path2D(),faces=preview?null:new Path2D();
   for(const ring of q.loops){
     let v=ring[ring.length-1],x=xref+v[0]*cs-v[1]*sn,b=yref+(v[0]*sn+v[1]*cs)*se;
     let baseY=b-(v[2]-base)*terrainLift,y=b-upper;
     lid.moveTo(x,y);
     for(const a of ring){
       const u=xref+a[0]*cs-a[1]*sn,c=yref+(a[0]*sn+a[1]*cs)*se,t=c-upper,lower=c-(a[2]-base)*terrainLift;
       lid.lineTo(u,t);
       if(x-u>.015&&high>.14){
         const dx=x-u,dy=y-t;
         const light=(dx*.57-dy)/(Math.hypot(dx,dy)+.0001);
         g.fillStyle=coat[clamp(Math.round(1.16+2.4*light),0,4)];
         g.beginPath();g.moveTo(x,baseY);g.lineTo(u,lower);g.lineTo(u,t);g.lineTo(x,y);g.closePath();g.fill();
         if(faces){faces.moveTo(x,baseY);faces.lineTo(u,lower);faces.lineTo(u,t);faces.lineTo(x,y);faces.closePath()}
         if(trim&&dx>1.5){
           g.strokeStyle='rgba(39,54,70,.21)';g.lineWidth=.65;g.beginPath();g.moveTo(x,baseY);g.lineTo(x,y);g.stroke();
           if(facade&&dx>6){
             const floors=Math.min(18,Math.floor(h.z/3.05)),ww=Math.max(.55,Math.min(2.7,size*.48));
             if(floors&&dx>ww*3){
               const rows=Math.min(floors,Math.max(1,Math.floor(high/4)));
               g.lineWidth=Math.min(high/rows*.39,Math.max(1,1.15*size));
               g.setLineDash([ww*1.65,ww]);g.strokeStyle=q.k===1?'#5e514381':'#38526885';
               g.beginPath();
               for(let j=0;j<rows;j++){
                 const dz=high*((j+.55)/rows);
                 g.moveTo(u+dx*.085,t+dy*.085+dz);g.lineTo(x-dx*.085,y-dy*.085+dz)
               }
               g.stroke();g.setLineDash([])
             }
           }
         }
       }
       x=u;y=t;baseY=lower
     }
     lid.closePath()
   }
   g.fillStyle=color;g.fill(lid,'evenodd');
   if(h.radius*size>5){
     g.lineWidth=trim?1.45:.66;g.strokeStyle=trim?'#eff3f4':'#eef2f4bf';g.stroke(lid);
     if(trim){g.lineWidth=.55;g.strokeStyle='#4d667dbd';g.stroke(lid)}
   }
   if(!preview){q.lid=lid;q.walls=faces}
 }
 function previewBody(g,h,angle,tilt,z){
   const q=h.shell,dist=Math.hypot(h.w,h.d),e=clamp(tilt,.11,1.47),se=Math.sin(e),ce=Math.cos(e);
   const unit=Math.min(722/dist,420/(h.z*ce+dist*se+1))*z;
   const cs=Math.cos(angle+.4)*unit,sn=Math.sin(angle+.4)*unit;
   drawBody(g,h,cs,sn,se,ce*unit,460-q.cx*cs+q.cy*sn,265-(q.cx*sn+q.cy*cs)*se+h.z*unit*ce*.5,q.top,true,true)
 }

 let houseAnchor,initIssue='';
 if(surfaceCount){urbanView=true;fitViewport()}
 if(bd){
  try{
   if(bd.scale!==ratio||bd.format!=='ct3-scene-1'||Math.abs(W-bd.origin.nominalMapSize[0])>.25||Math.abs(H-bd.origin.nominalMapSize[1])>.25)throw Error('底图尺寸和要素不一致');
   for(const line of bd.roads)roads[line[0]].push(strip(line,1));
   for(const f of bd.footprints)footprints.push(strip(f,0));
   if(surfaceCount!==0&&surfaceCount!==footprints.length)throw Error('楼体数量与来源不符');
   for(let i=0;i<surfaceCount;i++)makeShell(i,bd.masses[i]);
   // Only a labelled, unambiguous single loop may take a landmark roof.
   // Retain the footprint object for layer visibility, selection and source checks.
   if(D.sandbox?.studio&&Array.isArray(D.sandbox.caps))for(const [index,role]of D.sandbox.caps.slice(0,5)){
     const h=houses[index],q=h?.shell;
     if(!q||q.loops.length!==1||q.loops[0].length>16||!['wave','dome'].includes(role))continue;
     const dim=Math.max(h.w,h.d),H0=h.z/dim;
     if(dim<1||H0<.04||H0>.6)continue;
     const ring=q.loops[0].map(([x,y])=>[(x-q.cx)/dim,(y-q.cy)/dim]);
     try{
       const mesh=quickMesh({kind:'form',name:'展馆',size:dim,site:'land',parts:'B木 0 0 1 8 7 2',kit:['屋','蓝',[ring,H0,false,role]]});
       if(!mesh.frame)continue;
       const [span,x,y]=mesh.frame;
       h.facility={mesh,settings:{m:dim*span,env:'fixed',id:5,angle:0},loc:{p:[q.cx+x*dim,q.cy+y*dim,q.top]}}
     }catch(_){/* Keep the validated base polygon when a custom roof cannot fit. */}
   }
   for(const q of bd.sites){
     const [fid,x,z,theta,w,d]=q;
     if(!footprints[fid]||!validPoint(x)||!validPoint(z)||!Number.isFinite(theta)||!validPoint(w)||!validPoint(d)||w<5||d<5)throw Error('房屋位置无效');
     const geo=toGeo(x,z),span=Math.min(225,Math.max(96,Math.min(W,H)/60));
     const key=Math.floor(geo[0]/span)+','+Math.floor(geo[1]/span);
     const block=boxes.get(key)||[];if(!block.length)boxes.set(key,block);
     const h={fid,geo,w:w/10,d:d/10,heading:theta/10000,block};
     block.push(h);houses.push(h)
   }
   const dense=[...boxes.values()].sort((l,r)=>r.length-l.length);
   for(const block of dense){
     for(const h of block){
       if(h.shell)continue;
       const city=block.length>9,group=city?['urban-04','urban-05','urban-06','urban-01']:['rural-01','rural-02','rural-03'];
       h.id=group[h.fid%group.length];const [x,y,z]=bounds[h.id];
       h.sx=h.w/x;h.sy=h.d/y;h.sz=clamp(Math.sqrt(h.sx*h.sy),.72,1.23);h.z=z*h.sz;
     }
   }
   houseAnchor=dense[0]?.[Math.floor(dense[0]?.length/3)];
  }catch(e){initIssue='图层检查失败，已保留基础地形。'+e.message;for(const r of roads)r.length=0;houses.length=footprints.length=0}
 }
 const num=roads.reduce((n,v)=>n+v.length,0);
 const airports=sites.filter(t=>t.id==='airport'),stations=sites.filter(t=>t.id==='station');
 const names=[num?'道路':'',houses.length?'建筑':'',airports.length?'机场':'',stations.length?'车站':''].filter(Boolean);
 {
   const mapped=!!(names.length||src.references?.length||D.sandbox?.material);
   $('openScene').hidden=!mapped;quick.dataset.mapped=mapped?'1':'0';
   txt('layerList','图层');$('openScene').title=(names.join(' · ')||'地图')+' · 图层和来源';quick.hidden=false;
   $('qVisit').hidden=!houseAnchor;
   const layout=()=>quick.style.top=(document.querySelector('header').getBoundingClientRect().bottom+13)+'px';
   layout();addEventListener('resize',layout)
 }
 function focusOn(xyz,unit,zoom,road){
   if(!loaded)return;
   a.stop();if(!gl)wake();transition=null;focus=-1;localPivot=xyz;flat=false;relief=1;markFlat();ox=oy=0;
   if(zoom&&paperIndex>=0)kind=paperIndex;E=zoom?38:55;Y=zoom?-19:D.angle;scale=clamp(unit/viewUnits,.38,105);
   if(road){E=29;Y=road.y}height=road?1:zoom?Math.min(1.25,D.exag):Math.min(1.65,D.exag);$('ex').value=height;
   if(a.ready())a.close();refresh()
 }
 // Choose up to four distinct neighbourhoods from the existing spatial buckets.
 // Evaluate at most 256 occupied cells, only on the first request.
 let areas,areaIndex=0;
 function districts(){
   const span=clamp(Math.min(W,H)/60,96,225),out=[];
   const ranks=[...boxes.values()].sort((a,b)=>b.length-a.length).slice(0,256).map(rows=>{
     const house=rows[Math.floor(rows.length/3)],p=house.geo;
     const x=Math.floor(p[0]/span),y=Math.floor(p[1]/span);
     let n=0;
     for(let i=x-2;i<=x+2;i++)for(let j=y-2;j<=y+2;j++)n+=boxes.get(i+','+j)?.length||0;
     return {p,n}
   }).sort((a,b)=>b.n-a.n);
   for(const q of ranks){
     if(out.length===4||out.length&&q.n<Math.max(20,ranks[0].n*.34))break;
     if(!out.some(o=>Math.hypot(q.p[0]-o.p[0],q.p[1]-o.p[1])<span*5.6))out.push(q)
   }
   return out
 }
 function locateUser(p,q){
   const alt=q.env==='air'?(q.amsl?q.alt-p[2]:q.alt):0;
   focusOn([p[0],p[1],p[2]+alt*.48],Math.min(90/q.m,innerHeight*.55/Math.max(1,alt)),false)
 }
 function street(){
   if(!houseAnchor)return;
   areas??=districts();
   const i=areaIndex,q=areas[i],wide=q.n>=110;
   areaIndex=(i+1)%areas.length;flags.houses=true;
   if(areas.length>1){
     txt('qVisit','换街区');$('qVisit').title='第 '+(i+1)+' / '+areas.length+' 处 · 点击切换，R 回全图'
   }
   if(a.ready())sync();
   focusOn(q.p,wide?Math.min(innerWidth/(innerWidth<550?390:605),innerHeight/350):Math.min(innerWidth/350,innerHeight/195),true);
   if(wide){E=35;Y=[-22,19,-34,-29][i]}
 }
 $('qVisit').onclick=street;
 // Find alternating, climbing hairpins on the supplied centerlines only.
 // Reject flat intersections, coarse grids, noise and single turns. One scan.
 function climb(){
  if(!num||Math.max(W/(a.nx-1),H/(a.ny-1))>26)return null;
  let best=null,score=0;
  for(const group of roads)for(const r of group){
    const pts=r.pts;if(pts.length<18||r.dz<18||r.r>1200)continue;
    let prev=null,hand=0,n=0,lo=Infinity,hi=-Infinity;
    for(let j=1;j<pts.length-1;j++){
      const p=pts[j];
      if(prev&&Math.hypot(p[0]-prev[0],p[1]-prev[1])<23)continue;
      let i=j-1,k=j+1;
      while(i>0&&j-i<10&&Math.hypot(p[0]-pts[i][0],p[1]-pts[i][1])<17)i--;
      while(k+1<pts.length&&k-j<10&&Math.hypot(pts[k][0]-p[0],pts[k][1]-p[1])<17)k++;
      const u=p[0]-pts[i][0],v=p[1]-pts[i][1],x=pts[k][0]-p[0],z=pts[k][1]-p[1],ds=Math.hypot(u,v),dt=Math.hypot(x,z);
      if(Math.min(ds,dt)<12||Math.max(ds,dt)>97||u*x+v*z>-.56*ds*dt)continue;
      const side=Math.sign(u*z-v*x);if(!side||side===hand)continue;
      prev=p;hand=side;n++;lo=Math.min(lo,p[2]);hi=Math.max(hi,p[2])
    }
    const s=n*Math.sqrt(hi-lo);
    if(n<3||hi-lo<32||hi-lo<.14*r.r||s<=score)continue;
    score=s;best=r
  }
  if(!best)return null;
  const p=best.center,g=Math.max(35,.6*best.r);
  const h=(x,z)=>a.point(clamp((p[0]+x*g)/W+.5,0,1)*(a.nx-1),clamp((p[1]+z*g)/H+.5,0,1)*(a.ny-1))[2];
  const yaw=Math.atan2(h(-1,0)-h(1,0),h(0,-1)-h(0,1));
  const offset=Math.min(best.r*.21,45);
  const target=a.point(clamp((p[0]+offset*Math.sin(yaw))/W+.5,0,1)*(a.nx-1),clamp((p[1]+offset*Math.cos(yaw))/H+.5,0,1)*(a.ny-1));
  return {p:target,r:best.r,dz:best.dz,y:yaw*180/Math.PI}
 }
 const bend=climb();
 $('qBends').hidden=!bend;
 function seeRoad(){
   if(!bend||!a.ready())return;
   flags.roads=true;
   const span=Math.max(130,2*bend.r),vertical=Math.max(115,1.3*bend.r+1.8*bend.dz);
   if(kind===paperIndex)kind=1;
   focusOn(bend.p,Math.min(innerWidth*(innerWidth<691?.81:.62)/span,innerHeight*.51/vertical),false,bend);
   sync()
 }
 $('qBends').onclick=seeRoad;

 const row=(id,title,count,visit)=>{
   const p=elem('label',''),q=document.createElement('input');q.type='checkbox';q.id='vis_'+id;q.checked=!!flags[id];q.disabled=!count;
   q.onchange=()=>{flags[id]=q.checked;sync();a.dirty();refresh()};
   p.append(q,elem('span',title),elem('small',count?count.toLocaleString():'无已核对数据'));
   if(count&&visit){const btn=elem('button','定位');btn.onclick=e=>{e.preventDefault();visit()};p.append(btn)}
   $('scOptions').append(p)
 };
 row('roads','道路中心线',num,bend?seeRoad:()=>{const r=(roads[2].length?roads[2]:roads[1].length?roads[1]:roads[0]).slice().sort((x,y)=>y.r-x.r)[0];flags.roads=true;sync();focusOn(r.pts[r.pts.length>>1],Math.min(.66,innerWidth/1600),false)});
 row('houses','建筑模型',houses.length||footprints.length,houseAnchor?street:null);
 row('transport','交通设施',sites.length||fac.rail?.length||fac.runways?.length);
 const options=[];
 function textureBtn(title,n,detail){
   const b=elem('button',title);b.onclick=()=>{kind=n;sync();refresh()};$('switchMaps').appendChild(b);options.push({b,n,detail})
 }
 function fillMaps(){
   if(options.length||!choices.length)return;
   if(!D.sandbox?.paper)textureBtn('原底图',D.original?0:initial,'使用主图。可切换同范围的辅助地图核对位置。');
   for(const q of choices)textureBtn(q.title.split(' · ')[0],q.n,q.info.note);
   $('mapSwitchBox').hidden=false
 }
 for(const o of sites){
   const b=elem('button',(o.name||({airport:'机场',station:'火车站',tower:'塔台'})[o.id])+'　↗');b.title=o.source||'定位到设施';
   b.onclick=()=>{flags.transport=true;sync();focusOn(a.point(o.uv[0]*(a.nx-1),o.uv[1]*(a.ny-1)),o.id==='airport'?Math.min(.42,innerHeight/1650):1.4,false)};
   $('scFacilities').appendChild(b)
 }
 $('propAuto').onchange=e=>{flags.transport=e.target.checked;sync();a.dirty();refresh()};
 function sync(){
   fillMaps();
   for(const id of ['roads','houses','transport'])$('vis_'+id).checked=!!flags[id]&&!$('vis_'+id).disabled;
   $('propAuto').checked=flags.transport;
   for(const q of options){q.b.classList.toggle('chosen',q.n===kind);if(q.n===kind)txt('switchStatus',q.detail)}
   if(!options.some(x=>x.n===kind))txt('switchStatus','选一张底图进行比对。')
 }
 txt('scNote',initIssue||(D.sandbox?'概念沙盘的地势、建筑位置及高度均为示意。':[num?'黑线沿来源中心线，宽度为示意。':'',surfaceCount?'按建筑轮廓保留内院。缺失高度按层数或建筑类型估算，门窗和屋顶为示意。':houses.length?'远看抽样显示，近看按轮廓放置。外形与高度为示意。':'',!stations.length?'无已核实车站，未添加。':'',!airports.length?'无已核实机场。':''].join('')));
 $('scSources').onclick=()=>{$('about').click();document.getElementById('sceneProof')?.scrollIntoView({block:'start'})};$('scClose').onclick=()=>show(false);
 function show(on){side.hidden=!on;if(on){a.stop();sync()}}
 function info(){
  const box=elem('section','');box.className='scData';box.id='sceneProof';box.append(elem('b',D.sandbox?'沙盘图层':'地图核对记录'));
  if(D.sandbox){box.append(elem('p','概念轮廓 '+surfaceCount+' 处。图上尺寸为设计参数。'));panel.prepend(box);return}
  box.append(elem('p','道路 '+num.toLocaleString()+' 段，'+(surfaceCount?'来源建筑 '+featureCount.toLocaleString()+' 处，楼体 '+houses.length.toLocaleString()+' 块，保留 '+bd.masses.reduce((n,m)=>n+m[4].length,0)+' 个内院。':'建筑轮廓 '+footprints.length.toLocaleString()+' 处，其中 '+houses.length.toLocaleString()+' 处符合模型放置条件。')+'机场 '+airports.length+' 处，跑道 '+(fac.runways?.length||0)+' 条，车站 '+stations.length+' 处，轨道 '+(fac.rail?.length||0)+' 段。'));
  box.append(elem('p','空缺表示没有可用的已核验图层。远景图标做了放大，建筑造型和高度未经实测，黑线宽度不表示道路实际宽度。'));
  if(src.registration!=null)box.append(elem('p','图层配准核对上限 '+(+src.registration).toFixed(2)+' 主图像素。该值不等于实地定位精度。'));
  for(const v of Object.values(src.verified||{}))if(v)box.append(elem('p',String(v)));
  function link(parent,label,url){
   const node=elem('a',label);if(/^https?:\/\//i.test(url)){node.href=url;node.rel='noopener noreferrer';node.target='_blank'}
   parent.append(node)
  }
  for(const r of src.references||[]){
   const p=elem('p','');link(p,r.title,r.source);
   p.append(document.createTextNode('　'+r.pixels.join(' × ')+' · '+(r.status==='REVIEWED'?'已核对':r.status==='DUPLICATE'?'重复图':'仅参考')+'　'+r.note));box.append(p)
  }
  for(const o of sites)box.append(elem('p',(o.name||o.id)+'　'+(o.source||'')+'　'+o.uv.map(x=>x.toFixed(5)).join(', ')));
  const or=bd?.origin;
  if(or){
   const part=elem('p','');link(part,or.label,or.url);box.append(part);
   if(or.tileURL&&or.tiles?.length){
     const list=elem('details',''),inner=elem('div','');inner.id='scDataList';
     list.append(elem('summary','查看 '+or.tiles.length+' 张来源矢量瓦片'));
     for(const [x,y]of or.tiles){const label='14/'+x+'/'+y;link(inner,label,or.tileURL.replace('{z}','14').replace('{x}',x).replace('{y}',y))}
     list.append(inner);box.append(list)
   }
  }
  for(const [i,url]of (fac.sources||[]).entries())if(typeof url==='string'){const p=elem('p','');link(p,'交通数据原始链接 '+(i+1),url);box.append(p)}
  panel.prepend(box)
 }
 if(bd||sites.length||src.references?.length)info();
 sync();


 // Index the original source coordinates once. Each cell owns its features.
 const cells=new Map(),L=clamp(Math.min(W,H)/32,90,850),stampCache=new Map();
 const metric={jobs:0,painted:0,aborted:0,cells:0,faces:0,reused:0,maxSlice:0,cacheKiB:0,version:0};
 let cacheSize=0,ticket=0,settle=0,raf=0,post=null;
 function bin(p,r,dz){
  const X=Math.floor(p[0]/L),Y=Math.floor(p[1]/L),key=X+','+Y;
  let b=cells.get(key);
  if(!b){
    b={center:[(X+.5)*L,(Y+.5)*L,p[2]],r:0,dz:0,road:[[],[],[]],roof:[],outline:[]};cells.set(key,b)
  }
  b.r=Math.max(b.r,Math.hypot(p[0]-b.center[0],p[1]-b.center[1])+r);
  b.dz=Math.max(b.dz,Math.abs(p[2]-b.center[2])+dz);
  return b
 }
 for(let t=0;t<3;t++)for(const r of roads[t])bin(r.center,r.r,r.dz).road[t].push(r);
 for(const v of footprints)bin(v.center,v.r,v.dz).outline.push(v);
 for(const h of houses)bin(h.geo,(h.radius||h.w)+h.z,h.shell?h.z:0).roof.push(h);
 // Orthographic sightline toward the camera on the same two triangles per cell.
 // Run only for on-screen model anchors, after the display budget has been applied.
 const unitX=(a.nx-1)/W,unitY=(a.ny-1)/H;
 function visibleAt(p,lift=0){
   const cam=a.camera(),gain=height*relief*cam.ce;
   if(gain<.0001||!p)return true;
   const u=cam.s*unitX,v=cam.c*unitY;
   const step=.72/Math.max(Math.abs(u),Math.abs(v),1e-12),rise=step*cam.se/gain;
   const xe=step*u,ze=step*v;
   let x=(p[0]+W*.5)*unitX,z=(p[1]+H*.5)*unitY,y=p[2]+lift/Math.max(.1,height*relief)+.1;
   // No facing point beyond the highest DEM value can occlude this object.
   while((y+=rise)<=max){
     x+=xe;z+=ze;
     if(x<0||z<0||x>=a.nx-1||z>=a.ny-1)return true;
     const i=x|0,j=z|0,ix=j*a.nx+i,fx=x-i,fz=z-j;
     const l=Z[ix],t=Z[ix+1],b=Z[ix+a.nx],e=Z[ix+a.nx+1];
     if((fx+fz<=1?l+fx*(t-l)+fz*(b-l):e+(1-fz)*(t-e)+(1-fx)*(b-e))>y)return false
   }
   return true
 }
 // Streets are sampled in terrain UV space. They never project through a ridge.
 const drape=(()=>{
  let base=null,detail=null,cache=null,lastPatch=0,bound=null,mask=null,gen=0;
  const lines=!!(fac.rail?.length||fac.runways?.length);
  const enabled=!!(num||footprints.length||lines),isWide=Math.max(W,H)>150000;
  const dpi=1024;
  function build(x0,y0,side,N,hd){
    const m=document.createElement('canvas');m.width=m.height=N;
    const g=m.getContext('2d',{alpha:lines,willReadFrequently:true});
    g.fillStyle='#000';g.fillRect(0,0,N,N);
    const unit=N/side;
    function near(t){return t.center[0]+t.r>=x0&&t.center[1]+t.r>=y0&&t.center[0]-t.r<=x0+side&&t.center[1]-t.r<=y0+side}
    function add(s){
     const vv=s.pts;g.moveTo((vv[0][0]-x0)*unit,(vv[0][1]-y0)*unit);
     for(let k=1;k<vv.length;k++)g.lineTo((vv[k][0]-x0)*unit,(vv[k][1]-y0)*unit)
    }
    let n=0;
    if(hd&&unit>.28&&N>512){
      g.fillStyle='#0000ff';g.beginPath();
      for(const bucket of cells.values())if(near(bucket))for(const item of bucket.outline){
        if(!near(item)||item.r*unit<1.2)continue;
        add(item);g.closePath();
        if(item.courts)for(const pts of item.courts){add({pts});g.closePath()}
        if(++n===20){g.fill();g.beginPath();n=0}
      }
      if(n)g.fill()
    }
    g.lineJoin='round';g.lineCap='round';
    let count=0;
    for(let t=0;t<3;t++){
      if(isWide&&t<2)continue;
      g.strokeStyle=t===2?'#ff0000':t===1?'#bb0000':'#00d800';
      g.lineWidth=hd?Math.max([.92,1.18,1.65][t],Math.min(14,[1.45,2.18,3.18][t]*unit)):[.96,1.4,2.42][t];
      n=0;g.beginPath();
      for(const bucket of cells.values())if(near(bucket))for(const r of bucket.road[t]){
        if(!near(r))continue;add(r);count++;
        if(++n===72){g.stroke();g.beginPath();n=0}
      }
      if(n)g.stroke()
    }
    // Keep rail tracks and documented runway axes in the same surface sample.
    // Alpha stores inverse transport coverage, so no extra tile or redraw pass is needed.
    if(lines){
      g.save();
      const xx=u=>((u-.5)*W-x0)*unit,yy=v=>((v-.5)*H-y0)*unit;
      const path=pts=>{
        g.beginPath();g.moveTo(xx(pts[0][0]),yy(pts[0][1]));
        for(let i=1;i<pts.length;i++)g.lineTo(xx(pts[i][0]),yy(pts[i][1]))
      };
      function stroke(w,k,dash){
        g.lineWidth=w;g.globalCompositeOperation='destination-out';g.strokeStyle='rgba(0,0,0,.87)';g.stroke();
        if(w>1.5){
          g.lineWidth=w*k;g.globalCompositeOperation='source-over';g.strokeStyle='rgba(0,0,0,.8)';
          g.setLineDash(dash);g.stroke();g.setLineDash([])
        }
      }
      for(const r of fac.rail||[]){
        if(r.length<2)continue;
        path(r);stroke(Math.max(1.7,unit*2.8),.50,[Math.max(3,unit*1.5),Math.max(3,unit*1.5)])
      }
      g.lineCap='butt';
      for(const q of fac.runways||[]){
        path([q.a,q.b]);stroke(Math.max(1.7,q.width*unit),.065,[Math.max(3,unit*26),Math.max(2,unit*17)])
      }
      g.restore()
    }
    if(mask){
      g.globalCompositeOperation='source-over';g.imageSmoothingEnabled=true;
      g.drawImage(mask,(-W*.5-x0)*unit,(-H*.5-y0)*unit,W*unit,H*unit)
    }
    const field={x0,y0,side,N,count,uv:[W/side,H/side,(-W*.5-x0)/side,(-H*.5-y0)/side],data:g.getImageData(0,0,N,N).data,gen:++gen};
    if(!gl)mips(field,m);
    m.width=m.height=1;
    return field
  }
  function mips(field,m){
      const {N}=field;
      field.mips=[{uv:field.uv,N,data:field.data}];
      if(!m){
       m=document.createElement('canvas');m.width=m.height=N;
       m.getContext('2d',{alpha:lines,willReadFrequently:true}).putImageData(new ImageData(field.data,N,N),0,0)
      }
      const tmp=document.createElement('canvas');tmp.width=tmp.height=N/2;
      const ctx=tmp.getContext('2d',{alpha:lines,willReadFrequently:true});
      ctx.globalCompositeOperation="copy";
      // Downsample in exact 2x stages. Skipping directly to 1/8 drops thin streets.
      for(let n=N/2;n>=64;n>>=1){
       ctx.drawImage(n===N/2?m:tmp,0,0,n*2,n*2,0,0,n,n);
       field.mips.push({uv:field.uv,N:n,data:ctx.getImageData(0,0,n,n).data})
      }
      tmp.width=tmp.height=m.width=m.height=1
  }
  function init(){
    if(!enabled||base)return;
    mask=waterClip;
    const side=Math.max(W,H);
    base=build(-side*.5,-side*.5,side,dpi,false)
  }
  function update(){
    if(!enabled||!base)return;
    const cam=a.camera(),f=cam.f;
    const width=Math.max(innerWidth,innerHeight*1.20),maxSide=Math.max(W,H);
    if(f*maxSide<dpi*.95||isWide){bound=base;return}
    let hit=a.hit(innerWidth*.5,innerHeight*.5);
    const p=hit?a.point(hit[0],hit[1]):localPivot;
    if(!p){bound=base;return}
    const want=Math.min(maxSide,Math.max(width*1.55/f,Math.min(W,H)*.015)),px=p[0],py=p[1];
    const drag=moving();
    const keep=t=>t&&(drag||t.N>512)&&Math.abs(t.x0+t.side*.5-px)<t.side*.23&&Math.abs(t.y0+t.side*.5-py)<t.side*.23&&t.side/want>.65&&t.side/want<1.75;
    if(keep(detail)){bound=detail;return}
    if(keep(cache)){const old=detail;detail=cache;cache=old;bound=detail;return}
    if(drag){
      const near=detail&&Math.abs(detail.x0+detail.side*.5-px)<detail.side*.39&&Math.abs(detail.y0+detail.side*.5-py)<detail.side*.39;
      bound=near?detail:base;
      // Use a small patch at street zoom so a whole-map stroke cannot balloon during a pan.
      const time=performance.now();
      if(f*bound.side>width*3.1&&f>.30&&time-lastPatch>115){
       lastPatch=time;
       const size=want*1.18;
       if(detail?.N>512)cache=detail;
       detail=bound=build(px-size*.5,py-size*.5,size,512,true)
      }
      return
    }
    const N=!gl&&Math.max(innerWidth,innerHeight)>760?896:1024,side=Math.min(maxSide*1.35,want);
    if(detail?.N>512)cache=detail;detail=build(px-side*.5,py-side*.5,side,N,true);bound=detail
  }
  function sampleCPU(q,px){
    if(!q)return null;
    if(!q.mips)mips(q);
    const m=a.camera(),d=q.side*m.f*px*Math.max(.18,m.se);
    return q.mips[clamp(Math.round(Math.log2(q.N/Math.max(1,d))),0,q.mips.length-1)]
  }
  function current(){
    if(!enabled||!base)return null;
    const f=a.camera()?.f||0,q=bound||base,c=(flags.roads?1:0),fade=clamp(4.6-f*base.side/Math.max(innerWidth,innerHeight*1.2),0,1);
    const intensity=q===base&&!isWide?c*fade:c;
    return {b:base,v:q,local:q!==base,transit:lines&&flags.transport?1:0,mode:[intensity*.94,intensity*clamp((f-.055)*9,0,.85),flags.houses&&f>.22?.23:0,q!==base?2-fade:0]}
  }
  return {init,update,current,sampleCPU,enabled,clearBuildings:()=>{detail=cache=null;bound=base}}
 })();

 function cancel(){
   ++ticket;if(raf||settle)metric.aborted++;
   clearTimeout(settle);cancelAnimationFrame(raf);raf=settle=0;post=null
 }
 function schedule(g,cam,todo,paint){
   const token=ticket,px=Math.min(g.canvas.width/innerWidth,1.5);
   const work=todo.slice().sort((a,b)=>a[3]-b[3]);
   const spinAngle=Math.atan2(cam.s,cam.c),pitchKey=Math.round(Math.asin(cam.se)*180/Math.PI);
   const limit=(navigator.deviceMemory&&navigator.deviceMemory<=4?3:7)*1024*1024;
   let k=0;
   function batch(){
     raf=0;if(token!==ticket)return;
     const t=performance.now(),maxMs=gl?1.45:1.1;
     let made=0;
     while(k<work.length&&made<12){
       const [y,x,h]=work[k++],size=h.w*cam.f;
       if(size<8)continue;
       const sy=h.sy/h.sx,sz=h.sz/h.sx;
       const id=h.fid+'/'+Math.round((h.heading+spinAngle)*180/Math.PI)+'/'+pitchKey+'/'+Math.round(size*px);
       let sprite=stampCache.get(id);
       if(!sprite){
         const extent=(h.w+h.z+.5)*cam.f;
         const side=Math.min(320,Math.max(24,Math.ceil(2*extent*px)+4));
         const canvas=document.createElement('canvas');canvas.width=canvas.height=side;
         const ctx=canvas.getContext('2d',{alpha:true});
         const factor=side/(2*extent);
         paint(ctx,h.id,cam,side/2,side/2,h.heading,h.sx*cam.f*factor,sy,sz);
         sprite={canvas,ratio:extent/size,used:side*side*4};
         stampCache.set(id,sprite);cacheSize+=sprite.used;
         while(stampCache.size>220||cacheSize>limit){
          const key=stampCache.keys().next().value,entry=stampCache.get(key);
          cacheSize-=entry.used;entry.canvas.width=entry.canvas.height=1;stampCache.delete(key)
         }
       }else{
         metric.reused++;stampCache.delete(id);stampCache.set(id,sprite)
       }
       const r=size*sprite.ratio;
       g.drawImage(sprite.canvas,x-r,y-r,r*2,r*2);made++;metric.painted++;
       if(performance.now()-t>maxMs)break
     }
     metric.maxSlice=Math.max(metric.maxSlice,performance.now()-t);
     metric.cacheKiB=Math.round(cacheSize/1024);metric.jobs=work.length-k;
     if(k<work.length){raf=requestAnimationFrame(batch)}else if(post){const finish=post;post=null;finish()}
   }
   metric.jobs=work.length;metric.painted=0;
   settle=setTimeout(()=>{settle=0;if(token===ticket)raf=requestAnimationFrame(batch)},65)
 }
 // Keep a reference to the already culled display list. Never scan raw footprints on clicks.
 let roofs;
 function roofAt(x,y){
  if(depthPass.active()){
    const front=depthPass.at(x,y);return front&&front[0]==='roof'?front:null
  }
  if(!roofs?.length)return;
  const {f,ce,se}=a.camera();
  let best=1,hit;
  for(let i=roofs.length-1;i>=0;i--){
   const [v,u,h]=roofs[i];
   if(h.shell){
     const q=h.shell;if(q.lid&&(hitBrush.isPointInPath(q.lid,x,y,'evenodd')||hitBrush.isPointInPath(q.walls,x,y)))return ['roof',x,y,0,h,h.geo];
     continue
   }
   if(h.w*f<7)continue;
   const r=Math.max(5,h.w*f*.53),z=h.z*f*ce*.5;
   if(Math.abs(x-u)>r)continue;
   const d=((x-u)/r)**2+((y-v+z)/(r*se+z))**2;
   if(d<best){hit=h;best=d}
  }
  return hit&&['roof',x,y,0,hit,hit.geo]
 }
 // Cast only on the illustration. Never shadow an orthophoto or a hidden layer.
 const shadeMap=new WeakMap(),sceneAPI=a;
 function lots(g,todo,xx,yy,f,fast){
   if(!D.sandbox?.studio||relief<.3||todo.length>650||!todo.length)return;
   const base=new Path2D(),shade=new Path2D();let n=0;
   function ring(path,list){
     for(let i=0;i<list.length;i++){
       let p=list[i],x=xx(p),y=yy(p);
       i?path.lineTo(x,y):path.moveTo(x,y)
     }
     path.closePath()
   }
   for(const entry of todo){
     const h=entry[2],s=h.shell;if(!s||h.radius*f<5||landmarks.skips(h))continue;
     if((n+=s.loops[0].length)>7800)break;
     let cast=shadeMap.get(h);
     if(!cast){
        cast=s.loops.map(loop=>loop.map(p=>{
          const u=clamp(.5+(p[0]+h.z*.53)/W,0,1),v=clamp(.5+(p[1]+h.z*.63)/H,0,1);
          return toGeo(u*ratio,v*ratio)
        }));
        shadeMap.set(h,cast)
     }
     for(const line of cast)ring(shade,line);
     if(!fast)for(const line of s.loops)ring(base,line)
   }
   g.save();g.lineJoin='round';
   if(!fast){
     let w=clamp(f*Math.min(W,H)*.006,1.6,24);
     g.lineWidth=w*2;g.strokeStyle='rgba(70,69,35,.12)';g.stroke(base);
     g.lineWidth=w*1.38;g.strokeStyle='rgba(238,210,168,.81)';g.stroke(base);
     g.lineWidth=w*.75;g.strokeStyle='rgba(77,66,45,.28)';g.stroke(base)
   }
   g.fillStyle='rgba(20,43,47,.27)';g.fill(shade);
   if(!fast){g.lineWidth=1.25;g.strokeStyle='rgba(40,56,36,.12)';g.stroke(shade)}
   g.restore()
 }
 function draw(g,cam,paint){
  roofs=null;
  cancel();metric.version=ticket;metric.jobs=metric.painted=0;
  totals.roads=totals.houses=totals.outlines=0;
  if(!num&&!footprints.length)return;
  const {s,c,se,ce,f,x0,y0}=cam;
  const xref=(.5+ox)*innerWidth-x0*f,yref=(.506+oy)*innerHeight+y0*f;
  const cs=c*f,sn=s*f,ex=height*relief*ce*f,win=innerWidth,hgt=innerHeight;
  const xx=p=>p[0]*cs-p[1]*sn+xref,yy=p=>yref+(p[0]*sn+p[1]*cs)*se-(p[2]-center)*ex;
  const visible=line=>{
    const x=xx(line.center),y=yy(line.center),r=line.r*f+6;
    return x>=-r&&x<=win+r&&y>=-r-ex*line.dz&&y<=hgt+r+ex*line.dz
  };
  const nearby=[];
  for(const bucket of cells.values())if(visible(bucket))nearby.push(bucket);
  metric.cells=nearby.length;
  g.save();const lite=moving(),quiet=!lite;
  totals.roads=flags.roads?drape.current()?.v.count||0:0;
  totals.outlines=flags.houses&&f>.22?nearby.reduce((n,b)=>n+b.outline.length,0):0;
  if(flags.houses&&houses.length&&relief>.25){
   const todo=[],facade=f>=(lite?.9:.65),cap=surfaceCount?1600:lite?260:680;
   const cell=facade?0:Math.max(16,Math.max(lite?25:16,Math.sqrt(win*hgt/(lite?920:2250)))/f);
   const occupied=new Set();
   for(const tile of nearby)for(const h of tile.roof){
    const x=xx(h.geo),y=yy(h.geo),r=Math.max(13,f*((h.radius||h.w)+h.z));
    if(x< -r||x>win+r||y< -r||y>hgt+r)continue;
     if(cell&&(!h.shell||surfaceCount>1600)){
       const key=Math.floor(h.geo[0]/cell)*1e6+Math.floor(h.geo[1]/cell);
      if(occupied.has(key))continue;
      occupied.add(key)
    }
    todo.push([y,x,h,(x-win*.5)**2+(y-hgt*.5)**2])
   }
   const detail=facade&&quiet;
   if(todo.length>cap){
    // Stable sample across viewport changes. An entering building cannot shift the whole selection.
    todo.sort((l,r)=>Math.imul(l[2].fid,2654435761)-Math.imul(r[2].fid,2654435761));
    todo.length=cap
   }
   const locked=unitView?.house;
   if(locked&&!todo.some(t=>t[2]===locked)){
     const p=locked.geo;todo[Math.min(cap-1,todo.length)]=[yy(p),xx(p),locked,0]
   }
   roofs=todo;
   let visibleCount=0;
   for(const item of todo)if(visibleAt(item[2].geo,.3*item[2].z))todo[visibleCount++]=item;
   todo.length=visibleCount;
   lots(g,todo,xx,yy,f,lite);
   todo.sort((l,r)=>l[0]-r[0]);
   for(const [y,x,h]of todo){
     if(h.shell){
       if(depthPass.active()){
          if(landmarks.skips(h))continue;
          const sh=h.shell,col=swatches[sh.k]||swatches[0];
          if(h.facility&&f*h.radius>6){
            const t=h.facility;
            depthPass.unit(sceneAPI,t.mesh,t.settings,t.loc,['roof',x,y,0,h,h.geo])
          }else depthPass.house(h,sh.k===1?sand:stone,col[h.fid%col.length],detail)
       }else drawBody(g,h,cs,sn,se,ce*f*relief,xref,yref,center,detail,false,ex);
       totals.houses++;continue
     }
     if(depthPass.active()){
       if(detail&&h.w*f>8){
        depthPass.prop(a,h.id,h.geo,h.heading,['roof',x,y,0,h,h.geo],paint.texture(h.id),h.sx,h.sy,h.sz)
       }else{
        const co=Math.cos(h.heading)*h.w/2,si=Math.sin(h.heading)*h.w/2,bx=si*h.d/h.w,by=co*h.d/h.w;
        const [X,Z,Y]=h.geo,loops=[[[X-co+bx,Z-si-by,Y],[X+co+bx,Z+si-by,Y],[X+co-bx,Z+si+by,Y],[X-co-bx,Z-si+by,Y]]];
        depthPass.house({...h,host:h,shell:{k:0,top:Y,loops}},stone,h.id.startsWith('rural')?'#ab765b':'#9cabb9',false)
       }
       totals.houses++;continue
     }
     const width=Math.max(5,h.w*f),depth=width*h.d/h.w;
     if(locked===h&&!detail){
       paint(g,h.id,cam,x,y,h.heading,h.sx*f,h.sy/h.sx,h.sz/h.sx);totals.houses++;continue
     }
     if(width<8){
       const r=Math.max(4,width),z=Math.min(3,r*.5);
       g.fillStyle='#fff7eb';g.fillRect(x-r*.48,y-z,r*.96,z+1);
       g.fillStyle=h.id.startsWith('rural')?(h.fid%3?'#b2593e':'#6c7784'):'#9dabb7';
       g.fillRect(x-r*.5,y-z-1,r,Math.max(2,r*.48));totals.houses++;continue
     }
     const ang=h.heading+Math.atan2(s,c),a=Math.cos(ang)*width/2,b=Math.sin(ang)*width/2,d=Math.sin(ang)*depth/2,e=Math.cos(ang)*depth/2;
     const z=Math.max(1.6,h.z*f*ce*.80);
     const corners=[[x-a+d,y-(b+e)*se],[x+a+d,y+(b-e)*se],[x+a-d,y+(b+e)*se],[x-a-d,y+(-b+e)*se]];
     g.fillStyle='#14233929';g.beginPath();g.ellipse(x,y+1,width*.57,depth*.36,0,0,2*Math.PI);g.fill();
     for(let k=0;k<4;k++){
       const l=corners[k],r=corners[(k+1)%4];if(r[0]>l[0])continue;
       g.fillStyle=k%2?'#b6c2cf':'#fff6e8';g.beginPath();g.moveTo(...l);g.lineTo(...r);g.lineTo(r[0],r[1]-z);g.lineTo(l[0],l[1]-z);g.closePath();g.fill()
     }
     g.fillStyle=h.id.startsWith('rural')?(h.fid%3?'#b2593e':'#6c7784'):'#9cabb9';
     g.beginPath();for(const p of corners)g.lineTo(p[0],p[1]-z);g.closePath();g.fill();
     totals.houses++
   }
   if(!depthPass.active()&&!surfaceCount&&detail&&todo.length)schedule(g,cam,todo,paint)
  }
  g.restore()
 }
 function clearAt(p,size){
  if(!houses.length&&!footprints.length)return true;
  const span=clamp(Math.min(W,H)/60,96,225),u=Math.floor(p[0]/span),v=Math.floor(p[1]/span);
  const margin=Math.max(12,size*.71+3),n=Math.ceil((margin+70)/span);
  const cx=Math.floor(p[0]/L),cy=Math.floor(p[1]/L),side=Math.min(5,1+Math.ceil(margin/L));
  for(let i=cx-side;i<=cx+side;i++)for(let j=cy-side;j<=cy+side;j++){
   const tile=cells.get(i+','+j);
   if(tile?.outline.some(o=>Math.hypot(o.center[0]-p[0],o.center[1]-p[1])<o.r+Math.max(3,size*.55)))return false
  }
  const close=h=>Math.hypot(h.geo[0]-p[0],h.geo[1]-p[1])<margin+Math.hypot(h.w,h.d)*.5;
  if(n>5)return !houses.some(close);
  for(let i=u-n;i<=u+n;i++)for(let j=v-n;j<=v+n;j++)if(boxes.get(i+','+j)?.some(close))return false;
  return true
 }
  // May be called from the local bridge only. Decode, check and construct in temporary
 // containers first. Do not touch existing placements, camera, transport, routes or labels.
// @include city/replace
 return {bodies:()=>houses,sharedOrigins:()=>bd?.sharedOrigins||[],replaceBodies,deckData:num&&!initIssue?bd.decks:null,roadData:num&&!initIssue?bd.roads:null,draw,show,flags,totals,clearAt,focusOn,locateUser,sync,drape,metric,cancel,visibleAt,roofAt,previewBody,snapshot:()=>flags,has:!!bd,counts:{roads:num,features:featureCount||houses.length,courtyards:bd?.masses?.reduce((n,m)=>n+m[4].length,0)||0,buildings:houses.length,outlines:footprints.length,airports:airports.length,stations:stations.length,runways:fac.runways?.length||0,rail:fac.rail?.length||0}}
}
