__LABELS__
const pinAt=D.labels.map(o=>(Math.round(o.y*(D.shape[0]-1))*D.shape[1]+Math.round(o.x*(D.shape[1]-1)))*5);

const sampled=new Set(pinAt);
for(const p of [...coords,...trace])for(const [i,wt] of p.indices)sampled.add(i*5);
const keyPoints=Array.from(sampled);
const attached=D.labels.map((q,i)=>q.item?[i,q.item,q.x,q.y]:null).filter(Boolean);
function syncSketchLabels(items){
 let change=false;
 for(const [i,uid,x,y] of attached){
   const q=items.find(p=>p.uid===uid),l=D.labels[i],o=l.pinOffset;
   let u=q?q.u:x,v=q?q.v:y;
   if(q&&o){
     const a=(q.angle-o[2])*rad,c=Math.cos(a),s=Math.sin(a),k=q.m/o[3];
     u=clamp(u+(o[0]*c-o[1]*s)*k/D.size[0],0,1);
     v=clamp(v+(o[0]*s+o[1]*c)*k/D.size[1],0,1)
   }
   if(l.x===u&&l.y===v)continue;
   l.x=u;l.y=v;coords[i].indices=triangleAt(l);
   pinAt[i]=5*(Math.round(v*(D.shape[0]-1))*D.shape[1]+Math.round(u*(D.shape[1]-1)));
   change=true
 }
 if(change){
   sampled.clear();for(const i of pinAt)sampled.add(i);
   for(const p of [...coords,...trace])for(const [j] of p.indices)sampled.add(j*5);
   keyPoints.length=0;for(const j of sampled)keyPoints.push(j)
 }
}
// A viewport change may reframe the scene. Pose, labels and relief never set the zoom.
let viewUnits=1,urbanView=false;
let hurry=0,redrawTimer=0;
// One existing camera loop, one target. No additional scene graph or animation timer.
let unitView=null;
function watchUnit(point,fleet,house){
 const p=point();if(!p||transition)return;
 const [x,y]=annotations.projection(p);
 stop();focus=-1;localPivot=p;
 if(flat){flat=false;kind=before?.[5]??kind;markFlat()}
 const start=performance.now(),to=clamp(E,48,66);
 let framing=scale;
 if(fleet){
   const v=annotations.travel.current(),s=v.style;
   let f=v.n>1?46/Math.max(1,v.gap):58/Math.max(1,s.m);
   if(s.env==='air')f=Math.min(f,innerHeight*.51/Math.max(1,height*s.alt));
   framing=clamp(f/viewUnits,scale,105)
 }
 unitView={point,fleet,house,start,fromScale:scale,framing,x:x/innerWidth-.5,y:y/innerHeight-.5,tilt:E,to,h:relief};
 $('spin').click()
}
function centerUnit(t){
 const u=unitView;if(u.fleet)annotations.travel.advance(t);const p=u.point();
 if(!p){stop();return}
 localPivot=p;
 if(u.start){
   const j=clamp((t-u.start)/420,0,1),k=1-j*j*(3-2*j);
   if(u.framing)scale=u.framing+(u.fromScale-u.framing)*k;ox=u.x*k;oy=u.y*k-.006;E=u.to+(u.tilt-u.to)*k;relief=1+(u.h-1)*k;
   if(!k)u.start=0;else if(!spin)refresh()
 }
}
function unitStep(){if(!spin)refresh()}
// Adapt the working resolution to sustained movement. Stationary frames always use the full mesh.
let orbitLoad=0,slowOrbit=0,fastOrbit=0,previousOrbit=0;
function tuneOrbit(){
 const t=performance.now(),dt=t-previousOrbit;
 if(!moving()){
   if(previousOrbit)document.documentElement.classList.remove('ct3-moving');
   previousOrbit=0;slowOrbit=fastOrbit=0;return
 }
 if(!previousOrbit)document.documentElement.classList.add('ct3-moving');
 if(previousOrbit&&dt<180){
   if(dt>30){fastOrbit=0;if(++slowOrbit>=3){orbitLoad=Math.min(3,orbitLoad+(dt>44?2:1));slowOrbit=0}}
   else if(dt<19){slowOrbit=0;if(++fastOrbit>34){orbitLoad=Math.max(0,orbitLoad-1);fastOrbit=0}}
   else slowOrbit=fastOrbit=0
 }
 previousOrbit=t
}
function moving(){return spin||unitView?.fleet&&annotations.travel.inMotion()||!!transition||contacts.size>0||performance.now()<hurry}
function wake(){
 hurry=performance.now()+105;
 clearTimeout(redrawTimer);redrawTimer=setTimeout(()=>{if(!spin&&!contacts.size)refresh()},125)
}
function fitViewport(){
 const w=innerWidth,h=innerHeight,narrow=w<690;
 const diagonal=Math.hypot(D.size[0],D.size[1]);
 const thickness=(max-min)*D.exag+.055*span;
 const vertical=Math.hypot(diagonal,thickness);
 viewUnits=Math.min((narrow?.86:(D.labels.length?(urbanView?.795:D.sandbox?.fine?.768:.66):.88))*w/diagonal,(narrow?.61:urbanView?1.12:D.sandbox?.fine?1.045:.90)*h/vertical);
}
let savedPan=[0,0];
function display(){
 if(attached.length)syncSketchLabels(annotations.assets.boundItems());
 if(D.sandbox?.paper&&kind===0&&!flat)kind=initial;
 tuneOrbit();
 const A=Y*rad,F=E*rad,c=Math.cos(A),s=Math.sin(A),ce=Math.cos(F),se=Math.sin(F);
 const norm=span*2+(max-min)*height;
 const smallSet=gl&&keyPoints.length*2<N;
 const take=smallSet?keyPoints.length:N;
 for(let q=0;q<take;q++){
  const i=smallSet?keyPoints[q]:5*q;let x=V[i],z=V[i+2],el=((V[i+4]<0?(min-center)*height-.055*span:(V[i+1]-center)*height))*relief;
  let u=x*c-z*s,zz=x*s+z*c,v=el*ce-zz*se;
  P[i]=u;P[i+1]=v;P[i+2]=-(zz*ce+el*se)/norm;P[i+3]=V[i+3];P[i+4]=V[i+4]
 }
 const w=innerWidth,h=innerHeight;
 const f=scale*viewUnits;
 // The pivot is the centre of the original footprint, not the projected extrema.
 const x0=localPivot?localPivot[0]*c-localPivot[1]*s:focus<0?0:P[pinAt[focus]],y0=localPivot?(localPivot[2]-center)*height*relief*ce-(localPivot[0]*s+localPivot[1]*c)*se:focus<0?-.0275*span*relief*ce:P[pinAt[focus]+1];
 cameraParams={rot:[c,s,ce,se],geo:[((min-center)*height-.055*span)*relief,center,height*relief,1/norm],dim:[2*f/w,2*f/h,0,0],view:[x0,y0,ox*2,-oy*2-.012]};
 for(let q=0;q<take;q++){
  let i=smallSet?keyPoints[q]:q*5;
  P[i]=(P[i]-x0)*2*f/w+ox*2;P[i+1]=(P[i+1]-y0)*2*f/h-oy*2-.012
 }
 placeLabels(w,h);
 annotations.draw({c,s,ce,se,f,x0,y0});
 const unit=10**Math.floor(Math.log10(120/f)),nice=([5,2,1].find(a=>a*unit*f<=120)||1)*unit;
 $('ruler').style.width=nice*f+'px';txt('distance',nice>=1000?+(nice/1000).toFixed(2)+' km':+nice.toFixed(3)+' m');
 $('compass').style.transform='rotate('+Math.atan2(s,c*se)+'rad)';
 $('shadow').style.opacity=relief*Math.min(1,1.45-.48*scale);
 $('shadow').style.transform='translate('+ox*w+'px,'+oy*h+'px) scale('+Math.min(1.55,scale)+')';
 txt('val',Number(height.toFixed(2))+'×');
 txt('readout',(gl?'3D':'轻量 3D')+'　/　仰角 '+Math.round(E)+'°　/　'+'方位 '+Math.round(((Y%360)+360)%360)%360+'°'+(kind===2?'　/　等高距 '+D.step+' m':''));
 btns.forEach(b=>b.classList.toggle('active',kind===+b.dataset.kind));
 if(D.surface)txt('byline',kind===4?caption:'拖动旋转，滚轮缩放　/　点击地名聚焦');
 draw();
 if(kind!==4)txt('byline',flat?'拖动平移，指向局部滚轮缩放':freeMove?'左键平移，右键旋转，指向局部滚轮缩放':'左键旋转，指向局部滚轮缩放，P 切换平移');
 if(!$('scenePanel').hidden)annotations.scene.sync();
 mapCredit(kind);
 if(unitView)txt('byline',(spin?'环绕':'固定朝向 · ')+(unitView.fleet?unitView.fleet+' 号 · 空格播放或暂停':'模型 · 滚轮缩放')+' · 拖动退出');
 if(document.body.classList.contains('penLock'))txt('byline','画笔模式 · 旋转已暂停　/　Esc 完成');
 document.documentElement.dataset.ready='1'
}
function frame(t){
 busy=false;if(!loaded)return;
 if(transition){
  const tr=transition,j=clamp((t-tr.start)/780,0,1),k=j*j*(3-2*j);
  [Y,E,relief,ox,oy]=tr.from.map((a,i)=>a+(tr.to[i]-a)*k);
  if(j>=1){if(tr.showPaper&&flat)kind=0;transition=null}
 }else if(spin)Y=(Y+Math.min(90,t-prior)*.013)%360;
 if(unitView)centerUnit(t);prior=t;display();if(spin||transition)refresh()
}
function refresh(){if(!busy&&loaded){busy=true;requestAnimationFrame(frame)}}
let startArea=location.hash==='#district'||document.documentElement.hasAttribute('data-district');
function size(){
 fitViewport();
 if(startArea){startArea=false;if(!$('qVisit').hidden)$('qVisit').click()}
 px=gl?Math.min(1.65,devicePixelRatio,2820/innerWidth,1950/innerHeight):Math.min(1,926/innerWidth,624/innerHeight);
 W=cvs.width=Math.round(innerWidth*px);H=cvs.height=Math.round(innerHeight*px);refresh()
}
function stop(hold=false){if(hold!==true&&unitView){unitView=null;annotations.assets.endLook();annotations.travel.barUpdate()}if(spin)wake();spin=false;txt('spin','环绕');$('spin').classList.remove('active')}
function markFlat(){
 txt('morph',flat?'返回立体':D.original?'原图平铺':'俯视平铺');$('morph').classList.toggle('active',flat);
 $('spin').disabled=$('ex').disabled=flat
}
function reset(){
 if(!gl)wake();localPivot=null;
 contacts.clear();pointerMode(false);
 stop();transition=null;Y=D.angle;E=D.tilt;relief=scale=1;kind=initial;ox=oy=0;
 height=D.exag;$('ex').value=height;flat=false;focus=-1;labels=true;txt('names','隐藏地名');markFlat();refresh()
}
let before;
$('morph').onclick=()=>{
 if(transition)return;
 stop();focus=-1;Y=((Y%360+540)%360)-180;
 if(!flat){before=[Y,E,1,ox,oy,kind];if(!D.sandbox?.paper)kind=D.original?0:2}else kind=before[5];
 transition={start:performance.now(),from:[Y,E,relief,ox,oy],to:flat?before.slice(0,5):[0,90,0,0,0]};
 if(!flat&&D.sandbox?.paper)transition.showPaper=true;
 flat=!flat;markFlat();refresh()
};
$('ex').oninput=e=>{wake();height=+e.target.value;refresh()};
btns.forEach(b=>b.onclick=()=>{kind=+b.dataset.kind;refresh()});
$('names').onclick=()=>{labels=!labels;txt('names',labels?'隐藏地名':'显示地名');refresh()};
$('spin').onclick=()=>{if(spin){if(unitView)unitView.start=0;stop(true)}else{spin=true;prior=performance.now();txt('spin','暂停');$('spin').classList.add('active');refresh()}annotations.assets?.cameraLabel()};
$('reset').onclick=reset;
$('about').onclick=()=>{stop();$('info').showModal()};
$('close').onclick=()=>$('info').close();
$('full').onclick=()=>{if(document.fullscreenElement)document.exitFullscreen();else document.documentElement.requestFullscreen()};
if(!document.fullscreenEnabled)$('full').hidden=true;
document.onfullscreenchange=()=>{const t=document.fullscreenElement?'退出全屏':'全屏';$('full').title=t;txt('full',t)};
// Camera controls vNext: the renderer's clip-space offset (-.012 on y)
// places the pivot at (.5,.506) in the CSS viewport.
const stage=$('stage'), contacts=new Map();
let freeMove=false;
function pointerMode(next){
 freeMove=next;
 $('moveMap').setAttribute('aria-pressed',String(next));
 $('moveMap').classList.toggle('active',next);
 stage.classList.toggle('freemove',next);
}
$('moveMap').onclick=()=>{stop();pointerMode(!freeMove);refresh()};
function zoom(k,cx=innerWidth*.5,cy=innerHeight*.5,tx=cx,ty=cy){
 if(transition||!loaded)return;wake();
 const next=clamp(scale*k,.38,105),ratio=next/scale;
 if(unitView){unitView.framing=0;scale=next;refresh();return}
 ox=(tx/innerWidth-.5)-ratio*(cx/innerWidth-.5-ox);
 oy=(ty/innerHeight-.506)-ratio*(cy/innerHeight-.506-oy);
 scale=next;refresh()
}
$('in').onclick=()=>{if(!unitView)stop();zoom(1.22)};$('out').onclick=()=>{if(!unitView)stop();zoom(1/1.22)};
function pinch(){
 const [a,b]=contacts.values();
 return [(a.x+b.x)/2,(a.y+b.y)/2,Math.max(1,Math.hypot(a.x-b.x,a.y-b.y))]
}
stage.onpointerdown=e=>{
 if(transition||contacts.size>=2)return;
 stop();stage.setPointerCapture(e.pointerId);
 contacts.set(e.pointerId,{x:e.clientX,y:e.clientY,button:e.button});
};
stage.onpointermove=e=>{
 const p=contacts.get(e.pointerId);if(!p||transition)return;
 wake();const pair=contacts.size===2?pinch():null;
 const dx=e.clientX-p.x,dy=e.clientY-p.y;
 p.x=e.clientX;p.y=e.clientY;
 if(pair){const next=pinch();zoom(next[2]/pair[2],pair[0],pair[1],next[0],next[1]);return}
 if(flat||e.shiftKey||p.button===1||(freeMove?p.button!==2:p.button===2)){
  ox+=dx/innerWidth;oy+=dy/innerHeight
 }else{Y-=dx*.35;E=clamp(E+dy*.3,7,90)}
 refresh()
};
stage.oncontextmenu=e=>e.preventDefault();
stage.onlostpointercapture=stage.onpointercancel=stage.onpointerup=e=>{if(contacts.delete(e.pointerId))wake()};
stage.onwheel=e=>{
 e.preventDefault();if(transition)return;if(!unitView)stop();
 const dy=e.deltaY*(e.deltaMode===1?16:e.deltaMode===2?innerHeight:1);
 zoom(Math.exp(-clamp(dy,-200,200)*.0013),e.clientX,e.clientY)
};
window.addEventListener('blur',()=>contacts.clear());
