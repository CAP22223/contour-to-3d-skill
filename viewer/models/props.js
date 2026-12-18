function setupProps(a,placed){
 const box=$('propBox'),cv=$('propLayer'),ctx=cv.getContext('2d'),[palette,models]=sceneModels;
 const data=a.mask?.features,autos=data?.locations||[],rails=data?.rail||[],strips=data?.runways||[],images={};
 const groups=[['rural-01','rural-02','rural-03'],['urban-01','urban-02','urban-03','urban-04','urban-05','urban-06'],['airport','station','track','tower']];
 const names=[['村屋 01','村屋 02','村屋 03'],['城市 01','城市 02','城市 03','城市 04','城市 05','城市 06'],['机场套组','火车站','轨道单元','独立塔台']];
 let kind=0,id=groups[0][0],pick=false,orig=null,thumbs=[],angle=0;
 const say=s=>$('propState').textContent=s;
 const pos=uv=>a.point(uv[0]*(a.nx-1),uv[1]*(a.ny-1));
 const at=(x,y)=>a.point((x/D.size[0]+.5)*(a.nx-1),(y/D.size[1]+.5)*(a.ny-1));
 const summary=()=>say('手动 '+placed.length+' 处'+(data?'。已核对 '+autos.length+' 处设施、'+strips.length+' 条跑道和 '+rails.length+' 段轨道。':'。此图没有已核对的交通图层。'));
 function paint(g,id,cam,cx,cy,heading,ratio,width=1,vert=1){
  const [vertices,faces,src]=models[id],co=Math.cos(heading),si=Math.sin(heading),im=images[id];
  const vv=vertices.map(([x,y,z,u,v])=>{
   y*=width;z*=vert;const dx=x*co+y*si,dz=x*si-y*co,d=dx*cam.s+dz*cam.c;
   return[cx+(dx*cam.c-dz*cam.s)*ratio,cy-(z*cam.ce-d*cam.se)*ratio,d*cam.ce+z*cam.se,u,v]
  });
  let parts=[];
  for(const face of faces){
    const p=face.slice(0,-1).map(i=>vv[i]),[A,B,C]=p;
    if((B[0]-A[0])*(C[1]-A[1])-(C[0]-A[0])*(B[1]-A[1])>=0)continue;
    parts.push([p.reduce((s,b)=>s+b[2],0)/p.length,p,face.at(-1)])
  }
  parts.sort((a,b)=>(id==='runway'?Number(a[2]===7)-Number(b[2]===7):0)||a[0]-b[0]);
  for(const [,p,k] of parts){
   const [A,B,C]=p;
   g.beginPath();for(const v of p)g.lineTo(v[0],v[1]);g.closePath();
   if(src&&im?.naturalWidth){
    let u=B[3]-A[3],v=B[4]-A[4],w=C[3]-A[3],t=C[4]-A[4],det=u*t-v*w;
    if(Math.abs(det)>1e-7){
     const affine=j=>{let q=B[j]-A[j],r=C[j]-A[j],e=(q*t-r*v)/det,f=(r*u-q*w)/det;return[e,f,A[j]-e*A[3]-f*A[4]]};
     let [xx,yx,x]=affine(0),[xy,yy,y]=affine(1);
     g.save();g.clip();g.transform(xx,xy,yx,yy,x,y);g.drawImage(im,0,0);g.restore();continue
    }
   }
   g.fillStyle=src?'#cbced0':'#'+palette[k];g.fill();g.strokeStyle=g.fillStyle;g.lineWidth=.42;g.stroke()
  }
 }
 paint.texture=key=>images[key];
 function scale(id){const v=models[id][0];return Math.max(...v.map(q=>Math.max(Math.abs(q[0])*2,Math.abs(q[1])*2,q[2]*1.45)))}
 function thumbnails(){
  for(const [el,key]of thumbs){
   const g=el.getContext('2d');g.clearRect(0,0,180,100);
   const camera={s:.38,c:.925,ce:.81,se:.585};
   if(key==='airport'){
    paint(g,key,camera,66,55,0,1.46);
    paint(g,'tower',camera,124,78,0,1.46);
    g.strokeStyle='#344555';g.lineWidth=5;g.beginPath();g.moveTo(14,63);g.lineTo(144,94);g.stroke()
   }else paint(g,key,camera,86,68,0,106/scale(key))
  }
 }
 for(const key of groups.flat())if(models[key][2]){
  const im=images[key]=new Image();im.onload=()=>{thumbnails();draw()};im.src='data:image/png;base64,'+models[key][2]
 }
 function choose(j){
  kind=j;id=groups[j][0];setPick(false);thumbs=[];
  [...$('propGroup').children].forEach((q,i)=>q.classList.toggle('chosen',i===j));$('propList').replaceChildren();
  groups[j].forEach((key,i)=>{
    const b=document.createElement('button'),v=document.createElement('canvas');v.width=172;v.height=100;
    thumbs.push([v,key]);b.append(v,document.createTextNode(names[j][i]));$('propList').append(b);
    b.classList.toggle('chosen',i===0);
    b.onclick=()=>{id=key;for(const q of $('propList').children)q.classList.toggle('chosen',q===b);setPick(true)}
  });thumbnails();summary()
 }
 function setPick(on){
  pick=on;orig=null;document.body.classList.toggle('propPick',on);$('propPlace').classList.toggle('chosen',on);
  txt('propPlace',on?'取消放置':'选点放置');if(on){a.stop();say('单击地形放置。方向以地图向右为 0°，顺时针为正。')}else summary()
 }
 function draw(){
  if(!a.ready())return;
  if(!data&&!placed.length&&!cv.dataset.drew&&!a.scene.has&&!a.assets.count())return;
  const px=moving()?Math.min(.72,Math.sqrt([470000,328000,211000,158000][orbitLoad]/(innerWidth*innerHeight))):Math.min(1.5,devicePixelRatio||1),w=Math.round(innerWidth*px),h=Math.round(innerHeight*px),c=a.camera();
  if(cv.width!==w||cv.height!==h){cv.width=w;cv.height=h;ctx.setTransform(px,0,0,px,0,0)}
  ctx.clearRect(0,0,innerWidth,innerHeight);cv.dataset.drew='1';landmarks.prepare(a);depthPass.begin(c,!!(a.scene?.counts?.buildings&&a.scene.flags.houses||a.assets.count()||placed.length||autos.length));a.scene.draw(ctx,c,paint);
  const pending=[];a.assets.scenery.length=0;
  function add(key,xyz,heading=0,towerAnchor=false,automatic=false,manual=null){
    if(!a.scene.visibleAt(xyz,key==='tower'?8:3))return;
    let [x,y]=a.proj(xyz),r=Math.max(c.f,(automatic?(key==='airport'?32:key==='station'?26:22):(key==='airport'?49:key==='station'?37:32))/scale(key));
    if(depthPass.active())r=c.f;
    const edge=Math.max(180,r*scale(key));if(x< -edge||x>innerWidth+edge||y< -edge||y>innerHeight+edge)return;
    if(key==='airport'&&!automatic){
     const dx=47*Math.cos(heading)-10*Math.sin(heading),dz=47*Math.sin(heading)+10*Math.cos(heading);
     const sx=(dx*c.c-dz*c.s)*r,sy=(dx*c.s+dz*c.c)*r*c.se;
     if(towerAnchor){x-=sx;y-=sy;xyz=[xyz[0]-dx,xyz[1]-dz,xyz[2]]}
     const foot=at(xyz[0]+dx,xyz[1]+dz);
     pending.push([y+sy,'tower',x+sx,heading,r,foot,manual])
    }
    pending.push([y,key,x,heading,r,xyz,manual])
  }
  function runway(p,q,width){
    const dx=q[0]-p[0],dy=q[1]-p[1],len=Math.hypot(dx,dy);if(len<1)return;
    const [x,y]=a.proj(at((p[0]+q[0])/2,(p[1]+q[1])/2));
    paint(ctx,'runway',c,x,y,Math.atan2(dy,dx),c.f*len/1000,width*1000/(30*len))
  }
  if(a.scene.flags.transport&&data){
    for(const {id,uv,anchor,heading} of autos){
      let theta=Number.isFinite(heading)?heading*Math.PI/180:0;
      if(id==='airport'&&!Number.isFinite(heading)&&strips.length){
        const p=pos(uv),nearest=strips.map(q=>{
           const a=pos(q.a),b=pos(q.b);
           return [Math.hypot((a[0]+b[0])/2-p[0],(a[1]+b[1])/2-p[1]),Math.atan2(b[1]-a[1],b[0]-a[0])]
        }).sort((v,w)=>v[0]-w[0])[0];if(nearest[0]<2500)theta=nearest[1]
      }
      add(id==='airport'&&anchor==='tower'?'tower':id,pos(uv),theta,false,true)
    }
  }
  for(const q of placed){
    if(q.hidden)continue;
    const p=a.point(q.x,q.z),theta=q.angle*Math.PI/180;
    if(q.id==='airport'){
     const co=Math.cos(theta),si=Math.sin(theta),pt=k=>[p[0]+k*co-125*si,p[1]+k*si+125*co];
     runway(pt(-500),pt(500),30)
    }
    add(q.id,p,theta,false,false,q)
  }
  pending.sort((a,b)=>a[0]-b[0]);
  for(const [y,key,x,heading,r,xyz,manual]of pending){
    const entry=[key,x,y,Math.min(88,r*scale(key)*.58),key,xyz,manual];
    if(xyz)a.assets.scenery.push(entry);
    if(xyz&&depthPass.active()){
      depthPass.prop(a,key,xyz,heading,entry,images[key]);continue
    }
    ctx.beginPath();ctx.ellipse(x,y+1,r*scale(key)*(key==='tower'?.14:.44),r*scale(key)*(key==='tower'?.065:.16),0,0,2*Math.PI);ctx.fillStyle='#15244130';ctx.fill();
    paint(ctx,key,c,x,y,heading,r)
  }
  a.assets.draw(ctx,c);depthPass.finish(ctx)
 }
 function show(on){box.hidden=!on;setPick(false);if(on)choose(kind)}
 $('propAutoBox').hidden=!data;
 $('propSave').onclick=a.save;$('propClose').onclick=()=>show(false);
 $('propAngle').oninput=e=>{angle=+e.target.value;txt('propAngleV',angle+'°')};
 $('propPlace').onclick=()=>setPick(!pick);
 $('propUndo').onclick=()=>{if(placed.length){if(placed.at(-1).locked){say("此设施已锁定，请先在对象管理中解锁。");return}placed.pop();draw();summary();a.dirty()}};
 [...$('propGroup').children].forEach((q,i)=>q.onclick=()=>choose(i));
 a.stage.addEventListener('pointerdown',e=>{orig=pick&&e.button===0?[e.clientX,e.clientY]:null},true);
 a.stage.addEventListener('pointerup',e=>{
  if(!pick||!orig||transition||Math.hypot(e.clientX-orig[0],e.clientY-orig[1])>4)return;
  const p=a.hit(e.clientX,e.clientY);orig=null;
  if(!p||placed.length>=160){say(p?'本预览手动放置上限 160 处。':'请在地形表面选点。');return}
  const xyz=a.point(...p);
  if(id==='airport'){
    const u=angle*Math.PI/180,co=Math.cos(u),si=Math.sin(u);
    for(const k of [-500,500])for(const w of [110,140])if(Math.abs(xyz[0]+k*co-w*si)>D.size[0]/2||Math.abs(xyz[1]+k*si+w*co)>D.size[1]/2){say('跑道超出图幅。请调整位置或方向。');return}
  }
  placed.push({id,x:p[0],z:p[1],angle});a.dirty();setPick(false);draw()
 },true);
 return {preview:(g,key,c,x,y,t,r)=>paint(g,key,c,x,y,t,r/scale(key)),show,draw,names:new Map(groups.flat().map((id,i)=>[id,names.flat()[i]])),snapshot:()=>placed}
}
