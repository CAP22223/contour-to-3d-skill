function surveyList(scope,off){
  const candidates=survey.candidates(scope?.uv||[0,0,1,1]);
  if(!Number.isInteger(off)||off<0)throw Error('分页起点应为非负整数。');
  const rows=candidates.slice(off,off+7).map(q=>{
    const uid=items.find(m=>m.bindSite?.gid===q.gid||m.bindSite?.source===q.source)?.uid;
    return {name:q.name,gid:q.gid,type:q.type,source:q.source,parts:q.parts.length,metres:q.h||null,estimated:q.estimated,uid:uid||null,reason:uid?undefined:lastSurvey?.skip.get(q.gid)}
  });
  return {scope:scope?'region':'page',edition:survey.catalog?.edition||null,revision:scope?.revision,omitted:survey.catalog?.omitted||0,count:candidates.length,offset:off,next:off+7<candidates.length?off+7:null,rows}
}
function surveyBatch(mode,boundary,auto=false){
  if(!survey.catalog)throw Error('本图没有可核验的建筑目录。请用选区的地理范围重新取图，不要猜测地标位置。');
  if(!boundary&&mode==='scope')throw Error('请先确认地图范围。');
  const entries=survey.candidates(boundary||[0,0,1,1]).filter(q=>mode!=='main'||q.main);
  const done=[],prior=[],skip=new Map(),start=performance.now();
  let used=items.reduce((n,m)=>n+cost(m.id),0);
  for(let i=0;i<entries.length;i++){
    const q=entries[i],key=q.gid;
    try{
      const site=survey.profile(q),{u,v}=site;
      if(items.some(r=>r.bindSite?.gid===key||r.bindSite?.source===q.source)){prior.push(q);continue}
      if(items.some(r=>!r.hidden&&r.env==='fixed'&&landmarks.inside([(r.u-.5)*D.size[0],(r.v-.5)*D.size[1]],site.t)&&!site.loops.slice(1).some(t=>landmarks.inside([(r.u-.5)*D.size[0],(r.v-.5)*D.size[1]],t))))throw Error('轮廓内已有固定模型。');
      if(items.length>=120||files.length>=128||used>=36000)throw Error('当前地图的轻量预算已用完。');
      const test=a.travel.locate(initial(5,'fixed'),u*(a.nx-1),v*(a.ny-1),true);
      if(test.why)throw Error(test.why);
      let mat,raw,best;
      const avail=36000-used,per=avail/(entries.length-i);
      for(let tier=0;tier<3;tier++){
        try{
          const rec={kind:'survey',gid:key,tier},m=survey.mesh(rec),cost=m.tris.length;
          if(cost<=avail&&(!best||best.m.tris.length>cost))best={rec,m};
          if(cost<=avail&&(q.main||i<3||cost<per*1.4||tier===2))break
        }catch(e){if(tier===2&&!best)throw e}
      }
      if(!best)throw Error('剩余面数不足。');
      mat=best.m;raw=best.rec;
      const id=stockShape({...raw,size:mat.extent},mat),bindSite={key:'s'+key.replaceAll('-','')+'-1',method:'survey',source:q.source,gid:key,name:q.name,u,v,origin:[u,v],parts:[]};
      const m={...spec(id),u,v,uid:++serial,angle:0,label:q.name.slice(0,36),m:mat.extent,env:'fixed',bindSite};
      items.push(m);used+=mat.tris.length;done.push({name:q.name,uid:m.uid})
    }catch(e){skip.set(key,e.message||'生成未完成。')}
  }
  if(done.length){sync();if(!auto)a.dirty();a.redraw();refresh()}
  const report={mode,found:entries.length,created:done.length,existing:prior.length,skipped:skip.size,
    omitted:survey.catalog.omitted||0,faces:used,ms:Math.round((performance.now()-start)*10)/10,
    added:done.slice(0,10),issues:[...skip].slice(0,4).map(([k,e])=>[survey.get(k).name,e])};
  lastSurvey={report,skip};return report
}
function seedSurvey(mode){
  const how=mode==='scope'?mode:survey.catalog?.mode;
  if(!['all','main','scope'].includes(how))return;
  try{
    const B=how==='scope'?a.region?.read():null;if(B&&!survey.coverage(B))throw Error('当前范围尚无建筑目录。');
    const r=surveyBatch(how,B,true);
    if(!r.created&&!r.existing)say(r.issues[0]?.[1]||'没有匹配到可单独建模的建筑。',true)
  }catch(e){say(e.message,true)}
}
function surveyTool(op,args){
  if(op==='scope'&&!args.length)return a.region.scope();
  if(op==='landmarks'&&args.length<=1)return surveyList(a.region.read()?a.region.scope():null,Number(args[0]||0));
  if(op==='refine'&&args.length<=1){
    const scope=a.region.scope();
    if(!scope.ground)throw Error('该图没有地理坐标，不能联网匹配真实建筑。');
    if(args.length&&String(scope.revision)!==args[0])throw Error('选区已更新，请重新读取范围。');
    if(!scope.coverage)throw Error('当前范围缺少建筑目录，得到联网许可后请先运行 fetch 并重新读取选区。');
    return surveyBatch('scope',scope.uv)
  }
  throw Error('请使用 tool scope、tool landmarks [offset] 或 tool refine [revision]。')
}
