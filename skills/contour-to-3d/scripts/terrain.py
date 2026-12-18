"""Build a portable terrain viewer and a metre-scale textured glTF model."""
from pathlib import Path
import argparse, base64, io, json, math, sys, hashlib
import numpy as np
from PIL import Image, ImageOps, ImageColor
from scipy import ndimage as ndi
from scipy.interpolate import LinearNDInterpolator
from scipy.spatial import cKDTree, QhullError
from mesh import build_mesh, write_glb
from surface import resolve,draw_layers,trace_channel

ASSETS = Path(__file__).resolve().parents[1] / "assets"

def check(condition, msg):
    if not condition:
        raise ValueError(msg)

def uri(b):
    return base64.b64encode(b).decode("ascii")

def png(im):
    b = io.BytesIO()
    im.save(b, format="PNG")
    return b.getvalue()

def picture(p):
    with Image.open(p) as im:
        check(im.width * im.height < 80000000, "Crop the input below 80 megapixels")
        return ImageOps.exif_transpose(im).convert("RGB")

def down(im, maximum=2400):
    im = im.copy()
    im.thumbnail((maximum, maximum), Image.Resampling.LANCZOS)
    return im

def read_array(path):
    ext = path.suffix.lower()
    if ext == ".npy":
        ar = np.load(path, allow_pickle=False)
    elif ext == ".csv":
        ar = np.loadtxt(path, delimiter=",")
    elif ext in (".tiff", ".tif"):
        import tifffile
        ar = tifffile.imread(path)
    else:
        check(ext == ".png", "DEM requires single-channel PNG, NPY, CSV or TIFF")
        with Image.open(path) as im:
            check(im.mode in ("I", "I;16", "L"), "Do not use a color map as a DEM")
            ar = np.asarray(im)
    check(ar.ndim == 2 and min(ar.shape) >= 2 and ar.size < 80000000, "Need a single band height grid")
    return ar.astype(float)

def mesh_size(ww, hh, n):
    return (max(2, int(round(n*hh/max(ww,hh)))), max(2, int(round(n*ww/max(ww,hh)))))

def resample(arr, shape, order=1):
    if arr.shape == shape:
        return arr.copy()
    y, x = np.meshgrid(np.linspace(0, arr.shape[0]-1, shape[0]),
                       np.linspace(0, arr.shape[1]-1, shape[1]), indexing="ij")
    return ndi.map_coordinates(arr, [y, x], order=order, mode="nearest")

def follow(ink, c):
    a = np.asarray(ink, dtype=np.int16)
    tol = int(c.get("tolerance", 18))
    check(0 <= tol <= 100, "Color tolerance must be 0..100")
    target = ImageColor.getrgb(c.get("color", "#000000"))
    check(len(target)==3, "Use an RGB ink color")
    mask = np.all(np.abs(a - target) <= tol, axis=2)
    check(np.any(mask), "No ink found; check contour color")
    labels, count = ndi.label(mask, np.ones((3,3)))
    seen, result, stats = {}, [], []
    for seed in c.get("seeds", []):
        x,y = round(seed[0]),round(seed[1])
        level = float(seed[2])
        check(0 <= x < ink.width and 0 <= y < ink.height, "Seed outside raster")
        ya,xa = max(0,y-5),max(0,x-5)
        yy,xx = np.nonzero(mask[ya:y+6,xa:x+6])
        check(len(xx), f"No contour near {x},{y}; adjust ink color or click on the line")
        i = np.argmin((xx+xa-x)**2+(yy+ya-y)**2)
        lab = labels[yy[i]+ya,xx[i]+xa]
        if lab in seen:
            check(seen[lab]==level, "Two heights on one ink component. Split crossing or touching lines.")
            continue
        seen[lab]=level
        ys,xs = np.nonzero(labels==lab)
        check(len(xs)>2 and len(xs)<ink.width*ink.height*.22, "Ink patch too large or too small; review the mask")
        result.append(np.column_stack([xs,ys,np.full(xs.shape,level)]))
        stats.append({"level_m":level,"pixels":len(xs),"seed":[x,y]})
    check(result, "Need seeds for a line image. Run the pick command first.")
    return result, {"used":stats,"unused_components":int(count-len(seen))}

