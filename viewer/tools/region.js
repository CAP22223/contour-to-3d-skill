function setupRegion(a,stored){
 const panel=$('rgLayer'),pad=$('rgPane'),rect=$('rgFrame'),ticks=$('rgTicks'),ok=$('rgConfirm'),trigger=$('mvRegion');
 const [W,H]=D.size,frame=a.mask?.frame,real=frame?.crs==='EPSG:3857'&&frame?.box?.length===4;
 const valid=x=>Array.isArray(x)&&x.length===4&&x.every(v=>Number.isFinite(v)&&v>=0&&v<=1)&&x[2]>x[0]&&x[3]>x[1];
 let keep=valid(stored)?stored:null,box=null,remember=null,offsetX=0,offsetY=0,factor=1,drag=null,serial=0;
 const norm=x=>Math.round(x*1e8)/1e8;
 const def=()=>.97*Math.min(innerWidth/W,Math.max(innerHeight*.7,innerHeight-150)/H);
 const linked=()=>!$('shConnect').hidden&&!$('shConnect').innerText.includes('继续')&&location.protocol==='http:';
 function draw(){
  if(!remember)return;
  Y=0;E=90;relief=0;focus=-1;spin=false;flat=true;localPivot=null;scale=factor/viewUnits;ox=offsetX/innerWidth;oy=(offsetY+.5*innerHeight)/innerHeight-.506;
  refresh();paint()
 }
 function screen(u,v){return [innerWidth/2+offsetX+(u-.5)*W*factor,innerHeight/2+offsetY+(v-.5)*H*factor]}
 function inv(x,y){return [clamp(.5+(x-innerWidth/2-offsetX)/(factor*W),0,1),clamp(.5+(y-innerHeight/2-offsetY)/(factor*H),0,1)]}
 function paint(){
  const show=valid(box);rect.hidden=!show;ok.disabled=!show;$('rgReset').disabled=!show;
  const link=linked();$('rgLink').classList.toggle('ok',link);txt('rgLink',link?'Agent 已连接':'离线网页');
  txt('rgConfirm',link?'确认范围':'导出范围');
  if(!show){txt('rgValue','拖动框选地图范围');txt('rgHelp','滚轮缩放 · 右键拖动平移');return}
  const [a0,b0,c0,d0]=box,[x,y]=screen(a0,b0),[x2,y2]=screen(c0,d0),w=x2-x,h=y2-y;
  Object.assign(rect.style,{top:y+'px',left:x+'px',width:w+'px',height:h+'px'});
  txt('rgValue',Math.round(W*(c0-a0))+' × '+Math.round(H*(d0-b0))+' 米');
  txt('rgHelp',link?'确认后，Agent 可读取这片范围':'保存供 Agent 读取的范围文件');
  ticks.replaceChildren();const used=[];
  for(const q of D.labels){
    if(q.x<a0||q.y<b0||q.x>c0||q.y>d0)continue;
    const [xx,yy]=screen(q.x,q.y);
    if(xx<6||xx>innerWidth-6||yy<5||yy>innerHeight-5)continue;
    const el=document.createElement('span');Object.assign(el.style,{left:xx-x-2+'px',top:yy-y-2+'px'});
    const width=clamp((q.name||'').length*12+12,42,178);
    if(yy>35&&xx>width/2&&xx+width/2<innerWidth&&!used.some(([u,v,r])=>Math.abs(yy-v)<33&&Math.abs(xx-u)<(width+r)/2+7)){
      const label=document.createElement('b');label.textContent=q.name;el.append(label);used.push([xx,yy,width])
    }
    ticks.append(el)
  }
 }
 function open(){
  if(remember||transition||!a.ready())return;
  a.close();a.travel.stop();a.stop();if(!gl)wake();
  remember={az:Y,el:E,relief,flat,kind,labels,ox,oy,scale,localPivot,focus,before};
  document.body.classList.add('rgOn');panel.hidden=false;
  txt('rgCity',D.title);labels=false;kind=D.original?0:initial;flat=true;markFlat();
  factor=def();offsetX=offsetY=0;box=keep?.slice()||null;drag=null;draw();$('rgCancel').focus({preventScroll:true})
 }
 function close(){
  if(!remember)return;panel.hidden=true;document.body.classList.remove('rgOn');drag=null;
  const c=remember;remember=null;
  [Y,E,relief,flat,kind,labels,ox,oy,scale,localPivot,focus,before]=[c.az,c.el,c.relief,c.flat,c.kind,c.labels,c.ox,c.oy,c.scale,c.localPivot,c.focus,c.before];
  markFlat();refresh()
 }
 function corner(x,y){
  if(!valid(box))return null;
  for(const i of [0,2])for(const j of [1,3]){
    const [u,v]=screen(box[i],box[j]);
    if(Math.hypot(u-x,v-y)<16)return [box[2-i],box[4-j]]
  }
 }
 function bound(){offsetX=clamp(offsetX,-W*factor*.52,W*factor*.52);offsetY=clamp(offsetY,-H*factor*.52,H*factor*.52)}
 pad.onpointerdown=e=>{
   if(drag||!e.isPrimary)return;
   e.preventDefault();pad.setPointerCapture(e.pointerId);
   const x=e.clientX,y=e.clientY,pan=e.button>0||e.shiftKey;
   drag={id:e.pointerId,to:corner(x,y)||inv(x,y),old:box,pan,x,y,offsetX,offsetY};
   if(!pan)box=null;pad.style.cursor=pan?'grabbing':'crosshair'
 };
 pad.onpointermove=e=>{
  const x=e.clientX,y=e.clientY;
  if(!drag){pad.style.cursor=corner(x,y)?'move':e.shiftKey?'grab':'crosshair';return}
  if(drag.id!==e.pointerId)return;
  if(drag.pan){offsetX=drag.offsetX+x-drag.x;offsetY=drag.offsetY+y-drag.y;bound();return draw()}
  const [u,v]=drag.to,[i,j]=inv(x,y);
  box=[Math.min(i,u),Math.min(j,v),Math.max(i,u),Math.max(j,v)].map(norm);paint()
 };
 pad.onpointerup=e=>{if(e.pointerId!==drag?.id)return;
  if(!drag.pan){
   pad.onpointermove(e);
   if(!valid(box)||Math.min((box[2]-box[0])*W,(box[3]-box[1])*H)<1)box=drag.old
  }
  drag=null;pad.style.cursor='crosshair';paint()
 };
 pad.onpointercancel=()=>{box=drag?.old||box;drag=null;paint()};
 pad.oncontextmenu=e=>e.preventDefault();
 pad.onwheel=e=>{
  e.preventDefault();e.stopPropagation();if(drag)return;
  const m=clamp(factor*Math.exp(-clamp(e.deltaY,-220,220)*.0016),def()*.45,def()*70)/factor;
  offsetX=offsetX*m+(e.clientX-innerWidth/2)*(1-m);offsetY=offsetY*m+(e.clientY-innerHeight/2)*(1-m);factor*=m;bound();draw()
 };
 function inform(msg){const el=$('liveStatus');txt('liveStatus',msg);el.hidden=false;setTimeout(()=>{if(el.innerText===msg)el.hidden=true},4400)}
 function describe(b,more=false){
   if(!valid(b))throw Error('请先在工具里框选地标并确认范围。');
   const r={kind:'ct3-region-v1',title:D.title,revision:serial,mapKey:a.mask?.bodyKey||frame?.image||'',crs:frame?.crs||'LOCAL',uv:b.slice(),size_m:[Math.round(W*(b[2]-b[0])*100)/100,Math.round(H*(b[3]-b[1])*100)/100]};
   if(frame?.box){
     const [l,s,h,n]=frame.box;
     r.bounds=[l+(h-l)*b[0],n-(n-s)*b[3],l+(h-l)*b[2],n-(n-s)*b[1]].map(norm);
     if(real)r.lonlat=r.bounds.map((x,i)=>norm(i%2?Math.atan(Math.sinh(x/6378137))*180/Math.PI:x*180/(Math.PI*6378137)))
   }
   const places=survey.candidates(b);r.candidates=places.length;r.names=places.slice(0,more?112:14).map(p=>p.name.slice(0,33));
   r.ground=real;const source=survey.coverage(b);r.coverage=source?.edition||null;r.omitted=source?.omitted||0;r.canFetch=real&&/^[A-Fa-f0-9]{64}$/.test(r.mapKey);
   return r
 }
 ok.onclick=()=>{
   if(!valid(box)||drag)return;keep=box.slice();serial++;
   const info=describe(keep,true),link=linked();close();
   if(!link){
    const blob=new Blob([JSON.stringify(info,null,2)],{type:'application/json'}),href=URL.createObjectURL(blob);
    const el=document.createElement('a');el.href=href;el.download=String(D.title||'3D').replace(/[\\/:*?"<>|]/g,'_').slice(0,50)+'-地标范围.json';el.click();setTimeout(()=>URL.revokeObjectURL(href),18000)
   }
   inform(link?'已确认范围 · Agent 可读取选区':'已导出地标范围 · 可交给 Agent')
 };
 $('rgCancel').onclick=close;$('rgReset').onclick=()=>{box=null;paint()};
 trigger.onclick=open;
 addEventListener('keydown',e=>{if(!remember)return;e.stopImmediatePropagation();if(e.key==='Escape'){e.preventDefault();close()}else if(e.key==='Enter'&&!e.target.closest?.('button'))ok.click()},true);
 addEventListener('resize',()=>{if(remember)requestAnimationFrame(draw)});
 return {scope:()=>{if(remember)throw Error('选区尚未确认。');return describe(keep)},read:()=>keep?.slice()||null,active:()=>!!remember,revision:()=>serial,restore:b=>{if(valid(b)){keep=b.slice();serial++}},describe,open}
}
