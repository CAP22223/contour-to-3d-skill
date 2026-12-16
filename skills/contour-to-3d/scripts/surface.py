"""Trainable map/DEM features and surface layers. Coordinates are pixel centres."""
from pathlib import Path
import numpy as np
import json
from review import guided, read_review, check_support
from PIL import Image
from scipy import ndimage as nd

WEIGHTS=Path(__file__).resolve().parent.parent/'assets'/'topomap.npz'
THRESHOLDS=json.loads(WEIGHTS.with_name("thresholds.json").read_text("utf-8"))["thresholds"]
ICE_WEIGHTS=WEIGHTS  # Compatibility alias. Both targets now share one forest.
EIGHT=np.ones((3,3),bool)

def resize(a,shape,order=1):
    if tuple(a.shape)==tuple(shape):return a.copy()
    y,x=np.meshgrid(*[np.linspace(0,k-1,n)for k,n in zip(a.shape,shape)],indexing='ij')
    return nd.map_coordinates(a,[y,x],order=order,mode='nearest')

def features(image,h,size):
    """No geographic coordinates or reference masks are used for inference."""
    a=np.asarray(image.convert('RGB'),dtype=np.float32)
    r,g,b=a.transpose(2,0,1)/255.
    z=resize(h.astype('f'),r.shape)
    step=np.array(size[::-1])/(np.array(r.shape)-1)
    dy,dx=np.gradient(nd.gaussian_filter(z,1),*step)
    chroma=b-r
    blue=np.maximum(0,np.minimum(b-g,b-r))
    cyan=np.maximum(0,np.minimum(b-r,g-r))
    lumin=(r+g+b)/3
    fields=[r,g,b,lumin,chroma,blue,cyan,z/1000,np.hypot(dx,dy)]
    for sigma in (1.15,3.5,10.):
        for f in (chroma,blue,cyan,lumin,(chroma>.09).astype('f')):
            fields.append(nd.gaussian_filter(f,sigma))
        fields.append((nd.gaussian_filter(z,sigma)-z)/(sigma*np.mean(step)))
        n=int(2*sigma+1)
        fields.append((z-nd.minimum_filter(z,2*n+1))/((n+1)*np.mean(step)))
    # A paper-white background, glacier tint and a cyan water fill have
    # different spectral neighbourhoods, even on shaded contour sheets.
    cold=(b-r>.035)&(g-r>.027)&(b>.60)&(b-g<.107)
    ink=(blue>.185)&(b>.57)
    fields.extend([g-r,b-g,np.maximum(r,np.maximum(g,b))-np.minimum(r,np.minimum(g,b))])
    for mark in (cold,ink):
        fields.extend([nd.gaussian_filter(mark.astype('f'),j) for j in (1.5,4.5)])
        fields.append(nd.distance_transform_edt(~mark).clip(0,12))
    for n in (9,25):
        lo=nd.minimum_filter(z,n)
        hi=nd.maximum_filter(z,n)
        fields.append((z-lo)/(hi-lo+.5))
        fields.append((hi-z)/np.mean(step))
    # Terrain context across climates. A bare cold ridge differs from a
    # glacier tongue even when both appear white on the original map.
    lo,hi=np.percentile(z,[3,97])
    fields.append(((z-lo)/max(20.,hi-lo)).clip(-.5,1.5))
    for radius in (4,16):
        sm=nd.gaussian_filter(z,radius)
        ddy,ddx=np.gradient(sm,*step)
        mn=nd.minimum_filter(z,4*radius+1)
        mx=nd.maximum_filter(z,4*radius+1)
        fields.extend([np.hypot(ddy,ddx),(z-sm)/(np.mean(step)*radius),
                       (z-mn)/(mx-mn+1.),(mx-mn)/(np.mean(step)*radius)])
    # Context from the map only. Thin water ribbons can disappear beneath
    # contour ink. Track minimum relief and nearby colour at several scales.
    tint=(g-r>.014)&(b-r>.024)&(b-g<.098)
    warm=(r-g>.065)&(r-b>.11)
    aqua=(g-r>.125)&(b-r>.16)&(b-g<.12)&(b>.6)
    fields.append(nd.distance_transform_edt(~aqua).clip(0,20))
    for rad in (3,11):
        for f in (tint,warm,aqua):
            fields.append(nd.uniform_filter(f.astype('f'),2*rad+1))
        fields.append(nd.maximum_filter(cyan,2*rad+1))
        fields.append(nd.minimum_filter(lumin,2*rad+1))
    fields.extend([np.minimum(g-r,b-r),nd.minimum_filter(np.hypot(dx,dy),5)])
    return np.stack(fields,axis=-1).astype('f')

