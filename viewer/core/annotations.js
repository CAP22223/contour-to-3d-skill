const annotations=(()=>{
 const [colors,meshes]=[["283953","FF4E38","BF2F23","2273F0","F7FCFF","FFB11E","00B893","D47812"],[[[[1,-1,0],[0,-2,0],[-1,-1,0],[-2,0,0],[-1,1,0],[0,2,0],[1,1,0],[2,0,0],[1,1,72],[2,0,72],[0,2,72],[-1,1,72],[-2,0,72],[-1,-1,72],[0,-2,72],[1,-1,72],[2,-2,38],[21,3,35],[21,3,64],[2,-2,67],[2,2,67],[21,7,64],[21,7,35],[2,2,38],[40,-2,39],[40,-2,68],[40,2,68],[40,2,39]],[[0,1,2,3,4,5,6,7,0],[7,6,8,9,0],[6,5,10,8,0],[5,4,11,10,0],[4,3,12,11,0],[3,2,13,12,0],[2,1,14,13,0],[1,0,15,14,0],[0,7,9,15,0],[9,8,10,11,12,13,14,15,0],[16,17,18,19,1],[20,21,22,23,1],[23,22,17,16,2],[21,20,19,18,2],[20,23,16,19,2],[17,24,25,18,2],[21,26,27,22,2],[22,27,24,17,2],[27,26,25,24,2],[26,21,18,25,2]]],[[[24,-5,44],[22,-5,53],[10,-5,48],[11,-5,44],[17,-5,61],[8,-5,52],[9,-5,66],[4,-5,54],[0,-5,68],[0,-5,55],[-9,-5,66],[-4,-5,54],[-17,-5,61],[-8,-5,52],[-22,-5,53],[-10,-5,48],[-24,-5,44],[-11,-5,44],[-22,-5,35],[-10,-5,40],[-17,-5,27],[-8,-5,36],[-10,-5,17],[-4,-5,34],[0,-5,0],[0,-5,33],[10,-5,17],[4,-5,34],[17,-5,27],[8,-5,36],[22,-5,35],[10,-5,40],[11,5,44],[10,5,48],[22,5,53],[24,5,44],[8,5,52],[17,5,61],[4,5,54],[9,5,66],[0,5,55],[0,5,68],[-4,5,54],[-9,5,66],[-8,5,52],[-17,5,61],[-10,5,48],[-22,5,53],[-11,5,44],[-24,5,44],[-10,5,40],[-22,5,35],[-8,5,36],[-17,5,27],[-4,5,34],[-10,5,17],[0,5,33],[0,5,0],[4,5,34],[10,5,17],[8,5,36],[17,5,27],[10,5,40],[22,5,35]],[[0,1,2,3,3],[1,4,5,2,3],[4,6,7,5,3],[6,8,9,7,3],[8,10,11,9,3],[10,12,13,11,3],[12,14,15,13,3],[14,16,17,15,3],[16,18,19,17,3],[18,20,21,19,3],[20,22,23,21,3],[22,24,25,23,3],[24,26,27,25,3],[26,28,29,27,3],[28,30,31,29,3],[30,0,3,31,3],[3,2,5,7,9,11,13,15,17,19,21,23,25,27,29,31,4],[32,33,34,35,3],[33,36,37,34,3],[36,38,39,37,3],[38,40,41,39,3],[40,42,43,41,3],[42,44,45,43,3],[44,46,47,45,3],[46,48,49,47,3],[48,50,51,49,3],[50,52,53,51,3],[52,54,55,53,3],[54,56,57,55,3],[56,58,59,57,3],[58,60,61,59,3],[60,62,63,61,3],[62,32,35,63,3],[62,60,58,56,54,52,50,48,46,44,42,40,38,36,33,32,4],[35,34,1,0,3],[34,37,4,1,3],[37,39,6,4,3],[39,41,8,6,3],[41,43,10,8,3],[43,45,12,10,3],[45,47,14,12,3],[47,49,16,14,3],[49,51,18,16,3],[51,53,20,18,3],[53,55,22,20,3],[55,57,24,22,3],[57,59,26,24,3],[59,61,28,26,3],[61,63,30,28,3],[63,35,0,30,3]]],[[[1,-1,0],[0,-2,0],[-1,-1,0],[-2,0,0],[-1,1,0],[0,2,0],[1,1,0],[2,0,0],[1,1,34],[2,0,34],[0,2,34],[-1,1,34],[-2,0,34],[-1,-1,34],[0,-2,34],[1,-1,34],[0,0,74],[-8,0,57],[0,-8,46],[0,8,46],[-27,0,55],[-13,0,42],[-16,0,23],[0,0,32],[16,0,23],[13,0,42],[27,0,55],[8,0,57]],[[0,1,2,3,4,5,6,7,0],[7,6,8,9,0],[6,5,10,8,0],[5,4,11,10,0],[4,3,12,11,0],[3,2,13,12,0],[2,1,14,13,0],[1,0,15,14,0],[0,7,9,15,0],[9,8,10,11,12,13,14,15,0],[16,17,18,5],[17,16,19,7],[17,20,18,5],[20,17,19,7],[20,21,18,5],[21,20,19,7],[21,22,18,5],[22,21,19,7],[22,23,18,5],[23,22,19,7],[23,24,18,5],[24,23,19,7],[24,25,18,5],[25,24,19,7],[25,26,18,5],[26,25,19,7],[26,27,18,5],[27,26,19,7],[27,16,18,5],[16,27,19,7]]],[[[1,-1,0],[0,-2,0],[-1,-1,0],[-2,0,0],[-1,1,0],[0,2,0],[1,1,0],[2,0,0],[1,1,24],[2,0,24],[0,2,24],[-1,1,24],[-2,0,24],[-1,-1,24],[0,-2,24],[1,-1,24],[25,-4,45],[23,-4,55],[13,-4,50],[14,-4,45],[18,-4,63],[10,-4,55],[10,-4,68],[5,-4,58],[0,-4,70],[0,-4,59],[-10,-4,68],[-5,-4,58],[-18,-4,63],[-10,-4,55],[-23,-4,55],[-13,-4,50],[-25,-4,45],[-14,-4,45],[-23,-4,35],[-13,-4,40],[-18,-4,27],[-10,-4,35],[-10,-4,22],[-5,-4,32],[0,-4,20],[0,-4,31],[10,-4,22],[5,-4,32],[18,-4,27],[10,-4,35],[23,-4,35],[13,-4,40],[14,4,45],[13,4,50],[23,4,55],[25,4,45],[10,4,55],[18,4,63],[5,4,58],[10,4,68],[0,4,59],[0,4,70],[-5,4,58],[-10,4,68],[-10,4,55],[-18,4,63],[-13,4,50],[-23,4,55],[-14,4,45],[-25,4,45],[-13,4,40],[-23,4,35],[-10,4,35],[-18,4,27],[-5,4,32],[-10,4,22],[0,4,31],[0,4,20],[5,4,32],[10,4,22],[10,4,35],[18,4,27],[13,4,40],[23,4,35]],[[0,1,2,3,4,5,6,7,0],[7,6,8,9,0],[6,5,10,8,0],[5,4,11,10,0],[4,3,12,11,0],[3,2,13,12,0],[2,1,14,13,0],[1,0,15,14,0],[0,7,9,15,0],[9,8,10,11,12,13,14,15,0],[16,17,18,19,6],[17,20,21,18,6],[20,22,23,21,6],[22,24,25,23,6],[24,26,27,25,6],[26,28,29,27,6],[28,30,31,29,6],[30,32,33,31,6],[32,34,35,33,6],[34,36,37,35,6],[36,38,39,37,6],[38,40,41,39,6],[40,42,43,41,6],[42,44,45,43,6],[44,46,47,45,6],[46,16,19,47,6],[48,49,50,51,6],[49,52,53,50,6],[52,54,55,53,6],[54,56,57,55,6],[56,58,59,57,6],[58,60,61,59,6],[60,62,63,61,6],[62,64,65,63,6],[64,66,67,65,6],[66,68,69,67,6],[68,70,71,69,6],[70,72,73,71,6],[72,74,75,73,6],[74,76,77,75,6],[76,78,79,77,6],[78,48,51,79,6],[51,50,17,16,6],[50,53,20,17,6],[53,55,22,20,6],[55,57,24,22,6],[57,59,26,24,6],[59,61,28,26,6],[61,63,30,28,6],[63,65,32,30,6],[65,67,34,32,6],[67,69,36,34,6],[69,71,38,36,6],[71,73,40,38,6],[73,75,42,40,6],[75,77,44,42,6],[77,79,46,44,6],[79,51,16,46,6],[19,18,49,48,0],[18,21,52,49,0],[21,23,54,52,0],[23,25,56,54,0],[25,27,58,56,0],[27,29,60,58,0],[29,31,62,60,0],[31,33,64,62,0],[33,35,66,64,0],[35,37,68,66,0],[37,39,70,68,0],[39,41,72,70,0],[41,43,74,72,0],[43,45,76,74,0],[45,47,78,76,0],[47,19,48,78,0]]]]];
 function renderIcon([verts,faces],theta,canvas){
   const co=Math.cos(theta),si=Math.sin(theta);
   if(canvas.width!==196){canvas.width=196;canvas.height=168}else canvas.getContext('2d').clearRect(0,0,196,168);
   const g=canvas.getContext('2d'),p=verts.map(([x,y,z])=>[98+2*(x*co-y*si),166-2*(z*.98+.20*(x*si+y*co)),x*si+y*co-z*.2]);
   const polys=faces.map(face=>{
     const vs=face.slice(0,-1).map(i=>p[i]);
     const [a,b,c]=vs;
     let l=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1]);
     const k=Math.min(1.06,.78+.28*Math.min(1,Math.abs(l)/130));
     const tint=colors[face.at(-1)].match(/../g).map(h=>Math.min(255,Math.round(k*parseInt(h,16))));
     return [vs.reduce((s,v)=>s+v[2],0)/vs.length,vs,'rgb('+tint.join(',')+')'];
   }).sort((a,b)=>b[0]-a[0]);
   for(const [,vertices,color] of polys){g.fillStyle=color;g.strokeStyle=color;g.lineJoin='round';g.lineWidth=1.35;g.beginPath();vertices.forEach(([x,y])=>g.lineTo(x,y));g.closePath();g.fill();g.stroke()}
   return canvas
 }
 const icons=meshes.map(m=>renderIcon(m,.35,document.createElement('canvas')).toDataURL());
 const reduced=matchMedia('(prefers-reduced-motion: reduce)');
 let spinTimer=0;
 function spin(){
   clearTimeout(spinTimer);
   if(!items.some(m=>!m.hidden)||!show||document.hidden)return;
   const moving=motion&&!reduced.matches,theta=moving?performance.now()*.000235+.35:.35, cache=[];
   for(const [i,b] of nodes.entries()){
    let el=b.lastElementChild;if(!el)continue;
    if(items[i].hidden)continue;const t=items[i].t;
    if(!cache[t])cache[t]=renderIcon(meshes[t],theta,el);
    else{if(el.width!==196){el.width=196;el.height=168}const q=el.getContext('2d');q.clearRect(0,0,196,168);q.drawImage(cache[t],0,0)}
   }
   if(moving)spinTimer=setTimeout(spin,45)
 }
 document.addEventListener('visibilitychange',spin);reduced.addEventListener('change',spin);

 const persisted=JSON.parse($('savedMarks').textContent),imports=persisted.imports||[];
 let ruler=null,travel=null,props=null,ink=null,assets=null,scene=null,motion=persisted.motionEnabled!==false;
 let items=persisted.items||[],route=!!persisted.route,selected=-1,t=0,pick=false,show=true,cam,orig=null,undo=[],nodes=[],samples=[],length=0,dirty=false;
 const box=$('markbox'),layer=$('user-layer'),labels=['小旗','图钉','星标','圆环'],say=s=>txt('mkHelp',s);
 function record(){return JSON.stringify({items,route})}
 let trackUpdate=()=>{},didSave=()=>{};
 function changed(){trackUpdate();undo.push(record());if(undo.length>40)undo.shift();dirty=true}
 function choose(i){
  t=i;Array.from($('mkTypes').children).forEach((b,k)=>b.classList.toggle('on',k===t))
 }
 labels.forEach((n,i)=>{const b=document.createElement('button'),im=new Image();im.src=icons[i];im.alt='';b.append(im,document.createTextNode(n));b.onclick=()=>choose(i);$('mkTypes').appendChild(b)});
 function picking(on){
   pick=on;stage.classList.toggle('picking',on);layer.classList.toggle('picking',on);
   $('mkAdd').classList.toggle('on',on);txt('mkAdd',on?(selected<0?'暂停':'取消'):selected<0?'继续':'移动')
 }
 function select(i){
   selected=i;picking(false);$('mkText').value=i<0?'':items[i].name;
   if(i>=0)choose(items[i].t);else choose(t);
   const frozen=!!items[i]?.locked;
   $('mkAdd').disabled=$('mkText').disabled=frozen;
   for(const b of $('mkTypes').children)b.disabled=frozen;
   $('mkDelete').disabled=$('mkRename').disabled=i<0||frozen;
   txt('mkTitle',i<0?'连续标记 · '+(items.length+1):'编辑标记 '+(i+1));
   say(frozen?'标记已锁定。请在对象管理中解锁。':i<0?'直接点击地图，自动按顺序编号。暂停后可编辑已有标记。':'可更名、换图标或移动到新的位置。')
 }
 function dataPoint(x,z){
   const i=clamp(Math.floor(x),0,nx-2),j=clamp(Math.floor(z),0,ny-2);
   let a=x-i,b=z-j,k=j*nx+i;
   const elev=a+b<=1?Z[k]+a*(Z[k+1]-Z[k])+b*(Z[k+nx]-Z[k]):Z[k+nx+1]+(1-b)*(Z[k+1]-Z[k+nx+1])+(1-a)*(Z[k+nx]-Z[k+nx+1]);
   return [(x/(nx-1)-.5)*D.size[0],(z/(ny-1)-.5)*D.size[1],elev]
 }
 function hit(px,py){
   if(!cam)return null;
   const {c,s,se,ce,f,x0,y0}=cam;
   const u=(px-(.5+ox)*innerWidth)/f+x0, v=((.506+oy)*innerHeight-py)/f+y0;
   // A view ray runs from the highest possible terrain height to the lowest.
   function xy(h){
    const d=((h-center)*height*relief*ce-v)/se;
    return [((u*c+d*s)/D.size[0]+.5)*(nx-1),((-u*s+d*c)/D.size[1]+.5)*(ny-1)]
   }
   const a=xy(max+1),b=xy(min-1);
   let first=0,last=1;
   for(let k=0;k<2;k++){
     const d=b[k]-a[k],hi=(k?ny:nx)-1;
     if(Math.abs(d)<1e-10){if(a[k]<0||a[k]>hi)return null;continue}
     const l=-a[k]/d,r=(hi-a[k])/d;
     first=Math.max(first,Math.min(l,r));last=Math.min(last,Math.max(l,r))
   }
   if(last<first)return null;
   // Split at every grid, anti-diagonal and row crossing so every interval is planar.
   let cuts=[first,last];
   for(const [z0,z1] of [[a[0],b[0]],[a[1],b[1]],[a[0]+a[1],b[0]+b[1]]]){
     const d=z1-z0;if(Math.abs(d)<1e-10)continue;
     const lo=z0+d*first,hi=z0+d*last;
     for(let k=Math.ceil(Math.min(lo,hi));k<Math.max(lo,hi);k++)cuts.push((k-z0)/d)
   }
   cuts.sort((u,v)=>u-v);
   let prev=null;
   for(const q of cuts){
    let x=a[0]+q*(b[0]-a[0]),z=a[1]+q*(b[1]-a[1]),dh=max+1-q*(max-min+2)-dataPoint(x,z)[2];
    if(!prev&&dh<-.000001)return null;
    if(Math.abs(dh)<1e-7)return [x,z];
    if(prev&&prev[2]>0&&dh<0){
     const u=prev[2]/(prev[2]-dh);return [prev[0]+u*(x-prev[0]),prev[1]+u*(z-prev[1])]
    }
    prev=[x,z,dh]
   }
   return null
 }
 function draw(params){
   cam=params;scene?.drape.update();props?.draw();travel?.redraw();ink?.draw();ruler?.draw();if(!show||!items.length)return;
   const {c,s,se,ce,f,x0,y0}=cam;
   const proj=([x,z,h])=>[(x*c-z*s-x0)*f+(.5+ox)*innerWidth,(.506+oy)*innerHeight-((h-center)*height*relief*ce-(x*s+z*c)*se-y0)*f];
   for(let i=0;i<nodes.length;i++){
    if(items[i].hidden)continue;
    const [x,y]=proj(dataPoint(items[i].x,items[i].z));
    nodes[i].style.left=x+'px';nodes[i].style.top=y+'px'
   }
   if(route&&samples.length){
    const d=samples.map((p,i)=>{if(!p)return '';let [x,y]=proj(p);return (samples[i-1]?'L':'M')+x.toFixed(1)+' '+y.toFixed(1)}).join('');
    for(const path of $('course').children)path.setAttribute('d',d)
   }
 }
 function refreshMarks(animated=-1){
  layer.replaceChildren();nodes=[];samples=[];length=0;
  for(const p of $('course').children)p.removeAttribute('d');
  let fresh=null;
  items.forEach((m,i)=>{
    const b=document.createElement('button'),im=document.createElement('canvas'),n=document.createElement('span');
    im.setAttribute('aria-label',labels[m.t]);b.className='poi';b.hidden=!!m.hidden;n.textContent=String(i+1).padStart(2,'0')+'  '+(m.name||labels[m.t]);
    b.append(n,im);b.onclick=()=>{if(document.body.classList.contains('clean'))return;$('mvMark').click();stop();box.hidden=false;select(i)};layer.appendChild(b);nodes.push(b);
    if(i===animated)fresh={b,n,im};
    if(i&&(m.split||m.hidden||items[i-1].hidden)){if(samples.length&&samples.at(-1))samples.push(null)}
    else if(route&&i){
     const a=items[i-1],dx=m.x-a.x,dz=m.z-a.z;
     length+=Math.hypot(dx*D.size[0]/(nx-1),dz*D.size[1]/(ny-1));
     const steps=Math.min(48,Math.max(1,Math.ceil(Math.hypot(dx,dz))));
     for(let k=samples.at(-1)?1:0;k<=steps;k++)samples.push(dataPoint(a.x+dx*k/steps,a.z+dz*k/steps))
    }
  });
  $('mkRoute').classList.toggle('on',route);$('mkUndo').disabled=!undo.length;
  txt('mkLength',items.length+' 个标记'+(route&&items.length>1?'　·　'+(length>1000?(length/1000).toFixed(2)+' km':length.toFixed(1)+' m'):''));
  if(cam)draw(cam);
  spin();if(fresh&&fresh.im.animate&&!matchMedia('(prefers-reduced-motion: reduce)').matches){
    fresh.im.style.transformOrigin='50% 100%';
    fresh.im.animate([{opacity:0,transform:'translateY(-16px) scale(.66)',offset:0},{opacity:1,transform:'translateY(0) scale(1.035,.91)',offset:.46},{opacity:1,transform:'translateY(-3px) scale(.985,1.035)',offset:.71},{opacity:1,transform:'none',offset:1}],{duration:395,easing:'cubic-bezier(.22,.65,.32,1)'});
    fresh.n.animate([{opacity:0,transform:'translateY(4px)'},{opacity:1,transform:'none'}],{delay:110,duration:210,easing:'ease-out',fill:'backwards'})
  }
 }
 function moreMarks(){select(-1);if(!show)$('mkShow').click();picking(true)}
 $('editMarks').onclick=()=>{stop();box.hidden=!box.hidden;if(!box.hidden)moreMarks();else picking(false)};
 $('mkClose').onclick=()=>{box.hidden=true;select(-1)};
 $('mkNext').onclick=moreMarks;
 $('mkAdd').onclick=()=>{
  stop();if(!show)$('mkShow').click();picking(!pick);
  say(pick?'点击地图连续添加，暂停后可以编辑。':'已退出选点。')
 };
 function markName(){return $('mkText').value.trim().slice(0,36)}
 $('mkRename').onclick=()=>{if(selected<0||items[selected].locked)return;changed();Object.assign(items[selected],{name:markName(),t});refreshMarks();say('已更新，请另存网页。')};
 $('mkDelete').onclick=()=>{if(selected<0||items[selected].locked)return;changed();if(items[selected].split&&items[selected+1])items[selected+1].split=true;items.splice(selected,1);select(-1);refreshMarks()};
 $('mkUndo').onclick=()=>{if(!undo.length)return;const again=pick&&selected<0,old=JSON.parse(undo.pop());items=old.items;route=old.route;if(again)moreMarks();else select(-1);refreshMarks();dirty=true;trackUpdate()};
 $('mkRoute').onclick=()=>{changed();route=!route;refreshMarks();say(route?'按添加顺序连线，作为展示路线。':'已隐藏连线。')};
 $('mkShow').onclick=()=>{show=!show;layer.hidden=!show;$('course').style.display=show?'':'none';txt('mkShow',show?'隐藏标记':'显示标记');spin();if(show&&cam)draw(cam)};
 $('mkSave').onclick=()=>{
   const a=document.createElement('a');
   const content=[editorHead,$('ct3Evidence').outerHTML,'<script type="application/json" id="savedMarks">',JSON.stringify({items,route,format:1,frame:mapEvidence?.frame,imports,grid:[nx,ny],motion:travel.snapshot(),motionEnabled:motion,props:props.snapshot(),layers:scene.snapshot(),ink:ink.snapshot(),areaBox:assets.areaBox(),areaDone:true,areaExtras:survey.extra,custom:assets.snapshot()}).replace(/</g,'\\u003c'),'<\/script><script id="terrainCode">',$('terrainCode').textContent,'<\/script></body></html>'];
   const url=URL.createObjectURL(new Blob(content,{type:'text/html;charset=utf-8'}));
   a.href=url;a.download=(String(D.title||'3D').replace(/[\\/:*?"<>|]/g,'_')).slice(0,72)+'-标记.html';a.click();
   setTimeout(()=>URL.revokeObjectURL(url),30000);dirty=false;didSave();say('已请求下载。请保留下载的新 HTML 文件。')
 };
 stage.addEventListener('pointerdown',e=>{orig=pick&&e.button===0&&e.isPrimary?[e.clientX,e.clientY,e.pointerId]:null},true);
 stage.addEventListener('pointerup',e=>{
   if(!pick||transition||!orig||e.pointerId!==orig[2]||Math.hypot(e.clientX-orig[0],e.clientY-orig[1])>4)return;
   orig=null;const pos=hit(e.clientX,e.clientY);if(!pos){say('请点在地图表面，不能放在画布空白处。');return}
   if(selected<0&&items.length>=300){say('当前预览上限为 300 处标记。');return}
   changed();
   const i=selected<0?items.length:selected;
   const adding=selected<0;items[i]={...items[i],x:pos[0],z:pos[1],t,name:markName()};if(adding)moreMarks();else select(i);refreshMarks(i);say(adding?'已添加第 '+(i+1)+' 个。单击下一处，或暂停后编辑。':'已移动标记。')
 },true);
 window.addEventListener('keydown',e=>{
   if(e.key==='Escape'&&!box.hidden){if(pick)picking(false);else box.hidden=true}
   if(e.target.closest?.('#markbox input')&&e.key!=='Escape')e.stopImmediatePropagation()
 },true);
 window.addEventListener('beforeunload',e=>{if(dirty){e.preventDefault();e.returnValue=''}});
 function projection(p){
 const {c,s,ce,se,f,x0,y0}=cam;
 return [(p[0]*c-p[1]*s-x0)*f+(.5+ox)*innerWidth,(.506+oy)*innerHeight-((p[2]-center)*height*relief*ce-(p[0]*s+p[1]*c)*se-y0)*f]
}
const savedGrid=persisted.grid||[nx,ny];
if(savedGrid[0]!==nx||savedGrid[1]!==ny){
 const sx=(nx-1)/(savedGrid[0]-1),sy=(ny-1)/(savedGrid[1]-1);
 for(const m of items){m.x*=sx;m.z*=sy}
 for(const t of (persisted.motion?.trips||[]))for(const leg of t.legs)for(const p of leg){p[0]*=sx;p[1]*=sy}
 for(const m of persisted.props||[]){m.x*=sx;m.z*=sy}
}
function activate(){
 const d=()=>{dirty=true;trackUpdate()};
 const api={nx,ny,point:dataPoint,proj:projection,hit,stage,ready:()=>!!cam,camera:()=>cam,stop,save:()=>$('mkSave').click(),dirty:d,store:persisted.motion,mask:mapEvidence,marks:()=>items.filter(m=>!m.hidden),redraw:()=>props?.draw(),close:()=>closePanels()};
 ink=setupInk(api,persisted.ink);
 survey.reload(persisted.areaExtras);
assets=setupAssets(api,persisted.custom);
 scene=setupScene(api,persisted.layers);api.assets=assets;api.scene=scene;panelFold();
 travel=setupTrips(api);api.travel=travel;
 props=setupProps(api,persisted.props||[]);api.props=props;
 api.region=setupRegion(api,persisted.areaBox);
 const manager=createObjects();
 const closePanels=()=>{ruler?.close();
   manager.close();
   $('desk').hidden=true;$('trMenu').setAttribute('aria-expanded','false');
   box.hidden=true;picking(false);travel.show(false);props.show(false);ink.show(false);assets.show(false);scene.show(false)
 };
 ruler=api.ruler=setupRuler(api,closePanels);
 function clean(on){document.activeElement?.blur();closePanels();document.body.classList.toggle('clean',on)}
 $('trClean').onclick=()=>clean(true);
 $('trMenu').onclick=()=>{const open=$('desk').hidden;closePanels();if(open){$('desk').hidden=false;$('trMenu').setAttribute('aria-expanded','true')}};
 const compass=$('compass');
 const north=()=>{if(transition||ink.active())return;stop();Y=0;refresh()};
 compass.onclick=north;compass.onkeydown=e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();e.stopPropagation();north()}};
 document.addEventListener('pointerdown',e=>{if(!$('desk').hidden&&!e.target.closest('#desk,#trMenu'))closePanels()},true);
 $('mvMark').onclick=()=>{closePanels();$('editMarks').click()};
 $('mvTravel').onclick=()=>{closePanels();travel.show(true)};
 $('mvFleet').onclick=()=>{closePanels();travel.show(true,'fleet')};
 $('mvAsset').onclick=()=>{closePanels();assets.show(true)};
 $('openScene').onclick=$('mvScene').onclick=()=>{let open=$('scenePanel').hidden;closePanels();if(open)scene.show(true)};
 $('drawInk').onclick=()=>{let to=!ink.active();closePanels();if(to)ink.show(true);refresh()};
 $('mvProp').onclick=()=>{closePanels();stop();props.show(true)};
 $('mvSave').onclick=()=>{closePanels();$('mkSave').click()};
 setupClassroom(api);
 $('mvObjects').onclick=()=>{closePanels();stop();travel.stop();manager.open()};
 function createObjects(){
 const panel=$('objectBox'),list=$('obList'),query=$('obQuery'),kind=$('obKind'),input=$('obName'),member=$('obMember'),work=$('obWork'),review=$('obReview');
 let rows=[],chosen=null,page=0,pending=null,request=0,first=0,per=30;
 function note(msg='',bad=false){txt('obTip',msg);$('obTip').dataset.error=+bad}
 function close(){
  if(panel.hidden)return;
  panel.hidden=true;request++;pending=chosen=null;rows=[];list.replaceChildren();member.replaceChildren();$('obFile').value=''
 }
 function collect(){
  const rows=[];
  const add=(type,arr,defaultName,more=()=>'',key='label')=>arr.forEach((q,i)=>{
   if(type==='路线'&&!q.legs.length&&!q.pending&&!q.hidden&&!q.locked&&q.name==='路线 1'&&arr.length===1)return;
   const base=defaultName(q,i),name=q[key]||base;
   rows.push({q,type,i,key,name,base,extra:more(q),match:[type,name,base,more(q)].join(' ').toLowerCase()})
  });
  add('标记',items,(q,i)=>labels[q.t]+' '+(i+1),q=>labels[q.t],'name');
  add('路线',travel.snapshot().trips,(_,i)=>'路线 '+(i+1),q=>q.object>=0?assets.idName(q.object)+' × '+q.count:q.pending?'等待绑定':'','name');
  add('模型',assets.snapshot().items,(q,i)=>assets.idName(q.id)+' '+(i+1),q=>mobility.desc[q.env]);
  add('设施',props.snapshot(),(q,i)=>props.names.get(q.id)+' · '+(i+1));
  add('笔迹',ink.snapshot().lines,(_,i)=>'笔迹 '+(i+1),q=>q.c);
  return rows
 }
 function fill(prefer,keep=false){
   rows=collect();const term=query.value.trim().toLowerCase();
   const view=rows.filter(r=>(!kind.value||r.type===kind.value)&&r.match.includes(term)),total=view.length;
   const found=view.findIndex(r=>r.q===prefer);
   page=found>=0?Math.floor(found/per):Math.min(page,Math.max(0,Math.ceil(total/per)-1));
   first=page*per;
   const old=keep?list.scrollTop:0;
   list.replaceChildren();
   txt('obCount',total===rows.length?'共 '+total+' 项':total+' / '+rows.length+' 项');
   $('obPage').hidden=total<=per;$('obPrev').disabled=!page;$('obNext').disabled=first+per>=total;
   txt('obNo',(page+1)+' / '+Math.ceil(total/per));
   for(const r of view.slice(first,first+per)){
     const b=document.createElement('button'),t=document.createElement('small'),name=document.createElement('span'),flags=document.createElement('small');
     t.textContent=r.type;name.textContent=r.name;
     const state=[r.q.hidden?'已隐藏':'',r.q.locked?'已锁定':''].filter(Boolean);
     flags.textContent=state.join(' · ')||(r.type==='路线'&&r.q.object>=0?'× '+r.q.count:'');
     b.title=[r.name,r.extra,...state].filter(Boolean).join(' · ');
     b.append(t,name,flags);b.onclick=()=>selectObject(r);b.row=r;list.append(b)
   }
   list.scrollTop=old;
   selectObject(view[found<0?first:found]);
   if(found>=0&&!keep)list.querySelector('[aria-pressed=true]')?.scrollIntoView({block:'nearest'})
 }
 function link(r){
   return r.type==='模型'?travel.snapshot().trips.find(t=>t.style?.uid===r.q.uid||t.pending?.uid===r.q.uid):
    r.type==='路线'?assets.snapshot().items.find(v=>v.uid===(r.q.style?.uid||r.q.pending?.uid)):null
 }
 function selectObject(r){
  chosen=r;$('obDetail').hidden=!r;
  for(const b of list.children)b.setAttribute('aria-pressed',String(b.row===r));
  if(!r){note(rows.length?'没有匹配对象。':'标记、路线、模型、手放设施与笔迹会显示在这里。');return}
  const {q,type}=r,route=type==='路线',fleet=route&&q.object>=0&&q.style;
  input.maxLength=route?28:36;input.value=r.name;input.disabled=$('obRename').disabled=!!q.locked;
  txt('obVisible',q.hidden?'显示':'隐藏');txt('obLock',q.locked?'解锁':'锁定');
  $('obVisible').setAttribute('aria-pressed',String(!!q.hidden));$('obLock').setAttribute('aria-pressed',String(!!q.locked));
  $('obLocate').disabled=route&&!q.legs.length;
  $('obEdit').hidden=!['标记','路线','模型'].includes(type);$('obEdit').disabled=!!q.locked&&!route;
  txt('obEdit',route&&q.object>=0?'动画':'编辑');
  $('obFleet').hidden=!fleet;member.replaceChildren();
  if(fleet)for(let i=0;i<q.count;i++)member.add(new Option('第 '+(i+1)+(fleet.env==='air'?' 架':fleet.env==='water'?' 艘':' 辆'),i));
  const other=link(r);
  note([r.extra,other?'关联模型与路线同步显隐、锁定':'',q.hidden?'定位会同时显示对象':'',q.locked?'已保护，解锁后可修改':''].filter(Boolean).join(' · '))
 }
 function sync(r){
   if(r.type==='标记'){undo=[];refreshMarks()}
   if(r.type==='路线'||r.type==='模型'){travel.syncObject();props.draw()}
   if(r.type==='设施')props.draw();
   if(r.type==='笔迹')ink.install();
   d()
 }
 function flag(k,value){
  const r=chosen,s=link(r);r.q[k]=value;if(s)s[k]=value;
  sync(r)
 }
 function toggle(k){
  const q=chosen.q,n=member.value;
  flag(k,!q[k]);fill(q,true);member.value=n
 }
 function locate(action){
   if(!chosen)return;
   const r=chosen,{type,i,q}=r,asset=type==='模型',marker=type==='标记';
   if(q.hidden)flag('hidden',false);
   if(marker&&!show)$('mkShow').click();
   const linked=asset&&link(r);
   if(type==='路线'||linked&&action!=='edit'&&linked.object>=0){
    const j=linked?travel.snapshot().trips.indexOf(linked):i;
    const err=travel.inspect(j,+member.value,action);
    if(err){fill(q,true);note(err,true)}
    else if(action==='edit')close();
    return
   }
   if(action==='edit'){
    closePanels();
    if(asset)assets.edit(i);
    else if(marker){box.hidden=false;select(i)}
    return
   }
   if(asset){const p=dataPoint(q.u*(nx-1),q.v*(ny-1));scene.locateUser(p,q);return}
   const uv=type==='笔迹'&&q.p.find(Boolean);
   const p=uv?dataPoint(uv[0]*(nx-1),uv[1]*(ny-1)):dataPoint(q.x,q.z);
   const span=q.id==='airport'?1850:marker||uv?Math.max(100,Math.min(...D.size)*.21):200;
   scene.focusOn(p,Math.min(innerWidth,innerHeight)/span,false)
 }
 function openObjects(reset=true,target){
  panel.hidden=false;work.hidden=false;review.hidden=true;pending=null;
  if(reset){query.value=kind.value='';page=0}
  fill(target);panel.scrollTop=0
 }
 $('obClose').onclick=()=>closePanels();
 $('obSave').onclick=()=>{api.save();note('已请求下载。请保留新网页。')};
 $('obRename').onclick=()=>{
   if(!chosen||chosen.q.locked)return;
   const v=input.value.trim().slice(0,input.maxLength);
   if(!v){note('请填写名称。',true);return}
   const r=chosen;r.q[r.key]=v;sync(r);query.value='';fill(r.q,true);note('已更名。另存网页即可保留。')
 };
 input.onkeydown=e=>{if(e.key==='Enter'&&!e.isComposing)$('obRename').click()};
 $('obLayers').onclick=()=>{$('mvScene').click()};
 $('obLock').onclick=()=>toggle('locked');$('obVisible').onclick=()=>toggle('hidden');
 $('obEdit').onclick=()=>locate('edit');$('obLocate').onclick=()=>locate('locate');$('obWatch').onclick=()=>locate('watch');
 query.oninput=kind.onchange=()=>{page=0;fill()};
 $('obPrev').onclick=()=>{page--;fill()};$('obNext').onclick=()=>{page++;fill()};
  // Read JSON only. An old HTML file is never attached, parsed as DOM, or executed.
 const need=(ok,msg='旧作格式损坏或数值超出范围。')=>{if(!ok)throw Error(msg)};
 function num(v,min,max,integer=false){need(Number.isFinite(v)&&v>=min&&v<=max&&(!integer||Number.isSafeInteger(v)));return v}
 function arr(v,max){need(Array.isArray(v)&&v.length<=max,'旧作记录不完整或数量超限。');return v}
 function obj(v){need(v&&typeof v==='object'&&!Array.isArray(v));return v}
 function str(v,max=36){need(typeof v==='string'&&v.length<=max);return v}
 function meta(v,target){
   for(const k of ['hidden','locked'])if(v[k]===true)target[k]=true;
   if(v.label)target.label=str(v.label);
   return target
 }
 const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
 function alignMap(html,record){
  const script=html.indexOf('id="terrainCode"'),start=html.indexOf('const D=',script)+8;
  let end=html.indexOf(';\nconst $=',start);if(end<0)end=html.indexOf(';\r\nconst $=',start);
  need(script>0&&start>script&&end>start,'缺少原地图的配准记录，不能确认位置。');
  const old=obj(JSON.parse(html.slice(start,end))),a=record.frame,b=mapEvidence?.frame;
  const fail='地图范围或底图不一致。请用同一范围生成新网页，保留原作另行查看。';
  need(arr(old.size,2).length===2&&old.size.every((x,i)=>Number.isFinite(x)&&x>0&&Math.abs(x-D.size[i])<=Math.max(.01,D.size[i]*1e-6)),fail);
  const geo=a?.crs&&b?.crs;
  if(geo)need(a.crs===b.crs&&Array.isArray(a.box)&&a.box.length===4&&same(a.box,b.box),fail);
  const image=!!(b?.image&&a?.image===b.image);
  if(!geo&&a?.image&&b?.image)need(image,fail);
  const base=typeof old.images?.[0]==='string'&&old.images[0].length>1024&&old.images[0]===D.images[0];
  const dem=old.grid===D.grid&&same(old.shape,sourceShape)&&old.source?.length&&same(old.source,D.source);
  need(geo||image||dem||base&&same(old.source,D.source),fail);
  const grid=record.grid||[old.shape[1],old.shape[0]];
  need(arr(grid,2).length===2);const w=num(grid[0],2,65536,true)-1,h=num(grid[1],2,65536,true)-1;
  const xy=p=>{need(arr(p,2).length===2);return [num(p[0],0,w)/w*(nx-1),num(p[1],0,h)/h*(ny-1)]};
  return {xy,notice:(geo?'地理范围一致':image||base?'原始底图一致':'高程与来源一致')+(w===nx-1&&h===ny-1?'':' · 已按新网格换算坐标')}
 }
 async function digest(raw){
   if(globalThis.crypto?.subtle){
    const bytes=await crypto.subtle.digest('SHA-256',new TextEncoder().encode(raw));
    return Array.from(new Uint8Array(bytes).subarray(0,16),v=>v.toString(16).padStart(2,'0')).join('')
   }
   let a=0,b=17;for(let i=0;i<raw.length;i++){a=Math.imul(a^raw.charCodeAt(i),16777619);b=Math.imul(b+raw.charCodeAt(i),65599)}
   return [raw.length,a,b].join('-')
 }
 function counts(s){
  return [s.items?.length,s.motion?.trips?.filter(q=>q?.legs?.length||q?.pending||q?.locked||q?.hidden||q?.name&&q.name!=='路线 1').length,s.custom?.items?.length,s.props?.length,s.ink?.lines?.length,s.custom?.files?.length].map(n=>n||0)
 }
 function listCounts(ct){
   const el=$('obStats');el.replaceChildren();
   ['标记','路线','模型','设施','笔迹','素材'].forEach((label,i)=>{const v=document.createElement('span');v.textContent=label+' '+ct[i];el.append(v)})
 }
 function readModels(load,pack){
   const state=assets.snapshot(),v2=load.version===2,remap=new Map(),uids=new Map(),specs=new Map(),links=new Set();
   need(load.version==null||v2||load.version===1,'不支持此模型库版本。');
   const mb=1048576;
   let seq=Math.max(0,...state.items.map(q=>q.uid)),id=Math.max(4,...state.files.map(f=>f.id)),size=state.files.reduce((n,q)=>n+(q.bytes||q.data.length*.75),0);
   for(let i=0;i<5;i++)remap.set(i,i);
   function index(i){need(remap.has(i),'路线引用的模型不存在。');return remap.get(i)}
   function style(q,i){
    obj(q);const env=q.env??mobility.initial(i).env;
    need(['land','water','air','fixed'].includes(env));
    const s=mobility.initial(i,env);
    return {id:i,env,...(Object.hasOwn(pigment,q.tint)?{tint:q.tint}:{}),amsl:q.amsl===true,m:num(q.m??s.m,.1,5000),angle:num(q.angle??0,-180,180),speed:num(q.speed??s.speed,1,mobility.cap(env)),grade:num(q.grade??s.grade,1,45),alt:num(q.alt??s.alt,0,20000)}
   }
   for(let k=0;k<5;k++){
    const s=style(load.stock?.[k]||{},k);specs.set(k,s);
    if(load.stock?.[k])pack.stock.push([k,s])
   }
   for(const [j,f]of arr(load.files??[],128).entries()){
     obj(f);const key=v2?num(f.id,5,1e9,true):j+5;
     need(!remap.has(key),'旧模型库的编号重复。');
     const name=str(f.name,260),data=str(f.data,8*mb);
     if(data[0]==='!'){
       need(data.length<=2500);
       const p=shapeParams(JSON.parse(data.slice(1))),content='!'+JSON.stringify(p);
       const twin=state.files.find(q=>q.data===content)||pack.lib.find(([q])=>q.data===content)?.[0];
       need(twin||state.files.length+pack.lib.length<128);
       const i=twin?twin.id:++id,s=style(f.settings||{m:p.size},i);
       if(!twin){const mesh=quickMesh(p);mesh.low=studyMesh(mesh);pack.lib.push([{name:shapeName(p),data:content,id:i,bytes:content.length,settings:s},mesh])}
       remap.set(key,i);specs.set(key,s);continue
     }
     need(/\.(?:glb|obj)$/i.test(name)&&data.length>0,'旧模型只支持静态 GLB 与 OBJ。');
     const duplicate=state.files.find(q=>q.data===data)||pack.lib.find(([q])=>q.data===data)?.[0];
     if(duplicate){remap.set(key,duplicate.id);specs.set(key,style(f.settings||duplicate.settings,duplicate.id));continue}
     const encoded=data.startsWith('~'),prefix=encoded&&/^~(\d{1,8})\./.exec(data);
     need(encoded?prefix&&+prefix[1]<=5*mb:/^[a-zA-Z0-9+/]+=*$/.test(data)&&data.length<=Math.ceil(5*mb/3)*4,'模型压缩信息损坏或单件超过 5 MiB。');
     const raw=bytes(data);
     const twin=state.files.find(q=>sameMesh(q,data,raw))||pack.lib.find(([q])=>sameMesh(q,data,raw))?.[0];
     if(twin){remap.set(key,twin.id);specs.set(key,style(f.settings||twin.settings,twin.id));continue}
     need(state.files.length+pack.lib.length<128,'合并后超过 128 份模型素材。');
     size+=raw.byteLength;
     need(raw.byteLength>0&&raw.byteLength<=5*mb&&size<=12*mb,'单件上限 5 MiB，合并后模型素材上限 12 MiB。');
     const mesh=staticMesh(raw,name);
     need(mesh.tris.length>0&&mesh.tris.length<=12000,'模型面数超限。');
     mesh.low=studyMesh(mesh);const n=++id;
     const settings=style(f.settings||{m:clamp(+mesh.extent.toFixed(2),.1,5000)},n);
     pack.lib.push([{name,data,id:n,bytes:raw.byteLength,settings},mesh]);remap.set(key,n);specs.set(key,settings)
   }
   pack.active=remap.get(load.active)??0;
   let cost=state.items.reduce((n,q)=>n+assets.cost(q.id),0);
   pack.models=arr(load.items??[],120-state.items.length).map((v,j)=>{
     obj(v);const key=v2?v.id:v.id+5,i=index(key),uid=num(v.uid??j+1,1,1e9,true);
     need(!uids.has(uid),'旧作中的模型编号重复。');
     const q=meta(v,{...style({...specs.get(key),...v},i),u:num(v.u,0,1),v:num(v.v,0,1),uid:++seq});
     if(v.bindSite)q.bindSite=landmarks.clean(v.bindSite);
     const file=state.files.find(z=>z.id===i)||pack.lib.find(([z])=>z.id===i)?.[0];
     if(file?.data?.startsWith('!')){
       const payload=JSON.parse(file.data.slice(1)),kind=payload.kind;
       if(!['grape','survey'].includes(kind)&&(kind!=='form'||payload.site==='land'&&q.env==='fixed')){const err=travel.locate(kind==='dock'?mobility.initial(3):{...mobility.initial(0),grade:40},q.u*(nx-1),q.v*(ny-1),true).why;need(!err,'模型 '+(j+1)+' · '+err)}
     }
     const check=travel.locate(q,q.u*(nx-1),q.v*(ny-1),true);
     need(!check.why,'模型 '+(j+1)+' · '+check.why);
     cost+=assets.cost(i)||pack.lib.find(([f])=>f.id===i)?.[1].tris.length||0;
     need(cost<=36000,'合并后模型总面数超过 36,000。');
     uids.set(uid,q);return q
   });
   return function motionStyle(v,key,t,active){
    const i=index(key);need(!v||v.id===key,'编队和模型编号不一致。');
    const s=style(v||specs.get(key),i);
    need(s.env!=='fixed'&&(s.env!=='air'||s.alt>0),'运动物体缺少可用的活动属性。');
    if(v?.uid!=null){
     const q=uids.get(v.uid);need(q&&q.id===i&&!links.has(q.uid),'模型和路线之间的关联不完整。');
     links.add(q.uid);s.uid=q.uid;
     for(const k of ['locked','hidden'])if(q[k]||t[k])q[k]=t[k]=true
    }
    if(active){s.speed=t.speed;s.grade=t.grade}
    return s
   }
 }

 function readRoutes(load,p,xy,bind){
   const state=travel.snapshot(),old=load.version!==2;
   need(load.version==null||!old||load.version===1,'不支持此路线版本。');
   const used=state.trips.length===1&&!counts({motion:state})[1]?0:state.trips.length;
   let points=0,rendered=0;
   const raw=arr(load.trips??[],32);
   for(const [i,v] of raw.entries()){
     obj(v);
     const legs=arr(v.legs,35000).map(leg=>{
       need(arr(leg,35000).length&&((points+=leg.length)<=120000),'路线节点过多或缺少坐标。');
       return leg.map(xy)
     });
     if(!legs.length&&!v.pending&&!v.locked&&!v.hidden&&(old||raw.length===1&&v.name==='路线 1'))continue;
     const key=old?i:num(v.object??-1,-1,1e9,true),grade=num(v.grade??18,1,45),rate=old?1:v.rate??1;
     need([1,2,5,10,30,100].includes(rate));
     const t=meta(v,{name:str(v.name||'旧路线 '+(i+1),28),legs,object:-1,speed:num(v.speed??45,1,1200),rate,count:num(v.count??1,1,12,true),gap:num(v.gap??120,10,1000),grade,at:num(v.at??0,0,1e12),style:null});
     if(key>=0){
       t.style=bind(v.style,key,t,true);t.object=t.style.id;
       need(t.speed<=mobility.cap(t.style.env),'路线速度超出模型许可范围。')
     }
     if(v.pending)t.pending=bind(v.pending,v.pending.id,t,false);
     if(v.snapRoad===true){t.snapRoad=true;travel.fitRoad(t)}
     if(v.depart!=null)t.depart=num(v.depart,0,172799,true);
     if(v.pace!=null&&load.plan&&t.style){
      let prev=0;
      t.pace=arr(v.pace,1024).map(pair=>{
       need(arr(pair,2).length===2&&pair[0]>prev,'调速记录不连续');
       prev=num(pair[0],0,1e12);
       return [prev,num(pair[1],1,mobility.cap(t.style.env))]
      })
     }
     const result=travel.testRoute(t);
     need(!result.why,'路线「'+t.name+'」 · '+result.why);
     need(t.object<0||result.total>0,'运动物体缺少有效路线。');
     rendered+=result.points.length;need(rendered<=200000,'路线过于密集，请分批精简。');
     t.at=Math.min(t.at,result.total);
     if(i===load.index)p.index=p.routes.length;
     p.routes.push(t)
   }
   need(p.routes.length+used<=32,'合并后超过 32 条路线。');
   p.counter=num(load.counter??p.routes.length,0,1e9,true);
   p.parallel=load.parallel===true;
   if(load.plan!=null){
    const s=obj(load.plan);need([1,2,5,10,30,100].includes(s.dial),'排期倍率无效');
    p.plan={sec:num(s.sec,0,1e12),dial:s.dial,was:s.was===true,visible:s.visible===true,compact:s.compact===true}
   }
 }
 function restoreProject(j,frame){
   need(j.format==null||j.format===1,'记录来自更新版本，请升级 Skill 后再恢复。');
   const p={lib:[],routes:[],stock:[],index:0},xy=frame.xy;
   p.existing=collect().length;p.empty=!p.existing&&!assets.files.length;
   p.marks=arr(j.items,300-items.length).map(v=>{
    obj(v);const [x,z]=xy([v.x,v.z]);
    const q=meta(v,{x,z,t:num(v.t,0,3,true),name:str(v.name??'')});
    if(v.split)q.split=true;return q
   });
   p.props=arr(j.props??[],160-props.snapshot().length).map(v=>{
    obj(v);const [x,z]=xy([v.x,v.z]);need(props.names.has(v.id),'无法识别旧设施类型。');
    return meta(v,{x,z,id:v.id,angle:num(v.angle??0,-180,180)})
   });
   const color=s=>{need(/^#[0-9a-f]{6}$/i.test(str(s,7)));return s},lines=arr(j.ink?.lines??[],240-ink.snapshot().lines.length);
   p.ink={color:color(j.ink?.color??'#ed353a'),width:num(j.ink?.width??4,2,12),lines:lines.map(v=>{
    const path=arr(obj(v).p,3601).map(p=>{if(p==null)return null;need(arr(p,2).length===2);return [num(p[0],0,1),num(p[1],0,1)]});
    need(path.some(Boolean),'笔迹缺少有效坐标。');return meta(v,{p:path,c:color(v.c),w:num(v.w,2,12)})
   })};
   const bind=readModels(obj(j.custom??{}),p);
   readRoutes(obj(j.motion??{}),p,xy,bind);
   p.motion=j.motionEnabled!==false;p.line=j.route===true;
   p.layers={};for(const k of ['houses','roads','transport'])if(typeof j.layers?.[k]==='boolean')p.layers[k]=j.layers[k];
   p.ct=[p.marks.length,p.routes.length,p.models.length,p.props.length,p.ink.lines.length,p.lib.length];
   need(p.ct.some(Boolean),'该网页没有可以新增的手动编辑记录。');
   return p
 }
 function installProject(p){
   // Validation and mesh preparation finished before any live array is touched.
   if(p.marks.length){
    if(items.length)p.marks[0].split=true;
    else route=p.line;
    items.push(...p.marks);undo=[];selected=-1
   }
   if(p.empty){
    motion=p.motion;toggleMotion();
    Object.assign(scene.flags,p.layers);scene.sync()
   }
   props.snapshot().push(...p.props);
   ink.install(p.ink,p.empty);assets.install(p,p.empty);travel.install(p,p.empty);
   for(const hash of [...p.ancestry,p.signature])if(!imports.includes(hash))imports.push(hash);
   if(imports.length>256)imports.splice(0,imports.length-256);
   refreshMarks();d();refresh()
 }
 async function inspectFile(file){
  const id=++request;pending=null;work.hidden=true;review.hidden=false;panel.scrollTop=0;
  txt('obFileName',file.name);txt('obCheck','正在核对地图和编辑记录…');$('obCheck').dataset.error=0;
  txt('obNotice','只读本地文件，原网页不会被改写。');$('obStats').replaceChildren();$('obApply').disabled=true;
  try{
   need(!$('assetOpen').disabled,'上一个模型仍在导入，请稍后重试。');
   need(file.size>0&&file.size<=128*1048576,'仅支持不超过 128 MiB 的离线网页。');
   const html=await file.text();if(id!==request)return;
   const tag=/<script\s+(?:type="application\/json"\s+id="savedMarks"|id="savedMarks"\s+type="application\/json")\s*>/i.exec(html);
   need(tag,'未找到 Contour to 3D 编辑记录。请选择「另存网页」保存的 HTML。');
   const start=tag.index+tag[0].length,end=html.indexOf('<\/script>',start);
   need(end>start&&end-start<=28*1048576,'编辑记录不完整或超过 28 MiB。');
   const raw=html.slice(start,end),j=obj(JSON.parse(raw));
   listCounts(counts(j));const frame=alignMap(html,j);
   const signature=await digest(raw);if(id!==request)return;
   need(!imports.includes(signature),'本页已经恢复过这份记录，未重复添加。');
   need(raw!==$('savedMarks').textContent,'当前页面已经包含这份记录。');
   need(travel.current().waterState!=='loading','水域正在读取，请稍后重试。');
   const p=restoreProject(j,frame);
   p.ancestry=arr(j.imports??[],256).map(s=>str(s,48));
   p.signature=signature;pending=p;listCounts(p.ct);
   txt('obCheck',frame.notice+'。位置和路线检查通过。');
   txt('obNotice',(p.empty?'将恢复上列编辑内容和图层设置。':'保留当前 '+p.existing+' 个对象和现有设置，只追加上列内容。')+' 原文件不变，完成后请另存网页。');
   $('obApply').disabled=false
  }catch(e){
   if(id!==request)return;
   $('obCheck').dataset.error=1;
   txt('obCheck',e.constructor===Error?e.message:'记录或模型损坏，无法完整读取。');
   txt('obNotice','未合并任何内容。可以返回列表或选择其他网页。')
  }
 }
 $('obRestore').onclick=()=>$('obFile').click();
 $('obFile').onchange=e=>{const f=e.target.files[0];e.target.value='';if(f)inspectFile(f)};
 $('obCancel').onclick=()=>{request++;openObjects(false)};
 $('obApply').onclick=()=>{
   if(!pending)return;const p=pending;pending=null;$('obApply').disabled=true;
   installProject(p);openObjects(true,p.marks[0]||p.routes[0]||p.models[0]||p.props[0]||p.ink.lines[0]);
   note('已恢复 '+p.ct.slice(0,5).reduce((n,m)=>n+m,0)+' 个对象'+(p.lib.length?'和 '+p.lib.length+' 份素材':'')+'。请另存网页。')
 };

 return {open:openObjects,close}
}
 // Undo frames contain references to immutable model payloads, never the map or mesh buffers.
// @include core/history
select(-1);refreshMarks();activate();return {draw,travel,props,hit,projection,dataPoint,scene,ink,assets};
})();
