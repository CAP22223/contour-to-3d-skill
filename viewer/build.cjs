// Developer tool. The generated HTML never loads the minifier or a runtime library.
const fs = require('node:fs'), path = require('node:path'), vm = require('node:vm');
const crypto = require('node:crypto');
const root = path.join(__dirname,'..');
const terserDist = process.env.CT3_TERSER || path.join(__dirname,'node_modules/terser/dist/bundle.min.js');
const bytes = fs.readFileSync(terserDist);
if (crypto.createHash('sha256').update(bytes).digest('hex') !== '66281950d473e2c64bde4a2cc2141d4a61909029380a7751df6314b1bed81912')
  throw Error('Expected the official terser 5.43.1 distribution');
const ctx = vm.createContext({console});
vm.runInContext(bytes.toString('utf8'),ctx);
const read = f => fs.readFileSync(path.join(__dirname,f),'utf8').replace(/\r\n/g,'\n');
function assemble(edition) {
  const included = new Set();
  function expand(mod) {
    mod=mod.replace('.EDITION','.'+edition);
    if (!/^[\w./-]+$/.test(mod) || mod.includes('..') || included.has(mod)) throw Error('Unexpected include '+mod);
    included.add(mod);
    return read(mod+'.js').replace(/^\/\/ @include ([\w./-]+)\n/gm,(_,name)=>expand(name));
  }
  return expand('app');
}
async function compile(edition) {
  let code=assemble(edition);
  const opt={compress:false,mangle:{toplevel:false},format:{comments:false,inline_script:true}};
  code=code.replace('__LABELS__','__LABELS__;');
  const result=await ctx.Terser.minify(code,opt);
  const js=result.code.replace('__LABELS__;','\n__LABELS__\n').replace('const D=__DATA__;','const D=__DATA__;\n');
  if (/<\/script/i.test(js) || !js.includes('__LABELS__') || !js.includes('__DATA__')) throw Error('Invalid script boundary');
  new vm.Script(js.replace('__LABELS__',''));
  const icon=edition==='lite' ? path.join(root,'skills/contour-to-3d-lite/assets/icon.png') : path.join(__dirname,'icon.png');
  const page=read('shell.html').replace(/\<style>([\s\S]*?)<\/style>/g,(_,s)=>'<style>'+s.replace(/\/\*[\s\S]*?\*\//g,'').replace(/\s+/g,' ').replace(/\s*([{};,])\s*/g,'$1')+'</style>')
    .replace('{{ICON}}',()=>fs.readFileSync(icon).toString('base64')).replace('{{JS}}',()=>js);
  return page;
}
async function main(){
  for(const edition of ['full','lite']){
    const out=path.join(root,'skills','contour-to-3d'+(edition==='lite'?'-lite':''),'assets','viewer.html');
    const next=Buffer.from(await compile(edition));
    if(process.argv.includes('--check')){
      if(!fs.readFileSync(out).equals(next))throw Error(edition+' viewer is out of date');
    }else fs.writeFileSync(out,next);
    console.log(edition,next.length,crypto.createHash('sha256').update(next).digest('hex').slice(0,12));
  }
}
if (require.main === module) main().catch(e=>{console.error(e);process.exitCode=1});
module.exports={assemble,compile};
