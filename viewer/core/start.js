addEventListener('resize',size);
addEventListener('keydown',e=>{
 if(e.target.closest?.('input,textarea,select')||e.ctrlKey||e.altKey||e.metaKey||$('info').open||$('diDraft').open)return;
 if(e.code==='KeyR')reset();
  if(e.code==='KeyP'&&!e.repeat)$('moveMap').click();
 if(e.code==='KeyM')$('morph').click();
 if(e.code==='Space'&&e.target===document.body){e.preventDefault();$('spin').click()}
});
function fallback(){
 const rep=cvs.cloneNode();cvs.replaceWith(rep);cvs=rep;gl=null;
 draw=software();loaded=true;size()
}
(async()=>{
 try{
 imageList=await Promise.all(D.images.map(async data=>{if(data[0]==='!')return readContour(data);let i=new Image;i.src='data:image/'+(data.startsWith('/9j')?'jpeg':data.startsWith('UklG')?'webp':'png')+';base64,'+data;await i.decode();return i}));
 gl=canGPU;
 await referenceTextures();
 annotations.scene.drape.init();
 if(!gl){fallback();return}
 try{draw=hardware(gl)}catch(e){fallback();return}
 cvs.addEventListener('webglcontextlost',fallback,{once:true});loaded=true;size()
 }catch(error){txt('sub','无法载入地形数据 · '+error.message)}
})();
