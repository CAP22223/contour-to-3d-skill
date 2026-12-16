"""Annual and multi-date observation features. Label rasters are not a valid input."""
import numpy as np
from scipy import ndimage as nd

def features(s,h,mpp,alpha,dates,native=None,sar=None,previous=None):
    if s.shape!=h.shape+(12,) or alpha.shape!=h.shape+(64,) or dates.shape!=h.shape+(8,):
        raise ValueError("Align the annual, embedding and seasonal observations to the project first")
    if s.dtype!=np.uint16 or dates.dtype!=np.uint16 or alpha.dtype!=np.int8:
        raise ValueError("Expected uint16 S1/S2 & seasonal, int8 embeddings")
    r,g,b,n,a,u,d,e,f,v,w,l=s.transpose(2,0,1).astype('f')
    def ratio(x,y):return (x-y)/(x+y+35.)
    def brightness(x):return np.log1p(x*.003)-1.6
    spec=[brightness(x)for x in (r,g,b,n,a,u)]
    spec.extend([ratio(x,y)*2.7 for x,y in [(g,a),(r,a),(n,a),(b,u),(n,u),(n,r),(g,n),(a,u),(b,r),(b,g)]])
    spec.extend([(g==0)*1.,(a==0)*1.,(d-125)/32,(e-125)/24,(f-125)/24,(d-e)/24,(e-f)/24,(d-f)/24,
                 (v-34000)/6000,(w-28000)/6000,(l-38000)/5000])
    for j in (24,25,26):spec[j]=np.where(v>0,spec[j],0)
    h=h.astype('f');gy,gx=np.gradient(nd.gaussian_filter(h,1),mpp)
    slope=np.hypot(gy,gx)
    spec.extend([(h-2100)/2000,slope*2,gx*2,gy*2,(h-nd.gaussian_filter(h,8))/mpp*.3,
                nd.gaussian_filter(slope,5)*2])
    for sig in (1.35,5.5):
        for j in [1,4,6,14,18,19,20,24,25]:
            spec.append(nd.gaussian_filter(spec[j],sig))
    # 51 annual inputs plus 64 independent Google Satellite Embedding channels.
    vec=alpha.transpose(2,0,1).astype('f')
    vec=np.where(vec==-128,0.,(vec*np.abs(vec))/1730.)
    g1=dates[:,:,::2].astype('f');a1=dates[:,:,1::2].astype('f')
    series=[]
    for x in [brightness(g1),brightness(a1),ratio(g1,a1)*2.7]:
        series.extend(x.transpose(2,0,1))
        series.extend([x.min(2),x.mean(2),x.max(2),x.std(2)])
    raw=np.concatenate([np.stack(spec).astype('f'),vec,np.stack(series)])
    assert len(raw)==139
    if native is not None:
        if native.dtype!=np.uint16 or native.shape!=h.shape+(4,):raise ValueError("Check the four native RGB-NIR channels")
        red,green,blue,nir=native.transpose(2,0,1).astype('f')
        extra=[brightness(x)for x in (red,green,blue,nir)]
        extra.extend([ratio(x,y)*3 for x,y in [(green,a),(red,a),(blue,u),(nir,a),(green,nir),(nir,red),(blue,red),(blue,green),(green,r),(nir,n)]])
        extra.extend([brightness(x)-brightness(y)for x,y in [(red,r),(green,g),(blue,b),(nir,n)]])
        extra.extend([(green==0).astype('f'),(green-red)/500,(nir-red)/500])
        raw=np.concatenate([raw,np.stack(extra)])
        assert len(raw)==160
    if sar is not None:
        if sar.dtype!=np.uint16 or sar.shape!=h.shape+(3,):raise ValueError("Check radar alignment")
        vv,vh,lr=sar.transpose(2,0,1).astype('f')
        z=np.stack([(vv-34000)/6000,(vh-28000)/6000,(lr-38000)/5000,(vv-v)/3000,(vh-w)/3000,(lr-l)/3000,(vv-vh)/3000,(vv+vh-62000)/8000])
        raw=np.concatenate([raw,np.where(vv[None]>0,z,0)])
        assert len(raw)==168
    if previous is not None:
        if previous.dtype!=np.uint16 or previous.shape!=h.shape+(12,):raise ValueError("Check 2020 observation channels")
        R,G,B,N,A,U,D,E,F,V,W,L=previous.transpose(2,0,1).astype('f')
        old=[brightness(t) for t in (R,G,B,N,A,U)]
        old.extend([ratio(x,y)*2.7 for x,y in [(G,A),(R,A),(N,A),(B,U),(N,U),(N,R),(G,N),(A,U),(B,R),(B,G)]])
        old.extend([(G==0)*1.,(A==0)*1.,(D-125)/32,(E-125)/24,(F-125)/24,(D-E)/24,(E-F)/24,(D-F)/24,
            np.where(V>0,(V-34000)/6000,0),np.where(V>0,(W-28000)/6000,0),np.where(V>0,(L-38000)/5000,0)])
        old.extend([(D-d)/25,(E-e)/25,(F-f)/25,ratio(G,green)*2,ratio(A,a)*2])
        raw=np.concatenate([raw,np.stack(old).astype('f')])
        assert len(raw)==200
    return np.clip(raw,-4.,4.)

def predict(s,h,mpp,alpha,dates,path,native=None,sar=None,previous=None):
    import onnxruntime as ort
    op=ort.SessionOptions();op.intra_op_num_threads=4
    model=ort.InferenceSession(str(path),sess_options=op,providers=['CPUExecutionProvider'])
    c=model.get_inputs()[0].shape[1]
    x=features(s,h,mpp,alpha,dates,native if c>=160 else None,sar if c>=168 else None,previous if c>=200 else None)
    H,W=h.shape
    a=np.pad(x,((0,0),(12,12+(-H)%8),(12,12+(-W)%8)),mode='reflect')
    z=model.run(None,{'image':np.ascontiguousarray(a[None])})[0][0,:2,12:12+H,12:12+W]
    return 1/(1+np.exp(np.clip(z[0]-z[1],-50.,50.)))
