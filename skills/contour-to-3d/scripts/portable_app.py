"""Portable Windows entry points. All code runs under the app-local interpreter."""
from pathlib import Path
import json,sys,os,runpy,datetime,shutil,io
ROOT=Path(__file__).resolve().parents[1]
RT=ROOT/'runtime'
for key,name in [('TCL_LIBRARY','tcl8.6'),('TK_LIBRARY','tk8.6')]:
    os.environ[key]=str(RT/'tcl'/name)
os.environ['PROJ_DATA']=str(RT/'packages'/'pyproj'/'proj_dir'/'share'/'proj')
os.environ.pop('PROJ_LIB',None)
for key in ['OPENBLAS_NUM_THREADS','OMP_NUM_THREADS']:os.environ[key]='2'
if sys.stdout is None:sys.stdout=io.StringIO()
if sys.stderr is None:sys.stderr=io.StringIO()
def local_check():
    import tkinter,numpy,scipy,PIL,tifffile,onnxruntime,requests,pyproj,zstandard,duckdb
    import terrain,segment,prepare_ice,seasonal
    assert not any(p for p in sys.path if p and not Path(p).resolve().is_relative_to(ROOT))
    assert all(Path(m.__file__).resolve().is_relative_to(RT)for m in [numpy,scipy,PIL,tifffile,onnxruntime,requests,pyproj,zstandard,duckdb,tkinter])
    assert (ROOT/'assets/ice-reg-b.onnx').is_file()
    assert pyproj.Transformer.from_crs(4326,32606,always_xy=True).transform(-147.7,61.7)[0]>0
    assert duckdb.sql('select 21*2').fetchall()[0][0]==42
    assert 'CPUExecutionProvider'in onnxruntime.get_available_providers()
    import ctypes
    k=ctypes.WinDLL('kernel32')
    k.GetModuleHandleW.restype=ctypes.c_void_p
    k.GetModuleFileNameW.argtypes=[ctypes.c_void_p,ctypes.c_wchar_p,ctypes.c_uint32]
    local=[]
    for name in ['msvcp140.dll','msvcp140_1.dll','vcruntime140.dll','vcruntime140_1.dll','python311.dll','tcl86t.dll','tk86t.dll']:
        handle=k.GetModuleHandleW(name)
        if handle:
            buf=ctypes.create_unicode_buffer(32768)
            k.GetModuleFileNameW(handle,buf,len(buf))
            if not Path(buf.value).resolve().is_relative_to(RT):raise ValueError('External runtime detected '+buf.value)
            local.append(name)
    print(json.dumps(dict(ok=True,local_dlls=local,tcl=tkinter.Tcl().eval('info patchlevel'),runtime=str(sys.executable),providers=onnxruntime.get_available_providers()),ensure_ascii=False))

def cli():
    args=sys.argv[1:]
    version=(ROOT/'VERSION').read_text('ascii').strip()
    if args==['--version']:
        print('contour-to-3d '+version+' x86_64-win32')
        return
    if not args or args[0] in ['-h','--help','help']:
        print(f'''Terrain {version} | 等高线转 3D · Windows x64
  terrain.exe demo -o OUTPUT
  terrain.exe build PROJECT.json -o OUTPUT
  terrain.exe pick MAP.png
  terrain.exe water MAP.png --seed X Y -o MASK.png
  terrain.exe segment PROJECT.json ice -o OUTPUT
  terrain.exe review --help
  terrain.exe prepare-ice --help
  terrain.exe bands --help
  terrain.exe benchmark --help
  terrain.exe selftest
  terrain.exe gui''');return
    if args[0]=='selftest':return local_check()
    if args[0]=='gui':return ui()
    if args[0]=='demo':
        args=['build',str(ROOT/'examples/mendenhall/project.json')]+args[1:]
    cmd={'build':'terrain','pick':'terrain','water':'terrain','segment':'segment','benchmark':'benchmark','bands':'public_bands','prepare-ice':'prepare_ice','review':'review'}.get(args[0])
    if not cmd:raise SystemExit('Use terrain.exe --help')
    entry=ROOT/'scripts'/(cmd+'.py')
    sys.argv=[str(entry)]+(args if cmd=='terrain'else args[1:])
    runpy.run_path(str(entry),run_name='__main__')
def project_from_dem(dem,texture,width,depth,folder):
    import math
    if not all(math.isfinite(q)and q>0 for q in [width,depth])or max(width,depth)/min(width,depth)>=25:
        raise ValueError('请填写有效的地面宽度和纵深，单位为米。')
    folder.mkdir(parents=True,exist_ok=False)
    f=folder/('height'+dem.suffix)
    shutil.copy2(dem,f)
    d=dict(dem=f.name,title=dem.stem,size_m=[width,depth],sources=[dem.name],resolution=185)
    if texture:
        g=folder/('map'+texture.suffix)
        shutil.copy2(texture,g)
        d.update(texture=g.name,style=0)
        d['sources'].append(texture.name)
    path=folder/'project.json'
    path.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
    return path
def ui():
    from terrain_window import main
    main(ROOT)

