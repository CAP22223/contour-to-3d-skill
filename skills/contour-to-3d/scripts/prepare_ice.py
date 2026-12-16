"""Prepare real annual/seasonal ancillary data, without downloading label maps.
This is the explicit network step. All model inference remains offline.
"""
from pathlib import Path
import argparse,io,math,hashlib,zlib,concurrent.futures as cf,json,threading,os,time
import requests,tifffile as tif,numpy as np,pyproj,zstandard,duckdb
from functools import lru_cache
import public_bands as pb

def code(y,x):return ('N'if y>=0 else'S')+str(abs(y)).zfill(2)+('E'if x>=0 else'W')+str(abs(x)).zfill(3)
def cfg(k):return json.loads((k/'desc.json').read_text('utf-8-sig'))
def ext(k):
 c=cfg(k)
 pad=round(4400/c['mpp'])
 lon,lat=pb.grid(dict(c,n=c['n']+2*pad,off=[a-pad for a in c['off']]))
 return lon,lat,pad

def files(k):
 lon,lat,pad=ext(k)
 idx=duckdb.read_parquet(str(index_file))
 return duckdb.sql(f"""select crs,path,utm_west,utm_north,utm_east,utm_south from idx where wgs84_west<{lon[-1]} and wgs84_east>{lon[0]} and wgs84_north>{lat[-1]} and wgs84_south<{lat[0]} and year=2021 order by path""").fetchall()
