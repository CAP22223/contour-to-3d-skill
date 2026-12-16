"""Contextual surface segmentation. Predictions never read WorldCover reference labels."""
from pathlib import Path
import numpy as np
from scipy import ndimage as nd

def prepare_inputs(image,h,size,bands=None,supplement=None):
    from surface import resize
    rgb=np.asarray(image.convert('RGB'),np.float32)/255
    r,g,b=rgb.transpose(2,0,1)
    scale=np.array(size[::-1])/(np.array(r.shape)-1)
    dem=resize(np.asarray(h,dtype='f'),r.shape)
    if not np.isfinite(dem).all() or min(scale)<=0:raise ValueError('Check DEM and scale')
    q1,q2=np.percentile(dem,[3,97])
    s=np.hypot(*np.gradient(nd.gaussian_filter(dem,.9),*scale))
    cyan=np.minimum(g-r,b-r)
    fields=[(r-.7)*3,(g-.7)*3,(b-.7)*3,(b-r)*5,cyan*8,(b-g)*9,
            (dem-1750)/2000,(dem-(q1+q2)/2)/max(25,q2-q1),s*3]
    for radius in (3,14):
        mn=nd.minimum_filter(dem,2*radius+1)
        mx=nd.maximum_filter(dem,2*radius+1)
        fields.extend([(dem-mn)/(mx-mn+1)*2-1,(dem-nd.gaussian_filter(dem,radius))*5/(radius*scale.mean())])
    fields.extend([nd.gaussian_filter(cyan,3)*14,nd.gaussian_filter(cyan,10)*14,nd.gaussian_filter(s,5)*3])
    if bands is not None:
        if bands.shape!=(*r.shape,6) or not np.isfinite(bands).all() or bands.min()<0 or bands.max()>20000 or np.mean(bands[:,:,:4]>0)<.24:
            raise ValueError('Aligned reflectance bands required: R,G,B,NIR,SWIR1,SWIR2 scaled by 10000')
        a,bg,c,n,u,v=bands.transpose(2,0,1).astype('f')/10000.
        def ratio(x,y):return (x-y)/(x+y+.005)
        fields.extend([np.log1p(x*23)-1.4 for x in (a,bg,c,n,u,v)])
        fields.extend([ratio(bg,u)*2,ratio(bg,n)*2,ratio(n,a)*2,ratio(n,u)*2,
                       ratio(bg,v)*2,ratio(c,a)*2,(u+v)*3,nd.gaussian_filter(ratio(bg,u),3)*2])
    if supplement is not None:
        if bands is None or supplement.shape!=(*r.shape,6) or not np.isfinite(supplement).all() or supplement.min()<0 or supplement.max()>65535 or supplement[:,:,:3].max()>250:
            raise ValueError('Supply aligned NDVI and radar features with the optical bands')
        vi=supplement[:,:,:3].astype('f')*.008-1
        lo=vi.min(2);hi=vi.max(2)
        vv,vh,rat=supplement[:,:,3:].transpose(2,0,1).astype('f')
        radar=np.where(vv>0,(vv-34000)/6500,0)
        cross=np.where(vh>0,(vh-28000)/6500,0)
        fields.extend([v*2 for v in vi.transpose(2,0,1)])
        fields.extend([hi-lo,lo*2,hi*2,radar,cross,np.where(rat>0,(rat-38000)/5000,0),
                       nd.gaussian_filter(radar,1.6),nd.gaussian_filter(cross,1.6),
                       nd.gaussian_filter(lo,1.3)])
    return np.clip(np.stack(fields).astype('f'),-4,4)

def infer(image,h,size,model,bands=None,supplement=None,*,expanded=False,views=1):
    if image is None or image.width*image.height>1800000:
        raise ValueError('A map up to 1.8 MP is required')
    try:import onnxruntime as ort
    except ImportError as e:raise ValueError('Install onnxruntime for contextual segmentation or omit the optional engine')from e
    opt=ort.SessionOptions();opt.intra_op_num_threads=3
    session=ort.InferenceSession(str(model),sess_options=opt,providers=['CPUExecutionProvider'])
    features=snow_features if expanded else prepare_inputs
    fields=features(image,h,size,bands,supplement)
    def run(z):
        H,W=z.shape[1:]
        z=np.pad(z,((0,0),(16,16+(-H)%8),(16,16+(-W)%8)),mode='reflect')
        logits=session.run(None,{'image':np.ascontiguousarray(z[None])})[0][0,:,16:16+H,16:16+W]
        e=np.exp(logits-logits.max(axis=0,keepdims=True))
        return (e/e.sum(axis=0,keepdims=True)).transpose(1,2,0).copy()
    out=run(fields)
    if views==2:
        out=(out+run(fields.transpose(0,2,1)).transpose(1,0,2))*.5
    return out

