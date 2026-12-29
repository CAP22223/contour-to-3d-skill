// Reuse a small silhouette across frames. Shadows follow a moved or resized model.
const kitShadow=new WeakMap();
function entranceApron(g,m){
 const path=new Path2D();
 for(let i=0;i<m.paving.length;i++){
   const [x,y]=m.paving[i]; i?path.lineTo(x*68,y*68):path.moveTo(x*68,y*68)
 }
 path.closePath();g.save();g.lineJoin='round';
 for(const [w,color]of [[13,'#735f404f'],[11.6,'#b6a37f'],[10.9,'#f2ddb5'],[9.3,'#e0c398'],[5.6,'#d5b48a'],[2.5,'#9a875e']]){
   g.strokeStyle=color;g.lineWidth=w;g.stroke(path)
 }
 g.setLineDash([.06,2.1]);g.strokeStyle='#ac8d6859';g.lineWidth=10.9;g.stroke(path);
 g.restore()
}
function groundShadow(g,c,m,s,p){
 if(!m?.kit||m.kit==='轨'||!relief||s.env!=='fixed')return;
 const r=s.m*c.f;
 if(r<4)return;
 const a=s.angle*rad,u=Math.cos(a),v=Math.sin(a);
 let cached=kitShadow.get(m),cv;
 // The common heading shares one mask. Other headings keep their own
 // instance mask, so rotating the camera never evicts another instance.
 const owner=cached&&cached.angle!==s.angle?s:m;
 if(owner!==m)cached=kitShadow.get(owner);
 if(!cached||cached.mesh!==m||cached.angle!==s.angle){
   cv=document.createElement('canvas');cv.width=cv.height=144;
   const ink=cv.getContext('2d'),triangles=new Path2D();
   const xy=m.v.map(([x,y,z])=>[72+68*(u*x-v*y+z*.42),72+68*(v*x+u*y+z*.49)]);
   for(const [i,j,k]of m.tris){
     const A=xy[i],B=xy[j],C=xy[k];
     const clockwise=(B[0]-A[0])*(C[1]-A[1])>(B[1]-A[1])*(C[0]-A[0]);
     triangles.moveTo(...A);triangles.lineTo(...(clockwise?B:C));triangles.lineTo(...(clockwise?C:B));triangles.closePath()
   }
   ink.fillStyle='#182f27';ink.shadowColor='#173529cc';ink.shadowBlur=3;ink.fill(triangles);
   kitShadow.set(owner,{mesh:m,angle:s.angle,cv})
 }else cv=cached.cv;
 const [x,y]=p,t=r/68;
 g.save();g.transform(c.c*t,c.s*c.se*t,-c.s*t,c.c*c.se*t,x,y);
 if(m.paving&&r>30)entranceApron(g,m);
 g.globalAlpha=.33*relief;g.drawImage(cv,-72,-72);g.restore()
}
// Reusable, plan-scaled details. Only explicit precision-mode recipes enter here.
function finishKit(spec,v,tri,body,box,rod,fruit){
 if(!Array.isArray(spec))return false;
 const [type,tint,data]=spec,pi=Math.PI;
 const colors={红:'ce5343',棕:'a86b4c',绿:'469983',青:'408e99',蓝:'4a84b1',金:'e6aa44',橙:'e3893d',紫:'92699a',白:'fff3cd',深蓝:'2e5062'};
 const cloth=colors[tint]||'be5b3c', milk='fff2d4', oak='915937', pine='ca8c53',iron='334956',glass='375767',copper='c56842';
 const vertex=p=>v.push(p.slice())-1;
 function face(p,c){
   const a=p.map(vertex);
   for(let i=2;i<a.length;i++)tri(a[0],a[i-1],a[i],c)
 }
 function drum(x,y,z,r,t,h,c,n=12){
   const ring=(a,b)=>Array.from({length:n},(_,i)=>[x+a*Math.cos(i*2*pi/n),y+a*Math.sin(i*2*pi/n),b]);
   body([ring(r,z),ring(t,z+h)],c)
 }
 function counter(x,y,z,s){
   box(x,y,z,.94,.84,.46,oak,pine);
   box(x,y+.42,z+.09,.99,.07,.22,pine);
   for(let i=0;i<3;i++)for(let j=0;j<2;j++){
    const a=x+(i-1)*.275,b=y+(j-.5)*.278,h=z+.48,r=.16;
    const t=vertex([a,b,h+.21]),q=[[1,0],[0,1],[-1,0],[0,-1]].map(([dx,dy])=>vertex([a+r*dx,b+r*dy,h]));
    for(let k=0;k<4;k++)tri(q[k],q[(k+1)%4],t,s)
   }
 }
 if(type==='篷'){
   box(0,0,0,8.5,6,.24,oak,pine);
   for(const x of [-3.72,3.72])for(const y of [-2.48,2.48])box(x,y,.18,.2,.2,4.27,oak);
   box(0,-2.55,.2,7.6,.19,2.62,pine);
   box(0,-2.27,2.4,7.5,.8,.19,oak);
   box(0,2.16,.19,7.75,1.35,1.32,oak,pine);
   for(let j=-3;j<=3;j++){
     box(j*1.08,2.853,.3,1.02,.082,1.05,j%2?'ba7a45':'d69856');
     counter(j*1.055,2.12,1.52,['a7bf51','db4e2d','f4ad2e'][Math.abs(j)%3])
   }
   // The counter and the vendor are one asset. No route or extra scene object needed.
   const at=tint==='蓝'||tint==='绿'?1.3:-1.2;
   drum(at,.06,.28,.49,.36,1.83,'38535a',6);
   drum(at,.06,2.11,.39,.38,.64,'e8b585',7);
   drum(at,.06,2.73,.63,.64,.08,'d29d52',8);
   drum(at,.06,2.81,.38,.31,.22,'efc576',8);
   const peak=6.45,hem=4.25;
   for(let j=0;j<9;j++){
     const x=j-4.5,c=j%2?milk:cloth;
     for(const s of [-1,1]){
       const y=3.48*s;
       face([[x,0,peak],[x+1,0,peak],[x+1,y,hem],[x,y,hem]],c);
       face([[x,y,hem],[x+1,y,hem],[x+1,y,3.75],[x+.5,y,3.58],[x,y,3.75]],c)
     }
   }
   for(const x of [-4.5,4.5])face([[x,0,peak],[x,3.48,hem],[x,-3.48,hem]],cloth);
   box(0,0,peak-.08,9.06,.16,.14,oak);
   return true
 }
 if(type==='水塔'){
   const dark='344f58',red='a14c35',n=8;
   drum(0,0,0,4.75,4.75,.55,'bbb093',16);
   const pt=(i,z,r=3.19)=>[r*Math.cos(i*2*pi/n),r*Math.sin(i*2*pi/n),z];
   for(let j=0;j<n;j++){
     const [x,y]=pt(j,0);
     box(x,y,.55,.39,.39,1,'c6beb0');
     box(x,y,1.54,.24,.24,9.3,dark);
     rod(pt(j,1.45),pt(j+1,6),.093,dark,4);
     rod(pt(j,6),pt(j+1,1.45),.09,dark,4);
     rod(pt(j,6),pt(j+1,10.8),.09,dark,4);
     rod(pt(j,10.8),pt(j+1,6),.09,dark,4);
     rod(pt(j,10.8,4.56),pt(j,12,4.56),.06,dark,4);
     rod(pt(j,12,4.56),pt(j+1,12,4.56),.065,dark,4)
   }
   drum(0,0,5.98,3.43,3.43,.26,dark,8);
   drum(0,0,10.3,4.7,4.7,.52,dark,16);
   drum(0,0,10.82,3.91,3.91,5.3,red,16);
   for(const z of [11.3,13.35,15.54])drum(0,0,z,4.02,4.02,.22,'512f2c',16);
   drum(0,0,16,4.25,4.25,.36,milk,16);
   drum(0,0,16.36,4.6,.47,2.75,'396764',16);
   drum(0,0,19.1,.45,.45,.65,iron,8);
   return true
 }
 if(type==='人'){
   // Trunk, coat, shoes, cap and small daypack read at walking scale.
   for(const s of [-1,1]){
     box(.035,.11*s,0,.285,.14,.12,'372f29');
     box(0,.11*s,.12,.14,.152,.57,iron);
     rod([0,.218*s,1.175],[.03,.275*s,.77],.075,cloth,6)
   }
   drum(0,0,.64,.262,.217,.54,cloth,8);
   drum(0,0,1.18,.25,.14,.11,milk,8);
   box(-.236,0,.77,.127,.336,.33,'9a5b34');
   drum(0,0,1.26,.17,.211,.32,'f1b37d',8);
   drum(.046,0,1.54,.263,.263,.049,iron,10);
   drum(0,0,1.584,.214,.142,.134,'b74a32',10);
   return true
 }
 if(type==='树'||type==='林'){
   const grove=type==='林';
   for(let j=0;j<(grove?3:1);j++){
     const x=grove?[-1.9,2,.25][j]:0,y=grove?[.4,1.45,-1.66][j]:0,h=[6.7,5.6,7.4][j];
     drum(x,y,0,.29,.167,h*.6,'654739',6);
     const tones=tint==='金'?['bf8235','db9842','eab555']:tint==='青'?['32615c','417864','648851']:['3b6a43','659444','87a94b'];
     fruit(x,y,h*.63,h*.32,tones[0],1.13,7);
     fruit(x-.64,y+.13,h*.75,h*.27,tones[1],1.1,6);
     fruit(x+.4,y-.32,h*.912,h*.202,tones[2],1.16,6)
   }
   return true
 }
 if(type==='灯'){
   drum(0,0,0,.44,.29,.59,iron,8);drum(0,0,.58,.17,.105,5.08,iron,6);
   drum(0,0,5.59,.45,.62,1.02,'ffe5a3',6);drum(0,0,6.6,.75,.08,.54,iron,6);
   return true
 }
 if(type==='椅'){
   for(const x of [-1.35,1.35]){box(x,0,0,.21,1,.7,iron);box(x,-.44,.45,.172,.19,1.31,iron)}
   for(const y of [-.35,0,.35])box(0,y,.67,3.83,.313,.16,pine);
   for(const z of [1.06,1.53])box(0,-.47,z,3.86,.185,.38,oak,pine);
   return true
 }
 if(type==='花台'){
   box(0,0,0,.958,.269,.101,'ae6841',oak);
   box(0,0,.1,.985,.305,.038,'f4d6a3');
   box(0,0,.133,.93,.265,.086,'63864b','94ac4a');
   for(let i=0;i<6;i++){
     const x=(i-2.5)*.149,y=i%2?.045:-.045;
     fruit(x,y,.22,.107,i%3?'558746':'397242',.83,5);
     fruit(x,y,.288,.059,i%3?cloth:milk,.79,5)
   }
   return true
 }

 if(type==='门廊'){
   const teal='285966',roof='397484',gold='e8ab50';
   // Open center; the two piers and planters are clear of the walking line.
   box(0,0,0,.97,.53,.011,'bda27c','e6cba3');
   for(const d of [-1,1]){
     const x=d*.256;
     box(x,0,.01,.116,.163,.048,oak,'ebca92');
     box(x,0,.058,.091,.12,.262,milk);
     box(x,0,.072,.1,.132,.01,gold);
     box(x,0,.234,.095,.13,.012,teal);
     box(x,0,.298,.117,.153,.024,pine,milk);
     for(const y of [-.062,.062]){
       box(x,y,.106,.048,.006,.098,teal);
       box(x,y*1.06,.156,.023,.011,.024,'94d6d6');
     }
     box(d*.379,0,.015,.158,.179,.055,'a96043','db8b64');
     box(d*.379,0,.067,.17,.193,.012,milk);
     for(let i=0;i<3;i++){
       fruit(d*(.336+.047*i),i===1?.021:-.012,.099,.041,i===1?'79a841':'49804f',.78,6);
       fruit(d*(.332+.045*i),.025,.122,.016,i%2?'edac3b':'c64839',.78,5)
     }
   }
   box(0,0,.289,.613,.106,.056,teal);
   box(0,0,.336,.709,.175,.018,'ffdb92');
   body([[[-.382,-.11,.354],[.382,-.11,.354],[.382,.11,.354],[-.382,.11,.354]],
     [[-.285,-.005,.428],[.285,-.005,.428],[.285,.005,.428],[-.285,.005,.428]]],roof);
   box(0,0,.425,.62,.016,.012,gold);
   for(const sign of [-1,1]){
      const p=z=>[z[0],sign*.056,z[1]];
      face([[0,.282],[.047,.318],[0,.386],[-.047,.318]].map(p),gold);
      for(let j=1;j<4;j++)for(let s of [-1,1])box(s*(.039+j*.044),sign*.053,.31,.029,.008,.008,milk)
   }
   return true
 }

 if(type==='轨'&&Number.isFinite(data)&&data>=.04&&data<=2){
   const r=data,n=Math.min(45,Math.max(2,Math.round(2.32/r)));
   for(let i=0;i<n;i++)box((i+.5)/n-.5,0,0,.13*r,r,.056*r,i%2?'634d3e':'705748');
   const sections=Math.ceil(n/3);
   for(const y of [-.304,.304])for(let i=0;i<sections;i++){
     const x=(i+.5)/sections-.5;
     box(x,y*r,.049*r,1/sections+.0006,.067*r,.06*r,'6a6660','cbd0c5')
   }
   return true
 }
 if(type==='屋'&&Array.isArray(data)){
   const [p,h]=data;
   if(!Array.isArray(p)||p.length<3||p.length>16||!p.every(q=>Array.isArray(q)&&q.length===2&&q.every(x=>Number.isFinite(x)&&Math.abs(x)<=.51))||!Number.isFinite(h)||h<=0||h>.6)return false;
   if(data[3]==='dome'||data[3]==='wave')return finishPavilion22(p,h,data[3],face,body,rod);
   const N=p.length,loop=i=>(i+N)%N;
   const area=q=>q.reduce((s,[x,y],i)=>s+x*q[loop(i+1)][1]-y*q[loop(i+1)][0],0);
   if(area(p)<0)p.reverse();
   const edge=p.map(([x,y],i)=>{
     const [u,v]=p[loop(i+1)],d=Math.hypot(u-x,v-y);return [(u-x)/d,(v-y)/d,d]
   });
   if(edge.some(e=>!(e[2]>.001)))return false;
   const miter=p.map(([x,y],i)=>{
     const [a,b]=edge[loop(i-1)],[u,v]=edge[i],d=Math.max(.35,1+u*a+v*b);
     return [-(b+v)/d,(a+u)/d]
   });
   const at=(i,w,z)=>[p[i][0]+miter[i][0]*w,p[i][1]+miter[i][1]*w,z];
   function band(w1,z1,w2,z2,c){
     for(let i=0;i<N;i++){let j=loop(i+1);face([at(i,w1,z1),at(j,w1,z1),at(j,w2,z2),at(i,w2,z2)],c)}
   }
   const roofSets={蓝:['416583','6c90ab','395973','6387a0','ece4d2'],
     绿:['356d65','719d8b','305e59','508e7f','efddba'],
     灰:['56647a','8b9aab','505868','728396','e6e2d5']};
   const [rr,trim,capColor,seam,wall]=roofSets[tint]||['ab4931','d97b52','a44530','cd6543','eec795'];
   const e=Math.min(.009,h*.06);
   band(0,0,0,h*.16,'736557');band(0,h*.16,0,h,wall);
   for(const y of [.16,.82,.91])band(-.002,h*y,-.002,h*(y+.038),milk);
   let inset=Math.min(.17,h*.91),height;
   while(inset>e){
     let q=p.map((_,i)=>at(i,inset,0));
     if(area(q)>area(p)*.23&&q.every(([x,y],i)=>(q[loop(i+1)][0]-x)*edge[i][0]+(q[loop(i+1)][1]-y)*edge[i][1]>.008))break;
     inset*=.72
   }
   height=h+inset*.62;
   band(-e,h*.965,-e,h,oak);
   band(-e,h,inset,height,rr);
   band(inset,height,inset,height+.006,trim);
   // Horizontal cap, triangulated by ear clipping so re-entrant corners stay open.
   const cap=p.map((_,i)=>at(i,inset,height+.006));
   let ring=cap.slice();
   const turn=(a,b,c)=>(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);
   for(let k=0;k<N&&ring.length>2;k++){
     const n=ring.length;
     let found=false;
     for(let i=0;i<n;i++){
       const a=ring[(i+n-1)%n],b=ring[i],c=ring[(i+1)%n];
       if(turn(a,b,c)<=0||ring.some(t=>t!==a&&t!==b&&t!==c&&turn(a,b,t)>=0&&turn(b,c,t)>=0&&turn(c,a,t)>=0))continue;
       face([a,b,c],capColor);ring.splice(i,1);found=true;break
     }
     if(!found)break
   }
   // One low glazed roof monitor on a broad cap. The clearance test also handles L shapes.
   let radius=.081,center;
   for(let x=-.4;x<.42;x+=.05)for(let y=-.4;y<.42;y+=.05){
      let inside=false,clear=1;
      for(let i=0;i<N;i++){
        const [a,b]=cap[i],[c,d]=cap[loop(i+1)],u=c-a,v=d-b;
        if((b>y)!==(d>y)&&x<a+u*(y-b)/v)inside=!inside;
        const k=Math.max(0,Math.min(1,((x-a)*u+(y-b)*v)/(u*u+v*v||1)));
        clear=Math.min(clear,Math.hypot(x-a-k*u,y-b-k*v))
      }
      if(inside&&clear>radius){radius=clear;center=[x,y]}
   }
   if(center&&h>.075){
      const [x,y]=center,r=Math.min(.18,radius),z=height+.005;
      const [u,t]=edge.reduce((a,b)=>b[2]>a[2]?b:a);
      const pt=(a,b,c)=>[x+r*(a*u-b*t),y+r*(a*t+b*u),z+c*r];
      const corners=(a,b,c)=>[pt(-a,-b,c),pt(a,-b,c),pt(a,b,c),pt(-a,b,c)];
      body([corners(.83,.34,0),corners(.83,.34,.16)],iron);
      body([corners(.88,.39,.16),corners(.88,.02,.39)],'688b94');
      for(let i=-4;i<=4;i++)for(const s of [-1,1]){
        const a=i*.215;
        face([pt(a-.016,s*.405,.145),pt(a+.016,s*.405,.145),pt(a+.016,0,.414),pt(a-.016,0,.414)],iron)
      }
   }
   const main=edge.reduce((r,t,i)=>t[2]*(1-.43*t[0])>edge[r][2]*(1-.43*edge[r][0])?i:r,0);
   for(let i=0;i<N;i++){
     const [x,y]=p[i],[u,t,L]=edge[i],j=loop(i+1);
     const xyz=(a,b,z)=>[x+a*u-b*t,y+a*t+b*u,z];
     const panel=(a,b,z,w,top,c)=>face([xyz(a-w/2,b,z),xyz(a+w/2,b,z),xyz(a+w/2,b,top),xyz(a-w/2,b,top)],c);
     let n=Math.min(12,Math.max(1,Math.round(L/Math.max(.068,h*.52))));
     if(n>2&&n%2===0)n--;
     let span=L/n,r=Math.min(h*.155,span*.275);
     for(let q=0;q<n;q++){
       let a=(q+.5)*span,door=q===(n-1)/2&&L>.4;
       let sill=h*(door?.038:.235);
       panel(a,-.003,sill-.002,2*r+.009,h*.748,milk);
       panel(a,-.004,sill,2*r,h*.7,door?'574739':glass);
       panel(a,-.005,sill,r*.116,h*.701,pine);
       panel(a,-.005,h*.557,2*r,h*.592,pine);
       if(n>4&&q===1){
          let c=xyz(a,inset*.49,h+inset*.32);
          box(c[0],c[1],c[2]-.031,.025,.025,.097,'945135');
          box(c[0],c[1],c[2]+.057,.032,.032,.012,milk)
       }
     }
     const ribCount=Math.ceil(L/.045);
     for(let q=1;q<ribCount;q++){
       const a=q/ribCount;
       const f=(w,z)=>at(i,w,z).map((x,k)=>x+(at(j,w,z)[k]-x)*a);
       const left=f(-e,h+.001),right=f(inset,height+.001),shift=a=>[a[0]+u*.004,a[1]+t*.004,a[2]];
       face([left,shift(left),shift(right),right],seam)
     }
     if(data[2]!==false&&i===main&&L>.32&&h>.07){
       const mid=L*.5,w=Math.min(.083,h*.47);
       const z=h+.032;
       const ring=(r,up)=>[[-1,-1],[1,-1],[1,1],[-1,1]].map(([s,k])=>xyz(mid+s*w*r,.025+k*w*r,up));
       body([ring(.93,.025),ring(.93,z+.106)],'ebbd8b');
       body([ring(1.05,z+.098),ring(1.05,z+.109)],milk);
       body([ring(1.12,z+.109),ring(.08,z+.201)],'365a59');
       body([ring(.075,z+.196),ring(.044,z+.232)],'d99e52');
       const clock=(r,d,c)=>face(Array.from({length:20},(_,j)=>xyz(mid+Math.sin(j*pi/10)*r,d,z+.047+Math.cos(j*pi/10)*r)),c);
       let out=.025-.93*w;
       clock(w*.65,out-.003,iron);clock(w*.534,out-.005,milk);
       rod(xyz(mid,out-.008,z+.047),xyz(mid+.012,out-.008,z+.069),.003,iron,4);
       rod(xyz(mid,out-.008,z+.047),xyz(mid-.019,out-.008,z+.052),.003,iron,4);
       panel(mid,out-.004,.012,w*.91,h*.69,glass);
     }
     if(L>.38){
       const out=Math.min(h*.31,.042),s=L*.08,z=h*.78;
       face([xyz(s,-.002,z),xyz(L-s,-.002,z),xyz(L-s,-out,z-.018),xyz(s,-out,z-.018)],'365c5d');
       panel(L*.5,-out,z-.029,L-2*s,z-.017,'253e49');
       for(let q=0;q<=4;q++){
          const a=s+(L-2*s)*q/4;rod(xyz(a,-out,0),xyz(a,-out,z-.021),.0037,iron,4)
       }
     }
   }
   return true
 }
 return false
}

