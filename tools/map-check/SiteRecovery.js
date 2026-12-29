// Optional adapter for the built-in asset picker. Nothing is placed here.
// The stock editor owns history, selection, budgets, picking and Save As.
document.addEventListener("DOMContentLoaded",()=>{
    const sites=mapEvidence?.pendingSites;
    if(!sites?.items?.length)return;
    const {assets,travel}=annotations, slotById=new Map();
    const siteFor=id=>{
        const entry=slotById.get(id);
        return entry&&assets.files.some(file=>file.id===id&&file.name===entry.asset)?entry:null;
    };
    for(const site of sites.items){
        slotById.set(site.id,site);
        if(!Number.isInteger(site.pin))continue;
        const label=D.labels[site.pin];
        if(!label||label.name!==site.label)continue;
        site.slot=attached.find(row=>row[0]===site.pin);
        if(!site.slot){
            site.slot=[site.pin,-1,label.x,label.y];
            attached.push(site.slot);
        }
    }
    // The shared model id identifies the recipe, not the placed instance.
    // Save the owning pin on that instance. An existing copy stays unbound
    // when the owner is deleted; only a fresh placement can claim it again.
    function bindPins(items){
        let changed=false;
        for(const site of sites.items){
            if(!site.slot)continue;
            let owner;
            if(siteFor(site.id)){
                owner=items.find(obj=>obj.id===site.id&&obj.sitePin===site.pin);
                for(const item of items){
                    if(item.id!==site.id||item.sitePin!==undefined)continue;
                    item.sitePin=owner?-1:site.pin;
                    if(!owner)owner=item;
                }
            }
            const uid=owner?.uid??-1;
            if(site.slot[1]!==uid){site.slot[1]=uid;changed=true;}
        }
        return changed;
    }
    // History and Save As can snapshot an edit before the next draw.
    const snapshot=assets.snapshot;
    assets.snapshot=()=>{
        const state=snapshot();
        if(bindPins(state.items)){
            sync(state.items);
            refresh();
        }
        return state;
    };
    const sync=syncSketchLabels;
    syncSketchLabels=items=>{
        bindPins(items);
        sync(items);
    };
    const inside=(poly,x,y)=>{
        let hit=false;
        for(let i=0,j=poly.length-1;i<poly.length;j=i++){
            const [a,b]=poly[i],[c,d]=poly[j];
            if((b>y)!==(d>y)&&x<a+(y-b)*(c-a)/(d-b))hit=!hit;
        }
        return hit;
    };
    // Mirror FootClaim in SupportFeet.cs. Templates carry local probe points
    // only. Use live transforms for placed and moved instances.
    const supports=new Map((sites.occupied||[]).map(([id,asset,feet])=>[id,{asset,feet}]));
    const probes=(obj,x,y,feet)=>{
        const angle=obj.angle*Math.PI/180,c=obj.m*Math.cos(angle),s=obj.m*Math.sin(angle);
        return [[x,y],...feet.map(([a,b])=>[x+a*c-b*s,y-a*s-b*c])];
    };
    const locate=travel.locate;
    travel.locate=(obj,x,y,check,selected=obj.uid)=>{
        const base=locate(obj,x,y,check);
        // Never run occupancy checks during drawing or animation.
        if(!check||base.why)return base;
        const site=siteFor(obj.id);
        if(!site)return base;
        const u=x/(nx-1),v=y/(ny-1),[w,h]=D.size;
        const probe={...obj,env:site.site,grade:90};
        const points=probes(obj,u*w,v*h,site.feet);
        for(const [dx,dy] of points){
            const a=dx/w,b=dy/h;
            if(a<0||b<0||a>1||b>1)return {why:"支点超出地图"};
            if(locate(probe,a*(nx-1),b*(ny-1),true).why||
                site.site==="water"&&sites.decks?.some(p=>inside(p,a*100,b*100)))
                return {why:site.site==="water"?"支点需要落在水面，避开桥面":"支点需要落在陆地或桥面"};
            if(sites.blocks.some(p=>inside(p,a*100,b*100)))return {why:"支点与建筑重叠"};
        }
        for(const p of assets.boundItems()){
            if(p.uid===selected||p.decoration||Math.hypot((u-p.u)*w,(v-p.v)*h)>=.8*(obj.m+p.m))continue;
            const prior=supports.get(p.id);
            const feet=prior&&assets.files.some(f=>f.id===p.id&&f.name===prior.asset)?prior.feet:siteFor(p.id)?.feet||[];
            const old=probes(p,p.u*w,p.v*h,feet),size=Math.min(obj.m,p.m);
            for(let i=0;i<points.length;i++)for(let j=0;j<old.length;j++){
                const a=points[i][0]-old[j][0],b=points[i][1]-old[j][1],r=size*(i && j ? .01 : .20);
                if(a*a+b*b<r*r)return {why:"支点与其他模型重叠"};
            }
        }
        return base;
    };
    const hint=()=>{
        const site=siteFor(Number($("assetList").value));
        if(!site||$("asAdd").getAttribute("aria-pressed")==="true")return;
        const present=assets.boundItems().some(p=>p.id===site.id&&(!site.slot||p.sitePin===site.pin));
        $("asHint").textContent=present?"已放置。需要调整时，选中物件再点「移位」。":
            "选「放到地图」，在"+(site.site==="water"?"水面":"陆地")+"点选新位置。原路线保留。";
    };
    $("assetList").addEventListener("change",hint);
    $("mvAsset").addEventListener("click",hint);
});
