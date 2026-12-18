#include "io.hpp"
#include "version.h"
static const char* packageName(){
    wchar_t executable[32768]={};
    const DWORD n=GetModuleFileNameW(nullptr,executable,32768);
    const wchar_t* name=n>0 && n<32768 ? wcsrchr(executable,L'\\') : nullptr;
    return name && _wcsicmp(name+1,L"terrain-grid.exe")==0 ? "contour-to-3d" : "contour-to-3d-lite";
}
namespace c3 {
struct Inputs{
    json cfg; Path dir,assets;Wic wic;double sx,sy;int w=0,h=0;
    Rgb im;Grid raw;string mode;
    Path file(const string& s)const{return safe(dir,s);}
    Inputs(const Path& project):cfg(json::parse(readstr(project))),dir(fs::canonical(project).parent_path()),assets(root()/"assets"){
        check(cfg.is_object()&&cfg.contains("size_m")&&cfg.at("size_m").is_array()&&cfg.at("size_m").size()==2,"Specify size_m [width,depth] in metres");
        sx=cfg.at("size_m").at(0);sy=cfg.at("size_m").at(1);
        check(min(sx,sy)>0&&max(sx,sy)<100000000&&max(sx,sy)/min(sx,sy)<25,"Check the map dimensions in metres");
        for(string k:{"dem","raster","lines"})if(cfg.contains(k)){check(mode.empty(),"Choose one of dem, raster, lines");mode=k;}
        check(!mode.empty(),"Missing dem, raster or lines");
        if(cfg.contains("texture")){im=wic.image(file(cfg.at("texture")));w=im.w;h=im.h;}
        else if(cfg.contains("pixels")){w=cfg.at("pixels").at(0);h=cfg.at("pixels").at(1);}
        if(mode=="dem"){
            raw=demfile(file(cfg.at("dem")),wic);if(!w)w=raw.w,h=raw.h;
            double scale=cfg.value("height_scale",1.),shift=cfg.value("height_offset_m",0.);
            for(float& v:raw.p){
                check(!cfg.contains("nodata")||v!=cfg.at("nodata").get<float>(),"Missing elevation: fill DEM holes first");
                v=float(v*scale+shift);check(isfinite(v)&&abs(v)<1e7,"Invalid DEM value");
            }
        }
        sizeCheck(w,h);
    }
    Masks recognize(const Grid& g,const Path& dir){
        check(im.w>0,"Map recognition requires a texture");auto m=infer(im,g,sx,sy,assets);
        fs::create_directories(dir);write(dir/"ice-extent.png",wic.png(w,h,m.ice,true));write(dir/"water-extent.png",wic.png(w,h,m.water,true));
        return m;
    }
};
void segment(const Path& input,const Path& output){
    Inputs p(input);check(p.mode=="dem","Supply a DEM for surface detection");
    auto m=p.recognize(p.raw,output);
    cout<<json{{"ice",count(m.ice.begin(),m.ice.end(),255)},{"water",count(m.water.begin(),m.water.end(),255)}}.dump()<<endl;
}
}
#include "terrain.hpp"
#include "output.hpp"
namespace c3{
Path build(const Path& input,const Path& out){
    Inputs p(input);Mesh m(p);const auto& c=p.cfg;
    bool original=bool(p.im.w);
    auto surface=c.value("surface",json(false));
    bool autoDetect=surface.is_boolean()?surface.get<bool>():surface.is_object();
    check(surface.is_boolean()||surface.is_object()||surface.is_null(),"Specify surface true, false or a Lite surface object");
    if(surface.is_object()){
        for(auto& item:surface.items())check(item.key()=="engine"||item.key()=="show","Lite accepts only surface.engine and surface.show. Use the Full edition for auxiliary layers.");
        check(surface.value("engine","lite")=="lite","Use engine=lite for this edition");
    }
    double angle=c.value("azimuth",-24.),tilt=c.value("tilt",39.),ex=c.value("exaggeration",1.5);
    int style=c.value("style",int(!original));
    check(tilt>=8&&tilt<=90&&ex>=.25&&ex<=12&&style>=0&&style<=2,"Use tilt 8..90, exaggeration 0.25..12, style 0..2");
    string name=c.value("title",input.stem().u8string());
    auto sources=c.value("sources",json::array());check(sources.is_array(),"sources must be an array");
    fs::create_directories(out);
    json surf=nullptr;Masks masks;
    if(autoDetect){
        check(p.mode=="dem","Surface recognition requires a DEM");
        masks=p.recognize(p.raw,out);
        int ice=int(count(masks.ice.begin(),masks.ice.end(),255)),water=int(count(masks.water.begin(),masks.water.end(),255));
        bool show=surface.is_object()?surface.value("show",true):true;
        surf={{"source","Lite"},{"layers",{{"ice",ice>0||!water},{"river",water>0||!ice}}},{"show",show},{"ice_pixels",ice},{"water_pixels",water}};
        m.warnings.push_back("冰雪与水体为候选范围。请复核盐滩、阴影、狭窄河道与标注密集区，候选结果不更改高程。");
    }
    auto tex=atlas(m,masks);
    Bytes raw=original?p.wic.png(p.im):tex[1];
    json pictures=json::array();pictures.push_back(b64(raw));for(auto& b:tex)pictures.push_back(b64(b));
    auto& grid=m.g.p;
    json model={{"title",name},{"english",c.value("subtitle","")},{"source",sources},{"water",m.levels},{"meta",m.warnings},{"exag",ex},
        {"range",{m.lo,m.hi}},{"size",{p.sx,p.sy}},{"shape",{m.H,m.W}},{"labels",m.marks},{"angle",angle},{"tilt",tilt},{"step",m.step},
        {"mode",p.mode},{"original",original},{"style",style},{"surface",surf},{"channel",nullptr},{"review",nullptr}};
    double light=c.value("lighting",.84);
    check(light>=0&&light<=1.5,"Set lighting between 0 and 1.5");
    model["light"]=light;
    model["textureName"]=c.value("texture_label","原图贴地");
    model["grid"]=b64((const unsigned char*)grid.data(),grid.size()*4);model["images"]=move(pictures);
    auto html=readstr(p.assets/"viewer.html");
    substitute(html,"__LABELS__",readstr(p.assets/"labels.js"));substitute(html,"__DATA__",jsval(model));
    glb(m,original?raw:tex[0],out/"terrain.glb",sources);
    if(autoDetect)glb(m,tex[3],out/"surface.glb",sources);
    gridfile(m.g,out/"height.npy");write(out/"index.html",html);
    json report={{"edition",string(packageName())+" " CT3_VERSION},{"version",CT3_VERSION},{"renderer","grid"},{"title",name},{"method",p.mode},{"sources",sources},{"texture_pixels",{p.w,p.h}},
        {"size_m",{p.sx,p.sy}},{"grid_rows_cols",{m.H,m.W}},{"terrain_vertices",m.W*m.H},{"terrain_triangles",2*(m.W-1)*(m.H-1)},
        {"range_m",{m.lo,m.hi}},{"interval_m",m.step},{"labels",m.marks},{"water",m.levels},{"surface",surf},
        {"vertical_exaggeration_viewer",ex},{"glb_vertical_exaggeration",1},{"warnings",m.warnings}};
    write(out/"report.json",report.dump(2));
    cout<<json{{"ok",true},{"viewer",fs::absolute(out/"index.html").u8string()},{"method",p.mode},{"warnings",m.warnings}}.dump()<<endl;
    return out/"index.html";
}
Path picker(const Path& input,const Path& out){
    check(fs::equivalent(input.parent_path(),out.parent_path())&&lower(out.extension().u8string())==".html","Save the picker as .html beside the image");
    Wic wic;auto im=wic.image(input);
    auto html=readstr(root()/"assets/pick.html");
    substitute(html,"__DATA__",jsval({{"file",input.filename().u8string()},{"picture",b64(wic.png(im))}}));
    write(out,html);cout<<json{{"picker",out.u8string()}}.dump()<<endl;return out;
}
void check_out(const Path& path,bool pick){
    if(!fs::exists(path))return;
    check(!pick&&fs::is_directory(path)&&fs::is_empty(path),"Choose a new file or an empty output folder. Existing project data will not be replaced.");
}
Path unique(const Path& base,bool html=false){
    if(!fs::exists(base))return base;
    for(int i=2;i<=9999;i++){
        auto next=base.parent_path()/((html?base.stem():base.filename()).wstring()+L" "+to_wstring(i)+(html?L".html":L""));
        if(!fs::exists(next))return next;
    }throw runtime_error("Choose an empty output location");
}
Path choose(){
    vector<wchar_t> path(32768);OPENFILENAMEW d{};
    d.lStructSize=sizeof(d);d.lpstrTitle=L"等高线转 3D · Lite    选择地图开始标定，或打开项目 JSON 生成模型";
    d.lpstrFilter=L"地图或项目文件\0*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.json\0项目\0*.json\0地图\0*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff\0\0";
    d.lpstrFile=path.data();d.nMaxFile=DWORD(path.size());d.Flags=OFN_FILEMUSTEXIST|OFN_PATHMUSTEXIST|OFN_NOCHANGEDIR;
    if(!GetOpenFileNameW(&d))return {};return Path(path.data());
}
void open_html(const Path& path){
    auto f=fs::absolute(path);auto result=ShellExecuteW(nullptr,L"open",f.c_str(),nullptr,nullptr,SW_SHOWNORMAL);
    check(INT_PTR(result)>32,"Open the saved HTML in a modern browser: "+f.u8string());
}
int run(int argc,wchar_t** argv,bool& graphical){
    bool show=graphical;string op;Path input,out;
    if(argc==1){
        int r=MessageBoxW(nullptr,L"「是」选择地图或 project.json\n「否」体验门登霍尔冰川示例\n\n地图可标定等高线和地名。项目生成后会自动打开离线网页。",L"Contour to 3D  ·  Lite",MB_YESNOCANCEL|MB_ICONINFORMATION);
        if(r==IDCANCEL)return 0;
        if(r==IDNO){op="demo";}else{input=choose();if(input.empty())return 0;}
    }else{
        string s=Path(argv[1]).u8string();
        if(s=="--help"||s=="-h"||s=="help"){cout<<packageName()<<" " CT3_VERSION "\n  terrain.exe pick MAP.png [-o MAP.pick.html] [--open]\n  terrain.exe build project.json [-o DIR] [--open]\n  terrain.exe segment project.json [-o DIR]\n  terrain.exe demo [-o DIR] [--open]\n  terrain.exe FILE\n";return 0;}
        if(s=="--version"){cout<<packageName()<<" " CT3_VERSION " x86_64-win32"<<endl;return 0;}
        if(s=="build"||s=="pick"||s=="segment"||s=="demo"){
            op=s;int j=2;
            if(s!="demo"){check(argc>2,"Missing input path");input=argv[j++];}
            for(;j<argc;j++){
                string arg=Path(argv[j]).u8string();
                if(arg=="--open")show=true;
                else if(arg=="-o"||arg=="--output"){check(j+1<argc,"Missing output path");out=argv[++j];}
                else throw runtime_error("Unknown argument: "+arg);
            }
        }else{check(argc==2&&fs::is_regular_file(argv[1]),"Unknown option. Use --help");graphical=show=true;input=argv[1];}
    }
    if(op=="demo"){
        input=root()/"examples/ice/project.json";
        if(out.empty())out=unique(root()/"ice-model");
        op="build";
    }
    input=fs::absolute(input);
    if(op.empty())op=lower(input.extension().u8string())==".json"?"build":"pick";
    if(out.empty())out=unique(input.parent_path()/(input.stem().wstring()+(op=="pick"?L".pick.html":op=="build"?L"-3d":L"-masks")),op=="pick");
    out=fs::absolute(out);check_out(out,op=="pick");
    if(op=="segment"){segment(input,out);return 0;}
    auto html=op=="pick"?picker(input,out):build(input,out);
    if(show)open_html(html);
    return 0;
}
}
int wmain(int argc,wchar_t** argv){
    bool ui=argc==1;
    if(ui){
        DWORD clients[2];if(GetConsoleProcessList(clients,2)==1){
            auto console=GetConsoleWindow();if(console)ShowWindow(console,SW_HIDE);
        }
    }
    auto hr=CoInitializeEx(nullptr,COINIT_APARTMENTTHREADED);int result=1;
    try{c3::ensure(hr,"Unable to initialize Windows image service");result=c3::run(argc,argv,ui);}
    catch(const std::exception& e){
        std::cerr<<e.what()<<std::endl;
        if(ui){
            auto msg=std::string("操作未完成，请检查输入文件与输出权限。\n\n")+e.what();
            int n=MultiByteToWideChar(CP_UTF8,0,msg.c_str(),-1,nullptr,0);std::wstring u(n,L' ');
            MultiByteToWideChar(CP_UTF8,0,msg.c_str(),-1,u.data(),n);
            MessageBoxW(nullptr,u.c_str(),L"Contour to 3D  ·  Lite",MB_OK|MB_ICONWARNING);
        }
    }
    if(SUCCEEDED(hr))CoUninitialize();return result;
}

