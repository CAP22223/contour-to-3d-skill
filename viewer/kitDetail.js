// Full-only local geometry. The outer wall uses the exact source ring.
// Fall back to the existing roof if an inset cannot preserve its topology.
function planFacade45(path,h,role,tint,face,body){
 const p=path.slice(),N=p.length;
 const turn=(a,b,c)=>(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]);
 const area=p.reduce((s,a,i)=>s+turn([0,0],a,p[(i+1)%N]),0);
 if(Math.abs(area)<.03||h<.054)return false;
 if(area<0)p.reverse();
 const next=i=>(i+1)%N;
 const edge=p.map(([x,y],i)=>{const [u,v]=p[next(i)],L=Math.hypot(u-x,v-y);return [(u-x)/L,(v-y)/L,L]});
 if(edge.some(e=>e[2]<.022))return false;
 const inset=p.map((a,i)=>{
   const [u,v]=edge[i],[x,y]=edge[(i+N-1)%N],d=1+u*x+v*y;
   return [-(v+y)/d,(u+x)/d]
 });
 if(inset.some(([x,y])=>!(Math.hypot(x,y)<2.3)))return false;
 const rim=Math.min(.009,h*.06,Math.min(...edge.map(q=>q[2]))*.16);
 const corner=(i,d,z)=>[p[i][0]+d*inset[i][0],p[i][1]+d*inset[i][1],z];
 const terrace=p.map((a,i)=>corner(i,rim,h));
 const cap=[],ring=terrace.slice();
 while(ring.length>2){
   const n=ring.length;
   let found=false;
   for(let i=0;i<n;i++){
     const a=ring[(i+n-1)%n],b=ring[i],c=ring[(i+1)%n];
     if(turn(a,b,c)<1e-7||ring.some(z=>z!==a&&z!==b&&z!==c&&turn(a,b,z)>=-1e-8&&turn(b,c,z)>=-1e-8&&turn(c,a,z)>=-1e-8))continue;
     cap.push([a,b,c]);ring.splice(i,1);found=true;break
   }
   if(!found)return false
 }
 const dorm=role==='plan-residence',hall=role==='plan-hall',school=role==='plan-academic';
 const wall=hall?'e3e6db':dorm?'edd4ae':school?'f2ddba':'e9dcc2';
 const panel=dorm?'ac6245':school?'9f5036':tint==='绿'?'3d7565':tint==='灰'?'647784':'355976';
 const top=dorm?'b8694a':school?'cd8e64':tint==='绿'?'629382':tint==='灰'?'9a9e9d':'708b9d';
 const ivory='f6ecda',slate='465662',windowBlue='3b5561',aqua='63889a';
 const band=(d,z,u,v,color)=>{for(let i=0;i<N;i++){let j=next(i);face([corner(i,d,z),corner(j,d,z),corner(j,u,v),corner(i,u,v)],color)}};
 const e=rim*.6;
 band(0,0,0,h*.105,'80786a');band(0,h*.105,0,h,wall);
 band(-e,h*.93,-e,h*.977,panel);
 band(-e,h*.977,-e,h+e,ivory);
 band(-e,h+e,rim,h+e,ivory);band(rim,h+e,rim,h,slate);
 for(const tri of cap)face(tri,top);
 const front=edge.reduce((m,a,i)=>a[2]*(1-.62*a[0])>edge[m][2]*(1-.62*edge[m][0])?i:m,0);
 const floors=hall?1:h<.12?2:dorm&&h>.175?4:3;
 for(let i=0;i<N;i++){
  const [x,y]=p[i],[u,v,L]=edge[i];
  if(L<.047)continue;
  const pt=(along,out,z)=>[x+along*u+v*out,y+along*v-u*out,z];
  const quad=(l,r,d,lo,hi,color)=>face([pt(l,d,lo),pt(r,d,lo),pt(r,d,hi),pt(l,d,hi)],color);
  const slab=(l,r,d0,d1,z,z1,color,cover)=>body([z,z1].map(t=>[pt(l,d1,t),pt(r,d1,t),pt(r,d0,t),pt(l,d0,t)]),color,cover);
  const bays=Math.min(12,Math.max(1,Math.floor(L/(dorm?.096:.118))));
  const span=L/bays, step=.805*h/floors;
  for(let j=0;j<floors;j++){
   const z=h*.10+step*j;
   const H=z+step*.83;
   quad(span*.15,L-span*.15,.001,z+step*.18,H,windowBlue);
   for(let k=0;k<bays;k++){
    const a=span*k;
    quad(a+span*.24,a+span*.78,.002,z+step*.26,H-.004,(k+j)%3===0?'426881':aqua);
    if(k)quad(a-span*.075,a+span*.075,.003,z+step*.15,H+.001,dorm?wall:ivory)
   }
   if(j>0&&L>.12)quad(.003,L-.003,.003,z-.003,z+.002,panel)
  }
  if(i===front&&L>.22){
   const mid=L*.5,r=Math.min(L*.18,.081),z=Math.min(h*.74,Math.max(.057,step*1.1));
   quad(mid-r,mid+r,.004,.002,z,windowBlue);
   for(let k=-1;k<=1;k++)quad(mid+r*(k*.6-.25),mid+r*(k*.6+.25),.005,.004,z*.92,aqua);
   slab(mid-r*1.33,mid+r*1.33,0,.046,.002,.009,'978c7d','e2ccad');
   slab(mid-r*1.15,mid+r*1.15,-.002,.039,z,z+.009,panel,'ffdfad');
   for(const k of [-1,1])slab(mid+k*r-.004,mid+k*r+.004,.025,.033,.005,z,ivory,ivory)
  }
 }
 // Fit a hip roof or a shallow barrel vault to an actual rectangle.
 const rect=N===4&&edge.every(([u,v],i)=>Math.abs(u*edge[next(i)][0]+v*edge[next(i)][1])<.018);
 if(rect&&(dorm||hall)){
  let f=edge.reduce((a,e,i)=>e[2]>edge[a][2]?i:a,0);
  const [u,v,L]=edge[f],b=edge[next(f)][2],rise=Math.min(h*.45,b*.21,.096);
  const r=(i,j,z)=>[p[f][0]+u*i-v*j,p[f][1]+v*i+u*j,h+e+z];
  if(dorm){
   const inset=Math.min(b*.39,L*.32);
   const shape=(i,j,z)=>[r(i,j,z),r(L-i,j,z),r(L-i,b-j,z),r(i,b-j,z)];
   body([shape(-.003,-.003,0),shape(inset,b*.48,rise)],'ac5136','7e4332');
   for(let j=1;j<9;j++)for(const t of [0,1]){
    const i=j/9,at=(dt,s)=>r((i+dt)*(L-2*inset*s)+inset*s,t*b+(t?-1:1)*(.48*b*s-.003*(1-s)),s*rise+.002);
    face([at(-.003,0),at(.003,0),at(.003,1),at(-.003,1)],'d58451')
   }
   for(const t of [.29,.71]){
    const vent=(z,d)=>[r(t*L-d,b*.37-d,z),r(t*L+d,b*.37-d,z),r(t*L+d,b*.37+d,z),r(t*L-d,b*.37+d,z)];
    body([vent(0,.023),vent(rise+.027,.023)],'ead4b8','f7e7c6');
    body([vent(rise+.027,.028),vent(rise+.035,.028)],panel,slate)
   }
  }else{
   const arch=(a,j,z=0)=>r(a,b*j/10,4*rise*j*(10-j)/100+z);
   for(let j=0;j<10;j++){
    face([arch(0,j),arch(L,j),arch(L,j+1),arch(0,j+1)],j===5||j===4?'558a9c':j%2?'a4b7b8':'acbfc2');
    for(const t of [0,L])face([r(t,b*.5,0),arch(t,j),arch(t,j+1)],'628397');
    for(let m=0;m<=7;m++){
     const a=m*(L-.012)/7;
     face([arch(a,j,.002),arch(a+.012,j,.002),arch(a+.012,j+1,.002),arch(a,j+1,.002)],ivory)
    }
   }
  }
  return true
 }
 // A roof lantern needs real clearance from all parapets, including
 // the re-entrant edges of L, U and T footprints. Fit to the largest clear disc.
 let best=.057,center;
 for(let ix=0;ix<17;ix++)for(let iy=0;iy<17;iy++){
   const x=ix/17-.47,y=iy/17-.47;
   let dist=2,inside=false;
   for(let j=0;j<N;j++){
    const [a,b]=terrace[j],[c,d]=terrace[next(j)],[u,v]=[c-a,d-b];
    if((b>y)!==(d>y)&&x<a+u*(y-b)/v)inside=!inside;
    const t=Math.max(0,Math.min(1,((x-a)*u+(y-b)*v)/(u*u+v*v||1)));
    dist=Math.min(dist,Math.hypot(x-a-t*u,y-b-t*v))
   }
   if(inside&&dist>best){best=dist;center=[x,y]}
 }
 if(center){
  const [u,v]=edge[front],s=Math.min(best,.24),[x,y]=center;
  const roof=(a,b,c)=>[x+(u*a-v*b)*s,y+(a*v+b*u)*s,h+s*c];
  const points=(a,b,c,dx=0,dy=0)=>[roof(dx-a,dy-b,c),roof(dx+a,dy-b,c),roof(dx+a,dy+b,c),roof(dx-a,dy+b,c)];
  if(school||hall){
   for(const offset of [-.31,.31]){
    body([points(.75,.22,-.01,0,offset),points(.75,.22,.115,0,offset)],ivory);
    body([points(.76,.225,.115,0,offset),points(.69,.025,.275,0,offset)],slate,aqua);
    for(let i=-3;i<=3;i++)for(let t of [-1,1]){
     const a=i*.185;
     face([roof(a-.078,offset+t*.235,.121),roof(a+.078,offset+t*.235,.121),roof(a+.078,offset+t*.022,.283),roof(a-.078,offset+t*.022,.283)],i%2?'739da9':'86b5c3')
    }
   }
  }else{
   body([points(.19,.29,0,.54,.16),points(.19,.29,.22,.54,.16)],ivory,'e4e0d6');
   for(let i=0;i<4;i++)for(let j=0;j<2;j++){
    const dx=-.66+i*.248,dy=-.27+.5*j;
    body([points(.119,.205,.002,dx,dy),points(.119,.205,.04,dx,dy)],slate,ivory);
    face(points(.105,.19,.051,dx,dy),i%2?'3d6276':'446d82')
   }
  }
 }
 return true
}
function planCypress45(cluster,kind,drum,fruit){
 for(let j=0;j<(cluster?3:1);j++){
  const x=cluster?[-1.7,1.85,.13][j]:0,y=cluster?[.4,1.35,-1.58][j]:0,h=[7.65,6.5,8.7][j];
  drum(x,y,0,.24,.17,h*.55,'654739',6);
  if(kind==='cypress'){
   drum(x,y,h*.19,.84,1.48,h*.29,'245347',7);
   drum(x,y,h*.47,1.48,.84,h*.37,'356d54',7);
   drum(x,y,h*.83,.85,.055,h*.28,'588859',7)
  }else{
   fruit(x,y,.53*h,2.17,'b16b37',.9,7);
   fruit(x-.43,y,.71*h,2.25,'de9241',.86,7);
   fruit(x+.38,y,.82*h,1.64,'edb458',.8,6)
  }
 }
 return true
}
