"""Re-train the optional map surface classifier on an explicit local manifest."""
from pathlib import Path
import argparse,json
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from sklearn.ensemble import ExtraTreesClassifier
from surface import features,resize,candidates,EIGHT,follow_river,predict

def sample(row,root):
    def file(name):
        p=(root/row[name]).resolve()
        if not p.is_relative_to(root.resolve()):raise ValueError("Keep sample files under the manifest folder")
        return p
    a=Image.open(file('map')).convert('RGB')
    z=np.load(file('dem'),allow_pickle=False)
    m=np.asarray(Image.open(file('cover')))
    if m.ndim!=2:raise ValueError('Need WorldCover IDs')
    y=np.zeros(m.shape,'uint8')
    y[m==70]=1
    if row.get('channels'):
        ids,_=nd.label(m==80,EIGHT)
        counts=np.bincount(ids.ravel());counts[0]=0
        y[counts[ids]>row['channels']]=2
    return a,z,row['size_m'],resize(y,z.shape,0)

def export(forest,dest):
    stacks={k:[]for k in ('left','right','feature','threshold','prob')}
    roots=[];offset=0
    for estimator in forest.estimators_:
        tree=estimator.tree_;roots.append(offset)
        for key,v in [('left',tree.children_left),('right',tree.children_right)]:
            stacks[key].append(np.where(v>=0,v+offset,-1).astype('i4'))
        stacks['feature'].append(tree.feature.astype('i2'))
        stacks['threshold'].append(tree.threshold.astype('f'))
        p=tree.value[:,0,:]
        stacks['prob'].append((p/p.sum(1,keepdims=True)).astype('f'))
        offset+=tree.node_count
    np.savez_compressed(dest,roots=np.asarray(roots,'i4'),**{k:np.concatenate(v)for k,v in stacks.items()})

def run(manifest,dest):
    data=json.loads(manifest.read_text('utf-8-sig'))
    xtrain=[];ytrain=[]
    rng=np.random.default_rng(71)
    for row in data['train']:
        a,z,size,y=sample(row,manifest.parent)
        f=features(a,z,size)
        for k in (0,1,2):
            ids=np.flatnonzero(y.ravel()==k)
            take=rng.choice(ids,min(len(ids),[34000,21000,10000][k]),replace=False)
            xtrain.append(f.reshape(-1,f.shape[-1])[take])
            ytrain.append(y.ravel()[take])
    xtrain=np.concatenate(xtrain);ytrain=np.concatenate(ytrain)
    if set(ytrain)!={0,1,2}:raise ValueError('Need background, ice and channel examples')
    forest=ExtraTreesClassifier(n_estimators=44,max_depth=15,min_samples_leaf=5,
                                class_weight={0:1.,1:1.55,2:4.},random_state=71,n_jobs=4)
    forest.fit(xtrain,ytrain)
    export(forest,dest)
    stats={'seed':71,'samples':np.bincount(ytrain).tolist(),'train':[r['title']for r in data['train']],'test':{}}
    for row in data['test']:
        a,z,size,truth=sample(row,manifest.parent)
        p=predict(a,z,size,dest)
        pred=candidates(p)
        ix=row['target']
        y=truth==ix
        def metrics(m):
            tp=int((m&y).sum())
            return dict(tp=tp,reference=int(y.sum()),prediction=int(m.sum()),iou=round(tp/max(1,(m|y).sum()),4),
                        precision=round(tp/max(1,m.sum()),4),recall=round(tp/max(1,y.sum()),4))
        scores={'raw':metrics(pred[ix-1])}
        if ix==2 and row.get('seeds'):
            scores['seeded']=metrics(follow_river(pred[ix-1],row['seeds'],a.size))
        stats['test'][row['title']]=scores
    print(json.dumps(stats,indent=2))
    return stats
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('manifest',type=Path);ap.add_argument('--out',type=Path,required=True)
    ap.add_argument('--report',type=Path)
    args=ap.parse_args()
    stats=run(args.manifest,args.out)
    if args.report:args.report.write_text(json.dumps(stats,indent=2),encoding='utf8')