def predict(image,h,size,weights=WEIGHTS):
    """Evaluate exported forests without pickle, Python extensions or a server."""
    if image is None:raise ValueError('Detection needs an original map texture')
    if image.width*image.height>1800000:raise ValueError('Crop the detection image to 1.8 MP or less')
    f=features(image,h,size)
    y,x,n=f.shape
    f=f.reshape(-1,n)
    with np.load(weights,allow_pickle=False)as z:
        left,right,col,cut,post,roots=(z[k]for k in ('left','right','feature','threshold','prob','roots'))
    total=np.zeros((len(f),3),'f')
    for root in roots:
        ids=np.full(len(f),root,dtype=np.int32)
        for _ in range(20):
            live=np.flatnonzero(left[ids]>=0)
            if not live.size:break
            nodes=ids[live]
            ids[live]=np.where(f[live,col[nodes]]<=cut[nodes],left[nodes],right[nodes])
        total+=post[ids]
    return (total/len(roots)).reshape(y,x,3)

def prune(m,min_area):
    ids,n=nd.label(m,EIGHT)
    good=np.bincount(ids.ravel())>=min_area
    good[0]=False
    return good[ids]

def follow_river(m,seeds,pixels,reach=5):
    """Use only observed components touching a known channel, never a global flood level."""
    if not seeds:raise ValueError('Set river_seeds at known river locations')
    selected=np.zeros_like(m,dtype=bool)
    width,height=pixels
    sy,sx=(m.shape[0]-1)/(height-1),(m.shape[1]-1)/(width-1)
    ids,_=nd.label(m,EIGHT)
    for x,y in seeds:
        if not (0<=x<width and 0<=y<height):raise ValueError('River seed outside map')
        px,py=round(x*sx),round(y*sy)
        x0,y0=max(0,px-round(reach*sx)),max(0,py-round(reach*sy))
        ys,xs=np.nonzero(m[y0:py+round(reach*sy)+1,x0:px+round(reach*sx)+1])
        if not len(xs):raise ValueError(f'No mapped water near {x},{y}. Check extent, provider or mask.')
        k=np.argmin(((xs+x0-px)/sx)**2+((ys+y0-py)/sy)**2)
        selected|=ids==ids[ys[k]+y0,xs[k]+x0]
    return selected

def candidates(p):
    ice=prune(nd.gaussian_filter(p[:,:,1],.8)>=THRESHOLDS[0],12)
    active=p[:,:,2]>=THRESHOLDS[1]
    river=prune(nd.binary_closing(np.pad(active,1,mode='edge'),structure=EIGHT)[1:-1,1:-1],6)
    return ice,river

def load_mask(path,cover=False):
    with Image.open(path)as im:
        if im.width*im.height>24000000:raise ValueError('Crop masks below 24 MP')
        if cover and im.mode not in ('L','I','P','I;16'):raise ValueError('Use WorldCover class IDs, not RGB colours')
        return np.asarray(im if cover else im.convert('L'))

