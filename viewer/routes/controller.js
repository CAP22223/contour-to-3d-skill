function setupTrips(a){
 const store=a.store||{};
 const stage=a.stage,ui=$('tripBox'),pre=$('trPreview').querySelectorAll('path'),cv=$('trVehicles'),g=cv.getContext('2d');
 const norm=(v,min,max)=>Math.max(min,Math.min(max,v)),dist=(x,z)=>Math.hypot(x,z);
 const water=[],raster=a.mask,ok=!!raster?.dry;
 let waterState=ok?'dry':raster?.layers?.length?'loading':'absent';
 let pen=false,collecting=null,flash=0,last=0,frame=0,playing=false,step=0,total=0,points=[],live=0,active=-1,page='edit',peak=0;
 const make=(n)=>({name:'路线 '+n,legs:[],object:-1,speed:45,rate:1,count:1,gap:120,grade:18,at:0});
 let profiles=store.version===2?store.trips:(store.trips||[]).map((t,i)=>({...t,rate:1,name:'旧路线 '+(i+1),object:i,at:0})).filter(t=>t.legs.length);
 if(!profiles?.length)profiles=[make(1)];
 let idx=norm(store.version===2?store.index||0:0,0,profiles.length-1),counter=store.counter||profiles.length;
 const profile=()=>profiles[idx];
// Road centreline routing. Coordinates must be shared vertices; no inferred turns at line crossings.
const roadPen=(()=>{
 let index=null;
 const W=D.size[0],H=D.size[1],X=a.nx-1,Y=a.ny-1,R=65535,wx=W/R,hy=H/R;
 const lines=a.scene.roadData;
 const key=(x,y)=>y*65536+x, pos=k=>[(k&65535)*wx,(k>>>16)*hy];
 const grid=([x,y])=>[norm(x*X/W,0,X),norm(y*Y/H,0,Y)];
 const metre=([x,y])=>[x*W/X,y*H/Y];
 const delta=(p,q)=>dist(p[0]-q[0],p[1]-q[1]);
 const fail=(why,p)=>{throw Object.assign(new Error(why),{p})};
 const missing='地图缺少道路中心线，请补充同一区域的配准路网';
 function network(){
  if(index)return index;
  if(!lines?.length)fail(missing);
  const n=lines.reduce((s,r)=>s+(r.length-3)/2,0);
  if(!n||n>240000||Math.max(wx,hy)>8)fail('路网过大或坐标精度不足，请裁切到目标区域');
  const cell=Math.max(48,Math.max(W,H)/512),cells=new Map(),head=new Map(),e=new Uint32Array(n*2),next=new Int32Array(n*2);
  let cursor=0,refs=0;
  function link(x,y){next[cursor]=head.get(x)??-1;head.set(x,cursor);e[cursor++]=y}
  for(const row of lines){
   for(let j=3;j<row.length;j+=2){
    const s=key(row[j-2],row[j-1]),t=key(row[j],row[j+1]);if(s===t)continue;
    const id=cursor;link(s,t);link(t,s);
    const [x,y]=pos(s),[u,v]=pos(t),steps=Math.max(1,Math.ceil(Math.max(Math.abs(u-x),Math.abs(v-y))*2/cell));
    let prev=-1;
    for(let h=0;h<=steps;h++){
     const k=Math.floor((x+(u-x)*h/steps)/cell)+1024*Math.floor((y+(v-y)*h/steps)/cell);
     if(k===prev)continue;
     if(++refs>1200000)fail('路网跨度过大，请使用更小范围');
     let arr=cells.get(k);if(!arr)cells.set(k,arr=[]);
     arr.push(id);prev=k
    }
   }
  }
  return index={cell,cells,head,e,next}
 }
 // Orthogonal projection onto a real segment. A small hysteresis keeps a steady stroke on parallel roads.
 function near(q,old=null,range=24){
  const {cell,cells,e}=network(),p=metre(q),gx=Math.floor(p[0]/cell),gy=Math.floor(p[1]/cell);
  let best=null,hold=null;
  for(let z=gy-1;z<=gy+1;z++)for(let x=gx-1;x<=gx+1;x++){
   const rows=cells.get(x+z*1024);if(!rows)continue;
   for(const id of rows){
    const u=e[id],v=e[id+1],s=pos(u),t=pos(v),dx=t[0]-s[0],dy=t[1]-s[1];
    const f=norm(((p[0]-s[0])*dx+(p[1]-s[1])*dy)/(dx*dx+dy*dy),0,1);
    const hit=[s[0]+f*dx,s[1]+f*dy],d=delta(hit,p);
    if(d>range)continue;
    if(old?.id===id&&f>0&&f<1)hold={u,v,id,p:hit,d};
    if(!best||d<best.d-1e-7)best={u,v,id,p:hit,d}
   }
  }
  if(!best)fail('附近 '+range+' 米内没有可吸附的道路，请靠近道路落笔',q);
  return hold&&hold.d<=best.d+1.6?hold:best
 }
 // A bounded A* search between projections. Endpoints on a single edge need no graph search.
 function join(l,r){
  if(l.id===r.id)return [r.p];
  const {head,next,e}=index,straight=delta(l.p,r.p),cap=Math.min(40000,straight*2.6+36);
  let best=Infinity,last=null,walks=0;
  const seen=new Map(),heap=[];
  function add(k,g,prev){
   if(g>cap||g>=(seen.get(k)?.g??Infinity)-1e-7)return;
   const h=delta(pos(k),r.p),score=g+h;
   if(score>cap||score>=best)return;
   const n={k,g,score,prev};seen.set(k,n);
   if(k===r.u||k===r.v){last=n;best=score;return}
   let i=heap.length;
   while(i){const b=(i-1)>>1;if(heap[b].score<=score)break;heap[i]=heap[b];i=b}
   heap[i]=n
  }
  for(const k of [l.u,l.v])add(k,delta(l.p,pos(k)),null);
  while(heap.length&&heap[0].score<best){
   if(++walks>10000)fail('路网分支过多，请分段绘制',grid(r.p));
   const cur=heap[0],tail=heap.pop();
   if(heap.length){
    let i=0;
    while(i*2+1<heap.length){
     let child=i*2+1;if(child+1<heap.length&&heap[child+1].score<heap[child].score)child++;
     if(heap[child].score>=tail.score)break;heap[i]=heap[child];i=child
    }
    heap[i]=tail
   }
   if(seen.get(cur.k)!==cur)continue;
   const p=pos(cur.k);
   for(let j=head.get(cur.k);j>=0;j=next[j])add(e[j],cur.g+delta(p,pos(e[j])),cur)
  }
  if(!last)fail('道路未连通或绕行过远，请沿路补点',grid(r.p));
  const path=[r.p];for(let n=last;n;n=n.prev)path.push(pos(n.k));
  return path.reverse()
 }
 function extend(b,pt,drag){
  const l=b.last,r=near(pt,drag?l:null),chain=l?join(l,r):[r.p],add=[];
  let p=l?.p;
  for(const q of chain){
   if(!p||delta(p,q)>1e-6){add.push(grid(q));p=q}
  }
  if(b.xy.length+add.length>12000)fail('笔迹过长，请松开画笔分段续画',pt);
  b.last=r;return add
 }
 function fit(legs){
  const b={xy:[]},out=[];let n=0;
  for(const leg of legs){
   b.xy=[];
   for(const p of leg){
    const pts=extend(b,p,false);
    if((n+=pts.length)>35000)fail('路线过长，请缩小范围');
    b.xy.push(...pts)
   }
   if(b.xy.length)out.push(b.xy)
  }
  return out
 }
 function movement(t,legs){
  const s=t.pending||t.style;
  if(s&&s.env!=='land')fail('严格沿道路仅用于陆行载具');
  if(!legs.length)return;
  if(s?.uid&&delta(metre(legs[0][0]),[s.u*W,s.v*H])>3)fail('起点偏离模型超过 3 米，请先把模型移到道路上');
  const result=testRoute({...t,object:0,style:{env:'land'},grade:s?.grade??t.grade,legs});
  if(result.why)fail(result.why,result.p)
 }
 function penPt(b,pt){
  if(b.error)return;
  try{
   if(!b.last){const start=profile().legs.at(-1)?.at(-1);if(start)b.last=near(start)}
   const prev=b.last,part=extend(b,pt,!!b.xy.length);
   if(!part.length)return;
   const t=profile(),s=t.pending||t.style;
   const test=testRoute({...t,object:0,style:{env:'land'},grade:s?.grade??t.grade,legs:[prev?[grid(prev.p),...part]:part]});
   if(test.why)fail(test.why,test.p);
   b.xy.push(...part);
   for(const q of part)b.preview+=(b.preview?'L':'M')+nodeXY(q).slice(0,2).join(' ');
   pre[2].setAttribute('d',b.preview);
   if(!prev)pre[2].setAttribute('d',b.preview+'l.1 .1')
  }catch(e){b.error=e;status(e.message,true)}
 }
 const btn=$('trRoad');
 function sync(t){
  const on=!!t.snapRoad,s=t.pending||t.style;
  btn.setAttribute('aria-pressed',String(on));btn.classList.toggle('on',on);
  btn.textContent=on?'✓ 严格沿道路':'严格沿道路';
  btn.disabled=!!(t.locked||t.hidden||!on&&(!lines?.length||s&&s.env!=='land'));
  btn.title=!lines?.length?missing:s&&s.env!=='land'?'仅限陆行载具':on?'关闭后保留已有线形，恢复自由绘制':'按本图中心线吸附当前路线，限 24 米内，非导航';
  if(btn.disabled&&!on&&!lines?.length)btn.textContent='无道路数据'
 }
 btn.onclick=()=>{
  const t=profile();if(btn.disabled||collecting)return;
  const old=!!t.snapRoad;
  nodesOff();stop();
  try{
   let legs=t.legs;
   if(!old){network();legs=fit(legs);movement(t,legs);if(total&&!testRoute({...t,legs}).total)fail('吸附后线路长度为零')}
   t.snapRoad=!old;
   if(!old&&legs.length){
    if(!replace(legs,true,true)){t.snapRoad=old;refresh();return}
   }else{a.dirty();refresh()}
   drawMode(true);hint()
  }catch(e){t.snapRoad=old;refresh();reject({why:e.message,p:e.p})}
 };
 return {sync,fit,movement,penPt}
})();

 const status=(s,bad=false)=>{$('trNote').textContent=s;$('trNote').style.color=bad?'#a03620':'#365270'};
 function snapshot(){profile().at=step;return{version:2,index:idx,counter,trips:profiles,parallel,plan:timetable.data()}}
 function current(){const t=profile();return {speed:timetable.kmh(),rate:timetable.dial(),mps:timetable.kmh()*timetable.dial()/3.6,gap:t.gap,n:t.count,legs:t.legs.length,playing,total,step,live,waterState,active,idx,peak,pen,page,env:active>=0?role():null,style:profile().style,head:points.length?sample(step)[0]:null}}
 const name=(v)=>v>=1000?(v/1000).toFixed(3)+' km':v.toFixed(1)+' m';
// Secondary lines reuse one canvas and the primary clock. Geometry is prepared only when enabled.
let resetPeersAfter=true,extra=[],parallel=!!store.parallel;
const morePath=document.createElementNS('http://www.w3.org/2000/svg','path');
morePath.setAttribute('stroke','#108678');morePath.setAttribute('stroke-width','3.1');pre[0].parentNode.insertBefore(morePath,pre[0]);
const canJoin=t=>!!(t.style&&t.object>=0&&!t.hidden&&t.legs.length&&readyFor(t.style));
function resetPeers(){
 extra=[];morePath.removeAttribute('d');
 if(!parallel||!canJoin(profile())||!total)return;
 let used=points.length;
 for(const t of profiles){
  if(t===profile()||!canJoin(t))continue;
  const q=testRoute(t);if(q.why||!q.total)continue;
  used+=q.points.length;
  if(used>140000){extra=[];parallel=false;status('路线过密，请减少采样点后并行。',true);return}
  t.at=norm(t.at||0,0,q.total);extra.push({t,total:q.total,points:q.points})
 }
}
function lineButtons(){
 const count=profiles.filter(canJoin).length,btn=$('mbLines'),switcher=$('mbSwitch');
 $('trAll').hidden=btn.hidden=count<2||!canJoin(profile());
 for(const el of [btn,$('trAll')]){
  el.setAttribute('aria-pressed',String(parallel));el.textContent=parallel?'并行 '+(1+extra.length):'多线'
 }
 switcher.hidden=!extra.length;$('mbName').hidden=!!extra.length;
 if(!switcher.hidden){
  const key=profiles.map(t=>canJoin(t)?t.name:'').join('|');
  if(switcher.dataset.key!==key){
    switcher.replaceChildren();switcher.dataset.key=key;
    profiles.forEach((t,i)=>{if(canJoin(t))switcher.add(new Option(t.name,String(i)))})
  }
  switcher.value=idx
 }
 const b=$('mbPlay');b.title=extra.length?'一起暂停或继续 · 当前路线调速':'空格暂停或继续';
 $('mbZero').title=extra.length?'全部回到起点':'回到起点'
}
function changeGroup(){
 if(timetable.engaged())return;
 if(unitView?.fleet>0)a.stop();
 if(playing)advance(performance.now());
 parallel=!parallel;resetPeers();refresh();redraw();a.redraw();a.dirty();
 if(!parallel&&step>=total)stop(false)
}
$('mbLines').onclick=$('trAll').onclick=changeGroup;
function switchLine(style){
 if(profile().style===style)return true;
 const other=extra.find(q=>q.t.style===style);if(!other)return false;
 if(playing)advance(performance.now());
 if(unitView?.fleet)a.stop();
 profile().at=step;idx=profiles.indexOf(other.t);active=other.t.object;
 points=other.points;total=other.total;step=other.t.at;peak=testRoute(other.t).peak;
 resetPeers();list();refresh();redraw();a.redraw();return true
}
$('mbSwitch').onchange=()=>switchLine(profiles[+$('mbSwitch').value].style);
function peerLines(){
 if(!extra.length)return;
 let d='';
 for(const q of extra){
  let prev;
  for(const p of q.points){
   const [x,y]=a.proj(p.xyz);
   if(prev&&p!==q.points.at(-1)&&Math.abs(x-prev[0])+Math.abs(y-prev[1])<1.4)continue;
   d+=(prev?'L':'M')+x.toFixed(1)+' '+y.toFixed(1);prev=[x,y]
  }
 }
 morePath.setAttribute('d',d)
}
function allDone(){return timetable.on()?timetable.done():step>=total&&extra.every(q=>q.t.at>=q.total)}
function rewindAll(){
 if(timetable.on()){timetable.zero();return}
 step=profile().at=0;
 for(const q of extra)q.t.at=0
}
function returnToRun(){
 if(!playing){a.close();a.stop();expanded=true;collapsed=false}
 mainPause()
}
$('mbEdit').onclick=()=>{stop();a.stop();a.close();show(true,'fleet')};
function tripRollback(m){
 nodesOff();stop();profiles=m.trips;idx=m.index;counter=m.counter;parallel=!!m.parallel;timetable.reload(m.plan);
 step=profile().at||0;change(idx)
}
 // Nodes live in original grid coordinates. Only visible handles are sent to SVG.
const knotLayer=document.createElementNS('http://www.w3.org/2000/svg','g');
$('trPreview').appendChild(knotLayer);
let editNodes=false,selectedNode=-1,draftLine=null,grabId=-1,replaceFrom=-1,replaceEnd=-1,localStroke=null,hover=null;
function nodesOff(){
 editNodes=false;grabId=selectedNode=replaceFrom=replaceEnd=-1;draftLine=localStroke=hover=null;
 knotLayer.replaceChildren();$('trNodes').setAttribute('aria-pressed','false');
 $('trLocal').hidden=true;$('trNodes').textContent='编辑节点';pre[2].removeAttribute('d');document.body.classList.remove('editingNodes')
}
function nodeXY(pt){return a.proj(a.point(...pt))}
function markNodes(){
 if(!editNodes||!a.ready())return;
 const src=draftLine||profile().legs.flat(),pt=src.map(nodeXY),first=replaceFrom,last=replaceEnd;
 const path=[],sel=[],limit=Math.max(1,Math.ceil(pt.length/320));
 let prev=null,trace='';
 for(let j=0;j<pt.length;j++){
  const [x,y]=pt[j],ch=j===selectedNode||j===first||j===last;
  if(draftLine)trace+=(j?'L':'M')+x+' '+y;
  if(!ch&&j!==pt.length-1&&(j%limit||prev&&dist(x-prev[0],y-prev[1])<12))continue;
  prev=pt[j];if(x<0||x>innerWidth||y<0||y>innerHeight)continue;
  (ch?sel:path).push('M'+x.toFixed(1)+' '+y.toFixed(1)+'h.1')
 }
 if(localStroke)trace=[src[first],...localStroke,src[last]].map((v,i)=>(i?'L':'M')+nodeXY(v).join(' ')).join('');
 pre[2].setAttribute('d',trace);
 knotLayer.replaceChildren();
 for(const [s,c,w]of [[path,'white',12],[path,'#2469d8',7],[sel,'white',16],[sel,'#ea6525',11]]){
  const el=document.createElementNS(knotLayer.namespaceURI,'path');el.setAttribute('d',s.join(''));el.setAttribute('stroke',c);el.setAttribute('stroke-width',w);el.setAttribute('stroke-linecap','round');knotLayer.appendChild(el)
 }
 $('trDelNode').disabled=selectedNode<0||src.length<=2||first>=0;
 $('trPatch').textContent=first>=0?'取消重画':'局部重画';
 $('trPatch').disabled=first<0&&selectedNode<0
}
function nearestNode(src,x,y){
 let best=17,index=-1,near=11,insert=-1,prev;
 src.forEach((v,i)=>{
  const pt=nodeXY(v),dx=x-pt[0],dy=y-pt[1],d=dist(dx,dy);
  if(d<best){index=i;best=d}
  if(prev){
   const u=prev[0]-pt[0],w=prev[1]-pt[1],r=norm((dx*u+dy*w)/(u*u+w*w||1),0,1),d=dist(dx-u*r,dy-w*r);
   if(d<near){near=d;insert=i}
  }
  prev=pt
 });
 return {index,insert}
}
function updateNodes(path,index,legs){
 const before=total?step/total:0;
 let test;try{
  if(profile().snapRoad)legs=roadPen.fit(legs||[path]);
  test=validate(legs||[path])
 }catch(e){reject({why:e.message,p:e.p});markNodes();return}
 if(test.why||!test.total){reject(test.why?test:{why:'路线长度不能为零'});markNodes();return}
 if(!replace(legs||[path],true,true)){markNodes();return}
 if(profile().snapRoad)index=norm(index,0,legs.flat().length-1);
 step=profile().at=before*total;selectedNode=index;refresh();redraw();
 status('已修改路线 · 可撤销。')
}
function replaceSlice(i,j,added,index){
 let n=0,legs=[];
 for(const leg of profile().legs){
   const part=[];
   for(const p of leg){if(n===i)part.push(...added);if(n<i||n>=j)part.push(p);n++}
   if(part.length)legs.push(part)
 }
 updateNodes(null,index,legs)
}
$('trNodes').onclick=()=>{
 if(editNodes){nodesOff();hint();return}
 if(!total||profile().locked||profile().hidden)return;
 stop();a.stop();drawMode(false);editNodes=true;$('trLocal').hidden=false;
 $('trNodes').setAttribute('aria-pressed','true');$('trNodes').textContent='完成编辑';
 document.body.classList.add('editingNodes');markNodes();status('拖动圆点移位，点线段插点。选起点后点局部重画。')
};
$('trDelNode').onclick=()=>{
 if(selectedNode<0)return;replaceSlice(selectedNode,selectedNode+1,[],-1)
};
$('trPatch').onclick=()=>{
 if(replaceFrom>=0){replaceFrom=replaceEnd=-1;status('已取消局部重画。')}
 else{replaceFrom=selectedNode;status('点击这段路线的另一个端点。')}
 markNodes()
};
stage.addEventListener('pointerdown',e=>{
 if(!editNodes||e.shiftKey||e.button!==0)return;
 e.preventDefault();e.stopImmediatePropagation();if(grabId>=0)return;
 const raw=profile().legs.flat(),{index,insert}=nearestNode(raw,e.clientX,e.clientY);
 if(replaceEnd>=0){
  localStroke=[];status('拖动重画，两端自动连接。')
 }else if(replaceFrom>=0){
  if(index>=0&&index!==replaceFrom){replaceEnd=Math.max(index,replaceFrom);replaceFrom=Math.min(index,replaceFrom);status('在地图上拖动新路径，松手后替换两点之间的路线。');markNodes()}
  return
 }else if(index>=0){
  selectedNode=index;draftLine=raw;hover=null;status('拖动可移位，也可删除或局部重画。')
 }else if(insert>=0){
  const p=a.hit(e.clientX,e.clientY);if(p)replaceSlice(insert,insert,[p],insert);return
 }else{selectedNode=-1;markNodes();return}
 grabId=e.pointerId;stage.setPointerCapture(grabId);markNodes()
},true);
stage.addEventListener('pointermove',e=>{
 if(e.pointerId!==grabId)return;
 e.stopImmediatePropagation();
 const p=a.hit(e.clientX,e.clientY);
 if(!p)return;
 if(localStroke){
  if(localStroke.length>=1200)return;
  const q=localStroke.at(-1);
  if(q){const [x,y]=nodeXY(q);if(dist(x-e.clientX,y-e.clientY)<5)return}
  localStroke.push(p)
 }else{hover=p;draftLine[selectedNode]=p}
 markNodes()
},true);
function endNode(e){
 if(e.pointerId!==grabId)return;
 e.stopImmediatePropagation();grabId=-1;draftLine=null;
 const path=localStroke;localStroke=null;
 if(e.type==='pointerup'&&a.hit(e.clientX,e.clientY)){
  if(path?.length){
   const x=replaceFrom,y=replaceEnd;replaceFrom=replaceEnd=-1;replaceSlice(x+1,y,path,x)
  }else if(hover&&!path)replaceSlice(selectedNode,selectedNode+1,[a.hit(e.clientX,e.clientY)],selectedNode)
 }else status('已取消，保留原路线。');
 hover=null;markNodes()
}
stage.addEventListener('pointerup',endNode,true);stage.addEventListener('pointercancel',endNode,true);
addEventListener('keydown',e=>{if(editNodes&&e.key==='Escape'){nodesOff();hint();e.stopImmediatePropagation()}},true);
 const dock=$('motionBar');
 let expanded=false,collapsed=false,seenRoute=null,scrub=false,playAfter=false;
 $('mbRate').replaceChildren(...Array.from($('trRate').options,q=>new Option(q.value+'×',q.value)));
 function barPoint(){
  timetable.paint();if(dock.hidden)return;
  if(!scrub)$('mbSeek').value=Math.round(10000*timetable.ratio());
  const s=name(step)+' / '+name(total);if($('mbMeters').textContent!==s)txt('mbMeters',s)
 }
 function barSync(available){
  const t=profile();
  if(seenRoute!==t){seenRoute=t;expanded=false;collapsed=false}
  if(playing||step>0||unitView?.fleet||timetable.open()||timetable.on())expanded=true;
  dock.hidden=!available||!expanded;
  dock.classList.toggle('mini',collapsed);
  const action=collapsed?'展开播放控制':'收起播放控制';txt('mbHide',collapsed?'⌃':'⌄');$('mbHide').setAttribute('aria-label',action);$('mbHide').title=action;
  if(dock.hidden){timetable.controls();return}
  txt('mbName',t.name||title(active));txt('mbPlay',playing?'暂停':allDone()?'重播':timetable.act()?'继续':'播放');
  txt('mbKmh',t.speed+' km/h');txt('mbFollow',unitView?.fleet?'退出跟随':'跟随');
  if(unitView?.fleet&&!$('unitCard').hidden)txt('umMove',playing?'暂停行进':allDone()?'重播':timetable.act()?'继续行进':'开始行进');
  const b=$('mbSpeed');b.max=mobility.cap(role());b.value=t.speed;b.disabled=$('mbRate').disabled=!!t.locked;
  $('mbRate').value=t.rate;timetable.controls();barPoint()
 }
 function mainPause(){
  if(playing&&unitView?.fleet)unitView.start=0;
  if(playing&&$('spin').classList.contains('active'))$('spin').click();
  collapsed=false;expanded=true;toggle();syncPlay()
 }
 $('mbPlay').onclick=mainPause;
 $('mbHide').onclick=()=>{collapsed=!collapsed;syncPlay()};
 $('mbZero').onclick=()=>{stop();if(unitView?.fleet>1)a.stop();expanded=true;rewindAll();syncPlay();drawFleet();a.dirty();unitStep()};
 $('mbFollow').onclick=()=>{
  if(unitView?.fleet){a.stop();a.assets.endLook();syncPlay();a.redraw();return}
  if(active<0||!total)return;
  const s=profile().style;
  a.close();watchUnit(()=>unitPoint(0,s),1,null);a.stop(true);a.assets.look([~0,0,0,0,s]);expanded=true;collapsed=false;syncPlay()
 };
 $('mbSeek').onpointerdown=()=>{scrub=true;playAfter=playing;if(playing)stop()};
 function leaveSeek(){if(!scrub)return;scrub=false;if(playAfter&&!playing&&!allDone())toggle();playAfter=false;barPoint()}
 for(const k of ['pointerup','pointercancel'])window.addEventListener(k,leaveSeek,true);
 $('mbSeek').addEventListener('lostpointercapture',leaveSeek);
 $('mbSeek').oninput=()=>{
  const value=+$('mbSeek').value;
  if(!timetable.on()&&unitView?.fleet>1&&total*value/1e4<(unitView.fleet-1)*profile().gap){a.stop();a.assets.endLook()}
  $('trSeek').value=value;$('trSeek').oninput();profile().at=step;barPoint();unitStep()
 };
 for(const key of ['Speed','Rate'])$('mb'+key).oninput=()=>{
  if(profile().locked&&!(key==='Rate'&&timetable.on()))return;
  const target=$('tr'+key);target.value=$('mb'+key).value;target.oninput();barSync(true)
 };
 window.addEventListener('keydown',e=>{
  if(e.key!==' '&&e.code!=='Space'||e.ctrlKey||e.metaKey||e.altKey||e.target.closest?.('input:not(#mbSeek,#mbSpeed),select,textarea,[contenteditable]')||document.querySelector('dialog[open]')||document.body.matches('.inking,.penLock,.propPick,.assetPicking,.unitMoving'))return;
  if(!unitView&&(dock.hidden||!dock.getClientRects().length))return;
  e.preventDefault();e.stopImmediatePropagation();
  if(!e.repeat){if(unitView&&!unitView.fleet&&!playing)$('spin').click();else mainPause()}
 },true);
// @include routes/clock
// @include routes/timetable
 $('tmMini').onclick=()=>{
  if(!on())return;
  plan.compact=!plan.compact;controls();seen=-1;paint();
  if(!matchMedia('(prefers-reduced-motion:reduce)').matches)dock.animate([{opacity:.78,translate:'0 5px'},{opacity:1,translate:'0 0'}],{duration:190,easing:'ease-out'})
 };
 $('tmFold').onclick=()=>expose(false);
 window.addEventListener('keydown',e=>{
  if(e.key==='Escape'&&opened&&dock.getClientRects().length&&!unitView&&!e.target.matches('input,textarea')&&!document.querySelector('dialog[open]')){
   e.stopImmediatePropagation();expose(false)
  }
 },true);
 $('mbTime').onclick=()=>expose(!opened);
 $('trTime').onclick=()=>expose(true);
 $('tmEnable').onclick=()=>{
  try{const play=!plan;enable(play);if(play&&!playing)mainPause()}
  catch(e){message(e.message,true)}
 };
 function reload(p){
  plan=read(p);opened=!!plan?.visible;if(plan)parallel=true
 }
 // If consecutive legs of one custom model meet end-to-start, draw just one actor at the stop.
 function showActor(t){
  if(!on()||t.object<5||t.count!==1||t.style?.uid)return true;
  const current=rows.find(q=>q.t===t);if(!current)return true;
  const now=at(),p=t.legs[0][0],tail=t.legs.at(-1).at(-1);
  if(now>=current.start&&now<current.end)return true;
  const atPoint=(x,y)=>Math.abs(x[0]-y[0])+Math.abs(x[1]-y[1])<1e-5;
  return !rows.some(o=>o!==current&&o.t.object===t.object&&!o.t.style?.uid&&o.t.count===1&&(
    now<current.start&&o.end<=current.start&&atPoint(o.t.legs.at(-1).at(-1),p)
    ||now>=o.start&&o.start>=current.end&&atPoint(o.t.legs[0][0],tail)))
 }
 return {showActor,on,dial,act,done,ratio,kmh,controls,paint,expose,rebuild,command,retime,reload,
  data:()=>plan||undefined,engaged:()=>!!plan,open:()=>opened,setRate:v=>plan.dial=v,
  tick:dt=>locate(plan.sec+dt*plan.dial),zero:()=>locate(0),scrub:f=>seek(f*span),reach:m=>seek(M.timeFor(primary,m)-first)}
})();
 function syncPlay(){
    const available=active>=0&&total>0&&!profile().hidden&&!$('trPlay').disabled;
    const label=playing?'暂停播放':allDone()&&total?'重新播放':timetable.act()?'继续播放':'播放路线';
    const head=$('quickLayers'),btn=$('qPlay');
    btn.hidden=!available;head.hidden=head.dataset.mapped==='0'&&!available;
    btn.setAttribute('aria-pressed',String(playing));txt('qPlay',label);
    $('trPlayback').hidden=$('trRun').hidden;txt('trPlay',playing?'暂停':label);barSync(available)
 }
 function stop(finalTime=true){
   const resumeDetail=playing;
   if(playing&&finalTime)advance(performance.now());
   playing=false;cancelAnimationFrame(frame);frame=0;syncPlay();if(resumeDetail){drawFleet();a.progress?.()}
 }
 function drawMode(on){if(on)nodesOff();
  pen=on&&!profile().locked&&!profile().hidden;collecting=null;document.body.classList.toggle('inking',pen);
  $('trPen').classList.toggle('on',pen);$('trPen').textContent=pen?'结束绘制':points.length?'继续画':'开始绘制';pre[2].removeAttribute('d')
 }
 function list(){
  const el=$('trRoutes');el.replaceChildren();
  profiles.forEach((t,i)=>el.add(new Option(t.name+(t.locked?' · 锁定':'')+(t.hidden?' · 隐藏':'')+(t.object>=0?' · '+title(t.object):''),String(i))));
  el.value=String(idx);$('trLabel').value=profile().name
 }
 function show(on,to='edit'){nodesOff();
  ui.hidden=!on;if(!on){drawMode(false);return}
  page=to;a.stop();if(page==='edit')stop();
  list();drawMode(page==='edit'&&active<0);refresh();hint();ui.scrollTop=0
 }

