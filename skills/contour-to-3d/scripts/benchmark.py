"""Offline, per-region evaluation. No validation labels are passed to an inference engine."""
from pathlib import Path
import argparse,json
import numpy as np
from scipy import ndimage as nd
from PIL import Image
from context import segment
from surface import candidates,predict
def score(mask,truth):
    tp=int((mask&truth).sum());n=int(mask.sum());r=int(truth.sum())
    return dict(tp=tp,ref=r,pred=n,iou=round(tp/(n+r-tp),6)if r else None,false_pixels=n-tp,missed=r-tp)
def run(scenes,engine,keys=None,group="new"):
    records=[]
    for row in json.loads(scenes.read_text('utf8')):
        k=row['key']
        allowed={'new':('hold','control'),'previous':('previous','previous-control'),'both':('hold','control','previous','previous-control'),'blind':('blind',),'all':('blind','hold','control','previous','previous-control')}[group]
        if row['stage'] not in allowed or (keys and k not in keys):continue
        d=(scenes.parent/k).resolve()
        if not d.is_relative_to(scenes.parent.resolve()):raise ValueError('Untrusted input path')
        a=Image.open(d/'base.png').convert('RGB')
        h=np.load(d/'h.npy')
        mpp=json.loads((d/'desc.json').read_text('utf8'))['mpp']
        size=[(a.width-1)*mpp,(a.height-1)*mpp]
        t=row['target'];ix=1 if t in [0,1]else 2
        if engine=='forest':areas=candidates(predict(a,h,size))
        else:
            selected=engine
            # Select solely on file availability. Never use category or reference score.
            ext=(d/'observations.npz').is_file()
            if engine in ('regional','seasonal') and not ext:selected='auto'
            spec={'engine':selected}
            if ext and selected in ('auto','seasonal','regional'):spec['observations']='observations.npz'
            if engine not in ('context','relief'):spec['bands']='bands.npy'
            if engine in ('fusion','icefusion','adaptive','auto','seasonal','regional'):spec['supplement']='supplement.npy'
            from choose_engine import choose
            spec,_=choose(spec,a,lambda x:d/x)
            _,areas,_=segment(spec,a,h,size,lambda x:d/x,Path(__file__).resolve().parents[1]/'assets')
        mask=areas[ix-1]
        ref=np.asarray(Image.open(d/'cover.png'))
        if ix==1:truth=ref==70
        else:
            parts,_=nd.label(ref==80,np.ones((3,3),bool))
            keep=np.bincount(parts.ravel())>2000
            keep[0]=False;truth=keep[parts]
        truth=truth[::3,::3]
        if truth.shape!=mask.shape:raise ValueError('Reference resolution mismatch')
        records.append(dict(key=k,category=t,**score(mask,truth)))
    return records
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('scenes',type=Path)
    p.add_argument('engine',choices=['context','spectral','fusion','forest','icefusion','relief','adaptive','auto','seasonal','regional'])
    p.add_argument('--group',choices=['new','previous','both','blind','all'],default='new')
    p.add_argument('--out',type=Path,required=True)
    a=p.parse_args()
    if a.out.exists():p.error('Choose a fresh output file.')
    res=run(a.scenes,a.engine,group=a.group)
    a.out.write_text(json.dumps(res,indent=2),'utf8')
    values=[r['iou']for r in res if r['iou']is not None and r['category']!=0]
    if values:print('macro IoU',len(values),round(100*np.mean(values),4))
    for cls in [1,2,3]:
        rows=[r['iou'] for r in res if r['category']==cls and r['iou']is not None]
        if rows:print(cls,len(rows),round(100*np.mean(rows),2))
