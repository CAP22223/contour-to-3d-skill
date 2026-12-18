const landmarks=(()=>{
 const fail=s=>{throw Error(s)},cache=new WeakMap(),hidden=new Set();
 const deg=Math.PI/180,round=v=>+v.toFixed(4),norm=s=>String(s??'').trim().normalize('NFKC').toLowerCase().replace(/[_\s]+/g,' ');
 const cross=(p,q,t)=>(q[0]-p[0])*(t[1]-p[1])-(q[1]-p[1])*(t[0]-p[0]);
 function each(t,fn){for(let j=0,i=t.length-1;j<t.length;i=j++)if(fn(t[i],t[j]))return true;return false}
 function inside(p,t){
  let r=false;
  each(t,(a,b)=>{if(a[1]>p[1]!==b[1]>p[1]&&p[0]<a[0]+(b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1]))r=!r});
  return r
 }
 const crosses=(a,b,c,d)=>cross(a,b,c)*cross(a,b,d)<-1e-10&&cross(c,d,a)*cross(c,d,b)<-1e-10;
 function hit(p,h){const l=h.shell.loops;return inside(p,l[0])&&!l.slice(1).some(t=>inside(p,t))}
 function hull(t){
  const pts=t.slice().sort((a,b)=>a[0]-b[0]||a[1]-b[1]);
  function half(array){const q=[];for(const v of array){while(q.length>1&&cross(q.at(-2),q.at(-1),v)<=1e-8)q.pop();q.push(v)}q.pop();return q}
  return half(pts).concat(half(pts.reverse()))
 }
 function center(t){
  let X=0,Y=0,m=0;
  each(t,(p,q)=>{const v=p[0]*q[1]-q[0]*p[1];X+=v*(p[0]+q[0]);Y+=v*(p[1]+q[1]);m+=v});
  if(Math.abs(m)<.08)fail('轮廓面积过小。');return [[X/(3*m),Y/(3*m)],Math.abs(m)*.5]
 }
 function bounds(t,angle){
  let x0=Infinity,y0=Infinity,x1=-Infinity,y1=-Infinity;const c=Math.cos(angle),s=Math.sin(angle);
  for(const [x,y]of t){const u=x*c+y*s,v=y*c-x*s;x0=Math.min(x0,u);y0=Math.min(y0,v);x1=Math.max(x1,u);y1=Math.max(y1,v)}
  return {w:x1-x0,h:y1-y0,angle,area:(x1-x0)*(y1-y0)}
 }
 function rect(t){
  let best=null;const corners=hull(t);
  if(corners.length<3||corners.length>512)fail('边界无法确定主轴。');
  each(corners,(p,q)=>{
   let angle=Math.atan2(q[1]-p[1],q[0]-p[0])/deg;
   angle=(angle+225)%90-45;
   const b=bounds(corners,angle*deg);
   if(!best||b.area<best.area-1e-6)best=b
  });
  return best
 }
 function key(h){
  if(cache.has(h))return cache.get(h);
  let k=0x811c9dc5;
  for(const t of h.shell.loops)for(const p of t){
   k=Math.imul(k^Math.round(p[0]*100),16777619);k=Math.imul(k^Math.round(p[1]*100),16777619)
  }
  const q=(k>>>0).toString(36)+'-'+h.shell.loops[0].length;
  cache.set(h,q);return q
 }
 function nearby(a,x,y,r=0){
  return a.scene.bodies().filter(h=>h.shell&&Math.abs(h.shell.cx-x)<=h.w/2+r&&Math.abs(h.shell.cy-y)<=h.d/2+r)
 }
 function prepare(a){
  hidden.clear();
  for(const q of a.assets.snapshot().items){
   const b=q.bindSite;
   if(!b?.key||q.hidden||q.env!=='fixed'||Math.abs(((b.origin?.[0]??b.u)-q.u)*D.size[0])>.12||Math.abs(((b.origin?.[1]??b.v)-q.v)*D.size[1])>.12)continue;
   if(b.method==='survey'){for(const h of survey.masked(a,b))hidden.add(h);continue}
const p=[(b.u-.5)*D.size[0],(b.v-.5)*D.size[1]];
   if(b.method==='supports'){
     for(const [,set]of groups(a)){
       const pads=set.filter(t=>b.parts.includes(key(t)));
       if(pads.length!==4||pads.map(key).sort().join(',')!==b.parts.join(','))continue;
       if(inside(p,hull(pads.flatMap(h=>h.shell.loops[0]))))for(const h of pads)hidden.add(h)
     }
     continue
   }
   for(const h of nearby(a,...p))if(key(h)===b.key&&hit(p,h)){
     hidden.add(h);
     if(b.method==='outline'&&b.parts?.length)for(const t of nearby(a,...p,Math.max(h.w,h.d)*2))if(b.parts.includes(key(t)))hidden.add(t)
   }
  }
 }
 function clean(q){
  if(!q||typeof q!=='object'||typeof q.key!=='string'||!/^([0-9a-z]+-\d+)?$/.test(q.key)||!Number.isFinite(q.u)||!Number.isFinite(q.v)||typeof q.source!=='string'||q.source.length>400||typeof q.name!=='string'||q.name.length>80)return;
  const origin=Array.isArray(q.origin)&&q.origin.length===2&&q.origin.every(i=>Number.isFinite(i)&&i>=0&&i<=1)?q.origin:[q.u,q.v];
  const parts=Array.isArray(q.parts)&&q.parts.length<=8?q.parts.filter(k=>typeof k==='string'&&/^[a-z0-9]+-\d+$/.test(k)):[];
  if(q.method==='survey'){
    const entry=survey.get(q.gid);if(!entry||entry.source!==q.source)return;
    const at=survey.profile(entry);
    if(Math.abs(at.u-q.u)+Math.abs(at.v-q.v)>1e-6)return;
    return {key:'s'+q.gid.replaceAll('-','')+'-1',method:'survey',source:q.source,gid:q.gid,name:entry.name,u:at.u,v:at.v,origin:[at.u,at.v],parts:[]}
  }
const boundary=typeof q.boundary==='string'&&q.boundary.length<=4096?q.boundary:undefined;
  return {key:q.key,u:q.u,v:q.v,origin,parts,boundary,name:q.name,source:q.source,method:q.method==='outline'?'outline':q.method==='supports'?'supports':'poi'}
 }
 function supplied(frame,source,s){
  if(!/^https:\/\/[^|\s]+$/i.test(source)||source.length>400||!s||s.length>4096||!(/^(xy|ll):/.test(s)))fail('请同时给出轮廓来源 HTTPS 直链和 xy: 或 ll: 闭合边界。');
  const [x0,y0,x1,y1]=frame.box,lon=s.startsWith('ll:'),R=6378137;
  const ring=s.slice(3).split(';').map(raw=>{
   const row=raw.split(',');
   if(row.length!==2||row.some(i=>!i.trim()||!Number.isFinite(+i)))fail('轮廓坐标无效。');
   let [x,y]=row.map(Number);
   if(lon){
    if(Math.abs(x)>180||Math.abs(y)>85.051129||!['EPSG:3857','EPSG:4326'].includes(frame.crs))fail('经纬度需使用已配准的 Web Mercator 或经纬度地图。');
    if(frame.crs==='EPSG:3857'){x=R*x*deg;y=R*Math.log(Math.tan(Math.PI/4+y*deg/2))}
   }
   const u=(x-x0)/(x1-x0),v=(y1-y)/(y1-y0);
   if(!(u>0&&u<1&&v>0&&v<1))fail('轮廓超出地图，请核对坐标系或扩大范围。');
   return [(u-.5)*D.size[0],(v-.5)*D.size[1]]
  });
  if(ring.length>3&&Math.hypot(ring[0][0]-ring.at(-1)[0],ring[0][1]-ring.at(-1)[1])<.002)ring.pop();
  if(ring.length<3||ring.length>96)fail('请提供 3–96 个外轮廓顶点。');
  if(each(ring,(a,b)=>each(ring,(c,d)=>crosses(a,b,c,d)))||new Set(ring.map(x=>x.join(','))).size!==ring.length)fail('轮廓存在重复或自相交。');
  return ring
 }
 // A precise outline can cover isolated strips of a simplified basemap.
 // Only count dimensionally small strips, never a whole neighbouring footprint.
 function coverage(subject,ring){
  const a=ring[0];let n=0;
  for(let j=2;j<ring.length;j++){
    const b=ring[j-1],c=ring[j],sign=Math.sign(cross(a,b,c));
    if(!sign)continue;
    let path=subject;
    each([a,b,c],(l,r)=>{
      const next=[];
      each(path,(u,v)=>{
       const i=sign*cross(l,r,u),k=sign*cross(l,r,v);
       if((i<0)!==(k<0)){
         const t=i/(i-k);next.push([u[0]+(v[0]-u[0])*t,u[1]+(v[1]-u[1])*t])
       }
       if(k>=0)next.push(v)
      });
      path=next
    });
    let area=0;
    each(path,(p,q)=>{area+=cross(a,p,q)});
    n+=sign*Math.abs(area)/2
  }
  return Math.abs(n)
 }
 // Tolerance applies only to the identity-matched published tile, never to a supplied survey.
 function nearRim(p,r,tol){
  return inside(p,r)||each(r,(v,w)=>{
   const dx=w[0]-v[0],dy=w[1]-v[1],k=clamp(((p[0]-v[0])*dx+(p[1]-v[1])*dy)/(dx*dx+dy*dy||1),0,1);
   return Math.hypot(p[0]-v[0]-k*dx,p[1]-v[1]-k*dy)<=tol
  })
 }
 function innerStrips(a,t,h,x,y,area,b,tol=0){
   const checks=[];
   if(!h)return checks;
   for(const k of nearby(a,x,y,Math.max(b.w,b.h))){
     if(k===h||k.shell.loops.length!==1||k.z>h.z+.1)continue;
     const q=k.shell.loops[0];if(q.length>144)continue;
     let sum=0;each(q,(p,r)=>{sum+=p[0]*r[1]-r[0]*p[1]});sum=Math.abs(sum/2);
     if(sum<.25||sum>.2*area||!q.some(p=>inside(p,t)))continue;
     const f=rect(q);
     if(Math.min(f.w,f.h)>.3*Math.min(b.w,b.h)||Math.max(f.w,f.h)>1.2*Math.max(b.w,b.h))continue;
     const cover=coverage(q,t);
     if(cover>.975*sum||tol>0&&cover>.82*sum&&q.every(p=>nearRim(p,t,tol)))checks.push(k)
   }
   return checks.length<=8?checks:[]
 }
 const groupIndex=new WeakMap();
 function groups(a){
   const ref=a.scene.sharedOrigins(),out=[];
   if(!Array.isArray(ref)||!ref.length||ref.length>15000)return out;
   const bodiesNow=a.scene.bodies(),prior=groupIndex.get(ref);
   if(prior&&prior.bodies===bodiesNow&&prior.first===bodiesNow[0]&&prior.length===bodiesNow.length)return prior.out;
   const index=new Map(bodiesNow.map(h=>[h.fid,h]));
   for(const g of ref){
     if(!Array.isArray(g)||!/^\d{1,22}$/.test(g[0])||!Array.isArray(g[1])||g[1].length<4||g[1].length>128||new Set(g[1]).size!==g[1].length)continue;
     const bodies=g[1].map(i=>index.get(i));
     if(bodies.every(h=>h?.shell?.loops.length===1))out.push([g[0],bodies])
   }
   groupIndex.set(ref,{bodies:bodiesNow,first:bodiesNow[0],length:bodiesNow.length,out});
   return out
 }
 function piers(a,seed,name,row,rows){
   const out=[],[W,H]=D.size;
   if(!seed||!Number.isFinite(row?.[6])||row[6]<0||row[6]>12)fail('没有独立轮廓，缺少可确认的中心定位依据。');
   for(const [source,set]of groups(a)){
     const pads=set.filter(h=>Math.hypot(h.shell.cx-seed[0],h.shell.cy-seed[1])<=112);
     if(pads.length!==4||pads.some(h=>h.shell.loops[0].length>256))continue;
     const shapes=pads.map(h=>h.shell.loops[0]),centerAreas=shapes.map(center);
     if(shapes.some(t=>{const b=rect(t);return Math.min(b.w,b.h)<Math.max(2.5,.32*Math.max(b.w,b.h))}))continue;
     const areas=centerAreas.map(q=>q[1]),pts=centerAreas.map(q=>q[0]),heights=pads.map(h=>h.z);
     if(Math.min(...areas)<.72*Math.max(...areas)||Math.max(...heights)-Math.min(...heights)>.5)continue;
     const ring=hull(pts);
     if(ring.length!==4)continue;
     const box=rect(ring),area=center(ring)[1];
     if(area/box.area<.935||Math.min(box.w,box.h)<5)continue;
     const x=pts.reduce((n,p)=>n+p[0],0)/4,y=pts.reduce((n,p)=>n+p[1],0)/4;
     // Both the geocoder and the named POI must be near the open middle.
     const d=Math.hypot(seed[0]-x,seed[1]-y);
     if(d>Math.min(5,.09*Math.min(box.w,box.h)))continue;
     const t=hull(shapes.flat()),b=rect(t),ids=pads.map(key).sort();
     if(b.area>28000||t.some(q=>Math.abs(q[0])>=W/2-.05||Math.abs(q[1])>=H/2-.05))continue;
     // The primary named POI is independently tied to the locator. A gate or
     // secondary POI never shifts the center and never identifies a replacement.
     if(rows.filter(r=>r[6]>=0).length!==1||rows.some(r=>{
       const pt=[(r[3]-.5)*W,(r[4]-.5)*H];
       if(!inside(pt,t))return true;
       if(r===row||Math.hypot(pt[0]-seed[0],pt[1]-seed[1])<=2)return false;
       const shared=r.slice(0,3).filter((v,j)=>v&&norm(v)===norm(row[j]));
       if(new Set(shared.map(norm)).size<2)return true;
       return nearby(a,...pt).some(h=>!pads.includes(h)&&hit(pt,h)&&
          center(h.shell.loops[0])[1]>=Math.min(...areas)*.12)
     }))continue;
     const u=.5+x/W,v=.5+y/H;
     const test=a.travel.locate({...mobility.initial(0),grade:40},u*(a.nx-1),v*(a.ny-1),true);
     if(test.why)continue;
     const bind={name,u,v,source:row[5],key:ids[0],parts:ids,method:'supports'};
     const [x0,y0,x1,y1]=a.mask.frame.box,cs=Math.cos(b.angle),sn=Math.sin(b.angle);
     const centers=pts.map(([i,j])=>[round((i-x)*cs+(j-y)*sn),round((j-y)*cs-(i-x)*sn)]);
     const report={...bind,feature:source,relatedPOIs:rows.length,crs:a.mask.frame.crs,xy:[round(x0+u*(x1-x0)),round(y1-v*(y1-y0))],axis:round(b.angle/deg),span:[round(b.w),round(b.h)],supportCenters:centers,offsetM:round(d),locatorDeltaM:row[6],estimated:true};
     out.push({x,y,t,b,bind,report,strips:pads,pads})
   }
   if(out.length!==1)fail('同名点没有落在单栋建筑内，也没有找到唯一的同源四支墩。请补充单体轮廓。');
   return out[0]
 }
 function fourFeet(mesh,m,plan,cs,sn,baseOrigin,neighbors){
  // Test individual feet rather than the convex hull bridging the open arch.
  const {x,y,pads}=plan,member=new Map(),sets=pads.map(()=>[]);
  let minZ=Infinity;for(const p of mesh.v)minZ=Math.min(minZ,p[2]);
  for(let k=0;k<mesh.v.length;k++){
    let [u,v,h]=mesh.v[k];if(h>minZ+.0025)continue;
    if(!mesh.front)v=-v;
    const pt=[x+m*(u*cs-v*sn-baseOrigin[0]),y+m*(v*cs+u*sn-baseOrigin[1])];
    const i=pads.findIndex(h=>hit(pt,h));if(i<0)return false;
    sets[i].push(pt);member.set(k,i)
  }
  for(const [i,j,k] of mesh.tris){
    const ids=[i,j,k].filter(q=>member.has(q)).map(q=>member.get(q));
    if(ids.some(q=>q!==ids[0]))return false
  }
  for(let i=0;i<4;i++){
    const q=hull(sets[i]);if(q.length<3||q.length>256)return false;
    const [mid,area]=center(q),[goal,ref]=center(pads[i].shell.loops[0]);
    if(area<ref*.12||Math.hypot(mid[0]-goal[0],mid[1]-goal[1])>Math.sqrt(ref)*.25)return false;
    if(each(q,(p,r)=>each(pads[i].shell.loops[0],(a,b)=>crosses(a,b,p,r))))return false;
    if(neighbors.some(g=>q.some(p=>hit(p,g))||g.shell.loops.some(r=>r.some(p=>inside(p,q))||each(r,(p,u)=>each(q,(v,w)=>crosses(p,u,v,w))))))return false
  }
  return true
 }
 function locate(a,query,source,outline){
  const frame=a.mask?.frame,[W,H]=D.size;
  if(!frame?.box||!/^EPSG:/.test(frame.crs)||!frame.box.every(Number.isFinite))fail('缺少地理配准。虚构图和未配准图只能按设计坐标放置。');
  const name=String(query||'').replace(/^@/,'').trim(),n=norm(name);
  if(!n||name.length>80)fail('请提供具体地标名及所在地区。');
  const rows=(a.mask?.sites||[]).filter(t=>Array.isArray(t)&&t.slice(0,3).some(q=>q&&norm(q)===n));
  const labels=D.labels.filter(t=>[t.name,t.local].some(q=>q&&norm(q)===n));
  const count=rows.map(r=>r[8+r.slice(0,3).findIndex(k=>norm(k)===n)]??(r[7]?Infinity:1));
  if(labels.length>1||rows.length>8||count.some(n=>n>rows.length))fail('同名地标不唯一，请缩小范围并指定单栋建筑。');
  rows.sort((a,b)=>+(b[6]>=0)-+(a[6]>=0));
  const autoShape=!source&&!outline?survey.outline(name):null;
  if(!source&&!outline){
    const names=[n,...(rows[0]?.slice(0,3)||[]).map(norm)].filter(q=>q);
    const prev=a.assets.snapshot().items.map(q=>q.bindSite).filter(q=>q?.method==='outline'&&q.boundary&&names.includes(norm(q.name)));
    if(new Set(prev.map(q=>q.boundary)).size>1)fail('同名地标有不同的轮廓版本，请重新指定建筑来源。');
    if(prev.length){source=prev[0].source;outline=prev[0].boundary}
    else if(autoShape){source=autoShape.source;outline=autoShape.ring}
  }
  const row=rows[0],label=labels[0],precise=!!(source||outline);
  if(!precise&&(!row||!/^poi\/[a-zA-Z0-9_-]{1,48}$/.test(row[5])||row[6]>32))fail('没有唯一的同名地图兴趣点，或定位来源偏差过大。请提供该建筑的有来源轮廓。');
  const seed=row?[row[3],row[4]]:label?[label.x,label.y]:null;
  if(seed&&(!seed.every(t=>Number.isFinite(t)&&t>=0&&t<=1)))fail('地图定位点无效。');
  const s=seed&&[(seed[0]-.5)*W,(seed[1]-.5)*H];
  let t=precise?supplied(frame,source,outline):null,p=s;
  if(precise){
   p=center(t)[0];
   if(s&&!inside(s,t))fail('提供的轮廓未包含地图中的同名点，请核对来源和坐标系。')
  }
  const matched=nearby(a,...p).filter(h=>hit(p,h));
  if(matched.length>1)fail('多处建筑在此重叠，需进一步核对。');
  const h=matched[0];
  if(!precise&&!h)return piers(a,p,name,row,rows);
  if(rows.length>1&&!rows.every(z=>{
    const v=[(z[3]-.5)*W,(z[4]-.5)*H];
    return Math.hypot(v[0]-s[0],v[1]-s[1])<=2&&(h?hit(v,h):inside(v,t))
  }))fail('同名点分属不同位置，不能归入同一栋建筑。');
  if(h&&h.shell.loops.length>1)fail('包含庭院或附楼，请提供独立单体和对应分层。');
  if(!t)t=h.shell.loops[0];
  if(t.length>1024||t.some(q=>Math.abs(q[0])>=W/2-.05||Math.abs(q[1])>=H/2-.05))fail('建筑可能被地图边缘截断，请扩大范围。');
  const [[x,y],area]=center(t),b=rect(t),small=Math.min(b.w,b.h),large=Math.max(b.w,b.h);
  if(!inside([x,y],t)||small<1.2||large>500||large/small>9||area/b.area<.60||(!precise&&(large>130||area>5500||Math.hypot(x-s[0],y-s[1])>.37*small)))fail('点位偏离主体或建筑轮廓复杂，无法推定独立基座。请核实分栋轮廓。');
  if(h){
   const ratio=center(h.shell.loops[0])[1]/area;
   if(!hit([x,y],h)||ratio<.52||ratio>1.55)fail('来源轮廓与现有建筑边界不一致。不能直接覆盖。')
  }
  const u=x/W+.5,v=y/H+.5;
  const pt=[u*(a.nx-1),v*(a.ny-1)],test=a.travel.locate({...mobility.initial(0),grade:40},...pt,true);
  if(test.why)fail(test.why+'，已保留原位置。');
  const tol=autoShape&&autoShape.source===source&&autoShape.ring===outline?autoShape.tolerance:0;
  const strips=precise?innerStrips(a,t,h,x,y,area,b,tol):[];
  const bind={u,v,name,parts:strips.map(key),method:precise?'outline':'poi',source:precise?source:row[5],key:h?key(h):''};
  const [x0,y0,x1,y1]=frame.box;
  const report={...bind,crs:frame.crs,xy:[round(x0+u*(x1-x0)),round(y1-v*(y1-y0))],axis:round(b.angle/deg),span:[round(b.w),round(b.h)],areaM2:round(area),offsetM:s?round(Math.hypot(s[0]-x,s[1]-y)):null,locatorDeltaM:row&&row[6]>=0?row[6]:null,estimated:true};
  if(precise)bind.boundary=outline;
  if(tol){report.mapResolutionM=round(survey.catalog.unit);report.toleranceM=round(tol);report.edition=survey.catalog.edition}
  return {x,y,t,h,b,bind,report,strips,tol}
 }
 function footprint(mesh){
  if(!mesh?.v?.length)fail('模型没有可识别的底边。');
  const z=mesh.v.reduce((n,p)=>Math.min(n,p[2]),Infinity);
  const t=hull(mesh.v.filter(p=>p[2]<=z+.0025).map(([x,y])=>[x,mesh.front?y:-y]));
  if(t.length<3||t.length>512)fail('模型底面不稳定，请检查朝上轴与接地面。');
  const x=t.reduce((s,p)=>s+p[0],0)/t.length,y=t.reduce((s,p)=>s+p[1],0)/t.length;
  const at=[x,y],v=t.map(p=>[p[0]*100,p[1]*100]),b=rect(v);
  return {t,at,b}
 }
 function place(a,loc,mesh,obj,opt='auto',except=null){
  const {t,h,b,bind,report,x,y}=loc;
  if(obj.env!=='fixed')fail('请将导入的建筑设为地面静态模型。');
  const {t:base,at,b:axes}=footprint(mesh),[W,H]=D.size;
  const match=(axes.w>axes.h)!==(b.w>b.h)&&Math.max(axes.w,axes.h)>Math.min(axes.w,axes.h)*1.08;
  const choices={auto:0,quarter:90,reverse:180,left:-90};
  let degree=(b.angle-axes.angle)/deg+(match?90:0);
  const bits=opt.split(','),mode=bits[0],fit=bits[1]==='fit';
  if((bits.length>1&&!fit)||bits.length>2)fail('选项无效。');
  if(mode==='keep')degree=obj.angle;
  else if(/^angle=-?\d{1,3}(\.\d+)?$/.test(mode)&&Math.abs(+mode.slice(6))<=180)degree=+mode.slice(6);
  else if(Object.hasOwn(choices,mode))degree+=choices[mode];else fail('选用 auto、keep、quarter、left、reverse 或 angle=角度，允许等比缩小时追加 ,fit。');
  degree=round(((degree+540)%360)-180);
  const c=Math.cos(degree*deg),s=Math.sin(degree*deg),spin=([u,v])=>[u*c-v*s,u*s+v*c],origin=spin(at);
  const offsets=base.map(p=>spin([p[0]-at[0],p[1]-at[1]]));
  const near=nearby(a,x,y,Math.max(b.w,b.h)).filter(v=>v!==h&&!loc.strips.includes(v));
  const pointInWater=(u,v)=>a.travel.locate({...mobility.initial(0),grade:45},(u/W+.5)*(a.nx-1),(v/H+.5)*(a.ny-1),true).why;
  const checked=near.filter(k=>k.shell.loops.length>0);
  let dx=0,dy=0;
  function accept(m){
    if(loc.pads)return fourFeet(mesh,m,loc,c,s,origin,checked);
    const rim=offsets.map(([u,v])=>[x+dx+u*m,y+dy+v*m]);
    if(!rim.every(p=>inside(p,t))||each(rim,(p,q)=>each(t,(u,v)=>crosses(p,q,u,v)))){
      if(!(loc.tol>0)||!rim.every(p=>nearRim(p,t,loc.tol))||coverage(rim,t)<.995*center(rim)[1])return false
    }
    for(const k of checked){
      if(rim.some(p=>hit(p,k))||k.shell.loops.some(l=>l.some(p=>inside(p,rim))||each(l,(p,q)=>each(rim,(u,v)=>crosses(p,q,u,v)))))return false
    }
    return true
  }
  let m=obj.m;
  if(loc.tol>0&&!accept(m)){
    // Resolve only sub-pixel ambiguity. Every candidate must still clear every neighbouring solid.
    let found=false;
    for(const f of [.16,.30,.5,.75]){for(let d=0;d<16;d++){
      dx=loc.tol*f*Math.cos(d*Math.PI/8);dy=loc.tol*f*Math.sin(d*Math.PI/8);
      if(accept(m)){found=true;break}
    }if(found)break}
    if(!found)dx=dy=0
  }
  if(!accept(m)){
   if(loc.pads)fail('模型的独立支脚与四个支墩未逐一吻合。请核对实际单位、支脚间距和朝向。未改变尺寸。');
   let lo=0,hi=m;
   for(let j=0;j<16;j++){const mid=(lo+hi)*.5;if(accept(mid))lo=mid;else hi=mid}
   const amount=Math.floor(lo*99)/100;
   if(!fit||amount<.1||amount<m*.5)fail('基座超出独立轮廓或与邻楼相交。当前最长边 '+m+' m，当前方向最多约 '+amount+' m。未修改原模型。');
   m=amount
  }
  if(offsets.some(([u,v])=>pointInWater(x+dx+u*m,y+dy+v*m)))fail('底边接触水面或陡坡，未放置。');
  const u=(x+dx-origin[0]*m)/W+.5,v=(y+dy-origin[1]*m)/H+.5;
  if(loc.tol)report.shiftM=[round(dx),round(dy)];
  if(Math.min(u,v,1-u,1-v)<=0||pointInWater((u-.5)*W,(v-.5)*H))fail('模型原点不在有效地面上。');
  const others=a.assets.snapshot().items;
  if(others.some(q=>q!==except&&!q.hidden&&q.env==='fixed'&&((bind.key&&q.bindSite?.key===bind.key&&Math.hypot((q.u-bind.u)*W,(q.v-bind.v)*H)<.5)||inside([(q.u-.5)*W,(q.v-.5)*H],t))))fail('该轮廓已有固定模型。请指定已有模型编号。');
  return {u,v,angle:degree,m,bindSite:{...bind,origin:[u,v]},detail:{...report,origin:[u,v],angle:degree,size:m,scaled:m!==obj.m}}
 }
 return {locate,place,clean,prepare,rect,center,inside,hit,key,skips:h=>hidden.has(h)}
})();