def vectors(path, c, width, height):
    root=json.loads(path.read_text("utf-8-sig"))
    check(root.get("type")=="FeatureCollection","Use a GeoJSON FeatureCollection")
    field=c.get("field","elevation")
    result=[]
    for f in root["features"]:
        g=f["geometry"]
        check(g["type"] in ("MultiLineString","LineString"),"Expected LineString or MultiLineString")
        lines=g["coordinates"] if g["type"]=="MultiLineString" else [g["coordinates"]]
        z=f.get("properties",{}).get(field)
        for line in lines:
            xy=np.asarray(line,float)
            check(len(line)>=2 and xy.ndim==2 and xy.shape[1]>=2,"Invalid line")
            if z is None:
                check(xy.shape[1]>=3 and np.ptp(xy[:,2])<1e-5, f"Missing numeric {field} or constant Z")
                lev=xy[0,2]
            else:
                lev=float(z)
            xy=xy[:,:2].copy()
            if "bounds" in c:
                l,b,r,t=c["bounds"]
                check(r>l and t>b,"Invalid bounds")
                xy[:,0]=(xy[:,0]-l)/(r-l)*(width-1)
                xy[:,1]=(t-xy[:,1])/(t-b)*(height-1)
            else:
                check(c.get("space")=="pixels","Declare space=pixels or supply bounds")
            check((xy.min()>=-1e-5 and np.all(xy.max(0)<=[width-1+1e-5,height-1+1e-5])),"Crop contours to extent first")
            steps=np.ceil(np.linalg.norm(np.diff(xy,axis=0),axis=1)/2).astype(int).clip(1)
            check(steps.sum()<1500000,"Simplify long contours first")
            pts=np.concatenate([np.linspace(p,q,n,endpoint=False)for p,q,n in zip(xy,xy[1:],steps)]+[xy[-1:]])
            result.append(np.column_stack([pts,np.full(len(pts),lev)]))
    return result

def interpolate(sets, shape, width, height, size):
    check(sets,"No usable heights")
    pts=np.concatenate(sets).astype(float)
    check(len(pts)<=750000 and np.isfinite(pts).all(),"Need finite points; crop or simplify to 750,000 samples")
    check(np.all(pts[:,:2]>=-1e-5) and np.all(pts[:,:2] <= [width-1+1e-5,height-1+1e-5]),"Control outside map")
    unique,indices,back=np.unique(pts[:,:2],axis=0,return_index=True,return_inverse=True)
    z=pts[indices,2]
    check(np.allclose(z[back.reshape(-1)],pts[:,2]),"Conflicting heights at the same coordinate")
    check(len(z)>=3 and np.ptp(z)>0,"Need 3+ non-collinear controls covering at least 2 heights")
    scale=np.array(size)/[width-1,height-1]
    unique*=scale
    y,x=np.meshgrid(np.linspace(0,size[1],shape[0]),np.linspace(0,size[0],shape[1]),indexing="ij")
    try:
        grid=LinearNDInterpolator(unique,z)(x,y)
    except QhullError as exc:
        raise ValueError("Non-collinear controls required") from exc
    outside=~np.isfinite(grid)
    if outside.any():
        grid[outside]=z[cKDTree(unique).query(np.column_stack([x[outside],y[outside]]))[1]]
    # Check at the actual resampled grid, not the theoretical interpolant.
    out=ndi.map_coordinates(grid,[(shape[0]-1)*unique[:,1]/size[1],(shape[1]-1)*unique[:,0]/size[0]],order=1,mode="nearest")
    return grid,dict(controls=len(z),outside_hull_fraction=round(float(outside.mean()),5),
                     control_rmse_m=round(float(np.mean((out-z)**2)**.5),4),
                     max_control_residual_m=round(float(np.max(np.abs(out-z))),4))

