import sys,json,tempfile,unittest
from pathlib import Path
import importlib.util
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'scripts'))
import context
from surface import resolve
from segment import extract

class ContextTests(unittest.TestCase):
    def setUp(self):
        self.image=Image.new('RGB',(57,51),'#98ddeb')
        self.h=np.zeros((51,57),'f')
        self.rgb=np.full((51,57,6),1500,dtype=np.uint16)
        self.ex=np.full_like(self.rgb,120)
        self.ex[:,:,3:]=35000
    def test_input_shapes(self):
        for opt,n in [((),16),((self.rgb,),30),((self.rgb,self.ex),42)]:
            x=context.prepare_inputs(self.image,self.h,[1200,1100],*opt)
            self.assertEqual(x.shape,(n,51,57))
            self.assertTrue(np.isfinite(x).all())
    def test_refuse_wrong_extent(self):
        with self.assertRaises(ValueError):context.prepare_inputs(self.image,self.h,[1200,1100],self.rgb[:-1])
        with self.assertRaises(ValueError):context.prepare_inputs(self.image,self.h,[1200,1100],self.rgb,np.ones_like(self.ex)*260)
    def test_require_input(self):
        with self.assertRaisesRegex(ValueError,'Missing aligned'):
            context.segment({'engine':'spectral'},self.image,self.h,[1000,1000],Path,root/'assets')
    @unittest.skipUnless(importlib.util.find_spec('onnxruntime'),'optional ONNX runtime')
    def test_each_runtime(self):
        with tempfile.TemporaryDirectory() as tmp:
            d=Path(tmp)
            np.save(d/'b.npy',self.rgb)
            np.save(d/'s.npy',self.ex)
            for key in json.loads((root/'assets/context.json').read_text()):
                spec={'engine':key}
                if key not in ('context','relief'):spec['bands']='b.npy'
                if key in ('fusion','icefusion','adaptive'):spec['supplement']='s.npy'
                p,areas,t=context.segment(spec,self.image,self.h,[1800,1700],lambda n:d/n,root/'assets')
                if key in ('relief','icefusion','adaptive'):
                    self.assertTrue(np.isfinite(p).all() and p.min()>=0 and p.max()<=1.000001)
                    np.testing.assert_allclose(p[:,:,0],np.maximum(0.,1-p[:,:,1]-p[:,:,2]),atol=1e-5)
                else:np.testing.assert_allclose(p.sum(2),1.,atol=1e-5)
                self.assertEqual(p.shape,(51,57,3))
                self.assertEqual(areas[0].shape,(51,57))
                self.assertEqual(len(t),2)
    @unittest.skipUnless(importlib.util.find_spec('onnxruntime'),'optional ONNX runtime')
    def test_no_overwrite_or_reference_leak(self):
        with tempfile.TemporaryDirectory() as tmp:
            d=Path(tmp)
            self.image.save(d/'map.png')
            np.save(d/'h.npy',self.h)
            p=d/'project.json'
            cfg=dict(texture='map.png',dem='h.npy',size_m=[1800,1700])
            p.write_text(json.dumps(cfg))
            extract(p,'water',d/'test')
            self.assertTrue((d/'test/water-candidate.png').is_file())
            with self.assertRaises(ValueError):extract(p,'ice',d/'test')
            cfg['surface']=dict(cover='truth.png')
            p.write_text(json.dumps(cfg))
            with self.assertRaisesRegex(ValueError,'without any labels'):extract(p,'ice',d/'test2')

    def test_flat_salt_warning(self):
        m=np.ones_like(self.h,dtype=bool)
        self.assertIn('salt',context.ice_caution(self.h+3650,m))
        self.assertIsNone(context.ice_caution(self.h,~m))
        self.assertIsNone(context.ice_caution(np.arange(m.size).reshape(m.shape),m))