def make(k,level=1):
 out=k; dst=out/f'alpha{level}.npy'
 if dst.exists():return
 lon,lat,pad=ext(k)
 z=np.full((len(lon),len(lon),64),-128,'i1')
 urls=[]
 for crs,url,west,north,east,south in files(k):
  u=url.replace('s3://us-west-2.opendata.source.coop','https://data.source.coop')
  if not u.startswith("https://data.source.coop/tge-labs/aef/v1/annual/2021/"):raise ValueError("Unexpected source")
  tr=pyproj.Transformer.from_crs(4326,crs,always_xy=True)
  x,y=tr.transform(*np.meshgrid(lon,lat))
  iy,ix=np.where((x>=west)&(x<east)&(y<=north)&(y>south)&(z[:,:,0]==-128))
  if not len(iy): continue
  urls.append(u)
  head=pb.fetch(u,0,131071)
  with tif.TiffFile(io.BytesIO(head))as tf:
   p=tf.pages[level];h=p.tilelength;w=p.tilewidth
   pix=(east-west)/p.imagewidth
   assert int(round(pix))==10*2**level and p.compression==50000 and p.dtype==np.int8 and p.planarconfig==2
   cols=((x[iy,ix]-west)/pix).astype(int)
   matrix=tf.pages[0].geotiff_tags.get('ModelTransformation')
   if matrix:
    assert matrix[0][0]==10 and abs(matrix[1][1])==10 and matrix[0][3]==west
   rows=(((y[iy,ix]-south) if matrix and matrix[1][1]>0 else (north-y[iy,ix]))/pix).astype(int)
   tid=(rows//h)*math.ceil(p.imagewidth/w)+cols//w
   needed=np.unique(tid)
   print(k,crs,len(iy),'tiles',len(needed),flush=True)
   def one(item):
    b,i=item;idx=len(p.dataoffsets)//64*b+i
    size=p.databytecounts[idx];pos=p.dataoffsets[idx]
    if not size:return
    buf=pb.fetch(u,pos,pos+size-1)
    a=np.frombuffer(zstandard.ZstdDecompressor().decompress(buf,max_output_size=h*w),np.int8).reshape(h,w)
    j=tid==i
    z[iy[j],ix[j],b]=a[rows[j]%h,cols[j]%w]
   with cf.ThreadPoolExecutor(6)as pool:list(pool.map(one,[(b,i)for b in range(64)for i in needed]))
 np.save(dst,z)
 (out/'aef.txt').write_text('\n'.join(urls))
 print(k,'valid',round(np.mean(z[:,:,0]!=-128),4),time.ctime(),flush=True)

@lru_cache(150)
def warp(k,epsg,n=0):
 x,y,pad=ext(k)
 if n:x,y=[np.linspace(z[0],z[-1],n)for z in (x,y)]
 tr=pyproj.Transformer.from_crs(4326,epsg,always_xy=True)
 return tr.transform(*np.meshgrid(x,y))
def choices(k):
 records=json.loads((k/'dates.json').read_text())
 c=cfg(k);best={}
 for r in records:
  a=r['properties'];B=r['assets']['swir16']
  x,y=warp(k,a['proj:epsg'],21)
  _,_,u,_,_,v=B['proj:transform']
  poly=r['geometry']['coordinates'][0]
  if len(np.array(poly).shape)!=2:continue
  lon,lat,pad=ext(k)
  xx,yy=np.meshgrid(*[np.linspace(g[0],g[-1],21)for g in (lon,lat)])
  inside=np.zeros_like(xx,bool)
  for (x0,y0),(x1,y1)in zip(poly,poly[1:]):
   if y0!=y1:inside^=((yy>y0)!=(yy>y1))&(xx<x0+(yy-y0)*(x1-x0)/(y1-y0))
  valid=inside&(x>=u)&(x<=u+109780)&(y<=v)&(y>=v-109780)
  if valid.mean()<.68:continue
  day=a['datetime'][:10]
  target='2021-'+('02-28'if c['lat']<0 else ('10-08'if c['lat']<32 else '08-26'))
  delta=abs((np.datetime64(day)-np.datetime64(target)).astype(int))
  score=a['eo:cloud_cover']+a['s2:cloud_shadow_percentage']+.21*delta+90*(1-valid.mean())
  if day not in best or score<best[day][0]:best[day]=(score,r)
 return [r for s,r in sorted(best.values(),key=lambda a:a[0])]

def extract(k,r,band):
 u=r['assets'][band]['href'];ep=r['properties']['proj:epsg']
 X,Y=warp(k,ep);val=np.zeros_like(X,'uint16')
 head=pb.fetch(u,0,32767)
 with tif.TiffFile(io.BytesIO(head))as tf:
  dx,dy,_=tf.pages[0].tags[33550].value
  west,north=tf.pages[0].tags[33922].value[3:5]
  p=tf.pages[1 if dx<15 else 0]
  assert p.predictor in (1,2) and p.compression==8 and p.shape==(5490,5490) and p.dtype==np.uint16
  x=np.floor((X-west)/20).astype(int);y=np.floor((north-Y)/20).astype(int)
  w,h=p.tilewidth,p.tilelength
  valid=(x>=0)&(y>=0)&(x<5490)&(y<5490)
  tid=np.where(valid,y//h*math.ceil(5490/w)+x//w,-1)
  for i in np.unique(tid[valid]):
   offset=p.dataoffsets[i]
   size=p.databytecounts[i]
   if size==0:continue
   buf=pb.fetch(u,offset,offset+size-1)
   tile=np.frombuffer(zlib.decompress(buf),dtype=p.dtype.newbyteorder(tf.byteorder)).reshape(h,w)
   if p.predictor==2:tile=tile.cumsum(axis=1,dtype=p.dtype)
   a,b=np.where(tid==i);val[a,b]=tile[y[a,b]%h,x[a,b]%w]
 return val
def produce(k,nt=4):
 folder=k
 if (folder/'season.npy').exists():return
 c=choices(k)[:nt]
 if not c:return
 tasks=[(r,b)for r in c for b in ['green','swir16']]
 with cf.ThreadPoolExecutor(8)as pool:
  a=np.stack(list(pool.map(lambda q:extract(k,*q),tasks)),axis=-1)
 np.save(folder/'season.npy',a)
 (folder/'season.txt').write_text('\n'.join(r['assets'][b]['href']for r,b in tasks))
 print(k,time.ctime(),np.round(np.mean(a>0,(0,1)),2),flush=True)

def read_sensors(k,extend=False,native=False):
 lon,lat,pad=ext(k)
 stack=np.zeros((len(lon),len(lon),12),'uint16')
 valid=np.zeros((len(lon),len(lon),4),bool)
 links=[]
 for x0 in np.unique(np.floor(lon).astype(int)):
  for y0 in np.unique(np.floor(lat).astype(int)):
   key=code(y0,x0)
   for j,(name,band,lev,nch,off) in enumerate([('swir','SWIR',0,2,4),('rgbnir','S2RGBNIR',int(not native),4,0),('ndvi','NDVI',0,3,6),('vvvhratio','S1VVVHratio',0,3,9)]):
    u=f'https://esa-worldcover-s{1 if off==9 else 2}.s3.eu-central-1.amazonaws.com/{name}/2021/{key[:3]}/ESA_WorldCover_10m_2021_v200_{key}_{band}.tif'
    def cached(a,b):return (pb.cache/(hashlib.md5((u+str(a)+'-'+str(b)).encode()).hexdigest()+'.bin')).exists()
    if not extend and not cached(0,32767):continue
    try:head=pb.fetch(u,0,32767)
    except FileNotFoundError:continue
    links.append(u)
    with tif.TiffFile(io.BytesIO(head))as tf:
     p=tf.pages[lev]
     x=np.floor((lon-x0)*p.imagewidth).astype(int)
     y=np.floor((y0+1-lat)*p.imagelength).astype(int)
     w,h=p.tilewidth,p.tilelength
     for iy in np.unique(y[(y>=0)&(y<p.imagelength)]//h):
      ys=np.flatnonzero((y//h==iy)&(y<p.imagelength))
      ix=np.unique(x[(x>=0)&(x<p.imagewidth)]//w)
      ids=iy*math.ceil(p.imagewidth/w)+ix
      used=set()
      for n in range(len(ix),0,-1):
       for a in range(len(ix)-n+1):
        sub=ids[a:a+n]
        if used.intersection(sub):continue
        s=p.dataoffsets[sub[0]]
        e=p.dataoffsets[sub[-1]]+p.databytecounts[sub[-1]]-1
        if not cached(s,e) and not (extend and n==1):continue
        buf=pb.fetch(u,s,e)
        for col,i in zip(ix[a:a+n],sub):
         used.add(i);left=p.dataoffsets[i]-s
         tile=np.frombuffer(zlib.decompress(buf[left:left+p.databytecounts[i]]),dtype=p.dtype.newbyteorder(tf.byteorder)).reshape(h,w,nch)
         if p.predictor==2:tile=tile.cumsum(axis=1,dtype=p.dtype)
         xs=np.flatnonzero((x//w==col)&(x<p.imagewidth))
         v=tile[np.ix_(y[ys]%h,x[xs]%w)].astype('uint16')
         if off==6:v=np.where(v==255,125,v)
         if off==4:v=np.where(v==255,0,v*40)
         stack[ys[:,None],xs[None,:],off:off+nch]=v
         valid[ys[:,None],xs[None,:],j]=True
 return stack,valid,links

def get(k):
 out=k/'dates.json'
 if out.exists():return
 c=cfg(k);x,y,_=ext(k)
 start,end=('01-16','03-25')if c['lat']<0 else (('09-01','11-20')if c['lat']<32 else ('07-21','09-17'))
 for i in range(4):
  try:
   r=requests.get('https://earth-search.aws.element84.com/v1/search',params={'collections':'sentinel-2-l2a','bbox':','.join(map(str,[x[0],y[-1],x[-1],y[0]])),'datetime':f'2021-{start}T00:00:00Z/2021-{end}T23:59:59Z','limit':'240'},timeout=65)
   r.raise_for_status()
   j=r.json()['features'];out.write_text(json.dumps(j));print(k,len(j),flush=True);return
  except Exception as e:print(k,str(e)[:80],flush=True);time.sleep(2)

def earlier(k,only,extend=True,native=True):
 lon,lat,pad=ext(k)
 stack=np.zeros((len(lon),len(lon),12),'uint16')
 valid=np.zeros((len(lon),len(lon),4),bool)
 links=[]
 for x0 in np.unique(np.floor(lon).astype(int)):
  for y0 in np.unique(np.floor(lat).astype(int)):
   key=code(y0,x0)
   for j,(name,band,lev,nch,off) in enumerate([('swir','SWIR',0,2,4),('rgbnir','S2RGBNIR',int(not native),4,0),('ndvi','NDVI',0,3,6),('vvvhratio','S1VVVHratio',1,3,9)]):
    u=f'https://esa-worldcover-s{1 if off==9 else 2}.s3.eu-central-1.amazonaws.com/{name}/2020/{key[:3]}/ESA_WorldCover_10m_2020_v100_{key}_{band}.tif'
    def cached(a,b):return (pb.cache/(hashlib.md5((u+str(a)+'-'+str(b)).encode()).hexdigest()+'.bin')).exists()
    if off!=only:continue
    try:head=pb.fetch(u,0,32767)
    except FileNotFoundError:continue
    links.append(u)
    with tif.TiffFile(io.BytesIO(head))as tf:
     p=tf.pages[lev]
     x=np.floor((lon-x0)*p.imagewidth).astype(int)
     y=np.floor((y0+1-lat)*p.imagelength).astype(int)
     w,h=p.tilewidth,p.tilelength
     for iy in np.unique(y[(y>=0)&(y<p.imagelength)]//h):
      ys=np.flatnonzero((y//h==iy)&(y<p.imagelength))
      ix=np.unique(x[(x>=0)&(x<p.imagewidth)]//w)
      ids=iy*math.ceil(p.imagewidth/w)+ix
      used=set()
      for n in range(len(ix),0,-1):
       for a in range(len(ix)-n+1):
        sub=ids[a:a+n]
        if used.intersection(sub):continue
        s=p.dataoffsets[sub[0]]
        e=p.dataoffsets[sub[-1]]+p.databytecounts[sub[-1]]-1
        if not cached(s,e) and not (extend and n==1):continue
        buf=pb.fetch(u,s,e)
        for col,i in zip(ix[a:a+n],sub):
         used.add(i);left=p.dataoffsets[i]-s
         tile=np.frombuffer(zlib.decompress(buf[left:left+p.databytecounts[i]]),dtype=p.dtype.newbyteorder(tf.byteorder)).reshape(h,w,nch)
         if p.predictor==2:tile=tile.cumsum(axis=1,dtype=p.dtype)
         xs=np.flatnonzero((x//w==col)&(x<p.imagewidth))
         v=tile[np.ix_(y[ys]%h,x[xs]%w)].astype('uint16')
         if off==6:v=np.where(v==255,125,v)
         if off==4:v=np.where(v==255,0,v*40)
         stack[ys[:,None],xs[None,:],off:off+nch]=v
         valid[ys[:,None],xs[None,:],j]=True
 return stack,valid,links


def main():
 global index_file
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument('extent',type=Path)
 p.add_argument('-o','--out',type=Path,required=True)
 p.add_argument('--cache',type=Path,required=True)
 p.add_argument('--index',type=Path,required=True,help='Local copy of the public AEF index, see references/season.md')
 p.add_argument('--two-years',action='store_true',default=True,help='Include prior-year raw observations (default)')
 a=p.parse_args()
 index_file=a.index.resolve()
 c=json.loads(a.extent.read_text('utf-8-sig'))
 if not index_file.is_file():p.error('Missing AEF index')
 if c['z']!=12 or type(c['n'])!=int or not 64<=c['n']<=640 or not 10<=c['mpp']<=39:
    p.error('Provide a 64–640 pixel square north-up web tile at z12 with mpp in metres per pixel')
 if len(c['off'])!=2 or not all(type(v)==int and v>=0 for v in [c['x0'],c['y0']]+c['off']):p.error('Invalid offsets')
 lon,lat=pb.grid(c)
 if lon.min()<-179 or lon.max()>179 or lat.min()<-59 or lat.max()>73:p.error('Outside supported extent')
 if a.out.exists():p.error('Use a new output directory')
 k=a.out.resolve()
 k.mkdir(parents=True)
 (k/'desc.json').write_text(json.dumps(c))
 pb.cache=a.cache;pb.cache.mkdir(parents=True,exist_ok=True)
 _,_,pad=ext(k)
 # Only spectral and geographic observations. Never request map/ classification assets.
 pb.build(c,k)
 try:pb.build(c,k,True)
 except FileNotFoundError:
    aux,valid,links=read_sensors(k,True,True)
    if not valid[:,:,2].all():raise
    np.save(k/'supplement.npy',aux[pad:-pad,pad:-pad,6:])
    (k/'supplement.txt').write_text('\\n'.join(links))
 get(k)
 if not (k/'dates.json').exists():raise RuntimeError('No STAC response')
 records=choices(k)
 if len(records)<4:raise RuntimeError('Fewer than four suitable dates')
 for g in records[:4]:
    for b in ['green','swir16']:
        if not g['assets'][b]['href'].startswith('https://sentinel-cogs.s3.us-west-2.amazonaws.com/'):
            raise ValueError('Unexpected imagery host')
 produce(k)
 make(k)
 raw,ok,links=read_sensors(k,True,True)
 if not ok[:,:,:3].all():raise RuntimeError('Missing optical coverage')
 previous={}
 if a.two_years:
    arr=[]
    for j,n in [(0,4),(4,2),(6,3),(9,3)]:
        q,mask,refs=earlier(k,j)
        if j!=9 and not mask[pad:-pad,pad:-pad,:3].any(2).all():raise RuntimeError('Insufficient prior-year optical coverage')
        arr.append(q[pad:-pad,pad:-pad,j:j+n])
        links+=refs
    previous['previous']=np.dstack(arr)
 alpha=np.load(k/'alpha1.npy')[pad:-pad,pad:-pad]
 if (alpha==-128).mean()>.1:raise RuntimeError('Missing embedding coverage')
 np.savez_compressed(k/'observations.npz',alpha=alpha,dates=np.load(k/'season.npy')[pad:-pad,pad:-pad],
        native=raw[pad:-pad,pad:-pad,:4],sar=raw[pad:-pad,pad:-pad,9:],**previous)
 (k/'optical.txt').write_text('\\n'.join(links))
 print('Use bands.npy, supplement.npy and observations.npz from',k)
if __name__=='__main__':main()