// The long, street-facing edge is the local x axis. Roofs, doorways and glazing
// use that same frame even when a drawing is rotated or supplied clockwise.
function finishPavilion22(plan,h,style,face,body,rod){
 const sea=style==='wave',tau=2*Math.PI,N=plan.length,next=i=>(i+1)%N;
 const signed=plan.reduce((s,[x,y],i)=>s+x*plan[next(i)][1]-y*plan[next(i)][0],0);
 if(Math.abs(signed)<1e-5||h<.001)return false;
 const p=signed<0?plan.slice().reverse():plan;
 const cross=([x,y],[a,b],[u,v])=>(a-x)*(v-y)-(b-y)*(u-x);
 const bounds=(a,b,c,d)=>Math.max(Math.min(a,b),Math.min(c,d))<=Math.min(Math.max(a,b),Math.max(c,d));
 let front=0,best=-1,perimeter=0;
 for(let i=0;i<N;i++){
   const A=p[i],B=p[next(i)],dx=B[0]-A[0],dy=B[1]-A[1],l=Math.hypot(dx,dy);
   if(l<=.001)return false;
   perimeter+=l;
   const score=l-.72*dx;
   if(score>best){front=i;best=score}
   for(let j=i+1;j<N;j++){
     if(j===next(i)||i===next(j))continue;
     const C=p[j],D=p[next(j)];
     if(bounds(A[0],B[0],C[0],D[0])&&bounds(A[1],B[1],C[1],D[1])&&
        cross(A,B,C)*cross(A,B,D)<=0&&cross(C,D,A)*cross(C,D,B)<=0)return false
   }
 }
 const [ox,oy]=p[front],[X,Y]=p[next(front)],L=Math.hypot(X-ox,Y-oy),u=(X-ox)/L,v=(Y-oy)/L;
 const world=(x,y,z)=>[ox+x*u-y*v,oy+x*v+y*u,z];
 const q=p.map(([x,y])=>[(x-ox)*u+(y-oy)*v,(y-oy)*u-(x-ox)*v]);
 q[front]=[0,0];q[next(front)]=[L,0];
 const edges=q.map(([x,y],i)=>{
   const [a,b]=q[next(i)],l=Math.hypot(a-x,b-y);
   return {x,y,a,b,l,at:(t,d,z)=>world(x+(t*(a-x)+d*(b-y))/l,y+(t*(b-y)-d*(a-x))/l,z)}
 });
 const xs=q.map(a=>a[0]),ys=q.map(a=>a[1]),x0=Math.min(...xs),y0=Math.min(...ys);
 const width=Math.max(...xs)-x0,depth=Math.max(...ys)-y0;
 if(Math.min(width,depth)<.003)return false;
 const s=Math.min(1,width,h/.13,depth/.22),ice='f7fcf3',sand='f6e3be',stone='ddbc8e';
 const gold='f49b44',bronze='b95b29',ink='203e59',teal='147489';
 const unique=a=>a.sort((a,b)=>a-b).filter((x,i)=>!i||x-a[i-1]>1e-9);
 // Clip a ruled roof to the whole drawing. The even-odd spans leave courtyards
 // and re-entrant corners empty. A vertex on a slice can collapse a quad end.
 const strip=(a,b,c,d,color)=>{
   const dist=(p,q)=>Math.abs(p[0]-q[0])+Math.abs(p[1]-q[1])+Math.abs(p[2]-q[2]);
   if(dist(a,d)<1e-9)face([a,b,c],color);
   else if(dist(b,c)<1e-9)face([a,b,d],color);
   else face([a,b,c,d],color)
 };
 const lift=Math.min(width*.18,depth*.39,h*1.06);
 const peaks=[[0,.27,.58],[.27,.71,1],[.71,1,.72]];
 function wave(t){
   const [a,b,k]=peaks.find(r=>t<=r[1]+1e-9)||peaks[2],f=Math.max(0,Math.min(1,(t-a)/(b-a)));
   return h+lift*k*4*f*(1-f)*(1.16-.32*f)
 }
 // Limit work even on a sawtooth outline which crosses each roof slice many times.
 let cuts=[x0,x0+width],crossings=0;
 if(sea)for(const n of [10,8,6,4,3]){
   cuts=[x0,...peaks.flatMap(([a,b])=>Array.from({length:n},(_,i)=>x0+width*(a+(b-a)*(i+1)/n)))];
   crossings=edges.reduce((k,e)=>k+cuts.filter(t=>t>Math.min(e.x,e.a)&&t<Math.max(e.x,e.a)).length,0);
   if(crossings<=108)break
 }
 const heights=cuts.map(x=>sea?wave((x-x0)/width):h);
 function roof(x){
   if(!sea)return h;
   const i=cuts.findIndex(t=>t>=x);
   if(i<1)return h;
   return heights[i-1]+(heights[i]-heights[i-1])*(x-cuts[i-1])/(cuts[i]-cuts[i-1])
 }
 const slices=unique([...xs,...cuts]),seeds=[];
 for(let k=1;k<slices.length;k++){
   const a=slices[k-1],b=slices[k],m=(a+b)*.5,t=(m-x0)/width;
   const spans=edges.filter(e=>(e.x>m)!==(e.a>m)).map(e=>x=>e.y+(x-e.x)*(e.b-e.y)/(e.a-e.x)).sort((r,z)=>r(m)-z(m));
   const color=!sea?'56748c':t<.27?'2195b5':t<.71?'337db6':'26a6b9';
   for(let j=1;j<spans.length;j+=2){
     if(!sea)seeds.push([m,(spans[j-1](m)+spans[j](m))/2]);
     const point=(x,n)=>world(x,spans[n](x),roof(x));
     strip(point(a,j-1),point(b,j-1),point(b,j),point(a,j),color)
   }
 }
 // The plinth and the main curtain wall remain on the original survey line.
 const pitch=Math.max(s*(sea?.084:.103),perimeter/34);
 for(let i=0;i<N;i++){
   const {x,a,l,at}=edges[i],frontage=i===front;
   const panel=(A,B,d,b,t,c)=>face([at(A,d,b),at(B,d,b),at(B,d,t),at(A,d,t)],c);
   panel(0,l,0,0,h*.085,sea?'244e6c':'876a59');
   panel(0,l,0,h*.085,h*.14,sea?ice:stone);
   if(sea){
     const marks=unique([0,l,...cuts.filter(z=>z>Math.min(x,a)+1e-8&&z<Math.max(x,a)-1e-8).map(z=>l*(z-x)/(a-x))]);
     for(let k=1;k<marks.length;k++){
       const A=marks[k-1],B=marks[k],za=roof(x+A*(a-x)/l),zb=roof(x+B*(a-x)/l);
       const line=(z1,z2,t1,t2,c)=>face([at(A,0,z1),at(B,0,z2),at(B,0,t2),at(A,0,t1)],c);
       const reflection=z=>h*.73+(z-.034*s-h*.73)*.59;
       line(h*.73,h*.73,reflection(za),reflection(zb),'4bbfbe');
       line(reflection(za),reflection(zb),za-.034*s,zb-.034*s,'319eae');
       line(za-.034*s,zb-.034*s,za-.024*s,zb-.024*s,'19567c');
       line(za-.024*s,zb-.024*s,za,zb,ice)
     }
     panel(0,l,.0015*s,h*.703,h*.748,'236684');
   }else{
     panel(0,l,0,h*.14,h*.831,sand);
     panel(0,l,0,h*.831,h*.885,stone);
     panel(0,l,0,h*.885,h*.954,ink);
     panel(0,l,0,h*.954,h,gold);
     const w=Math.min(.011*s,l*.1);
     face([at(0,0,h+.001*s),at(l,0,h+.001*s),at(l-w,-w,h),at(w,-w,h)],'acc3cc')
   }
   const n=Math.max(1,Math.round(l/pitch)),b=l/n;
   for(let j=0;j<n;j++){
     const A=j*b,B=A+b,M=(A+B)/2;
     if(sea){
       const tint=['188b9f','249dad','37afb0','168ea8'][(i+j)%4];
       panel(A,B,0,h*.14,h*.73,tint);
       face([at(A,.0006*s,h*.43),at(B,.0006*s,h*.61),at(B,.0006*s,h*.72),at(A,.0006*s,h*.72)],j%2?'58c6c6':'70d9cd');
       panel(A,B,.001*s,h*.35,h*.383,'237792');
       const w=Math.min(b*.09,.006*s),E=A+2*w,Z=m=>roof(x+m*(a-x)/l)-.023*s;
       face([at(A,.005*s,h*.088),at(E,.005*s,h*.088),at(E,.005*s,Z(E)),at(A,.005*s,Z(A))],ice);
       for(const m of [A,E])face([at(m,0,h*.088),at(m,.005*s,h*.088),at(m,.005*s,Z(m)),at(m,0,Z(m))],'c8e1de');
       face([at(A,0,Z(A)),at(A,.005*s,Z(A)),at(E,.005*s,Z(E)),at(E,0,Z(E))],ice);
       if(b>.05*s)panel(M-.0018*s,M+.0018*s,.002*s,h*.14,Z(M),'9de2d9')
     }else{
       if(frontage&&Math.abs(M-l*.5)<Math.min(l*.22,.124*s))continue;
       const w=b*.32;
       panel(M-w-b*.046,M+w+b*.046,.001*s,h*.156,h*.812,stone);
       panel(M-w,M+w,.002*s,h*.181,h*.787,ink);
       panel(M-w*.89,M+w*.89,.003*s,h*.215,h*.755,j%2?'40889a':'4d99a5');
       face([at(M-w*.89,.0035*s,h*.344),at(M+w*.89,.0035*s,h*.514),
         at(M+w*.89,.0035*s,h*.755),at(M-w*.89,.0035*s,h*.755)],'71b7ba');
       panel(M-w*.9,M+w*.9,.004*s,h*.574,h*.609,ink);
       panel(M-b*.023,M+b*.023,.004*s,h*.191,h*.776,ink);
       panel(M-w*1.17,M+w*1.17,.005*s,h*.152,h*.206,'fff2d6')
     }
   }
 }
 if(sea){
   // Raised white curved ribs are clipped against the same polygon in the other direction.
   for(const f of N>12||crossings>84?[.28,.69]:[.16,.51,.84]){
     const y=y0+f*depth,w=.006*s;
     // Trim both edges of each rib where a diagonal façade cuts across it.
     const rowAt=t=>edges.filter(e=>(e.y>t)!==(e.b>t)).map(e=>e.x+(t-e.y)*(e.a-e.x)/(e.b-e.y)).sort((a,b)=>a-b);
     const rows=[rowAt(y-w),rowAt(y),rowAt(y+w)];
     const ends=unique(rows.flat());
     for(let j=1;j<ends.length;j++){
       const left=ends[j-1],right=ends[j],mid=(left+right)/2;
       if(!rows.every(r=>r.filter(x=>x<mid).length%2))continue;
       if(right-left<w)continue;
       const row=unique([left,...cuts.filter(x=>x>left&&x<right),right]);
       for(let k=1;k<row.length;k++){
         const A=row[k-1],B=row[k],pt=(x,d,z)=>world(x,y+w*d,roof(x)+z*s);
         face([pt(A,-1,.009),pt(B,-1,.009),pt(B,1,.009),pt(A,1,.009)],ice);
         for(const side of [-1,1])face([pt(A,side,0),pt(B,side,0),pt(B,side,.009),pt(A,side,.009)],'c1e8eb')
       }
       for(const x of [left,right]){
         const cap=(sign,z)=>world(x,y+sign*w,roof(x)+z*s);
         face([cap(-1,0),cap(1,0),cap(1,.009),cap(-1,.009)],ice)
       }
     }
   }
 }else{
   // Fit the dome and a smaller bank of skylights to disjoint interior disks.
   function fit(first){
     let best=-Infinity,cx,cy,r;
     const tryPoint=(x,y)=>{
       let inside=false,d=first?Math.hypot(x-first.x,y-first.y)-first.r:Infinity;
       for(const e of edges){
         const u=e.a-e.x,v=e.b-e.y;
         if((e.y>y)!==(e.b>y)&&x<e.x+(y-e.y)*u/v)inside=!inside;
         const t=Math.max(0,Math.min(1,((x-e.x)*u+(y-e.y)*v)/(e.l*e.l)));
         d=Math.min(d,Math.hypot(x-e.x-u*t,y-e.y-v*t))
       }
       const score=d-.032*Math.hypot(x-x0-width*.61,y-y0-depth*.5);
       if(inside&&d>0&&score>best){best=score;cx=x;cy=y;r=d}
     };
     for(const [x,y]of seeds)tryPoint(x,y);
     for(let i=1;i<24;i++)for(let j=1;j<24;j++)tryPoint(x0+i*width/24,y0+j*depth/24);
     if(r)for(let step=1/48;step>1/1800;step*=.5){
       const a=cx,b=cy;
       for(let i=-1;i<=1;i++)for(let j=-1;j<=1;j++)tryPoint(a+i*width*step,b+j*depth*step)
     }
     return r?{x:cx,y:cy,r}:null
   }
   const core=fit();
   if(core){
     const r=core.r*.899,z=h+r*.283;
     const polar=(i,R,H)=>world(core.x+Math.cos(i*tau/32)*r*R,core.y+Math.sin(i*tau/32)*r*R,h+H*r);
     for(let i=0;i<32;i++){
       const belt=(a,b,c,d,col)=>face([polar(i,a,b),polar(i+1,a,b),polar(i+1,c,d),polar(i,c,d)],col);
       belt(1.102,0,1.079,.056,ink);
       belt(1.079,.056,1.022,.077,gold);
       belt(1.022,.077,1.022,.188,i%3?'307589':'459bab');
       face([polar(i,1.024,.077),polar(i+.13,1.024,.077),polar(i+.13,1.024,.188),polar(i,1.024,.188)],ink);
       belt(1.022,.188,1.088,.201,bronze);
       belt(1.088,.201,1.088,.283,'df7131');
       belt(1.088,.283,.95,.283,'ffc16b')
     }
     // Two fluted half-shells, separated by a continuous observatory slit.
     const axis=(a,b,c)=>world(core.x+r*(.8*a-.6*b),core.y+r*(-.6*a-.8*b),z+r*c);
     const shell=(side,i,j,R=1)=>{
       const a=i*tau/32,b=j*tau/24;
       return axis(side*(.13+.87*R*Math.sin(a)*Math.cos(b)),R*Math.cos(a)*Math.cos(b),.89*R*Math.sin(b))
     };
     const arcs=[0];
     for(let i=1;i<16;i++)arcs.push(...(i%2?[i]:[i-.112,i,i+.112]));
     arcs.push(16);
     for(const side of [-1,1]){
       for(let i=1;i<arcs.length;i++)for(let j=0;j<6;j++){
         const a=arcs[i-1],b=arcs[i],panel=['739ab5','6287a5','85aac1','5f87a3'][Math.floor((a+b)/4)%4];
         const pt=(t,k)=>shell(side,t,k,t>0&&t<16&&t%2===0&&k!==6?1.014:1);
         strip(pt(a,j),pt(a,j+1),pt(b,j+1),pt(b,j),b-a<.2?'c3d9de':panel)
       }
     }
     for(let j=0;j<12;j++){
       const at=(x,i,k)=>axis(x,Math.cos(i*tau/24)*k,.89*Math.sin(i*tau/24)*k);
       const arch=(x,a,y,b,c)=>face([at(x,j,a),at(y,j,b),at(y,j+1,b),at(x,j+1,a)],c);
       arch(-.13,.98,.13,.98,'162f45');
       for(const m of [-1,1]){
         arch(.124*m,.98,.124*m,1.045,bronze);
         arch(.124*m,1.045,.19*m,1.045,'ffdda0');
         arch(.19*m,1.045,.19*m,.98,ink)
       }
     }
     const tube=t=>axis(0,.788*t,.62*t);
     for(const [A,B,R,C]of [[.77,1.29,.113,ink],[1.07,1.30,.132,'b2d4dd'],[1.28,1.383,.156,gold],[1.38,1.392,.13,ink],[1.391,1.398,.084,teal]])rod(tube(A),tube(B),R*r,C,10);
     const wing=fit(core);
     if(wing&&wing.r>.055*s){
       const size=Math.min(wing.r,.175*s),pt=(a,b,c)=>world(wing.x+a*size,wing.y+b*size,h+c*size);
       const ring=c=>[pt(-.83,-.43,c),pt(.83,-.43,c),pt(.83,.43,c),pt(-.83,.43,c)];
       body([ring(0),ring(.098)],ink,'c3d9de');
       for(let i=-2;i<=2;i++)for(let j=-1;j<=1;j+=2){
         const a=i*.32;
         face([pt(a-.14,j*.386,.1),pt(a+.14,j*.386,.1),pt(a+.14,j*.028,.1),pt(a-.14,j*.028,.1)],j<0?'356379':'539da7')
       }
     }
   }
 }
 // Projecting glass lobby. Its span and molding thickness shrink on short façades.
 const at=edges[front].at,mid=L*.5,w=Math.min(L*.265,s*.146),d=Math.min(.048*s,w*.38);
 const point=(x,y,z)=>at(mid+x*w,y*d,z*h);
 const pane=(a,b,y,z,t,c)=>face([point(a,y,z),point(b,y,z),point(b,y,t),point(a,y,t)],c);
 const solid=(a,b,y,Y,z,t,c,cap=c)=>{
   const row=k=>[point(a,Y,k),point(b,Y,k),point(b,y,k),point(a,y,k)];
   body([row(z),row(t)],c,cap)
 };
 for(let k=0;k<3;k++){
   const a=1.09-.042*k;
   solid(-a,a,0,1.31-.23*k,k*.026,(k+1)*.026,sea?'7597ad':'ac8665',sea?ice:sand)
 }
 solid(-.855,.855,0,.56,.078,sea?.794:1.02,ink);
 for(let j=-3;j<3;j++){
   const x=j*.28,door=j===-1||j===0,top=sea?.762:.965;
   pane(x+.017,x+.263,.575,.084,top,door?'185977':sea?'44beb9':'408fa4');
   face([point(x+.017,.582,.331),point(x+.263,.582,.456),point(x+.263,.582,top),point(x+.017,.582,top)],
     door?'26778e':sea?'8be0d4':'78bfc2')
 }
 pane(-.84,.84,.589,.461,.503,ink);
 pane(-.84,.84,.589,.71,.745,ink);
 for(const m of [-1,1]){
   const x=m*.91;
   solid(x-.068,x+.068,0,.79,.078,sea?.752:1.08,sea?ice:sand);
   pane(m*.078-.012,m*.078+.012,.59,.194,.327,'ffd17b');
   // Low stone planters sit inside the canopy's projection.
   const a=m*1.446,cap=sea?ice:sand;
   solid(a-.298,a+.298,.14,.82,0,.133,sea?'82a7b9':'bc9271');
   solid(a-.319,a+.319,.108,.854,.133,.17,cap,'634a38');
   const hedge=(r,z)=>[[-1,-.32],[1,-.32],[1,.32],[-1,.32]].map(([i,j])=>point(a+.272*i*r,.48+j*r,z));
   body([hedge(.93,.17),hedge(1,.231),hedge(.78,.293)],'43835b','87b750')
 }
 if(sea){
   for(let j=0;j<12;j++){
     const a=(j-6)/5,b=(j-5)/5,top=x=>.755+.193*(1-x*x/1.44);
     const pt=(x,y,dz)=>point(x,y,top(x)+dz);
     face([pt(a,.21,0),pt(b,.21,0),pt(b,1.23,0),pt(a,1.23,0)],'207cb3');
     face([pt(a,1.23,0),pt(b,1.23,0),pt(b,1.23,-.094),pt(a,1.23,-.094)],ice);
     face([pt(a,1.235,-.094),pt(b,1.235,-.094),pt(b,1.235,-.133),pt(a,1.235,-.133)],gold)
   }
   for(const m of [-1,1])rod(point(m*.78,.95,.051),point(m*1.09,1.08,.716),w*.044,ice,6)
 }else{
   solid(-1.11,1.11,0,.87,1.016,1.091,bronze,gold);
   solid(-1.14,1.14,.35,1.28,.683,.741,ink,teal);
   solid(-1.15,1.15,1.22,1.29,.671,.746,gold);
   for(const m of [-1,1])solid(.735*m-.035,.735*m+.035,.978,1.131,.05,.685,stone)
 }
 return true
}