def resolve(spec,texture,h,size,asset,report,texture_sha=None):
    if not spec:return {}
    layers={}
    w,hp=report['texture_pixels']
    review=None
    kind=None
    if spec.get('review'):
        if texture is None:raise ValueError('Host review requires the original map')
        review=json.loads(asset(spec['review']).read_text('utf-8-sig'))
        kind,ev=read_review(review,texture,texture_sha)
    want_ice=bool(spec.get('ice') or spec.get('ice_mask') or kind=='ice')
    want_river=bool(spec.get('river_seeds') or spec.get('river_mask') or kind=='river')
    if review and want_ice and want_river:raise ValueError('Use one target category per review')
    if not want_ice and not want_river:raise ValueError('Set ice, river_seeds or an explicit mask')
    def aligned(a):
        scale=(np.array(a.shape)-1)/np.array([hp-1,w-1])
        if np.any(scale<=0) or not np.isclose(*scale,rtol=.02):
            raise ValueError('Surface layer aspect ratio does not match the texture')
        return a
    if 'cover' in spec:
        cover=aligned(load_mask(asset(spec['cover']),True))
        if not set(np.unique(cover)).issubset({0,10,20,30,40,50,60,70,80,90,95,100}):
            raise ValueError('Invalid WorldCover IDs')
        ice,river=cover==70,cover==80
        method='WorldCover'
    elif (spec.get('detect') or review) and not (spec.get('ice_mask') or spec.get('river_mask')):
        engine=spec.get('engine','forest')
        if engine=='forest':
            if 'bands' in spec or 'supplement' in spec:
                raise ValueError('Specify a satellite-enabled engine for satellite bands')
            probs=predict(texture,h,size,WEIGHTS)
            masks=candidates(probs)
            levels=THRESHOLDS
        else:
            from context import segment
            probs,masks,levels=segment(spec,texture,h,size,asset,WEIGHTS.parent)
            if want_ice:
                from context import ice_caution
                warning=ice_caution(h,masks[0])
                if warning:raise ValueError(warning+' Supply a verified ice_mask or cover instead.')
        if review:
            kind,proposal=guided(review,texture,probs,texture_sha,levels)
            # Sparse observations can miss bends separated by text. Do not cut the raster.
            chosen=masks[0 if kind=='ice' else 1]
            ice=chosen if kind=='ice' else None
            river=chosen if kind=='river' else None
            method='model-reviewed candidate'
        else:
            ice,river=masks
            method='topomap candidate'
        report['warnings'].append('Estimated surface class. Verify against source imagery; not a snow or river survey.')
    else:
        ice=river=None
        method='mask'
    def put(key,m):
        if m is None:raise ValueError('Missing surface source')
        if not m.any():raise ValueError(f'No {key} mapped; check labels or remove this layer')
        layers[key]=m
    if want_ice:
        if spec.get('ice_mask'):ice=aligned(load_mask(asset(spec['ice_mask'])))>127
        put('ice',ice)
    if want_river:
        if spec.get('river_mask'):river=aligned(load_mask(asset(spec['river_mask'])))>127
        elif river is None:raise ValueError('Supply cover, detect or river_mask')
        if review and method=='WorldCover' and not spec.get('river_seeds'):
            raise ValueError('Use an independently verified river_seeds point to select a water body')
        if spec.get('river_seeds'):river=follow_river(river,spec['river_seeds'],(w,hp))
        put('river',river)
    if 'ice' in layers and 'river' in layers and np.any(layers['ice'] & resize(layers['river'],layers['ice'].shape,0)):
        raise ValueError('Ice and river layers overlap')
    if review:
        report['review']=check_support(review,texture,layers[kind],texture_sha)
        report['review']['role']='cross-check only' if method!='model-reviewed candidate' else 'category selection and checks'
        if method=='model-reviewed candidate' and kind=='river':
            report['review']['advisory']=dict(applied=False,base_samples=int(chosen.sum()),
                proposed_samples=int(proposal.sum()),removed_samples=int((chosen&~proposal).sum()))
        if report['review']['conflicts']:
            report['warnings'].append('Review points disagree with output. Inspect report.review.conflicts before use. Do not train on unverified guesses.')
    report['surface']={'source':method,'date':str(spec.get('date','')),'layers':{k:dict(samples=int(a.sum()),fraction=round(float(a.mean()),6),shape=list(a.shape))for k,a in layers.items()}}
    if method in ('model-reviewed candidate','topomap candidate'):
        report['surface']['engine']=engine
        report['surface']['thresholds']=levels
        if engine in ('spectral','fusion','icefusion','adaptive','seasonal','regional'):
            report['warnings'].append('Satellite-assisted candidate. Record band sources, vintage and co-registration.')
    return layers

