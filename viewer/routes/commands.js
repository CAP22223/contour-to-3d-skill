 // Only typed project operations. Never dispatch arbitrary page code or selectors.
function pilot(op,args,tool){
 const {need,num,path,style,switcher,fields}=tool, [x,y,z,w]=args;
 const find=name=>{
  if(!name||name==='.')return idx;
  const hit=profiles.map((t,i)=>t.name===name?i:-1).filter(i=>i>=0);
  need(hit.length===1,'路线名称不存在或不唯一');return hit[0]
 };
 const describe=()=>({route:profile().name,strict:!!profile().snapRoad,roads:!!a.scene.roadData,playing,env:current().env,kmh:timetable.kmh(),rate:timetable.dial(),scheduled:timetable.on(),count:profile().count,meters:+step.toFixed(2),length:+total.toFixed(2),parallel,lines:1+extra.length});
 const out=()=>{expanded=true;collapsed=false;syncPlay();redraw();a.redraw();return describe()};
 const playable=()=>need(total>0&&active>=0&&!profile().hidden&&!$('trPlay').disabled,'先绘制有效路线并添加载具');
 const writable=t=>need(!t.hidden&&!t.locked&&!t.pending,'该路线隐藏、已锁定或等待手动绑定');
 const v=profile();
 if(['timeline','times','depart'].includes(op))return timetable.command(op,args,find,need,num,switcher);
 if(op==='routes'){
  need(args.length<=1);snapshot();
  const start=num(x??0,0,31);return {first:start,total:profiles.length,routes:profiles.slice(start,start+8).map(t=>({name:t.name,model:t.object,strict:!!t.snapRoad,kmh:t.speed,at:Math.round(t.at),count:t.count,locked:!!t.locked,hidden:!!t.hidden}))}
 }
 if(['route','append','bind'].includes(op))return writeRoute();
 if(['speed','rate','fleet'].includes(op))return changeMotion();
 return controlPlayback();
 function writeRoute(){
    const create=op==='route',ext=op==='append';
    need(create?args.length>=3&&args.length<=4:ext?args.length===2:args.length>=2&&args.length<=3);
    let n=create?-1:find(x),t;
    if(create){
     need(x&&x.trim()===x&&x!=='.'&&x.length<=28&&!profiles.some(p=>p.name===x),'路线需使用不重复的名称，最多 28 字');
     const free=profiles.length===1&&v.name==='路线 1'&&!v.legs.length&&!v.pending&&!v.locked&&!v.hidden;
     need(free||profiles.length<32,'路线已满');
     n=free?0:profiles.length;t={...make(counter+1),name:x,legs:[path(z)]}
    }else{
     writable(profiles[n]);t={...profiles[n]};
     if(ext)t.legs=t.legs.concat([path(y,1)])
    }
    if(!ext){
     const opts=fields(create?w:z,['speed','rate','count','gap','alt','grade','size','snap']);
     if(opts.snap){need(create&&opts.snap==='road','新建时可选 snap=road');delete opts.snap;t.snapRoad=true;t.legs=roadPen.fit(t.legs);need(t.legs.length,'路线为空')}
     const s=y==='none'?null:style(y,opts,true,t);
     need(s||!Object.keys(opts).length,'未绑定载具时无需运动参数');
     need(!s||readyFor(s),'该模型不可移动或地图缺少水域数据');
     Object.assign(t,{style:s,object:s?.id??-1,speed:s?.speed??45,grade:s?.grade??18,count:num(opts.count??1,1,12),gap:num(opts.gap??120,10,1000),rate:num(opts.rate??1,1,100),at:0});
     need([1,2,5,10,30,100].includes(t.rate),'倍率不支持')
    }
    if(t.snapRoad){
     if(ext)t.legs=roadPen.fit(t.legs);
     roadPen.movement(t,t.legs)
    }
    const test=testRoute(t);need(!test.why&&test.total>0,test.why||'路线长度不足');
    need((t.count-1)*t.gap<=test.total,'线路短于队列长度');
    let count=test.points.length,nodes=t.legs.reduce((s,p)=>s+p.length,0);
    for(let i=0;i<profiles.length;i++)if(i!==n){const q=profiles[i];nodes+=q.legs.reduce((s,p)=>s+p.length,0);count+=testRoute(q).points?.length||0}
    need(count<=200000&&nodes<=120000&&t.legs.length<=35000,'线路过密');
    stop();a.stop();nodesOff();drawMode(false);v.at=step;if(ext&&n===idx)t.at=step;
    delete t.pace;profiles[n]=t;if(create)counter++;
    idx=n;active=t.object;accept(test);step=t.at||0;list();refresh();a.dirty();return out()
 }
 function changeMotion(){
    need(args.length>=1&&args.length<=2);playable();
    const j=op!=='fleet'&&y?find(y):idx,t=profiles[j];writable(t);
    need(canJoin(t),'路线未绑定可用载具');
    const values={};
    if(op==='speed')values.speed=Math.round(num(x,1,mobility.cap(t.style.env),false)*100)/100;
    if(op==='rate'){values.rate=num(x,1,100);need([1,2,5,10,30,100].includes(values.rate),'倍率不支持')}
    if(op==='fleet'){
     values.count=num(x,1,12);values.gap=num(y??t.gap,10,1000);
     need((values.count-1)*values.gap<=total,'线路短于队列长度')
    }
    if(playing)advance(performance.now());
    if(values.speed)timetable.retime(t,values.speed);
    if(values.rate&&timetable.on())timetable.setRate(values.rate);else Object.assign(t,values);
    if(values.speed)t.style.speed=values.speed;
    refresh();a.dirty();return {...out(),updated:t.name,...values}
 }
 function controlPlayback(){
   if(op==='select'){
    need(args.length===1);const i=find(x);
    need(!profiles[i].hidden,'路线已隐藏');
    if(i!==idx){if(!profiles[i].style||!switchLine(profiles[i].style))change(i);a.dirty()}
    return out()
   }
   if(op==='pause'){need(!args.length);stop();return describe()}
   if(op==='play'||op==='resume'){
    need(!args.length);playable();if(!playing)toggle();need(playing,'无法启动该路线');return out()
   }
   if(op==='parallel'){
    need(!timetable.engaged(),'已有排期。退出请用 timeline off');need(args.length===1);playable();const yes=switcher(x);
    if(yes)need(profiles.filter(canJoin).length>1,'需要两条可播放的路线');
    if(yes!==parallel)changeGroup();
    need(yes===parallel&&(!yes||extra.length),'可并行路线不足或节点过密');return out()
   }
   if(op==='rewind'){need(!args.length);playable();$('trStart').click();return out()}
   if(op==='follow'){need(args.length===1);playable();const yes=switcher(x);if(!!unitView?.fleet!==yes)$('mbFollow').click();return describe()}
   if(op==='seek'){
    need(args.length===1);playable();$('trSeek').value=Math.round(num(x,0,100,false)*100);$('trSeek').oninput();return out()
   }
   throw Error('未支持的工具指令')
 }
}
