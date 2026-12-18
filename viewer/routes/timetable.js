// The normal independent clocks remain untouched until a timetable is enabled.
// Route samples stay with the existing renderer. This layer owns only time and distance.
const timetable=(()=>{
 const M=tripMath,{wall,duration}=M,box=$('tmBox'),listBox=$('tmList');
 const read=p=>p&&Number.isFinite(p.sec)&&p.sec>=0&&[1,2,5,10,30,100].includes(p.dial)?
   {sec:p.sec,dial:p.dial,was:p.was===true,visible:p.visible===true,compact:p.compact===true}:null;
 let plan=read(store.plan),opened=!!plan?.visible,rows=[],first=0,lastAt=0,span=0,primary=null,seen=-1;
 const on=()=>!!(plan&&primary),at=()=>first+(plan?.sec||0);
 const dial=()=>on()?plan.dial:profile().rate;
 const speed=q=>M.segment(q,at()-q.start).speed;
 const kmh=()=>on()?speed(primary):profile().speed;
 const ratio=()=>on()?(span?plan.sec/span:0):step/Math.max(total,1e-10);
 const act=()=>on()?plan.sec>0:step>0;
 const done=()=>on()&&plan.sec>=span;
 const progress=()=>on()?wall(at()):'时间轴';
 const pace=q=>at()<q.start?'待发':at()>=q.end?'已到':playing?'行进中':at()===q.start?'起点':'途中';
 function message(x,bad=false){txt('tmHint',x);$('tmHint').classList.toggle('bad',bad)}
 const hint=()=>message(on()?'拖动下方进度条可同步定位。早到时间以最晚抵达的路线为准。':'修改出发时刻，点「按时刻播放」从最早一班开始。倍率只影响播放。');
 function readRows(){
  const lengths=new Map(extra.map(q=>[q.t,q.total]));
  if(active>=0&&total)lengths.set(profile(),total);
  const data=[];
  for(const t of profiles){
   if(!canJoin(t))continue;
   let len=lengths.get(t);
   if(!len){
    if(plan)continue;
    const g=testRoute(t);if(g.why||!g.total)continue;
    len=g.total
   }
   data.push(M.build(t,len))
  }
  return data
 }
 const lastArrival=data=>data.reduce((v,q)=>Math.max(v,q.end),0);
 function info(q){
  const n=lastAt-q.end;
  return n<.5?(rows.length===1?'预计到达':lastAt-first&&rows.every(r=>lastAt-r.end<.5)?'同时到达':'最后到达'):'早到 '+duration(n)
 }
 function locate(sec){
  if(!on())return;
  plan.sec=norm(sec,0,span);
  for(const q of rows)q.t.at=M.distance(q,at());
  step=primary.t.at;
  if(unitView?.fleet>1&&step<(unitView.fleet-1)*profile().gap){a.stop();a.assets.endLook()}
 }
 function seek(sec){
  if(!on())throw Error('请先开启时间轴');
  locate(sec);last=performance.now();seen=-1;syncPlay();drawFleet();unitStep();a.dirty()
 }
 function rowNode(q){
  const el=document.createElement('article');
  el.className='tmRow';el.dataset.env=q.t.style.env;
  el.innerHTML='<div><strong></strong><em></em><small class="tmInfo"></small><time></time></div><div><button></button><input type="text" maxlength="8" autocomplete="off" spellcheck="false"><div class="tmTrack"><i></i></div><small class="tmWait"></small></div>';
  const [title,state,detail,end]=el.firstChild.children,[day,field,track,early]=el.lastChild.children;
  title.textContent=title.title=q.t.name;
  field.setAttribute('aria-label',q.t.name+' 出发时刻');
  day.setAttribute('aria-label',q.t.name+' 切换当日和次日');
  day.title='切换当日和次日';field.title='出发时刻 HH:MM 或 HH:MM:SS';
  field.disabled=day.disabled=!!q.t.locked;
  const tomorrow=q.start>=M.day;
  day.textContent=tomorrow?'次日':'当日';
  field.value=wall(q.start%M.day);
  function save(v){
   try{setStart(q.t,v);hint()}
   catch(e){message(e.message,true)}
  }
  day.onclick=()=>save(q.start+(tomorrow?-M.day:M.day));
  field.onfocus=()=>field.select();
  field.onkeydown=e=>{
   if(e.key==='Escape'){e.stopPropagation();field.value=wall(q.start%M.day);field.blur()}
   else if(e.key==='Enter'){e.preventDefault();field.blur()}
  };
  field.oninput=()=>{field.removeAttribute('aria-invalid');hint()};
  field.onchange=()=>{
   try{
    let v=field.value.trim().replace(/：/g,':');
    if(/^\d{3,4}$/.test(v))v=v.slice(0,-2)+':'+v.slice(-2);
    if(v.startsWith('+'))throw Error('跨午夜请点「次日」');
    const sec=M.parse(v)+(tomorrow?M.day:0);
    field.value=wall(sec%M.day);save(sec)
   }catch(e){field.setAttribute('aria-invalid','true');message(e.message+'，保留原时刻',true);field.value=wall(q.start%M.day)}
  };
  end.textContent=wall(q.end)+' 到';end.title='预计到达 · '+info(q);
  early.textContent=info(q);
  const bar=track.firstChild;
  bar.style.left=(q.start-first)/span*100+'%';bar.style.width=q.seconds/span*100+'%';
  track.title='出发 '+wall(q.start)+' · 用时 '+duration(q.seconds)+' · 到达 '+wall(q.end);
  track.onclick=e=>{
   try{
    const rect=track.getBoundingClientRect(),fraction=norm((e.clientX-rect.left)/rect.width,0,1);
    if(!on())enable(true);
    seek(fraction*span)
   }catch(err){message(err.message,true)}
  };
  Object.assign(q,{el,state,detail,bar});
  return el
 }
 function drawRows(){
  box.hidden=!opened;
  if(!opened)return;
  const scroll=listBox.scrollTop;
  $('tmEnable').setAttribute('aria-pressed',String(on()));
  txt('tmEnable',on()?'退出排期':'按时刻播放');
  txt('tmFirst',wall(first));txt('tmLast',wall(lastAt));txt('tmSpan','全程 '+duration(span));
  listBox.dataset.many=rows.length+' 条';listBox.replaceChildren(...rows.map(rowNode));listBox.scrollTop=scroll;
  hint();seen=-1
 }
 function rebuild(){
  primary=null;seen=-1;
  if(!plan&&!opened){rows=[];box.hidden=true;return}
  rows=readRows();primary=rows.find(q=>q.t===profile());
  first=rows.length?Math.min(...rows.map(q=>q.start)):0;
  lastAt=lastArrival(rows);span=lastAt-first;
  if(on())locate(plan.sec);
  drawRows()
 }
 function paint(){
  if(!on()&&!opened)return;
  const mark=Math.floor(at()*10)*2+(playing?1:0);
  if(mark===seen)return;seen=mark;
  if(on()){
   const v=kmh(),over=at()>=primary.end;
   const s=wall(at());
   if($('mbTime').textContent!==s)txt('mbTime',s);
   for(const id of ['trSpeed','mbSpeed']){
    const control=$(id);control.disabled=over||!!profile().locked;
    if(+control.value!==v)control.value=v
   }
   if($('mbKmh').textContent!==v+' km/h'){
    txt('mbKmh',v+' km/h');txt('trSpeedV',v+' km/h')
   }
   const text=pace(primary)+' · '+wall(primary.end)+' 到';
   if($('trTime').textContent!==text)txt('trTime',text)
  }
  if(!opened||!primary)return;
  txt('tmNow',on()?wall(at()):'');
  listBox.style.setProperty('--cursor',on()?ratio()*100+'%':'0%');
  for(const q of rows){
   const v=on()?speed(q):q.t.speed;
   const text=name(q.length)+' · '+v+' km/h · '+duration(q.seconds);
   if(q.detail.textContent!==text)q.detail.textContent=text;
   const phase=on()?pace(q):'';
   if(q.state.textContent!==phase)q.state.textContent=phase;
   q.bar.style.setProperty('--done',(on()?norm((at()-q.start)/q.seconds,0,1)*100:0)+'%')
  }
 }
 function controls(){
  dock.classList.toggle('planned',on());
  const mini=on()&&opened&&!!plan.compact;
  dock.classList.toggle('compressed',mini);
  $('tmMini').hidden=!on();txt('tmMini',mini?'展开':'缩略');
  $('tmMini').setAttribute('aria-expanded',String(!mini));
  document.body.classList.toggle('clockFocus',opened&&!collapsed&&!dock.hidden);
  const btn=$('mbTime'),tr=$('trTime');
  btn.setAttribute('aria-expanded',String(opened));btn.setAttribute('aria-label',on()?'时间轴 '+wall(at()):'时间轴');
  for(const k of [tr,btn]){k.setAttribute('aria-pressed',String(on()||opened));k.title=on()?'查看或关闭排期':'比较用时与设置出发时刻'}
  tr.hidden=active<0||!total||profile().hidden;
  if(!on())txt('trTime',tr.hidden?'时间轴':'时间轴 · '+duration(total*3.6/profile().speed));
  else txt('trTime',pace(primary)+' · '+wall(primary.end)+' 到');
  txt('mbTime',progress());
  $('trAll').disabled=!!plan;
  for(const el of [$('mbSeek'),$('trSeek')]){
   el.title=on()?'同步定位全部路线':'当前路线进度';
   el.setAttribute('aria-label',el.title)
  }
  if(on()){
   $('mbRate').value=$('trRate').value=plan.dial;
   $('mbRate').disabled=$('trRate').disabled=false;
   $('mbSpeed').disabled=$('trSpeed').disabled=!!profile().locked||at()>=primary.end;
   txt('trActual','共用时钟 '+plan.dial+'× · 用时 '+duration(primary.seconds));
   txt('mbKmh',kmh()+' km/h')
  }
 }
 function expose(v,small=false){
  opened=v;if(plan){plan.visible=v;plan.compact=v&&small}
  if(v){a.close();a.stop();drawMode(false);expanded=true;collapsed=false}
  rebuild();syncPlay();paint()
 }
 function enable(v){
  if(v===!!plan)return;
  if(v){
   if(active<0||!total||profile().hidden||!canJoin(profile()))throw Error('请先选择已绑定载具的路线');
   const was=parallel;parallel=true;resetPeers();
   if(!parallel){parallel=was;resetPeers();throw Error('路线过密，请先精简')}
   if(extra.length+1!==profiles.filter(canJoin).length){parallel=was;resetPeers();throw Error('存在不可用路线，请先检查或隐藏')}
   stop();plan={sec:0,dial:profile().rate,was,visible:opened}
  }else{
   stop();parallel=plan.was;plan=null;for(const t of profiles)delete t.pace;
   resetPeers()
  }
  if(unitView?.fleet)a.stop();
  expanded=true;collapsed=false;
  refresh();redraw();a.redraw();a.dirty()
 }
 function setStart(t,v){
  if(!M.valid(v))throw Error('出发日期仅可选当日或次日');
  if(t.locked||!canJoin(t))throw Error('路线已锁定、隐藏或未绑定载具');
  if(t.depart===v)return;
  if(plan){stop();plan.sec=0}
  t.depart=v;refresh();redraw();a.dirty()
 }
 function retime(t,v){
  if(!on()){delete t.pace;return}
  const q=rows.find(r=>r.t===t);if(!q)throw Error('该路线未参加排期');
  M.edit(q,at(),v)
 }
 function inspect(start){
  const all=readRows(),end=lastArrival(all);
  return {scheduled:on(),now:on()?wall(at()):null,rate:on()?plan.dial:null,first:start,total:all.length,
   lines:all.slice(start,start+5).map(q=>({name:q.t.name,depart:wall(q.start),kmh:on()?speed(q):q.t.speed,meters:+q.length.toFixed(2),seconds:+q.seconds.toFixed(3),arrival:wall(q.end),earlySeconds:+(end-q.end).toFixed(3),state:on()?pace(q):'预览'}))}
 }
 function command(op,args,find,need,num,sw){
  const [x,y]=args;
  if(op==='times'){
   need(args.length<2);return inspect(num(x??0,0,31))
  }
  if(op==='depart'){
   need(args.length===2);const t=profiles[find(x)];setStart(t,M.parse(y));
   return {route:t.name,depart:wall(t.depart),scheduled:on()}
  }
  need(args.length===1);
  if(x==='compact'){need(on(),'请先开启时间轴');expose(true,true)}
  else if(x==='show'||x==='hide')expose(x==='show');
  else if(x==='on'||x==='off'){
   enable(sw(x));expose(x==='on')
  }else{
   need(on(),'请先开启时间轴');const sec=M.parse(x)-first;
   need(sec>=0&&sec<=Math.ceil(span),'时刻超出排期');
   seek(sec)
  }
  return inspect(0)
 }
