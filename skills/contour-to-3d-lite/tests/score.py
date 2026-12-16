"""Evaluate a released Lite binary on aligned reference packs. The packs contain
base.png, h.npy, desc.json, urls.txt, wc.txt, cover.png. Reference images are used
by this evaluator only and are never placed under the prediction input folder."""
from pathlib import Path
import argparse,json,shutil,hashlib,subprocess,time,tempfile,os
import numpy as np
from scipy.ndimage import label
from PIL import Image

cli=argparse.ArgumentParser()
cli.add_argument("skill",type=Path)
cli.add_argument("cases",type=Path)
cli.add_argument("output",type=Path)
cli.add_argument("--limit",type=int,default=34)
a=cli.parse_args()
exe=(a.skill/"terrain.exe").resolve()
out=a.output.resolve()
out.mkdir(exist_ok=True,parents=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def scores(m,p):
    tp=int(np.count_nonzero(m&p));inter=int(m.sum())+int(p.sum())-tp
    return dict(tp=tp,ref=int(m.sum()),pred=int(p.sum()),union=inter,iou=tp/inter if inter else None)
def sample(folder,meta):
    id=meta['key']
    f=out/'raw'/id
    f.mkdir(exist_ok=True,parents=True)
    start=time.perf_counter()
    with tempfile.TemporaryDirectory(prefix='等高线 便携测试 ') as d:
        d=Path(d)
        for name in ['base.png','h.npy']:shutil.copyfile(folder/name,d/name)
        (d/'project.json').write_text(json.dumps(dict(texture='base.png',dem='h.npy',size_m=[meta['mpp']*(meta['n']-1)]*2)),encoding='utf8')
        env={k:v for k,v in os.environ.items() if k.lower() not in ('path','pythonpath','pythonhome','pythonuserbase','pythonutf8')}
        env['PATH']=r'C:\Windows\system32;C:\Windows'
        q=subprocess.run([str(exe),'segment','project.json','-o',str(f)],cwd=d,capture_output=True,env=env,timeout=180)
        if q.returncode!=0:raise RuntimeError((id,q.returncode,q.stderr.decode(errors='replace')[:400]))
    t=time.perf_counter()-start
    with Image.open(folder/'cover.png')as im:cov=np.asarray(im)
    ice=cov[::3,::3]==70
    ids,n=label(cov==80,np.ones((3,3),bool));keep=np.bincount(ids.ravel())>2000;keep[0]=False
    water=keep[ids][::3,::3]
    pred_i,pred_w=[np.array(Image.open(f/(k+'-extent.png')))>127 for k in ['ice','water']]
    assert ice.shape==pred_i.shape==water.shape==pred_w.shape
    target=meta['target'];cat=['control','ice','river','lake_sea'][target]
    sr=scores(ice,pred_i) if target==1 else scores(water,pred_w)
    if target==0:sr=dict(ice_fraction=float(pred_i.mean()),water_fraction=float(pred_w.mean()))
    else:assert sr['ref']>0
    return dict(key=id,title=meta['title'],group=cat,split=meta['split'],elapsed_s=round(t,3),pixels=pred_w.size,**sr,
                sources=(folder/'urls.txt').read_text().splitlines()+(folder/'wc.txt').read_text().splitlines(),
                sha256={p:sha(folder/p) for p in ['base.png','h.npy','cover.png']})
results=[]
print('Lite',sha(exe),flush=True)
cases=[(p.parent,json.loads(p.read_text(encoding='utf8'))) for p in sorted(a.cases.glob('*/desc.json'))]
cases.sort(key=lambda a:(a[1]['target']==0,a[1]['key']))
for p,m in cases[:a.limit]:
    row=sample(p,m);results.append(row)
    print(len(results),row['key'],row['elapsed_s'],round(row.get('iou',row.get('ice_fraction',0)),5),flush=True)
    (out/'regions.json').write_text(json.dumps(results,indent=2,ensure_ascii=False),encoding='utf8')
s={}
for group in ['ice','river','lake_sea','all']:
    rows=[r['iou'] for r in results if 'iou' in r and group in ('all',r['group'])]
    if rows:s[group]=dict(n=len(rows),macro_iou=float(np.mean(rows)),below_70=sum(k<.7 for k in rows),minimum=float(min(rows)))
record=dict(engine='Contour to 3D Lite / int8 weights, float activations',binary_sha256=sha(exe),
       weights_sha256={k.name:sha(k) for k in sorted((exe.parent/'assets').glob('*.c3d'))},
       metric='IoU by region. Equal weight for each positive region. Six hard controls excluded and reported separately.',
       ref='ESA WorldCover 2021 v200; ice=70, water=80 (8-connected components >2000 samples before 3x decimation).',
       summary=s,regions=results)
(out/'benchmark.json').write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf8')
print(s)

