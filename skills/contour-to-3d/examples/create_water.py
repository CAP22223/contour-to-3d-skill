"""Synthetic height fixture: a sea, a closed lake and an elevated inner island."""
from pathlib import Path
import json
import numpy as np
from PIL import Image

def generate(folder):
    folder.mkdir(parents=True,exist_ok=True)
    y,x=np.mgrid[-120:121,-140:141]
    r=np.hypot(x*0.79,y)
    coast=96+6*np.sin(x/15)+11*np.sin(y/21)
    radius=np.hypot(x+9,y-4)
    island= np.hypot(x+28,y-6)<9
    sea=r>=coast
    lake=(radius<=34)&~island
    high=np.maximum(1,320*(1-r/coast)+110*np.cos(x/13)*np.sin(y/22))
    high[island]=218
    high[lake]=160
    high[sea]=0
    np.save(folder/'height.npy',high.astype('float32'))
    for key,mask in [('sea',sea),('lake',lake)]:
        Image.fromarray(mask.astype('uint8')*255).save(folder/(key+'.png'))
    cfg=dict(title='双水面验证',subtitle='Synthetic island  ·  two water levels',
             size_m=[7000,6000],exaggeration=2.8,resolution=211,dem='height.npy',
             water=[dict(kind='sea',mask='sea.png',level_m=0),dict(kind='lake',mask='lake.png',level_m=160)],
             labels='labels.json',sources=['Synthetic test only. No real place or elevation.'])
    labels=[dict(name='湖心岛',local='Island',xy=[112,126]),dict(name='内湖',local='Lake',xy=[147,125]),dict(name='外海',local='Sea',xy=[36,36])]
    (folder/'labels.json').write_text(json.dumps(dict(labels=labels),ensure_ascii=False,indent=2),encoding='utf8')
    (folder/'project.json').write_text(json.dumps(cfg,ensure_ascii=False,indent=2),encoding='utf8')
if __name__=='__main__':
    generate(Path(__file__).resolve().parent/'water')
