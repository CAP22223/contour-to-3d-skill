// Reusable workshop geometry. Coordinates stay in the footprint's metric frame until the final normalisation.
function makeSiteMesh(site,tier,decode){
 const {q,t,b,p,loops}=site,verts=[],tris=[],inks=new Map(),pi=Math.PI;
 const paint=h=>{if(!inks.has(h))inks.set(h,[0,2,4].map(i=>parseInt(h.slice(i,i+2),16)));return inks.get(h)};
 const tri=(i,j,k,tint)=>tris.push([i,j,k,paint(tint)]),add=p=>verts.push(p)-1;
 const dims=path=>landmarks.rect(path);
 const middle=path=>landmarks.center(path)[0];
 const measure=path=>{try{return landmarks.center(path)[1]}catch{return 0}};
 const wall='d7c8b3',cream='f3e8ce',pale='fff5dc',brass='d7a357',ash='b6a592',iron='4e6077',slate='415575',navy='192f50',charcoal='2e3a4b';
 function axes(ring,major=true){
  const r=dims(ring),flip=major&&r.w<r.h,a=r.angle+(flip?pi/2:0),C=Math.cos(a),S=Math.sin(a);
  let x0=Infinity,y0=Infinity,x1=-Infinity,y1=-Infinity;
  for(let i=0;i<ring.length;i++){
   const [x,y]=ring[i],u=x*C+y*S,v=-x*S+y*C;
   x0=Math.min(x0,u);y0=Math.min(y0,v);x1=Math.max(x1,u);y1=Math.max(y1,v)
  }
  const mx=(x0+x1)/2,my=(y0+y1)/2;
  return {w:x1-x0,d:y1-y0,a,at:(x,y,z=0)=>[(mx+x)*C-(my+y)*S,(my+y)*C+(mx+x)*S,z],local:([x,y])=>[x*C+y*S-mx,-x*S+y*C-my]}
 }
 const plane=axes(t),P=plane.at,A=plane.w,B=plane.d;
 const parts=q.parts.map(([lo,hi,roof,cap,r])=>{const t=decode(r);return {lo,hi,roof,cap,t,area:measure(t)}}).filter(v=>v.area>=.5&&v.hi>v.lo);
 const H=q.h>0?q.h:q.levels>0?q.levels*3.4:clamp(Math.sqrt(q.area)*.47,6,28);
 const small=tier===2,mid=tier>0,limit=small?580:mid?1350:3240;
 const rect=(at,cx,cy,z,w,d)=>[at(cx-w/2,cy-d/2,z),at(cx+w/2,cy-d/2,z),at(cx+w/2,cy+d/2,z),at(cx-w/2,cy+d/2,z)];
 function panel(l,r,c,cap){
  const a=l.map(add),b=r.map(add),n=l.length;
  for(let i=0;i<n;i++){const j=(i+1)%n;tri(a[i],a[j],b[j],c);tri(a[i],b[j],b[i],c)}
  if(cap)for(let i=2;i<n;i++)tri(b[0],b[i-1],b[i],cap)
 }
 function box(x,y,z,w,d,h,c,cap=c,at=P,w2=w,d2=d){
   if(w>.001&&d>.001&&h>.001)panel(rect(at,x,y,z,w,d),rect(at,x,y,z+h,w2,d2),c,cap)
 }
 function tube(a,b,w,col,n=4,w2=w,end=true){
  let [x,y,z]=a,dx=b[0]-x,dy=b[1]-y,dz=b[2]-z,r=Math.hypot(dx,dy,dz);if(r<.001)return;
  dx/=r;dy/=r;dz/=r;
  const l=Math.hypot(dx,dy),i=l>1e-6?-dy/l:1,j=l>1e-6?dx/l:0;
  const ring=(o,v)=>Array.from({length:n},(_,k)=>{const c=Math.cos(2*pi*(k+.5)/n)*v,s=Math.sin(2*pi*(k+.5)/n)*v;
   return [o[0]+c*i-dz*j*s,o[1]+c*j+dz*i*s,o[2]+s*(dx*j-dy*i)]});
  panel(ring(a,w),ring(b,w2),col,end?col:null)
 }
 function plate(x,y,z,r,n,fn,col){
  const root=add(fn(x,y,z)),vs=Array.from({length:n},(_,i)=>add(fn(x+r*Math.sin(i*2*pi/n),y,z+r*Math.cos(i*2*pi/n))));
  for(let i=0;i<n;i++)tri(root,vs[i],vs[(i+1)%n],col)
 }
 function dial(fn,x,y,z,r){
  const N=small?12:mid?18:26;
  plate(x,y,z,r,N,fn,brass);plate(x,y+.028,z,r*.92,N,fn,navy);plate(x,y+.055,z,r*.82,N,fn,pale);
  const line=(a,from,to,w,c,dep)=>{
    const at=(X,Y,Z)=>fn(x+X*Math.cos(a)+Z*Math.sin(a),y+dep+Y,z-X*Math.sin(a)+Z*Math.cos(a));
    const h1=add(at(-w,0,from)),h2=add(at(w,0,from)),h3=add(at(w,0,to)),h4=add(at(-w,0,to));tri(h1,h2,h3,c);tri(h1,h3,h4,c)
  };
  if(!small)for(let i=0;i<12;i++)line(i*pi/6,r*.65,r*.80,r*(i%3?.025:.043),navy,.09);
  line(-pi/3,-r*.08,r*.53,r*.05,navy,.12);line(pi/4,0,r*.73,r*.034,navy,.13)
 }
 function tower(){
   const w=Math.min(A,B)*.90,d=w*.992,clock=q.type==='clock',roof=clock?navy:'437f74',stem=clock?'d7b98b':'b96b4a';
   const slab=(z,h,r,c,r2=r)=>box(0,0,z*H,w*r,d*r,h*H,c,c,P,w*r2,d*r2);
   slab(0,.043,1,ash);slab(.042,.472,.914,stem);slab(.048,.017,.97,cream);
   for(let s of [-1,1])for(let f of [-1,1]){
    box(s*w*.413,f*d*.413,H*.047,w*.096,d*.096,H*.47,clock?'f1d59e':'d08b62');
    if(clock&&!mid)box(s*w*.37,f*d*.37,H*.612,w*.115,d*.115,H*.106,brass,brass,P,.05,.05)
   }
   if(!small)for(let g=0;g<4;g++){
    const a=pi*g/2,at=(x,y,z)=>P(x*Math.cos(a)-y*Math.sin(a),x*Math.sin(a)+y*Math.cos(a),z);
    for(let j=-1;j<=1;j++)box(j*w*.187,.46*w,H*.148,w*.084,.075,H*.312,clock?'9e8161':'9a5536',ash,at)
   }
   slab(.489,.017,.954,cream);slab(.506,.019,1.044,brass);slab(.524,.117,.954,clock?navy:cream);
   for(let i=0;i<4;i++){
    const a=i*pi/2,at=(x,y,z)=>P(x*Math.cos(a)-y*Math.sin(a),x*Math.sin(a)+y*Math.cos(a),z);
    if(clock)dial(at,0,.486*w,H*.58,Math.min(H*.054,w*.358));
    else for(let j=-1;j<=1;j++)box(j*w*.229,.48*w,H*.543,w*.13,.08,H*.083,navy,iron,at);
    if(!small)for(const f of [-1,1])box(f*w*.43,.473*w,H*.522,w*.054,.4,H*.123,cream,cream,at)
   }
   slab(.639,.014,1.035,cream);slab(.653,.013,1.012,brass);slab(.666,.154,1.005,roof,.29);
   slab(.816,.012,.37,brass);slab(.827,.067,.256,clock?cream:roof);slab(.894,.012,.338,brass);
   slab(.905,.074,.326,roof,.025);tube(P(0,0,H*.974),P(0,0,H),w*.025,brass,6,w*.004)
 }
 function padset(){
   const list=parts.filter(r=>r.lo<.02).sort((a,b)=>b.area-a.area).slice(0,4);
   if(list.length!==4||list[3].area<list[0].area*.60)throw Error('缺少四个可核对的独立支墩。');
   const pts=list.map(r=>plane.local(middle(r.t)));
   if(new Set(pts.map(([x,y])=>Math.sign(x)+','+Math.sign(y))).size!==4)throw Error('四个支墩的方向不明确。');
   return pts
 }
 function arch(){
   const pads=padset(),X=pads.reduce((n,t)=>n+Math.abs(t[0]),0)/4,Y=pads.reduce((n,t)=>n+Math.abs(t[1]),0)/4;
   const w=Math.min(A*.274,X*.972),d=Y*.755,R=X-w/2,span=2*X+w,depth=2*Y+d;
   for(const [x,y]of pads){
    box(x,y,0,w,d,H*.044,ash);
    box(x,y,H*.042,w*.974,d*.98,H*.57,wall);
    for(const z of [.055,.456,.565])box(x,y,H*z,w*1.02,d*1.022,H*.017,z===.456?'be9963':cream);
    if(!small){
     const Yp=y+Math.sign(y)*d*.49;
     box(x,Yp,H*.134,w*.6,.51,H*.234,ash);
     for(let k=-1;k<=1;k++)box(x+.147*w*k,Yp+.3*Math.sign(y),H*.155,w*.095,.42,H*(.12+.033*(1-Math.abs(k))),cream);
    }
   }
   for(const s of [-1,1])box(s*X,0,.432*H,w,depth*.994,H*.281,wall);
   const n=mid?9:17;
   function intrados(i){let a=i*pi/n;return [R*Math.cos(a),H*.475+R*Math.sin(a)]}
   for(let i=0;i<n;i++){
    const [x,z]=intrados(i),[u,v]=intrados(i+1),face=y=>[P(u,y,v),P(x,y,z),P(x,y,.709*H),P(u,y,.709*H)];
    const f=face(-depth*.5),g=face(depth*.5);panel([f[0],f[1],g[1],g[0]],[f[3],f[2],g[2],g[3]],i%2?wall:'deceb6',wall);
    if(!mid)for(const s of [-1,1])tube(P(x,s*(depth/2+.05),z),P(u,s*(depth/2+.05),v),.29,cream,5)
   }
   for(const [z,h,w0,d0,c] of [[.695,.066,1,.99,wall],[.76,.021,1.044,1.035,cream],[.781,.028,1.028,1.018,ash],[.809,.078,1,.99,wall],[.887,.023,1.048,1.04,cream],[.91,.064,.986,.954,'cfbfa6'],[.974,.026,1,.98,cream]])box(0,0,z*H,span*w0,depth*d0,h*H,c);
   if(!mid)for(let k=-5;k<=5;k++)for(const s of [-1,1])box(span*k*.085,depth*.5*s,H*.815,span*.009,.23,H*.068,cream)
 }
 function lattice(){
   const pads=padset(),hc='a67755',d='704b36',lt='d19c6d',levels=[[0,1,.1],[.014,1,.1],[.176,.49,.069],[.35,.238,.047],[.837,.052,.028]];
   const spans=[0,1,2,3,4];
   for(const [x,y]of pads){
    box(x,y,0,A*.104,B*.104,H*.014,ash);
    for(const i of spans.slice(1,4)){
      const [z,m,r]=levels[i],[z2,n,r2]=levels[i+1],p=(u,v)=>P(x*m+u*A*r*.5,y*m+v*B*r*.5,z*H),q=(u,v)=>P(x*n+u*A*r2*.5,y*n+v*B*r2*.5,H*z2);
      if(small){tube(p(0,0),q(0,0),r*A*.60,hc,4,r2*A*.65);continue}
      for(let u of [-1,1])for(let v of [-1,1])tube(p(u,v),q(u,v),A*(i===3?.007:.011),hc,4,A*.0065,false);
      const lin=(a,b,t)=>a.map((u,k)=>u+(b[k]-u)*t),N=i===3?8:4;
      if(!mid)for(let j=0;j<N;j++){
        const v=j%2===0?1:-1,u=Math.sign(x),w=Math.sign(y);
        for(const [i1,i2,j1,j2]of [[u,v,u,-v],[v,w,-v,w]]){
         const l=lin(p(i1,i2),q(i1,i2),j/N),r=lin(p(j1,j2),q(j1,j2),(j+1)/N);
         tube(l,r,i===3?.51:.71,lt,3,i===3?.39:.62,false)
        }
      }
    }
   }
   for(const [z,w]of [[.176,.502],[.35,.301],[.837,.147]]){
    box(0,0,z*H-.85,A*w,B*w,2.4,d,lt);box(0,0,z*H+1.1,A*w*.95,B*w*.95,1.9,hc)
   }
   if(!mid)for(const dir of [0,1])for(const s of [-1,1]){
    const pt=i=>{const u=(i/12-1)*A*.354,z=(.048+.113*Math.sqrt(Math.max(0,1-(i/12-1)**2)))*H,m=s*(.395-z/H*1.1)*B;return dir?P(u,m,z):P(m,u,z)};
    for(let i=0;i<24;i++)tube(pt(i),pt(i+1),1.15,hc,4,1.15,false)
   }
   box(0,0,H*.841,A*.088,B*.088,H*.068,hc,hc,P,A*.047,B*.047);
   tube(P(0,0,H*.901),P(0,0,H),A*.015,iron,7,.26)
 }
 function wheel(){
   const r=Math.min(A*.468,H*.46),base=H*.524,z=base;
   const at=(i,s=0,b=1)=>P(r*b*Math.sin(2*pi*i/44),s,z+r*b*Math.cos(2*pi*i/44));
   for(let i=0;i<44;i++){
    tube(at(i),at(i+1),.86,'dae3ee',4,.86,false);
    if(!mid)tube(at(i,0,.96),at(i+1,0,.96),.56,iron,4,.56,false);
    if(i%2===0)tube(at(i),P(0,0,z),.16,'f6f9ff',3,.13,false);
   }
   for(let i=0;i<32;i++){
    const [x,y]=[r*1.019*Math.sin(i*pi/16),r*1.019*Math.cos(i*pi/16)];
    if(!small||i%2===0)box(x,0,z+y-1.2,3.35,3.3,2.54,'a1b5cb',cream)
   }
   for(const i of [-1,1])tube(P(i*A*.16,B*.38,0),P(0,0,z),1.9,'e0e7ef',6,1.3);
   tube(P(0,-B*.54,z),P(0,B*.6,z),3.5,iron,10)
 }
 // Deterministic simplification with an explicit face budget. On the main building keep
 // the surveyed silhouette. Inner loops are courtyards, never roofs.
 function reduce(path,max){
  if(path.length<=max)return path;
  let a=path.slice(),j=0;
  while(a.length>2*max&&a.length>350)a=a.filter((_,i)=>i%2===0);
  while(a.length>max){
    let best=Infinity;
    for(let i=0;i<a.length;i++){
     const [x,y]=a[i],u=a[(i+a.length-1)%a.length],v=a[(i+1)%a.length];
     const s=Math.abs((u[0]-x)*(v[1]-y)-(u[1]-y)*(v[0]-x));
     if(s<best){best=s;j=i}
    }
    a.splice(j,1)
  }
  return a
 }
 function fill(rings,z,tint){
   const edges=[],ys=new Set();
   for(const r of rings)for(let i=0;i<r.length;i++){
    const a=r[i],b=r[(i+1)%r.length];if(a[1]===b[1])continue;
    ys.add(a[1]);ys.add(b[1]);edges.push([a,b])
   }
   const y=[...ys].sort((a,b)=>a-b);
   const uv=([a,b],v)=>a[0]+(v-a[1])*(b[0]-a[0])/(b[1]-a[1]);
   for(let i=1;i<y.length;i++){
     const s=y[i-1],e=y[i],m=(s+e)*.5;
     const r=edges.filter(([a,b])=>a[1]>m!==b[1]>m).sort((a,b)=>uv(a,m)-uv(b,m));
     for(let j=1;j<r.length;j+=2){
       const l=r[j-1],h=r[j],v=add([uv(l,s),s,z]),w=add([uv(h,s),s,z]),x=add([uv(h,e),e,z]),u=add([uv(l,e),e,z]);
       if(Math.abs(uv(h,s)-uv(l,s))>1e-5)tri(v,w,u,tint);
       if(Math.abs(uv(h,e)-uv(l,e))>1e-5)tri(u,w,x,tint)
     }
   }
 }
 function building(){
   const church=q.type==='church',palace=q.type==='palace',lim=small?37:mid?72:116;
   const stone=church?'eadbc4':palace?'d7c9ba':q.type==='tower'?'90a5b5':'d8d2c8';
   const tile=church?'526681':palace?'697d80':'8b939d';
   const ss=(r,n)=>reduce(r,Math.max(4,Math.floor(n)));
   function piece(rings,lo,hi,roof,cap,tint,shade){
    const poly=rings[0],r=axes(poly),b=r.at;
    const shaped=rings.length===1&&['gabled','hipped','pyramidal','cone','dome','onion'].includes(roof);
    const lift=shaped?clamp(cap||Math.min((hi-lo)*.2,r.d*.28),0,hi-lo):0;
    const e=hi-lift;
    if(e>lo+.01)for(const t of rings)panel(t.map(([x,y])=>[x,y,lo]),t.map(([x,y])=>[x,y,e]),tint);
    if(!lift){fill(rings,hi,shade);return}
    if(roof==='gabled'||roof==='hipped'){
      const h=roof==='gabled'?r.w/2:Math.max(.01,(r.w-r.d)/2),a=add(b(-h,0,hi)),c=add(b(h,0,hi)),base=rect(b,0,0,e,r.w,r.d).map(add);
      tri(base[0],base[1],c,shade);tri(base[0],c,a,shade);tri(base[3],a,c,shade);tri(base[3],c,base[2],shade);
      tri(base[0],a,base[3],roof==='hipped'?shade:tint);tri(base[1],base[2],c,roof==='hipped'?shade:tint);
    }else{
     let ring=poly.map(([x,y])=>[x,y,e]);
     const [cx,cy]=middle(poly);
     if(!small&&(roof==='dome'||roof==='onion')){
       for(const [z,d] of [[.46,.90],[.81,.55]]){
        const b=poly.map(([x,y])=>[cx+(x-cx)*d,cy+(y-cy)*d,e+z*lift]);panel(ring,b,shade);ring=b
       }
     }
     const top=add([cx,cy,hi]),ids=ring.map(add);for(let i=0;i<ids.length;i++)tri(ids[i],ids[(i+1)%ids.length],top,shade)
    }
   }
   const first=parts.length&&q.baseH>0&&q.baseH<.9*H?q.baseH:parts.length&&parts.some(u=>!u.lo&&u.hi>.6*H&&u.area>.08*q.area)?Math.min(.36*H,17):H;
   const shell=[ss(t,lim),...loops.slice(1,small?3:9).map(t=>ss(t,mid?9:21))];
   piece(shell,0,first,first===H?q.roof:'',q.cap,stone,first===H?tile:'bfb7ad');
   const used=[],rise=parts.slice().filter(d=>d.hi>first+.05&&d.area>1).sort((x,y)=>(y.hi>=H-.01)-(x.hi>=H-.01)||Math.sqrt(y.area)*y.hi-Math.sqrt(x.area)*x.hi);
   let tall=first,seq=0;
   for(const part of rise){
     const {t:r,lo,hi,roof,cap,area}=part;
     if(tris.length>limit-50||used.length>=(small?11:mid?25:65))break;
     const mx=verts.length,mn=tris.length;
     const ring=ss(r,Math.min(small?12:mid?21:44,(limit-mn)/5));
     let z=hi+(seq++%50)*.004;
     piece([ring],lo,z,roof,cap,church?'e9ddc8':wall,tile);
     if(tris.length>limit-12){verts.length=mx;tris.length=mn;continue}
     tall=Math.max(hi,tall);used.push(part)
   }
   if(tall<H-.2&&tris.length<limit-80)piece([ss(t,12)],first,H,q.roof,q.cap,stone,tile);
   if(small)return;
   // Tall twin belfries are separate source parts. Recesses and cornices are illustrative.
   if(church)for(const u of used){
     if(u.hi<H*.55||u.hi>H*.95||u.lo>H*.3||u.area<55||u.area>800||tris.length>limit-160)continue;
     const f=axes(u.t),a=f.at,w=f.w,d=f.d;if(w/d>1.85)continue;
     box(0,0,u.hi*.963,w,d,u.hi*.037,cream,ash,a);
     for(let i=0;i<4;i++){
       const at=(x,y,z)=>i===0?a(x,y,z):i===1?a(-y,x,z):i===2?a(-x,-y,z):a(y,-x,z);
       const l=i%2?d:w,k=i%2?w:d;
       for(const j of [-1,1]){
         const x=j*l*.174,y=k*.512,z=u.hi*.735,m=l*.094;
         const ids=[[x-m,z],[x+m,z],[x+m,z+u.hi*.146],[x,z+u.hi*.186],[x-m,z+u.hi*.146]].map(([x,z])=>add(at(x,y,z)));
         for(let h=2;h<5;h++)tri(ids[0],ids[h-1],ids[h],charcoal)
       }
     }
   }
   if(church&&!mid&&tris.length<=limit-385){
     // Detect a paired western front from measured belfries. Use its axis and the
     // local street face, so the illustrative portals are attached to the facade.
     const twin=used.filter(u=>u.hi>.545*H&&u.lo<.26*H&&u.area>60&&u.area<770&&u.hi<H*.98).sort((l,r)=>r.hi-l.hi).slice(0,2);
     if(twin.length===2&&Math.abs(twin[0].hi-twin[1].hi)<3){
       const [a,b]=twin.map(u=>middle(u.t)),D=Math.hypot(b[0]-a[0],b[1]-a[1]);
       if(D>12&&D<46&&Math.hypot(a[0]-p[0],a[1]-p[1])>D){
        const cx=(a[0]+b[0])/2,cy=(a[1]+b[1])/2,X=(b[0]-a[0])/D,Y=(b[1]-a[1])/D,sign=Math.sign(-(cx-p[0])*Y+(cy-p[1])*X)||1;
        const dx=-sign*Y,dy=sign*X,to=([x,y])=>[(x-cx)*X+(y-cy)*Y,(x-cx)*dx+(y-cy)*dy];
        const shape=t.map(to);
        const at=(x,y,z)=>[cx+x*X+y*dx,cy+x*Y+y*dy,z];
        function side(x){
          const candidates=[];
          for(let i=0;i<shape.length;i++){
            const a=shape[i],b=shape[(i+1)%shape.length];
            if(a[0]>x!==b[0]>x)candidates.push(a[1]+(b[1]-a[1])*(x-a[0])/(b[0]-a[0]))
          }
          return Math.max(0,...candidates)+.17
        }
        const T=twin[0].hi,r=Math.min(.249*D,T*.091);
        for(const j of [-1,0,1]){
          const x=D*.504*j,y=side(x),h=T*(j?.169:.202),w=D*(j?.151:.202);
          for(let l=0;l<3;l++){
            const v=w*(1-l*.183),e=h*(1-l*.094);
            const ring=[[-v,0],[v,0],[v,e*.61],[.73*v,e*.79],[0,e],[-.73*v,e*.79],[-v,e*.61]].map(([i,k])=>add(at(x+i,y+l*.088,k+.04)));
            for(let n=2;n<7;n++)tri(ring[0],ring[n-1],ring[n],[ash,cream,slate][l])
          }
          for(const a of [-1,1]){
           const u=x+a*w*.51;box(u,y+.28,h*.064,w*.5,.13,h*.395,'564a47','655348',at)
          }
        }
        const y=side(0),z=T*.417;
        plate(0,y+.011,z,r*1.18,22,at,ash);plate(0,y+.074,z,r*1.1,22,at,pale);
        plate(0,y+.14,z,r,24,at,navy);plate(0,y+.249,z,r*.226,12,at,cream);
        for(let k=0;k<12;k++){
          const t=k*pi/6,c=Math.cos(t),s=Math.sin(t);
          const h=add(at(c*r*.15,y+.19,z+s*r*.15)),i=add(at(c*r-s*.16,y+.19,z+s*r+c*.16)),j=add(at(c*r+s*.16,y+.19,z+s*r-c*.16));
          tri(h,i,j,cream)
        }
        for(let j=-3;j<=3;j++){
          const x=D*.21*j;
          box(x,side(x),T*.238,D*.21,.28,.52,'ac9476',pale,at)
        }
       }
     }
   }
   // Attach openings directly to the sourced exterior instead of a bounding rectangle.
   if(!church||!parts.length){
     const path=shell[0],floors=Math.min(mid?3:10,Math.floor(first/3.1));
     for(let j=0;j<path.length&&tris.length<limit-4;j++){
       const [x,y]=path[j],[u,v]=path[(j+1)%path.length],d=Math.hypot(u-x,v-y);
       const n=Math.min(mid?6:13,Math.floor(d/4));
       if(!n)continue;
       const k=landmarks.inside([(x+u)/2-(v-y)/d*.08,(y+v)/2+(u-x)/d*.08],path)?-.06:.06;
       const at=(a,z)=>add([x+(u-x)*a-(v-y)/d*k,y+(v-y)*a+(u-x)/d*k,z]);
       for(let i=0;i<floors;i++)for(let m=0;m<n&&tris.length<limit-4;m++){
         const l=(m+.22)/n,r=(m+.78)/n,lo=first*(i+.23)/floors,hi=first*(i+.74)/floors;
         const a=at(l,lo),b=at(r,lo),c=at(r,hi),e=at(l,hi);
         tri(a,b,c,iron);tri(c,e,a,iron)
       }
     }
   }
 }
 if(q.type==='clock'||q.type==='bell')tower();
 else if(q.type==='lattice')lattice();
 else if(q.type==='arch')arch();
 else if(q.type==='wheel')wheel();
 else building();
 if(!verts.length||!tris.length||tris.length>3600)throw Error('建筑几何超出单件预算。');
 const mm=[0,1,2].map(i=>{let l=Infinity,h=-Infinity;for(const v of verts){l=Math.min(l,v[i]);h=Math.max(h,v[i])}return [l,h]});
 let extent=Math.max(...mm.map(([a,b])=>b-a));
 if(!Number.isFinite(extent)||extent<.01||extent>5000)throw Error('建筑尺度无效。');
 // Adjacent roof rings share point objects. Normalize each point only once.
 for(const a of new Set(verts)){a[0]=(a[0]-p[0])/extent;a[1]=(a[1]-p[1])/extent;a[2]=(a[2]-mm[2][0])/extent}
 return {v:verts,tris,front:true,h:(mm[2][1]-mm[2][0])/extent,foot:Math.max(A,B)/extent,extent,notice:'地图建筑 · '+q.name+' · '+tris.length+' 个三角面。'}
}
// Building evidence comes from the district, never from a hardcoded geographic template.
