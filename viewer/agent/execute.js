  // The operation has committed when the command returns. A hidden tab may
  // suppress animation frames, so do not hold the receipt hostage to paint.
  function afterPaint(){
    if(document.hidden)return Promise.resolve();
    return new Promise(done=>{
      const limit=setTimeout(done,240);
      requestAnimationFrame(()=>requestAnimationFrame(()=>{clearTimeout(limit);done()}));
    });
  }
  async function handle(msg){
    const [id,op,key,b,c,d,e,f]=msg.split('|');if(!/^[a-f0-9]{12}$/.test(id))return;
    $('liveStatus').dataset.received=Date.now();
    try{
      switch(op){
        case 'survey': return await mergeSurvey();
        case 'anchor': return await importAnchor();
        case 'buildings': return await replaceBuildings();
        case 'tool': return await runTool();
        case 'edit': return await editInstance();
        default: return await updateWorkshop();
      }
    }catch(err){info(err.message);if(dialog.open)txt('shStatus',err.message);report(id,'error',String(err.message).slice(0,200))}
    finally{for(const el of dialog.querySelectorAll('button,input,select'))el.disabled=false}
    async function mergeSurvey(){
       const scope=a.region.scope();
       if(!scope.canFetch||key!==String(scope.revision))throw Error('选区已改变，请重新读取范围。');
       const payload=JSON.parse(new TextDecoder().decode(Uint8Array.from(atob(b.slice(1)),z=>z.charCodeAt(0))));
       if(!Array.isArray(payload.area)||payload.area.some((t,i)=>Math.abs(t-scope.uv[i])>1e-7))throw Error('范围不一致。');
       survey.merge(payload);
       const data=a.region.scope();
       info('已读取 '+data.candidates+' 处候选建筑');
       report(id,'ok',JSON.stringify(data));return
    }
    async function importAnchor(){
       if(!/\.(glb|obj)$/i.test(key)||key.length>180||!/^\~\d{1,7}\./.test(f)||+f.slice(1,f.indexOf('.'))>5242880)throw Error('请选择最大 5 MiB 的本地静态 OBJ 或 GLB 文件。');
       const raw=bytes(f),existing=files.find(t=>sameMesh(t,f,raw));
       if(!existing&&(files.length>=128||files.reduce((n,t)=>n+(t.bytes||t.data.length*.75),0)+raw.byteLength>12582912))throw Error('请先清理模型库。');
       let added=false,i=existing?.id;
       if(!existing){
          const m=staticMesh(raw,key);m.low=studyMesh(m);
          i=next++;
          const form={name:key,data:f,id:i,bytes:raw.byteLength,settings:{...initial(i),m:clamp(+m.extent.toFixed(2),.1,5000)}};
          files.push(form);lib.set(i,form);meshes.set(i,m);added=true
       }
       let result;
       try{
         result=agentTool('align',['id'+i,b,c,...(d||e?[d,e]:[])])
       }catch(err){
         if(added&&!items.some(t=>t.id===i)){files.pop();lib.delete(i);meshes.delete(i);next=i}
         throw err
       }
       info('已对齐 · '+result.name);
       await afterPaint();
       report(id,'ok',JSON.stringify({...result,imported:added}));return
    }
    async function replaceBuildings(){
      const result=a.scene.replaceBodies(key,b);
      await afterPaint();
      info(result.changed?'已更新 '+result.features+' 处来源建筑，另存网页可保留。':'建筑图层已是此版本。');
      report(id,'ok',JSON.stringify(result));return
    }
    async function runTool(){
      const result=agentTool(key,msg.split('|').slice(3));
      const data=JSON.stringify(result);
      if(key==='refine')info(result.created?'已生成 '+result.created+' 处独立地标':result.existing?'已放置的地标已保留':'选区内未新增地标');
       else if(!['scope','landmarks','status'].includes(key))info('Agent · '+key+' 已执行');
      await afterPaint();
      report(id,'ok',data);return
    }
    async function updateWorkshop(){
     const h=history.at(-1),last=h&&items.find(o=>o.uid===h.uid);
     const isEdit=op==='remake'||op==='move'||op==='tint'||op==='undo';
     if(isEdit&&(!last||last.locked||a.travel.usesItem(last.uid)))throw Error('目标已锁定、绑定或没有上次放置的对象。');
     if(op==='undo'){
       if(dialog.open)dialog.close();
       if(h.old)Object.assign(last,h.old);else items.splice(items.indexOf(last),1);
       history.pop();select(0);a.dirty();a.redraw();info('已撤销上次搭建操作');report(id,'ok');return
     }
     let p,at,angle,bound=null;
     const stamp=key?.startsWith('地标:')||key?.startsWith('地标：');
     if(op==='make'||op==='remake'){
       p=shapeParams({kind:'form',name:b,size:+c,site:d,parts:e});
       if(stamp){
         const site=landmarks.locate(a,key.slice(3));
         bound=landmarks.place(a,site,quickMesh(p),formRole(p,5),f?'angle='+f:'auto',isEdit?last:null);
         at=[bound.u,bound.v]
       }else if(isEdit&&key==='原位'){
        at=[last.u,last.v];const test=a.travel.locate(p.site==='land'?{...initial(0),grade:40}:formRole(p,5),last.u*(a.nx-1),last.v*(a.ny-1),true);
        if(test.why)throw Error(test.why)
       }else at=nearest(p,key,isEdit?last:null);
       angle=f&&Number.isFinite(+f)?clamp(+f,-180,180):isEdit?last.angle:0
     }else if(isEdit){
       p=shapeParams(JSON.parse(lib.get(last.id).data.slice(1)));
       if(op==='tint'){
        if(!Object.hasOwn(pigment,key)||!Object.hasOwn(pigment,b)||key===b)throw Error('请指定不同的原色和目标色。');
        const parts=p.parts.split(';').map(t=>t.slice(1,t.indexOf(' '))===key?t[0]+b+t.slice(t.indexOf(' ')):t).join(';');
        if(p.parts===parts)throw Error('模型中未使用该颜色。');p=shapeParams({...p,parts})
       }
       at=op==='move'?nearest(p,key,isEdit?last:null):[last.u,last.v];angle=last.angle
     }else throw Error('未知操作。');
     const tris=quickMesh(p).tris.length;
     if(items.length>=120&&!isEdit||items.reduce((sum,q)=>sum+(isEdit&&q===last?0:cost(q.id)),tris)>36000)throw Error('模型或面数达到轻量预算，已暂停放置。');
     if(dialog.open&&recipeChanged)manualDraft={...recipe};
     a.close();openBuild(p);txt('shStatus','Agent 正在搭建'+shapeName(p)+'，即将放入地图。');
     for(const el of dialog.querySelectorAll('button,input,select'))el.disabled=el.id!=='shapeClose';
     await later(120);
     if(!dialog.open||!connected)throw Error('已取消本次放置。');
     const asset=stockShape(p);
     const [u,v]=at,xyz=a.point(u*(a.nx-1),v*(a.ny-1));
     const entry={...spec(asset),u,v,angle:bound?.angle??angle,uid:isEdit?last.uid:++serial,label:shapeName(p)};
     entry.bindSite=bound?.bindSite||(isEdit&&(key==='原位'||op==='tint')?last.bindSite:null);
     dialog.close();
     history.push({old:isEdit?{...last}:null,uid:entry.uid});if(history.length>32)history.shift();
     if(isEdit)Object.assign(last,entry);else items.push(entry);
     select(entry.id,isEdit?items.indexOf(last):items.length-1);a.dirty();a.redraw();
     if(entry.env==='air')xyz[2]+=entry.alt;
     const tall=asset&&meshes.get(entry.id)?.foot<.56&&entry.env==='fixed';
     a.scene.focusOn(xyz,Math.min(12,(tall?Math.min(innerWidth*.24,innerHeight*.43):150)/Math.max(1,p.size)),false,tall?{y:(D.angle||0)-34}:null);
     show(true);select(entry.id,isEdit?items.indexOf(last):items.length-1);ui.scrollTop=0;
     info('已'+(op==='tint'?'换色':op==='move'?'移动':op==='remake'?'更新':'放置')+' · '+shapeName(p)+'　'+p.parts.split(';').length+' 个零件'+(op!=='tint'&&key&&key!=='原位'?'　'+key:''));
     await afterPaint();
     report(id,'ok',bound?JSON.stringify({uid:entry.uid,...bound.detail}):'')
    }
    async function editInstance(){
      editSelected(key,[b,c,d,e,f]);await afterPaint();report(id,'ok')
    }
  }