// A route keeps a copy of its motion settings and references the shared mesh.
 const role=()=>profile().style?.env||mobility.initial(active).env;
 const air=()=>active>=0&&role()==='air',boat=()=>active>=0&&role()==='water',land=()=>active>=0&&role()==='land';
 const unit=()=>air()?' 架':boat()?' 艘':' 辆';
 const title=id=>a.assets.idName(id);
 const readyFor=s=>s?.env==='air'?s.alt>0:s?.env==='water'?waterState==='mask':s?.env==='land'&&(waterState==='mask'||waterState==='dry');
 function uses(id){return profiles.some(t=>t.object===id||t.pending?.id===id)}
 function usesItem(uid){return !!uid&&profiles.some(t=>t.style?.uid===uid||t.pending?.uid===uid)}
 const driving=uid=>!!uid&&(active>=0&&total>0&&profile().style?.uid===uid||extra.some(q=>q.t.style.uid===uid));
 function customOptions(){
   const sel=$('trCustom'),last=sel.value;sel.replaceChildren();
   sel.add(new Option('选择导入模型',''));
   for(const f of a.assets.files){
    const s=a.assets.spec(f.id);
    if(s.env==='fixed')continue;
    sel.add(new Option(f.name+' · '+mobility.desc[s.env],String(f.id)))
   }
   sel.value=active>=5?String(active):last;
   if(sel.selectedIndex<0)sel.selectedIndex=0;
   $('trCustomRow').hidden=sel.options.length===1;
   $('trUse').disabled=!total||!sel.value
 }
 function prepare(s,q){
   stop();a.close();
   const owned=q?profiles.findIndex(t=>t.style?.uid===q.uid||t.pending?.uid===q.uid):-1;
   if(owned>=0){change(owned);show(true,active>=0?'fleet':'edit');return}
   if((profile().locked||profile().hidden||q&&profile().legs.length||profile().snapRoad&&s.env!=='land')&&!create()){show(true,'edit');status('路线已满，请先移除一条路线。',true);return}
   if(q){
     s.uid=q.uid;
     if(profile().snapRoad)try{
      const legs=roadPen.fit([[[q.u*(a.nx-1),q.v*(a.ny-1)]]]);
      roadPen.movement({...profile(),pending:s},legs)
     }catch(e){show(true,'edit');return reject({why:e.message,p:e.p})}
     if(!replace([[[q.u*(a.nx-1),q.v*(a.ny-1)]]],false))return
   }
   profile().pending={...s};a.dirty();
   show(true,total?'fleet':'edit');if(!total)drawMode(true);refresh();
   status(total?'点击「应用模型」确认将 '+title(s.id)+' 添加到这条路线。':(q?'已用模型位置作为起点。':'请在地图上绘制路线。')+'完成后点击「应用模型」。')
 }
 function hint(){
  const t=profile();
  if(t.hidden||t.locked){status(t.hidden?'路线已隐藏，请在对象管理中显示。':'路线已锁定。仍可播放和调整进度。');return}
  if(page==='edit'&&t.snapRoad){status('严格沿道路 · 在路旁 24 米内落笔，转弯时补点。仅按图上路网连接，不核验单行和禁行。');return}
  if(page==='edit'){status(t.pending?'待绑定 '+title(t.pending.id)+'，画完路线后点击「应用模型」。':pen?(points.length?'继续点击或拖动续画。完成后选「添加运动物体」。':'单击起点和终点，或按住分段画。'):'可以缩放或转动地图，点「继续画」接着绘制。');return}
  if(!total){status('静止展示请直接放置模型。要让模型运动，先画一条路线。');return}
  if(t.pending){status('待绑定 '+title(t.pending.id)+'。应用前会检查整条路线。');return}
  if(active<0){status(waterState==='loading'?'正在读取水域。':waterState==='absent'?'缺少核验水域，仅可选择空中运动。':'选择交通工具，或在工作台给导入模型设置运动属性。');return}
  status(title(active)+' · '+(air()?(t.style.amsl?'海拔 '+t.style.alt+' 米，定高飞行。':'离地 '+t.style.alt+' 米，沿地形飞行。'):boat()?'已核对连续水面。':'全程最大坡角 '+peak.toFixed(1)+'°。'))
 }
 function refresh(){
  const t=profile(),edit=page==='edit',pend=t.pending;
  if(resetPeersAfter){resetPeersAfter=false;resetPeers()}
  if(!total&&editNodes)nodesOff();roadPen.sync(t);
  $('trNodes').disabled=!total||t.locked||t.hidden;
  timetable.rebuild();lineButtons();
  $('trEditor').hidden=!edit;$('trSelection').hidden=edit;$('trRun').hidden=edit||active<0||!total;
  txt('trHeader',edit?'绘制路线':'路线动画');$('trBind').disabled=!total;
  txt('trBind',pend?'应用模型 · '+title(pend.id):active>=0?'管理运动物体 →':'添加运动物体 →');
  $('trApply').hidden=edit||!pend;txt('trApply',pend?'应用模型 · '+title(pend.id):'应用模型');$('trApply').disabled=!total;
  $('trCancelPending').hidden=!pend;
  $('trMarks').disabled=a.marks().length<2;$('trNew').disabled=profiles.length>=32;
  txt('trMileage',(points.length?t.legs.length+' 笔 · ':'')+'水平距离 '+name(total));
  txt('trFoot',edit?'路线可独立保存。各段首尾相接。':'速度按地图水平米数计算。模型按可见性放大，仅作示意。');
  $('trSpeed').max=mobility.cap(role());
  for(const [id,n]of [['Count','count'],['Gap','gap'],['Speed','speed'],['Grade','grade'],['Rate','rate']])$('tr'+id).value=t[n];
  txt('trCountV',t.count+unit());txt('trSet',air()?'机群':boat()?'船队':'车队');
  $('trGapRow').hidden=t.count===1;
  txt('trGapV',t.gap+' m');txt('trSpeedV',t.speed+' km/h');txt('trGradeV',t.grade+'°');$('trGradeRow').hidden=!land();
  $('trAirRow').hidden=!air();if(air()){$('trAlt').value=t.style.alt;txt('trAltName',t.style.amsl?'海拔高度 / 米':'离地高度 / 米')}
  txt('trActual',(t.rate===1?'实时':'演示 '+t.rate+'×')+' · '+(t.speed*t.rate/3.6).toFixed(2)+' m/s　'+(t.speed*t.rate)+' km/h');
  [...$('trTypes').children].forEach((el,i)=>{el.classList.toggle('on',i===active);el.disabled=!total||!readyFor(a.assets.spec(i))});
  $('trUnbind').disabled=active<0;$('trPlay').disabled=!total||active<0||!readyFor(t.style);
  $('trUndo').disabled=$('trClear').disabled=!t.legs.length;
  $('trSeek').disabled=!total||active<0;
  $('trGoPlace').textContent=active<0?'直接放置或导入模型':'打开模型工作台';
  if(!edit&&!ui.hidden)customOptions();
  const read=!!(t.locked||t.hidden);
  for(const id of ['Pen','Remove','Label','Apply','CancelPending','Count','Speed','Gap','Grade','Rate','Alt','Custom'])$('tr'+id).disabled=read;
  if(read){
   for(const id of ['Bind','Marks','Unbind','Undo','Clear','Use'])$('tr'+id).disabled=true;
   for(const el of $('trTypes').children)el.disabled=true
  }
  if(t.hidden)$('trPlay').disabled=$('trSeek').disabled=true;
  $('trStart').disabled=!!t.hidden;syncPlay();
 }

 // Every route is expressed in original grid coordinates. Split at terrain
 // triangle boundaries and the source water mask's pixel cell boundaries.
 function cuts(x0,x1,result,offset=0){
  const d=x1-x0;if(Math.abs(d)<1e-10)return;
  for(let i=Math.ceil(Math.min(x0,x1)-offset);i+offset<Math.max(x0,x1);i++){
    let t=(i+offset-x0)/d;if(t>1e-9&&t<1-1e-9)result.push(t)
  }
 }

