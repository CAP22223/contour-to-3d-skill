// Display source uncertainty only while using the native route node editor.
// All edits, validation, undo and saving remain the responsibility of that editor.
document.addEventListener("DOMContentLoaded",()=>{
    const hints=mapEvidence?.walkHints, svg=$("trPreview"), edit=$("trNodes");
    if(!hints?.length||!edit||!svg)return;
    const layer=svg.lastElementChild;
    if(!layer||layer.localName!=="g")return;
    const stroke=document.createElementNS(svg.namespaceURI,"path");
    for(const [k,v] of Object.entries({fill:"none",stroke:"#e97914","stroke-width":5,
        "stroke-linecap":"round","stroke-dasharray":"7 5","pointer-events":"none"}))stroke.setAttribute(k,v);
    svg.insertBefore(stroke,layer);
    const screen=p=>annotations.projection(annotations.dataPoint(...p));
    const same=(p,q)=>q&&Math.abs(p[0]-q[0])<.001&&Math.abs(p[1]-q[1])<.001;
    function paint(tip){
        stroke.removeAttribute("d");
        if(edit.getAttribute("aria-pressed")!=="true"||!layer.childElementCount)return;
        const state=annotations.travel.snapshot(),trip=state.trips[state.index];
        if(!trip||trip.legs.length!==1)return;
        const pts=trip.legs[0], lines=[], messages=[];
        const candidates=hints.filter(h=>h.name===trip.name);
        if(candidates.length!==1)return;
        const {path,checks}=candidates[0];
        for(const c of checks){
            if(c.gateName&&mapEvidence.pendingSites?.items.some(p=>p.label===c.gateName&&p.slot?.[1]>0))continue;
            // A redraw can change the node count. Only match a unique unchanged
            // subsequence. Never carry an old warning onto a replacement line.
            const a=Math.floor(c.lo),b=Math.ceil(c.hi),piece=path.slice(a,b+1);
            let pos=-1;
            for(let i=0;i+piece.length<=pts.length;i++){
                if(!same(piece[0],pts[i])||!piece.every((p,j)=>same(p,pts[i+j])))continue;
                if(pos>=0){pos=-1;break;}
                pos=i;
            }
            if(pos<0||a===b&&(a===0?pos!==0:pos!==pts.length-1))continue;
            function at(t){
                const i=Math.floor(t),f=t-i,p=piece[i-a];
                return screen(f?p.map((v,k)=>v+(piece[i+1-a][k]-v)*f):p);
            }
            let d="M"+at(c.lo).join(" ");
            for(let i=a+1;i<c.hi;i++)d+="L"+at(i).join(" ");
            if(c.hi>c.lo)d+="L"+at(c.hi).join(" ");
            if(c.goal){
                const [x,y]=screen([c.goal[0]*(nx-1)/100,c.goal[1]*(ny-1)/100]);
                d+="L"+x+" "+y+"m-10 0a10 10 0 1 0 20 0a10 10 0 1 0 -20 0";
            }
            lines.push(d);
            messages.push(c.message);
        }
        if(!lines.length)return;
        stroke.setAttribute("d",lines.join(""));
        if(tip)$("trNote").textContent="原图核对 · "+messages.slice(0,2).join("。")+"。拖动圆点可移位。重画橙色段时，先选起点，点「局部重画」再选终点。";
    }
    const watch=new MutationObserver(()=>paint(false));
    edit.addEventListener("click",()=>{
        watch.disconnect();
        paint(true);
        if(edit.getAttribute("aria-pressed")==="true")watch.observe(layer,{childList:true});
    });
});
