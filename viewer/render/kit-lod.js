// Orbit only. Shared model coordinates, stable topological components, no heading cache.
const motionShapes=new WeakMap(),groundBases=new WeakMap(),shadeV=[];
function reduceKit(m){
  if(motionShapes.has(m))return motionShapes.get(m);
  // Keep every structural triangle. The kit builder gives us the two poles
  // and the widest ring of each rounded leaf cluster. No voxel welding.
  const nodes=[],faces=[],tags=new Int32Array(m.v.length);
  function vertex(i){
    if(!tags[i])tags[i]=nodes.push(m.v[i]);
    return tags[i]-1
  }
  function add(i,j,k,tint){
    const u=vertex(i),v=vertex(j),w=vertex(k),A=nodes[u],B=nodes[v],C=nodes[w];
    const dx=B[0]-A[0],dy=B[1]-A[1],dz=B[2]-A[2],ex=C[0]-A[0],ey=C[1]-A[1],ez=C[2]-A[2];
    const X=dy*ez-dz*ey,Y=dz*ex-dx*ez,Z=dx*ey-dy*ex;
    const norm=Math.sqrt(X*X+Y*Y+Z*Z);if(norm<1e-13)return;
    const s=.8+.24*(Z<0?-1:1)*(-.63*X-.27*Y+.95*Z)/norm;
    faces.push([u,v,w,rgb(tint[0]*s+4,tint[1]*s+6,tint[2]*s+8)])
  }
  let part=0;
  for(let i=0;i<m.tris.length;i++){
    const t=m.tris[i],ring=m.blooms?.[part];
    if(!ring||ring[0]!==i){add(t[0],t[1],t[2],t[3]);continue}
    const [,pole,mid,n]=ring;part++;
    for(let j=0;j<n;j++){
      const a=mid+j,b=mid+(j+1)%n;
      add(pole,b,a,t[3]);add(pole+1,a,b,t[3])
    }
    i+=n*6-1
  }
  const low=faces.length>=6?{v:nodes,t:faces}:null;
  motionShapes.set(m,low);return low
}
function quickUnit(m,obj,p,hit,co,si,dim){
  const u=groundBases.get(obj);
  // A new position or height scale always takes the full grounding pass first.
  if(!u||u.m!==m||u.x!==p[0]||u.y!==p[1]||u.z!==p[2]||u.dim!==dim||u.angle!==obj.angle||u.c!==center||u.k!==k)return false;
  const low=reduceKit(m);if(!low)return false;
  const anchor=u.h,id=hits.push(hit)-1,paint=obj.tint&&pigment[obj.tint]?palette(pigment[obj.tint]):null;
  const rx=OX+(p[0]*cs-p[1]*sn)*F,ry=OY+((p[0]*sn+p[1]*cs)*se-anchor*ce)*G;
  const a=dim*(co*cs-si*sn),b=dim*(si*cs+co*sn);
  const xx=a*F,xy=-b*F,yx=b*se*G,yy=a*se*G,dz=ce*dim*G;
  for(let i=0;i<low.v.length;i++){
    const pt=low.v[i],x=pt[0],y=pt[1],h=pt[2];
    const vv=shadeV[i]||(shadeV[i]=[0,0,0]);
    vv[0]=rx+x*xx+y*xy;vv[1]=ry+x*yx+y*yy-h*dz;vv[2]=anchor+h*dim
  }
  if(u.drop*ce*G>.45)plinth(u,id);
  for(let i=0;i<low.t.length;i++){
    const t=low.t[i],A=shadeV[t[0]],B=shadeV[t[1]],C=shadeV[t[2]];
    if(Math.ceil(Math.min(A[1],B[1],C[1])-.5)===Math.ceil(Math.max(A[1],B[1],C[1])-.5))continue;
    const c=t[3];tri(A,B,C,paint===null?c:mix(c,paint,.66),id)
  }
  return true
}
function plinth(u,id){
  const under=rgb(102,94,85),hi=u.h,s=u.skirt;
  const a=[],b=[],c=[],d=[];
  function edge(i,p,q){
    const x=s[i],y=s[i+1],lo=s[i+2];
    p[0]=q[0]=OX+(x*cs-y*sn)*F;p[1]=OY+((x*sn+y*cs)*se-hi*ce)*G;p[2]=hi;
    q[1]=p[1]+(hi-lo)*ce*G;q[2]=lo
  }
  for(let i=0;i<s.length;i+=6){
    edge(i,a,b);edge(i+3,c,d);tri(a,b,d,under,id);tri(a,d,c,under,id)
  }
}
