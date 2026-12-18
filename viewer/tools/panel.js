function panelFold(){
 const fold=$('foldPanel'),keys=['scenePanel','inkPanel','markbox','propBox','tripBox','assetBox','objectBox'];
 const titles=['图层','画笔','标记','设施','路线','模型','对象'];
 let old=-1;
 function update(){
  const k=keys.findIndex(i=>!$(i).hidden);
  if(old!==k)document.body.classList.remove('folded');
  old=k;fold.hidden=k<0;
  txt('foldPanel',document.body.classList.contains('folded')?'展开'+(titles[k]||'')+'  ▾':'收起面板  ▴');
  fold.setAttribute('aria-expanded',String(!document.body.classList.contains('folded')))
 }
 const mo=new MutationObserver(update);mo.observe(document.body,{attributes:true,attributeFilter:['class']});for(const k of keys)mo.observe($(k),{attributes:true,attributeFilter:['hidden']});
 fold.onclick=()=>{document.body.classList.toggle('folded');update()};
 for(const id of ['asAdd','asMove','propPlace','mkNext','trPen'])$(id).addEventListener('click',()=>{
   if(innerWidth<=690&&document.body.matches('.assetPicking,.propPick,.inking,:has(#stage.picking)')){
     document.body.classList.add('folded');update()
   }
 });
 addEventListener('resize',()=>{if(innerWidth>690){document.body.classList.remove('folded');update()}});
 update()
}
