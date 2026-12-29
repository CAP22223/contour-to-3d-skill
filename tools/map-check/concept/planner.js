// All coordinates in the interchange format are fractions of the full source image.
// The colour heuristic is for diagrams only. It cannot infer elevation or navigable paths.
function planConcept(img, cfg, W, H) {
  const m=cfg.layout, festival=cfg.preset==='festival', expo=cfg.preset==='expo';
  const nx=Math.max(40,Math.round(W*1.05)),ny=Math.max(40,Math.round(H*1.05));
  const N=nx*ny, cn=document.createElement('canvas');cn.width=nx;cn.height=ny;
  const ctx=cn.getContext('2d',{willReadFrequently:true});
  ctx.drawImage(img,0,0,nx,ny);
  const rgba=ctx.getImageData(0,0,nx,ny).data, grass=new Uint8Array(N),blue=new Uint8Array(N),ink=new Uint8Array(N);
  const xy=i=>[(i%nx+.5)/nx,((i/nx|0)+.5)/ny],cell=p=>Math.min(ny-1,Math.max(0,Math.floor(p[1]*ny)))*nx+Math.min(nx-1,Math.max(0,Math.floor(p[0]*nx)));
  const move=(p,x,y)=>[p[0]+x/W,p[1]+y/H];
  const d2=(a,b)=>((a[0]-b[0])*W)**2+((a[1]-b[1])*H)**2;
  for(let i=0;i<N;i++){
    const [r,g,b]=rgba.subarray(i*4,i*4+3);
    grass[i]=g>r+4 && g>b+11 && g>60 ? 1:0;
    blue[i]=m.water!==false && b>r+18 && g>r+8 && b>g-10 ? 1:0;
    ink[i]=(r+g+b)<345?1:0;
  }
  const park=grass.reduce((a,b)=>a+b,0)>N*.09;
  // A full-width divider over a legend is not part of the playable site.
  // Keep full-image coordinates in the editor. Never hide a manually specified point.
  let bottom=1;
  if(park && (festival||expo))for(let y=Math.floor(ny*.97);y>ny*.65;y--){
    let dark=0;
    for(let i=nx*y;i<(y+1)*nx;i++)dark+=ink[i];
    if(dark>nx*.8){bottom=y/ny;break}
  }
  const scale=Math.min(W/92,H/62,1)*(m.size||1);
  // Avoid empty paper around an inset drawing. Only apply the bias when
  // a contrasting plan occupies the central part of the sheet.
  const paper=i=>rgba[i*4]>220&&rgba[i*4+1]>215&&rgba[i*4+2]>205;
  const isInset=!park && ink.reduce((a,b)=>a+b,0)>N*.18 && paper(0) && paper(nx-1);
  const penalty=new Float32Array(N);
  for(let i=0;i<N;i++){
    let wet=0;
    for(const j of [-nx-1,-nx,-nx+1,-1,0,1,nx-1,nx,nx+1]) wet+=blue[i+j]||0;
    penalty[i]=wet>=4?1e6:wet*2+(isInset?(paper(i)?10:ink[i]*.55):ink[i]*2)+(park&&!grass[i]?4:0);
  }
  function site(target,dx,dy,before){
    let score=Infinity,best=target;
    for(let i=0;i<N;i++){
      const p=xy(i);
      if(p[0]*W<dx||p[0]*W>W-dx||p[1]*H<dy||p[1]*H>H*bottom-dy)continue;
      if(before.some(q=>d2(p,q)<(dx+6*scale)**2))continue;
      let cost=d2(p,target)*.018;
      if(cost>=score)continue;
      for(let a=-2;a<=2;a++)for(let b=-2;b<=2;b++)cost+=penalty[cell(move(p,a*dx*.5,b*dy*.5))];
      if(cost<score){score=cost;best=p;}
    }
    return best;
  }
  const focus=m.focus||[.55,.44];
  const centre=site(focus,8.5*scale,10.5*scale,[]);
  const stage=m.stage||move(centre,0,-5.5*scale);
  const crowd=move(stage,0,9*scale);
  const food=m.food||site(move(crowd,-18*scale,2*scale),7*scale,5*scale,[stage,crowd]);
  const medical=m.medical||site(move(crowd,16*scale,3*scale),6*scale,4*scale,[stage,crowd,food]);
  const points=[stage,crowd,food,medical];
  const objects=(m.objects||[]).slice();
  if(expo&&!objects.length){
    const booth=(x,y,name,type)=>({at:site(move(centre,x*scale,y*scale),6*scale,4*scale,objects.map(o=>o.at)),name,type,size:scale});
    for(const a of [[0,-10,'主展厅','hall'],[-18,1,'展区 A','booth'],[18,1,'展区 B','booth'],[0,12,'签到处','tent']])objects.push(booth(...a));
  }
  const occupied=festival?points.slice():[];
  for(const o of objects)occupied.push(o.at);
  const end=festival?move(crowd,0,4*scale):expo?objects[0].at:centre;
  end[1]=Math.max(0,Math.min(1,end[1]));
  const cross=new Float32Array(N);
  // Route over a small cost raster. Never describe these illustrative lines as safe navigation.
  function path(from,to) {
    const start=cell(from),goal=cell(to),dist=new Float64Array(N).fill(Infinity),parent=new Int32Array(N).fill(-1);
    const queue=[[0,start]];dist[start]=0;
    function push(pair){
      let a=queue.length;queue.push(pair);
      while(a>0){const b=(a-1)>>1;if(queue[b][0]<=pair[0])break;queue[a]=queue[b];a=b;}
      queue[a]=pair;
    }
    while(queue.length){
      const [cost,i]=queue[0],tail=queue.pop();
      if(queue.length){
        let a=0;
        while(true){let b=a*2+1;if(b>=queue.length)break;
          if(b+1<queue.length&&queue[b+1][0]<queue[b][0])b++;
          if(tail[0]<=queue[b][0])break;queue[a]=queue[b];a=b;
        }queue[a]=tail;
      }
      if(i===goal)break;
      if(cost>dist[i])continue;
      for(const v of [-1,0,1])for(const u of [-1,0,1]){
        const k=i+v*nx+u;
        if((!u&&!v)||k<0||k>=N||i%nx+u<0||i%nx+u>=nx||penalty[k]>=1e6)continue;
        const q=xy(k);if(q[1]>bottom && from[1]<bottom && to[1]<bottom)continue;
        let c=cost+(u&&v?1.414:1)*(1+penalty[k]*.18+cross[k]);
        if(c>=dist[k])continue;
        if(festival&&points.some((p,j)=>d2(p,q)<((j===0?7:j===1?4:5)*scale)**2))c+=10;
        if(c<dist[k]){dist[k]=c;parent[k]=i;push([c,k]);}
      }
    }
    if(!Number.isFinite(dist[goal]) || start===goal || penalty[start]>=1e6)return null;
    let raw=[];
    for(let i=goal;i>=0;i=parent[i]){raw.push(xy(i));cross[i]+=2;}
    raw.reverse();raw[0]=from;raw[raw.length-1]=to;
    return raw.filter((p,i)=>i%3===0||i===raw.length-1);
  }
  const gates=m.gates||((festival||expo)?(isInset?[[.33,.52],[.735,.55],[.48,.705]]:[[.17,.48],[.84,.60],[.45,.78]]).map((t,i)=>site(t,2,2,occupied)):[]);
  const paths=m.paths||gates.map((p,i)=>{
    const target=move(end,festival?[-3.5,3.5,0][i%3]*scale:0,0);
    target[0]=Math.max(0,Math.min(1,target[0]));
    return path(p,target);
  }).filter(Boolean);
  if([...occupied,...paths.flat()].some(q=>q[1]>bottom-.025))bottom=1;
  const trees=[];
  let seed=982107;
  const rand=()=>((seed=(1664525*seed+1013904223)>>>0)/4294967296);
  if(m.trees!==false && park)for(let i=0;i<N*0.28 && trees.length<800;i++){
    const p=[rand(),rand()],idx=cell(p);
    if(p[1]>bottom-.008||!grass[idx]||penalty[idx]>=10||occupied.some(a=>d2(a,p)<(8.5*scale)**2))continue;
    if(paths.some(line=>line.some(x=>d2(x,p)<5.5)))continue;
    if(trees.some(a=>d2(a,p)<1.55))continue;
    trees.push(p);
  }
  return {bottom,stage,food,medical,crowd,objects,paths,trees,scale,park,missing:!m.paths&&gates.length>paths.length};
}
