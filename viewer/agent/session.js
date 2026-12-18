  // Only the opt-in, local, per-page link has a command channel.
 if(location.hostname==='127.0.0.1'&&/^\/[a-f0-9]{32}\/$/.test(location.pathname)){
  let received='',failed=0,timeout,connected=true,polling=false;
  const history=[],later=ms=>new Promise(resolve=>setTimeout(resolve,ms)),pause=$('shConnect');
  function info(s){
    txt('liveStatus',s);$('liveStatus').hidden=false;clearTimeout(timeout);
    timeout=setTimeout(()=>$('liveStatus').hidden=true,3400)
  }
  function waiting(){pause.hidden=false;txt('shConnect',connected?'已连接 Agent · 暂停接收':'继续接收 Agent 指令')}
  function anchorOf(key){
    const name=key?.startsWith('@')?key.slice(1):key;
    if(!name)return null;
    const rows=D.labels.filter(l=>l.name===name||l.local===name);
    if(rows.length>1)throw Error('地名不唯一，请先核对地图。');
    return rows[0]
  }
  function nearest(p,name,skip){
    let anchor=anchorOf(name),near=false;
    if(!anchor&&name?.endsWith('附近')){anchor=anchorOf(name.slice(0,-2));near=true}
    if(!anchor&&name&&name!=='中心')throw Error('找不到地名「'+name+'」，已保留当前场景。');
    const x=anchor?.x??.5,y=anchor?.y??.5,w=D.size[0],h=D.size[1],step=Math.max(1.5,Math.min(w,h)/900);
    const role=p.site==='land'?{...initial(0),grade:40}:formRole(p,5);
    const max=near?Math.min(180*step,Math.max(40,Math.min(w,h)*.04)):0;
    for(let i=0;i*step<=max;i++){
     const r=i*step;
     for(let n=0;n<(i?32:1);n++){
       const dir=n*Math.PI/16,u=x+Math.cos(dir)*r/w,v=y+Math.sin(dir)*r/h;
       if(Math.min(u,v,1-u,1-v)<0)continue;
       const test=a.travel.locate(role,u*(a.nx-1),v*(a.ny-1),true);
       if(test.why){
         if(!near)throw Error((p.site==='land'?test.why.replace('车辆','地面模型'):test.why)+'，未移动到别处。');
         continue
       }
       if(items.some(o=>o!==skip&&Math.hypot((u-o.u)*w,(v-o.v)*h)<(near?(o.m+p.size)*.65+4:.05))){
         if(!near)throw Error('该地名已有模型。请原位修改或明确指定附近。');
         continue
       }
       if(!near||role.env==='air'||a.scene.clearAt(test.p,p.size))return [u,v]
     }
    }
    throw Error(p.site==='water'?'附近没有可核验的水面，未放置。':'附近没有合适的地面，未放置。')
  }
// @include agent/tools
  let toolReply='';
  function report(id,state,reply=''){
    const bytes=new TextEncoder().encode(reply);
    toolReply=bytes.length>4340?'':btoa(String.fromCharCode(...bytes));
    const el=$('liveStatus');el.dataset.action=id;el.dataset.result=state;
    el.dataset.finished=Date.now()
  }
// @include agent/selection
// @include agent/execute
// @include agent/poll
  pause.onclick=()=>{connected=!connected;waiting();if(connected){failed=0;poll()}};
  waiting();setTimeout(poll,400)
 }
