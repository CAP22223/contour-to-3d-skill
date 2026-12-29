function schoolControls(){
 const glyphs={
  paper:"M3 5h18v14H3z M6 15l4-5 4 4 2-2 3 3 M15 8h.1",
  box:"M12 2l9 5v10l-9 5-9-5V7zM3 7l9 5 9-5M12 12v10",
  play:"M7 4l12 8-12 8z", pause:"M8 5v14M16 5v14",
  restart:"M4 10a8 8 0 1 1 0 5M4 4v6h6",minus:"M5 12h14",plus:"M5 12h14M12 5v14",
  full:"M3 9V4h6M15 4h6v5M3 15v5h6M15 20h6v-5",quit:"M14 4H4v16h10M10 12h12m-5-5 5 5-5 5",
  eye:"M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12M15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0",
  move:"M12 2v20M2 12h20M9 5l3-3 3 3M9 19l3 3 3-3M5 9l-3 3 3 3M19 9l3 3-3 3",
  undo:"M3 10l5-5m-5 5 5 5M4 10h10q7 0 7 9",redo:"M21 10l-5-5m5 5-5 5M20 10H10q-7 0-7 9",
  save:"M12 3v12m-5-5 5 5 5-5M4 15v5h16v-5",done:"M3 12l6 6L21 5",
  garden:"M12 21v-7M8 17h-1a4.5 4.5 0 0 1-1-9 6 6 0 0 1 12 0 4.5 4.5 0 0 1-1 9h-1M9 11l3 3 3-3"
 };
 function icon(k){return '<svg width="24" height="24" viewBox="0 0 24 24" stroke="currentColor" stroke-width="'+(k==='pause'?4:1.95)+'" fill="'+(k==='play'?'currentColor':'none')+'" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true"><path d="'+glyphs[k]+'"/></svg>'}
 const btn=(id,k,t,role='')=>'<button id="cl'+id+'" type="button" class="'+role+'" aria-label="'+t+'" title="'+t+'">'+icon(k)+(role==='solo'?'':'<span>'+t+'</span>')+'</button>';
 const root=document.createElement('section');
 root.id='clRoom';root.hidden=true;root.setAttribute('aria-label','课堂展示');
 root.innerHTML='<div id="clTitle"><div id="clBadge"><svg width="30" height="30" viewBox="0 0 30 30" fill="none" aria-hidden="true"><path d="M2 18 15 11 28 18 15 25z" fill="#1549cf"/><path d="M2 14 15 7 28 14 15 21z" fill="#3d8cff"/><path d="M2 10 15 3 28 10 15 17z" fill="#6cd9fe"/><circle cx="15" cy="9" r="3" fill="#fff"/></svg>课堂展示</div><h2 id="clName"></h2></div>'+
 '<div class="clBar" id="clTop">'+btn('Labels','eye','地名')+btn('Full','full','全屏','solo')+'<i></i>'+btn('Close','quit','退出')+'</div>'+
 '<div id="clTip" role="status" hidden></div>'+
 '<div id="clDock" class="clBar">'+btn('Paper','paper','看原图')+btn('Go','play','播放路线','go')+'<i></i>'+btn('Out','minus','缩小','solo')+btn('In','plus','放大','solo')+btn('Home','restart','复位')+'<i></i>'+btn('Edit','move','移一移')+'</div>'+
 '<div id="clChanges" class="clBar" hidden>'+btn('Green','garden','配景')+btn('Undo','undo','撤销')+btn('Redo','redo','重做')+'<i></i>'+btn('Save','save','另存作品')+btn('Done','done','完成','go')+'</div>';
 document.body.append(root);
 return {root,icon}
}

