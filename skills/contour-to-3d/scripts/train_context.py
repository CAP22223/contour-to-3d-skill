"""Optional supervised training. PyTorch for training only, ONNX for export."""
import sys,json,os,argparse,math,random,time
from pathlib import Path
import numpy as np
import torch
from torch import nn
import torch.nn.functional as F
from PIL import Image
from context import prepare_inputs
class Conv(nn.Sequential):
    def __init__(self,a,b,ks=3):
        super().__init__(nn.Conv2d(a,b,ks,padding=ks//2,bias=False),nn.BatchNorm2d(b),nn.SiLU())
class Pair(nn.Sequential):
    def __init__(self,a,b):
        super().__init__(Conv(a,b),Conv(b,b))
class Model(nn.Module):
    def __init__(self,c):
        super().__init__()
        self.a=Pair(c,24);self.b=Pair(24,40);self.c=Pair(40,64);self.d=Pair(64,96)
        self.r=Pair(96+64,64);self.s=Pair(64+40,40);self.t=Pair(40+24,24)
        self.u=nn.Sequential(Conv(24+c,24),nn.Conv2d(24,3,1))
    def forward(self,x):
        def down(y):return F.avg_pool2d(y,2)
        def cat(y,z):return torch.cat((F.interpolate(y,scale_factor=2.,mode='bilinear',align_corners=False),z),1)
        a=self.a(x);b=self.b(down(a));c=self.c(down(b));d=self.d(down(c))
        r=self.r(cat(d,c));s=self.s(cat(r,b));t=self.t(cat(s,a))
        return self.u(torch.cat((t,x),1))
def train(args):
    start=time.time()
    seed=args.seed
    random.seed(seed);np.random.seed(seed);torch.manual_seed(seed)
    use_sat=args.variant!='map'
    gpu=torch.device('cuda' if torch.cuda.is_available() else 'cpu')
    torch.set_num_threads(3)
    C={'fusion':42,'spectral':30,'map':16}[args.variant]
    print('starting',args.variant,gpu,flush=True)
    samples=[];chosen=[];centers=[];n=112
    for r in json.loads(args.scenes.read_text('utf8')):
        if r['stage']!='train':continue
        d=(args.scenes.parent/r['key']).resolve()
        if not d.is_relative_to(args.scenes.parent.resolve()):raise ValueError('Unsafe scene path')
        info=json.loads((d/'desc.json').read_text('utf8'))
        a=Image.open(d/'base.png').convert('RGB')
        h=np.load(d/'h.npy')
        b=np.load(d/'bands.npy')if use_sat else None
        inp=prepare_inputs(a,h,[(a.width-1)*info['mpp'],(a.height-1)*info['mpp']],b,np.load(d/'supplement.npy') if C==42 else None)
        ref=np.asarray(Image.open(d/'cover.png'))[::3,::3]
        assert ref.shape==h.shape==inp.shape[1:]
        target=np.zeros(h.shape,'f')
        target[ref==70]=1;target[ref==80]=2;target[ref==0]=-1
        cls=2 if r['target']==3 else r['target']
        points=np.column_stack(np.where(target==cls))if cls else np.empty((0,2))
        centers.append(points)
        samples.append(torch.from_numpy(np.concatenate([inp,target[None]])).to(gpu))
        chosen.append(r['key'])
    print('training',len(chosen),chosen,flush=True)
    model=Model(C).to(gpu,memory_format=torch.channels_last)
    opt=torch.optim.AdamW(model.parameters(),lr=.002,weight_decay=.001,fused=gpu.type=='cuda')
    sched=torch.optim.lr_scheduler.OneCycleLR(opt,max_lr=.003,total_steps=args.steps,pct_start=.08)
    W=torch.tensor([1.,1.2,1.7],device=gpu)
    from copy import deepcopy
    avg=deepcopy(model).eval().requires_grad_(False)
    for step in range(args.steps):
        patches=[]
        for j in range(args.batch):
            i=random.randrange(len(samples))
            plane=samples[i];_,h,w=plane.shape
            if random.random()<.55 and len(centers[i]):
                y,x=centers[i][random.randrange(len(centers[i]))]
                y=int(np.clip(y-random.randrange(12,n-12),0,h-n))
                x=int(np.clip(x-random.randrange(12,n-12),0,w-n))
            else:y=random.randint(0,h-n);x=random.randint(0,w-n)
            patches.append(plane[:,y:y+n,x:x+n])
        batch=torch.stack(patches)
        if random.random()<.5:batch=batch.flip(3)
        if random.random()<.5:batch=batch.flip(2)
        if random.random()<.5:batch=batch.transpose(2,3)
        x=batch[:,:C].contiguous(memory_format=torch.channels_last)
        if use_sat and random.random()<.18:x[:,:6]=0
        target=batch[:,C].long()
        opt.zero_grad(set_to_none=True)
        with torch.autocast(device_type=gpu.type,dtype=torch.bfloat16,enabled=gpu.type=='cuda'):
            logits=model(x)
        logits=logits.float()
        loss=F.cross_entropy(logits,target,weight=W,ignore_index=-1)
        p=logits.softmax(1)
        for cls in (1,2):
            t=(target==cls).float();q=p[:,cls]*(target!=-1)
            loss+=.27*(1-(2*(q*t).sum()+2)/(q.sum()+t.sum()+2))
        loss.backward()
        torch.nn.utils.clip_grad_norm_(model.parameters(),1.75)
        opt.step();sched.step()
        with torch.no_grad():
            for a,b in zip(avg.parameters(),model.parameters()):a.lerp_(b,.035 if step>100 else .3)
            for a,b in zip(avg.buffers(),model.buffers()):a.copy_(b)
        if not step%150:print(step,round(loss.item(),4),round(time.time()-start,1),flush=True)
    avg=avg.to('cpu').eval()
    torch.save(avg.state_dict(),args.out.with_suffix('.pt'))
    export(avg,C,args)
def export(avg,C,args):
    x=torch.randn((1,C,112,112))
    torch.onnx.export(avg,x,str(args.out),input_names=['image'],output_names=['logits'],
      dynamic_axes={'image':{2:'h',3:'w'},'logits':{2:'h',3:'w'}},opset_version=17,dynamo=False)
    print('exported',args.out,flush=True)
if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('scenes',type=Path)
    parser.add_argument('variant',choices=['spectral','map','fusion'])
    parser.add_argument('--steps',type=int,default=1650);parser.add_argument('--batch',type=int,default=16)
    parser.add_argument('--seed',type=int,default=81)
    parser.add_argument('--out',type=Path,required=True)
    parser.add_argument('--export-only',action='store_true')
    a=parser.parse_args()
    if a.export_only:
        c={'fusion':42,'spectral':30,'map':16}[a.variant]
        model=Model(c);model.load_state_dict(torch.load(a.out.with_suffix('.pt'),map_location='cpu',weights_only=True));export(model.eval(),c,a)
    else:train(a)
