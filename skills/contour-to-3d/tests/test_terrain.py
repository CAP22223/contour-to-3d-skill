import contextlib,io,json,struct,sys,tempfile,unittest
from pathlib import Path
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'scripts'))
import terrain as t

class Tests(unittest.TestCase):
    def setUp(self):
        d=tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.p=Path(d.name)
    def config(self,**kw):
        f=self.p/'cfg.json'
        f.write_text(json.dumps(dict(size_m=[1000,1000],resolution=41,**kw)),encoding='utf8')
        return f
    def mask(self,name,arr):
        Image.fromarray(arr.astype('uint8')*255).save(self.p/name)

    def test_cone_and_vector(self):
        for kind in ['raster','vector']:
            _,_,a,_,_,report=t.prepare(ROOT/'examples'/'cone'/(kind+'.json'))
            y,x=np.mgrid[-240:241:3,-240:241:3]
            r=np.hypot(x,y)
            rmse=np.sqrt(np.mean((a-240+r)[r<=205]**2))
            self.assertLess(rmse,.45)
            self.assertGreater(report['outside_hull_fraction'],.1)
    def test_conflict(self):
        pic=Image.open(ROOT/'examples'/'cone'/'map.png')
        with self.assertRaisesRegex(ValueError,"Two heights"):
            t.follow(pic,dict(color='#885228',seeds=[[450,240,1],[30,240,10]]))
        pic.close()
    def test_water_separation(self):
        y,x=np.mgrid[0:41,0:41]
        h=np.full(x.shape,14.)
        sea=x<8
        lake=((x-25)**2+(y-25)**2<64)&((x!=25)|(y!=25))
        h[4,13]=-13
        h[sea]=np.nan
        self.mask('sea.png',sea);self.mask('lake.png',lake)
        np.save(self.p/'d.npy',h)
        water=[dict(kind='sea',mask='sea.png',level_m=0),dict(kind='lake',mask='lake.png',level_m=7)]
        _,_,a,wet,_,_=t.prepare(self.config(dem='d.npy',water=water))
        self.assertTrue(np.all(a[sea]==0) and np.all(a[lake]==7))
        self.assertEqual(a[4,13],-13)
        self.assertEqual(a[25,25],14)
        self.assertEqual(wet[25,25],0)
        with self.assertRaisesRegex(ValueError,'overlap'):
            t.prepare(self.config(dem='d.npy',water=water*2))
        with self.assertRaisesRegex(ValueError,'Missing elevations'):
            t.prepare(self.config(dem='d.npy'))
    def test_seed_connected(self):
        h=np.full((41,41),30.)
        h[:,:6]=0;h[18:21,22:26]=0
        np.save(self.p/'d.npy',h)
        t.make_mask(self.p/'d.npy',self.p/'sea.png',[(0,7)],.1,True)
        mask=np.array(Image.open(self.p/'sea.png'))
        self.assertEqual(mask[7,2],255)
        self.assertEqual(mask[19,23],0)
        t.make_mask(self.p/'sea.png',self.p/'blue.png',[(0,0)],0,False)
        self.assertTrue(np.array_equal(mask,np.array(Image.open(self.p/'blue.png'))))
    def test_side_labels(self):
        _,_,a,wet,marks,report=t.prepare(ROOT/'examples'/'water'/'project.json')
        self.assertEqual(marks[0]['local'],'Island')
        self.assertEqual(len(marks),3)
        self.assertTrue(np.all(a[wet==1]==0) and np.all(a[wet==2]==160))
        self.assertAlmostEqual(a[94,84],218)
    def test_geojson(self):
        lines=[dict(type='Feature',properties={},geometry=dict(type='LineString',coordinates=[[2,y,z],[5,y,z]]))for y,z in [(10,20),(11,50)]]
        (self.p/'a.geojson').write_text(json.dumps(dict(type='FeatureCollection',features=lines)))
        _,_,a,*_=t.prepare(self.config(lines='a.geojson',bounds=[2,10,5,11],pixels=[200,200]))
        np.testing.assert_allclose(a[[0,-1],10],[50,20])
    def test_ink_shore(self):
        img=np.full((41,41),255,dtype=np.uint8)
        img[:,20]=0;img[:,35]=0
        Image.fromarray(img).save(self.p/'ink.png')
        self.mask('sea.png',np.indices(img.shape)[1]<=5)
        _,_,a,*_=t.prepare(self.config(texture='ink.png',water=[dict(kind='sea',mask='sea.png',level_m=0)],raster=dict(seeds=[[20,6,30],[35,6,60]])))
        self.assertAlmostEqual(a[10,10],10)
    def test_bundle(self):
        np.save(self.p/'d.npy',np.arange(200).reshape(20,10))
        f=self.config(dem='d.npy',title='</script><i>',labels=[dict(name="地名",xy=[4,5])])
        out=self.p/'o'
        with contextlib.redirect_stdout(io.StringIO()):t.build(f,out)
        doc=(out/'index.html').read_text('utf8')
        self.assertNotIn('</script><i>',doc)
        self.assertNotIn('__LABELS__',doc)
        self.assertNotIn('__DATA__',doc)
        g=(out/'terrain.glb').read_bytes()
        self.assertEqual(struct.unpack_from('<4sII',g),(b'glTF',2,len(g)))
        n=struct.unpack_from('<I',g,12)[0]
        header=json.loads(g[20:20+n])
        self.assertEqual(header['accessors'][0]['max'][1],199)
        self.assertEqual(g[n+24:n+28],b'BIN\0')
        self.assertEqual(np.load(out/'height.npy').shape,(41,41))
    def test_guardrails(self):
        with self.assertRaises(ValueError):t.prepare(self.config(dem='missing.npy'))
        with self.assertRaises(ValueError):t.prepare(self.config(dem='a',raster={}))
        with self.assertRaises(ValueError):t.prepare(self.config(dem='../elsewhere'))
if __name__=='__main__':unittest.main()
