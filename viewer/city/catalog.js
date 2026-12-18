const survey=(()=>{
 const cat=mapEvidence?.landmarkCatalog,extra=[];
 let catalog=cat?.v===1&&Array.isArray(cat.items)&&cat.items.length<=128?cat:null;
 const ids=new Map(),profiles=new WeakMap(),sets=new WeakMap();
 function register(src){
  for(const q of src?.items||[])if(q&&!ids.has(q.gid)&&/^[a-z0-9-]{16,60}$/.test(q.gid)&&typeof q.name==='string'&&q.name.length<=68&&Array.isArray(q.rings)&&q.rings.length&&Array.isArray(q.parts)&&q.parts.length<=84&&/^https:\/\/www\.openstreetmap\.org\/(?:way|relation)\/\d+$/.test(q.source))ids.set(q.gid,q)
 }
 register(catalog);
 function merge(src){
   if(src?.v!==1||!Array.isArray(src.items)||src.items.length>112||!Array.isArray(src.area)||src.area.length!==4||!src.area.every(v=>Number.isFinite(v)&&v>=0&&v<=1)||!/^\d{4}-\d\d-\d\d\.\d{1,2}$/.test(src.edition))throw Error('所选区域的建筑目录不完整。');
   if(extra.some(q=>q.edition===src.edition&&q.area.every((v,i)=>Math.abs(v-src.area[i])<1e-7)))return;
   if(extra.length>=10||JSON.stringify(extra).length+JSON.stringify(src).length>1350000)throw Error('补充目录已达上限。请为其他街区另建地图。');
   register(src);
   extra.push(src);
   if(!catalog)catalog={v:1,mode:'catalog',unit:src.unit,edition:src.edition,items:[],omitted:0};
 }
 function reload(q){for(const src of Array.isArray(q)?q:[])merge(src)}
 function within(b,a){return b[0]+1e-7>=a[0]&&b[1]+1e-7>=a[1]&&b[2]<=a[2]+1e-7&&b[3]<=a[3]+1e-7}
 function coverage(b){return extra.find(q=>within(b,q.area))||cat}
 const nrm=v=>String(v??'').normalize('NFKC').toLowerCase().replace(/[_\s]+/g,' ').trim();
 function lookup(name){
  let matches=[...ids.values()].filter(q=>[q.name,...(q.aliases||[])].some(s=>nrm(s)===nrm(name)));
  return matches.length===1?matches[0]:null
 }
 function unpack(ar){
  if(!Array.isArray(ar)||ar.length<6||ar.length>10000||ar.length%2)throw Error('建筑外环无效。');
  const ring=[];for(let i=0;i<ar.length;i+=2){
    const x=ar[i]/100,y=ar[i+1]/100;
    if(!Number.isFinite(x+y)||Math.abs(x)>D.size[0]/2+.2||Math.abs(y)>D.size[1]/2+.2)throw Error('建筑范围不在本图内。');
    ring.push([x,y])
  }
  return ring
 }
 function inLoops(p,loops){return landmarks.inside(p,loops[0])&&!loops.slice(1).some(t=>landmarks.inside(p,t))}
 function profile(q){
  if(profiles.has(q))return profiles.get(q);
  const loops=q.rings.map(unpack),t=loops[0],b=landmarks.rect(t),[o]=landmarks.center(t);
  let p=o;
  // A point in a courtyard cannot anchor a ground model. Pick an interior point nearest the centre.
  if(!inLoops(p,loops)){
    let best=Infinity;
    for(const v of t.slice(0,600))for(let i=1;i<8;i++){
      const x=o[0]+i*(v[0]-o[0])/8,y=o[1]+i*(v[1]-o[1])/8,d=Math.hypot(x-o[0],y-o[1]);
      if(d<best&&inLoops([x,y],loops)){best=d;p=[x,y]}
    }
  }
  const [w,h]=D.size,k={q,loops,t,b,o,p,u:p[0]/w+.5,v:p[1]/h+.5,span:Math.hypot(b.w,b.h)};
  profiles.set(q,k);return k
 }
 function candidates(b){
  if(!b)return [];
  const out=[];
  for(const q of ids.values())try{
   const v=profile(q);
   if(v.u>=b[0]&&v.u<=b[2]&&v.v>=b[1]&&v.v<=b[3])out.push(q)
  }catch{}
  return out
 }
 function outline(s){
   const q=lookup(s);
   if(!q||q.rings.length!==1||q.rings[0].length>192||['wheel','arch','lattice'].includes(q.type))return;
   const fr=mapEvidence.frame;if(fr.crs!=='EPSG:3857')return;
   const [x,y,v,w]=fr.box;
   const ring='xy:'+profile(q).t.map(([u,t])=>((x+v)/2+u*(v-x)/D.size[0]).toFixed(4)+','+((y+w)/2-t*(w-y)/D.size[1]).toFixed(4)).join(';');
   if(ring.length<4090)return {source:q.source,ring,tolerance:Math.min(.33,catalog.unit*.7072)}
 }
 function blocks(a,k){
   const ref=a.scene.bodies(),old=sets.get(k);
   if(old&&old.ref===ref&&old.first===ref[0]&&old.end===ref.at(-1))return old.list;
   const [x,y]=k.o,list=[],small=['clock','bell'].includes(k.q.type);
   for(const h of ref){
     if(!h?.shell||Math.abs(h.shell.cx-x)>k.span+h.w||Math.abs(h.shell.cy-y)>k.span+h.d)continue;
     const path=h.shell.loops[0];if(!path?.length)continue;
     // Sample wall mid-points and the interior. A nearby street or neighbouring
     // house must not disappear just because the bounding rectangles touch.
     const hit=p=>inLoops(p,k.loops);
     let total=0,inside=0;
     for(let i=0;i<path.length;i+=Math.max(1,Math.floor(path.length/36))){
      const u=path[i],v=path[(i+1)%path.length],m=[(u[0]+v[0])/2,(u[1]+v[1])/2];
      inside+=+hit(u)+2*hit(m);total+=3
     }
     if(!inside&&!hit([h.shell.cx,h.shell.cy]))continue;
     let count=0,n=0;
     for(let j=0;j<6;j++)for(let i=0;i<6;i++){
       const p=[h.shell.cx+((i+.5)/6-.5)*h.w,h.shell.cy+((j+.5)/6-.5)*h.d];
       if(landmarks.hit(p,h)){count+=+hit(p);n++}
     }
     if(n?(count/n>=(small?.75:.64)&&inside/total>.21):(inside/total>.77))list.push(h)
   }
   sets.set(k,{ref,first:ref[0],end:ref.at(-1),list});return list
 }
 function masked(a,b){
   const q=ids.get(b.gid);if(!q||q.source!==b.source)return [];
   const k=profile(q);
   if(Math.abs(k.u-b.u)+Math.abs(k.v-b.v)>1e-6)return [];
   return blocks(a,k)
 }
 function recipe(raw){
  const q=ids.get(raw?.gid);
  if(!q)throw Error('本图缺少对应地标的原始轮廓。');
  return {kind:'survey',name:q.name,gid:q.gid,site:'land',size:clamp(+raw.size||1,.1,5000),tier:raw.tier===1?1:raw.tier===2?2:0}
 }
 function mesh(raw){
   const rec=recipe(raw),q=ids.get(rec.gid),pr=profile(q);
   return makeSiteMesh(pr,rec.tier,unpack)
 }
 return {get catalog(){return catalog},size:()=>ids.size,extra,merge,reload,coverage,profile,candidates,outline,recipe,mesh,lookup,blocks,masked,get:k=>ids.get(k)}
})();
