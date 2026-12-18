# Run with a newly generated HTML and installed Playwright/Edge on the test machine.
from pathlib import Path
from playwright.sync_api import sync_playwright
import json,sys
def run(path,sw):
 with sync_playwright() as w:
  b=w.chromium.launch(channel='msedge',headless=True,args=['--disable-background-networking','--disable-renderer-backgrounding']+(['--disable-webgl','--disable-gpu']if sw else []))
  p=b.new_page(offline=True,viewport={'width':912,'height':584})
  errs=[];p.on('pageerror',lambda e:errs.append(str(e)[:175]))
  p.goto(Path(path).resolve().as_uri())
  p.wait_for_function("document.documentElement.dataset.ready==='1'",timeout=15000)
  p.wait_for_timeout(780)
  result=p.evaluate(Path(__file__).with_name('depth_check.js').read_text('utf8'))
  p.wait_for_timeout(250)
  assert not errs,errs;b.close()
  return result
if __name__=='__main__':
 for i in [False,True]:print(json.dumps({'software':i,**run(sys.argv[1],i)},ensure_ascii=False),flush=True)
