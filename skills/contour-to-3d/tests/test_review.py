"""Host points must stay bound to the source and must not rewrite evidence."""
import sys, json, unittest, tempfile
from pathlib import Path
from unittest.mock import patch
import numpy as np
from PIL import Image

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'scripts'))
from review import read_review, identity
from surface import resolve, candidates

class TestReview(unittest.TestCase):
    def setUp(self):
        tmp=tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root=Path(tmp.name)
        self.a=Image.new('RGB',(32,32),'white')
        self.a.save(self.root/'map.png')
        self.sha=identity(self.root/'map.png')
        self.r=dict(kind='river',sha256=self.sha,method='vision',evidence='A winding blue channel',
                    positive=[[3,5],[3,15]],negative=[[28,22]])
        self.stats=dict(texture_pixels=[32,32],warnings=[])
        self.p=np.zeros((32,32,3),'f')
        self.p[:,2:6,2]=.96
        self.p[:,22:26,2]=.8
    def run_layer(self,**kw):
        (self.root/'host.json').write_text(json.dumps(self.r),'utf8')
        with patch('surface.predict',return_value=self.p):
            return resolve(dict(review='host.json',**kw),self.a,None,None,
                           lambda name:self.root/name,self.stats,self.sha)
    def test_wrong_source_abstain_and_invalid_points(self):
        for change in [dict(sha256='f'*64),dict(kind='unknown'),dict(positive=[[0,3]]),
          dict(negative=[[3,5]]),dict(negative=[[32,1]]),dict(method='guess'),
          dict(evidence=''),dict(positive=[[1.1,1],[3,4]])]:
            with self.subTest(change=change),self.assertRaises(ValueError):
                read_review({**self.r,**change},self.a,self.sha)
    def test_uncorroborated(self):
        self.p[:]=0
        with self.assertRaisesRegex(ValueError,'independent evidence'):self.run_layer()
    def test_advisory_never_cuts_unmarked_branch(self):
        m=self.run_layer()['river']
        self.assertTrue(np.array_equal(m,candidates(self.p)[1]))
        adv=self.stats['review']['advisory']
        self.assertFalse(adv['applied'])
        self.assertGreater(adv['removed_samples'],0)
    def test_reference_and_conflicts(self):
        mask=np.zeros((32,32),'uint8')
        mask[10:,:]=255
        Image.fromarray(mask).save(self.root/'truth.png')
        self.assertTrue(np.array_equal(self.run_layer(river_mask='truth.png')['river'],mask>0))
        self.assertEqual(len(self.stats['review']['conflicts']),2)
        self.assertEqual(self.stats['review']['role'],'cross-check only')
    def test_ice(self):
        self.r['kind']='ice'
        self.p[:,1:7,1]=.9
        self.assertTrue(np.array_equal(self.run_layer()['ice'],candidates(self.p)[0]))
    def test_require_confirmed_channel_for_cover(self):
        Image.new('L',(32,32),80).save(self.root/'cover.png')
        with self.assertRaisesRegex(ValueError,'verified river_seeds'):
            self.run_layer(cover='cover.png')
