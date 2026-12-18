
function setupInk(a,state){
 const cv=$('inkSurface'),g=cv.getContext('2d'),ui=$('inkPanel'),bar=$('inkColors'),tool=$('drawInk');
 let lines=state?.lines||[],color=state?.color||'#ed353a',width=state?.width||4,redo=[],stroke=null,on=false;
 const palette=['#ed353a','#fc941e','#1564f8','#079973','#202a3e','#ffffff'];
 const custom=document.createElement('input');custom.type='color';custom.setAttribute('aria-label','自定义画笔颜色');custom.title='自定义颜色';
 function sync(){
   tool.style.setProperty('--ink',color);custom.value=color;
   for(const b of bar.querySelectorAll('button')){b.classList.toggle('selected',b.dataset.color===color);b.setAttribute('aria-pressed',String(b.dataset.color===color))}
   $('inkWidth').value=width;txt('inkWidthV',width+' px');
   $('inkUndo').disabled=!lines.length||!!lines.at(-1)?.locked;$('inkClear').disabled=!lines.some(q=>!q.locked);$('inkRedo').disabled=!redo.length
 }
 function set(c){color=c;sync()}
 palette.forEach((c,i)=>{const b=document.createElement('button');b.title=['红色','橙色','蓝色','绿色','深灰','白色'][i];b.setAttribute('aria-label',b.title);b.style.setProperty('--tint',c);b.dataset.color=c;b.onclick=()=>set(c);bar.append(b)});
 custom.oninput=()=>set(custom.value);bar.append(custom);$('inkWidth').oninput=e=>{width=+e.target.value;sync()};
 function paint(q){
   let start=false;g.beginPath();
   for(const pt of q.p){
    if(!pt){start=false;continue}
    const [x,y]=a.proj(a.point(pt[0]*(a.nx-1),pt[1]*(a.ny-1)));
    if(!start){g.moveTo(x,y);g.lineTo(x+.01,y+.01);start=true}else g.lineTo(x,y)
   }
   g.strokeStyle=q.c;g.lineWidth=q.w;g.stroke()
 }
 function draw(){
   if(!a.ready()||(!lines.length&&!stroke&&!cv.width))return;
   if(!lines.length&&!stroke){if(cv.width)cv.width=0;return}
   const px=Math.min(2,devicePixelRatio||1),w=Math.round(innerWidth*px),h=Math.round(innerHeight*px);
   if(w!==cv.width||h!==cv.height){cv.width=w;cv.height=h;g.setTransform(px,0,0,px,0,0)}
   g.clearRect(0,0,innerWidth,innerHeight);g.lineJoin='round';g.lineCap='round';
   for(const q of lines)if(!q.hidden)paint(q);if(stroke)paint(stroke)
 }
 function finish(){
  if(stroke?.p.some(Boolean)){
    if(lines.length>=240){const k=lines.findIndex(q=>!q.locked);if(k<0){stroke=null;draw();txt('inkHint','笔迹已满，请先解锁并清理部分笔迹。');return}lines.splice(k,1)}lines.push({p:stroke.p,c:stroke.c,w:stroke.w});redo=[];a.dirty();
    txt('inkHint','已画 '+lines.length+' 笔。完成后可旋转、缩放，也可以另存。')
  }else if(stroke)txt('inkHint','请在地形或水面上圈画。图外不留笔迹。')
  stroke=null;sync();draw()
 }
 function show(v){
   if(v){a.stop();contacts.clear();if(transition){[Y,E,relief,ox,oy]=transition.to;transition=null;markFlat();refresh()}}
   else if(stroke)finish();
   on=v;ui.hidden=!v;tool.setAttribute('aria-pressed',String(v));document.body.classList.toggle('penLock',v);
   if(a.ready())refresh();
   for(const id of ['spin','morph','moveMap','reset','in','out'])if($(id))$(id).disabled=v||(id==='spin'&&flat);
   sync()
 }
 $('inkDone').onclick=()=>show(false);$('inkSave').onclick=()=>{if(stroke)finish();a.save()};
 $('inkUndo').onclick=()=>{if(lines.length&&!lines.at(-1).locked){redo.push(lines.slice());lines.pop();sync();draw();a.dirty()}};
 $('inkRedo').onclick=()=>{if(redo.length){lines=redo.pop();sync();draw();a.dirty()}};
 $('inkClear').onclick=()=>{if(lines.length){redo.push(lines);lines=lines.filter(q=>q.locked);sync();draw();a.dirty()}};
 const block=e=>{e.stopImmediatePropagation();if(e.cancelable)e.preventDefault()};
 function add(e,force){
   const x=e.clientX,y=e.clientY;
   if(!force&&Math.hypot(x-stroke.x,y-stroke.y)<1.8)return;
   let p=a.hit(x,y);
   if(p)stroke.p.push([+(p[0]/(a.nx-1)).toFixed(7),+(p[1]/(a.ny-1)).toFixed(7)]);
   else if(stroke.p.at(-1))stroke.p.push(null);
   stroke.x=x;stroke.y=y;
   if(stroke.p.length>3600){finish();return}
   draw()
 }
 for(const event of ['pointerdown','pointermove','pointerup','pointercancel','lostpointercapture','dblclick','contextmenu','wheel']){
  a.stage.addEventListener(event,e=>{
   if(!on)return;block(e);
   if(event==='pointerdown'&&e.button===0&&!stroke){
     a.stop();a.stage.setPointerCapture(e.pointerId);stroke={p:[],id:e.pointerId,c:color,w:width,x:e.clientX,y:e.clientY};add(e,true)
   }else if(stroke&&e.pointerId===stroke.id){
     if(event==='pointermove')add(e,false);
     else if(event==='pointerup'){add(e,false);finish()}
     else if(event==='pointercancel'||event==='lostpointercapture')finish()
   }
  },{capture:true,passive:false})
 }
 window.addEventListener('keydown',e=>{
  if(!on)return;
  if(e.code==='KeyZ'&&(e.ctrlKey||e.metaKey)){block(e);$(e.shiftKey?'inkRedo':'inkUndo').click();return}
  if(['Space','KeyR','KeyM','KeyP'].includes(e.code))block(e)
 },true);
 function install(q,empty){redo=[];if(q){lines.push(...q.lines);if(empty){color=q.color;width=q.width}}sync();draw()}
 sync();return{show,draw,install,active:()=>on,snapshot:()=>({color,width,lines})}
}
