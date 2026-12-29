// Ortho view. Along the viewing ray elevation is strictly increasing toward the eye.
// Store height per sample in a common frame for cut-out roofs, facades and editable solids.
const depthPass=(()=>{
 const tmp=document.createElement('canvas'),pen=tmp.getContext('2d');
 let z,rgba,pick,img,W=0,H=0,sx,sy,F,G,OX,OY,cs,sn,se,ce,k,cam,slow,on=false;
 const ramp=new Map(),rows=[],hits=[],stocks=[],grounds=new WeakMap();
 function rgb(r,g,b){return (255<<24)|(Math.round(clamp(b,0,255))<<16)|(Math.round(clamp(g,0,255))<<8)|Math.round(clamp(r,0,255))}
 function palette(v){
   if(!ramp.has(v)){let n=parseInt(v.replace('#',''),16);ramp.set(v,rgb(n>>16,n>>8&255,n&255))}
   return ramp.get(v)
 }
 function mix(c,t,p){return rgb((c&255)*(1-p)+(t&255)*p,(c>>8&255)*(1-p)+(t>>8&255)*p,(c>>16&255)*(1-p)+(t>>16&255)*p)}
 function begin(c,active){
   on=!!active;fleetMode=false;clearRiders();hits.length=1;if(!on)return;
   cam=c;slow=moving();
   const f=Math.min(slow?.72:Math.max(1,Math.min(1.5,devicePixelRatio||1)),Math.sqrt((slow?[470000,328000,211000,158000][orbitLoad]:1880000)/Math.max(1,innerWidth*innerHeight)));
   let w=Math.max(1,Math.round(innerWidth*f)),h=Math.max(1,Math.round(innerHeight*f));
   if(w!==W||h!==H){
    W=tmp.width=w;H=tmp.height=h;
    const N=W*H;
    if(!z||z.length<N){
     z=new Float32Array(N);pick=new Uint16Array(N);rgba=new Uint32Array(N)
    }
    img=new ImageData(new Uint8ClampedArray(rgba.buffer,0,4*N),W,H);
    while(rows.length<H)rows.push([])
   }
   const N=W*H;z.fill(-Infinity,0,N);rgba.fill(0,0,N);pick.fill(0,0,N);
   sx=W/innerWidth;sy=H/innerHeight;
   F=c.f*sx;G=c.f*sy;OX=(.5+ox)*W-c.x0*F;OY=(.506+oy)*H+c.y0*G;
   cs=c.c;sn=c.s;se=c.se;ce=c.ce;k=height*relief;
 }
  // Only tiles touched by moving actors are allocated. Static depth remains unchanged.
 const layers=[],pool=[],riders=[],tile=document.createElement('canvas'),T=96;
 tile.width=tile.height=T;const riderPen=tile.getContext('2d');
 let fleetMode=false,cols=0;
 function clearRiders(){
   layers.forEach(cell=>{if(pool.length<36)pool.push(cell)})
   layers.length=0;cols=Math.ceil(W/T);riders.length=1
 }
 function startActors(){
   clearRiders();fleetMode=on
 }
 function actor(i,h,C,id){
   const x=i%W,y=i/W|0,n=(y/T|0)*cols+(x/T|0),u=(y%T)*T+x%T;
   let b=layers[n];
   if(!b){
     b=pool.pop();
     if(!b){
       const img=riderPen.createImageData(T,T);
       b={img,color:new Uint32Array(img.data.buffer),front:new Float32Array(T*T),who:new Uint16Array(T*T)}
     }
     b.color.fill(0);b.front.fill(-Infinity);b.who.fill(0);layers[n]=b
   }
   if(h>b.front[u]){b.who[u]=id;b.color[u]=C;b.front[u]=h}
 }
 function finishActors(g){
   if(!fleetMode)return;
   fleetMode=false;g.save();g.imageSmoothingEnabled=false;
   layers.forEach((b,n)=>{
    riderPen.putImageData(b.img,0,0);
    g.drawImage(tile,(n%cols)*T/sx,(n/cols|0)*T/sy,T/sx,T/sy)
   });
   g.restore()
 }
 function put(i,z0,C,id){
  if(z0<=z[i])return;
  if(fleetMode){actor(i,z0,C,id);return}
  z[i]=z0;rgba[i]=C;pick[i]=id
 }
 function tri(a,b,c,C,id,im=null,U=null,V=null,R=null){
   const dx=b[0]-a[0],dy=b[1]-a[1],ex=c[0]-a[0],ey=c[1]-a[1],area=dx*ey-ex*dy;
   if(Math.abs(area)<.00001)return;
   const zx=((b[2]-a[2])*ey-(c[2]-a[2])*dy)/area,zy=((c[2]-a[2])*dx-(b[2]-a[2])*ex)/area;
   const top=Math.max(0,Math.ceil(Math.min(a[1],b[1],c[1])-.5)),end=Math.min(H,Math.ceil(Math.max(a[1],b[1],c[1])-.5));
   if(top>=end)return;
   let tx,ty,vx,vy;
   if(im){
    tx=((V[3]-U[3])*ey-(R[3]-U[3])*dy)/area;ty=((R[3]-U[3])*dx-(V[3]-U[3])*ex)/area;
    vx=((V[4]-U[4])*ey-(R[4]-U[4])*dy)/area;vy=((R[4]-U[4])*dx-(V[4]-U[4])*ex)/area
   }
   const u=dy?dx/dy:0,v=ey?ex/ey:0,w=ey!==dy?(ex-dx)/(ey-dy):0;
   for(let j=top;j<end;j++){
    const y=j+.5,side=a[1]>y,s2=b[1]>y,s3=c[1]>y;
    const l=side!==s2?a[0]+(y-a[1])*u:a[0]+(y-a[1])*v;
    const r=side!==s3&&side!==s2?a[0]+(y-a[1])*v:b[0]+(y-b[1])*w;
    let p=Math.max(0,Math.ceil(Math.min(l,r)-.5)),x1=Math.min(W,Math.ceil(Math.max(l,r)-.5));
    let h=a[2]+(p+.5-a[0])*zx+(y-a[1])*zy;
    if(im){
      let s=U[3]+(p+.5-a[0])*tx+(y-a[1])*ty,t=U[4]+(p+.5-a[0])*vx+(y-a[1])*vy;
      for(let i=j*W+p,end=j*W+x1;i<end;i++,h+=zx,s+=tx,t+=vx)if(h>z[i]){
        const q=im.px[clamp(t|0,0,im.h-1)*im.w+clamp(s|0,0,im.w-1)];
        if(q>>>24)put(i,h,q,id)
      }
    }else for(let i=j*W+p,last=j*W+x1;i<last;i++,h+=zx)put(i,h,C,id);
   }
 }
// @include render/studio-roofs
 function house(h,coat,col,detail){
   if(landmarks.skips(h))return;
   const sh=h.shell,top=(sh.top-center)*k+h.z*relief;
   const id=hits.push(['roof',0,0,0,h.host||h,h.geo])-1;
   if(D.sandbox?.studio&&sh&&!h.host){studioHouse(h,id,top);return}
   const r=palette(col),edge=mix(r,-1,.55),trim=detail&&F>1.14;
   const facade=detail&&h.z*G*ce>13;
   const levels=facade?Math.min(18,Math.floor(h.z/3.05),Math.max(1,Math.floor(h.z*G*ce/4))):0;
   let low=H,hi=0;
   for(const loop of sh.loops){
    let prev=loop[loop.length-1],u=OX+(prev[0]*cs-prev[1]*sn)*F,t=OY+((prev[0]*sn+prev[1]*cs)*se-top*ce)*G;
    let base=(prev[2]-center)*k;
    for(const p of loop){
     const x=OX+(p[0]*cs-p[1]*sn)*F,y=OY+((p[0]*sn+p[1]*cs)*se-top*ce)*G,b=(p[2]-center)*k;
     const y0=Math.max(0,Math.ceil(Math.min(t,y)-.5)),y1=Math.min(H,Math.ceil(Math.max(t,y)-.5));
     if(y0<y1){
      const m=(x-u)/(y-t);
      low=Math.min(low,y0);hi=Math.max(hi,y1);
      for(let yy=y0;yy<y1;yy++)rows[yy].push(u+(yy+.5-t)*m)
     }
     const x0=Math.max(0,Math.ceil(x-.5)),x1=Math.min(W,Math.ceil(u-.5));
     if(x0<x1&&u-x>.001&&ce>.00001){
       const du=u-x,dt=t-y,q=(du*.57-dt)/(Math.hypot(du,dt)+.0001);
       const wall=palette(coat[clamp(Math.round(1.16+2.4*q),0,4)]);
       const win=mix(wall,sh.k===1?0x33404b:0x5a4430,.52),rim=mix(wall,0x3c2d21,.26);
       const cols=levels&&du>6?Math.max(1,Math.floor(du/Math.max(4,Math.min(12,1.95*F)))):0;
       const unit=1/(ce*G);
       for(let i=x0;i<x1;i++){
         const f=(i+.5-x)/du,roof=y+dt*f,foot=roof+(top-b-(base-b)*f)*ce*G;
         const a=Math.max(0,Math.ceil(roof-.5)),end=Math.min(H,Math.ceil(foot-.5));
         const wc=trim&&du>2&&(i===x0||i===x1-1)?rim:wall;
         let z0=top-(a+.5-roof)*unit;
         const row=cols&&f>.07&&f<.93&&((f-.07)*cols/.86)%1<.62?levels/(h.z*G*ce):0;
         for(let j=a,idx=j*W+i;j<end;j++,idx+=W,z0-=unit){
          if(z0<=z[idx])continue;
          const line=(j+.5-roof)*row;
          z[idx]=z0;rgba[idx]=row&&line<levels&&Math.abs(line%1-.53)<.19?win:wc;pick[idx]=id
         }
       }
     }
     u=x;t=y;base=b
    }
   }
   for(let j=low;j<hi;j++){
     const list=rows[j];if(list.length>2)list.sort((a,b)=>a-b);else if(list.length===2&&list[0]>list[1]){let k=list[0];list[0]=list[1];list[1]=k}
     for(let i=0;i+1<list.length;i+=2){
       const x0=Math.ceil(list[i]-.5),x1=Math.ceil(list[i+1]-.5);
       const p=j*W+Math.max(0,x0),end=j*W+Math.min(W,x1);
       for(let t=p;t<end;t++)if(top>z[t]){
        z[t]=top;rgba[t]=trim&&x1-x0>5&&((t===p&&x0>=0)||(t===end-1&&x1<W))?edge:r;pick[t]=id
       }
     }
     list.length=0
   }
 }
  const textures=new WeakMap(),prefabs=new Map();
 function bitmap(im){
  if(!im?.naturalWidth)return null;
  if(textures.has(im))return textures.get(im);
  const cv=document.createElement('canvas'),pc=cv.getContext('2d');
  const w=cv.width=im.naturalWidth,h=cv.height=im.naturalHeight;pc.drawImage(im,0,0);
  const tex={w,h,px:new Uint32Array(pc.getImageData(0,0,w,h).data.buffer)};
  textures.set(im,tex);return tex
 }
 function prop(a,key,p,angle,hit,im,u=1,v=1,w=1){
  if(!on||!p)return;
  const [vs,fs]=sceneModels[1][key];
  let src=prefabs.get(key);
  if(!src){
    const tris=[];let n=1;
    for(const f of fs){
      const col=sceneModels[0][f.at(-1)].match(/../g).map(x=>parseInt(x,16));
      for(let j=1;j<f.length-2;j++)tris.push([f[0],f[j],f[j+1],col])
    }
    for(const q of vs)n=Math.max(n,Math.abs(q[0])*2,Math.abs(q[1])*2,q[2]);
    src={n,tris};prefabs.set(key,src)
  }
  const n=src.n*Math.max(u,v,w);
  const m={tris:src.tris,uv:vs,tex:bitmap(im),v:vs.map(q=>[q[0]*u/n,q[1]*v/n,q[2]*w/n])};
  unit(a,m,{id:0,angle:angle/rad,m:n,env:'fixed'},{p},hit,false)
 }
 function stock(n){
   if(stocks[n])return stocks[n];
   const [vs,fs]=mobility.meshFor(n),v=vs.map(p=>p.map(x=>x/mobility.size[n])),tris=[];
   for(const face of fs){
     const tint=sceneModels[0][face.at(-1)].match(/../g).map(x=>parseInt(x,16));
     for(let j=1;j<face.length-2;j++)tris.push([face[0],face[j],face[j+1],tint])
   }
   return stocks[n]={v,tris}
 }
 function feet(m){
   if(grounds.has(m))return grounds.get(m);
   const edges=[],points=[];
   for(let i=0;i<m.v.length;i++)if(Math.abs(m.v[i][2])<.0001)points.push(i);
   if(points.length>1&&points.length<=256){
     for(const [a,b,c]of m.tris){
       const d=[a,b,c].filter(i=>Math.abs(m.v[i][2])<.0001);
       if(d.length===2)edges.push(d)
     }
   }
   const f={points,edges};grounds.set(m,f);return f
 }
// @include render/kit-lod
 function unit(a,m,obj,loc,hit,focus){
   if(!on)return false;
   const p=loc.p,dim=obj.m,angle=obj.angle*rad,co=Math.cos(angle),si=Math.sin(angle);
   const grounded=obj.env==='fixed'||obj.id>=5&&obj.env==='land'&&obj.speed===0;
   const pitch=grounded?0:loc.tilt,ct=Math.cos(pitch),st=Math.sin(pitch);
   let px=OX+(p[0]*cs-p[1]*sn)*F,py=OY+((p[0]*sn+p[1]*cs)*se-(p[2]-center)*k*ce)*G,box=Math.max(10,dim*F*1.6);
   if(px< -box||py< -box||px>W+box||py>H+box)return true;
   if(!a.scene.visibleAt(p,dim))return true;
   if(!m)m=stock(obj.id);
   let anchor=(p[2]-center)*k;
   const fixedKit=grounded&&D.sandbox?.studio&&!fleetMode&&m.front&&m.kit&&m.kit!=='轨'&&!m.tex;
   if(fixedKit&&slow&&!focus&&dim*F<235&&quickUnit(m,obj,p,hit,co,si,dim))return true;
   const local=m.v.map(([x,y,z])=>{
     if(m.front)y=-y;
     const s=ct*x-st*z,rx=(s*co+y*si)*dim,ry=(s*si-y*co)*dim;
     return [p[0]+rx,p[1]+ry,(st*x+ct*z)*dim]
   });
   function sample(x,y){
     return (a.point(clamp((x/D.size[0]+.5)*(a.nx-1),0,a.nx-1),clamp((y/D.size[1]+.5)*(a.ny-1),0,a.ny-1))[2]-center)*k
   }
   const track=m.kit==='轨'&&grounded;
   const contact=grounded&&!track?feet(m):null;
   if(contact){
     if(contact.points.length)anchor=-Infinity;
     for(const i of contact.points)anchor=Math.max(anchor,sample(local[i][0],local[i][1]));
     for(const [i,j]of contact.edges){
       const u=local[i],v=local[j],n=Math.min(32,Math.max(1,Math.ceil(Math.hypot(u[0]-v[0],u[1]-v[1])/2)));
       for(let s=1;s<n;s++)anchor=Math.max(anchor,sample(u[0]+(v[0]-u[0])*s/n,u[1]+(v[1]-u[1])*s/n))
     }
   }
   const base=fixedKit?{m,x:p[0],y:p[1],z:p[2],dim,angle:obj.angle,c:center,k,h:anchor,skirt:[],drop:0}:null;
   if(base)groundBases.set(obj,base);
   const project=(x,y,z)=>[OX+(x*cs-y*sn)*F,OY+((x*sn+y*cs)*se-z*ce)*G,z];
   const vertices=local.map(([x,y,z])=>project(x,y,(track?sample(x,y):anchor)+z));
   const id=(fleetMode?riders:hits).push(hit)-1,paint=obj.tint&&pigment[obj.tint]?palette(pigment[obj.tint]):null;
   if(contact&&contact.edges.length){
    // Vertical plinths follow the foot perimeter only. No solid slab across an open portico.
    const under=rgb(102,94,85);
    for(const [i,j]of contact.edges){
      const u=local[i],v=local[j],n=Math.min(32,Math.max(1,Math.ceil(Math.hypot(u[0]-v[0],u[1]-v[1])/2)));
      let vp=vertices[i],bp=project(u[0],u[1],sample(u[0],u[1])-.035);
      for(let t=1;t<=n;t++){
       const x=u[0]+(v[0]-u[0])*t/n,y=u[1]+(v[1]-u[1])*t/n;
       const vt=project(x,y,anchor),bt=project(x,y,sample(x,y)-.035);
       if(base){
         const drop=anchor-Math.min(bp[2],bt[2]);
         if(drop>.035001){
           base.drop=Math.max(base.drop,drop);
           const f=(t-1)/n;
           base.skirt.push(u[0]+(v[0]-u[0])*f,u[1]+(v[1]-u[1])*f,bp[2],x,y,bt[2])
         }
       }
       tri(vp,bp,bt,under,id);tri(vp,bt,vt,under,id);vp=vt;bp=bt
      }
    }
   }
   for(const [i,j,b,tint]of m.tris){
     const A=vertices[i],B=vertices[j],C=vertices[b];
     const x=B[0]-A[0],y=B[1]-A[1],z=(B[2]-A[2])*G+ce*y;
     const v=C[0]-A[0],w=C[1]-A[1],h=(C[2]-A[2])*G+ce*w,L=(x*w-v*y)*se;
     if(Math.abs(L)<1e-7)continue;
     const X=y*h-z*w,Y=z*v-x*h,sh=.79+.245*(L<0?-1:1)*(-.63*X-.27*Y+.95*L)/Math.hypot(X,Y,L);
     const col=rgb(tint[0]*sh+4,tint[1]*sh+6,tint[2]*sh+8);
     if(m.tex)tri(A,B,C,col,id,m.tex,m.uv[i],m.uv[j],m.uv[b]);else tri(A,B,C,paint===null?col:mix(col,paint,.66),id);
   }
   return true
 }
 function finish(g){
   if(!on)return;
   pen.putImageData(img,0,0);g.drawImage(tmp,0,0,innerWidth,innerHeight)
 }
 function at(x,y){
   if(!on||x<0||y<0||x>=innerWidth||y>=innerHeight)return null;
   const xx=x*sx|0,yy=y*sy|0;
   const v=layers[(yy/T|0)*cols+(xx/T|0)],unit=v&&riders[v.who[(yy%T)*T+xx%T]];
   if(unit)return unit;
   const h=hits[pick[yy*W+xx]];
   return h?.[0]==='roof'?['roof',x,y,0,h[4],h[5]]:h||null
 }
 return {begin,house,unit,finish,at,startActors,finishActors,prop,active:()=>on}
})();
