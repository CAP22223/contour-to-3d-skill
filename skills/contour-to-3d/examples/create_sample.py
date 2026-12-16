"""Generate small public synthetic fixtures. No outside files or network."""
from pathlib import Path
import json,math
from PIL import Image,ImageDraw

def generate(folder):
    folder.mkdir(parents=True,exist_ok=True)
    pic=Image.new('RGB',(481,481),'#fff7dc')
    draw=ImageDraw.Draw(pic)
    seeds=[];features=[]
    for r in range(210,0,-30):
        z=240-r
        draw.ellipse((240-r,240-r,240+r,240+r),outline='#885228',width=1)
        seeds.append([240+r,240,z])
        coords=[[round(240+r*math.cos(i*math.pi/90),4),round(240+r*math.sin(i*math.pi/90),4)]for i in range(181)]
        features.append(dict(type='Feature',properties=dict(elevation=z),geometry=dict(type='LineString',coordinates=coords)))
    pic.save(folder/'map.png')
    cfg=dict(title='等高线标定样例',subtitle='Synthetic cone  ·  30 m contours',texture='map.png',size_m=[4800,4800],
             resolution=161,points=[[240,240,240]],interval_m=30,exaggeration=5,style=0,labels=[dict(name='峰顶 · 240 m',xy=[240,240])],
             sources=['Synthetic cone: elevation in metres = 240 − radius in pixels, inside radius 210. Entirely synthetic.'])
    cases={'raster':dict(raster=dict(color='#885228',tolerance=12,seeds=seeds)),
           'vector':dict(lines='lines.geojson',space='pixels')}
    (folder/'lines.geojson').write_text(json.dumps(dict(type='FeatureCollection',features=features)),encoding='utf8')
    for case,extra in cases.items():
        (folder/(case+'.json')).write_text(json.dumps(dict(cfg,**extra),ensure_ascii=False,indent=2),encoding='utf8')
if __name__=='__main__':
    generate(Path(__file__).resolve().parent/'cone')
