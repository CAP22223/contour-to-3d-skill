let cameraParams=null;
const initial=kind,N=V.length/5,P=new Float32Array(N*5),min=D.range[0],max=D.range[1],span=Math.max(...D.size),center=(min+max)/2;
let imageList=[],px=1;
function surfaces(make,drop){
 const hot=new Map();let shade;
 return i=>{
   if(i===3)return shade||(shade=make(imageList[i]));
   let x=hot.get(i);
   if(x)hot.delete(i);
   else{
     if(hot.size>=2){
       const old=hot.keys().next().value;
       if(drop)drop(hot.get(old));hot.delete(old)
     }
     x=make(imageList[i])
   }
   hot.set(i,x);return x
 }
}
document.title=D.title+' | 3D';
txt('name',D.title);txt('sub',D.english);txt('tag',D.sandbox?'CONTOUR TO 3D   /   SANDBOX':D.mode==='dem'?'CONTOUR TO 3D   /   DEM':'CONTOUR TO 3D   /   LINES');
txt('elev',Math.round(min).toLocaleString()+' – '+Math.round(max).toLocaleString()+' m');
const bodyNames={sea:'海面',lake:'湖面',river:'水面'};
txt('water',D.water.map(w=>bodyNames[w.kind]+' '+w.level_m+' m').join('　'));
txt('byline',D.sandbox?'概念尺度　/　拖动旋转，滚轮缩放':D.mode==='dem'?'高程网格　/　拖动旋转，滚轮缩放':'等高线插值估算　/　拖动旋转，滚轮缩放');
$('ex').value=height;
let caption='';
if(D.surface){
 const hasIce=!!D.surface.layers.ice,hasRiver=!!D.surface.layers.river;
 const mode=hasIce&&hasRiver?introProfile.surfaceTitle:hasIce?'冰雪覆盖':introProfile.waterTitle;
 const tag=D.surface.source==='WorldCover'?'ESA '+D.surface.date:D.surface.source==='mask'?'外部掩膜':D.review?'模型读图 · 候选范围':'本地分类 · 候选范围';
 caption=tag+'　/　'+(hasRiver?(D.channel?'主河道引导线 · 线宽不代表河宽':introProfile.waterOutline):'冰雪合并分类，非实时雪线');
 const extra=document.createElement('button');extra.dataset.kind='4';extra.textContent=mode;extra.id='surface-mode';
 $('modes').appendChild(extra);
}
const btns=[...document.querySelectorAll('[data-kind]')];
if(!D.original){btns[0].hidden=true;txt('morph','俯视平铺')}
$('names').hidden=!D.labels.length;
const pins=D.labels.map((o,j)=>{
 const b=document.createElement('button');b.textContent=o.name;b.onclick=()=>{stop();if(transition)return;localPivot=null;
 if(focus===j){focus=-1;[ox,oy]=savedPan}
 else{if(focus<0)savedPan=[ox,oy];focus=j;ox=oy=0}
 refresh()};$('pins').appendChild(b);
 return b
});
if(introProfile.customTexture&&D.original&&D.textureName)document.querySelector('[data-kind="0"]').textContent=D.textureName;
if(D.sandbox?.paper){btns[0].dataset.kind='4';btns[0].textContent='沙盘设色'}
const elem=(type,body)=>{let e=document.createElement(type);e.textContent=body;return e};
const panel=$('detail');
panel.appendChild(elem('p',D.sandbox?'概念沙盘。比例、地势、水陆、标注和行程均按设计参数模拟，仅用于演示。':D.mode==='dem'?'高程来自输入的数字高程网格。':introProfile.interpolation));
panel.appendChild(elem('p','地面范围 '+D.size.map(n=>(n/1000).toFixed(2)).join(' × ')+' km。模型网格 '+introProfile.grid.slice().reverse().join(' × ')+'。等高线间距 '+D.step+' m。高程倍率仅影响显示，侧面厚度仅为示意。'));
if(D.labels.length)panel.appendChild(elem('p','地名按原图位置标注。屏幕较小时优先展示靠前的地点。'+D.labels.map(p=>p.name+(p.local?' / '+p.local:'')).join('　·　')));
if(D.water.length)panel.appendChild(elem('p','水面高度由掩膜单独指定，水色只用于区分岸线，不能用来读取水深。'));
if(introProfile.reducedGrid)panel.appendChild(elem('p','轻量显示已降低视图网格密度，导出数据仍保持原精度。'));
if(D.meta.some(a=>a.includes('Nearest fill')))panel.appendChild(elem('p','缺测区域已按最近有效值补齐。'));
if(D.surface){
 panel.appendChild(elem('p',caption+'。专题图层保持原始高程。'));
 if(D.surface.layers.ice)panel.appendChild(elem('p','冰蓝至雪白表示冰雪覆盖。该分类合并积雪与冰体，不能判断积雪厚度、冰川边界或当天雪况。'));
 if(D.channel)panel.appendChild(elem('p','亮蓝色引导线沿已标识水域投影。为便于辨认走向，即便前景有遮挡也会显示。切回分层设色可查看原始地形。')); if(D.surface.layers.river)panel.appendChild(elem('p',introProfile.waterNote));
}
if(D.review){
 const r=D.review;
 panel.appendChild(elem('p','读图依据 · '+r.evidence));
 panel.appendChild(elem('p','标注与输出图层一致 '+r.exact+' / '+r.total+'。这是标注点复核，不能代替整幅图的精度评估。'));
 if(r.conflicts.length)panel.appendChild(elem('p','需复核的原图坐标　'+r.conflicts.map(c=>'('+c.xy.join(', ')+')').join('　')));
}
for(let s of D.source){
 const p=elem('p','');
 if(typeof s==='object'&&s&&/^https?:\/\//i.test(s.url)){
  let a=elem('a',s.label||s.url);a.href=s.url;a.target='_blank';a.rel='noopener noreferrer';p.appendChild(a);
 }else p.textContent=typeof s==='string'?s:String(s.label||'');
 panel.appendChild(p)
}
panel.appendChild(elem('p','拖动旋转，Shift + 拖动平移。单击旁注聚焦，再次单击返回。空格开启环绕，R 复位，M 切换俯视。'));