def segment(spec,texture,h,size,asset,folder):
    """Choose only explicit engines. Require shape-compatible input bands."""
    import json
    from surface import prune
    engine=spec['engine']
    if engine in ('seasonal','regional'):
        from refine_ice import refine
        return refine(spec,texture,h,size,asset,folder)
    cfg=json.loads((folder/'context.json').read_text('utf8'))
    if engine not in cfg:raise ValueError('Unknown segmentation engine')
    if engine in ('context','relief') and ('bands'in spec or 'supplement'in spec):
        raise ValueError('Choose spectral or fusion for remote-sensing bands')
    if engine=='spectral' and 'supplement'in spec:raise ValueError('Select fusion for radar and NDVI')
    def load(name):
        if not spec.get(name):raise ValueError('Missing aligned input: '+name)
        x=np.load(asset(spec[name]),allow_pickle=False,mmap_mode='r')
        if not isinstance(x,np.ndarray) or x.shape!=(texture.height,texture.width,6) or x.dtype!=np.uint16:
            raise ValueError('Require six aligned uint16 bands, identically cropped')
        return x
    if texture is None:raise ValueError('A source texture is required')
    b=load('bands')if engine in ('spectral','fusion','icefusion','adaptive')else None
    extra=load('supplement')if engine in ('fusion','icefusion','adaptive')else None
    thresholds=cfg[engine]['thresholds']
    if 'model' in cfg[engine]:
        pairs=cfg[engine]['model']
        scores=np.zeros((texture.height,texture.width,3),dtype='f')
        for name in sorted(set(pairs[0])|set(pairs[1])):
            wide=name in ('wide','local')
            p=infer(texture,h,size,folder/(name+'.onnx'),b,extra,expanded=wide,views=2 if wide or name=='map' else 1)
            for cls in (1,2):
                if name in pairs[cls-1]:scores[:,:,cls]+=p[:,:,cls]*pairs[cls-1][name]
        # Per-class scores are independent when the validation blends differ.
        scores[:,:,0]=np.maximum(0.,1.-scores[:,:,1]-scores[:,:,2])
    else:
        scores=infer(texture,h,size,folder/cfg[engine]['file'],b,extra)
    ice=prune(scores[:,:,1]>=thresholds[0],20)
    water=prune(scores[:,:,2]>=thresholds[1],60)
    if spec.get('ice') and spec.get('river_seeds') and np.any(ice&water):
        tie=ice&water
        ice[tie]=scores[:,:,1][tie]>scores[:,:,2][tie]
        water[tie]=~ice[tie]
    return scores,(ice,water),thresholds



def ice_caution(grid,mask):
    """Flag large flat predictions (including possible salt flats). Never edit the evaluation mask."""
    if not mask.any():return None
    low,high=np.percentile(grid,[3,97])
    if high-low<180:
        return 'Ice on very low relief. Check salt flats, dry lakebeds, white paper, plateaus and the legend. Require independent evidence before rendering.'
    return None



def snow_features(image,dem,size,bands,supplement):
    """Additional solar reflectance and terrain context for the cryosphere model."""
    if bands is None or supplement is None:raise ValueError('Snow model needs the optical, NDVI and radar grids')
    base=prepare_inputs(image,dem,size,bands,supplement)
    red,green,blue,nir,s1,s2=bands.transpose(2,0,1).astype('f')*.0001
    visible=(red+green+blue)/3
    def normalized(a,b):return (a-b)/(a+b+.004)
    ndsi=normalized(green,s1)
    bright=np.log1p(18*visible)
    diff=normalized(visible,nir)
    raw=[normalized(blue,s1)*2,normalized(visible,s2)*2,normalized(s1,s2)*2,
         normalized(red,s1)*2,normalized(nir,s2)*2,normalized(blue,green)*3,
         (green-red)*13,(green-s1)*6,(nir-s1)*5,bright*ndsi]
    for sigma in (1.35,6.5):
        raw.append(2*(ndsi-nd.gaussian_filter(ndsi,sigma)))
        raw.append(nd.gaussian_filter(diff,sigma)*3)
        raw.append(bright-nd.gaussian_filter(bright,sigma))
    raw.extend([nd.minimum_filter(base[8],7),nd.maximum_filter(base[8],7),
                nd.gaussian_filter(base[11],4),nd.gaussian_filter(base[14],6)])
    # 42 original and 20 additional signals. No geographical name or label is available here.
    return np.concatenate((base,np.clip(np.stack(raw),-4,4).astype('f')))

