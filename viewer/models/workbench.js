// Only procedural concept materials use this palette. Imported and surveyed assets retain their data.
const modelTones=(()=>{
 const style=D.sandbox?.paint;
 if(!style||style==='原图')return null;
 const tones={深蓝:'253c51',蓝:'40669a',青:'468f87',银:'cbd3ce',灰:'8496a1',白:'fff3d9',棕:'85593e',木:'c9986c',绿:'427b61',红:'d04e36',金:'d59e47',黄:'ffce68',橙:'d78442',紫:'795b96'};
 if(style==='沙岩')Object.assign(tones,{白:'fff1cd',棕:'8e5034',灰:'ac8f78',银:'e2ceb0',深蓝:'484d58',绿:'768459',青:'428481'});
 if(style==='暮色')Object.assign(tones,{白:'dfe0e5',银:'a3b4ca',灰:'6d7e99',绿:'2c6262',金:'ffbd69',深蓝:'1b2743',棕:'734752'});
 return tones
})();
function buildForm(p,verts,tri,body){
 const pi=Math.PI,N=12;
 function stem(a,b,r,t,c){
  const [x,y,z]=b.map((d,i)=>d-a[i]),l=Math.hypot(x,y,z),m=Math.hypot(x,y);
  const u=m?[y/m,-x/m,0]:[1,0,0],v=[-z*u[1]/l,z*u[0]/l,(x*u[1]-y*u[0])/l];
  body([a,b].map((o,j)=>Array.from({length:N},(_,i)=>o.map((d,k)=>d+(j?t:r)*(Math.cos(2*pi*i/N)*u[k]+Math.sin(2*pi*i/N)*v[k])))),c)
 }
 for(const spec of p.parts.split(';')){
  const [op,...ss]=spec.split(' '),c=modelTones?.[op.slice(1)]||pigment[op.slice(1)],k=op[0],n=ss.map(Number),[x,y,z,w,d,h,g,l]=n;
  if(k==='B'){
   const a=(g||0)*pi/180,u=Math.cos(a),v=Math.sin(a),r=.08*Math.min(w,d,h);
   const ring=(sz,Z)=>{
    const X=w/2-sz,Y=d/2-sz,t=r-sz*.5;
    return [[-X+t,-Y],[X-t,-Y],[X,-Y+t],[X,Y-t],[X-t,Y],[-X+t,Y],[-X,Y-t],[-X,-Y+t]].map(([a,b])=>[x+a*u-b*v,y+a*v+b*u,z+Z])
   };
   body([ring(0,-h/2),ring(0,h/2-r*.5),ring(r*.5,h/2)],c)
  }else if(k==='C'){
   const H=h??d;stem([x,y,z-H/2],[x,y,z+H/2],w,h===undefined?w:d,c)
  }else if(k==='R')stem([x,y,z],[w,d,h],g,l??g,c);
  else if(k==='E'){
   const a=verts.length;
   for(let j=0;j<=7;j++)for(let i=0;i<N;i++){
    const u=2*pi*i/N,v=(j/7-.5)*pi;
    verts.push([x+w*Math.cos(u)*Math.cos(v),y+(d??w)*Math.sin(u)*Math.cos(v),z+(h??w)*Math.sin(v)]);
    if(j){
      const b=a+(j-1)*N+i,e=a+(j-1)*N+(i+1)%N;
      if(j!==1)tri(b,e,e+N,c);if(j!==7)tri(b,e+N,b+N,c)
    }
   }
  }else if(k==='O'){
   const a=verts.length;
   for(let i=0;i<16;i++)for(let j=0;j<6;j++){
    const u=pi*i/8,v=pi*j/3,X=(w+d*Math.cos(v))*Math.cos(u),Z=(w+d*Math.cos(v))*Math.sin(u),Y=d*Math.sin(v);
    verts.push(h===0?[x+Y,y+X,z+Z]:h===2?[x+X,y+Z,z+Y]:[x+X,y+Y,z+Z])
   }
   for(let i=0;i<16;i++)for(let j=0;j<6;j++){
    const u=a+6*i,v=a+6*((i+1)%16),m=(j+1)%6;
    tri(u+j,u+m,v+m,c);tri(u+j,v+m,v+j,c)
   }
  }else{
   const q=verts.length;verts.push(n.slice(0,3),n.slice(3,6),n.slice(6));tri(q,q+1,q+2,c)
  }
 }
}
// Previous project files retain their three sample meshes. New shapes are composed in the session.
const blockKinds={dock:'小船码头',grape:'葡萄串',vine:'葡萄架'};
function shapeParams(raw){
 if(raw?.kind==='survey')return survey.recipe(raw);
 const kind=raw?.kind;
 if(kind==='form')return sketch(raw);
 if(!Object.hasOwn(blockKinds,kind))throw Error('请使用可验证的几何零件搭建。');
 const n=(x,min,max,f)=>Number.isFinite(x)?clamp(Math.round(x*100)/100,min,max):f;
 const k=kind==='dock'?0:kind==='grape'?1:2;
 return {kind,size:n(raw.size,[6,.12,2][k],[26,4,18][k],[13,.32,5][k]),color:n(raw.color,0,2,0)|0,detail:raw.detail!==false,amount:n(raw.amount,2,5,[3,4,3][k])|0}
}
function quickMesh(recipe){
 if(recipe?.kind==='survey')return survey.mesh(recipe);
 const {kind,color,detail,amount,size}=shapeParams(recipe),v=[],tris=[],colors={};
 function col(hex){return colors[hex]??=[0,2,4].map(i=>parseInt(hex.slice(i,i+2),16))}
 function tri(a,b,c,hex){tris.push([a,b,c,col(hex)])}
 function body(rings,hex,top=hex){
  let prev;
  for(const row of rings){
   const now=row.map(p=>v.push(p)-1);
   if(prev)for(let i=0;i<now.length;i++){
    const j=(i+1)%now.length;
    tri(prev[i],prev[j],now[j],hex);tri(prev[i],now[j],now[i],hex)
   }
   else for(let j=1;j<now.length-1;j++)tri(now[0],now[j+1],now[j],hex);
   prev=now
  }
  for(let j=1;j<prev.length-1;j++)tri(prev[0],prev[j],prev[j+1],top)
 }
 function box(x,y,z,w,d,h,hex,cap=hex){
  body([z,z+h].map(Z=>[[-1,-1],[1,-1],[1,1],[-1,1]].map(([u,t])=>[x+u*w/2,y+t*d/2,Z])),hex,cap)
 }
 function rod(p,q,r,c,N=6){
  let [a,b,h]=q.map((x,i)=>x-p[i]),d=Math.hypot(a,b,h)||1,l=Math.hypot(a,b)||1;
  const u=a||b?[b/l,-a/l,0]:[1,0,0],t=[-h*u[1]/d,h*u[0]/d,(a*u[1]-b*u[0])/d];
  body([p,q].map(o=>Array.from({length:N},(_,i)=>o.map((x,j)=>x+r*(Math.cos(i*2*Math.PI/N)*u[j]+Math.sin(i*2*Math.PI/N)*t[j])))),c)
 }
 const blooms=recipe.kit&&['树','林','花台'].includes(recipe.kit[0])?[]:null;
 function fruit(x,y,z,r,c,elong=1,N=6){
  // Compact bipyramid with a broad midsection. Its facets also read at thumbnail scale.
  const a=v.push([x,y,z-elong*r])-1,b=v.push([x,y,z+elong*r])-1;
  const arc=(h,w=1)=>Array.from({length:N},(_,i)=>{
   const t=2*Math.PI*i/N+z*1.67;
   return v.push([x+Math.cos(t)*r*w,y+Math.sin(t)*r*w,z+h*elong*r])-1
  });
  const u=N<5?arc(0):arc(-.675,.74),t=N<5?u:arc(.675,.74),mid=N<5?u:arc(0);
  for(let i=0;i<N;i++){
   if(i===0&&blooms&&N>=5)blooms.push([tris.length,a,mid[0],N]);
   const j=(i+1)%N;tri(a,u[j],u[i],c);tri(b,t[i],t[j],c);
   if(u!==t){tri(u[i],u[j],mid[j],c);tri(u[i],mid[j],mid[i],c);tri(mid[i],mid[j],t[j],c);tri(mid[i],t[j],t[i],c)}
  }
 }
 function leaf(x,y,z,L,dir,hex,tall=.24){
  const f=(a,b,h)=>v.push([x+L*(a*Math.cos(dir)-b*Math.sin(dir)),y+L*(a*Math.sin(dir)+b*Math.cos(dir)),z+L*h])-1;
  const middle=f(.48,0,tall+.06);
  const nodes=[[0,0,0],[.2,-.35,.05],[.37,-.27,.09],[.51,-.46,.04],[.65,-.29,.05],[.9,-.29,-.04],[.86,-.16,.015],[1,0,-.06],[.84,.16,0],[.87,.34,-.07],[.64,.28,.06],[.53,.47,.08],[.37,.26,.08],[.22,.34,.04]].map(([a,b,h])=>f(a,b,h+tall*a));
  nodes.forEach((k,i)=>tri(middle,k,nodes[(i+1)%nodes.length],hex))
 }
 const grape=[['534082','69539f','493672','815cad','3f376c'],['a4bb45','bfd96a','8fb245','cedf76','80a748'],['a83f61','cb6378','923655','da7889','932740']][color];
 const pole='925d41',dark='294960',leafy='54874c';
 if(kind==='form'){
   if(!recipe.kit||!finishKit(recipe.kit,v,tri,body,box,rod,fruit))buildForm(sketch(recipe),v,tri,body)
 }
 else if(kind==='dock'){
  const wood=[['d5a175','e5b789','bf8659'],['af7152','ca8663','995438'],['b8c6cf','d7dfe1','8397a7']][color];
  const n=amount*4+4,len=n*.62,start=-len/2;
  for(const side of [-1,1])box(0,side*.91,.52,len+.06,.21,.31,dark,'667d89');
  for(let i=0;i<n;i++)box(start+.31+.62*i,0,.815,.59,2.45,.15,wood[2],wood[i%3===0?1:0]);
  for(const y of [-1.29,1.29])for(let i=0;i<=amount;i++){
    const x=start+.25+i*(len-.5)/amount;
    rod([x,y,-.07],[x,y,1.44],.153,dark,8);
    rod([x,y,1.32],[x,y,1.49],.166,'f4e8d4',8)
  }
  for(const y of [-1.08,1.08])for(const x of [start+1.1,-start-1.1]){
   box(x,y,.965,.29,.18,.16,'516979');box(x,y,1.115,.52,.18,.08,'efe8d3')
  }
  if(detail){
   const [verts,faces]=sceneModels[1].boat,offset=v.length;
   for(const [x,y,z]of verts)v.push([.35+x*.85,2.95+y*.85,z*.85+.075]);
   for(const face of faces)for(let k=1;k<face.length-2;k++)tri(offset+face[0],offset+face[k],offset+face[k+1],sceneModels[0][face.at(-1)]);
   for(const sign of [-1,1])rod([sign*(len*.5-1.1),1.08,1.1],[sign*2.05+.3,2.12,.76],.044,'f9e5bf',4)
  }
  const life=[start+1.12,-.05,.98];for(let i=0;i<12;i++){
    const corner=k=>[life[0]+Math.cos(k*Math.PI/6)*.47,life[1]+Math.sin(k*Math.PI/6)*.47,.995];
    rod(corner(i),corner(i+1),.108,i%3?'fa663b':'fdf9ef',5)
  }
 }else if(kind==='grape'){
  let z=0;fruit(0,0,0,.54,grape[2],1.06);
  for(let level=1;level<=amount;level++){
    const N=level===1?3:level===2?5:6;
    z+=.78;
    for(let i=0;i<N;i++){
     const t=i*2*Math.PI/N+level*.55,d=N===3?.49:N===5?.78:.91;
     fruit(Math.cos(t)*d,Math.sin(t)*d,z+.08*Math.cos(3*t),.555,grape[(i*3+level)%5],1.035)
    }
    if(N>3)fruit(0,0,z+.02,.565,grape[1])
  }
  rod([0,0,z],[.18,0,z+.97],.105,'765737');rod([.17,0,z+.92],[.74,.24,z+1.36],.094,'856138');
  if(detail){
   leaf(.14,0,z+.86,1.88,3.32,'589640',-.12);leaf(.13,0,z+.83,1.63,-.76,'7caa46',-.29);leaf(.16,0,z+.87,1.36,1.12,'3d8151',.22)
  }
 }else{
  const L=amount*1.42;
  for(let i=0;i<=amount;i++){
   const x=i*1.42-L/2;
   box(x,0,0,.135,.145,2.0,pole,'d8ad77');
   box(x,0,1.87,.14,1.02,.13,'b77d50','e9bb89')
  }
  for(const y of [-.39,.39])box(0,y,1.94,L+.36,.115,.115,pole,'daab75');
  for(const z of [.78,1.34])rod([-L/2,.01,z],[L/2,.01,z],.019,dark,4);
  for(let j=0;j<amount;j++){
    const x=j*1.42-L/2+.7;
    rod([x-.17,0,.02],[x+.08,0,1.04],.063,'694730');
    rod([x+.08,0,1.04],[x-.35,.02,1.87],.048,'7f5434');
    rod([x+.08,0,1.04],[x+.47,.12,1.85],.039,'734a34');
    for(let i=0;i<6;i++){
     const X=x+(i%3-1)*.458,Y=i<3?-.248:.25;
     fruit(X,Y,1.85+(i%2)*.13,.45,[leafy,'418353','6d9e4b','82ab4c'][(i+j)%4],.78,4)
    }
    for(const s of [-1,1]){
     const X=x+.27*s;
     if(detail){
      for(const [i,[dx,dy,h]]of [[0,0,0],[-.095,0,.13],[.105,0,.13],[0,.09,.21],[-.12,0,.29],[.112,0,.30]].entries())fruit(X+dx,s*.38+dy,1.12+h,.133,grape[(i+j)%5],1.14,4)
     }else fruit(X,s*.27,1.38,.24,grape[j%4],1.39,4);
     leaf(X,.22*s,1.65,.51,s*1.7,'669d45',-.24)
    }
  }
 }
 if(!v.length||tris.length>3600)throw Error('几何体数量超出轻量预算，请减少零件。');
 const lo=[Infinity,Infinity,Infinity],hi=lo.map(()=>-Infinity);
 for(const p of v)for(let k=0;k<3;k++){lo[k]=Math.min(lo[k],p[k]);hi[k]=Math.max(hi[k],p[k])}
 const span=Math.max(...hi.map((x,i)=>x-lo[i]));
 if(!Number.isFinite(span)||span<.0001)throw Error('模型尺寸无效。');
 for(const p of v)for(let k=0;k<3;k++)p[k]=(p[k]-(k===2?lo[k]:(hi[k]+lo[k])*.5))/span;
 let paving;
 if(typeof D!=='undefined'&&D.sandbox?.studio&&recipe.kit?.[0]==='屋'&&Array.isArray(recipe.kit?.[2]?.[0])){
  const pts=recipe.kit[2][0];
  if(pts.length>=3&&pts.length<=16&&pts.every(p=>Array.isArray(p)&&p.length===2&&p.every(n=>Number.isFinite(n)&&Math.abs(n)<=.51)))
    paving=pts.map(([x,y])=>[(x-(hi[0]+lo[0])*.5)/span,(y-(hi[1]+lo[1])*.5)/span])
 }
 return {v,tris,blooms,paving,frame:paving?[span,(hi[0]+lo[0])*.5,(hi[1]+lo[1])*.5]:null,kit:recipe.kit?.[0],front:kind==='form',h:(hi[2]-lo[2])/span,foot:Math.max(hi[0]-lo[0],hi[1]-lo[1])/span,extent:size,notice:'参数模型 · '+tris.length+' 个三角面。'}
}
function shapeView(cv){
 // Single static vertex buffer. Depth testing keeps individual boards and grapes distinct.
 const gl=cv.getContext('webgl',{antialias:true,alpha:true,depth:true,preserveDrawingBuffer:true});
 let program,buf,previous;
 if(gl){
  const pass=(type,src)=>{const s=gl.createShader(type);gl.shaderSource(s,src);gl.compileShader(s);if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(s));gl.attachShader(program,s)};
  program=gl.createProgram();
  pass(gl.VERTEX_SHADER,'attribute vec3 p,t,n;uniform vec4 a;uniform vec2 s;uniform float mid;varying vec3 c;void main(){vec3 x=vec3(a.x,a.y,0.),y=vec3(-a.y,a.x,0.);vec3 v=p-vec3(0.,0.,mid);float d=dot(v,y);gl_Position=vec4(dot(v,x)*s.x,(v.z*a.w-d*a.z)*s.y,-(v.z*a.z+d*a.w)*.82,1.);vec3 normal=vec3(dot(n,x),dot(n,y),n.z);if(dot(normal,vec3(0.,a.w,a.z))<0.)normal=-normal;float light=.78+.23*dot(normal,normalize(vec3(-.63,.28,.95)))+.05*normal.z;c=t*light+.032*vec3(.53,.74,1.); }');
  pass(gl.FRAGMENT_SHADER,'precision mediump float;varying vec3 c;void main(){gl_FragColor=vec4(c,1.);}');
  gl.linkProgram(program);gl.useProgram(program);buf=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,buf);
  for(const [i,key] of ['p','t','n'].entries()){
   const k=gl.getAttribLocation(program,key);gl.enableVertexAttribArray(k);gl.vertexAttribPointer(k,3,gl.FLOAT,false,36,i*12)
  }
  gl.enable(gl.DEPTH_TEST);gl.depthFunc(gl.LEQUAL)
 }
 return (m,angle,tilt,scale)=>{
   const w=Math.round(cv.clientWidth*Math.min(2,devicePixelRatio*1.6)),h=Math.round(cv.clientHeight*Math.min(2,devicePixelRatio*1.6));
   if(!w||!h)return;
   if(cv.width!==w||cv.height!==h){cv.width=w;cv.height=h}
   const c=Math.cos(angle),s=Math.sin(angle),ct=Math.cos(tilt),st=Math.sin(tilt);
   const r=Math.min(w*.75,h*(m.h>.85?.7:.84))*scale;
   if(!gl){const g=cv.getContext('2d');g.clearRect(0,0,w,h);drawMesh(g,m,{c,s:m.front?-s:s,ce:ct,se:st},w/2,h/2+m.h*r*.46,0,r);return}
   if(m!==previous){
     const arr=new Float32Array(m.tris.length*27);let k=0;
     for(const [a,b,d,t]of m.tris){
       const p=m.v[a],u=m.v[b].map((x,i)=>x-p[i]),v=m.v[d].map((x,i)=>x-p[i]);
       const nn=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]],L=Math.hypot(...nn)||1;
       for(const i of [a,b,d]){arr.set(m.v[i],k);arr.set(t.map(x=>x/255),k+3);arr.set(nn.map(x=>x/L),k+6);k+=9}
     }
     gl.bufferData(gl.ARRAY_BUFFER,arr,gl.STATIC_DRAW);previous=m
   }
   const pos=k=>gl.getUniformLocation(program,k);
   gl.viewport(0,0,w,h);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
   gl.uniform4f(pos('a'),c,s,st,ct);gl.uniform2f(pos('s'),r*2/w,r*2/h);gl.uniform1f(pos('mid'),m.h*.48);
   gl.drawArrays(gl.TRIANGLES,0,m.tris.length*3)
 }
}
// Local metric frame: east is +x, south is +y. Never infer a building footprint
// from a placename alone. Data stays attached to the page, not a global catalogue.
// Top-down rectangle in the same normalised frame used by landmarks and the live workspace.
// Measure in the map's horizontal metric frame. Camera and relief only affect projection.
