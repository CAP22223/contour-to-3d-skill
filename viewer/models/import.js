// Local, bounded readers. No plugins, URI resolution or executable material code.
function staticMesh(buf,name){
 const v=[],tris=[],limit=12000,fail=s=>{throw Error(s)},maxV=36000;
 const check=()=>{if(v.length>maxV||tris.length>limit)fail('模型太复杂。请精简至 12,000 个三角面以内。')};
 const dec=new TextDecoder(),rgb=(arr)=>arr.slice(0,3).map(k=>Math.round(255*clamp(k<=.0031308?12.92*k:1.055*Math.max(k,0)**(1/2.4)-.055,0,1)));
 let notice='',unsupported=false;
 function add(q){
   if(q.some(x=>!Number.isFinite(x)||Math.abs(x)>1e9))fail('模型包含无效坐标。');
   v.push([q[0],-q[2],q[1]]);check()
 }
 if(/\.obj$/i.test(name)){
   for(const ln of dec.decode(buf).split(/\r?\n/)){
    const s=ln.trim().split(/\s+/);
    if(s[0]==='v'){add(s.slice(1,4).map(Number));if(s.length<4)fail('OBJ 缺少坐标。')}
    if(s[0]==='f'){
     const ix=[];for(const n of s.slice(1)){
       if(n.startsWith('#'))break;
       const x=Number(n.split('/')[0]),j=x<0?v.length+x:x-1;
       if(!Number.isInteger(j)||j<0||j>=v.length)fail('OBJ 顶点索引不正确。');ix.push(j)
     }
     for(let k=2;k<ix.length;k++){tris.push([ix[0],ix[k-1],ix[k],[211,224,240]]);check()}
    }
   }
   notice='OBJ 使用统一的浅色材质，忽略外链贴图。'
 }else if(/\.glb$/i.test(name)){
   const d=new DataView(buf),u=k=>d.getUint32(k,true);
   if(d.byteLength<32||u(0)!==0x46546c67||u(4)!==2||u(8)!==d.byteLength||u(16)!==0x4e4f534a)fail('请选择完整的 GLB 2.0 文件。');
   const at=20+u(12);if(at+8>d.byteLength||u(at+4)!==0x004e4942||u(at)+at+8>d.byteLength)fail('GLB 缺少内嵌网格。');
   const doc=JSON.parse(dec.decode(new Uint8Array(buf,20,at-20)));
   if(doc.buffers?.length!==1||doc.buffers[0].uri||doc.images?.some(im=>im.uri))fail('只支持自包含的 GLB。请将外链资源打包进模型。');
   if(doc.extensionsRequired?.some(x=>!['KHR_materials_unlit','KHR_mesh_quantization'].includes(x))||doc.skins?.length)fail('请导出无压缩、已应用姿态的静态 GLB。');
   const sizes={5120:1,5121:1,5122:2,5123:2,5125:4,5126:4},reads={5120:'getInt8',5121:'getUint8',5122:'getInt16',5123:'getUint16',5125:'getUint32',5126:'getFloat32'};
   function reader(ix,expected){
     const acc=doc.accessors[ix],view=doc.bufferViews[acc.bufferView],type=acc.componentType,bytes=sizes[type],n={SCALAR:1,VEC3:3,VEC4:4}[acc.type];
     if(!n||!bytes||view.buffer!==0||acc.sparse||!Number.isInteger(acc.count)||acc.count<1||acc.count>maxV||expected&&n!==expected)fail('模型顶点格式不支持或过大。');
     const st=view.byteStride||bytes*n,off=(view.byteOffset||0)+(acc.byteOffset||0),end=off+st*(acc.count-1)+bytes*n;
     if(!Number.isSafeInteger(off)||!Number.isSafeInteger(end)||off<0||st<n*bytes||end>u(at)||end>(view.byteOffset||0)+view.byteLength)fail('模型字节范围无效。');
     const scale=acc.normalized?({5120:127,5121:255,5122:32767,5123:65535,5125:4294967295}[type]||1):1;
     return{n:acc.count,get:i=>{
       if(!Number.isInteger(i)||i<0||i>=acc.count)fail('网格索引超出范围。');
       return Array.from({length:n},(_,k)=>d[reads[type]](at+8+off+st*i+k*bytes,true)/scale)
     }}
   }
   const id=[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
   const mul=(m,n)=>id.map((_,i)=>[0,1,2,3].reduce((s,k)=>s+m[i%4+4*k]*n[(i&~3)+k],0));
   function matrix(o){
    if(o.matrix)return o.matrix;
    const [x,y,z,w]=o.rotation||[0,0,0,1],t=o.translation||[0,0,0],s=o.scale||[1,1,1];
    return [1-2*y*y-2*z*z,2*x*y+2*w*z,2*x*z-2*w*y,0,2*x*y-2*w*z,1-2*x*x-2*z*z,2*y*z+2*w*x,0,2*x*z+2*w*y,2*y*z-2*w*x,1-2*x*x-2*y*y,0,...t,1].map((e,i)=>i<12?e*s[i>>2]:e)
   }
   let visits=0;
   function visit(i,parent,depth){
    if(depth>50||++visits>4096)fail('GLB 层级过深或损坏。');
    const node=doc.nodes[i],m=mul(parent,matrix(node));
    if(node.mesh!==undefined)for(const p of doc.meshes[node.mesh].primitives){
     if((p.mode??4)!==4)continue;
     const pos=reader(p.attributes.POSITION,3),idx=p.indices==null?null:reader(p.indices,1),vc=p.attributes.COLOR_0==null?null:reader(p.attributes.COLOR_0);
     const mat=doc.materials?.[p.material]?.pbrMetallicRoughness,base=mat?.baseColorFactor||[1,1,1,1],k=v.length;
     if(mat?.baseColorTexture)unsupported=true;
     for(let r=0;r<pos.n;r++){
       const [x,y,z]=pos.get(r);add([0,1,2].map(j=>m[j]*x+m[j+4]*y+m[j+8]*z+m[j+12]))
     }
     for(let r=0;r<(idx?idx.n:pos.n);r+=3){
       const q=[0,1,2].map(j=>idx?idx.get(r+j)[0]:r+j);
       if(q.some(t=>!Number.isInteger(t)||t<0||t>=pos.n))fail('三角面索引无效。');
       const c=vc?q.map(j=>vc.get(j)):null;
       tris.push([...q.map(i=>i+k),rgb(base.map((o,j)=>c&&j<3?o*(c[0][j]+c[1][j]+c[2][j])/3:o))]);check()
     }
    }
    for(const child of node.children||[])visit(child,m,depth+1)
   }
   let roots=doc.scenes?.[doc.scene||0]?.nodes;
   if(!roots){const sub=new Set(doc.nodes.flatMap(n=>n.children||[]));roots=doc.nodes.map((_,i)=>i).filter(i=>!sub.has(i))}
   for(const i of roots)visit(i,id,0);
   if(unsupported)notice='保留几何与基础色，轻量预览不显示贴图。';
   if(doc.animations?.length)notice+='只展示静态姿态。'
 }else fail('请使用 GLB 或 OBJ 文件。');
 if(!tris.length||!v.length)fail('没有可用的三角网格。');
 const lo=[Infinity,Infinity,Infinity],hi=lo.map(x=>-x);
 for(const p of v)for(let k=0;k<3;k++){lo[k]=Math.min(lo[k],p[k]);hi[k]=Math.max(hi[k],p[k])}
 const extent=Math.max(...lo.map((x,i)=>hi[i]-x));if(!(extent>1e-7))fail('模型没有尺寸。');
 const center=lo.map((x,i)=>i===2?x:(hi[i]+x)/2);
 for(const p of v)for(let k=0;k<3;k++)p[k]=(p[k]-center[k])/extent;
 return{v,tris,extent,notice,h:(hi[2]-lo[2])/extent}
}
// One shared, bounded depth tile for overlapping flat parts. Only parameter meshes take this path.
let faceTile;
function paintParts(g,m,vs,r){
 let l=Infinity,t=l,u=-l,v=-l;
 for(const [x,y]of vs){l=Math.min(x,l);t=Math.min(y,t);u=Math.max(x,u);v=Math.max(y,v)}
 const scale=Math.min(2,478/Math.max(1,u-l,v-t));
 if(!(scale>0))return;
 const W=Math.ceil((u-l)*scale)+2,H=Math.ceil((v-t)*scale)+2,N=W*H;
 if(!faceTile){
  const c=document.createElement('canvas');c.width=c.height=480;
  const ctx=c.getContext('2d');
  faceTile={c,ctx,d:new Float32Array(480*480),i:ctx.createImageData(480,480)}
 }
 const {c,ctx,d,i}=faceTile,data=i.data;
 d.fill(-Infinity,0,N);data.fill(0,0,N*4);
 for(const p of vs){p[0]=(p[0]-l)*scale+1;p[1]=(p[1]-t)*scale+1;p[2]*=scale}
 for(const [a,b,e,color]of m.tris){
  const A=vs[a],B=vs[b],C=vs[e],x=B[0]-A[0],y=B[1]-A[1],z=B[2]-A[2],s=C[0]-A[0],q=C[1]-A[1],h=C[2]-A[2];
  const D=x*q-y*s;if(Math.abs(D)<1e-6)continue;
  const X=y*h-z*q,Y=z*s-x*h;
  const light=.79+.245*(D<0?-1:1)*(-.63*X-.27*Y+.95*D)/Math.hypot(X,Y,D);
  const R=color[0]*light+4,G=color[1]*light+6,F=color[2]*light+8;
  const x0=Math.floor(Math.min(A[0],B[0],C[0])),x1=Math.ceil(Math.max(A[0],B[0],C[0]));
  const y0=Math.floor(Math.min(A[1],B[1],C[1])),y1=Math.ceil(Math.max(A[1],B[1],C[1]));
  for(let j=y0;j<=y1;j++)for(let k=x0;k<=x1;k++){
   const dx=k+.5-A[0],dy=j+.5-A[1],b1=(dx*q-dy*s)/D,b2=(x*dy-y*dx)/D;
   if(b1<-.00001||b2<-.00001||b1+b2>1.00001)continue;
   const depth=A[2]+b1*z+b2*h,at=j*W+k;
   if(depth<=d[at])continue;
   d[at]=depth;const o=at*4;data[o]=R;data[o+1]=G;data[o+2]=F;data[o+3]=255
  }
 }
 const buf=new ImageData(data.subarray(0,4*N),W,H);
 ctx.putImageData(buf,0,0);g.drawImage(c,0,0,W,H,l-1/scale,t-1/scale,W/scale,H/scale)
}
function drawMesh(g,mesh,cam,x,y,theta,r,tilt=0){
 const co=Math.cos(theta),si=Math.sin(theta),ct=Math.cos(tilt),st=Math.sin(tilt);
 const vs=mesh.v.map(([u,yy,v])=>{if(mesh.front)yy=-yy;
   const xx=ct*u-st*v,h=st*u+ct*v;
   const dx=xx*co+yy*si,dz=xx*si-yy*co,dep=dx*cam.s+dz*cam.c;
   return [x+(dx*cam.c-dz*cam.s)*r,y+(dep*cam.se-h*cam.ce)*r,(dep*cam.ce+h*cam.se)*r]
 });
 if(mesh.front)return paintParts(g,mesh,vs,r);
 const fs=[];
 for(const [a,b,c,tint]of mesh.tris){
   const A=vs[a],B=vs[b],C=vs[c],x=B[0]-A[0],y=B[1]-A[1],z=B[2]-A[2],u=C[0]-A[0],v=C[1]-A[1],w=C[2]-A[2];
   const Z=x*v-y*u;if(Math.abs(Z)<.008)continue;
   const X=y*w-z*v,Y=z*u-x*w,k=.64+.4*Math.abs((.36*X+.67*Y-.63*Z)/(Math.hypot(X,Y,Z)||1));
   fs.push([A[2]+B[2]+C[2],A,B,C,'rgb('+tint.map(q=>Math.min(255,Math.round(q*k))).join(',')+')'])
 }
 fs.sort((a,b)=>a[0]-b[0]);g.lineWidth=.55;
 for(const [,A,B,C,col]of fs){g.fillStyle=g.strokeStyle=col;g.beginPath();g.moveTo(A[0],A[1]);g.lineTo(B[0],B[1]);g.lineTo(C[0],C[1]);g.closePath();g.fill();g.stroke()}
}

// One coarse mesh per large import. Vertex clustering keeps distant and
// moving copies cheap. It is never serialized and never alters the source.
function studyMesh(m){const low=reducedMesh(m);if(m.front)low.front=true;return low}
function reducedMesh(m){
 if(m.tris.length<=360)return m;
 function cluster(n,limit=440){
   const group=new Map(),cell=new Uint32Array(m.v.length),v=[],tris=[],seen=new Set();
   for(let i=0;i<m.v.length;i++){
    const p=m.v[i],x=Math.round(p[0]*n),y=Math.round(p[1]*n),z=Math.round(p[2]*n);
    const key=x+64*y+4096*z;
    let id=group.get(key);
    if(id===undefined){id=v.length;group.set(key,id);v.push([0,0,0,0])}
    cell[i]=id;const q=v[id];q[0]+=p[0];q[1]+=p[1];q[2]+=p[2];q[3]++
   }
   for(const p of v){const n=p.pop();p[0]/=n;p[1]/=n;p[2]/=n}
   for(const t of m.tris){
    const i=cell[t[0]],j=cell[t[1]],k=cell[t[2]];
    if(i===j||i===k||k===j)continue;
    const a=Math.min(i,j,k),c=Math.max(i,j,k),key=(a*65536+i+j+k-a-c)*65536+c;
    if(seen.has(key))continue;
    seen.add(key);tris.push([i,j,k,t[3]]);
    if(tris.length>limit)break
   }
   return {v,tris,h:m.h}
 }
 if(!m.front&&m.tris.length>1350)m.detail=()=>{
   if(m.close)return m.close;
   for(const n of [48,32,22,16]){
    const part=cluster(n,2600);
    if(part.tris.length<=2600&&part.tris.length>240)return m.close=part
   }
   return m.close=m.mid||m.low
 };
 let result;
 for(const n of (m.tris.length<1400?[14,9,6,4]:[7,5,4,3])){
  const q=cluster(n);
  if(q.tris.length>=6&&q.tris.length<=440){
   result=q;if(q.tris.length<=270)break
  }
 }
 if(m.tris.length>1500&&result){
   for(const n of [16,10,8]){
    const medium=cluster(n,1010);
    if(medium.tris.length>result.tris.length&&medium.tris.length<=1010){m.mid=medium;break}
   }
   if(!m.mid)m.mid=result
 }
 return result||m
}
async function localMeshData(raw){
 let buffer=raw,tag='';
 if(raw.byteLength>512&&typeof CompressionStream==='function'){
  try{
    const z=await new Response(new Blob([raw]).stream().pipeThrough(new CompressionStream('deflate-raw'))).arrayBuffer();
    if(z.byteLength+30<raw.byteLength){buffer=z;tag='~'+raw.byteLength+'.'}
  }catch{}
 }
 const u=new Uint8Array(buffer);let s='';
 for(let i=0;i<u.length;i+=16384)s+=String.fromCharCode(...u.subarray(i,i+16384));
 return tag+btoa(s)
}

// Files saved by two browsers can have different lossless encodings.
function sameMesh(f,data,raw){
 if(f.data===data)return true;if(f.data[0]==='!')return false;
 if(!raw||f.bytes!==raw.byteLength)return false;
 const l=new Uint8Array(bytes(f.data)),r=new Uint8Array(raw);
 if(l.length!==r.length)return false;
 for(let i=0;i<l.length;i++)if(l[i]!==r[i])return false;
 return true
}
// The expression contains only numbers, a primitive letter and a palette key. No script evaluation.
const pigment={白:'f7f2e7',黑:'202c3f',灰:'98aabe',银:'cedbe4',蓝:'3565c0',青:'60bdb9',绿:'639752',黄:'ffca4a',橙:'f7903e',红:'e55343',棕:'98613d',木:'d69f6d',紫:'8463bc',粉:'ea91b4',金:'dca340',深蓝:'203c65'};
const shapeWords={B:'方块',C:'圆台',E:'椭球',R:'连杆',O:'圆环',P:'斜面'};
function shapeName(p){return p.kind==='form'||p.kind==='survey'?p.name:blockKinds[p.kind]}
function sketch(raw){
 const name=String(raw.name??'').trim(),size=Number(raw.size),site=String(raw.site??'land').toLowerCase();
 const fail=()=>{throw Error('请检查尺寸、位置、几何体参数或配色。')};
 if(!/^[\p{L}\p{N} _·.（）()-]{1,30}$/u.test(name)||!Number.isFinite(size)||size<.1||size>5000||!(/^(land|water|air\d{1,5})$/.test(site))||site.startsWith('air')&&!(+site.slice(3)>0&&+site.slice(3)<=20000))fail();
 if(typeof raw.parts!=='string'||raw.parts.length>1750)fail();
 const a=raw.parts.trim().replace(/[;；]+$/,'').split(/[;；]/);
 if(!a.length||a.length>32)fail();
 const parts=a.flatMap((s,i)=>{
   const mode=/^([MQ])\s*[BCEROP]/i.exec(s.trim())?.[1]?.toUpperCase();
   if(mode)s=s.trim().slice(1);
   const t=s.trim().match(/^([BCEROP])\s*([^\s,，]+)[\s,，]+(.+)$/i);
   if(!t||!Object.hasOwn(pigment,t[2]))fail();
   const k=t[1].toUpperCase(),n=t[3].trim().split(/[\s,，]+/).map(x=>{
    if(!/^[+-]?(?:\d*\.?\d+|\d+\.)$/.test(x)||Math.abs(+x)>10000)fail();return Math.round(+x*1e4)/1e4
   });
   if(!({B:[6,7],C:[5,6],E:[4,6],R:[7,8],O:[5,6],P:[9]})[k].includes(n.length))fail();
   const [x,y,z,d,e,f,g,h]=n;
   if(k==='B'&&Math.min(d,e,f)<=0||k==='E'&&Math.min(d,e??d,f??d)<=0||k==='C'&&(Math.min(d,e)<0||d+e===0||!((f??e)>0))||k==='O'&&(e<=0||d<=e||![0,1,2,undefined].includes(f))||k==='R'&&(!(g>0)||(h??0)<0||Math.hypot(x-d,y-e,z-f)<.0001))fail();
   if(k==='P'&&Math.hypot((e-y)*(n[8]-z)-(f-z)*(h-y),(f-z)*(g-x)-(d-x)*(n[8]-z),(d-x)*(h-y)-(e-y)*(g-x))<.000001)fail();
   const code=()=>k+t[2]+' '+n.join(' '),part=code();
   if(!mode)return [part];
   if(mode==='Q'){
    const ans=[part],turn=i=>{const a=n[i];n[i]=-n[i+1];n[i+1]=a};
    for(let t=1;t<4;t++){
     turn(0);
     if(k==='R'||k==='P')turn(3);
     if(k==='P')turn(6);
     if(k==='B'||k==='E'&&n.length===6){[n[3],n[4]]=[n[4],n[3]]}
     if(k==='O'&&n[5]!==2)n[5]=1-(n[5]??1);
     ans.push(code())
    }
    return [...new Set(ans)]
   }
   n[0]*=-1;
   if(k==='B'&&n.length===7)n[6]*=-1;
   if(k==='R'||k==='P')n[3]*=-1;
   if(k==='P')n[6]*=-1;
   return code()===part?[part]:[part,code()]
 }).join(';');
 if(parts.length>1750||parts.split(';').length>32)fail();
 return {kind:'form',name,size:Math.round(size*100)/100,site,parts}
}
