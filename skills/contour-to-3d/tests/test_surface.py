import json,sys,tempfile,contextlib,io,struct,unittest
from pathlib import Path
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'scripts'))
from surface import resolve,trace_channel,follow_river,predict
import terrain

class SurfaceTests(unittest.TestCase):
    def test_channel_seed(self):
        mask=np.zeros((20,40),bool);mask[2:6,:]=True;mask[10:17,14:22]=True
        got=follow_river(mask,[[11,4]],(40,20))
        self.assertTrue(got[3,:].all())
        self.assertFalse(got[14,17])
        with self.assertRaises(ValueError):follow_river(mask,[[0,19]],(40,20))
    def test_trace_water_only(self):
        m=np.zeros((25,65),bool);m[4:10,:36]=1;m[4:22,30:36]=1;m[18:22,30:]=1
        ends=[[0,6],[64,20]]
        route=trace_channel(m,ends,(65,25))
        self.assertGreater(len(route),60)
        for x,y in route:self.assertTrue(m[round(y*24),round(x*64)])
        m[:,24]=False
        with self.assertRaisesRegex(ValueError,'Disconnected'):trace_channel(m,ends,(65,25))
    def test_classes(self):
        with tempfile.TemporaryDirectory()as folder:
            d=Path(folder); cover=np.full((41,41),60,'uint8')
            cover[4:10]=70;cover[18:23]=80
            Image.fromarray(cover).save(d/'wc.png')
            a=resolve(dict(cover='wc.png',ice=True,river_seeds=[[5,10]]),None,None,None,lambda x:d/x,dict(texture_pixels=[21,21]))
            self.assertTrue(np.array_equal(a['ice'],cover==70))
            self.assertTrue(np.array_equal(a['river'],cover==80))
            cover[5,5]=77
            Image.fromarray(cover).save(d/'bad.png')
            with self.assertRaisesRegex(ValueError,'WorldCover'):
                resolve(dict(cover='bad.png',ice=True),None,None,None,lambda x:d/x,dict(texture_pixels=[21,21]))
    def test_local_forest(self):
        a=predict(Image.new('RGB',(28,36),'#aabccd'),np.ones((36,28)),[1000,1300])
        self.assertEqual(a.shape,(36,28,3));np.testing.assert_allclose(a.sum(axis=2),1.,atol=.00001)
    def test_native_relief_and_GLB(self):
        with tempfile.TemporaryDirectory()as folder:
            d=Path(folder)
            z=np.linspace(0,600,260*270,dtype='f').reshape(260,270)
            np.save(d/'z.npy',z)
            mask=np.zeros_like(z,'uint8');mask[:,110:120]=255
            Image.fromarray(mask).save(d/'river.png')
            c=dict(dem='z.npy',native_grid=True,size_m=[2000,2000],surface=dict(river_mask='river.png',river_ends=[[113,0],[113,259]]))
            (d/'p.json').write_text(json.dumps(c))
            out=d/'result'
            with contextlib.redirect_stdout(io.StringIO()):terrain.build(d/'p.json',out)
            np.testing.assert_array_equal(np.load(out/'height.npy'),z)
            blob=(out/'surface.glb').read_bytes();length=struct.unpack_from('<I',blob,12)[0]
            desc=json.loads(blob[20:20+length])
            ind=desc['meshes'][0]['primitives'][0]['indices']
            self.assertEqual(desc['accessors'][ind]['componentType'],5125)
            self.assertTrue((out/'river-extent.png').is_file())
            self.assertGreaterEqual(json.loads((out/'report.json').read_text('utf8'))['surface']['route_samples'],260)
if __name__=='__main__':unittest.main()
