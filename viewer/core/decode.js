
const editorHead='<!doctype html><html lang="zh-CN">'+document.head.outerHTML+'<body>'+[...document.body.children].filter(n=>n.tagName!=='SCRIPT').map(n=>n.outerHTML).join('');

"use strict";
const D=__DATA__;
const $=id=>document.getElementById(id),txt=(id,v)=>{const n=$(id);if(n.textContent!==v)n.textContent=v};
// Decode raw DEFLATE data contributed by the portable build step.
// Strictly bounded buffers, no network or code evaluation.
function unpackCT3(value){
 const split=value.indexOf('.',1),size=Number(value.slice(1,split));
 if(split<2||!Number.isSafeInteger(size)||size<0||size>67108864)throw Error('无效的地图压缩长度');
 const s=atob(value.slice(split+1)),out=new Uint8Array(size);let off=0,buf=0,n=0,k=0;
 function take(l){
   while(n<l){if(off>=s.length)throw Error('压缩数据不完整');buf|=s.charCodeAt(off++)<<n;n+=8}
   const m=buf&((1<<l)-1);buf>>>=l;n-=l;return m
 }
 function tree(lengths){
   const cnt=new Int32Array(16),start=new Int32Array(16);
   let high=0;for(const h of lengths)if(h){cnt[h]++;high=Math.max(high,h)}
   const table=new Int32Array(1<<high);let code=0;
   for(let i=1;i<=high;i++){code=(code+cnt[i-1])*2;start[i]=code;if(code+cnt[i]>1<<i)throw Error('无效的地图编码树')}
   lengths.forEach((len,i)=>{
    if(len<1)return;
    const v=start[len]++;let back=0;for(let b=0;b<len;b++)back=back*2+((v>>b)&1);
    for(let j=back;j<table.length;j+=1<<len)table[j]=(i<<4)+len
   });
   return ()=>{
     while(n<high&&off<s.length){buf|=s.charCodeAt(off++)<<n;n+=8}
     const v=table[buf&((1<<high)-1)],l=v&15;
     if(!l||l>n)throw Error('无效的地图压缩码');
     buf>>>=l;n-=l;return v>>4
   }
 }
 const lengths=[3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258];
 let last=0;
 do{
   last=take(1);const type=take(2);
   if(type===0){
    take(n%8);const len=take(16);if((take(16)^len)!==65535||k+len>size)throw Error('地图块长度错误');
    for(let i=0;i<len;i++)out[k++]=take(8);continue
   }
   let sym,dst;
   if(type===1){
     sym=tree(Array.from({length:288},(_,i)=>i<144?8:i<256?9:i<280?7:8));dst=tree(new Array(32).fill(5))
   }else if(type===2){
     const nl=257+take(5),nd=1+take(5),nc=4+take(4),ord=[16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15],a=new Array(19).fill(0);
     for(let i=0;i<nc;i++)a[ord[i]]=take(3);
     const get=tree(a),b=[];
     while(b.length<nl+nd){
       const v=get();
       if(v<16)b.push(v);
       else{
         if(v===16&&!b.length)throw Error('地图编码缺失');
         const r=v===16?take(2)+3:v===17?take(3)+3:take(7)+11;
         for(let j=0;j<r;j++)b.push(v===16?b.at(-1):0)
       }
     }
     if(b.length!==nl+nd||b[256]===0)throw Error('地图编码错误');
     sym=tree(b.slice(0,nl));dst=tree(b.slice(nl))
   }else throw Error('地图压缩格式错误');
   for(;;){
     const v=sym();
     if(v<256){if(k>=size)throw Error('地图数据越界');out[k++]=v;continue}
     if(v===256)break;
     const i=v-257;if(i>28)throw Error('压缩长度错误');
     const len=lengths[i]+(i<8||i===28?0:take((i>>2)-1)),d=dst(),e=(d>>1)-1;
     const delta=d<4?d+1:1+((2+(d&1))<<e)+take(e);
     if(d>=30||delta>k||k+len>size)throw Error('地图引用越界');
     for(let j=0;j<len;j++,k++)out[k]=out[k-delta]
   }
 }while(!last);
 if(k!==size)throw Error('地图数据长度不符');return out
}
// Unshuffle the packed bitwise elevation residuals. No height quantization.
function readElevationBlock(data){
 const v=unpackCT3(data);
 if(v.length%4)throw Error('高程区块长度不符');
 const n=v.length>>>2,dst=new Uint32Array(n);let last=0;
 for(let i=0;i<n;i++){
  const u=v[i]|(v[n+i]<<8)|(v[2*n+i]<<16)|(v[3*n+i]<<24);
  dst[i]=last=(last+((u>>>1)^-(u&1)))>>>0
 }
 return dst.buffer
}
function readContour(data){
 const v=unpackCT3(data);
 if(v.length<12)throw Error('等高线数据不完整');
 const [w,h,m]=new Uint32Array(v.buffer,0,3),n=w*h,t=12+4*m;
 if(!w||!h||!m||m>65536||n>6500000||t+2*n!==v.length)throw Error('等高线尺寸不符');
 const tab=new Uint32Array(v.buffer,12,m),pix=new Uint32Array(n);
 for(let i=0;i<n;i++){
  const index=v[t+i]|(v[t+n+i]<<8);
  if(index>=m)throw Error('等高线索引越界');
  pix[i]=tab[index]
 }
 const c=document.createElement('canvas');c.width=w;c.height=h;
 c.getContext('2d').putImageData(new ImageData(new Uint8ClampedArray(pix.buffer),w,h),0,0);
 return c
}

