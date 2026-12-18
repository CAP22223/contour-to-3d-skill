"""Windows desktop front-end for the packaged terrain CLI."""
from pathlib import Path
import os,sys,json,shutil,subprocess,threading,queue,math,ctypes,datetime
import tkinter as tk
from tkinter import ttk,filedialog as fd,messagebox as mb
from portable_app import project_from_dem

NAVY='#112f38';GREEN='#087767';INK='#17373b';MUTED='#536b71';BG='#f3f6f3';WHITE='#ffffff'
FONT='Microsoft YaHei UI'
PICS=[('地图图片','*.png *.jpg *.jpeg *.bmp *.tif *.tiff *.webp')]
ELEV=[('单通道高程','*.tif *.tiff *.npy *.csv *.png')]
def main(home,testing=False):
    try:ctypes.windll.shcore.SetProcessDpiAwareness(1)
    except Exception:pass
    win=tk.Tk()
    win.title('地形工坊  ·  Contour to 3D')
    win.configure(bg=BG)
    win.resizable(False,False)
    dpi=win.winfo_fpixels('1i')/96
    scale=min(dpi,win.winfo_screenwidth()/800,win.winfo_screenheight()/670)
    def sz(a):return int(round(a*scale))
    def font(n=14,b=False):return (FONT,-max(10,sz(n)),'bold'if b else 'normal')
    def label(master,text,n=14,b=False,color=INK,**kw):
        return tk.Label(master,text=text,font=font(n,b),bg=master['bg'],fg=color,bd=0,anchor='w',**kw)
    def button(master,title,cmd,primary=True,n=14):
        return tk.Button(master,text=title,command=cmd,bd=0,highlightthickness=0,relief='flat',cursor='hand2',
                        bg=GREEN if primary else '#e3eeea',fg=WHITE if primary else '#195e52',
                        activebackground='#095b51' if primary else '#cfe3da',activeforeground=WHITE if primary else '#184d42',
                        disabledforeground='#91a39e',font=font(n,True),padx=sz(15),pady=sz(7))
    def alert(e):
        mb.showerror('未能完成',str(e)[:1400],parent=win)
    def report(*exc):alert(exc[1])
    win.report_callback_exception=report
    header=tk.Canvas(win,width=sz(748),height=sz(136),highlightthickness=0,bg=NAVY)
    header.pack(fill='x')
    for i in range(22):
        pts=[];a=22+i*11.4
        for j in range(201):
            t=j*math.pi/100
            rr=(1+.13*math.sin(3*t+i*.04)+.06*math.cos(5*t))*(1+.07*math.cos(t))
            x=641+a*rr*math.cos(t)
            y=61+a*.60*rr*math.sin(t)-.31*(x-641)
            pts.extend([sz(x),sz(y)])
        header.create_line(*pts,smooth=True,width=max(1,scale*(1.6 if i%5==0 else 1)),fill='#60ad96'if i%5==0 else'#28535a')
    header.create_oval(sz(637),sz(57),sz(645),sz(65),fill='#ffd59a',outline='')
    for y,txt,n,col,b in [(26,'CONTOUR   /   3D                                      WIN 64',12,'#a7dbcc',True),(65,'地形工坊',32,'#ffffff',True),(106,'原图贴地   ·   交互式三维地形   ·   GLB 导出',14,'#d1e5e1',False)]:
        header.create_text(sz(30),sz(y),text=txt,anchor='w',font=font(n,b),fill=col)
    main=tk.Frame(win,bg=BG,padx=sz(26),pady=sz(18));main.pack(fill='both')
    holder=tk.Frame(main,bg=BG);holder.pack(fill='x')
    label(holder,'选择手头的资料',17,True).pack(side='left')
    demo=button(holder,'试跑冰川示例',lambda:build(home/'examples/mendenhall/project.json'),False,13)
    demo.pack(side='right')
    docs=ctypes.create_unicode_buffer(32768)
    ctypes.windll.shell32.SHGetFolderPathW(None,5,None,0,docs)
    folder=tk.StringVar(value=str((Path(docs.value)if docs.value else Path.home())/'地形工坊'))
    status=tk.StringVar(value='就绪   ·   生成结果会保存在独立文件夹中')
    work=queue.Queue();buttons=[demo];last=[None];active=[False];last_map=[None]
    def choose_folder():
        path=fd.askdirectory(title='选择结果保存目录',parent=win)
        if path:folder.set(path)
    def output(title):
        name=''.join(ch for ch in title if ch not in '<>:"/\\|?*')[:42]
        root=Path(folder.get());root.mkdir(parents=True,exist_ok=True)
        now=datetime.datetime.now().strftime('%Y%m%d-%H%M%S-%f')[:-3]
        return root/(name+'-'+now)
    def show(p):
        try:os.startfile(str(p))
        except OSError:os.startfile(str(p.parent))
    def call(args,location,msg,finish):
        active[0]=True
        for b in buttons:b.config(state='disabled')
        progress.start(14);status.set(msg)
        def go():
            try:
                p=subprocess.run([str(home/'terrain.exe')]+[str(s)for s in args],cwd=home,capture_output=True,
                       encoding='utf-8',errors='replace',creationflags=subprocess.CREATE_NO_WINDOW)
                if p.returncode or not location.is_file():
                    reason=(p.stderr or p.stdout).strip()
                    try:reason=json.loads(reason)['error']
                    except Exception:pass
                    raise ValueError(reason[-1250:]or'生成失败，请检查输入资料。')
                work.put((location,finish,None))
            except Exception as e:work.put((None,'',e))
        threading.Thread(target=go,daemon=True).start()
    def poll():
        try:p,msg,err=work.get_nowait()
        except queue.Empty:win.after(150,poll);return
        active[0]=False;progress.stop()
        for b in buttons:b.config(state='normal')
        if err:status.set('未完成   ·   请检查数据和保存位置');alert(err)
        else:
            last[0]=p;status.set(msg);show(p)
        win.after(150,poll)
    def build(f,here=None):
        if active[0]:return
        d=here or output(f.parent.name if f.stem=='project'else f.stem)
        call(['build',f,'-o',d],d/'index.html','正在生成三维地形和离线网页…','已生成网页与 GLB   ·   可从结果目录再次打开')
    def use_json(f=None):
        name=f or fd.askopenfilename(parent=win,title='选择工程文件',filetypes=[('地形工程','*.json')])
        if not name:return
        path=Path(name).resolve()
        cfg=json.loads(path.read_text('utf-8-sig'))
        if not isinstance(cfg,dict)or not any(k in cfg for k in ('lines','raster','dem')):raise ValueError('请打开地图工程 project.json。单独的地名文件不含高程信息。')
        tex=cfg.get('texture')
        if cfg.get('raster')and tex and not(path.parent/tex).is_file():
            image=last_map[0]
            if not image or image.name!=tex:
                q=fd.askopenfilename(parent=win,title='请选择标定时使用的原图 '+Path(tex).name,filetypes=PICS)
                if not q:return
                image=Path(q)
            if image.name!=Path(tex).name:raise ValueError('图片与工程中记录的文件名不同，请核对原图。')
            d=output('标定工程');d.mkdir()
            cfg['texture']=image.name
            shutil.copy2(image,d/image.name)
            path=d/'project.json'
            path.write_text(json.dumps(cfg,ensure_ascii=False,indent=2),encoding='utf8')
        build(path)
    def pick(f=None):
        name=f or fd.askopenfilename(parent=win,title='选择含等高线的地图',filetypes=PICS)
        if not name:return
        image=Path(name).resolve()
        d=output(image.stem);d.mkdir()
        last_map[0]=d/image.name
        shutil.copy2(image,last_map[0])
        page=d/'标定地图.html'
        call(['pick',last_map[0],'-o',page],page,'正在准备标定工具…','标定并下载 project.json 后，在此选择「打开工程」')
    def dem_dialog(f=None):
        name=f or fd.askopenfilename(parent=win,title='选择以米为单位的单通道高程文件',filetypes=ELEV)
        if not name:return
        d=tk.Toplevel(win);d.title('高程与原图');d.configure(bg=WHITE,padx=sz(22),pady=sz(18));d.transient(win);d.grab_set()
        label(d,Path(name).name[:42],16,True).pack(fill='x')
        label(d,'请按真实比例填写地面跨度。高程数值应使用米。',13,color=MUTED).pack(fill='x',pady=sz(8))
        inputs=[]
        for title in ['地面宽度（米）','地面纵深（米）']:
            line=tk.Frame(d,bg=WHITE);line.pack(fill='x',pady=sz(4))
            label(line,title).pack(side='left')
            e=tk.Entry(line,font=font(),width=19);e.pack(side='right');inputs.append(e)
        texture=[None]
        def choose():
            f=fd.askopenfilename(parent=d,title='选择与高程同范围的地图',filetypes=PICS)
            if f:texture[0]=Path(f);attach.config(text=Path(f).name[:32])
        attach=button(d,'可选 · 选择同范围地图作为贴图',choose,False)
        attach.pack(fill='x',pady=sz(10))
        def done():
            try:
                w,h=[float(e.get())for e in inputs]
                out=output(Path(name).stem)
                pr=project_from_dem(Path(name),texture[0],w,h,out)
            except Exception as err:
                mb.showerror('请检查高程和比例',str(err),parent=d);return
            d.destroy();build(pr,out/'3D')
        button(d,'生成三维地形',done).pack(fill='x');inputs[0].focus_set()
    for num,title,note,action,cmd in [
        ('01','已有工程','载入 project.json，生成可旋转的网页和三维模型。','打开工程',use_json),
        ('02','等高线图片','先标定线高、比例和地名，再打开下载的工程。','标定地图',pick),
        ('03','数字高程模型','支持单通道 TIFF、PNG、CSV、NPY，可叠加原图。','选择高程',dem_dialog)]:
        line=tk.Frame(main,bg=WHITE,padx=sz(17),pady=sz(13));line.pack(fill='x',pady=(sz(10),0))
        label(line,num,16,True,GREEN).pack(side='left',padx=(0,sz(18)))
        v=tk.Frame(line,bg=WHITE);v.pack(side='left',fill='x',expand=True)
        label(v,title,16,True).pack(fill='x')
        label(v,note,13,False,MUTED).pack(fill='x',pady=(sz(2),0))
        b=button(line,action,cmd);b.pack(side='right');buttons.append(b)
    bar=tk.Frame(main,bg=BG);bar.pack(fill='x',pady=(sz(14),sz(7)))
    label(bar,'保存到',13,True).pack(side='left',padx=(0,sz(9)))
    choose=button(bar,'更改',choose_folder,False,12);choose.pack(side='right');buttons.append(choose)
    label(bar,'',13,color=MUTED,textvariable=folder,wraplength=sz(525)).pack(side='left')
    progress=ttk.Progressbar(main,mode='indeterminate',length=sz(650));progress.pack(fill='x')
    end=tk.Frame(main,bg=BG);end.pack(fill='x',pady=(sz(10),0))
    label(end,'',13,True,GREEN,textvariable=status).pack(side='left')
    def reveal():
        d=last[0].parent if last[0]else Path(folder.get())
        d.mkdir(exist_ok=True,parents=True);os.startfile(str(d))
    button(end,'打开结果目录',reveal,False,13).pack(side='right')
    def close():
        if active[0]:
            mb.showinfo('生成中','请等本次生成结束再关闭窗口。',parent=win);return
        win.destroy()
    win.protocol('WM_DELETE_WINDOW',close)
    win.update_idletasks()
    if testing:
        win.withdraw()
        print('GUI',win.winfo_reqwidth(),win.winfo_reqheight(),len(buttons))
        win.destroy();return
    if len(sys.argv)==2 and Path(sys.argv[1]).is_file():
        path=Path(sys.argv[1]).resolve()
        dest=use_json if path.suffix.lower()=='.json'else dem_dialog if path.suffix.lower()in ['.tif','.tiff','.csv','.npy']else pick
        win.after(250,lambda:dest(path))
    win.after(150,poll);win.mainloop()
