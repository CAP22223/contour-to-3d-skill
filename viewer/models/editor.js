function setupAssets(a,load){
 const hits=[],fleet=[],scenery=[];
 const ui=$('assetBox'),list=$('assetList'),placed=$('asPlaced'),thumb=$('assetThumb'),lib=new Map(),meshes=new Map();
 const {names,size,desc,cap,initial,roles}=mobility,files=load?.files||[],stock=load?.stock||{};
 const items=load?.items||[],current=()=>items[selected],say=(s,bad=false)=>{txt('asHint',s);$('asHint').classList.toggle('bad',bad)};
 let next=5,serial=0,active=0,selected=-1,value,advanced=false,pick=false,move=false,orig=null,orbit=0,drag=null;
 const idName=id=>lib.get(id)?.name||'模型',spec=id=>lib.has(id)?{...initial(id),...lib.get(id).settings,id}:null;
 const cost=id=>id<5?[208,304,208,72,552][id]:meshes.get(id)?.tris.length||0;
 names.forEach((name,id)=>lib.set(id,{id,name,settings:stock[id]}));
 for(const f of files){
   const m=f.data[0]==='!'?quickMesh(JSON.parse(f.data.slice(1))):staticMesh(bytes(f.data),f.name);
   if(load.version!==2)f.id=next;
   next=Math.max(next,f.id+1);
   if(!f.settings)f.settings={...initial(f.id),m:clamp(+m.extent.toFixed(2),.1,5000)};
   m.low=studyMesh(m);lib.set(f.id,f);meshes.set(f.id,m)
 }
 for(const q of items){
  if(load.version!==2)q.id+=5;
  if(!q.uid)q.uid=serial+1;
  serial=Math.max(serial,q.uid);
  if(!q.env)Object.assign(q,{...spec(q.id),...q})
 }
 function assetRollback(q,uid){
 const temp=new Map();
 for(const f of q.files){
  let m=meshes.get(f.id);
  if(!m||lib.get(f.id)?.data!==f.data){
   m=f.data[0]==='!'?quickMesh(JSON.parse(f.data.slice(1))):staticMesh(bytes(f.data),f.name);
   m.low=studyMesh(m)
  }
  temp.set(f.id,m)
 }
 for(const f of files)lib.delete(f.id);
 files.length=0;meshes.clear();tiles.clear();
 for(const f of q.files){lib.set(f.id,f);files.push(f);meshes.set(f.id,temp.get(f.id));next=Math.max(next,f.id+1)}
 items.splice(0,items.length,...q.items);serial=Math.max(serial,...items.map(m=>m.uid));
 names.forEach((_,i)=>lib.get(i).settings=q.stock[i]);
 const j=items.findIndex(s=>s.uid===uid);
 select(j>=0?items[j].id:lib.has(q.active)?q.active:0,j)
}
let tintSurface;
function paint(g,c,s,x,y,t,r,tilt,low=false){
 if(!s.tint||!Object.hasOwn(pigment,s.tint))return paintOriginal(g,c,s,x,y,t,r,tilt,low);
 const canvas=tintSurface??=document.createElement('canvas'),w=clamp(Math.ceil(r*2.3),168,1480);
 if(canvas.width!==w)canvas.width=canvas.height=w;
 const p=canvas.getContext('2d');
 p.clearRect(0,0,w,w);paintOriginal(p,c,s,w*.5,w*.69,t,w/2.3,tilt,low);
 p.save();p.globalCompositeOperation='source-atop';p.fillStyle='#'+pigment[s.tint]+'b0';p.fillRect(0,0,w,w);p.restore();
 g.drawImage(canvas,x-1.15*r,y-1.587*r,2.3*r,2.3*r)
}
 function paintOriginal(g,c,s,x,y,t,r,tilt,low=false){
   if(s.id<5){mobility.paint(g,c,s.id,x,y,t,tilt,r);return}
   const m=meshes.get(s.id);drawMesh(g,low&&r>104&&chosen?.obj===s&&!m.front?(m.detail?.()||m):low?m.low:r<=128&&m.mid?m.mid:m,c,x,y,t,r,tilt)
 }
 // Tiny screen-space instances reuse a bounded set of oriented thumbnails.
 // Enlarging or selecting an instance always draws from its original mesh.
 const tiles=new Map();
 function drawOne(g,c,s,p,dir,tilt,r,base=null,highlight=false,animate=false){
   const [x,y]=a.proj(p),air=s.env==='air'&&s.alt>0;
   if(!Number.isFinite(x+y)||x<-r||x>innerWidth+r||y<-r||y>innerHeight+r*1.6)return false;
   if(!a.scene.visibleAt(p,Math.min(4,s.m*.1)))return false;
   const foot=r*clamp(meshes.get(s.id)?.foot??1,.12,1);
   if(air&&base&&a.scene.visibleAt(base,.3)){
    const [u,v]=a.proj(base);
    if(v>y+12){
     if(highlight){g.save();g.strokeStyle='#255bb19e';g.lineWidth=1.25;g.setLineDash([3,4]);g.beginPath();g.moveTo(u,v);g.lineTo(x,y);g.stroke();g.restore()}
     g.beginPath();g.ellipse(u,v,Math.min(14,r*.25),Math.min(5,r*.1),0,0,Math.PI*2);g.fillStyle='#14294039';g.fill()
    }
   }else if(!air){
    if(D.sandbox?.material&&foot>6&&!(animate||moving())){
     const radius=foot*.7,h=radius*clamp(c.se,.26,1);
     g.save();g.translate(x+foot*.085,y+1);g.scale(radius,h);
     const fog=g.createRadialGradient(0,0,.16,0,0,1);
     fog.addColorStop(0,'#1724336a');fog.addColorStop(.65,'#15273939');fog.addColorStop(1,'#17243300');
     g.fillStyle=fog;g.fillRect(-1,-1,2,2);g.restore()
    }else{g.beginPath();g.ellipse(x,y+1,foot*.54,foot*.22,0,0,Math.PI*2);g.fillStyle='#14294036';g.fill()}
   }
   if(highlight){
    g.beginPath();g.ellipse(x,y,Math.max(19,foot*.68),Math.max(7,foot*.31),0,0,Math.PI*2);g.strokeStyle='#1467efe0';g.lineWidth=1.9;g.stroke()
   }
   const low=animate||moving(),q=low?(gl?17:10):90;
   if(r>(low?104:68)||highlight&&!low){paint(g,c,s,x,y,dir,r,tilt,low);return true}
   const key=s.id+':'+(s.tint||'')+':'+q+':'+Math.round((dir+Math.atan2(c.s,c.c))*q)+':'+Math.round(c.se*q*1.4)+':'+Math.round(tilt*q);
   let cv=tiles.get(key);
   if(!cv){
    if(tiles.size>=16)tiles.delete(tiles.keys().next().value);
    cv=document.createElement('canvas');cv.width=cv.height=168;
    paint(cv.getContext('2d'),c,s,84,106,dir,84,tilt,low);tiles.set(key,cv)
   }
   g.drawImage(cv,x-r,y-r*106/84,2*r,2*r);return true
 }
 function preview(){
   if(ui.hidden)return;
   const g=thumb.getContext('2d'),m=meshes.get(active),theta=(value.angle+orbit)*rad;
   const c={s:.5,c:.8660254,ce:.862,se:.507};
   const h=m?m.h:active===4?.30:active===3?.40:.36;
   const r=Math.min(300,186/(h*.82+.49)),y=103+h*r*.42;
   g.clearRect(0,0,540,220);g.fillStyle='#17345712';g.beginPath();g.ellipse(270,y+6,r*.46,r*.113,0,0,Math.PI*2);g.fill();
   if(m?.mid&&!drag)drawMesh(g,m.mid,c,270,y,theta,r);
   else paint(g,c,value,270,y,theta,r,0,!!drag);
   txt('asDegrees',value.angle+'°');txt('asSize',value.m+' m');
   txt('asBadge',value.env==='air'&&!value.alt?'停放':desc[value.env])
 }
 thumb.onpointerdown=e=>{if(!e.isPrimary)return;drag=[e.clientX,orbit];thumb.setPointerCapture(e.pointerId)};
 let queued=false;
 thumb.onpointermove=e=>{
  if(!drag)return;orbit=drag[1]+(e.clientX-drag[0])*1.65;
  if(!queued){queued=true;requestAnimationFrame(()=>{queued=false;preview()})}
 };
 thumb.onlostpointercapture=()=>{drag=null;preview()};
 function tabs(id,on){[...$(id).children].forEach((b,i)=>b.setAttribute('aria-pressed',String(on===i)))}
 const linked=()=>!!(current()&&a.travel?.usesItem(current().uid));
 function update(){
   const e=value.env,lock=linked()||!!current()?.locked,custom=active>=5;
   list.parentElement.hidden=!files.length;$('asKinds').hidden=custom;
   $('asQuick').hidden=advanced;$('asDetails').hidden=!advanced;
   $('asSkySimple').hidden=e!=='air';tabs('asSkySimple',value.alt>0?1:0);
   $('asHeightMode').hidden=e!=='air';$('asReference').value=value.amsl?'msl':'agl';txt('asAltLabel',value.amsl?'海拔高度':'离地高度');
   $('asRoles').hidden=!custom;$('asEnvRow').hidden=!custom;
   $('asSpeedRow').hidden=e==='fixed';$('asGradeRow').hidden=e!=='land';$('asAirRow').hidden=e!=='air';
   $('asLength').hidden=!advanced&&!custom;
   $('asEnv').value=e;$('asSpeed').max=cap(e);
   for(const [id,k]of [['Meters','m'],['Angle','angle'],['Speed','speed'],['Grade','grade'],['Alt','alt']])$('as'+id).value=value[k];
   for(const id of ['asEnv','asReference','asMeters','asAngle','asSpeed','asGrade','asAlt','asMove','asDelete'])$(id).disabled=lock||(['asMove','asDelete'].includes(id)&&selected<0);
   for(const b of ui.querySelectorAll('#asRoles button,#asSkySimple button'))b.disabled=lock;
   txt('asSummary',e==='fixed'?'静态展示 · 贴合地形':desc[e]+'　'+value.speed+' km/h　'+(e==='air'?(value.alt?(value.amsl?'海拔 ':'离地 ')+value.alt+' m':'地面停放'):e==='land'?'坡角 ≤ '+value.grade+'°':'仅限连续水域'));
   $('asLink').hidden=e==='fixed';$('asLink').disabled=pick||!!current()?.locked;
   txt('asLink',lock?'管理路线':selected>=0?'从这里出发':'沿路线');
   $('assetDrop').hidden=!custom;$('assetDrop').disabled=items.some(q=>q.id===active)||!!a.travel?.uses(active);
   $('assetDrop').title=$('assetDrop').disabled?'请先移除地图和路线中正在使用的模型':'从本地模型库移除';
   $('assetPlaced').hidden=!items.length;$('asFind').disabled=selected<0;
   $('asUndo').disabled=!items.length||!!items.at(-1)?.locked||!!a.travel?.usesItem(items.at(-1)?.uid);
   tabs('asMode',+advanced);tabs('asKinds',active);tabs('asRoles',roles.indexOf(e));preview()
 }
 function sync(){
   list.replaceChildren();for(const [i,f]of lib)list.add(new Option(f.name,String(i)));list.value=String(active);
   placed.replaceChildren();placed.add(new Option('已放置 '+items.length+' 个模型','-1'));
   items.forEach((q,i)=>placed.add(new Option((i+1)+' · '+(q.label||idName(q.id))+(q.locked?' · 已锁定':q.hidden?' · 隐藏':'')+(a.travel?.usesItem(q.uid)?' · 路线':''),String(i))));
   placed.value=String(selected);update()
 }
 function hint(){
   const custom=active>=5,e=value.env;
   if(current()?.locked){say('对象已锁定。在「对象管理」解锁后可以更改。');return}
   if(linked()){say('已关联路线。可在「管理路线」中调速，移除绑定后可再次移位。');return}
   if(!advanced&&e==='fixed'){say((custom?cost(active).toLocaleString()+' 个三角面。':'')+'选择小车、小船或飞机，即可沿路线移动。');return}
   if(e==='air'&&!value.alt){say('高度为 0 时停在陆地上。设置大于 0 的离地高度后可飞行。');return}
   if(e==='water'&&a.travel&&a.travel.current().waterState==='dry'){say('这张地图没有核验过的水面。请选择其他模型。',true);return}
   say((custom&&advanced?meshes.get(active).notice:'')+(selected>=0?'已放置。修改会更新当前模型。':e==='water'?'仅可放在水面。':e==='air'?'点击地图放置。':'可直接放置。')+(e==='air'?(value.amsl?'低于地形的航线会被拦截。':'飞行时保持离地高度。'):'沿路线时使用设定速度。'))
 }
 function setPick(on,relocate=false){
   pick=on;move=relocate&&on;orig=null;document.body.classList.toggle('assetPicking',on);
   txt('asAdd',on&&!move?'取消放置':selected>=0?'再放一个':'放到地图');txt('asMove',move?'取消':'移位');
   $('asAdd').setAttribute('aria-pressed',String(on&&!move));$('asLink').disabled=on||!!current()?.locked;
   if(on){
    a.stop();say(move?'单击新的位置。':value.env==='water'?'请点击已核验的水面。':value.env==='air'&&value.alt?'点选地形上的投影位置，飞机将置于上方。':'点击地图放置。拖动可以调整视角。')
   }else hint()
 }
 function select(i,j=-1){
  active=lib.has(i)?i:0;selected=j;orbit=0;
  value=spec(active);
  if(current())for(const k in value)value[k]=current()[k]??value[k];
  setPick(false);sync();if(a.ready())a.redraw()
 }
 function change(patch){
   if(linked()||current()?.locked)return;
   const s={...value,...patch},q=current();
   if(q){
    const r=a.travel.locate(s,q.u*(a.nx-1),q.v*(a.ny-1),true);
    if(r.why){update();say(r.why+'，已保留原设置。',true);return false}
    Object.assign(q,s)
   }else lib.get(active).settings={...s};
   value=s;update();a.redraw();a.dirty();if(!pick)hint();return true
 }
 function envType(env){
  const base=initial(active,env);change({...base,m:value.m,angle:value.angle})
 }
 function draw(g,c){
  hits.length=0;if(!items.length||!a.travel)return;
  const req=[];
  for(let j=0;j<items.length;j++){
    const q=items[j];if(q.hidden||a.travel.driving(q.uid))continue;
    const r=a.travel.locate(q,q.u*(a.nx-1),q.v*(a.ny-1),false);
    if(r.why)continue;
    const xy=a.proj(r.p);req.push([xy[1],j,q,r])
  }
  req.sort((a,b)=>a[0]-b[0]);
  for(const [,j,q,f]of req){
    const r=Math.max(q.m*c.f,q.env==='air'?52:38);
    if(depthPass.active()){
      const m=meshes.get(q.id),v=!!m&&moving()&&!m.front&&m.low&&q.env!=='fixed'?m.low:m;
      const anchor=[j,...a.proj(f.p),Math.min(112,Math.max(6,q.m*c.f*.52)),q,f.p];
      if(m||q.id<5){
        if(v?.kit)groundShadow(g,c,v,q,a.proj(f.p));
        depthPass.unit(a,v,q,f,anchor,j===selected&&!ui.hidden);
        hits.push(anchor);continue
      }
    }
    if(drawOne(g,c,q,f.p,q.angle*rad,f.tilt,r,f.base,j===selected&&!ui.hidden))hits.push([j,...a.proj(f.p),Math.min(112,r*.6),q,f.p])
  }
 }
 function show(v){
   if(!v)endLook();if(!v&&ui.hidden&&!pick)return;
   ui.hidden=!v;setPick(false);
   if(v){a.stop();a.travel?.stop();sync();ui.scrollTop=0}
   if(a.ready())a.redraw()
 }
 select(lib.has(load?.active)?load.active:files.at(-1)?.id??0);
 // A parameter asset uses the same editing, rendering, and storage path as an imported file.
 const dialog=$('shapeDlg'),cvShape=$('shapeCV');
 let manualDraft=null,recipeChanged=false,recipe,mini,rotate,shape,orbitAngle=-.56,tilt=.57,mag=1,spinning=false,viewDrag=null,lastFrame;
 function paintShape(){if(dialog.open&&shape){mini??=shapeView(cvShape);mini(shape,orbitAngle,tilt,mag)}}
 function cycle(on){
  spinning=on;txt('shCycle',on?'暂停':'环绕');cancelAnimationFrame(rotate);
  if(on){lastFrame=performance.now();const go=t=>{if(!dialog.open||!spinning)return;orbitAngle+=(t-lastFrame)*.00043;lastFrame=t;paintShape();rotate=requestAnimationFrame(go)};rotate=requestAnimationFrame(go)}
 }
 function home(){
   cycle(false);orbitAngle=-.46;tilt=.30;mag=1;paintShape()

 }
 let indexPart=0;
 const primitives={B:'B白 0 0 0 4 3 2',C:'C蓝 0 0 0 1 1 3',E:'E红 0 0 0 1',R:'R黑 0 0 0 1 0 2 .12',O:'O金 0 0 0 1 .18',P:'P青 -1 0 0 1 0 0 0 0 2'};
 for(const [k,v]of Object.entries(shapeWords))$('shAdd').add(new Option(v,k));
 const words={B:'中心 X Y Z，宽 深 高，选填旋转角',C:'中心 X Y Z，下半径 上半径 高',E:'中心 X Y Z，半径或三轴半径',R:'起点 X Y Z，终点 X Y Z，半径',O:'中心 X Y Z，环半径 管半径，选填轴向',P:'三个顶点，各自的 X Y Z'};
 function formRole(p,id){
   const air=p.site?.startsWith('air');
   const s=initial(id,air?'air':p.site==='water'?'water':'fixed');
   if(air)s.alt=+p.site.slice(3);
   return {...s,m:p.size}
 }
 function shapePanel(raw,reset=false){
  const nextP=raw?shapeParams(raw):null,m=nextP?quickMesh(nextP):null;
  recipe=nextP;shape=m;recipeChanged=!reset;
  if(reset){indexPart=0;$('shDetails').open=false}
  const pieces=recipe?.parts?.split(';')||[],N=pieces.length,parts=$('shPart');
  indexPart=clamp(indexPart,0,Math.max(0,N-1));const item=pieces[indexPart]||'',code=item.split(' ')[0];
  const name=recipe?shapeName(recipe):'新模型',size=recipe?.size||5;
  cvShape.parentNode.dataset.kind=recipe?.kind||'empty';cvShape.hidden=!!(!recipe);$('shBlank').hidden=!!recipe;
  txt('shapeTitle',name);
  txt('shapeInfo',recipe?(N?N+' 个零件　·　':'')+m.tris.length+' 个三角面　·　'+size+' m':'低多边形　·　统一配色');
  parts.replaceChildren();pieces.forEach((p,i)=>parts.add(new Option((i+1)+'　'+shapeWords[p[0]]+'　/　'+p.split(' ')[0].slice(1),i)));
  if(N)parts.value=indexPart;else parts.add(new Option(recipe?'旧版示例':'尚未添加零件',''));
  $('shDel').disabled=!N;parts.disabled=!N;$('shBuild').disabled=!recipe;$('shSize').disabled=!recipe;
  $('shDetails').hidden=!N;$('shAdd').value='';
  txt('shTint',code.slice(1)||'—');txt('shHint',words[code[0]]||'');$('shArgs').value=item.split(' ').slice(1).join(' ');
  const colors=$('shColors');colors.replaceChildren();
  for(const [key,c]of Object.entries(pigment)){
   const b=document.createElement('button');b.style.setProperty('--c','#'+c);b.title=key;b.setAttribute('aria-label',key);b.disabled=!N;
   b.classList.toggle('on',code.slice(1)===key);b.onclick=()=>changePart(code[0]+key+' '+item.slice(item.indexOf(' ')+1));colors.append(b)
  }
  const r=$('shSize');r.step=size<1?.01:.1;r.min=.1;r.max=Math.max(20,Math.ceil(size/20)*20);r.value=size;
  txt('shM',recipe?size+' m':'—');
  txt('shStatus',!recipe?'可自由组合零件，或让 Agent 边搭建边放置。':N?'选中零件可调整配色和几何参数。放置前请确认地图位置。':'旧款模型可查看和重新放置。');
  if(reset)home();else paintShape()
 }
 function changePart(value){
   if(!recipe?.parts)return;
   const a=recipe.parts.split(';');
   if(value)a[indexPart]=value;else a.splice(indexPart,1);
   try{shapePanel(a.length?{...recipe,parts:a.join(';')}:null)}catch(e){txt('shStatus',e.message)}
 }
 $('shNew').onclick=()=>shapePanel(null,true);
 $('shDel').onclick=()=>changePart(null);
 $('shPart').onchange=e=>{indexPart=+e.target.value;shapePanel(recipe)};
 $('shAdd').onchange=e=>{
   const extra=primitives[e.target.value];if(!extra)return;
   const a=recipe?.parts?.split(';')||[];indexPart=a.length;a.push(extra);
   try{shapePanel({kind:'form',name:recipe?.name||'组合模型',size:recipe?.size||5,site:recipe?.site,parts:a.join(';')})}catch(err){txt('shStatus',err.message)}
 };
 $('shSet').onclick=()=>{if(!/[;；]/.test($('shArgs').value))changePart(recipe.parts.split(';')[indexPart].split(' ')[0]+' '+$('shArgs').value)};
 $('shSize').oninput=e=>{if(recipe)shapePanel({...recipe,size:+e.target.value})};

 function openBuild(raw){
  a.stop();a.travel.stop();setPick(false);
  if(!dialog.open)dialog.showModal();
  shapePanel(raw,true)
 }
 $('shapeOpen').onclick=()=>{if(manualDraft){openBuild(manualDraft);manualDraft=null;recipeChanged=true;txt('shStatus','已恢复刚才手动调整的造型。');return}const data=lib.get(active)?.data;const raw=data?.[0]==='!'?JSON.parse(data.slice(1)):recipe;openBuild(raw?.kind==='survey'?null:raw||null)};
 $('shapeClose').onclick=()=>dialog.close();
 dialog.onclose=()=>cycle(false);
 dialog.addEventListener('keydown',e=>{e.stopPropagation();if(e.key==='Escape')dialog.close()});
 $('shHome').onclick=home;$('shCycle').onclick=()=>cycle(!spinning);
 cvShape.onpointerdown=e=>{cycle(false);viewDrag=[e.clientX,e.clientY,orbitAngle,tilt];cvShape.setPointerCapture(e.pointerId)};
 cvShape.onpointermove=e=>{if(!viewDrag)return;orbitAngle=viewDrag[2]+(e.clientX-viewDrag[0])*.011;tilt=clamp(viewDrag[3]+(e.clientY-viewDrag[1])*.008,-.08,1.49);paintShape()};
 cvShape.onlostpointercapture=()=>viewDrag=null;
 cvShape.onwheel=e=>{e.preventDefault();mag=clamp(mag*Math.exp(-e.deltaY*.001),.54,2.4);paintShape()};
 window.addEventListener('resize',()=>{if(dialog.open)paintShape()});
 // The offline viewer and the live agent always use the same placement procedure and budget.
let lastSurvey=null;
// @include city/refine
function stockShape(raw,madeMesh){
   const p=shapeParams(raw),data='!'+JSON.stringify(p),made=files.find(f=>f.data===data);
   if(made)return made.id;
   if(files.length>=128)throw Error('已有 128 份素材，请先清理模型库。');
   const m=madeMesh||quickMesh(p),id=next++,q={id,name:shapeName(p),data,bytes:new TextEncoder().encode(data).length,settings:formRole(p,id)};
   m.low=studyMesh(m);files.push(q);lib.set(id,q);meshes.set(id,m);
   return id
 }
 function checkBuild(id,pt){
   const data=lib.get(id)?.data;
   if(data?.[0]!=='!')return;
   const p=JSON.parse(data.slice(1));
   if(p.kind==='dock')return a.travel.locate(initial(3),...pt,true).why;
   if(p.kind==='vine'||p.kind==='form'&&p.site==='land')return a.travel.locate({...initial(0),grade:40},...pt,true).why?.replace('车辆','地面模型')
 }
 $('shBuild').onclick=()=>{
   try{const id=stockShape(recipe);dialog.close();select(id);setPick(true);a.dirty();say('在地图上点选位置以放置'+shapeName(recipe)+'。')}
   catch(e){txt('shStatus',e.message)}
 };
// @include agent/session

 const input=$('assetInput');
 $('assetOpen').onclick=()=>{setPick(false);input.click()};
 input.onchange=async()=>{
  const f=input.files[0];input.value='';if(!f)return;
  if(f.size>5*1024*1024){say('单件上限 5 MiB。',true);return}
  $('assetOpen').disabled=true;
  try{
   const raw=await f.arrayBuffer(),data=await localMeshData(raw),old=files.find(t=>sameMesh(t,data,raw));
   if(old){select(old.id);say('已选中库中的同一模型。');return}
   if(files.reduce((n,b)=>n+(b.bytes||b.data.length*.75),0)+f.size>12*1024*1024){say('导入模型合计上限 12 MiB。',true);return}
   if(files.length>=128){say('本页最多保留 128 份模型素材。',true);return}
   const m=staticMesh(raw,f.name);m.low=studyMesh(m);
   const id=next++,item={name:f.name,data,id,bytes:raw.byteLength,settings:{...initial(id),m:clamp(+m.extent.toFixed(2),.1,5000)}};
   files.push(item);lib.set(id,item);meshes.set(id,m);advanced=false;select(id);a.dirty();ui.scrollTop=0
  }catch(e){say(e instanceof RangeError||e instanceof SyntaxError||e instanceof TypeError?'模型格式有误，请使用静态 GLB 2.0 或 OBJ。':e.message,true)}finally{$('assetOpen').disabled=false}
 };
 list.onchange=()=>select(+list.value);
 [...$('asKinds').children].forEach((e,i)=>e.onclick=()=>select(i));
 [...$('asRoles').children].forEach((e,i)=>e.onclick=()=>envType(roles[i]));
 $('asEnv').onchange=e=>envType(e.target.value);
 function flightSettings(msl){return {amsl:msl,alt:msl?Math.min(20000,Math.ceil(Math.max(0,max))+initial(4).alt):initial(4).alt}}
 $('asReference').onchange=e=>change(flightSettings(e.target.value==='msl'));
 $('asSkySimple').children[0].onclick=()=>change({amsl:false,alt:0});
 $('asSkySimple').children[1].onclick=()=>{if(!value.alt||value.amsl)change(flightSettings(false))};

 $('asEasy').onclick=$('asAdvanced').onclick=e=>{advanced=e.currentTarget.id==='asAdvanced';update();if(!pick)hint()};
 placed.onchange=()=>{const j=+placed.value;select(j<0?active:items[j].id,j)};
 $('assetDrop').onclick=()=>{
  if(active<5||items.some(q=>q.id===active)||a.travel?.uses(active))return;
  files.splice(files.findIndex(f=>f.id===active),1);meshes.delete(active);lib.delete(active);tiles.clear();
  select(files.at(-1)?.id??0);a.dirty();say('已从本页模型库移除。')
 };
 function del(i){
  if(i<0||items[i]?.locked||a.travel?.usesItem(items[i]?.uid))return;
  items.splice(i,1);select(active);a.dirty();a.redraw()
 }
 $('asDelete').onclick=()=>del(selected);$('asUndo').onclick=()=>del(items.length-1);
 $('asAdd').onclick=()=>setPick(!pick||move);$('asMove').onclick=()=>setPick(!move,true);
 $('asFind').onclick=()=>{const q=current();if(!q)return;setPick(false);a.scene.locateUser(a.point(q.u*(a.nx-1),q.v*(a.ny-1)),q)};
 $('asLink').onclick=()=>{
   if(current()?.locked)return;
   if(value.env==='air'&&!value.alt){say('飞行需要大于 0 的离地高度。',true);return}
   a.travel.prepare({...value},current())
 };
 for(const [key,k]of [['Meters','m'],['Speed','speed'],['Grade','grade'],['Alt','alt']]){
  const f=$('as'+key);f.onchange=()=>{
   if(!f.value||!Number.isFinite(f.valueAsNumber)){update();return}
   change({[k]:clamp(k==='m'?Math.round(f.valueAsNumber*100)/100:Math.round(f.valueAsNumber),+f.min,+f.max)})
  }
 }
 $('asAngle').oninput=e=>{orbit=0;change({angle:+e.target.value})};
 $('asClose').onclick=()=>show(false);$('asSave').onclick=a.save;
 a.stage.addEventListener('pointerdown',e=>{orig=pick&&e.button===0&&e.isPrimary?[e.clientX,e.clientY,e.pointerId]:null},true);
 a.stage.addEventListener('pointercancel',()=>orig=null,true);
 a.stage.addEventListener('pointerup',e=>{
   const start=orig;orig=null;
   if(!pick||!start||transition||e.pointerId!==start[2]||Math.hypot(e.clientX-start[0],e.clientY-start[1])>4)return;
   const pt=a.hit(e.clientX,e.clientY),fail=s=>{document.body.classList.remove('folded');say(s,true)};
   if(!pt){fail('请在地图表面点选位置。');return}
   const why=checkBuild(value.id,pt);if(why){fail(why);return}
   const r=a.travel.locate(value,...pt,true);
   if(r.why){fail(r.why+'，请重新选点。');return}
   if(move&&current()?.locked)return;
   if(!move&&(items.length>=120||items.reduce((n,q)=>n+cost(q.id),cost(active))>36000)){fail('已达轻量场景上限，请精简或移除部分模型。');return}
   const j=move?selected:items.length;
   items[j]={...(move?current():{}),...value,u:pt[0]/(a.nx-1),v:pt[1]/(a.ny-1),uid:move?current().uid:++serial};
   select(active,j);a.dirty()
 },true);
  const card=$('unitCard'),pic=$('umPicture');
 let chosen=null,relocating=false,grab=null,roll=0,pitch=.44,zoomPic=1,press;
 const meters=$('umMeters'),sizer=$('umSizer'),sizePanel=$('umScale'),sizeReset=$('umResetSize');
 function sizeItem(){
  const q=chosen?.obj;
  return q&&!relocating&&!chosen.key&&!chosen.fleet&&q===items[chosen.j]&&!q.locked&&!a.travel.usesItem(q.uid)?q:null
 }
 function showSize(){
  const q=sizeItem();sizePanel.hidden=!q;
  if(!q)return;
  meters.value=q.m;sizer.value=Math.round(1000*Math.log10(q.m));sizer.setAttribute('aria-valuetext',q.m+' 米');
  sizeReset.disabled=!(q.originalM>=.1&&q.originalM<=5000&&q.m!==q.originalM)
 }
 function setSize(n){
  const q=sizeItem();
  if(q&&Number.isFinite(n)&&n>0){
   const m=clamp(Math.round(n*100)/100,.1,5000),old=q.m;
   if(m!==old){
    if(current()!==q)select(q.id,chosen.j);
    if(current()===q&&change({m})){
     if(!(q.originalM>=.1&&q.originalM<=5000))q.originalM=old;
     txt('umTip','已等比调整。另存网页可保留尺寸。');refresh()
    }
   }
  }
  showSize()
 }
 sizer.oninput=()=>setSize(10**(+sizer.value/1000));
 meters.onchange=()=>setSize(meters.valueAsNumber);
 meters.onkeydown=e=>{e.stopPropagation();if(e.key==='Enter')meters.blur();if(e.key==='Escape'){showSize();meters.blur()}};
 sizer.onkeydown=e=>e.stopPropagation();
 sizeReset.onclick=()=>setSize(sizeItem()?.originalM);
 function endLook(){
  chosen=press=grab=null;relocating=false;card.hidden=true;$('umInfo').disabled=false;card.classList.remove('wide','moving');document.body.classList.remove('unitMoving')
 }
 function viewModel(){
  if(!chosen)return;
  const {s,key}=chosen,g=pic.getContext('2d'),cam={s:.45,c:Math.sqrt(1-.45*.45),se:Math.sin(pitch),ce:Math.cos(pitch)};
  g.clearRect(0,0,920,530);
  const h=key ? .1 : (meshes.get(s.id)?.h??(s.id===4?.3:.42)),r=Math.min(625,425/(h*cam.ce+.72))*zoomPic;
  const y=key?333:260+h*r*cam.ce*.46;
  g.fillStyle='#1b42731a';g.beginPath();g.ellipse(460,y+10,r*.43,r*.1,0,0,Math.PI*2);g.fill();
  if(s.shell){a.scene.previewBody(g,s,roll,pitch,zoomPic);return}
  if(key)a.props.preview(g,key,cam,460,y,roll,520*zoomPic);
  else paint(g,cam,s,460,y,roll,r,0)
 }
 function cameraLabel(){
  if(!chosen)return;
  txt('umSpin',spin?'暂停环绕':'继续环绕');
  $('umSpin').disabled=relocating;
  if(chosen.fleet)a.travel?.barUpdate()
 }
 function look(h){
  if(!h||document.body.classList.contains('clean'))return;
  const [j,,,,s,pos,manual]=h,key=j==='roof'?s.id:typeof j==='string'?j:null;
  const fleet=j<0?~j+1:0,obj=key?manual:items[j]===s?s:null;
  if(!key&&!fleet&&!obj)return;
  const rawLabel=s.shell?'建筑轮廓 · '+s.z.toFixed(1)+' m':key?a.props.names.get(key)||'地图设施':s.label||idName(s.id);
  const label=fleet&&/\.(glb|obj|stl|gltf)$/i.test(rawLabel)?s.env==='air'?'飞机':s.env==='water'?'船':'车':rawLabel;
  chosen={j,s,key,fleet,obj,pos,h};roll=0;pitch=.42;zoomPic=1;
  card.classList.remove('wide','moving');card.hidden=false;$('umInfo').disabled=false;
  txt('umName',label+(fleet?' · '+fleet+' 号':''));txt('umInfo','查看大图');
  const linked=obj?.uid&&a.travel.usesItem(obj.uid);
  txt('umMove',fleet?'暂停行进':linked?'已绑定':'移位');
  $('umMove').disabled=!!obj?.locked||!!linked||(!fleet&&!obj);
  txt('umTip',s.shell?['图源标注的高度，立面为示意。','按图源层数估算高度，立面为示意。','高度与立面为示意。'][s.shell.src]:obj?.locked?'已锁定，请先在对象管理中解锁。':fleet?'拖动底部进度条可调整队伍位置。':linked?'需先在路线中解除绑定。':!obj?'地图原有要素，仅供查看。':'拖动预览旋转，点击放大。');
  showSize();cameraLabel();viewModel();
  if(fleet)a.travel.openBar()
 }
 function widen(){
  if(!chosen||relocating)return;
  const big=card.classList.toggle('wide');txt('umInfo',big?'缩小预览':'查看大图');
  if(big&&spin)$('spin').click();
  viewModel()
 }
 pic.onpointerdown=e=>{pic.setPointerCapture(e.pointerId);grab=[e.clientX,e.clientY,roll,pitch]};
 pic.onpointermove=e=>{if(!grab)return;roll=grab[2]+(e.clientX-grab[0])*.012;pitch=clamp(grab[3]+(e.clientY-grab[1])*.009,-.18,1.41);viewModel()};
 pic.onpointerup=e=>{if(grab&&Math.hypot(e.clientX-grab[0],e.clientY-grab[1])<5)widen();grab=null};
 pic.onpointercancel=()=>grab=null;
 pic.onwheel=e=>{e.preventDefault();zoomPic=clamp(zoomPic*Math.exp(-e.deltaY*.001),.54,2.7);viewModel()};
 pic.onkeydown=e=>{if(e.key==='Enter')widen()};
 $('umInfo').onclick=widen;
 $('umClose').onclick=()=>{if(card.classList.contains('wide')){widen();return}a.stop();endLook();a.travel.barUpdate();refresh()};
 $('umSpin').onclick=()=>{
  if(!chosen)return;
  if(!unitView){const keep=chosen.h;const [j,,,,s,xyz]=keep;
   watchUnit(j<0?()=>a.travel.unitPoint(~j,s):()=>xyz,j<0?-j:0,j==='roof'?s:null);
   look(keep)
  }else $('spin').click();
  cameraLabel()
 };
 function movingHere(v){
   if(!chosen)return;
   relocating=v;press=null;
   card.classList.toggle('moving',v);card.classList.remove('wide');document.body.classList.toggle('unitMoving',v);
   txt('umMove',v?'取消移位':'移位');txt('umInfo','查看大图');$('umInfo').disabled=v;
   txt('umTip',v?'在地图上点选新位置，Esc 取消。':'已取消移位。');cameraLabel()
 }
 $('umMove').onclick=()=>{
   if(!chosen)return;
   if(chosen.fleet){a.travel.toggle();a.travel.openBar();return}
   if(!chosen.obj||chosen.obj.locked)return;
   if(!relocating){if(unitView)unitView.start=0;a.stop(true);a.travel.stop()}
   movingHere(!relocating)
 };
 function relocate(e){
  const pt=a.hit(e.clientX,e.clientY),fail=s=>txt('umTip',s);
  if(!pt)return fail('请点在地图表面，或按 Esc 取消。');
  const {j,obj:q,key,h}=chosen;
  if(!q||q.locked)return fail('该模型已锁定。');
  if(key){
   if(!a.props.snapshot().includes(q))return endLook();
   if(q.id==='airport'){
    const p=a.point(...pt),c=Math.cos(q.angle*rad),s=Math.sin(q.angle*rad);
    for(const u of [-500,500])for(const w of [110,140])if(Math.abs(p[0]+u*c-w*s)>D.size[0]/2||Math.abs(p[1]+u*s+w*c)>D.size[1]/2)return fail('跑道超出地图范围。')
   }
   q.x=pt[0];q.z=pt[1];h[5]=a.point(...pt)
  }else{
   if(items[j]!==q||a.travel.usesItem(q.uid))return endLook();
   const test=reposition(q,pt);
   if(test.why)return fail(test.why);
   h[5]=test.p
  }
  a.dirty();movingHere(false);a.stop();look(h);txt('umTip','已移位 · 可另存网页保留修改。');a.redraw();refresh()
 }
 a.stage.addEventListener('pointerdown',e=>{
  if(!relocating||!e.isPrimary||e.button!==0)return;
  e.stopImmediatePropagation();a.stage.setPointerCapture(e.pointerId);press=e.pointerId
 },true);
 a.stage.addEventListener('pointerup',e=>{
  if(!relocating||press!==e.pointerId)return;
  e.stopImmediatePropagation();press=null;relocate(e)
 },true);
 a.stage.addEventListener('pointercancel',()=>press=null,true);
 window.addEventListener('keydown',e=>{
  if(e.key!=='Escape'||!chosen||document.querySelector('dialog[open]'))return;
  e.preventDefault();e.stopImmediatePropagation();
  if(relocating)movingHere(false);else $('umClose').click()
 },true);
 // The map, the property sheet and touch gestures share the same picking path.
 let down,lastTap,timer;
 function cancel(){down=lastTap=null;clearTimeout(timer)}
 function allow(){
  return !pick&&!transition&&!document.body.classList.contains("inClass")&&!a.stage.classList.contains('picking')&&!document.body.matches('.inking,.propPick,.penLock,.editingNodes')&&!$('info').open
 }
 function toggleExtras(show){
   const targets=items.filter(q=>q.decoration&&!q.locked&&!a.travel.usesItem(q.uid)&&!!q.hidden===show);
   targets.forEach(q=>q.hidden=!show);
   if(targets.length){a.dirty();a.redraw();refresh()}
   return targets.length
 }
 function reposition(q,pt,simple=false){
   if(!pt||!items.includes(q)||q.locked||a.travel.usesItem(q.uid))return {why:'该物件已锁定或在使用中。'};
   if(simple&&D.sandbox){
     if(meshes.get(q.id)?.kit==='轨')return {why:'轨道是固定的。'};
     if(q.env==='fixed'){
       const land=a.travel.locate({...initial(0),grade:90},...pt,true);
       if(land.why)return {why:land.why.replace("车辆","地面物件")};
       const u=pt[0]/(a.nx-1),v=pt[1]/(a.ny-1),w=D.size[0],h=D.size[1];
       if(Math.min(u*w,(1-u)*w,v*h,(1-v)*h)<.22*q.m)return {why:'位置过于靠近边缘。'};
       const taken=items.some(k=>k!==q&&!k.hidden&&k.env==="fixed"&&meshes.get(k.id)?.kit!=="轨"&&
          Math.hypot((u-k.u)*w,(v-k.v)*h)<.24*(k.m+q.m));
       if(taken)return {why:'这里已有其他物件。'}
     }
   }
   const why=typeof checkBuild==='function'&&checkBuild(q.id,pt);
   if(why)return {why};
   const test=a.travel.locate(q,...pt,true);
   if(!test.why){q.u=pt[0]/(a.nx-1);q.v=pt[1]/(a.ny-1)}
   return test
 }
 function modelAt(e){
  const near=depthPass.at(e.clientX,e.clientY);
  if(near)return near;
  if(depthPass.active()){
   const reach=e.pointerType==='touch'?14:5;
   for(let r=2;r<=reach;r+=2)for(let i=0;i<12;i++){
    const hit=depthPass.at(e.clientX+r*Math.cos(i*Math.PI/6),e.clientY+r*Math.sin(i*Math.PI/6));
    if(hit&&hit[0]!=='roof')return hit
   }
   return null
  }
  for(const arr of [fleet,hits,scenery])for(let i=arr.length-1;i>=0;i--){
    const h=arr[i],r=Math.max(e.pointerType==='touch'?16:9,h[3]);
    if(Math.hypot(e.clientX-h[1],e.clientY-h[2]+h[3]*.21)<=r)return h
  }
  return a.scene.roofAt(e.clientX,e.clientY)
 }
 document.addEventListener('pointerdown',e=>{if(!a.stage.contains(e.target))cancel()},true);
 for(const event of ['wheel','pointercancel'])a.stage.addEventListener(event,cancel,true);
 addEventListener('blur',cancel);
 addEventListener('keydown',cancel,true);
 a.stage.addEventListener('pointerdown',e=>{
   if(!allow()||e.button!==0||!e.isPrimary||contacts.size){cancel();return}
   const x=e.clientX,y=e.clientY,h=modelAt(e);
   const pair=lastTap&&performance.now()-lastTap.time<420&&Math.hypot(x-lastTap.x,y-lastTap.y)<(e.pointerType==='touch'?25:13);
   const hit=pair&&lastTap.hit[0]<0?lastTap.hit:h;
   const twice=pair&&hit&&hit[0]===lastTap.hit[0]&&hit[4]===lastTap.hit[4]&&hit[6]===lastTap.hit[6];
   cancel();if(hit)down={x,y,hit,twice,id:e.pointerId}
 },true);
 a.stage.addEventListener('pointermove',e=>{
   if(down&&Math.hypot(e.clientX-down.x,e.clientY-down.y)>5)cancel()
 },true);
 a.stage.addEventListener('pointerup',e=>{
   const q=down;down=null;
   if(!q||e.pointerId!==q.id||!allow()||Math.hypot(e.clientX-q.x,e.clientY-q.y)>5)return;
   const [j,,,,s,pos]=q.hit;
   if(q.twice){
     if(j<0&&!a.travel.switchLine(s))return;
     const point=j<0?()=>a.travel.unitPoint(~j,s):()=>pos;
     if(!point())return;
     a.close();if(items[j]===s)select(s.id,j);watchUnit(point,j<0?-j:0,j==='roof'?s:null);look(q.hit);return
   }
   lastTap=q;lastTap.time=performance.now();
   if(j<0||items[j]!==s||document.body.classList.contains('clean')||
      (ui.hidden&&document.querySelector('#desk:not([hidden]),#propBox:not([hidden]),#markbox:not([hidden]),#tripBox:not([hidden]),.sheet:not([hidden])')))return;
   timer=setTimeout(()=>{
    if(!allow()||items[j]!==s||a.travel.driving(s.uid))return;
    if(ui.hidden){a.close();show(true)}
    document.body.classList.remove('folded');select(s.id,j)
   },425)
 },true);
 function snapshot(){
  return {version:2,active,items,files,stock:Object.fromEntries(names.map((_,i)=>[i,lib.get(i).settings]).filter(q=>q[1]))}
 }
 function install(pack,empty){
   for(const [f,m] of pack.lib){files.push(f);lib.set(f.id,f);meshes.set(f.id,m);next=Math.max(next,f.id+1)}
   for(const q of pack.models){items.push(q);serial=Math.max(serial,q.uid)}
   if(empty){for(const [id,s]of pack.stock)lib.get(id).settings=s;select(pack.active)}
   else sync()
 }
 return {modelAt,reposition,toggleExtras,boundItems:()=>items,areaBox:()=>a.region?.read(),seedSurvey,actorMesh:(id,lite)=>{const m=meshes.get(id);return lite&&m?.low?m.low:m},rollback:assetRollback,selectedId:()=>current()?.uid,look,endLook,cameraLabel,show,draw,drawOne,fleet,scenery,spec,idName,snapshot,files,cost,install,edit:j=>{show(true);select(items[j].id,j)},count:()=>items.length,heading:()=>value.angle}
}

// Normalised ground geometry uses the same projection and scale as the terrain.
let localPivot=null,paperIndex=-1,waterClip=null;
const choices=[];
// Keep the short on-map credit tied to the current surface. The sources
// drawer and layer details hold full supplied titles and URLs.
let groundOrigin=null,creditKey='';
