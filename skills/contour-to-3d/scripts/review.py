"""Make a visual review record, validate host-model evidence and refine proposals locally."""
import hashlib,json,argparse
from pathlib import Path
import numpy as np
from PIL import Image, ImageOps
from scipy import ndimage as nd

def identity(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def read_review(item,texture,expected):
    if not expected or str(item.get('sha256','')).lower()!=expected.lower():
        raise ValueError('Review is missing or belongs to a different texture. Run review.py again.')
    k=item.get('kind')
    if k not in ('river','ice'):raise ValueError('Ambiguous surface. Obtain additional map evidence or a verified mask.')
    if item.get('method') not in ('vision','pixel-tools','manual') or not str(item.get('evidence','')).strip():
        raise ValueError('Provide a real observation and method, or return unknown')
    evidence={}
    for j,n in [('positive',2),('negative',1)]:
        pts=np.asarray(item.get(j,[]),float)
        if pts.ndim!=2 or pts.shape[1]!=2 or not(n<=len(pts)<=128) or not np.isfinite(pts).all() or (pts!=np.floor(pts)).any():
            raise ValueError('Expected at least two positive and one negative integer pixel pairs')
        if (pts<0).any() or (pts>=[texture.width,texture.height]).any():
            raise ValueError('Review points outside original texture')
        evidence[j]=[tuple(map(int,p))for p in pts]
    allpts=evidence['positive']+evidence['negative']
    if len(set(allpts))<len(allpts):raise ValueError('Conflicting or duplicate review points')
    return k,evidence

def check_support(item,texture,mask,expected,radius=4):
    k,ev=read_review(item,texture,expected)
    mh,mw=mask.shape
    def point(p):
        x,y=p
        return (round(y*(mh-1)/(texture.height-1)),round(x*(mw-1)/(texture.width-1)))
    rows=[]
    for name,pts in ev.items():
        for p in pts:
            y,x=point(p);hit=bool(mask[y,x])
            ry=round(radius*(mh-1)/(texture.height-1));rx=round(radius*(mw-1)/(texture.width-1))
            vicinity=mask[max(0,y-ry):y+ry+1,max(0,x-rx):x+rx+1]
            ok=hit==(name=='positive')
            rows.append(dict(xy=list(p),type=name,exact=ok,
                             nearby=bool(vicinity.any()if name=='positive'else not vicinity.all())))
    return dict(kind=k,method=item['method'],evidence=item['evidence'],sha256=item['sha256'],points=rows,
                exact=sum(x['exact']for x in rows),total=len(rows),conflicts=[x for x in rows if not x['exact']])

def guided(item,texture,prob,expected,thresholds):
    """Local similarity votes are bounded. Neither observations nor unknowns are training targets."""
    from surface import prune,EIGHT
    k,ev=read_review(item,texture,expected)
    ice=k=='ice'
    score=prob[:,:,1 if ice else 2].copy()
    base=float(thresholds[0 if ice else 1])
    rgb=np.asarray(texture.convert('RGB'),dtype='f')/255.
    # Learn the local map's fills from the actual colours under reviewed points.
    # Avoid giving the host authority to create classes from plain white or blue ink.
    r,g,b=rgb.transpose(2,0,1)
    colour=np.stack([(r+g+b)/3,b-r,g-r],axis=-1)
    def support(points):
        answer=np.zeros_like(score)
        for x,y in points:
            diff=(colour-colour[y,x]) / np.array([.065,.057,.052],dtype='f')
            np.maximum(answer,np.exp(-.5*np.sum(diff**2,axis=2)),out=answer)
        return answer
    yes=support(ev['positive']);no=support(ev['negative'])
    vote=nd.gaussian_filter(yes-no,1.3 if ice else .7)
    # Model clicks may remove weak fragments, never expand the predicted water area.
    adjusted=score-.18*(1.-np.clip(vote,0.,1.))
    usable=[(x,y)for x,y in ev['positive'] if np.max(score[max(0,y-4):y+5,max(0,x-4):x+5])>=max(.12,base*.5)]
    if len(usable)<2 or len(usable)*2<len(ev['positive']):
        raise ValueError('Not enough independent evidence at review points. Recheck the map, do not force an overlay.')
    if ice:
        # Use reviewed ice points as a semantic gate, not as automatic snowline edits.
        chosen=prune(nd.gaussian_filter(score,.8)>=base,12)
    else:
        # A weak, map-supported corridor associates pieces divided by lettering.
        # Reporting preserves physical gaps. No straight interpolation across dry pixels.
        support_mask=score>=base*.35
        support_mask=nd.binary_closing(np.pad(support_mask,1,mode='edge'),EIGHT)[1:-1,1:-1]
        labels,_=nd.label(support_mask,EIGHT)
        selected=set()
        for x,y in usable:
            j0,i0=max(0,y-5),max(0,x-5)
            sy,sx=np.nonzero(support_mask[j0:y+6,i0:x+6])
            if not len(sx):continue
            d=(sx+i0-x)**2+(sy+j0-y)**2
            j=np.argmin(d)
            if d[j]<=25:selected.add(labels[j0+sy[j],i0+sx[j]])
        if not selected:raise ValueError('No supported river component near reviewed points')
        # Keep the high-confidence core even when the colour sampling missed a bend.
        chosen=((adjusted>=base)|(score>=.72))&np.isin(labels,list(selected))
        chosen=prune(chosen,4)
    if not chosen.any():raise ValueError('No surface survived review')
    return k,chosen

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('image',type=Path)
    ap.add_argument('-o','--out',type=Path,required=True)
    a=ap.parse_args()
    if a.out.exists() or a.out.suffix.lower()!='.json':ap.error('Use a new JSON path; reviews are never overwritten')
    with Image.open(a.image)as im:
        im=ImageOps.exif_transpose(im)
        data=dict(kind='unknown',method='unavailable',evidence='',sha256=identity(a.image),
                  pixels=[im.width,im.height],positive=[],negative=[])
    a.out.write_text(json.dumps(data,indent=2),encoding='utf8')
    print(json.dumps(data))
if __name__=='__main__':main()
