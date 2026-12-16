"""Optional cross-year segmentation with a frozen water branch."""
from pathlib import Path
import json,numpy as np
from seasonal import predict

def refine(spec,texture,h,size,asset,folder):
    from surface import prune
    from context import segment
    from choose_engine import choose
    if any(spec.get(t)for t in ('ice_mask','river_mask','cover')):
        raise ValueError('Reference masks must be handled separately')
    cfg=json.loads((folder/'seasons.json').read_text('utf8'))[spec['engine']]
    root=asset(spec['observations'])
    shape=texture.height,texture.width
    if tuple(h.shape)!=shape or min(shape)<32 or np.prod(shape)>640*640:
        raise ValueError('Use a matching DEM and a 32 to 640 pixel map for seasonal refinement')
    mpp=float(size[0])/(texture.width-1)
    if not 10<=mpp<=39 or abs(size[1]/(texture.height-1)/mpp-1)>.025:
        raise ValueError('Check seasonal ground resolution and pixel aspect ratio')
    if not np.isfinite(h).all():raise ValueError('Expected a finite metric elevation')
    def read(n):
        x=np.load(asset(spec[n]),allow_pickle=False)
        if x.dtype!=np.uint16 or x.shape!=shape+(6,):raise ValueError('Invalid ancillary '+n)
        return x
    inputs=np.dstack([read('bands'),read('supplement')])
    # Only data with the documented names, shapes and types. No class rasters.
    expected={'alpha':(64,np.int8),'native':(4,np.uint16),'dates':(8,np.uint16),'sar':(3,np.uint16)}
    with np.load(root,allow_pickle=False)as f:
        expected['previous']=(12,np.uint16)
        if set(f.files)!=set(expected):raise ValueError('Expected alpha, native, dates, sar and previous. Use prepare_ice.py for a complete pack.')
        q={k:f[k]for k in expected}
    for n,(c,t)in expected.items():
        if q[n].shape!=shape+(c,)or q[n].dtype!=t:raise ValueError('Check observation alignment and datatype for '+n)
    if np.mean(q['alpha']==-128)>.1 or np.mean(q['dates']>0)<.55:
        raise ValueError('Insufficient observations. Check source or omit observations for fallback.')
    base={**spec,'engine':'auto'}
    base.pop('observations')
    base,_=choose(base,texture,asset)
    scores,areas,limits=segment(base,texture,h,size,asset,folder)
    z=cfg['base']*scores[:,:,1]
    for name,w in cfg['models'].items():
        p=folder/(name+'.onnx')
        z=z+w*predict(inputs,h,mpp,q['alpha'],q['dates'],p,q['native'],q['sar'],q.get('previous'))
    scores[:,:,1]=z
    scores[:,:,0]=np.maximum(0.,1.-z-scores[:,:,2])
    levels=[cfg['threshold'],limits[1]]
    ice=prune(z>=levels[0],20)
    water=areas[1]
    if spec.get('ice') and spec.get('river_seeds'):
        # Keep water predictions identical, even where the new probabilities overlap.
        ice=ice&~water
    return scores,(ice,water),levels
