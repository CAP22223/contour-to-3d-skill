"""Download only public Sentinel-2 colour bands that intersect north-up Slippy Map extents."""
from pathlib import Path
import math,io,json,time,threading,hashlib,zlib
from concurrent.futures import ThreadPoolExecutor
import requests
import numpy as np
import tifffile as tif
cache=None
lock=threading.Lock()
def fetch(u,a,b):
 f=cache/(hashlib.md5((u+str(a)+'-'+str(b)).encode()).hexdigest()+'.bin')
 if f.exists():return f.read_bytes()
 for j in range(4):
  try:
   with requests.get(u,headers={'Range':f'bytes={a}-{b}'},timeout=(6,32),stream=True)as r:
    if r.status_code==404:raise FileNotFoundError(u)
    if r.status_code==206 and r.headers['Content-Range'].startswith(f'bytes {a}-{b}/'):
     raw=r.content
     if len(raw)==b-a+1:
      with lock:f.write_bytes(raw)
      return raw
  except FileNotFoundError:raise
  except Exception as e:last=str(e)
  time.sleep(.4+j)
 raise Exception(f'{u}:{a}-{b}')
def grid(c):
 n=c.get('n',530)
 x,y=[256*np.array([c['x0'],c['y0']])[i]+c['off'][i]+np.arange(n)+.5 for i in range(2)]
 scale=256*2**c['z']
 return x*360./scale-180,np.rad2deg(np.arctan(np.sinh(np.pi*(1-2*y/scale))))
def build(c,d,extra=False):
 out='supplement' if extra else 'bands'
 if (d/(out+'.npy')).exists():return
 lon,lat=grid(c);n=len(lon)
 stack=np.zeros((n,n,6),'uint16')
 links=[]
 for x0 in np.unique(np.floor(lon).astype('i')):
  for y0 in np.unique(np.floor(lat).astype('i')):
   key=('N'if y0>=0 else'S')+str(abs(y0)).zfill(2)+('E'if x0>=0 else'W')+str(abs(x0)).zfill(3)
   for name,band,lev,nch,off in ([('ndvi','NDVI',0,3,0),('vvvhratio','S1VVVHratio',1,3,3)] if extra else [('swir','SWIR',0,2,4),('rgbnir','S2RGBNIR',1,4,0)]):
    u=f'https://esa-worldcover-s{1 if extra and off else 2}.s3.eu-central-1.amazonaws.com/{name}/2021/{key[:3]}/ESA_WorldCover_10m_2021_v200_{key}_{band}.tif'
    links.append(u)
    head=fetch(u,0,32767)
    with tif.TiffFile(io.BytesIO(head))as tf:
     p=tf.pages[lev]
     expected=12000 if extra and not off else 6000
     if p.shape!=(expected,expected,nch) or p.compression!=8 or p.planarconfig!=1 or p.predictor not in [1,2]:raise ValueError('Unsupported source encoding')
     x=np.floor((lon-x0)*p.imagewidth).astype(int)
     y=np.floor((y0+1-lat)*p.imagelength).astype(int)
     w,h=p.tilewidth,p.tilelength
     for iy in np.unique(y[(y>=0)&(y<p.imagelength)]//h):
      ys=np.flatnonzero((y//h==iy)&(y<p.imagelength))
      ix=np.unique(x[(x>=0)&(x<p.imagewidth)]//w)
      ids=iy*math.ceil(p.imagewidth/w)+ix
      s=p.dataoffsets[ids[0]]
      e=p.dataoffsets[ids[-1]]+p.databytecounts[ids[-1]]-1
      raw=fetch(u,s,e)
      for col,k in zip(ix,ids):
       left=p.dataoffsets[k]-s
       tile=np.frombuffer(zlib.decompress(raw[left:left+p.databytecounts[k]]),dtype=p.dtype.newbyteorder(tf.byteorder)).reshape(h,w,nch)
       if p.predictor==2:tile=tile.cumsum(axis=1,dtype=p.dtype)
       xs=np.flatnonzero((x//w==col)&(x<p.imagewidth))
       v=tile[np.ix_(y[ys]%h,x[xs]%w)].astype('uint16')
       if extra and off==0:v=np.where(v==255,125,v)
       if off==4:v=np.where(v==255,0,v*40)
       stack[ys[:,None],xs[None,:],off:off+nch]=v
 if np.mean(stack[:,:,:3]>0)<.12:raise ValueError('Not enough data')
 (d/(out+'.txt')).write_text('\n'.join(links))
 np.save(d/(out+'.npy'),stack)
 print(out,stack.shape,flush=True)

def main():
 import argparse
 ap=argparse.ArgumentParser(description=__doc__)
 ap.add_argument('extent',type=Path,help='North-up square XYZ z12 extent descriptor')
 ap.add_argument('-o','--out',required=True,type=Path)
 ap.add_argument('--fusion',action='store_true')
 ap.add_argument('--cache',type=Path,required=True)
 args=ap.parse_args()
 global cache
 cache=args.cache
 c=json.loads(args.extent.read_text('utf-8-sig'))
 if c['z']!=12 or not isinstance(c['n'],int) or not 32<=c['n']<=1024:
    raise ValueError('Validated on z12 only. Supply the pixel width of a square crop, 32 to 1024.')
 if len(c['off'])!=2 or not all(type(v)==int and v>=0 for v in [c['x0'],c['y0']]+c['off']):
    raise ValueError('Supply nonnegative integer tile and pixel offsets')
 lon,lat=grid(c)
 if lon.max()>=180 or lat.min()<-60 or lat.max()>84:raise ValueError('Extent not supported')
 if args.out.exists():raise ValueError('Choose a new folder for the aligned files')
 cache.mkdir(exist_ok=True,parents=True);args.out.mkdir(parents=True)
 build(c,args.out)
 if args.fusion:build(c,args.out,True)
if __name__=='__main__':main()

