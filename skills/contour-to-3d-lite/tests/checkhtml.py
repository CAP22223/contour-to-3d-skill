import sys,os,time,json,io
from pathlib import Path
from PIL import Image
import numpy as np, trimesh as tm
from playwright.sync_api import sync_playwright
a=Path(sys.argv[1]).resolve();cases=sys.argv[2:] or ['ice','water','raster','vector']
def shot(page,name,where):
    im=Image.open(io.BytesIO(page.screenshot())).convert('RGB');im.thumbnail((1024,640));im.save(where/(name+'.jpg'),quality=94)
    return np.array(im)
with sync_playwright()as x:
    for api in ('gl','cpu'):
        browser=x.chromium.launch(args=['--enable-unsafe-swiftshader'] if api=='gl' else ['--disable-webgl'])
        page=browser.new_page(viewport={'width':1536,'height':864},device_scale_factor=1)
        errs=[];net=[]
        page.on('pageerror',lambda err:errs.append(str(err)))
        page.on('request',lambda req:net.append(req.url) if req.url.startswith('http')else None)
        page.context.set_offline(True)
        for k in cases:
            f=a/k
            r=json.loads((f/'report.json').read_text(encoding='utf8'));g=np.load(f/'height.npy')
            sc=tm.load(f/'terrain.glb',force="scene",process=False)
            assert g.shape==tuple(r['grid_rows_cols']) and np.isfinite(g).all()
            assert np.allclose(sc.extents[[0,2]],r['size_m'],rtol=2e-4) and np.isclose(sc.bounds[1][1],r['range_m'][1],atol=.0001)
            assert max(len(o.faces) for o in sc.geometry.values())==r['terrain_triangles']
            page.goto((f/'index.html').as_uri(),wait_until='load')
            page.wait_for_timeout(1000)
            print(api,k,g.shape,'readout',page.locator('#readout').inner_text(),errs[:1],len(net),flush=True)
            before=shot(page,api,f)
            page.mouse.move(790,453);page.mouse.down();page.mouse.move(490,341,steps=5);page.mouse.up();page.mouse.wheel(0,-230);page.wait_for_timeout(450)
            after=shot(page,api+'-drag',f)
            print('change',round(np.mean(abs(before.astype(float)-after)),2),'pins',page.locator('#pins button').count(),flush=True)
            assert not errs and not net and np.mean(abs(before.astype(float)-after))>.3
            if len(r['labels']):page.locator('#pins button').first.click(timeout=4000)
            page.locator('button[data-kind="2"]').click(timeout=3000)
            page.wait_for_timeout(400)
            assert 'active' in page.locator('button[data-kind="2"]').get_attribute('class')
            assert not errs
        browser.close()

