"""Shared indexed surface for WebGL and glTF, in local metres, Y up."""
import json, struct
import numpy as np

def build_mesh(h,size):
    ny,nx=h.shape
    u,v=np.meshgrid(np.linspace(0,1,nx),np.linspace(0,1,ny))
    verts=np.stack([(u-.5)*size[0],h,(v-.5)*size[1],u,v],axis=-1).reshape(-1,5)
    ix=np.arange(nx*ny).reshape(ny,nx)
    a=ix[:-1,:-1].ravel()
    surface=np.column_stack([a,a+nx,a+1,a+1,a+nx,a+nx+1]).reshape(-1,3)
    edge=np.r_[ix[0,:-1],ix[:-1,-1],ix[-1,:0:-1],ix[:0:-1,0]]
    low=verts[edge].copy()
    low[:,1]=h.min()-.055*max(size)
    low[:,4]=-1
    edge2=np.arange(len(edge))+nx*ny
    ids=np.roll(edge,-1);ids2=np.roll(edge2,-1)
    sides=np.column_stack([edge,ids,edge2,ids,ids2,edge2]).reshape(-1,3)
    bottom=np.array([[edge2[0],edge2[nx-1],edge2[nx+ny-2]],[edge2[0],edge2[nx+ny-2],edge2[2*nx+ny-3]]])
    index_type="<u4" if len(verts)+len(low)>65535 else "<u2"
    return (np.vstack([verts,low]).astype("<f4"),surface.astype(index_type),np.vstack([sides,bottom]).astype(index_type))

def write_glb(path,geo,texture,source):
    verts,tri,frame=geo
    buf=bytearray()
    views=[];access=[]
    def view(b):
        buf.extend(b'\x00'*(-len(buf)%4))
        views.append(dict(buffer=0,byteOffset=len(buf),byteLength=len(b)))
        buf.extend(b)
        return len(views)-1
    def attr(a,typ,enum=5126):
        idx=view(np.ascontiguousarray(a).tobytes())
        ac=dict(bufferView=idx,componentType=enum,type=typ,count=len(a))
        if typ=='VEC3':ac.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        access.append(ac)
        return len(access)-1
    pos=attr(verts[:,:3],"VEC3")
    uv=attr(verts[:,3:].clip(0,1),"VEC2")
    prim=[dict(attributes={'POSITION':pos,'TEXCOORD_0':uv},indices=attr(tri.ravel(),'SCALAR',5125 if tri.dtype.itemsize==4 else 5123),material=0),
          dict(attributes={'POSITION':pos},indices=attr(frame.ravel(),'SCALAR',5125 if tri.dtype.itemsize==4 else 5123),material=1)]
    idx=view(texture)
    doc=dict(asset={"version":"2.0","generator":"contour-to-3d","extras":{"sources":source,"units":"metres","orientation":"X east, Y height, Z south for north-up maps"}},
        scenes=[dict(nodes=[0])],scene=0,nodes=[dict(mesh=0,name="Terrain")],meshes=[dict(primitives=prim)],
        accessors=access,bufferViews=views,buffers=[dict(byteLength=len(buf))],images=[dict(bufferView=idx,mimeType="image/png")],
        samplers=[dict(wrapS=33071,wrapT=33071,minFilter=9729,magFilter=9729)],textures=[dict(source=0,sampler=0)],
        materials=[dict(doubleSided=True,pbrMetallicRoughness=dict(baseColorTexture=dict(index=0),metallicFactor=0,roughnessFactor=1)),
                   dict(doubleSided=True,pbrMetallicRoughness=dict(baseColorFactor=[.15,.096,.065,1],metallicFactor=0,roughnessFactor=1))])
    js=json.dumps(doc,ensure_ascii=False,separators=(',',':')).encode()
    js+=b' '*(-len(js)%4)
    buf.extend(b'\0'*(-len(buf)%4))
    with path.open('wb') as f:
        f.write(struct.pack('<4sIII4s',b'glTF',2,28+len(js)+len(buf),len(js),b'JSON'))
        f.write(js)
        f.write(struct.pack('<I4s',len(buf),b'BIN\0'))
        f.write(buf)


