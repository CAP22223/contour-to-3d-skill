"""Regression checks for unified inference, cloud-free DEM and review separation."""
from pathlib import Path
from unittest import TestCase
from unittest.mock import patch
import sys
import numpy as np
from PIL import Image
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'scripts'))
import surface

class TerrainContextTests(TestCase):
    def test_finite_features_on_plateau(self):
        m=Image.new('RGB',(48,44),'#fefefe')
        z=np.full((44,48),4600.,dtype=np.float32)
        x=surface.features(m,z,[1300,1200])
        self.assertEqual(x.shape,(44,48,65))
        self.assertTrue(np.isfinite(x).all())
        with np.load(surface.WEIGHTS,allow_pickle=False)as f:
            self.assertEqual(len(f['roots']),44)
            self.assertLess(f['feature'].max(),x.shape[2])
    def test_single_pass_for_both(self):
        a=Image.new('RGB',(42,40),'white')
        p=np.zeros((40,42,3),'f')
        p[1:10,3:13,1]=.9
        p[21:28,:,2]=.85
        with patch('surface.predict',return_value=p)as predict:
            layers=surface.resolve({'detect':True,'ice':True,'river_seeds':[[12,23]]},
                 a,None,None,lambda f:Path(f),dict(texture_pixels=[42,40],warnings=[]))
        self.assertEqual(predict.call_count,1)
        self.assertTrue(layers['ice'][5,7] and layers['river'][24,9])
        self.assertFalse((layers['ice']&layers['river']).any())
    def test_separate_operating_points(self):
        p=np.zeros((28,29,3),'f')
        p[2:12,2:12,1]=.4
        p[15:25,15:25,2]=.4
        ice,river=surface.candidates(p)
        self.assertTrue(ice.any())
        self.assertFalse(river.any())
