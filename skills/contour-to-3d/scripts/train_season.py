"""Cross-area or same-area historical training. Never feed class maps into the network."""
import random,math,argparse,time,json,sys
from pathlib import Path
from copy import deepcopy
import numpy as np
import torch
import torch.nn as nn
import torch.nn.functional as F
from train_context import Conv,export,Model
from seasonal import features

class Local(nn.Module):
    def __init__(self,c):
        super().__init__()
        self.raw=nn.Sequential(Conv(c,96,1),Conv(96,64,1))
        self.shape=nn.Sequential(Conv(64,40),Conv(40,32),Conv(32,24))
        self.wide=nn.Sequential(Conv(24,24),Conv(24,24))
        self.out=nn.Sequential(Conv(112+c,64,1),Conv(64,32,1),nn.Conv2d(32,2,1))
    def forward(self,x):
        f=self.raw(x);s=self.shape(f)
        w=self.wide(F.avg_pool2d(s,2))
        return self.out(torch.cat([x,f,s,F.interpolate(w,scale_factor=2.,mode='bilinear',align_corners=False)],dim=1))

def train(a):
    torch.manual_seed(a.seed);random.seed(a.seed);np.random.seed(a.seed)
    torch.set_num_threads(3)
    device=torch.device('cuda' if torch.cuda.is_available() else 'cpu')
    samples=[];n=a.patch;c=200 if a.twoyears else 168 if a.sar else (160 if a.native else 139)
    for r in json.loads(a.manifest.read_text('utf8')):
        p=a.manifest.parent/r['key']
        def get(n):return np.load(p/(n+'.npy'),allow_pickle=False)
        y=get('y');valid=get('ok')&(y>0)
        pad=r['pad'];margin=math.floor(1200/r['mpp'])
        edge=pad-margin
        if edge<=0 or y[edge:-edge,edge:-edge].any():raise ValueError('Exclusion zone violated')
        if a.history:
            # Time-split experiment. Old-year annotations as targets only on the same
            # landscape, never read any 2021 reference within the reserved footprints.
            previous=get('historic')
            y=previous if a.history_only else np.where(y>0,y,previous)
            valid=get('ok')&(y>0)
        x=features(get('s'),get('h'),r['mpp'],get('alpha1'),get('season'),get('native')if a.native or a.sar else None,get('sar')if a.sar else None,np.dstack([get('raw20_'+str(b))for b in [0,4,6,9]])if a.twoyears else None)
        # All locations without an allowed training target are suppressed.
        x[:,~valid]=0
        t=np.where(valid,y==70,-1).astype('f')
        centers=[np.argwhere(valid)]
        centers.extend([q for q in (np.argwhere(t==1),np.argwhere(t==0))if len(q)>3500])
        samples.append((torch.as_tensor(np.concatenate([x,t[None]]),device=device,dtype=torch.float16),centers))
        print('train',r['key'],int(valid.sum()),int((t==1).sum()),flush=True)
        del x
    net=Local(c)if not a.wide else Model(c)
    net=net.to(device,memory_format=torch.channels_last)
    avg=deepcopy(net).eval().requires_grad_(False)
    if a.resume:
        net.load_state_dict(torch.load(a.resume,map_location=device,weights_only=True))
        avg.load_state_dict(net.state_dict())
    opt=torch.optim.AdamW(net.parameters(),lr=.002,weight_decay=.008,fused=device.type=='cuda')
    sched=torch.optim.lr_scheduler.OneCycleLR(opt,max_lr=.0016 if a.resume else .0028,total_steps=a.steps,pct_start=.075)
    start=time.perf_counter()
    for i in range(a.steps):
        patches=[]
        for j in range(a.batch):
            mat,locs=random.choice(samples)
            y,x=random.choice(random.choice(locs))
            u=max(0,min(int(x)-random.randrange(12,n-12),mat.shape[2]-n));v=max(0,min(int(y)-random.randrange(12,n-12),mat.shape[1]-n))
            patches.append(mat[:,v:v+n,u:u+n])
        b=torch.stack(patches).float()
        if not a.fixed and random.random()<.5:b=b.flip(2)
        if not a.fixed and random.random()<.5:b=b.flip(3)
        if not a.fixed and random.random()<.5:b=b.transpose(2,3)
        x=b[:,:c].contiguous(memory_format=torch.channels_last)
        y=b[:,c].long()
        if random.random()<a.drop:x[:,51:115]=0
        if random.random()<a.drop:x[:,115:139]=0
        if random.random()<a.drop/2:x[:,24:27]=0
        if not a.fixed and random.random()<.35:
            order=torch.randperm(4,device=device)
            for j in [115,123,131]:x[:,j:j+4]=x[:,j+order]
        opt.zero_grad(set_to_none=True)
        with torch.autocast(device_type=device.type,dtype=torch.bfloat16,enabled=device.type=='cuda'):
            logits=net(x)[:,:2]
        logits=logits.float()
        ce=F.cross_entropy(logits,y,ignore_index=-1)
        q=logits.softmax(1)[:,1]*(y>=0);t=(y==1).float()
        dice=1-(2*(q*t).sum()+10)/(q.sum()+t.sum()+10)
        loss=ce+.32*dice
        loss.backward()
        torch.nn.utils.clip_grad_norm_(net.parameters(),2.)
        opt.step();sched.step()
        with torch.no_grad():
            torch._foreach_lerp_(list(avg.parameters()),list(net.parameters()),.04 if i>100 else .3)
            if i%10==0:
                for dst,src in zip(avg.buffers(),net.buffers()):dst.copy_(src)
        if (i+1)%300==0:print(i+1,round(float(loss.detach()),4),round(time.perf_counter()-start,1),flush=True)
    torch.save(avg.cpu().state_dict(),a.out.with_suffix('.pt'))
    export(avg,c,a)
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('manifest',type=Path)
    ap.add_argument('--out',required=True,type=Path)
    ap.add_argument('--seed',type=int,default=128)
    ap.add_argument('--drop',type=float,default=.1)
    ap.add_argument('--wide',action='store_true')
    ap.add_argument('--native',action='store_true')
    ap.add_argument('--steps',type=int,default=2150)
    ap.add_argument('--batch',type=int,default=18)
    ap.add_argument('--patch',type=int,default=76)
    ap.add_argument('--sar',action='store_true')
    ap.add_argument('--history',action='store_true')
    ap.add_argument('--resume',type=Path)
    ap.add_argument('--fixed',action='store_true')
    ap.add_argument('--twoyears',action='store_true')
    ap.add_argument('--history-only',action='store_true')
    train(ap.parse_args())
