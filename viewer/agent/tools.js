function agentTool(op,args){
 if(a.region?.active()&&!['scope','status','pause','landmarks'].includes(op))throw Error('正在框选，确认或退出后再操作。');
 if(['scope','refine','landmarks'].includes(op))return surveyTool(op,args);
 const [x,y,z,w]=args,r=a.travel;
 function need(ok,s){if(!ok)throw Error(s||'指令参数无效')}
 function num(v,l,h,int=true){
  const t=Number(v);need(v!==undefined&&v!==null&&String(v).trim()!==''&&Number.isFinite(t)&&t>=l&&t<=h&&(!int||Number.isInteger(t)),'参数范围 '+l+' – '+h);return t
 }
 function switcher(v){need(v==='on'||v==='off','请使用 on 或 off');return v==='on'}
 function fields(value,allow){
  const obj={};
  for(const f of value?value.split(','):[]){
   const [k,v,...other]=f.split('=');
   need(allow.includes(k)&&!Object.hasOwn(obj,k)&&!other.length&&v,'未知或重复参数');obj[k]=v
  }
  return obj
 }
 function uv(p){
  need(p,'缺少位置');
  if(p==='center')return [.5,.5];
  if(p.startsWith('@')||!p.includes(',')){
   const hit=anchorOf(p);need(hit,'地名不存在，请核对地图。');return [hit.x,hit.y]
  }
  const s=p.split(',');need(s.length===2,'坐标须为 u,v 或 @地名');return s.map(i=>num(i,0,1,false))
 }
 const grid=([u,v])=>[u*(a.nx-1),v*(a.ny-1)];
 function path(s,m=2){
  const coords=s==='marks'?a.marks().map(p=>[p.x,p.z]):s.split(';').map(p=>grid(uv(p)));
  need(coords.length>=m&&coords.length<=300,'请给出有效节点');return coords
 }
 function style(token,opt,moving=false,route=null){
  const n=['car','bus','van','boat','plane'].indexOf(token),j=/^id(\d+)$/.exec(token),k=/^uid(\d+)$/.exec(token);
  let s;
  if(k){
   const q=items.find(q=>q.uid===+k[1]);
   need(moving&&q&&!q.hidden&&!q.locked&&(!r.usesItem(q.uid)||route?.style?.uid===q.uid),'对象不可用或正在其他路线上');
   const pt=route.legs[0][0];need(Math.hypot((pt[0]/(a.nx-1)-q.u)*D.size[0],(pt[1]/(a.ny-1)-q.v)*D.size[1])<=3,'请从该模型当前位置绘制路线');
   s={...q}
  }else s=n>=0?initial(n):j?spec(+j[1]):null;
  need(s,'未找到模型');
  if(opt.speed){need(s.env!=='fixed');s.speed=Math.round(num(opt.speed,1,cap(s.env),false)*100)/100}
  if(opt.grade){need(s.env==='land');s.grade=num(opt.grade,1,45)}
  if(opt.size)s.m=num(opt.size,.1,5000,false);
  if(opt.alt){need(s.env==='air');s.alt=num(opt.alt,1,20000)}
  if(opt.angle)s.angle=num(opt.angle,-180,180,false);
  return s
 }
 function dirty(){a.dirty();a.redraw();refresh()}
 if(op==='shift'){
   need(args.length===2&&!relocating&&!pick,'请提供独立物件编号与目标位置');
   const q=items.find(it=>it.uid===num(x.replace(/^uid/,''),1,1e9));
   need(q&&!q.hidden,'找不到该物件，或物件已隐藏');
   const result=reposition(q,grid(uv(y)),true);
   need(!result.why,result.why);a.stop();dirty();return {uid:q.uid,u:q.u,v:q.v}
 }
 if(op==='extras'){
   need(args.length===1&&D.sandbox,'配景用于创意沙盘');
   const visible=switcher(x);return {visible,changed:toggleExtras(visible)}
 }
 if(['status', 'labels', 'objects', 'models'].includes(op))return describeMap();
 if(['locate', 'align'].includes(op))return alignModel();
 if(['measure', 'point', 'view', 'surface', 'flat'].includes(op))return mapView();
 if(['place', 'check', 'inspect', 'focus'].includes(op))return placeModel();
 if(['mark', 'prop', 'ink'].includes(op))return annotateMap();
 if(['layer', 'spin', 'labelsOn', 'clean', 'undo', 'redo', 'reset', 'save'].includes(op))return editView();
 return r.pilot(op,args,{need,num,path,style,fields,switcher})
 function describeMap(){
   if(op==='status'){
    need(!args.length);const q=r.current();
    return {page:D.title,buildings:a.scene.counts.features,buildingParts:a.scene.counts.buildings,liveBuildings:!!a.mask?.bodyKey,catalog:survey.size(),region:!!a.region?.read(),survey:lastSurvey?.report&&[lastSurvey.report.created,lastSurvey.report.skipped,lastSurvey.report.ms],metres:D.size,water:q.waterState,roads:!!a.scene.roadData,strict:!!r.snapshot().trips[q.idx].snapRoad,playing:q.playing,route:r.snapshot().trips[q.idx].name,kmh:q.speed,rate:q.rate,meters:+q.step.toFixed(2),length:+q.total.toFixed(2),parallel:r.snapshot().parallel,assets:items.length,marks:a.marks().length,selected:chosen?.obj?.uid??null,view:[Y,E,scale],styles:Array.from(btns,q=>[q.dataset.kind,q.textContent]).slice(0,12)}
   }
   if(['labels','objects','models'].includes(op)){
    need(args.length<=1);const src=op==='labels'?D.labels:op==='objects'?items:[...lib.values()],i=num(x??0,0,100000);
    return {total:src.length,first:i,rows:src.slice(i,i+10).map(q=>op==='labels'?[q.name.slice(0,60),q.x,q.y]:op==='objects'?[q.uid,q.id,q.u,q.v,q.m,!!q.locked]:[q.id,q.name.slice(0,64)])}
   }
 }
 function alignModel(){
   if(op==='locate'){
     need(args.length===1||args.length===3);
     return landmarks.locate(a,x,y,z).report
   }
   if(op==='align'){
     need(args.length===2||args.length===3||args.length===5);
     const m=/^(id|uid)(\d+)$/.exec(x);
     const q=x==='selected'?(chosen?.obj||(!ui.hidden&&current())):m?.[1]==='uid'?items.find(it=>it.uid===+m[2]):null;
     const fromLibrary=m?.[1]==='id'&&+m[2]>=5&&meshes.has(+m[2]);
     need(q||fromLibrary,'请指定已导入的 id 资产或已放置的 uid 对象。');
     if(q)need(!q.hidden&&!q.locked&&!r.usesItem(q.uid)&&!relocating&&!pick,'请先解除锁定、路线绑定或移位状态。');
     else need(items.length<120&&items.reduce((n,q)=>n+cost(q.id),cost(+m[2]))<=36000,'模型数量或面数超限');
     const target=q||{...spec(+m[2]),label:idName(+m[2])};
     const spot=landmarks.locate(a,y,w,args[4]);
     const {detail,...change}=landmarks.place(a,spot,meshes.get(target.id),target,z||'auto',q);
     const pt=grid([change.u,change.v]),why=checkBuild(target.id,pt);need(!why,why);
     a.stop();if(!q){target.uid=++serial;items.push(target)}
     if(target.originalM==null&&change.m!==target.m)target.originalM=target.m;
     Object.assign(target,change);const j=items.indexOf(target);
     select(target.id,j);dirty();
     if(q&&chosen?.obj===q)look([j,0,0,0,target,a.point(...pt)]);
     return {uid:target.uid,model:target.id,...detail}
   }
 }
 function mapView(){
   if(op==='measure'){if(x==='off'&&args.length===1)return a.ruler.run();need(args.length===2);return a.ruler.run(grid(uv(x)),grid(uv(y)))}
   if(op==='point'){
    need(args.length===1);const here=uv(x),pt=grid(here),z=a.point(...pt)[2];
    const valid=s=>!r.locate(initial(s),...pt,true).why;
    return {uv:here,heightM:+z.toFixed(2),waterMask:r.current().waterState,car:valid(0),boat:valid(3)}
   }
   if(op==='view'){
    need(args.length===3&&!flat&&!transition,'请先退出平铺并等待转场完成');
    const arr=[num(x,-360,360,false),num(y,7,90,false),num(z,.38,105,false)];
    a.stop();[Y,E,scale]=arr;refresh();return {view:arr}
   }
   if(op==='surface'){
    const b=Array.from(btns).find(q=>q.dataset.kind===x&&!q.disabled);
    need(args.length===1&&b&&!transition&&!flat,'该视图不可用');b.click();return {surface:b.textContent}
   }
   if(op==='flat'){
    need(args.length===1&&!transition,'转场中');if(flat!==switcher(x))$('morph').click();return {flat}
   }
 }
 function placeModel(){
   if(op==='place'||op==='check'){
    need(args.length>=2&&args.length<=4);
    const s=style(x,fields(z,['size','alt','angle','speed','grade'])),[u,v]=uv(y),pt=grid([u,v]);
    const test=r.locate(s,...pt,true);need(!test.why,test.why);const why=checkBuild(s.id,pt);need(!why,why);
    if(op==='check')return {valid:true,u,v,altitude:+test.p[2].toFixed(2)};
    need(items.length<120&&items.reduce((n,q)=>n+cost(q.id),cost(s.id))<=36000,'模型数量或面数超限');
    need(!w||w.length<=36,'名称过长');
    const q={...s,uid:++serial,u,v,label:w||idName(s.id)};
    items.push(q);select(q.id,items.length-1);dirty();return {uid:q.uid,model:s.id,u,v,size:s.m}
   }
   if(op==='inspect'){
    need(args.length===1);const j=items.findIndex(q=>q.uid===+x),q=items[j];
    need(q&&!q.hidden&&!r.usesItem(q.uid),'对象不可见或已绑定');
    const p=r.locate(q,...grid([q.u,q.v]),false);need(!p.why,p.why);
    a.stop();a.scene.locateUser(p.p,q);select(q.id,j);look([j,0,0,0,q,p.p]);return {uid:q.uid,size:q.m}
   }
   if(op==='focus'){need(args.length>0&&args.length<=2);const p=grid(uv(x)),width=num(y??1000,5,100000000,false);a.scene.focusOn(a.point(...p),innerWidth/width,false);return {width}}
 }
 function annotateMap(){
   if(op==='mark'){
    need(args.length>=2&&args.length<=3);const type=['flag','pin','star','ring'].indexOf(x);
    need(type>=0&&(!z||z.length<=36));return a.pinTool(type,grid(uv(y)),z||'')
   }
   if(op==='prop'){
    need(args.length>=2&&args.length<=3&&a.props.names.has(x),'设施类型不可用');
    const [u,v]=grid(uv(y)),angle=num(z??0,-180,180),q=a.props.snapshot();
    need(q.length<160);const test=r.locate({...initial(0),grade:40},u,v,true);need(!test.why,test.why);
    if(x==='airport'){
     const [X,Y]=a.point(u,v),c=Math.cos(angle*rad),s=Math.sin(angle*rad);
     for(const k of [-500,500])for(const l of [-140,140])need(Math.abs(X+k*c-l*s)<=D.size[0]/2&&Math.abs(Y+k*s+l*c)<=D.size[1]/2,'跑道超出地图')
    }
    q.push({x:u,z:v,id:x,angle});dirty();return {placed:x}
   }
   if(op==='ink'){
    need(args.length>=2&&args.length<=3&&/^#[0-9a-f]{6}$/i.test(x));
    const p=y.split(';').map(uv),width=num(z??4,2,12);
    need(p.length>=2&&p.length<=300&&a.pen.snapshot().lines.length<240);
    a.stop();a.pen.install({lines:[{p,c:x,w:width}]},false);dirty();return {points:p.length}
   }
 }
 function editView(){
   if(op==='layer'){
    need(args.length===2&&['roads','houses','transport'].includes(x));
    const el=$('vis_'+x);need(el&&!el.disabled,'当前图没有这个图层');el.checked=switcher(y);el.onchange();return {layer:x,mode:y}
   }
   if(['spin','labelsOn','clean'].includes(op)){
    need(args.length===1);const yes=switcher(x);
    if(op==='spin')need(!flat&&!transition,'请先退出平铺');
    if(op==='clean')a.cleanTool(yes);else if(op==='spin'?spin!==yes:labels!==yes)$(op==='spin'?'spin':'names').click();
    return {mode:x}
   }
   if(['undo','redo'].includes(op)){need(!args.length&&a.historyStep(op==='redo'),'没有可撤销或重做的操作');return {history:op}}
   if(op==='reset'||op==='save'){
    need(!args.length);if(op==='reset')$('reset').click();else a.save();return {event:op==='save'?'download requested':'reset'}
   }
 }
}
