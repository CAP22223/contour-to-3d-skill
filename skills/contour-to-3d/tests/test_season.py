import tempfile,sys,unittest
from pathlib import Path
import numpy as np
from PIL import Image
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'scripts'))
from choose_engine import choose
from context import segment
class SeasonTest(unittest.TestCase):
    def setUp(self):
        temp=tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root=Path(temp.name);self.asset=lambda f:self.root/f
        self.im=Image.new('RGB',(48,48),'white')
        self.h=np.arange(48**2,dtype='f').reshape(48,48)
        self.s=dict(engine='auto',bands='b.npy',supplement='s.npy',observations='x.npz')
        self.d=dict(alpha=np.ones((48,48,64),'i1'))
        for n,c in [('native',4),('dates',8),('sar',3),('previous',12)]:self.d[n]=np.full((48,48,c),1630,'u2')
        np.save(self.asset('b.npy'),np.full((48,48,6),1800,'u2'))
        a=np.full((48,48,6),138,'u2');a[:,:,3:]=32000
        np.save(self.asset('s.npy'),a)
        np.savez(self.asset('x.npz'),**self.d)
    def run_model(self,mode):
        return segment({**self.s,'engine':mode},self.im,self.h,[1128,1128],self.asset,Path(__file__).resolve().parents[1]/'assets')
    def test_route(self):
        self.assertEqual(choose(self.s,self.im,self.asset)[0]['engine'],'seasonal')
        self.assertEqual(choose({**self.s,'observations':'missing.npz'},self.im,self.asset)[0]['engine'],'adaptive')
    def test_reject_label(self):
        np.savez(self.asset('x.npz'),**self.d,cover=np.zeros((48,48)))
        with self.assertRaises(ValueError):self.run_model('regional')
    def test_frozen_water(self):
        try:import onnxruntime
        except ImportError:self.skipTest('optional runtime')
        a,b,_=self.run_model('adaptive')
        for n in ['seasonal','regional']:
            x,y,lim=self.run_model(n)
            self.assertTrue(np.array_equal(x[:,:,2],a[:,:,2]))
            self.assertTrue(np.array_equal(y[1],b[1]))
            self.assertTrue(np.isfinite(x).all())
