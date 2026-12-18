  function editSelected(key,params){
 const target=chosen?.obj||(!ui.hidden&&current()),j=items.indexOf(target);
 if(key!=='selected'||j<0||!target||target.locked||target.hidden||relocating||pick||dialog.open||a.travel.usesItem(target.uid))throw Error('请在地图双击选中一件未锁定、未绑定路线的手动模型。');
 const t={...target},fields=new Map();
 for(const s of params){
   if(!s)continue;
   const m=/^(size|angle|east|north|color|from|place|speed|alt)=([^=|]{1,60})$/.exec(s);
   if(!m||fields.has(m[1]))throw Error('属性无效或重复。');
   fields.set(m[1],m[2])
 }
 if(!fields.size)throw Error('未给出需要修改的属性。');
 function number(k,min,max,def){
  if(!fields.has(k))return def;
  const v=Number(fields.get(k));if(!Number.isFinite(v)||v<min||v>max)throw Error('超出范围 · '+k);return v
 }
 t.m=number('size',.1,5000,t.m);t.angle=number('angle',-180,180,t.angle);
 if(fields.has('speed')){
  if(t.env==='fixed')throw Error('静态模型不能设置速度。');
  t.speed=number('speed',1,mobility.cap(t.env),t.speed)
 }
 if(fields.has('alt')){
  if(t.env!=='air')throw Error('只有空中模型支持离地高度。');
  t.alt=number('alt',1,20000,t.alt);t.amsl=false
 }
 if(fields.has('place')){
  const e=anchorOf(fields.get('place'));
  if(!e)throw Error('未匹配地图地名。');t.u=e.x;t.v=e.y
 }
 t.u+=number('east',-D.size[0],D.size[0],0)/D.size[0];
 t.v-=number('north',-D.size[1],D.size[1],0)/D.size[1];
 if(Math.min(t.u,t.v)<0||Math.max(t.u,t.v)>1)throw Error('位置超出地图。');
 const pt=[t.u*(a.nx-1),t.v*(a.ny-1)],test=a.travel.locate(t,...pt,true),why=checkBuild(t.id,pt)||test.why;
 if(why)throw Error(why);
 const c=fields.get('color'),from=fields.get('from');
 if(c&&!Object.hasOwn(pigment,c)||from&&!c)throw Error('请指定有效的目标色。');
 if(from){
   const data=lib.get(t.id)?.data;
   if(!data?.startsWith('!')||!Object.hasOwn(pigment,from))throw Error('分色修改仅支持组合模型。');
   const p=shapeParams(JSON.parse(data.slice(1)));
   if(p.kind!=='form')throw Error('请使用整体换色。');
   const parts=p.parts.split(';').map(s=>s.slice(1,s.indexOf(' '))===from?s[0]+c+s.slice(s.indexOf(' ')):s).join(';');
   if(parts===p.parts)throw Error('原色不存在或没有变化。');
   t.id=stockShape({...p,parts});delete t.tint
 }else if(c)t.tint=c;
 const inCard=!!chosen;
 a.stop();if(t.m!==target.m&&target.originalM==null)t.originalM=target.m;Object.assign(target,t);select(t.id,j);a.dirty();a.redraw();
 if(inCard){
   a.scene.locateUser(a.point(...pt),t);
   look([j,0,0,0,target,test.p])
 }
 info('已修改选中模型 · '+(t.label||idName(t.id)))
}
