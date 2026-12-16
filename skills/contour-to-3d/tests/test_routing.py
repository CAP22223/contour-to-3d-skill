import tempfile,sys,unittest
from pathlib import Path
from PIL import Image
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'scripts'))
from choose_engine import choose
class FallbackTests(unittest.TestCase):
    def setUp(self):
        tmp=tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root=Path(tmp.name)
        self.a=Image.new('RGB',(45,42),'white')
        self.spec=dict(engine='auto',bands='bands.npy',supplement='aux.npy',ice=True)
        self.data=np.ones((42,45,6),np.uint16)
        np.save(self.root/'bands.npy',self.data)
    def choose(self):
        return choose(self.spec,self.a,lambda p:self.root/p)
    def test_absent_radar(self):
        self.data[:,:,3:]=0
        np.save(self.root/'aux.npy',self.data)
        s,why=self.choose()
        self.assertEqual(s['engine'],'relief')
        self.assertNotIn('supplement',s)
        self.assertIn('radar',why)
        self.assertEqual(self.spec['engine'],'auto')
    def test_missing_file(self):
        self.assertEqual(self.choose()[0]['engine'],'relief')
    def test_complete(self):
        np.save(self.root/'aux.npy',self.data)
        self.assertEqual(self.choose()[0]['engine'],'adaptive')
    def test_incorrect_shape(self):
        np.save(self.root/'aux.npy',self.data[:-1])
        with self.assertRaises(ValueError):self.choose()
    def test_confirmed_mask_priority(self):
        self.spec.update(ice_mask='confirmed.png')
        self.assertEqual(self.choose(),(self.spec,None))
