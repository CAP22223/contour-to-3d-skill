  // One page, one outstanding operation. Retry the acknowledgement only.
  let linked=false,unsent=null;
  const requestOptions={credentials:'omit',redirect:'error',cache:'no-store'};
  async function handshake(){
    const rsp=await fetch('hello/1',{...requestOptions,method:'POST'});
    if(!rsp.ok||await rsp.text()!=='1 live regions layers')throw Error('版本不匹配');
    linked=true;
  }
  function canDeliver(id,msg){
    return id!==received&&!a.waitDraft&&a.ready()&&a.travel?.current().waterState!=='loading'&&(/^.{12}\|tool\|(pause|status)$/.test(msg)||!viewDrag&&document.activeElement!==$('shArgs')&&!dialog.querySelector(':active')&&!pick&&!document.querySelector('#objectBox:not([hidden]),#markbox:not([hidden]),#propBox:not([hidden]),#inkPanel:not([hidden]),#tripBox:not([hidden])')&&!$('info').open&&!dialog.open&&!transition&&!relocating&&!$('mbSeek').matches(':active'));
  }
  async function flushReceipt(){
    if(!unsent)return;
    const {url,body}=unsent;
    const rsp=await fetch(url,{...requestOptions,method:'POST',body});
    if(!rsp.ok)throw Error('指令回执未确认');
    unsent=null;
  }
  async function poll(){
    if(!connected||polling)return;
    polling=true;
    try{
      if(!linked)await handshake();
      await flushReceipt();
      const res=await fetch('changes',requestOptions);
      if(!res.ok)throw Error('连接中断');
      const msg=(await res.text()).trim(),id=msg.slice(0,12);
      if(connected&&/^[a-f0-9]{12}\|/.test(msg)){
        if(canDeliver(id,msg)){received=id;await handle(msg)}
        const state=$('liveStatus').dataset;
        if(state.action===id){
          unsent={url:id+'/'+state.result,body:toolReply};
          await flushReceipt();
        }
      }
      failed=0;
    }catch{
      if(++failed>=4){linked=false;connected=false;info('本机连接已结束，可继续手动编辑和另存。');waiting();return}
    }finally{polling=false}
    if(connected)setTimeout(poll,185)
  }
