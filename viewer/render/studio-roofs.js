 // The studio uses a clipped envelope of roof planes. Carry an incoming-edge
 // flag through every cut so that ridges never acquire artificial interior walls.
 const studioHouse=(()=>{
  const cache=new WeakMap(),ivory=rgb(255,245,218),ink=rgb(36,53,67);
  let bands=new Uint8Array(256);
  // Adjacent planes can traverse a shared edge in opposite directions.
  // Break exact pixel-centre ties consistently on both projection axes.
  function boundary(x){return Math.ceil(x-.500000001)}
  function cut(loop,a,b,c){
   const out=[];
   let p=loop[loop.length-1],s=p[2]*a+p[3]*b+c;
   for(const q of loop){
    const t=q[2]*a+q[3]*b+c;
    if((s<=0)!==(t<=0)){
     const f=s/(s-t);
     out.push([p[0]+(q[0]-p[0])*f,p[1]+(q[1]-p[1])*f,p[2]+(q[2]-p[2])*f,
       p[3]+(q[3]-p[3])*f,p[4]+(q[4]-p[4])*f,s<=0&&q[5]])
    }
    if(t<=0)out.push(q);
    p=q;s=t
   }
   return out
  }
  // A disk around a small chimney must lie entirely on the same facet.
  function clear(loops,u,v,r){
   let inside=false;
   for(const loop of loops){
    let p=loop[loop.length-1];
    for(const q of loop){
     const x=p[2]-u,y=p[3]-v,a=q[2]-p[2],b=q[3]-p[3];
     const t=clamp(-(x*a+y*b)/(a*a+b*b||1),0,1);
     if((x+t*a)**2+(y+t*b)**2<r*r)return false;
     if((p[3]>v)!==(q[3]>v)&&x-y*a/b>0)inside=!inside;
     p=q
    }
   }
   return inside
  }
  function shape(h){
   const sh=h.shell,outer=sh.loops[0],group=sh.k===3;
   // Average directions modulo a quarter-turn. Short hand-drawn wiggles
   // have little weight and opposite sides of a block reinforce one another.
   let X=0,Y=0,last=outer[outer.length-1];
   for(const p of outer){
    const x=p[0]-last[0],y=p[1]-last[1],a=x*x-y*y,b=2*x*y,w=x*x+y*y||1;
    X+=(a*a-b*b)/w;Y+=2*a*b/w;last=p
   }
   const angle=Math.atan2(Y,X)*.25;
   let A=Math.cos(angle),B=Math.sin(angle),l=Infinity,r=-l,b=l,t=-l;
   for(const p of outer){
    const u=p[0]*A+p[1]*B,v=p[1]*A-p[0]*B;
    l=Math.min(l,u);r=Math.max(r,u);b=Math.min(b,v);t=Math.max(t,v)
   }
   const cx=((l+r)*A-(b+t)*B)*.5,cy=((l+r)*B+(b+t)*A)*.5;
   const L=Math.max(.01,(r-l)*.5,(t-b)*.5),d=Math.max(.01,Math.min(r-l,t-b)*.5);
   if(t-b>r-l){const old=A;A=-B;B=old}
   const spans=sh.loops.filter(loop=>loop.length>2).map(loop=>loop.map(p=>{
    const x=p[0]-cx,y=p[1]-cy;
    return [p[0],p[1],x*A+y*B,y*A-x*B,p[2],true]
   }));
   const seed=(Math.imul(h.fid+23,0x45d9f3b)>>>6)%997;
   const hip=group?Math.min(.77*d,.48*L):seed%5===0?0:Math.min(d*(seed%3===0?.54:1.08),L*.93);
   const rise=Math.min(group?4.6:5.1,h.z*.36,d*(group?.34:hip?.47:.40));
   const planes=[[0,1/d,1],[0,-1/d,1]];
   if(hip>.001)planes.push([1/hip,0,L/hip],[-1/hip,0,L/hip]);
   const style=D.sandbox.paint;
   const tones=style==='暮色'?['#50687a','#537381','#516477','#976854','#637d88','#ab825c']:
    style==='沙岩'?['#b97454','#c08860','#806b62','#b46b4f','#76848a','#c39a63']:
    ['#65838b','#537084','#b96f50','#c38360','#648086','#c09960'];
   // A broad, stable tile colour family per neighbourhood. A few houses
   // use a contrasting roof, with small value variations within each family.
   const town=!group&&annotations.scene.bodies().length>=18;
   const alt=Math.sin((cx+cy*.47)/64)+.85*Math.sin((cy-cx*.27)/49);
   const warm=(alt>0)!==(seed%7===2),tone=seed%4;
   const swatch=town?tones[(warm?[2,3,2,5]:[1,0,4,1])[tone]]:group?'#557889':tones[[0,2,1,3,4,0,1,2,5,4,3,1][(seed+sh.k*2)%12]];
   const tile=town?mix(palette(swatch),tone===0?ink:ivory,[.145,.006,.09,.045][tone]):palette(swatch);
   const plaster=palette(town?['#f3dfbf','#eee6d6','#f0dbc3','#f3ead4','#eed2ad'][seed%5]:group?'#f6ebd2':seed%3===0?'#f7e0ba':'#f5ebd6');
   const faces=[],stacks=[],lights=[];
   for(const plane of planes){
    const [u,v,q]=plane,loops=[];
    for(const path of spans){
     let loop=path;
     for(const other of planes)if(other!==plane&&loop.length>2)loop=cut(loop,u-other[0],v-other[1],q-other[2]);
     if(loop.length>2)loops.push(loop)
    }
    if(!loops.length)continue;
    if(town&&v&&seed%3!==1){
     const w=Math.min(2.12,L*.17,d*.235),h=w*.74,y=(v>0?-1:1)*d*.54;
     // Attached skylights stay on a single roof plane and clear the chimney.
     const x=(seed%4===2?.18:-.25)*L;
     if(w>.65&&clear(loops,x,y,w*1.3))lights.push({points:[[-w,-h],[w,-h],[w,h],[-w,h]].map(([i,j])=>
       [cx+(x+i)*A-(y+j)*B,cy+(x+i)*B+(y+j)*A,rise*(q+v*(y+j))])})
    }
    if(v>0&&(group||seed%4===0)){
     const w=Math.min(1.12,d*.19,L*.11),y=-d*.39;
     for(const x of group?[-L*.51,L*.51]:[L*.39]){
      if(w<.46||!clear(loops,x,y,w*1.5))continue;
      const corners=[[-w,-w*.75],[w,-w*.75],[w,w*.75],[-w,w*.75]];
      const points=corners.map(([i,j])=>[cx+(x+i)*A-(y+j)*B,cy+(x+i)*B+(y+j)*A]);
      stacks.push({points,high:Math.min(rise*1.12,rise*(q+v*(y+w*.75))+w*1.4)})
     }
    }
    faces.push({gx:(u*A-v*B)*rise,gy:(v*A+u*B)*rise,
      paths:loops.map(loop=>loop.map(p=>[p[0],p[1],p[2],p[3],p[4],p[5],rise*(q+p[2]*u+p[3]*v)]))})
   }
   const data={shutter:town&&seed%3===0,A,B,L,d,group,tile,plaster,rise,faces,stacks,town,lights};
   cache.set(sh,data);return data
  }
  function stack(box,eave,id,wall,tile){
   const bottom=[],cap=[],top=eave+box.high*relief;
   for(const [x,y]of box.points){
    const a=OX+(x*cs-y*sn)*F,b=OY+(x*sn+y*cs)*se*G;
    bottom.push([a,b-eave*ce*G,eave]);cap.push([a,b-top*ce*G,top])
   }
   for(let j=0;j<4;j++){
    const i=(j+3)%4;if(cap[i][0]<=cap[j][0])continue;
    const c=mix(wall,ink,cap[i][1]<cap[j][1]?.33:.12);
    tri(cap[i],bottom[i],bottom[j],c,id);tri(cap[i],bottom[j],cap[j],c,id)
   }
   const c=mix(tile,ink,.37);
   tri(cap[0],cap[1],cap[2],c,id);tri(cap[0],cap[2],cap[3],c,id)
  }
  function skylight(box,eave,id,close){
   const p=box.points.map(([x,y,z])=>{
    const h=eave+(z+.035)*relief;
    return [OX+(x*cs-y*sn)*F,OY+((x*sn+y*cs)*se-h*ce)*G,h]
   });
   const [a,b,c,d]=p;
   if((b[0]-a[0])*(d[1]-a[1])-(b[1]-a[1])*(d[0]-a[0])<4)return;
   const pane=rgb(54,88,106),lit=rgb(107,154,170);
   tri(a,b,c,pane,id);tri(a,c,d,close?pane:lit,id);
   if(close){
    // Brushed frame and a cool reflection on the high side.
    const inner=p.map((v,i)=>v.map((s,j)=>s*.882+p[(i+2)%4][j]*.118+(j===2?.012:0)));
    tri(inner[0],inner[1],inner[2],lit,id);tri(inner[0],inner[2],inner[3],rgb(81,128,146),id)
   }
  }
  function bays(span,pixels,group){
   const n=Math.floor(Math.min(span/(group?5.35:4.7),pixels/(group?7.3:4.45)));
   return pixels<7?0:Math.max(1,Math.min(49,n%2?n:n-1))
  }
  function wall(p,q,x,y,Z,X,Y,U,eave,m,levels,storey,nU,nV,id){
   const start=Math.max(0,boundary(x)),end=Math.min(W,boundary(X));
   if(start>=end||X-x<.0001||ce<.00001)return;
   const dx=p[0]-q[0],dy=p[1]-q[1],du=p[2]-q[2],dv=p[3]-q[3];
   const front=Math.abs(du)>=Math.abs(dv),n=front?nU:nV,span=front?m.L:m.d;
   const a=front?q[2]:q[3],b=front?du:dv;
   const light=((dx*cs-dy*sn)*.39+(dx*sn+dy*cs)*.86)/(Math.hypot(dx,dy)||1);
   const stone=mix(m.plaster,ink,clamp(.20-.21*light,.015,.42));
   const cornice=mix(m.tile,ink,.25),base=mix(stone,ink,.44);
   const glass=mix(stone,m.group?0xff80613c:0xff675342,m.group?.84:.69);
   const jamb=mix(stone,ivory,.74),portal=mix(stone,0xff284665,.86);
   const frame=mix(stone,0xff557eab,m.group?.71:.50),metal=mix(glass,ink,.52);
   const reveal=mix(stone,ink,.14),glint=mix(glass,ivory,.24);
   const factor=1/(X-x),cG=ce*G,unit=1/cG;
   const ground=(q[4]-center)*k,slope=(p[4]-q[4])*k;
   const fascia=levels?clamp(storey*.115,.88,3.2):.6,footing=levels?clamp(storey*.13,.84,4):0;
   const entrance=front&&n>=3&&levels>0,doorStart=(levels-.81)*storey;
   const split=m.group&&n>=9?Math.round(n*.265):0;
   const foundation=mix(stone,ink,.29),course=mix(stone,ink,.34);
   const trim=m.town&&!slow&&storey>=5;
   const masonry=trim?mix(base,ink,.18):base,block=trim?mix(base,ivory,.11):base;
   const sill=trim?mix(cornice,ink,.24):cornice;
   const shutters=trim&&m.shutter&&storey>=7&&n>0&&2*span*F/n>11;
   const enamel=shutters?mix(glass,0xff426844,.5):glass;
   for(let i=start;i<end;i++){
    const f=(i+.5-x)*factor,cap=y+(Y-y)*f,top=Z+(U-Z)*f;
    const floor=cap+(top-ground-slope*f)*cG,line=cap+(top-eave)*cG;
    const first=Math.max(0,boundary(cap)),last=Math.min(H,boundary(floor));
    if(first>=last)continue;
    const dist=(a+b*f)*n/(span*2),offset=Math.abs(dist-Math.round(dist));
    const mid=Math.abs(Math.abs(dist)-split),bay=entrance&&mid<(m.group?.55:.47);
    const door=bay&&mid<(m.group?.35:.315),tower=bay&&m.group;
    const window=n&&offset<(m.group?.34:.293),sash=window&&storey>=11&&offset<.029;
    const pane=sash?jamb:storey>8&&offset>.206?glint:glass;
    const panel=tower?(mid<.27?metal:mid<.43?frame:jamb):stone;
    const column=n&&n*.5-Math.abs(dist)<.17?reveal:panel;
    const row0=Math.ceil(line-.5),foot=floor-footing,entry=line+doorStart;
    const lintel=entry-clamp(storey*.18,1,4),plinth=levels?line+levels*storey:floor;
    const louvre=shutters&&offset>.32&&offset<.426;
    const basement=trim&&floor-plinth>4,stretcher=basement?(a+b*f)*F/Math.max(5,1.23*storey):0;
    let z0=top-(first+.5-cap)*unit;
    for(let j=first,idx=j*W+i;j<last;j++,idx+=W,z0-=unit){
     if(z0<=z[idx])continue;
     let col=column;
     if(j+.5<cap+fascia)col=cornice;
     else if(j+.5>=plinth){
      if(basement){
       const row=(j+.5-plinth)/Math.max(2.9,storey*.44),r=row|0;
       const u=stretcher+.5*(r&1),f=u-Math.floor(u);
       col=j+.5>foot||row<.36?masonry:row-r<.18||f<.074?base:r%3===1?block:course
      }else col=j+.5>foot||j+.5<plinth+footing?base:j+.5>plinth+storey?course:foundation
     }
     else if(bay&&j+.5>=lintel)col=j+.5<entry?cornice:door?(storey>11&&mid<.027?frame:portal):frame;
     else if(j+.5>foot)col=base;
     else if((window||louvre)&&j>=row0&&j<row0+levels*storey){
      const band=bands[j-row0];
      if(band===1)col=louvre?enamel:pane;
      else if(band===2)col=jamb;
      else if(band===3)col=metal;
      else if(trim&&offset<.335&&(j-row0+.5)%storey>storey*.765&&storey<8)col=sill
     }
     z[idx]=z0;rgba[idx]=col;pick[idx]=id
    }
   }
  }
  return function(h,id,top){
   const m=cache.get(h.shell)||shape(h),lift=m.rise*relief,eave=top-lift*.48;
   const high=(h.z*relief-lift*.48)*ce*G,ornate=(!slow||high>5&&m.L*F>10)&&m.L*F>5;
   const levels=ornate&&high>=3.8?Math.max(1,Math.min(16,Math.round(h.z/3.4),Math.floor(high/(m.group?4.25:3.7)))):0;
   const storey=levels?high/levels:0;
   const nU=levels?bays(m.L*2,Math.abs(m.A*cs-m.B*sn)*m.L*2*F,m.group):0;
   const nV=levels?bays(m.d*2,Math.abs(m.B*cs+m.A*sn)*m.d*2*F,m.group):0;
   if(levels){
    if(bands.length<high)bands=new Uint8Array(Math.ceil(high));
    for(let j=0;j<high;j++){
     const y=(j+.5)/storey%1;
     bands[j]=y>.285&&y<.765?1:storey>=8&&y>=.765&&y<.765+1.1/storey?2:storey>=10&&y<.285&&y>.285-1/storey?3:0
    }
   }
   for(const face of m.faces){
    const gx=(face.gx*cs-face.gy*sn)*relief,gy=(face.gx*sn+face.gy*cs)*relief;
    const J=se-gy*ce,visible=J>.000001;
    let low=H,hi=0;
    for(const path of face.paths){
     let p=path[path.length-1],U=eave+p[6]*relief;
     let X=OX+(p[0]*cs-p[1]*sn)*F,Y=OY+((p[0]*sn+p[1]*cs)*se-U*ce)*G;
     for(const q of path){
      const Z=eave+q[6]*relief,x=OX+(q[0]*cs-q[1]*sn)*F,y=OY+((q[0]*sn+q[1]*cs)*se-Z*ce)*G;
      if(visible){
       const start=Math.max(0,boundary(Math.min(Y,y))),end=Math.min(H,boundary(Math.max(Y,y)));
       if(start<end){
        low=Math.min(low,start);hi=Math.max(hi,end);
        const step=(X-x)/(Y-y);
        for(let j=start;j<end;j++)rows[j].push(x+(j+.5-y)*step)
       }
      }
      if(q[5]&&X>x)wall(p,q,x,y,Z,X,Y,U,eave,m,levels,storey,nU,nV,id);
      p=q;U=Z;X=x;Y=y
     }
    }
    if(low>=hi)continue;
    // The orthographic projection of each sloped plane is affine in x,y.
    const zx=gx*se/(F*J),zy=gy/(G*J),p=face.paths[0][0],Z=eave+p[6]*relief;
    const X=OX+(p[0]*cs-p[1]*sn)*F,Y=OY+((p[0]*sn+p[1]*cs)*se-Z*ce)*G;
    const sun=(gx*.88-gy*.475)/(Math.hypot(gx,gy)||1);
    const light=sun*(.17+.137/(.21+Math.abs(sun)));
    const roof=light>=0?mix(m.tile,ivory,light*.88):mix(m.tile,ink,-light*1.14);
    const crest=mix(m.tile,ivory,.42),grade=Math.hypot(zx,zy);
    const band=ornate&&m.d*F>5?Math.min(lift*.11,grade*clamp(.43+F*.083,.63,2.4)):0;
    const ridge=eave+lift-band;
    // Closely viewed roof courses follow the local pitch. Avoid subpixel
    // repetition, including on the far side at a grazing camera angle.
    const courses=ornate&&m.d*F>24?Math.min(32,Math.max(4,Math.round(m.d*.86))):0;
    const tiled=courses&&lift>grade*courses*3.5,step=tiled?courses/lift:0;
    const shade=tiled?mix(roof,ink,.105):roof,glaze=tiled?mix(roof,ivory,.052):roof;
    for(let j=low;j<hi;j++){
     const list=rows[j];
     if(list.length>2)list.sort((a,b)=>a-b);
     else if(list.length===2&&list[0]>list[1]){const a=list[0];list[0]=list[1];list[1]=a}
     for(let i=0;i+1<list.length;i+=2){
      const x=Math.max(0,boundary(list[i])),end=Math.min(W,boundary(list[i+1]));
      let v=Z+(x+.5-X)*zx+(j+.5-Y)*zy;
      if(tiled){
       let t=(v-eave)*step,dt=zx*step;
       for(let idx=j*W+x,last=j*W+end;idx<last;idx++,v+=zx,t+=dt)if(v>z[idx]){
        const f=t-(t|0);
        z[idx]=v;rgba[idx]=v>ridge?crest:f<.15?shade:f>.8?glaze:roof;pick[idx]=id
       }
      }else for(let idx=j*W+x,last=j*W+end;idx<last;idx++,v+=zx)if(v>z[idx]){
       z[idx]=v;rgba[idx]=v>ridge?crest:roof;pick[idx]=id
      }
     }
     list.length=0
    }
   }
   if(!slow&&m.lights.length&&m.d*F>=7.8)for(const box of m.lights)skylight(box,eave,id,m.d*F>=22);
   if(ornate&&m.d*F>=10)for(const box of m.stacks)stack(box,eave,id,m.plaster,m.tile)
  }
 })();