def prepare(config):
    cfg=json.loads(config.read_text('utf-8-sig'))
    folder=config.parent
    quality=int(cfg.get("resolution",185))
    check(32<=quality<=241, "resolution 32..241")
    version = (Path(__file__).resolve().parents[1] / 'VERSION').read_text('ascii').strip()
    report={"edition":"contour-to-3d "+version, "version":version, "renderer":"python",
            "sources":cfg.get("sources",[]),"warnings":[]}
    def asset(name):
        check(isinstance(name,str) and name,"Missing file name")
        item=(folder/name).resolve()
        check(item.is_relative_to(folder.resolve()) and item.is_file(),f"File must be inside project: {name}")
        report.setdefault('inputs',{})[name]=hashlib.sha256(item.read_bytes()).hexdigest()
        return item
    image=picture(asset(cfg['texture'])) if cfg.get("texture") else None
    width,height=image.size if image else cfg.get('pixels',[0,0])
    modes=[s for s in ['dem','lines','raster'] if s in cfg]
    check(len(modes)==1,"Choose one height source: dem, lines or raster")
    mode=modes[0]
    if mode=='dem':
        raw=read_array(asset(cfg['dem']))
        if not width:height,width=raw.shape
    check(width>=2 and height>=2,"Specify texture or pixels [width,height]")
    size=cfg.get("size_m")
    check(size is not None and len(size)==2 and all(math.isfinite(v) and v>0 for v in size),"Set size_m [width,depth] from map scale, in metres")
    check(max(size)/min(size)<25,"Crop very elongated areas")
    native=cfg.get("native_grid",False)
    if native:
        check(mode=="dem","native_grid needs a measured DEM")
        check(raw.size<=1200000 and max(raw.shape)<=2400,"Crop the DEM for native mode")
        target=raw.shape
    else:
        target=mesh_size(*size,quality)
    report.update({"method":mode,"size_m":size,"grid_rows_cols":list(target)})
    water=cfg.get('water',[])
    masks=[]
    occupied=np.zeros((height,width),dtype=bool) if water else None
    for body in water:
        typ=body['kind']
        check(typ in ('sea','lake','river'),"Water kind requires sea, lake or river")
        level=float(body['level_m'])
        check(math.isfinite(level),"Invalid water level")
        ma=picture(asset(body['mask'])).convert('L')
        check(ma.size==(width,height),"Water mask must match texture pixels or declared pixels")
        active=np.asarray(ma)>127
        check(not np.any(occupied & active), "Water masks must not overlap")
        occupied |= active
        masks.append((active,level,typ))
    if mode=='dem':
        if cfg.get('nodata') is not None:raw[raw==float(cfg["nodata"])]=np.nan
        raw=raw*float(cfg.get('height_scale',1))+float(cfg.get('height_offset_m',0))
        invalid=~np.isfinite(raw)
        if invalid.any():
            for ma,lev,_ in masks:
                raw[invalid & resample(ma,raw.shape,0)]=lev
            holes=~np.isfinite(raw)
            check(not holes.all(),"No valid height samples")
            if holes.any():
                check(cfg.get('fill')=='nearest',"Missing elevations outside water masks; supply valid DEM or explicitly set fill=nearest")
                raw[holes]=raw[tuple(ndi.distance_transform_edt(holes,return_distances=False,return_indices=True)[:,holes])]
                report["warnings"].append(f"Nearest fill used for {int(holes.sum())} missing samples.")
        h=resample(raw,target)
        report['source_range_m']=[float(raw.min()),float(raw.max())]
    else:
        if mode=='lines':
            sets=vectors(asset(cfg['lines']), cfg,width,height)
        else:
            c=cfg['raster']
            ink=picture(asset(c['file'])) if 'file'in c else image
            check(ink is not None and ink.size==(width,height),"Ink must align to the original map")
            sets,report['tracing']=follow(ink,c)
        # A mapped shoreline is a height control. Image borders inside water are not shoreline.
        for ma,lev,_ in masks:
            ys,xs=np.nonzero(ma & ~ndi.binary_erosion(ma,border_value=1))
            if len(xs):
                sets.append(np.column_stack((xs,ys,np.full(xs.shape,lev))))
        if cfg.get("points"):sets.append(np.asarray(cfg['points'],float).reshape(-1,3))
        h,record=interpolate(sets,target,width,height,size)
        report.update(record)
        report['warnings'].append('Estimated between contours. Beyond their convex hull the nearest height is extended. No summits inferred.')
    wet=np.zeros(target,dtype=np.uint8)
    report['water']=[]
    for ma,lev,kind in masks:
        mm=resample(ma,target,0)
        check(mm.any(),"Empty water mask at chosen resolution")
        check(not np.any(wet[mm]), "Water masks must not overlap")
        h[mm]=lev
        wet[mm]=1 if kind=='sea' else 2
        report["water"].append({"kind":kind,"level_m":lev,"grid_samples":int(mm.sum())})
    check(np.isfinite(h).all(),"Invalid terrain elevations")
    if wet.any():report['warnings'].append("Mapped water cells are horizontal surfaces; bathymetry is not inferred.")
    report['range_m']=[float(h.min()),float(h.max())]
    report['texture_pixels']=[width,height]
    marks=[]
    labels=cfg.get("labels",[])
    if isinstance(labels,str):
        labels=json.loads(asset(labels).read_text("utf-8-sig"))["labels"]
    check(isinstance(labels,list),"Expected labels array or picker JSON file")
    for mark in labels:
        x,y=mark["xy"]
        check(0<=x<=width-1 and 0<=y<=height-1, "Label outside texture")
        marks.append(dict(local=str(mark.get("local","")),name=str(mark['name']),x=x/(width-1),y=y/(height-1)))
    report["labels"]=labels
    return cfg,image,h,wet,marks,report


