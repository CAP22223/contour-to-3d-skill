function movingGrid(stride){
 const X=nx-1,Y=ny-1,cols=Math.ceil(X/stride),rows=Math.ceil(Y/stride);
 const top=new IndexType(6*cols*rows),edgePairs=2*(cols+rows);
 const wall=new IndexType(6*edgePairs+6);
 let a=0,t=0;
 function side(i,j){
   if(j===edge.length)j=0;
   wall[a++]=edge[i];wall[a++]=edge[j];wall[a++]=first+i;
   wall[a++]=edge[j];wall[a++]=first+j;wall[a++]=first+i
 }
 for(let y=0;y<Y;y+=stride){
  const d=Math.min(stride,Y-y),v=d*nx;
  side(X+y,X+y+d);side(2*X+2*Y-y-d,(2*X+2*Y-y)%edge.length);
  for(let x=0;x<X;x+=stride){
   const p=y*nx+x,r=Math.min(stride,X-x);
   if(y===0){side(x,x+r);side(2*X+Y-x-r,2*X+Y-x)}
   top[t++]=p;top[t++]=p+v;top[t++]=p+r;
   top[t++]=p+r;top[t++]=p+v;top[t++]=p+v+r
  }
 }
 wall.set(B.subarray(B.length-6),a);return [top,wall]
}
function software(){
 const native=[T,B],skim=nx*ny>3000?movingGrid(Math.max(2,Math.ceil(Math.max(nx,ny)/92))):native;
 const broad=nx*ny>2900?movingGrid(Math.max(3,Math.ceil(Math.max(nx,ny)/64))):skim;
 let grade=0,cool=0;
 const widths=[540,456,392,348],heights=[368,312,268,238];
 const big=cvs.getContext('2d'),buf=document.createElement('canvas'),cx=buf.getContext('2d',{alpha:true});
 const canvasWidth=()=>W,canvasHeight=()=>H;
 const texture=surfaces(im=>{const c=document.createElement('canvas');c.width=im.width;c.height=im.height;let x=c.getContext('2d');x.drawImage(im,0,0);const res={w:c.width,h:c.height,d:x.getImageData(0,0,c.width,c.height).data};c.width=c.height=1;return res});
 let img,depth;
 return ()=>{
  const start=performance.now(),quick=moving(),fac=quick?Math.min(1,widths[Math.max(orbitLoad,grade)]/canvasWidth(),heights[Math.max(orbitLoad,grade)]/canvasHeight()):1;
  const W=Math.max(2,Math.round(canvasWidth()*fac)),H=Math.max(2,Math.round(canvasHeight()*fac));
  if(cvs.width!==W||cvs.height!==H){cvs.width=W;cvs.height=H}
  if(!img||img.width!==W||img.height!==H){buf.width=W;buf.height=H;img=cx.createImageData(W,H);depth=new Float32Array(W*H)}
  let dst=img.data;const out32=new Uint32Array(dst.buffer);out32.fill(0);depth.fill(2);
  const t=texture(kind),sh=texture(3),src32=new Uint32Array(t.d.buffer);
  const light=!kind||kind===paperIndex?(kind===paperIndex?.26:(D.light??.84))*relief:0;
  const alpha=new Uint32Array(new Uint8Array([0,0,0,255]).buffer)[0];
  const over=annotations.scene.drape.current(),local=over?.local,st=over?.mode;
  const fetchRoad=annotations.scene.drape.sampleCPU,area=fetchRoad(over?.v,W/innerWidth),base=fetchRoad(over?.b,W/innerWidth),sv=area?.uv,bs=base?.uv,has=over&&(st[0]>0||st[2]>0||over.transit);

  for(let i=0;i<P.length;i+=5){P[i]=(P[i]+1)*W*.5;P[i+1]=(1-P[i+1])*H*.5}
  const mask32=has&&new Uint32Array(area.data.buffer),base32=has&&new Uint32Array(base.data.buffer);
  const chosen=quick&&scale<3.5?(orbitLoad>1&&scale<1.8&&height*(max-min)*scale*viewUnits<90?broad:Math.max(orbitLoad,grade)>0?skim:native):native;
  for(let ids of chosen){
   const rim=ids===chosen[1];if(rim&&relief<.001)break;
   for(let j=0;j<ids.length;j+=3){
    const a=ids[j]*5,b=ids[j+1]*5,c=ids[j+2]*5,x=P[a],y=P[a+1],xb=P[b],yb=P[b+1],xc=P[c],yc=P[c+1];
    if(x<0&&xb<0&&xc<0||x>=W&&xb>=W&&xc>=W||y<0&&yb<0&&yc<0||y>=H&&yb>=H&&yc>=H)continue;
    let l=Math.max(0,Math.ceil(Math.min(x,xb,xc))),r=Math.min(W-1,Math.floor(Math.max(x,xb,xc)));
    let u=Math.max(0,Math.ceil(Math.min(y,yb,yc))),v=Math.min(H-1,Math.floor(Math.max(y,yb,yc)));
    let den=(yb-yc)*(x-xc)+(xc-xb)*(y-yc);if(Math.abs(den)<1e-8||l>r||u>v)continue;
    const inv=1/den;
    for(let py=u;py<=v;py++)for(let px=l;px<=r;px++){
     let f=((yb-yc)*(px-xc)+(xc-xb)*(py-yc))*inv,g=((yc-y)*(px-xc)+(x-xc)*(py-yc))*inv,h=1-f-g;
     if(f<-.00005||g<-.00005||h<-.00005)continue;
     let i=py*W+px,z=f*P[a+2]+g*P[b+2]+h*P[c+2];if(z>depth[i])continue;depth[i]=z;
     let addr=i*4;
     if(rim){
      dst[addr+3]=255;let q=f*(V[a+4]>=0)+g*(V[b+4]>=0)+h*(V[c+4]>=0);
      dst[addr]=74+102*q;dst[addr+1]=94+92*q;dst[addr+2]=122+79*q;continue
     }
     let s=clamp(P[a+3]*f+P[b+3]*g+P[c+3]*h,0,1),jv=clamp(P[a+4]*f+P[b+4]*g+P[c+4]*h,0,1);
     const ix=((jv*(t.h-1)+.5)|0)*t.w+((s*(t.w-1)+.5)|0);
     if(!light)out32[i]=src32[ix]|alpha;
     else{
       const p=ix*4,m=1+light*(sh.d[4*(((jv*(sh.h-1)+.5)|0)*sh.w+((s*(sh.w-1)+.5)|0))]/205-1);
       dst[addr]=t.d[p]*m;dst[addr+1]=t.d[p+1]*m;dst[addr+2]=t.d[p+2]*m;dst[addr+3]=255
     }
     if(has){
       let a=s*sv[0]+sv[2],b=jv*sv[1]+sv[3],tile=area,opacity=1,mask=mask32;
       if(local&&(a<0||a>1||b<0||b>1)){
          if(st[3]>=2)continue;
          a=s*bs[0]+bs[2];b=jv*bs[1]+bs[3];tile=base;opacity=2-st[3];mask=base32
       }
       const N=tile.N,x=Math.min(N-1,(a*N)|0),y=Math.min(N-1,(b*N)|0),mi=y*N+x;
       if(mask[mi]===alpha)continue;
       const ref=tile.data,k=mi*4;
       const r=Math.max(ref[k]*st[0],ref[k+1]*st[1],(255-ref[k+3])*over.transit)*opacity/255,shade=ref[k+2]*st[2]/255;
       if(r>.002||shade>.002){
         dst[addr]=(dst[addr]*(1-shade)+87*shade)*(1-r)+22*r;
         dst[addr+1]=(dst[addr+1]*(1-shade)+104*shade)*(1-r)+26*r;
         dst[addr+2]=(dst[addr+2]*(1-shade)+125*shade)*(1-r)+33*r
       }
     }
    }
   }
  }
  big.putImageData(img,0,0);
  // Lower only the working surface on slow CPU frames. Hysteresis avoids
  // toggling resolution on alternating frames. Restored automatically on release.
  const dt=performance.now()-start;
  if(quick){
    if(dt>26&&grade<3){grade=Math.min(3,grade+(dt>44?2:1));cool=0}
    else if(dt<14&&grade>0){if(++cool>=24){grade--;cool=0}}
    else cool=0
  }else if(dt>103&&grade===0)grade=1
 }
}
