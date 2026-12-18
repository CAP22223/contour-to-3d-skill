const past=[],future=[];
let baseline,nowFrame,restoreBusy=false,delayed,group='',dragCtl=null,job=false,recovery=false,writeCount=0;
function capture(){
 const s=assets.snapshot(),refs=s.files.map(f=>f.data);
 const text=JSON.stringify({items,route,motion:travel.snapshot(),motionEnabled:motion,props:props.snapshot(),layers:scene.snapshot(),ink:ink.snapshot(),imports,custom:{...s,files:s.files.map(({data,...q})=>q)}});
 return {text,refs}
}
function same(a,b){return a.text===b.text&&a.refs.length===b.refs.length&&a.refs.every((v,j)=>v===b.refs[j])}
function buttons(){
 $('diUndo').disabled=!past.length;$('diRedo').disabled=!future.length
}
function pushSmall(arr,s){
 arr.push(s);
 let n=0;for(let j=arr.length-1;j>=0;j--){n+=arr[j].text.length;if(j<arr.length-24||n>2400000&&j<arr.length-1){arr.splice(0,j+1);break}}
}
function setNote(x,bad=false){txt('diStatus',x);$('diStatus').style.color=bad?'#9d4411':''}
function recordUpdate(){
 if(restoreBusy||job||!nowFrame)return;
 job=true;queueMicrotask(()=>{
  job=false;if(restoreBusy)return;
  const q=capture();if(same(q,nowFrame))return;
  if(!dragCtl||group!==dragCtl)pushSmall(past,nowFrame);
  group=dragCtl;future.length=0;nowFrame=q;buttons();pending()
 })
}
function applyFrame(x){
 const snap=JSON.parse(x.text);
 if(!Array.isArray(snap.custom?.files)||!Array.isArray(snap.motion?.trips)||!snap.motion.trips.length||!Array.isArray(x.refs)||snap.custom.files.length!==x.refs.length)throw Error();
 snap.custom.files.forEach((f,i)=>f.data=x.refs[i]);
 const keep=!$('tripBox').hidden,was=travel.current().page,uid=assets.selectedId();
 restoreBusy=true;
 try{
  stop();travel.stop();closePanels();
  assets.rollback(snap.custom,uid);
  imports.splice(0,imports.length,...snap.imports);
  items=snap.items;route=snap.route;undo=[];select(-1);motion=snap.motionEnabled;toggleMotion();
  const propsList=props.snapshot();propsList.splice(0,propsList.length,...snap.props);
  ink.snapshot().lines.length=0;ink.install(snap.ink,true);
  Object.assign(scene.flags,snap.layers);scene.sync();travel.rollback(snap.motion);
  if(keep)travel.show(true,was);
  refreshMarks();props.draw();refresh()
 }finally{restoreBusy=false}
}
function historyStep(redo=false){
 if(!nowFrame||restoreBusy||$('shapeDlg').open||$('info').open||recovery)return false;
 const from=redo?future:past,to=redo?past:future;
 if(!from.length)return false;
 const prior=capture(),x=from.at(-1);
 try{applyFrame(x)}catch{applyFrame(prior);setNote('无法恢复此操作',true);return false}
 from.pop();pushSmall(to,prior);nowFrame=x;group=null;buttons();dirty=!same(x,baseline);
 if(dirty)pending();else forgetDraft();
 notice(redo?'已重做':'已撤销');return true
}
api.historyStep=historyStep;api.pen=ink;api.cleanTool=clean;
api.pinTool=(type,[x,z],name)=>{
 if(items.length>=300)throw Error('标记已满');
 changed();items.push({x,z,name,t:type});if(!show)$('mkShow').click();refreshMarks(items.length-1);d();return {count:items.length,name}
};
let toast;
function notice(msg){
 clearTimeout(toast);txt('diToast',msg);$('diToast').hidden=false;
 toast=setTimeout(()=>$('diToast').hidden=true,1700)
}
$('diUndo').onclick=()=>historyStep();
$('diRedo').onclick=()=>historyStep(true);
addEventListener('keydown',e=>{
 if(!(e.metaKey||e.ctrlKey)||e.altKey||e.target.closest?.('textarea,[contenteditable="true"],input:not([type=range])')||!['KeyZ','KeyY'].includes(e.code)||document.querySelector('dialog[open]'))return;
 e.preventDefault();e.stopImmediatePropagation();historyStep(e.code==='KeyY'||e.shiftKey)
},true);
addEventListener('pointerdown',e=>{dragCtl=e.target.closest?.('input[type=range]')?{}:null},true);
for(const evt of ['pointerup','pointercancel','blur'])addEventListener(evt,()=>{dragCtl=null},true);
const linkedPage=location.hostname==='127.0.0.1'&&/^\/[a-f0-9]{32}\/$/.test(location.pathname);
const draftKey=(()=>{
 let h=2166136261;
 const s=[location.protocol==='file:'?location.pathname:'',D.title,nx,ny,D.size,JSON.stringify(mapEvidence?.frame),$('savedMarks').textContent].join('|');
 for(let i=0;i<s.length;i++)h=Math.imul(h^s.charCodeAt(i),16777619);
 return 'ct3:v2:'+s.length+':'+(h>>>0).toString(36)
})();
const liveDraft=async(method='GET',raw)=>{
 const r=await fetch('draft',{method,credentials:'omit',redirect:'error',cache:'no-store',body:raw,keepalive:!!raw&&raw.length<29000});
 if(!r.ok)throw Error();return r.text()
};
function indexed(mode,data){
 return new Promise((ok,fail)=>{
  const r=indexedDB.open('ContourDrafts',1);
  r.onupgradeneeded=()=>r.result.createObjectStore('maps');
  r.onerror=r.onblocked=()=>fail();
  r.onsuccess=()=>{
   const db=r.result,t=db.transaction('maps',mode==='read'?'readonly':'readwrite'),o=t.objectStore('maps');
   const req=mode==='read'?o.get(draftKey):mode==='write'?o.put(data,draftKey):o.delete(draftKey);
   t.oncomplete=()=>{db.close();ok(req.result)};t.onabort=t.onerror=()=>{db.close();fail()}
  }
 })
}
async function forgetDraft(){
 clearTimeout(delayed);writeCount++;
 try{
  if(linkedPage)await liveDraft('POST','-');
  else{try{localStorage.removeItem(draftKey)}catch{}await indexed('clear')}
  setNote('当前网页已保存或无修改')
 }catch{setNote('请保留另存的网页',true)}
}
function pending(){
 dirty=true;clearTimeout(delayed);delayed=setTimeout(flushDraft,480);setNote('准备保存本机草稿…')
}
async function flushDraft(){
 clearTimeout(delayed);
 if(!dirty||!nowFrame||recovery)return;
 const id=++writeCount;
 try{
  const q=capture(),raw=JSON.stringify({key:draftKey,time:Date.now(),areaExtras:survey.extra,areaBox:assets.areaBox(),...q});
  if(linkedPage)await liveDraft('POST',raw.replace(/[^\x00-\x7f]/g,c=>'\\u'+c.charCodeAt(0).toString(16).padStart(4,'0')));
  else{
   let done=false;
   if(raw.length<1950000)try{localStorage.setItem(draftKey,raw);done=true}catch{}
   if(!done){await indexed('write',raw);try{localStorage.removeItem(draftKey)}catch{}}
  }
  if(id===writeCount)setNote('草稿已保存在本机')
 }catch{if(id===writeCount){setNote('草稿不可用，请另存网页',true);notice('本机草稿保存失败，请另存网页')}}
}
async function checkDraft(){
 try{
  let raw;
  if(linkedPage)raw=await liveDraft();
  else{try{raw=localStorage.getItem(draftKey)}catch{}if(!raw)raw=await indexed('read')}
  if(!raw||dirty)return;
  const q=JSON.parse(raw);if(q.key!==draftKey||same(q,baseline))return;
  const box=$('diDraft');
  recovery=true;api.waitDraft=true;
  txt('diWhen','发现本机草稿 · '+new Date(q.time).toLocaleString());box.showModal();
  function finish(){recovery=api.waitDraft=false;box.close()}
  box.oncancel=e=>e.preventDefault();
  $('diDiscard').onclick=()=>{finish();forgetDraft()};
  $('diRestore').onclick=()=>{
   try{
    survey.reload(q.areaExtras);api.region.restore(q.areaBox);
applyFrame(q);pushSmall(past,baseline);nowFrame=q;dirty=true;buttons();finish();notice('已恢复草稿，可撤销');setNote('本机草稿已恢复')
   }catch{applyFrame(baseline);txt('diWhen','草稿未能恢复，原图未改动')}
  }
 }catch{setNote('未读取到草稿，编辑后请另存网页',true)}
}
function readyHistory(){
 if(travel.current().waterState==='loading'){setTimeout(readyHistory,60);return}
 if(!persisted.areaDone)assets.seedSurvey(persisted.areaSeed);
nowFrame=baseline=capture();buttons();checkDraft()
}
function savedPage(){baseline=nowFrame=capture();dirty=false;forgetDraft()}
addEventListener('pagehide',()=>{if(dirty)flushDraft()});
document.addEventListener('visibilitychange',()=>{if(document.hidden&&dirty)flushDraft()});
setTimeout(readyHistory,0);
 trackUpdate=recordUpdate;didSave=savedPage;api.progress=()=>{if(nowFrame&&!restoreBusy&&!recovery)pending()};
 const toggleMotion=()=>{
    layer.classList.toggle('motion',motion);txt('mkMotion',motion?'关闭慢旋浮动':'开启慢旋浮动')
 };
 $('mkMotion').onclick=()=>{motion=!motion;toggleMotion();spin();d()};toggleMotion();
 document.addEventListener('keydown',e=>{
   if($('shapeDlg').open||$('diDraft').open||e.key==='Escape'&&document.body.classList.contains('editingNodes'))return;if(e.key==='Escape'){if($('info').open)return;if(unitView)stop();clean(false);refresh();return}
   if(e.target.closest?.('input,textarea,select')||e.ctrlKey||e.metaKey||e.altKey)return;
   if(e.code==='KeyH'){clean(!document.body.classList.contains('clean'));return}
   if(e.code==='Space'&&travel.current().active>=0&&travel.current().total&&!$('info').open&&!$('trPlay').disabled&&(unitView?.fleet||document.body.classList.contains('clean')||!$('tripBox').hidden||e.target===$('qPlay')||e.target===document.body&&!document.querySelector('.sheet:not([hidden]),#desk:not([hidden]),#propBox:not([hidden]),#markbox:not([hidden])'))){
     e.preventDefault();e.stopImmediatePropagation();if(!e.repeat)travel.toggle()
   }
 },true);
 stage.addEventListener('dblclick',()=>{if(!unitView&&document.body.classList.contains('clean'))clean(false)});
 let tapped=0;
 stage.addEventListener('pointerup',e=>{if(e.pointerType==='touch'&&document.body.classList.contains('clean')){if(unitView){tapped=0;return}if(performance.now()-tapped<340)clean(false);tapped=performance.now()}});
 if(cam){props.draw();travel.redraw()}
}