def atlas(h, wet, size, interval, palette, native=False):
    # Shading affects colours only. Preserve source heights and unmodified texture.
    shape=mesh_size(*size,1536 if native else 1152)
    relief=resample(h,shape,1)
    yy,xx=np.gradient(ndi.gaussian_filter(relief,0.79 if native else 1.6),size[1]/(shape[0]-1),size[0]/(shape[1]-1))
    land=h[wet==0]
    lo=land.min() if land.size else h.min()
    hi=h.max()
    slope_boost=np.clip(.2*max(size)/max(hi-lo,.1),1,5)
    norm=np.sqrt(1+slope_boost**2*(xx**2+yy**2))
    light=(.72+slope_boost*(.52*xx+.45*yy))/norm
    shade=np.clip(.75+.43*light,.45,1.12)
    if native:
        # Topographic detail at two map scales. Only affect surface brightness.
        relief_local = relief - ndi.gaussian_filter(relief, 5.7)
        gain = np.clip(relief_local / (max(size)/max(shape)*3.5), -1, 1)
        shade=np.clip(.96+1.21*(shade-.96)+.105*gain,.43,1.18)
    amp=np.maximum(np.hypot(xx,yy)*max(size)/max(shape),.01)
    tone=np.clip((relief-lo)/max(hi-lo,.1),0,1)
    colors={"alpine":["#284f49","#49765e","#8f9a65","#baaa77","#a28362","#867872","#b7bab5","#fffcf0"],
            "volcanic":["#306758","#859354","#c6b072","#bf8955","#82593d","#654439","#493736","#dfc2a5"],
            "desert":["#583d43","#8d5341","#ab5c38","#d68349","#f0aa65","#cda67b","#e5c79a","#acb17b"],
            "island":["#d9c387","#a4af66","#778e4e","#929052","#b5966b","#976740","#745043","#c6b090"]}
    check(palette in colors,"palette must be alpine, volcanic, island or desert")
    ramp=np.array([ImageColor.getrgb(x)for x in colors[palette]])
    rgb=np.stack([np.interp(tone,np.linspace(0,1,len(ramp)),c) for c in ramp.T],axis=-1)*shade[...,None]
    line=np.abs((relief+interval*.5)%interval-interval*.5)
    ink=np.clip(1.14-line/amp,0,1)*np.clip(amp/.1,0,1)
    # Relief bands on a warm paper background.
    band=np.floor(relief/interval)*interval
    intensity=np.clip((band-lo)/max(hi-lo,1),0,1)
    paper=np.array([246,240,218])[None,None,:]-intensity[...,None]*np.array([25,42,55])
    paper=paper*((shade*.58+.42)*(1-.55*ink))[...,None]
    if wet.any():
        water=resample(wet,shape,1)
        inside=resample((wet>0).astype(float),shape)>0.5
        # Shore tint is cartographic styling, never interpreted as depth.
        dist=ndi.distance_transform_edt(inside)
        xa,ya=np.meshgrid(np.arange(shape[1]),np.arange(shape[0]))
        tint=np.exp(-dist/18.)*.82 if native else np.exp(-dist/27.)*0.84+0.016*np.sin(xa*.33+np.sin(ya*.11)+ya*1.5)
        deep=np.where((water==1)[...,None],[18,74,109],[22,78,124])
        aqua=deep+(np.array([75,195,195])-deep)*tint[...,None]
        rgb[inside]=aqua[inside]
        paper[inside]=(.42*aqua+.58*np.array([183,224,229]))[inside]
        shade[inside]=1
    def out(a):return Image.fromarray(np.clip(a,0,255).astype("uint8"))
    return out(rgb),out(paper),out(shade*205)

