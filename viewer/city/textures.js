function mapCredit(k){
 const show=annotations.scene?.flags||{},key=[k,show.roads,show.houses,show.transport].join('/');
 if(creditKey===key)return;creditKey=key;
 const src=D.source||[],ref=choices.find(t=>t.n===k)?.info;
 const label=v=>String(typeof v==='string'?v:v?.label||v?.title||'').trim();
 const short=v=>{
  const t=label(v),u=String(v?.url||v?.source||'');
  if(!t)return '';
  if(/opentopomap/i.test(t+u))return 'OpenTopoMap';
  if(/(?:^|\W)IGN(?:\W|$)/i.test(t)||/data\.geopf\.fr\//.test(u)){
    return 'IGN · '+(/BD\s*TOPO/i.test(t+u)?'BD TOPO':/RGE[\s.]?ALTI|ELEVATIONGRID/i.test(t+u)?'RGE ALTI':/ortho|正射/i.test(t+u)?'BD ORTHO':/plan\s*ign/i.test(t+u)?'Plan IGN':t)
  }
  if(/Copernicus DEM/i.test(t))return 'Copernicus DEM';
  if(/Copernicus Sentinel/i.test(t))return 'Copernicus Sentinel';
  if(/OpenStreetMap|OpenMapTiles/.test(t))return t;
  return t.length>80?t.slice(0,78)+'…':t
 };
 const base=ref&&k!==paperIndex?ref:k===0?src[0]:src.find(v=>/RGE[ .]?ALTI|\bDEM\b|高程|elevation/i.test(label(v)))||src[0];
 let line=short(base);
 if(groundOrigin&&(show.roads||show.houses)){
  let overlay=short(groundOrigin);
  if(overlay.startsWith('IGN · ')&&line.startsWith('IGN · '))overlay=overlay.slice(6);
  if(overlay&&!line.includes(overlay))line+=(line?'  /  ':'')+overlay
 }
 txt('attribution',line);$('attribution').title=[label(base),show.roads||show.houses?label(groundOrigin):''].filter(Boolean).join(' · ')
}

async function referenceTextures(){
 if(D.sandbox?.material)choices.push({title:'沙盘设色',n:4,info:{note:'按设计地势与平面图着色，原图平铺可查看底图。'}});
 const refs=mapEvidence?.references||[],base=mapEvidence?.base_pixels;
 if(mapEvidence?.scene){
   const c=document.createElement('canvas'),f=Math.min(1,1250/Math.max(...D.size.map((v,i)=>base?.[i]||1024)));
   c.width=Math.round((base?.[0]||1024)*f);c.height=Math.round((base?.[1]||1024)*f);
   const g=c.getContext('2d');g.fillStyle='#eef1f1';g.fillRect(0,0,c.width,c.height);
   for(const layer of mapEvidence.layers||[]){
     const i=new Image();i.src='data:image/png;base64,'+layer.png;
     try{await i.decode();const cc=document.createElement('canvas');cc.width=c.width;cc.height=c.height;
     const ct=cc.getContext('2d');ct.drawImage(i,0,0,c.width,c.height);const p=ct.getImageData(0,0,c.width,c.height);
     for(let n=0;n<p.data.length;n+=4){p.data[n+3]=p.data[n];p.data[n]=168;p.data[n+1]=207;p.data[n+2]=225}
     ct.putImageData(p,0,0);g.drawImage(cc,0,0);
     if(layer.kind==='sea'||(layer.kind==null&&layer.z===0&&D.water.some(w=>w.kind==='sea'))){
      if(!waterClip){waterClip=document.createElement('canvas');waterClip.width=c.width;waterClip.height=c.height}
      const clip=waterClip.getContext('2d');ct.globalCompositeOperation='source-in';ct.fillStyle='#000';ct.fillRect(0,0,cc.width,cc.height);clip.drawImage(cc,0,0)
     }}catch{}
   }
   paperIndex=imageList.length;
   choices.push({title:'街区浅底',n:paperIndex,info:{note:'用于查看建筑与道路。以同一地形和水域为底，位置与比例尺不变。'}});
   imageList.push(c)
 }
 for(const src of mapEvidence?.texture_refs||[]){
  const info=refs.find(r=>r.id===src.id);
  if(!info?.embed||info.status!=='REVIEWED'||!base||!info.affine)continue;
  try{
   const blob=new Blob([bytes(src.image)]),url=URL.createObjectURL(blob),img=new Image();
   try{img.src=url;await img.decode()}finally{URL.revokeObjectURL(url)}
   let out=img;
   if(!info.affine.every((v,j)=>Math.abs(v-[ (base[0]-1)/(img.width-1),0,0,(base[1]-1)/(img.height-1),0,0][j])<1e-5)){
     out=document.createElement('canvas');const f=Math.min(1,2304/Math.max(...base));
     out.width=Math.round(base[0]*f);out.height=Math.round(base[1]*f);
     const g=out.getContext('2d');g.drawImage(imageList[0],0,0,out.width,out.height);
     g.scale(out.width/base[0],out.height/base[1]);g.translate(.5,.5);g.transform(...info.affine);g.translate(-.5,-.5);
     g.drawImage(img,0,0)
   }
   choices.push({title:info.title,n:imageList.length,info});imageList.push(out)
  }catch{info.failed=true}
 }
}
