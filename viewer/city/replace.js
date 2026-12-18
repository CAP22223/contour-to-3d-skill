 function replaceBodies(binding,packed){
   if(!surfaceCount||initIssue||!src.bodyKey||binding!==src.bodyKey)throw Error('底图或坐标不匹配，请重新核验图源。');
   if(unitView?.house)throw Error('请先退出单栋楼的环绕，再更新建筑。');
   if(packed.length>4193600||!/^~\d{1,8}\.[A-Za-z0-9+/]+={0,2}$/.test(packed)||Number(packed.slice(1,packed.indexOf('.')))>12582912)throw Error('图层过大或格式无效。');
   if(packed===src.scene)return {changed:false,features:featureCount,parts:surfaceCount};
   const v=JSON.parse(new TextDecoder().decode(unpackCT3(packed)));
   if(v.format!==bd.format||v.scale!==ratio||!Array.isArray(v.masses)||!v.masses.length||v.masses.length>60000||v.masses.length!==v.footprints?.length||
       !Array.isArray(v.sites)||v.sites.length!==0||['origin','roads','decks'].some(k=>JSON.stringify(v[k])!==JSON.stringify(bd[k])))throw Error('坐标、图源或路网已改变，请单独生成地图。');
   const map=new Map(),list=[],paths=[],refs=new Set();let holes=0;
   for(let i=0;i<v.masses.length;i++){
     const m=v.masses[i];
     if(!Array.isArray(m)||m.length!==5||!m.slice(0,4).every(Number.isInteger)||m[1]<0||m[1]>2||m[2]<1||m[3]<0||m[3]>3||!Array.isArray(m[4])||
       ![v.footprints[i],...m[4]].every(q=>Array.isArray(q)&&q.length>=6&&q.length<=8192))throw Error('楼体坐标无效。');
     paths.push(strip(v.footprints[i],0));refs.add(m[2]);holes+=m[4].length;
     makeShell(i,m,paths,map,list)
   }
   const code=$('ct3Evidence'),before=code.textContent,slot=before.indexOf('"bodyKey":"'+binding+'","scene":"'+src.scene+'"');
   if(slot<0)throw Error('请使用当前版本导出的网页。');
   const start=before.indexOf(src.scene,slot);
   const next=before.slice(0,start)+packed+before.slice(start+src.scene.length);
   const centerList=[...map.values()].sort((a,b)=>b.length-a.length)[0];
   cancel();roofs=null;areas=null;areaIndex=0;
   footprints.length=0;houses.length=0;boxes.clear();cells.clear();
   for(const [k,arr] of map)boxes.set(k,arr);
   for(let t=0;t<3;t++)for(const r of roads[t])bin(r.center,r.r,r.dz).road[t].push(r);
   for(const v of paths){footprints.push(v);bin(v.center,v.r,v.dz).outline.push(v)}
   for(const h of list){houses.push(h);bin(h.geo,h.radius+h.z,h.z).roof.push(h)}
   houseAnchor=centerList[Math.floor(centerList.length/3)];surfaceCount=list.length;featureCount=refs.size;
   bd.footprints=v.footprints;bd.masses=v.masses;bd.sharedOrigins=v.sharedOrigins;src.scene=packed;
   code.textContent=next;
   drape.clearBuildings();
   Object.assign(a.scene.counts,{features:featureCount,buildings:surfaceCount,outlines:surfaceCount,courtyards:holes});
   const count=$('vis_houses').parentElement.querySelector('small');if(count)count.textContent=surfaceCount.toLocaleString();
   $('sceneProof')?.remove();info();
   a.dirty();refresh();
   return {changed:true,features:featureCount,parts:surfaceCount,courtyards:holes}
 }