def draw_layers(land,shade,layers):
    """Illustrate only. Never alter the mesh or the original image."""
    rgb=np.array(land,dtype=np.float32)
    dims=rgb.shape[:2]
    def alpha(m):return nd.gaussian_filter(m.astype('f'),.55)[...,None]
    def mix(fg,amount):
        rgb[:]=rgb*(1-amount)+np.float32(fg)*amount
    light=np.asarray(shade,dtype='f')/205.
    if 'ice' in layers:
        ice=resize(layers['ice'].astype('f'),dims,1)>.5
        # Separate bare rock from genuine mapped ice even on high ridges.
        intensity=rgb.mean(2)
        mix(np.float32([112,105,103])*(light[...,None]*.91+.17),
            np.clip((intensity-126.)/90.,0,1)[...,None]*.85)
        shadow=nd.binary_dilation(ice,EIGHT,iterations=1) & ~ice
        mix([45,99,119],alpha(shadow)*.58)
        edge=nd.distance_transform_edt(ice)
        lit=np.clip((light-.40)*1.42,0,1)
        cold=np.float32([93,164,204])+(np.float32([250,254,255])-np.float32([93,164,204]))*lit[...,None]
        cold-=np.exp(-edge/5.)[...,None]*np.float32([48,14,4])
        mix(cold,alpha(ice))
    if 'river' in layers:
        river=resize(layers['river'].astype('f'),dims)>.5
        # A contrasting bank and halo, for visibility at presentation scale only.
        edge=nd.distance_transform_edt(~river)
        rim=np.clip(1.2-edge/7.,0,1)[...,None]
        mix([17,48,66],rim*.92)
        mix([74,230,243],alpha(edge<2.7))
        mix([0,137,203],alpha(river))
        mix([12,101,167],alpha(nd.binary_erosion(river,EIGHT)))
    return Image.fromarray(np.clip(rgb,0,255).astype('uint8'))

def trace_channel(mask,ends,pixels):
    """A bank-weighted path through a connected 8-neighbour water mask."""
    from scipy.sparse import csr_matrix
    from scipy.sparse.csgraph import dijkstra
    if len(ends)!=2 or not mask.any():raise ValueError('Choose two verified ends of one river')
    h,w=mask.shape
    if int(mask.sum())>650000:raise ValueError('Crop the river route or use the mask without a trace')
    ys,xs=np.nonzero(mask)
    def snap(point):
        px,py=point
        if not(0<=px<pixels[0] and 0<=py<pixels[1]):raise ValueError('Invalid channel endpoint')
        dist=(xs*(pixels[0]-1)/(w-1)-px)**2+(ys*(pixels[1]-1)/(h-1)-py)**2
        k=int(np.argmin(dist))
        if dist[k]>25:raise ValueError('No water at channel endpoint')
        return k
    start,end=map(snap,ends)
    if start==end:raise ValueError('Use different endpoints')
    index=np.full((h,w),-1,dtype='i4')
    index[ys,xs]=np.arange(len(xs))
    clearance=nd.distance_transform_edt(mask)[ys,xs]
    penalty=.1+1/(.15+clearance)
    rows=[];cols=[];data=[]
    for dy,dx in ((0,1),(1,-1),(1,0),(1,1)):
        valid=(ys+dy<h)&(xs+dx>=0)&(xs+dx<w)
        aa=np.flatnonzero(valid);bb=index[ys[valid]+dy,xs[valid]+dx]
        aa=aa[bb>=0];bb=bb[bb>=0]
        rows.append(aa);cols.append(bb)
        data.append(np.hypot(dx,dy)*(penalty[aa]+penalty[bb]))
    graph=csr_matrix((np.concatenate(data),(np.concatenate(rows),np.concatenate(cols))),shape=(len(xs),len(xs)))
    cost,pred=dijkstra(graph,directed=False,indices=start,return_predecessors=True)
    if not np.isfinite(cost[end]):raise ValueError('Disconnected water mask; use separate endpoints or verify data')
    result=[end]
    while result[-1]!=start:result.append(pred[result[-1]])
    order=result[::-1]
    return np.column_stack((xs[order]/(w-1),ys[order]/(h-1))).round(7).tolist()

