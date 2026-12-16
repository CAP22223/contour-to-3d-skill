"""Resolve optional remote observations by availability, never by reference scores."""
import numpy as np

def choose(spec,image,asset):
    if not spec or spec.get('engine')!='auto' or any(spec.get(t)for t in ('cover','ice_mask','river_mask')):
        return spec,None
    if image is None:raise ValueError('A matching texture is required for automatic inference')
    s=spec.copy()
    def reason(key):
        if not s.get(key):return 'missing '+key
        try:p=asset(s[key])
        except FileNotFoundError:return 'missing '+key
        if not p.is_file():return 'missing '+key
        a=np.load(p,allow_pickle=False,mmap_mode='r')
        if not isinstance(a,np.ndarray)or a.shape!=(image.height,image.width,6)or a.dtype!=np.uint16:
            raise ValueError('Recheck alignment, datatype and channel count for '+key)
        if key=='supplement':
            if not np.any(a[:,:,3:5]):return 'no radar observations'
            if not np.any(a[:,:,:3]):return 'no vegetation index observations'
        elif np.mean(a[:,:,:4]>0)<.24:return 'too few optical observations'
        return None
    problem=reason('bands') or reason('supplement')
    if s.get('observations')and problem in (None,'no radar observations'):
        try:extra=asset(s['observations'])
        except FileNotFoundError:extra=None
        if extra is not None and extra.is_file():
            s['engine']='seasonal'
            return s,problem
    if problem:
        s['engine']='relief'
        for key in ['bands','supplement']:s.pop(key,None)
        return s,problem+'. Using map and elevation only.'
    s['engine']='adaptive'
    return s,None