def jsvalue(d):
    return json.dumps(d,ensure_ascii=False,allow_nan=False,separators=(',',':')).replace('<',r'\u003c').replace('>',r'\u003e').replace('&',r'\u0026')

def build(project,folder):
    cfg,texture,h,wet,marks,report=prepare(project)
    size=cfg["size_m"]
    interval=float(cfg.get('interval_m',max(1,round(float(np.ptp(h))/18))))
    check(np.isfinite(interval) and interval>0,"interval_m must be positive")
    exag=float(cfg.get('exaggeration',1.5))
    check(.25<=exag<=12,"Set exaggeration between 0.25 and 12")
    land,contours,shade=atlas(h,wet,size,interval,cfg.get("palette","alpine"),cfg.get("native_grid",False))
    raw=down(texture) if texture else contours
    geo=build_mesh(h,size)
    # Native grids may require 32-bit indices.
    p,t,b=geo
    textures=[png(raw),png(land),png(contours),png(shade)]
    def extra_file(name):
        root=project.parent.resolve()
        p=(root/name).resolve()
        check(p.is_relative_to(root) and p.is_file(), "Surface data must be inside project")
        report.setdefault('inputs',{})[name]=hashlib.sha256(p.read_bytes()).hexdigest()
        return p
    from choose_engine import choose
    def optional_data(name):
        root=project.parent.resolve()
        path=(root/name).resolve()
        check(path.is_relative_to(root), "Surface data must be inside project")
        if not path.is_file():raise FileNotFoundError(name)
        return extra_file(name)
    surface_spec,reason=choose(cfg.get('surface'),texture,optional_data)
    if reason:report['warnings'].append(reason)
    layers=resolve(surface_spec,texture,h,size,extra_file,report,report.get('inputs',{}).get(cfg.get('texture')))
    if layers:
        textures.append(png(draw_layers(land,shade,layers)))
    route=None
    if cfg.get('surface',{}).get('river_ends'):
        check('river' in layers,'river_ends needs a river mask')
        route=trace_channel(layers['river'],cfg['surface']['river_ends'],report['texture_pixels'])
        report['surface']['route_samples']=len(route)
    report.update({"interval_m":interval,"vertex_count":len(p),"triangles":len(t)+len(b),
        "vertical_exaggeration_viewer":exag,"glb_vertical_exaggeration":1,
        "original_texture":bool(texture),"native_grid":bool(cfg.get("native_grid")),"index_bits":t.dtype.itemsize*8})
    name=str(cfg.get('title',project.stem))
    model={"title":name,"english":str(cfg.get('subtitle','')),"source":report['sources'],
        "water":report["water"],"meta":report['warnings'],"exag":exag,"range":report['range_m'],
        "size":size,"shape":list(h.shape),"labels":marks,"angle":float(cfg.get('azimuth',-24)),
        "tilt":float(cfg.get('tilt',39)),"step":interval,"mode":report['method'],
        "original":bool(texture),"style":int(cfg.get('style',1)),"surface":report.get('surface'),
        "channel":route,"grid":uri(h.astype("<f4").tobytes()),
        "review":report.get("review"),
        "images":[uri(x) for x in textures]}
    check(model["style"] in (0,1,2) and 8<=model["tilt"]<=90,"Invalid camera tilt/style")
    template=(ASSETS/'viewer.html').read_text('utf-8')
    html=template.replace('__LABELS__',(ASSETS/'labels.js').read_text('utf8')).replace('__DATA__',jsvalue(model))
    folder.mkdir(parents=True,exist_ok=True)
    (folder/'index.html').write_text(html,encoding="utf8")
    write_glb(folder/'terrain.glb',geo,textures[0 if texture else 1],report["sources"])
    if layers:
        write_glb(folder/'surface.glb',geo,textures[4],report["sources"])
        for k,m in layers.items():
            Image.fromarray(m.astype('uint8')*255).save(folder/(k+'-extent.png'))
    (folder/'report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding="utf8")
    np.save(folder/'height.npy',h.astype('float32'))
    print(json.dumps({"ok":True,"viewer":str(folder/'index.html'),"method":report["method"],
                      "range_m":report["range_m"],"warnings":report["warnings"]},ensure_ascii=False))

def pick(path,output):
    check(path.parent.resolve()==output.parent.resolve(),"Save the picker beside its image")
    data={"file":path.name,"picture":uri(png(picture(path)))}
    output.write_text((ASSETS/'pick.html').read_text('utf8').replace('__DATA__',jsvalue(data)),encoding='utf8')
    print(json.dumps({"picker":str(output)},ensure_ascii=False))

def make_mask(path, output, seeds, tolerance, numeric=False):
    """Extract seed-connected water candidates. User must check against the original."""
    check(output.suffix.lower()=='.png' and path.resolve()!=output.resolve(),"Choose a new PNG mask file")
    check(math.isfinite(tolerance) and tolerance>=0,"Invalid tolerance")
    a=read_array(path) if numeric else np.asarray(picture(path),float)
    mask=np.zeros(a.shape[:2],dtype=bool)
    for x,y in seeds:
        check(0<=x<a.shape[1] and 0<=y<a.shape[0],"Water seed outside input")
        diff=np.abs(a-a[y,x])
        matches=(diff if numeric else np.max(diff,axis=2))<=tolerance
        components,_=ndi.label(matches)
        check(components[y,x]>0,"No valid sample at water seed")
        mask|=components==components[y,x]
    check(not mask.all(),"Mask covers entire input; check seed and tolerance")
    Image.fromarray(mask.astype(np.uint8)*255).save(output)
    return dict(mask=str(output),coverage=round(float(mask.mean()),5),review="Check shoreline, holes, islands and inland depressions before build.")

def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--version',action='version',version='contour-to-3d '+(Path(__file__).resolve().parents[1]/'VERSION').read_text('ascii').strip())
    sub=ap.add_subparsers(dest="command",required=True)
    b=sub.add_parser('build',help='make offline HTML, GLB, report and height array')
    b.add_argument("project",type=Path)
    b.add_argument('-o','--out',type=Path,required=True)
    q=sub.add_parser('pick',help='make a contour calibration page beside the input image')
    q.add_argument('image',type=Path)
    q.add_argument('-o','--out',type=Path)
    m=sub.add_parser('water',help='extract a candidate water mask; verify the result')
    m.add_argument('image',type=Path)
    m.add_argument('--seed',nargs=2,action='append',type=int,required=True,metavar=('X','Y'))
    m.add_argument('--tolerance',type=float,default=0)
    m.add_argument('--numeric',action='store_true',help='compare numeric DEM samples instead of RGB')
    m.add_argument('-o','--out',type=Path,required=True)
    args=ap.parse_args()
    if args.command=="water":
        print(json.dumps(make_mask(args.image,args.out,args.seed,args.tolerance,args.numeric),ensure_ascii=False))
        return
    if args.command=="pick":
        dest=args.out or args.image.with_suffix('.pick.html')
        check(dest.suffix.lower()=='.html' and dest.resolve()!=args.image.resolve(),"Use a separate HTML filename")
        pick(args.image,dest)
    else:
        check(args.project.resolve().parent!=args.out.resolve(),"Use a separate output directory")
        build(args.project,args.out)

if __name__=='__main__':
    try:main()
    except (OSError,ValueError,KeyError,TypeError,IndexError) as e:
        print(json.dumps({"ok":False,"error":str(e)},ensure_ascii=False),file=sys.stderr)
        raise SystemExit(2)