// The water remains intact for boats. Test verified bridge outlines only on wet ground samples.
const deckAt=(()=>{
 const rows=a.scene.deckData||D.sandbox?.decks;if(!rows?.length)return ()=>false;
 const epsilon=1.25;
 const sx=D.size[0]/65535,sy=D.size[1]/65535;
 const cells=new Map(),key=(x,y)=>Math.floor(x/2048)+32*Math.floor(y/2048);
 for(const v of rows){
  if(!Array.isArray(v)||v.length<6||v.length>2048||v.length%2||v.some(k=>!Number.isInteger(k)||k<0||k>65535))continue;
  let l=65535,r=0,t=65535,b=0;
  for(let i=0;i<v.length;i+=2){l=Math.min(l,v[i]);r=Math.max(r,v[i]);t=Math.min(t,v[i+1]);b=Math.max(b,v[i+1])}
  for(let i=Math.max(0,l-epsilon/sx)>>11;i<=Math.min(65535,r+epsilon/sx)>>11;i++)for(let j=Math.max(0,t-epsilon/sy)>>11;j<=Math.min(65535,b+epsilon/sy)>>11;j++){
   const k=i+j*32;if(!cells.has(k))cells.set(k,[]);cells.get(k).push(v)
  }
 }
 return (i,j)=>{
  const x=i*65535/(a.nx-1),y=j*65535/(a.ny-1),data=cells.get(key(x,y));
  if(!data||!water.length)return false;
  const margin=Math.min(epsilon,Math.hypot(D.size[0]/(water[0].w-1),D.size[1]/(water[0].h-1)));
  for(const v of data){
   let hit=false;
   for(let a=0,b=v.length-2;a<v.length;b=a,a+=2){
    const l=v[a],t=v[a+1],r=v[b],f=v[b+1];
    // A shore raster and a vector deck may differ by one source pixel at the abutment.
    const u=(x-l)*sx,w=(y-t)*sy,dx=(r-l)*sx,dy=(f-t)*sy;
    const k=Math.max(0,Math.min(1,(u*dx+w*dy)/(dx*dx+dy*dy||1)));
    if((u-k*dx)**2+(w-k*dy)**2<=margin*margin)return true;
    if((t>y)!==(f>y)&&x<(r-l)*(y-t)/(f-t)+l)hit=!hit
   }
   if(hit)return true
  }
  return false
 }
})();

 function waterAt(x,y){
   if(!water.length)return 0;
   const ix=norm(Math.round(x*(water[0].w-1)/(a.nx-1)),0,water[0].w-1);
   const iy=norm(Math.round(y*(water[0].h-1)/(a.ny-1)),0,water[0].h-1);
   return water.findIndex(o=>o.bytes[iy*o.w+ix]>127)+1
 }
 const sy=(sourceShape[0]-1)/(a.ny-1),sx=(sourceShape[1]-1)/(a.nx-1);
 function precise(x,y){
   if(originalTerrain===Z)return a.point(x,y)[2];
   const [ny,nx]=sourceShape;
   x*=sx;y*=sy;
   const i=Math.min(nx-2,Math.floor(x)),j=Math.min(ny-2,Math.floor(y)),k=j*nx+i;
   const u=x-i,v=y-j,z=originalTerrain;
   return u+v<=1?z[k]+u*(z[k+1]-z[k])+v*(z[k+nx]-z[k]):z[k+nx+1]+(1-v)*(z[k+1]-z[k+nx+1])+(1-u)*(z[k+nx]-z[k+nx+1])
 }
 function validate(paths){
  if(active>=0&&!air()&&waterState!=='mask'&&waterState!=='dry')return {why:'需要先核验地图水域。'};
  if(boat()&&!water.length)return {why:'缺少可用水面。'};
  let result=[],distance=0,body=0,previous=null,peak=0;
  const invalid=(why,p)=>({why,p});
  function waterCheck(x,y){
   if(active<0||air())return;const w=waterAt(x,y);
   if(boat()){
    if(!w)return '船只遇到陆地或水域中断';
    if(body&&w!==body)return '不能跨越两片不同的水域';
    body=w
   }else if(w&&!deckAt(x,y))return '车辆路线与水面相交，未找到核验过的桥面';
  }
  function placeAir(x,y,p){
   const s=profile().style;
   if(s.amsl&&s.alt<=Math.max(precise(x,y),p[2]))return false;
   p[2]=s.amsl?s.alt:p[2]+s.alt;return true
  }
  for(const path of paths)for(const pair of path){
   const [x,y]=pair;
   if(!Number.isFinite(x)||!Number.isFinite(y)||x<0||y<0||x>a.nx-1||y>a.ny-1)return invalid('路线超出图幅。',pair);
   if(!previous){
    let w=waterCheck(x,y);if(w)return invalid(w,pair);
    const xyz=a.point(x,y);if(air()){if(!placeAir(x,y,xyz))return invalid('海拔高度低于或等于地形，请提高高度',pair)}else if(body&&Number.isFinite(water[body-1].z))xyz[2]=water[body-1].z;
    if(!Number.isFinite(xyz[2]))return invalid('缺少高程。',pair);
    result.push({xyz,d:0});previous=pair;continue
   }
   const [x0,y0]=previous,dx=x-x0,dy=y-y0;
   if(Math.abs(dx)+Math.abs(dy)<1e-8)continue;
   const tt=[0,1];
   cuts(x0*sx,x*sx,tt);cuts(y0*sy,y*sy,tt);cuts(x0*sx+y0*sy,x*sx+y*sy,tt);
   if(active>=0&&(sx!==1||sy!==1)){cuts(x0,x,tt);cuts(y0,y,tt);cuts(x0+y0,x+y,tt)}
   if(active>=0&&!air()&&water.length){
    const sx=(water[0].w-1)/(a.nx-1),sy=(water[0].h-1)/(a.ny-1);
    const checks=[0,1];cuts(x0*sx,x*sx,checks,.5);cuts(y0*sy,y*sy,checks,.5);checks.sort((u,v)=>u-v);
    for(let j=1;j<checks.length;j++){
      for(const t of [(checks[j-1]+checks[j])*.5,checks[j]]){
        const xx=x0+t*dx,yy=y0+t*dy,w=waterCheck(xx,yy);
        if(w)return invalid(w,[xx,yy])
      }
    }
   }
   const xy=a.point(x0,y0),end=a.point(x,y),len=dist(end[0]-xy[0],end[1]-xy[1]);
   tt.sort((u,v)=>u-v);let old=0;let z0=precise(x0,y0);
   for(const t of tt){
    if(t-old<1e-8)continue;
    const xx=x0+t*dx,yy=y0+t*dy,xyz=a.point(xx,yy);
    if(air()){if(!placeAir(xx,yy,xyz))return invalid('飞行高度不足，航线遇到山体',[xx,yy])}else if(body&&Number.isFinite(water[body-1].z))xyz[2]=water[body-1].z;
    if(!Number.isFinite(xyz[2]))return invalid('高程无效。',[xx,yy]);
    const z1=precise(xx,yy),run=(t-old)*len,rise=boat()?0:z1-z0;
    const angle=Math.atan2(Math.abs(rise),run)*180/Math.PI;
    if(land()&&angle>profile().grade+1e-6)return invalid('坡角 '+angle.toFixed(1)+'° 超过 '+profile().grade+'° 上限',[xx,yy]);
    peak=Math.max(peak,angle);
    distance+=run;result.push({xyz,d:distance});
    z0=z1;old=t;
    if(result.length>35000)return invalid('路线过长，请减少节点。',[xx,yy])
   }
   previous=pair
  }
  return {points:result,total:distance,peak}
 }

 // Placement and travel use the same reviewed water mask and source DEM.
 function locate(s,x,y,check){
   const p=a.point(x,y),base=p.slice(),free=s.env==='fixed',airborne=s.env==='air'&&s.alt>0;
   if(!Number.isFinite(p[2]))return{why:'这里缺少高程'};
   if(airborne){
     if(s.amsl&&s.alt<=Math.max(p[2],precise(x,y)))return{why:'海拔高度未超过当前位置的地形'};
     p[2]=s.amsl?s.alt:p[2]+s.alt;return {p,base,tilt:0}
   }
   if(free)return {p,base,tilt:0};
   if(waterState!=='mask'&&waterState!=='dry')return{why:waterState==='loading'?'水域读取中':'缺少已核验的水陆范围'};
   const w=waterAt(x,y);
   if(s.env==='water'){
     if(!w)return {why:'船只只能放在已核验的水面'};
     if(Number.isFinite(water[w-1].z))p[2]=water[w-1].z;
     return{p,base,tilt:0}
   }
   if(w&&!(s.env==='land'&&deckAt(x,y)))return {why:s.env==='air'?'停机位置必须在陆地上':'车辆不能放在水面'};
   const tx=Math.cos(s.angle*rad),tz=Math.sin(s.angle*rad);
   const dx=(a.nx-1)/D.size[0],dz=(a.ny-1)/D.size[1];
   const u=clamp(x-dx*.5,0,a.nx-1),v=clamp(x+dx*.5,0,a.nx-1);
   const h=clamp(y-dz*.5,0,a.ny-1),k=clamp(y+dz*.5,0,a.ny-1);
   const gx=(precise(v,y)-precise(u,y))*dx/(v-u),gz=(precise(x,k)-precise(x,h))*dz/(k-h);
   const grade=Math.atan(Math.hypot(gx,gz))/rad;
   if(check&&grade>s.grade+.0001)return {why:'坡角 '+grade.toFixed(1)+'°，超过 '+s.grade+'°'};
   return {p,base,tilt:Math.atan(gx*tx+gz*tz)}
 }

 function redraw(){
  if(!a.ready())return;
  let line='';if(!profile().hidden)for(const p of points){
   const xy=a.proj(p.xyz);line+=(line?'L':'M')+xy[0].toFixed(1)+' '+xy[1].toFixed(1)
  }
  if(!profile().hidden&&points.length===1)line+='l.1 .1';
  pre[0].setAttribute('d',line);pre[1].setAttribute('d',line);peerLines();markNodes();drawFleet()
 }
 function reject(test){
    status(test.why+'。已保留原路线。',true);
    if(test.p&&a.ready()){
     const [x,y]=a.proj(a.point(...test.p)),bad=$('trBad');bad.style.left=x+'px';bad.style.top=y+'px';bad.hidden=false;clearTimeout(flash);
     flash=setTimeout(()=>bad.hidden=true,1600)
    }
    return false
 }
 function accept(test){resetPeersAfter=true;
   $('trBad').hidden=true;points=test.points;total=test.total;peak=test.peak;step=0
 }
 function replace(legs,commit=true,fitted=false){
   if(profile().locked||profile().hidden)return false;
   if(profile().snapRoad){
     try{
      if(!fitted)legs=roadPen.fit(legs);
      roadPen.movement(profile(),legs)
     }catch(e){return reject({why:e.message,p:e.p})}
   }
   const test=validate(legs);if(test.why)return reject(test);
   stop();profile().legs=legs;profile().at=0;delete profile().pace;accept(test);
   if(!total){profile().object=active=-1;profile().style=null;list();a.redraw()}
   refresh();redraw();
   if(commit){a.dirty();hint()}
   return true
 }

 function bind(i,requested=null){
   if(profile().locked||profile().hidden||i<-1||!total&&i>=0)return false;
   const old=profile(),s=i<0?null:(requested||a.assets.spec(i));
   if(old.snapRoad&&s&&s.env!=='land')return reject({why:'严格沿道路仅用于陆行载具，请先关闭该选项'});
   if(i>=0&&(!s||!readyFor(s)))return reject({why:s?.env==='air'?'请先设置正的离地高度':s?.env==='water'?'需要已核验的水面':'请先在工作台设置有效的活动范围'});
   stop();
   const prev=active,orig=old.style,grade=old.grade;
   const keep=i===prev&&i>=0&&!requested;
   const spec=keep?orig:s;
   active=i;old.style=spec?{...spec}:null;
   if(!keep)old.grade=spec?.grade??18;
   const test=validate(old.legs);
   if(test.why){active=prev;old.style=orig;old.grade=grade;refresh();return reject(test)}
   if(!keep){delete old.pace;old.speed=spec?.speed??45;old.rate=1;old.count=1;old.gap=120}
   old.object=i;old.at=0;delete old.pending;accept(test);
   list();refresh();hint();redraw();a.redraw();a.dirty();return true
 }
 function change(j){
   nodesOff();stop();drawMode(false);profile().at=step;
   idx=norm(j,0,profiles.length-1);const t=profile();active=t.object??-1;
   if(active>=0&&!t.style)t.style=a.assets.spec(active);
   if(!a.assets.spec(active)||active>=0&&!t.style){active=-1;t.object=-1;t.style=null}
   let test=validate(t.legs),why=test.why;
   if(why){active=-1;test=validate(t.legs);t.object=-1;t.style=null}
   if(test.why){t.legs=[];test=validate([])}
   accept(test);step=norm(t.at||0,0,total);list();refresh();redraw();if(a.ready())a.redraw();
   if(!ui.hidden){drawMode(page==='edit'&&active<0);if(why)reject({why});else hint()}
 }
 function applyPending(){
   const s=profile().pending;if(!s)return;
   if(bind(s.id,s))show(true,'fleet')
 }
 $('trUse').onclick=()=>{if($('trCustom').value)bind(+$('trCustom').value)};
 $('trCustom').onchange=()=>{$('trUse').disabled=!total||!$('trCustom').value};
 $('trApply').onclick=applyPending;
 $('trGoPlace').onclick=()=>{stop();a.close();a.assets.show(true)};
 $('trCancelPending').onclick=()=>{delete profile().pending;refresh();hint();a.dirty();a.redraw()};
 $('trAlt').onchange=e=>{
   if(!air())return;
   const x=Math.round(+e.target.value);
   if(x<1||x>20000||!Number.isFinite(x)){refresh();status('离地高度应在 1 至 20,000 米之间。',true);return}
   const t=profile(),alt=t.style.alt;t.style.alt=x;
   const result=validate(t.legs);
   if(result.why){t.style.alt=alt;refresh();return reject(result)}
   points=result.points;refresh();redraw();hint();a.dirty()
 }

 const routePoints=()=>points;
 function sample(q,points=routePoints()){
  let l=0,r=points.length-1;
  while(l+1<r){let mid=(l+r)>>1;if(points[mid].d<q)l=mid;else r=mid}
  if(!r)return [points[0].xyz,0,0];
  const p=points[l],n=points[r],k=norm((q-p.d)/(n.d-p.d||1),0,1);
  let dx=n.xyz[0]-p.xyz[0],dz=n.xyz[1]-p.xyz[1];
  return [p.xyz.map((v,i)=>v+(n.xyz[i]-v)*k),Math.atan2(dz,dx),Math.atan2(n.xyz[2]-p.xyz[2],Math.hypot(dx,dz))]
 }
 function unitPoint(k,s){
   const t=profile(),d=step-k*t.gap;
   return !t.hidden&&active>=0&&points.length&&t.style===s&&k<t.count&&d>=0?sample(d)[0]:null
 }
 function drawFleet(){
  a.assets.fleet.length=0;
  if((active<0||!points.length)&&!live){$('trLength').textContent='0 m / 0 m';$('trNum').textContent='0 / '+profile().count+unit();$('trSeek').value=0;return}
  const px=Math.min(devicePixelRatio||1,2),w=Math.round(innerWidth*px),h=Math.round(innerHeight*px);
  if(cv.width!==w||cv.height!==h){cv.width=w;cv.height=h;g.setTransform(px,0,0,px,0,0)}
  if(live||points.length)g.clearRect(0,0,innerWidth,innerHeight);live=0;
  depthPass.startActors();
  try{if(active>=0&&points.length&&a.ready()&&!profile().hidden){
    for(const q of extra)renderGroup(q.t,q.t.at,q.points);
    live=0;renderGroup(profile(),step,points)
  }}finally{depthPass.finishActors(g)}
  function renderGroup(t,step,buffer){
    if(!timetable.showActor(t))return;
    const c=a.camera(),air=()=>t.style.env==='air',land=()=>t.style.env==='land';
    for(let k=t.count-1;k>=0;k--){
      const q=step-k*t.gap;if(q<0)continue;
      const [xyz,theta,tilt]=sample(q,buffer);
      const style=t.style;
      const pixels=t.count===1?Math.max(air()?52:style.id>=5&&style.m<=2.5?22:44,c.f*style.m):norm(t.gap*c.f*.74,13,air()?54:45);
      const base=air()?style.amsl?a.point((xyz[0]/D.size[0]+.5)*(a.nx-1),(xyz[1]/D.size[1]+.5)*(a.ny-1)):[xyz[0],xyz[1],xyz[2]-style.alt]:null;
      if(depthPass.active()){
       const h=[~k,...a.proj(xyz),Math.min(112,pixels*.59),style];
       const m=a.assets.actorMesh(style.id,playing||moving());
       const span=Math.max(style.m,Math.min(pixels,15)/c.f);
       depthPass.unit(a,m,{...style,angle:theta/rad+style.angle,m:span},{p:xyz,tilt:land()?tilt:0},h,false);
       a.assets.fleet.push(h)
      }else if(a.assets.drawOne(g,c,style,xyz,theta+style.angle*rad,land()?tilt:0,pixels,base,false,playing))
       a.assets.fleet.push([~k,...a.proj(xyz),Math.min(112,pixels*.59),style]);
      live++
    }
  }
  $('trLength').textContent=name(step)+' / '+name(total);
  $('trNum').textContent=live+' / '+profile().count+unit();
  $('trSeek').value=total?Math.round(1e4*timetable.ratio()):0;barPoint()
 }

 function advance(now){
   if(!playing||now<=last)return;
   const dt=(now-last)/1000;last=now;
   if(timetable.on())timetable.tick(dt);else{
   for(const q of extra)q.t.at=Math.min(q.total,q.t.at+dt*q.t.speed*q.t.rate/3.6);
   const t=profile();step=Math.min(total,step+dt*(t.speed/3.6)*t.rate);t.at=step}if(unitView?.fleet)unitStep();else drawFleet();
 }
 function tick(now){
   if(!playing)return;
   advance(now);
   if(allDone()){stop(false);status('已到终点。点击播放可重新出发。');return}
   frame=requestAnimationFrame(tick)
 }
 function toggle(){
  if(playing){stop();return}
  if(!total||active<0||$('trPlay').disabled)return;
  if(allDone())rewindAll();
  drawMode(false);playing=true;syncPlay();last=performance.now();frame=requestAnimationFrame(tick);
  status((profile().count-1)*profile().gap>total?'路线比队列短，末尾成员可能无法出发。':'可实时调速，空格暂停或继续。')
 }
 function create(){
   if(profiles.length>=32){status('已达 32 条路线，请先清理旧路线。',true);return false}
   profiles.push(make(++counter));page='edit';change(profiles.length-1);a.dirty();return true
 }
 [...$('trTypes').children].forEach((e,i)=>e.onclick=()=>bind(i));
 $('trNew').onclick=create;$('trRoutes').onchange=e=>{change(+e.target.value);a.dirty()};
 $('trRemove').onclick=()=>{
   stop();profiles.splice(idx,1);if(!profiles.length)profiles.push(make(++counter));idx=Math.min(idx,profiles.length-1);step=profile().at||0;change(idx);a.dirty()
 };
 $('trLabel').onchange=e=>{profile().name=e.target.value.trim().slice(0,28)||'路线 '+(idx+1);list();a.dirty()};
 $('trBind').onclick=()=>profile().pending?applyPending():show(true,'fleet');$('trBack').onclick=()=>show(true);
 $('trUnbind').onclick=()=>bind(-1);
 $('trMarks').onclick=()=>{const marks=a.marks();if(marks.length<2)return;const snap=!!profile().snapRoad;if(profile().legs.length&&!create())return;profile().snapRoad=snap;refresh();if(!replace(marks.map(p=>[[p.x,p.z]])))return;drawMode(false);status('已按标记顺序绘制，可继续编辑或添加运动物体。')};
 $('trPlay').onclick=returnToRun;
 $('qPlay').onclick=()=>{if(!unitView?.fleet&&!playing)a.close();mainPause()};
 $('trStart').onclick=()=>{stop();rewindAll();a.dirty();syncPlay();drawFleet();hint()};
 $('trClose').onclick=()=>show(false);$('trPen').onclick=()=>{a.stop();stop();drawMode(!pen);hint()};
 $('trUndo').onclick=()=>replace(profile().legs.slice(0,-1));$('trClear').onclick=()=>replace([]);
 $('trSave').onclick=()=>{a.save();status('已请求下载包含路线的网页。')};
 $('trSeek').oninput=()=>{if(timetable.on())return timetable.scrub(+$('trSeek').value/1e4);step=total*Number($('trSeek').value)/1e4;syncPlay();last=performance.now();drawFleet();a.dirty()};
 for(const [id,key]of [['Count','count'],['Gap','gap'],['Speed','speed'],['Rate','rate'],['Grade','grade']]){
   const ctl=$('tr'+id);ctl.oninput=()=>{
    const t=profile(),old=t[key],input=+ctl.value;advance(performance.now());
    if(key==='speed'){
     try{timetable.retime(t,input)}
     catch(e){status(e.message,true);ctl.value=timetable.kmh();return}
    }
    if(key==='rate'&&timetable.on())timetable.setRate(input);
    else t[key]=input;
    if(key==='grade'&&t.legs.length){
      const test=validate(t.legs);if(test.why){t[key]=old;reject(test)}
    }
    if(t.style&&(key==='speed'||key==='grade'))t.style[key]=t[key];
    a.dirty();refresh();drawFleet()
   }
 }

 function addPt(e){
   const x=e.clientX,y=e.clientY;
   if(collecting.xy.length&&dist(x-collecting.cx,y-collecting.cy)<2.5)return;
   const pt=a.hit(x,y);
   if(!pt){collecting.bad=true;if(profile().snapRoad)collecting.error={message:'落笔超出图幅'};return}
   if(profile().snapRoad){collecting.cx=x;collecting.cy=y;roadPen.penPt(collecting,pt);return}
   collecting.xy.push(pt);collecting.cx=x;collecting.cy=y;
   collecting.preview+=(collecting.preview?'L':'M')+x+' '+y;pre[2].setAttribute('d',collecting.preview)
 }
 stage.addEventListener('pointerdown',e=>{
   if(!pen||e.button!==0||e.shiftKey)return;if(collecting){e.stopImmediatePropagation();return}a.stop();
   e.stopImmediatePropagation();e.preventDefault();stage.setPointerCapture(e.pointerId);
   const lastPt=points.at(-1);collecting={id:e.pointerId,xy:[],preview:lastPt?'M'+a.proj(lastPt.xyz).join(' '):''};addPt(e)
 },true);
 stage.addEventListener('pointermove',e=>{if(collecting&&e.pointerId===collecting.id){e.stopImmediatePropagation();addPt(e)}},true);
 stage.addEventListener('pointerup',e=>{
   if(!collecting||collecting.id!==e.pointerId)return;
   e.stopImmediatePropagation();addPt(e);const leg=collecting;collecting=null;pre[2].removeAttribute('d');
   if(profile().snapRoad){
     if(leg.xy.length&&!replace([...profile().legs,leg.xy],true,true))return;
     if(leg.error||leg.bad){const e=leg.error||{message:'落笔超出图幅'};reject({why:e.message,p:e.p});status(e.message+'。路线保留至最后一个有效点。',true)}
     else hint();
     return
   }
   if(!leg.xy.length||leg.bad){status('有点落在图幅外，已拒绝这一笔。',true);return}
   replace([...profile().legs,leg.xy])
 },true);
 stage.addEventListener('pointercancel',()=>{collecting=null;pre[2].removeAttribute('d')},true);
 stage.addEventListener('wheel',e=>{if(collecting){e.preventDefault();e.stopImmediatePropagation()}},{capture:true,passive:false});
 document.addEventListener('visibilitychange',()=>{if(document.hidden)stop()});
 async function init(){
   if(raster?.layers?.length){
     try{
       for(const layer of raster.layers){
        const im=new Image();im.src='data:image/png;base64,'+layer.png;await im.decode();
        const m=document.createElement('canvas');m.width=im.width;m.height=im.height;
        if(water.length&&(water[0].w!==im.width||water[0].h!==im.height))throw Error();
        const context=m.getContext('2d');context.drawImage(im,0,0);
        const rgba=context.getImageData(0,0,im.width,im.height).data,bytes=new Uint8Array(rgba.length/4);
        for(let i=0;i<bytes.length;i++)bytes[i]=rgba[i*4];water.push({bytes,w:im.width,h:im.height,z:layer.z});
        m.width=m.height=1
       }
       waterState='mask'
     }catch{water.length=0;waterState='absent'}
   }
   step=profile().at||0;change(idx);if(a.ready())window.requestAnimationFrame(()=>a.redraw())
 }
  // Reuse the route validator and camera. Never bind an imported profile during preview.
 function testRoute(t){
   const list=profiles,index=idx,id=active;
   try{profiles=[t];idx=0;active=t.object;return validate(t.legs)}
   finally{profiles=list;idx=index;active=id}
 }
 function install(pack,empty){
   stop();
   if(pack.routes.length){
     const replace=profiles.length===1&&!profile().legs.length&&!profile().pending&&!profile().locked&&!profile().hidden&&profile().name==='路线 1';
     if(replace)profiles=[];
     const start=profiles.length;
     profiles.push(...pack.routes);
     counter=Math.max(counter,profiles.length,pack.counter);
     if(replace||empty){
      idx=start+pack.index;step=profile().at||0;
      parallel=pack.parallel;timetable.reload(pack.plan)
     }else for(const t of pack.routes)delete t.pace
   }
   change(idx)
 }
 function inspect(i,k,action){
   if(action==='edit'){change(i);show(true,profile().object>=0?'fleet':'edit');return}
   const t=profiles[i],fleet=t.object>=0&&t.style;
   if(!t.legs.length)return '空路线还没有位置。';
   if(fleet&&k*t.gap>testRoute(t).total)return '路线太短，该成员还无法出发。';
   change(i);
   if(fleet&&step<k*t.gap){if(timetable.on())timetable.reach(k*t.gap);else step=k*t.gap;syncPlay();drawFleet();a.dirty()}
   const xyz=fleet?unitPoint(k,fleet):sample(total*.5)[0];
   if(!xyz)return '暂时无法定位此成员。';
   const size=fleet?Math.min(88/fleet.m,.48*innerHeight/Math.max(1,fleet.env==='air'?fleet.alt:0)):Math.min(innerWidth,innerHeight)*.7/Math.max(120,total);
   a.scene.focusOn(xyz,size,false);
   if(fleet&&action==='watch')watchUnit(()=>unitPoint(k,fleet),k+1,false)
 }
 function syncObject(){resetPeers();list();refresh();redraw()}

 refresh();init();
// @include routes/commands
 return {fitRoad(t){t.legs=roadPen.fit(t.legs);roadPen.movement(t,t.legs)},pilot,rollback:tripRollback,switchLine,barUpdate:syncPlay,openBar:()=>{expanded=true;collapsed=false;syncPlay()},snapshot,show,redraw,install,testRoute,inspect,syncObject,current,unitPoint,advance,inMotion:()=>playing,validate,replace,change,bind,toggle,stop,drawMode,locate,prepare,uses,usesItem,driving}
}
