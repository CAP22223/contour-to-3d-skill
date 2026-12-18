function setupRuler(a,closePanels){
 const panel=$('msPanel'),line=$('msLine'),label=$('msRead'),clear=$('msClear');
 let first,last,locked=false,pending=0,sx=0,sy=0;
 function hide(){line.hidden=label.hidden=true}
 function paint(){
  if(panel.hidden||!first||!a.ready())return;
  const [x,y]=a.proj(first),[u,v]=a.proj(last||first),dx=u-x,dy=v-y,d=Math.hypot(dx,dy);
  const m=last?Math.hypot(last[0]-first[0],last[1]-first[1]):0;
  line.hidden=false;line.style.width=d+'px';line.style.transform='translate('+x+'px,'+y+'px) rotate('+Math.atan2(dy,dx)+'rad)';
  label.hidden=!last;
  if(last){
   const text=m>=1000?(m/1000).toFixed(3)+' km':m.toFixed(1)+' m';
   if(label.textContent!==text)label.textContent=text;
   label.style.left=clamp((x+u)/2,55,innerWidth-55)+'px';
   label.style.top=clamp((y+v)/2-(d<102?28:0),19,innerHeight-19)+'px'
  }
  return m
 }
 function reset(){
  cancelAnimationFrame(pending);pending=0;first=last=null;locked=false;clear.disabled=true;hide();
  txt('msTip','右击起点')
 }
 function close(){
  if(panel.hidden)return;
  reset();panel.hidden=true;document.body.classList.remove('measuring')
 }
 function open(){
  closePanels();a.stop();a.travel.stop();reset();
  panel.hidden=false;document.body.classList.add('measuring');refresh()
 }
 function finish(p){
  last=p;locked=true;txt('msTip','右击重新测量');return paint()
 }
 const point=(x,y)=>{const p=a.hit(x,y);return p&&a.point(...p)};
 function preview(){
  pending=0;
  if(!first||locked)return;
  last=point(sx,sy);paint()
 }
 // Capture before camera controls so right-click never starts a pan in this mode.
 a.stage.addEventListener('pointerdown',e=>{
  if(panel.hidden||e.button!==2)return;
  e.preventDefault();e.stopImmediatePropagation();
  if(transition)return;
  const p=point(e.clientX,e.clientY);if(!p)return;
  if(!first||locked){reset();first=p;clear.disabled=false;txt('msTip','右击终点');paint()}
  else finish(p)
 },true);
 a.stage.addEventListener('pointermove',e=>{
  if(panel.hidden||!first||locked||e.buttons&1)return;
  sx=e.clientX;sy=e.clientY;if(!pending)pending=requestAnimationFrame(preview)
 });
 $('mvMeasure').onclick=open;$('msExit').onclick=close;clear.onclick=reset;
 close();hide();
 return {close,draw:paint,run(p,q){if(!p){close();return {active:false}}open();first=a.point(...p);clear.disabled=false;return {meters:+finish(a.point(...q)).toFixed(3),mode:'planar'}}}
}
