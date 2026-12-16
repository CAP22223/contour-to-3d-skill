"""Estimate an ice or permanent-water footprint in original texture pixels. No altitude inference."""
import argparse,json,sys,hashlib
from pathlib import Path
from PIL import Image,ImageOps
import numpy as np
from context import segment,ice_caution

def extract(project,target,output):
    root=project.resolve().parent
    if output.exists():raise ValueError('Choose a new output directory')
    def asset(name):
        p=(root/name).resolve()
        if not p.is_relative_to(root)or not p.is_file():raise ValueError('Keep all inputs in the project')
        return p
    cfg=json.loads(project.read_text('utf-8-sig'))
    image=ImageOps.exif_transpose(Image.open(asset(cfg['texture']))).convert('RGB')
    if image.width*image.height>1800000 or min(image.size)<8:raise ValueError('Crop map to 8 px or wider, up to 1.8 MP')
    dem=asset(cfg['dem'])
    if dem.suffix.lower()!='.npy' or cfg.get('height_scale',1)!=1 or cfg.get('height_offset_m',0)!=0 or 'nodata'in cfg:
        raise ValueError('Use an aligned NPY DEM in metres with NoData resolved')
    grid=np.load(dem,allow_pickle=False)
    if grid.ndim!=2 or grid.shape!=image.size[::-1] or not np.isfinite(grid).all():
        raise ValueError('Use a finite elevation grid aligned to every texture pixel')
    spec=cfg.get('surface',{}).copy()
    spec.setdefault('engine','context')
    if any(x in spec for x in ['cover','river_mask','ice_mask']):raise ValueError('Supply a separate prediction project without any labels')
    from choose_engine import choose
    def optional_data(name):
        p=(root/name).resolve()
        if not p.is_relative_to(root):raise ValueError('Keep all inputs in the project')
        return p
    spec,reason=choose(spec,image,optional_data)
    scores,areas,limits=segment(spec,image,grid,cfg['size_m'],asset,Path(__file__).resolve().parents[1]/'assets')
    ix=0 if target=='ice' else 1
    a=areas[ix]
    output.mkdir(parents=True)
    Image.fromarray(a.astype('uint8')*255).save(output/(target+'-candidate.png'))
    Image.fromarray(np.rint(scores[:,:,ix+1]*255).astype('uint8')).save(output/(target+'-score.png'))
    report=dict(engine=spec['engine'],fallback=reason,target=target,pixels=int(a.sum()),fraction=float(a.mean()),threshold=limits[ix],
                review_required=ice_caution(grid,a) if ix==0 else None,
                source_sha256=hashlib.sha256(asset(cfg['texture']).read_bytes()).hexdigest(),
                caution='Inspect alignment and type first. Water may include unrelated rivers, lakes or sea. No water level or snow depth inferred.')
    (output/'prediction.json').write_text(json.dumps(report,indent=2),'utf8')
    return report
if __name__=='__main__':
    arg=argparse.ArgumentParser(description=__doc__)
    arg.add_argument('project',type=Path)
    arg.add_argument('target',choices=['ice','water'])
    arg.add_argument('-o','--out',required=True,type=Path)
    a=arg.parse_args()
    print(json.dumps(extract(a.project,a.target,a.out)))