function setupClassroom(a){
 if(!D.sandbox)return;
 const {root,icon}=schoolControls(),b=k=>$('cl'+k),entry=$('mvClass');
 entry.hidden=false;
 b('Name').textContent=D.title;
 b('Labels').hidden=!D.labels.length;
 const mode=document.body.classList,tap=(k,f)=>{b(k).onclick=f};
 const prompt='先点想移动的物件，再点新位置';
 let editing=false,chosen=null,press=null,repaint=0,tipTimer;
 const playing=()=>a.travel.inMotion(),items=()=>a.assets.boundItems();
 function tip(s='',reset=false){
   clearTimeout(tipTimer);b('Tip').textContent=s;b('Tip').hidden=!s;
   if(reset)tipTimer=setTimeout(()=>tip(editing?prompt:''),2600)
 }
 function label(k,t,g){
   const el=b(k);
   if(el.title===t)return;
   el.title=t;el.setAttribute('aria-label',t);
   el.innerHTML=icon(g)+'<span>'+t+'</span>'
 }
 function sync(){
   if(root.hidden)return;
   clearTimeout(repaint);if(transition)repaint=setTimeout(sync,170);
   label('Paper',flat?'回到立体':D.original?'看原图':'俯视图',flat?'box':'paper');
   label('Go',$('qPlay').textContent||'播放路线',playing()?'pause':'play');
   b('Go').hidden=$('qPlay').hidden;
   b('Go').disabled=flat||!!transition;
   b('Labels').setAttribute('aria-pressed',String(labels));
   b('Undo').disabled=$('diUndo').disabled;b('Redo').disabled=$('diRedo').disabled;
   const deco=items().filter(m=>m.decoration);
   b('Green').hidden=!deco.length;
   b('Green').setAttribute('aria-pressed',String(deco.some(m=>!m.hidden)));
   b('Edit').hidden=!items().length;
   b('Edit').disabled=flat||!!transition;
 }
 function edit(on){
   editing=on;chosen=press=null;
   if(on){a.stop();a.travel.stop()}
   mode.toggle('clEditing',on);
   b('Dock').hidden=on;b('Changes').hidden=!on;
   tip(on?prompt:'');sync()
 }
 const changes=new MutationObserver(sync);
 function enter(on){
   if(on){
     a.close();a.stop();mode.add('inClass');root.hidden=false;
     if($('moveMap').getAttribute('aria-pressed')==='true')$('moveMap').click();
     for(const el of ['qPlay','diUndo','diRedo','morph','names','asPlaced'])changes.observe($(el),{childList:true,attributes:true,attributeFilter:['hidden','disabled','aria-pressed','class']})
   }else{
     changes.disconnect();clearTimeout(repaint);mode.remove('inClass');root.hidden=true
   }
   edit(false);refresh()
 }
 entry.onclick=()=>enter(true);
 tap('Close',()=>enter(false));
 tap('Edit',()=>edit(true));tap('Done',()=>edit(false));
 tap('Go',()=>{$('qPlay').click();sync()});
 tap('Paper',()=>{if(!transition){a.travel.stop();$('morph').click();sync()}});
 tap('Labels',()=>{$('names').click();sync()});
 for(const k of ['In','Out','Full'])tap(k,()=>$((k.toLowerCase())).click());
 tap('Home',()=>{reset();sync()});
 tap('Save',()=>{chosen=null;a.save();tip('已请求另存网页，请查看浏览器下载列表',true)});
 for(const k of ['Undo','Redo'])tap(k,()=>{
   chosen=null;tip(a.historyStep(k==='Redo')?(k==='Undo'?'已撤销':'已重做'):prompt,true);sync()
 });
 tap('Green',()=>{
   const d=items().filter(q=>q.decoration&&!q.locked&&!a.travel.usesItem(q.uid));
   if(!d.length)return;
   const hide=d.some(q=>!q.hidden);a.assets.toggleExtras(!hide);
   chosen=null;tip(hide?'已隐藏配景':'已显示配景',true);sync()
 });
 function point(e){
   if(chosen===null){
     const h=a.assets.modelAt(e),q=h&&items()[h[0]];
     if(!q||h[4]!==q||q.hidden||q.locked||a.travel.usesItem(q.uid)||a.assets.actorMesh(q.id)?.kit==='轨'){
       tip('请点选独立物件，固定地面和路线留在原处',true);return
     }
     chosen=q.uid;
     const name=D.labels.find(p=>p.item===chosen)?.name||q.label||a.assets.idName(q.id);
     tip('已选中'+name+'，点新位置，或再点一次取消');return
   }
   const q=items().find(m=>m.uid===chosen);
   if(!q||q.hidden||q.locked||a.travel.usesItem(q.uid)){chosen=null;tip(prompt);return}
   const other=a.assets.modelAt(e);
   if(other?.[4]===q){chosen=null;tip(prompt);return}
   const to=a.hit(e.clientX,e.clientY);
   if(!to){tip('点在地面上，或点原物件取消');return}
   const result=a.assets.reposition(q,to,true);
   if(result.why){tip(result.why+' 请换个位置');return}
   chosen=null;a.dirty();a.redraw();refresh();tip('已移动，可撤销或继续选择其他物件',true);sync()
 }
 // Edit only on a primary tap. Normal orbit and pinch remain with the native viewer.
 for(const t of ['pointerdown','pointermove','pointerup','pointercancel']){
   addEventListener(t,e=>{
     if(!editing||!a.stage.contains(e.target))return;
     e.preventDefault();e.stopImmediatePropagation();
     if(t==='pointerdown'){
       if(!e.isPrimary||e.button!==0){press=null;return}
       press=[e.pointerId,e.clientX,e.clientY];a.stage.setPointerCapture(e.pointerId);return
     }
     if(!press||e.pointerId!==press[0])return;
     if(t==='pointercancel'||Math.hypot(e.clientX-press[1],e.clientY-press[2])>12){press=null;return}
     if(t==='pointerup'){press=null;point(e)}
   },true)
 }
 addEventListener('keydown',e=>{
   if(root.hidden||document.querySelector('dialog[open]')||e.metaKey||e.ctrlKey||e.altKey)return;
   if(e.key==='Escape'){if(editing)edit(false);else enter(false)}
   else if(e.code==='Space'&&e.target===document.body&&!editing&&!b('Go').hidden){if(!e.repeat)b('Go').click()}
   else if(e.code==='KeyR'&&!editing)reset();
   else if(e.code==='KeyM'&&!editing)b('Paper').click();
   else if(!['KeyH','KeyM','KeyP','KeyR','Space'].includes(e.code)||e.target.tagName==='BUTTON')return;
   e.preventDefault();e.stopImmediatePropagation()
 },true);
 if(D.classroom)requestAnimationFrame(()=>enter(true))
}