const bytes=s=>{if(s[0]==='~')return unpackCT3(s).buffer;if(s[0]==='^')return readElevationBlock(s);const u=atob(s),a=new Uint8Array(u.length);for(let i=0;i<u.length;i++)a[i]=u.charCodeAt(i);return a.buffer};
const forceCPU=new URLSearchParams(location.search).has('lite');
const context=aa=>$('screen').getContext('webgl',{antialias:aa,alpha:true,preserveDrawingBuffer:true});
let canGPU=forceCPU?null:context(true);
const roadGrad=canGPU?.getExtension('OES_standard_derivatives');
if(canGPU&&!roadGrad&&canGPU.getContextAttributes()?.antialias){
 const node=$('screen');node.replaceWith(node.cloneNode());canGPU=context(false)
}
let Z=new Float32Array(bytes(D.grid));const originalTerrain=Z,sourceShape=D.shape.slice();
const dims=D.shape.slice(),budget=canGPU&&canGPU.getExtension('OES_element_index_uint')?2400:201;
if(Math.max(...D.shape)>budget){
 const [h,w]=D.shape,ratio=budget/Math.max(w,h);
 const W=Math.max(2,Math.round(w*ratio)),H=Math.max(2,Math.round(h*ratio)),lo=new Float32Array(W*H);
 for(let i=0;i<H;i++)for(let j=0;j<W;j++){
  const u=j*(w-1)/(W-1),v=i*(h-1)/(H-1),x=Math.min(w-2,Math.floor(u)),y=Math.min(h-2,Math.floor(v)),a=u-x,b=v-y;
  lo[i*W+j]=((1-a)*Z[y*w+x]+a*Z[y*w+x+1])*(1-b)+((1-a)*Z[y*w+x+w]+a*Z[y*w+x+w+1])*b
 }
 Z=lo;D.shape=[H,W];D.fast=true
}
const [ny,nx]=D.shape,edge=[];
for(let x=0;x<nx-1;x++)edge.push(x);
for(let y=0;y<ny-1;y++)edge.push(y*nx+nx-1);
for(let x=nx-1;x>0;x--)edge.push((ny-1)*nx+x);
for(let y=ny-1;y>0;y--)edge.push(y*nx);
const first=nx*ny,vc=first+edge.length,IndexType=vc>65535?Uint32Array:Uint16Array;
const V=new Float32Array(vc*5),T=new IndexType((nx-1)*(ny-1)*6),B=new IndexType(edge.length*6+6);
for(let y=0,j=0;y<ny;y++)for(let x=0;x<nx;x++){
 const a=y*nx+x,k=5*a,u=x/(nx-1),v=y/(ny-1);
 V[k]=(u-.5)*D.size[0];V[k+1]=Z[a];V[k+2]=(v-.5)*D.size[1];V[k+3]=u;V[k+4]=v;
 if(x<nx-1&&y<ny-1){
 T[j++]=a;T[j++]=a+nx;T[j++]=a+1;T[j++]=a+1;T[j++]=a+nx;T[j++]=a+nx+1
 }
}
for(let i=0;i<edge.length;i++){
 const a=edge[i],j=(i+1)%edge.length,n=edge[j],k=(first+i)*5;
 V[k]=V[a*5];V[k+1]=D.range[0]-.055*Math.max(...D.size);V[k+2]=V[a*5+2];V[k+3]=V[a*5+3];V[k+4]=-1;
 B.set([a,n,first+i,n,first+j,first+i],i*6)
}
B.set([first,first+nx-1,first+nx+ny-2,first,first+nx+ny-2,first+2*nx+ny-3],edge.length*6);

const rad=Math.PI/180,clamp=(n,a,b)=>Math.max(a,Math.min(b,n));
let cvs=$('screen'), gl=null, draw,loaded=false, W=0,H=0,Y=D.angle,E=D.tilt, scale=1, height=D.exag, relief=1, kind=D.original?D.style:Math.max(1,D.style), focus=-1, labels=true, ox=0,oy=0,spin=false, flat=false,busy=false,transition=null,prior=0;
