// A separate, screen-space name layer. Endpoints follow the same triangles as the terrain.
const svgNS='http://www.w3.org/2000/svg';
const lineLayer=document.createElementNS(svgNS,'svg');
lineLayer.setAttribute('aria-hidden','true');
lineLayer.style.cssText='position:absolute;inset:0;width:100%;height:100%;overflow:hidden';
$('pins').prepend(lineLayer);
function triangleAt(p){
 const [ny,nx]=D.shape, u=p.x*(nx-1),v=p.y*(ny-1);
 const x=Math.min(nx-2,Math.floor(u)),y=Math.min(ny-2,Math.floor(v)),a=x+nx*y,s=u-x,t=v-y;
 const indices=s+t<=1?[[a,1-s-t],[a+1,s],[a+nx,t]]:[[a+nx+1,s+t-1],[a+1,1-t],[a+nx,1-s]];
 return indices
}
const trace=(D.channel||[]).map(([x,y])=>({indices:triangleAt({x,y})}));
const traceLines=trace.length?[[6.5,'#093958'],[4.5,'#65ebf7'],[2.35,'#008cce']].map(([width,color])=>{
 const line=document.createElementNS(svgNS,'path');
 line.setAttribute('style','fill:none;stroke:'+color+';stroke-width:'+width+';stroke-linejoin:round;stroke-linecap:round');
 lineLayer.appendChild(line);return line
}):[];
const coords=D.labels.map((p,i)=>{
 const indices=triangleAt(p);
 const node=tag=>{const n=document.createElementNS(svgNS,tag);lineLayer.append(n);return n};
 const shadow=node('path'),path=node('path'),dot=node('circle');
 shadow.setAttribute('style','stroke:#ffffffd0;stroke-width:3;fill:none;stroke-linejoin:round');
 path.setAttribute('style','stroke:#245dcc;stroke-width:1.35;fill:none;stroke-linejoin:round');
 dot.setAttribute('r',5.6);dot.setAttribute('style','fill:#ff6234;stroke:#fff;stroke-width:2.3');
 const button=pins[i];button.className='callout';
 button.textContent='';button.append(elem('span',p.name));
 if(p.local)button.append(elem('small',p.local));
 button.title=(p.local?p.name+' / '+p.local:p.name)+' · 单击聚焦';
 return {i,indices,shadow,path,dot,button,side:0}
});
function projected(p,axis){let v=0;for(let [j,k] of p.indices)v+=P[j*5+axis]*k;return v}
function placeLabels(w,h){
 if(trace.length){
  let route='';
  if(kind===4)for(const pt of trace){
   const x=(projected(pt,0)+1)*w*.5,y=(1-projected(pt,1))*h*.5;
   route+=(route?'L':'M')+x.toFixed(1)+' '+y.toFixed(1);
  }
  for(const line of traceLines)line.setAttribute('d',route)
 }
 const small=w<740,compact=h<640||w<995;
 const list=[];
 for(const p of coords){
  const x=(projected(p,0)+1)*w*.5,y=(1-projected(p,1))*h*.5;
  p.x=x;p.y=y;
  p.button.hidden=true;
  for(const o of [p.shadow,p.path,p.dot])o.style.display='none';
  if(labels&&(focus<0||focus===p.i)&&x>=0&&y>=0&&x<=w&&y<=h)list.push(p)
 }
 // Order by screen X with hysteresis, then allocate collision-free vertical lanes.
 list.sort((a,b)=>a.x-b.x+16*(a.side-b.side));
 const count=list.length,cut=Math.floor(count/2)+(count%2&&list[Math.floor(count/2)].x<w/2?1:0);
 for(const direction of [-1,1]){
  const left=direction===-1;
  const pool=(left?list.slice(0,cut):list.slice(cut)).sort((a,b)=>a.y-b.y);
  const gap=small?39:compact?60:Math.max(67,Math.min(89,Math.ceil(27+.029*w)));
  const top=small?176:left?Math.max(h*.215,130):Math.max(h*.21,103);
  const bottom=small?h-189:left?h- Math.max(193,h*.345):h- Math.max(h*.175,92);
  const capacity=Math.max(1,1+Math.floor((bottom-top)/gap));
  if(pool.length>capacity){
   pool.sort((a,b)=>a.i-b.i);pool.length=capacity;pool.sort((a,b)=>a.y-b.y)
  }
  const target=pool.map((o,i)=>clamp(o.y,top+i*gap,Math.max(top,bottom)-(pool.length-1-i)*gap));
  for(let j=1;j<target.length;j++)target[j]=Math.max(target[j],target[j-1]+gap);
  for(let j=0;j<pool.length;j++){
   const p=pool[j],b=p.button,y=target[j];
   p.side=direction;
   const edge=small?.235:compact?.196:.182;
   const x=left?w*edge:w*(1-edge),elbow=x-direction*(small?10:32);
   b.hidden=false;b.style.left=x+'px';b.style.top=y+'px';
   b.classList.toggle('west',left);b.classList.toggle('quiet',focus>=0&&focus!==p.i);
   const path='M'+x+' '+y+' L'+elbow+' '+y+' L'+p.x+' '+p.y;
   for(const line of [p.shadow,p.path]){line.style.display='';line.setAttribute('d',path)}
   p.dot.style.display='';p.dot.setAttribute('cx',p.x);p.dot.setAttribute('cy',p.y)
  }
 }
}
