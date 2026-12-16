"""Choose operating points by area-blocked out-of-fold validation on training areas only."""
from pathlib import Path
import argparse,json,sys
import numpy as np
from scipy import ndimage as nd
from sklearn.ensemble import ExtraTreesClassifier
from train import sample,features

def fit_thresholds(path):
    data=json.loads(path.read_text('utf-8-sig'))['train']
    folds=[r['fold'] for r in data]
    if len(set(folds))<2:raise ValueError('Assign different geographic folds')
    output={1:[],2:[]};curves=[[],[]];pool=[];rng=np.random.default_rng(71)
    for row in data:
        a,z,size,y=sample(row,path.parent)
        f=features(a,z,size);inds=[]
        for k in (0,1,2):
            ids=np.flatnonzero(y.ravel()==k)
            inds.append(rng.choice(ids,min(len(ids),[34000,21000,10000][k]),replace=False))
        idx=np.concatenate(inds)
        pool.append((f.reshape(-1,f.shape[-1])[idx],y.ravel()[idx]))
    for fold in sorted(set(folds)):
        tr=[p for i,p in enumerate(pool)if folds[i]!=fold]
        f=ExtraTreesClassifier(n_estimators=44,max_depth=15,min_samples_leaf=5,class_weight={0:1.,1:1.55,2:4.},random_state=71,n_jobs=3)
        f.fit(np.concatenate([p[0]for p in tr]),np.concatenate([p[1]for p in tr]))
        if list(f.classes_)!=[0,1,2]:raise ValueError('Provide all three classes outside each fold')
        for j,row in enumerate(data):
            if folds[j]!=fold:continue
            a,z,size,y=sample(row,path.parent)
            feat=features(a,z,size)
            ix=2 if row.get('channels')else 1
            p=f.predict_proba(feat.reshape(-1,feat.shape[-1]))[:,ix].reshape(y.shape)
            if ix==1:p=nd.gaussian_filter(p,.8)
            positive=y==ix
            t=np.arange(10,91,2)/100
            iou=[np.sum((p>=x)&positive)/max(1,np.sum((p>=x)|positive))for x in t]
            output[ix].append(dict(area=row['title'],fold=fold,peak=float(t[np.argmax(iou)])))
            curves[ix-1].append(iou)
            print('fold',fold,row['title'],flush=True)
    return {'thresholds':[float(t[np.argmax(np.mean(m,axis=0))])for m in curves],
            'groups':output,'selection':'Maximum mean pixel IoU per training region, no test inputs, before connected component filtering.'}
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('manifest',type=Path)
    ap.add_argument('--out',type=Path,required=True)
    args=ap.parse_args()
    data=fit_thresholds(args.manifest)
    args.out.write_text(json.dumps(data,indent=2),encoding='utf8')
    print(data)
