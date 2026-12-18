function compile(g,type,src){
 const s=g.createShader(type);g.shaderSource(s,src);g.compileShader(s);
 if(!g.getShaderParameter(s,g.COMPILE_STATUS))throw Error(g.getShaderInfoLog(s));
 return s
}
function hardware(g){
 if(T.BYTES_PER_ELEMENT===4&&!g.getExtension('OES_element_index_uint'))throw Error('Use CPU for this grid');
 const elementType=T.BYTES_PER_ELEMENT===4?g.UNSIGNED_INT:g.UNSIGNED_SHORT;
 const pg=g.createProgram();

 g.attachShader(pg,compile(g,g.VERTEX_SHADER,
 'attribute vec3 p;attribute vec2 tc;varying vec2 uv;uniform vec4 rot,view,geo,dim;uniform float rim;void main(){'+
 'float u=p.x*rot.x-p.z*rot.y;float z=p.x*rot.y+p.z*rot.x;float h=tc.y<0.?geo.x:(p.y-geo.y)*geo.z;float v=h*rot.z-z*rot.w;'+
 'gl_Position=vec4((u-view.x)*dim.x+view.z,(v-view.y)*dim.y+view.w,-(z*rot.z+h*rot.w)*geo.w,1.);uv=rim>.5?vec2(tc.x,step(0.,tc.y)):tc;}'));
 g.attachShader(pg,compile(g,g.FRAGMENT_SHADER,
 (roadGrad?'#extension GL_OES_standard_derivatives : enable\n':'')+'precision highp float;varying vec2 uv;uniform vec2 groundPx;uniform sampler2D im,sh,street,nearby;uniform vec4 baseST,nearST,mixRoad;uniform float rim,lit,transport;void main(){if(rim>0.5){float v=clamp(uv.y,0.,1.);float grain=0.011*sin(45.*v+3.*sin(uv.x*6.));gl_FragColor=vec4(mix(vec3(.29,.37,.48),vec3(.69,.73,.79),pow(v,.64))+grain,1.);}else{vec3 c=texture2D(im,uv).rgb;float f=texture2D(sh,uv).r/0.793;c*=mix(1.,f,lit);vec2 a=uv*baseST.xy+baseST.zw;vec4 z=texture2D(street,a);vec2 b=uv*nearST.xy+nearST.zw;if(mixRoad.w>.5){vec4 tileInk=texture2D(nearby,b);z=min(b.x,b.y)>=0.&&max(b.x,b.y)<=1.?tileInk:mix(vec4(0.,0.,0.,1.),z,2.-mixRoad.w);}'+(roadGrad?'vec2 fp=fwidth(uv)*groundPx;z=mix(z,vec4(0.,0.,0.,1.),smoothstep(24.,48.,max(fp.x,fp.y)));':'')+'c=mix(c,vec3(.34,.41,.49),z.b*mixRoad.z);c=mix(c,vec3(.085,.10,.128),max(max(z.r*mixRoad.x,z.g*mixRoad.y),(1.-z.a)*transport));gl_FragColor=vec4(c,1.);}}'));

 g.linkProgram(pg);if(!g.getProgramParameter(pg,g.LINK_STATUS))throw Error('Shader link');
 g.useProgram(pg);g.enable(g.DEPTH_TEST);g.depthFunc(g.LEQUAL);
 const A=g.createBuffer();g.bindBuffer(g.ARRAY_BUFFER,A);g.bufferData(g.ARRAY_BUFFER,V,g.STATIC_DRAW);
 for(const [id,dim,offset] of [['p',3,0],['tc',2,12]]){
  const loc=g.getAttribLocation(pg,id);g.enableVertexAttribArray(loc);g.vertexAttribPointer(loc,dim,g.FLOAT,false,20,offset)
 }
 let ib=[T,B].map(t=>{let b=g.createBuffer();g.bindBuffer(g.ELEMENT_ARRAY_BUFFER,b);g.bufferData(g.ELEMENT_ARRAY_BUFFER,t,g.STATIC_DRAW);return b});
 const idxFast=nx*ny>104000?movingGrid(Math.ceil(Math.max(nx,ny)/290)).map(ids=>{
    const ibo=g.createBuffer();
    g.bindBuffer(g.ELEMENT_ARRAY_BUFFER,ibo);g.bufferData(g.ELEMENT_ARRAY_BUFFER,ids,g.STATIC_DRAW);
    return {ibo,n:ids.length}
 }):null;
 const texture=surfaces(im=>{
  let t=g.createTexture();g.bindTexture(g.TEXTURE_2D,t);
  for(let b of [g.TEXTURE_WRAP_S,g.TEXTURE_WRAP_T])g.texParameteri(g.TEXTURE_2D,b,g.CLAMP_TO_EDGE);
  for(let b of [g.TEXTURE_MIN_FILTER,g.TEXTURE_MAG_FILTER])g.texParameteri(g.TEXTURE_2D,b,g.LINEAR);
  g.texImage2D(g.TEXTURE_2D,0,g.RGBA,g.RGBA,g.UNSIGNED_BYTE,im);
  const ext=g.getExtension('EXT_texture_filter_anisotropic');if(ext)g.texParameterf(g.TEXTURE_2D,ext.TEXTURE_MAX_ANISOTROPY_EXT,Math.min(4,g.getParameter(ext.MAX_TEXTURE_MAX_ANISOTROPY_EXT)));
  return t
 },t=>g.deleteTexture(t));
 const loc=id=>g.getUniformLocation(pg,id);
 g.uniform1i(loc('im'),0);g.uniform1i(loc('sh'),1);
 g.activeTexture(g.TEXTURE1);g.bindTexture(g.TEXTURE_2D,texture(3));g.activeTexture(g.TEXTURE0);
 const ground=annotations.scene.drape,slots=[];
 const uniform={p:loc('groundPx'),b:loc('baseST'),d:loc('nearST'),m:loc('mixRoad'),t:loc('transport')};
 function bindGround(unit,v){
   let q=slots[unit];
   if(!q){
    q=slots[unit]={tex:g.createTexture(),gen:-1};g.uniform1i(loc(unit===2?'street':'nearby'),unit);
    g.activeTexture(g.TEXTURE0+unit);g.bindTexture(g.TEXTURE_2D,q.tex);
    for(const k of [g.TEXTURE_MIN_FILTER,g.TEXTURE_MAG_FILTER])g.texParameteri(g.TEXTURE_2D,k,g.LINEAR);
    for(const k of [g.TEXTURE_WRAP_S,g.TEXTURE_WRAP_T])g.texParameteri(g.TEXTURE_2D,k,g.CLAMP_TO_EDGE)
   }
   if(v?.gen!==q.gen){
    g.activeTexture(g.TEXTURE0+unit);g.bindTexture(g.TEXTURE_2D,q.tex);q.gen=v?.gen;
    if(!v)g.texImage2D(g.TEXTURE_2D,0,g.RGBA,1,1,0,g.RGBA,g.UNSIGNED_BYTE,new Uint8Array([0,0,0,255]));
    else{
      const raw=new Uint8Array(v.data.buffer,v.data.byteOffset,v.data.byteLength);
      if(q.n===v.N)g.texSubImage2D(g.TEXTURE_2D,0,0,0,v.N,v.N,g.RGBA,g.UNSIGNED_BYTE,raw);
      else g.texImage2D(g.TEXTURE_2D,0,g.RGBA,v.N,v.N,0,g.RGBA,g.UNSIGNED_BYTE,raw);
      g.generateMipmap(g.TEXTURE_2D);
      g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MIN_FILTER,g.LINEAR_MIPMAP_LINEAR);
      const extension=g.getExtension('EXT_texture_filter_anisotropic');
      if(extension)g.texParameterf(g.TEXTURE_2D,extension.TEXTURE_MAX_ANISOTROPY_EXT,Math.min(2,g.getParameter(extension.MAX_TEXTURE_MAX_ANISOTROPY_EXT)));
      q.n=v.N
    }
    g.activeTexture(g.TEXTURE0)
   }
 }
 const mainGround=ground.current();
 bindGround(2,mainGround?.b);bindGround(3,null);
 if(mainGround)g.uniform4fv(uniform.b,mainGround.b.uv);
 return ()=>{
  g.viewport(0,0,W,H);const overlay=ground.current();
  if(overlay){
   if(overlay.local){bindGround(3,overlay.v);g.uniform4fv(uniform.d,overlay.v.uv)}
   if(roadGrad){const px=viewUnits*scale*W/innerWidth;g.uniform2f(uniform.p,D.size[0]*px,D.size[1]*px)}
   g.uniform4fv(uniform.m,overlay.mode);g.uniform1f(uniform.t,overlay.transit)
  }
  g.clearColor(0,0,0,0);g.clear(g.COLOR_BUFFER_BIT|g.DEPTH_BUFFER_BIT);
  g.bindTexture(g.TEXTURE_2D,texture(kind));g.uniform1f(loc('lit'),kind===0?relief*(D.light??.84):kind===paperIndex?.26*relief:0);
  for(const key in cameraParams)g.uniform4fv(loc(key),cameraParams[key]);
  for(const [j,tr] of [[0,T],[1,B]]){
   if(j&&relief<.001)break;

   g.uniform1f(loc('rim'),j);
   const quick=idxFast&&moving()&&scale<3.5;
   g.bindBuffer(g.ELEMENT_ARRAY_BUFFER,quick?idxFast[j].ibo:ib[j]);g.drawElements(g.TRIANGLES,quick?idxFast[j].n:tr.length,elementType,0)
  }
 }
}
// WebGL-free depth-buffer rasterizer. Keep the original mesh and projection.
// The top and cut faces must use exactly the same boundary samples in motion.
// Typed arrays avoid duplicating an intermediate JS array for a national DEM.
