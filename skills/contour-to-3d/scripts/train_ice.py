"""Train the ice-focussed ensemble from disjoint scenes. Run from the Skill directory."""
import sys,json,argparse,random,time
from pathlib import Path
from copy import deepcopy
import torch
from torch import nn
from torch.nn import functional as F
from PIL import Image
import numpy as np
from context import snow_features,prepare_inputs
from train_context import Model,Conv,export

class PixelModel(nn.Module):
    """Small receptive field to resist memorising global topology."""
    def __init__(self,c):
        super().__init__()
        self.embed=nn.Sequential(Conv(c,64,1),Conv(64,48,1))
        self.near=nn.Sequential(Conv(48,32),Conv(32,24))
        self.local=nn.Sequential(Conv(24,24),Conv(24,24))
        self.post=nn.Sequential(Conv(c+96,64,1),Conv(64,32,1),nn.Conv2d(32,3,1))
    def forward(self,x):
        embed=self.embed(x);near=self.near(embed)
        inner=self.local(F.avg_pool2d(near,2))
        return self.post(torch.cat([x,embed,near,F.interpolate(inner,scale_factor=2.,mode='bilinear',align_corners=False)],dim=1))

def load(args,gpu):
    scenes=json.loads(args.scenes.read_text('utf8'))
    samples=[];keys=[]
    for r in scenes:
        if r['stage']!='train':continue
        d=(args.scenes.parent/r['key']).resolve()
        if not d.is_relative_to(args.scenes.parent.resolve()):raise ValueError('Unsafe sample name')
        cfg=json.loads((d/'desc.json').read_text('utf8'))
        a=Image.open(d/'base.png').convert('RGB')
        h=np.load(d/'h.npy',allow_pickle=False)
        size=[cfg['mpp']*(n-1)for n in a.size]
        if args.variant=='map':x=prepare_inputs(a,h,size)
        else:x=snow_features(a,h,size,np.load(d/'bands.npy'),np.load(d/'supplement.npy'))
        y=np.asarray(Image.open(d/'cover.png'))[::3,::3]
        if y.shape!=h.shape or y.shape!=x.shape[1:]:raise ValueError('Check alignment')
        out=np.zeros_like(h,dtype='f')
        out[y==0]=-1;out[y==70]=1;out[y==80]=2
        points=[np.argwhere(out==cls)for cls in (1,2)]
        samples.append((torch.from_numpy(np.concatenate([x,out[None]])).to(gpu),points))
        keys.append(r['key'])
    print('Train only',len(samples),keys,flush=True)
    return samples

def fit(a):
    start=time.monotonic()
    torch.manual_seed(a.seed);np.random.seed(a.seed);random.seed(a.seed);torch.set_num_threads(3)
    device=torch.device('cuda' if torch.cuda.is_available() else 'cpu')
    c=16 if a.variant=='map'else 62
    net=PixelModel(c)if a.variant=='local'else Model(c)
    if a.export_only:
        net.load_state_dict(torch.load(a.out.with_suffix('.pt'),map_location='cpu',weights_only=True))
        return export(net.eval(),c,a)
    samples=load(a,device)
    net=net.to(device,memory_format=torch.channels_last)
    shadow=deepcopy(net).requires_grad_(False).eval()
    opt=torch.optim.AdamW(net.parameters(),lr=.002,weight_decay=.005,fused=device.type=='cuda')
    sched=torch.optim.lr_scheduler.OneCycleLR(opt,max_lr=.0028,total_steps=a.steps,pct_start=.07)
    n=112
    weights=torch.tensor([1.,1.16,1.48],device=device)
    for step in range(a.steps):
        batch=[]
        for j in range(a.batch):
            plane,centers=random.choice(samples)
            _,height,width=plane.shape
            pick=[p for p in centers if len(p)>=300]
            if pick and random.random()<.51:
                pts=random.choice(pick)
                y,x=random.choice(pts)
                y=max(0,min(height-n,int(y)-random.randrange(10,n-10)))
                x=max(0,min(width-n,int(x)-random.randrange(10,n-10)))
            else:
                x=random.randrange(0,width-n+1);y=random.randrange(0,height-n+1)
            batch.append(plane[:,y:y+n,x:x+n])
        s=torch.stack(batch)
        if random.random()<.5:s=s.flip(2)
        if random.random()<.5:s=s.flip(3)
        if random.random()<.5:s=s.transpose(2,3)
        x=s[:,:c].contiguous(memory_format=torch.channels_last)
        # Vary absolute altitude while retaining slope and local relief.
        x[:,6]+=torch.randn((a.batch,1,1),device=device)*(.25 if c==16 else .55)
        if c>16:
            if random.random()<.22:x[:,:6]=0
            if random.random()<.18:x[:,6:8]=0
            if random.random()<.12:x[:,36:41]=0
            if random.random()<.11:x[:,0:16]=0
        else:
            x[:,:3]+=torch.randn((a.batch,1,1,1),device=device)*.065
        y=s[:,c].long()
        opt.zero_grad(set_to_none=True)
        with torch.autocast(device_type=device.type,dtype=torch.bfloat16,enabled=device.type=='cuda'):
            logits=net(x)
        logits=logits.float()
        p=logits.softmax(1)
        loss=F.cross_entropy(logits,y,weight=weights,ignore_index=-1)
        for cls in (1,2):
            t=(y==cls).float();q=p[:,cls]*(y!=-1)
            # Each map contributes, even when another image has a very broad ice sheet.
            count=t.sum((1,2))
            dice=1-(2*(q*t).sum((1,2))+4)/((q+t).sum((1,2))+4)
            loss+=(.43 if cls==1 else .3)*(dice*(count>25)).sum()/(1+(count>25).sum())
        loss.backward()
        torch.nn.utils.clip_grad_norm_(net.parameters(),1.6)
        opt.step();sched.step()
        with torch.no_grad():
            torch._foreach_lerp_(list(shadow.parameters()),list(net.parameters()),.025 if step>150 else .25)
            for dst,source in zip(shadow.buffers(),net.buffers()):
                if source.is_floating_point():dst.lerp_(source,.07)
                else:dst.copy_(source)
        if step%250==0:print(a.variant,step,round(loss.item(),4),round(time.monotonic()-start,2),flush=True)
    shadow=shadow.cpu().eval()
    torch.save(shadow.state_dict(),a.out.with_suffix('.pt'))
    export(shadow,c,a)
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('scenes',type=Path)
    p.add_argument('variant',choices=['map','wide','local'])
    p.add_argument('--steps',type=int,default=3000)
    p.add_argument('--seed',type=int,default=145)
    p.add_argument('--batch',type=int,default=16)
    p.add_argument('--out',type=Path,required=True)
    p.add_argument('--export-only',action='store_true')
    fit(p.parse_args())
