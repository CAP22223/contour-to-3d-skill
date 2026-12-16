#pragma once
// Elevations from user-calibrated raster lines, vectors or a measured DEM.
// No photometric elevation inference. Direct controls remain fixed during SOR.
namespace c3 {
inline void xy(double x,double y,int w,int h){
    check(x>=-1e-5&&y>=-1e-5&&x<=w-1+1e-5&&y<=h-1+1e-5,"Position outside the source image");
}
struct Mesh{
    Inputs& p;json& c;int W,H;Grid g;Bytes wet,fixed;json levels=json::array(),marks=json::array(),warnings=json::array();float lo,hi;double step;
    int index(double x,double y)const{
        xy(x,y,p.w,p.h);
        return int(round(x/(p.w-1)*(W-1)))+int(round(y/(p.h-1)*(H-1)))*W;
    }
    void control(double x,double y,double z){
        int i=index(x,y);
        check(abs(z)<1e7,"Invalid level");
        if(!wet[i]){
            if(fixed[i])check(abs(g.p[i]-z)<.01,"Different elevations coincide. Raise resolution or simplify contours.");
            g.p[i]=float(z);fixed[i]=1;
        }
    }
    void raster(){
        const json& r=c.at("raster");Rgb alternate;
        if(r.contains("file"))alternate=p.wic.image(p.file(r.at("file")));
        auto& a=alternate.w?alternate:p.im;check(a.w==p.w&&a.h==p.h,"Linework must match source image");
        int tol=r.value("tolerance",18);
        string rgb=r.at("color");
        check(rgb.size()==7&&rgb[0]=='#'&&rgb.find_first_not_of("abcdefABCDEF0123456789",1)==string::npos&&tol>=0&&tol<=160,"Use #RRGGBB and tolerance 0..160");
        unsigned t=stoul(rgb.substr(1),nullptr,16);
        int red=(t>>16)&255,green=(t>>8)&255,blue=t&255;
        Bytes ink(a.w*a.h);
        for(int i=0;i<a.w*a.h;i++){
            auto q=&a.p[i*3];
            ink[i]=max({abs(q[0]-red),abs(q[1]-green),abs(q[2]-blue)})<=tol;
        }
        vector<int> q;vector<int> used(a.w*a.h,-1);vector<float> lev;
        auto& seeds=r.at("seeds");check(seeds.is_array()&&!seeds.empty()&&seeds.size()<=10000,"Supply contour seeds [x,y,metres]");
        for(auto& v:seeds){
            double x=v.at(0),y=v.at(1);float z=v.at(2);xy(x,y,p.w,p.h);
            int id=-1;double best=26;
            for(int j=max(0,int(y)-5);j<=min(int(y)+5,p.h-1);j++)for(int i=max(0,int(x)-5);i<=min(int(x)+5,p.w-1);i++){
                double dist=(i-x)*(i-x)+(j-y)*(j-y);
                if(ink[j*p.w+i]&&dist<best){best=dist;id=j*p.w+i;}
            }
            check(id>=0,"No matching stroke near seed "+v.dump());
            if(used[id]!=-1){check(abs(lev[used[id]]-z)<.001,"Two levels on one connected stroke. Clean the map or lower tolerance.");continue;}
            int group=int(lev.size());lev.push_back(z);
            q.clear();q.push_back(id);used[id]=group;
            for(size_t k=0;k<q.size();k++){
                int xx=q[k]%p.w,yy=q[k]/p.w;control(xx,yy,z);
                for(int j=max(0,yy-1);j<=min(yy+1,p.h-1);j++)for(int i=max(0,xx-1);i<=min(xx+1,p.w-1);i++){
                    int idx=j*p.w+i;if(ink[idx]&&used[idx]<0){q.push_back(idx);used[idx]=group;}
                }
            }
            check(q.size()<=ink.size()/4,"Selected a large filled area. Isolate linework first");
        }
    }
    void vectors(){
        auto layer=json::parse(readstr(p.file(c.at("lines")),64u<<20));
        check(layer.at("type")=="FeatureCollection","Use a GeoJSON FeatureCollection");
        bool geographic=c.contains("bounds");double l=0,b=0,r=0,t=0;
        if(geographic){
            const auto& bounds=c.at("bounds");l=bounds.at(0);b=bounds.at(1);r=bounds.at(2);t=bounds.at(3);
            check(r>l&&t>b,"Invalid [left,bottom,right,top] extent");
        }else check(c.value("space","")=="pixels","Specify space=pixels or bounds");
        int total=0;
        for(auto& feature:layer.at("features")){
            const auto& geom=feature.at("geometry");string kind=geom.at("type");
            const auto& lines=geom.at("coordinates");auto key=c.value("field","elevation");
            auto line=[&](const json& pts){
                check(pts.is_array()&&pts.size()>=2,"Empty line");
                bool fromProp=feature.contains("properties")&&feature.at("properties").contains(key)&&!feature.at("properties").at(key).is_null();
                double z=fromProp?feature.at("properties").at(key).get<double>():pts.at(0).at(2).get<double>();
                double ax=0,ay=0;bool first=true;
                for(auto& pt:pts){
                    double x=pt.at(0),y=pt.at(1);
                    if(!fromProp)check(abs(pt.at(2).get<double>()-z)<.0001,"Use a constant elevation for each line");
                    if(geographic){x=(x-l)/(r-l)*(p.w-1);y=(t-y)/(t-b)*(p.h-1);}
                    xy(x,y,p.w,p.h);
                    if(!first){
                        int n=max(1,int(ceil(1.6*hypot((x-ax)/(p.w-1)*W,(y-ay)/(p.h-1)*H))));
                        total+=n;check(total<8000000,"Simplify long lines");
                        for(int j=1;j<n;j++)control(ax+(x-ax)*j/n,ay+(y-ay)*j/n,z);
                    }
                    control(x,y,z);ax=x;ay=y;first=false;
                }
            };
            if(kind=="LineString")line(lines);
            else{check(kind=="MultiLineString","Expected LineString or MultiLineString");for(auto& u:lines)line(u);}
        }
    }
    void solve(){
        if(mode()=="raster")raster();else vectors();
        for(auto& v:c["points"])control(v.at(0),v.at(1),v.at(2));
        set<float> alt;vector<int> q;Bytes seen=fixed;
        for(int i=0;i<W*H;i++)if(fixed[i]){alt.insert(g.p[i]);q.push_back(i);}
        check(alt.size()>=2,"Calibrate at least two different elevations");
        for(size_t j=0;j<q.size();j++){
            int i=q[j],x=i%W,y=i/W;
            for(int k:{x?i-1:i,x+1<W?i+1:i,y?i-W:i,y+1<H?i+W:i}){
                if(!seen[k]){seen[k]=1;q.push_back(k);g.p[k]=g.p[i];}
            }
        }
        double dx=p.sx/(W-1),dy=p.sy/(H-1);float ux=float(dy*dy/(dx*dx+dy*dy))*.5f,uy=.5f-ux;
        float omega=min(1.955f,2.f/(1.f+3.141593f/max(W,H)));
        float minz=*alt.begin(),maxz=*alt.rbegin();
        for(int it=0;it<1250;it++){
            float change=0;
            for(int phase=0;phase<2;phase++)for(int y=0;y<H;y++)for(int x=(y+phase)&1;x<W;x+=2){
                int i=x+y*W;if(fixed[i])continue;
                float z=g.p[i],aim=ux*(g.at(x-1,y)+g.at(x+1,y))+uy*(g.at(x,y-1)+g.at(x,y+1));
                float v=clamp(z+(aim-z)*omega,minz,maxz);change=max(change,abs(v-z));g.p[i]=v;
            }
            if(change<max(.0001f,.000002f*(maxz-minz)))break;
        }
        warnings.push_back("等高线之间采用调和插值，边界取零法向梯度。控制范围外及未标定峰谷仅供示意。");
    }
    string mode()const{return p.mode;}
    void water(){
        Bytes occupied;
        if(c.contains("water"))occupied.resize(p.w*p.h);
        for(auto& w:c["water"]){
            string kind=w.at("kind");float z=w.at("level_m");
            check((kind=="lake"||kind=="sea"||kind=="river")&&abs(z)<1e7,"Invalid level or kind in water");
            auto a=p.wic.image(p.file(w.at("mask")));check(a.w==p.w&&a.h==p.h,"Water masks must match the map");
            auto active=[&](int i){auto t=&a.p[i*3];return (int(t[0])*299+int(t[1])*587+int(t[2])*114)>=128000;};
            for(int i=0;i<p.w*p.h;i++)if(active(i)){check(!occupied[i],"Overlapping water masks");occupied[i]=1;}
            int n=0;
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                int xx=int(round(x*double(p.w-1)/(W-1))),yy=int(round(y*double(p.h-1)/(H-1)));
                if(active(xx+yy*p.w)){
                    int j=x+y*W;wet[j]=kind=="sea"?1:2;fixed[j]=1;g.p[j]=z;n++;
                }
            }
            check(n,"Empty water mask at requested resolution");levels.push_back({{"kind",kind},{"level_m",z},{"grid_samples",n}});
        }
        if(!levels.empty())warnings.push_back("水面按给定水位铺平，不包含水下地形。河流分段需分别提供水位。");
    }
    Mesh(Inputs& src):p(src),c(p.cfg){
        bool native=c.value("native_grid",false);int n=c.value("resolution",181);
        if(native){
            check(mode()=="dem"&&p.raw.w*p.raw.h<=1200000&&max(p.raw.w,p.raw.h)<=2400,"Native grid needs a DEM up to 1.2 MP and 2400 px/side");
            W=p.raw.w;H=p.raw.h;
        }else {
            check(n>=32&&n<=401,"Resolution 32..401");
            W=max(3,int(round((n-1)*p.sx/max(p.sx,p.sy)))+1);
            H=max(3,int(round((n-1)*p.sy/max(p.sx,p.sy)))+1);
        }
        g=mode()=="dem"?p.raw.scale(W,H):Grid(W,H);
        wet.resize(W*H);fixed.resize(W*H);
        water();if(mode()!="dem")solve();
        auto mm=minmax_element(g.p.begin(),g.p.end());lo=*mm.first;hi=*mm.second;
        step=c.value("interval_m",max(1.,round((hi-lo)/18.)));
        check(step>.0001&&step<1e7,"Set a valid positive contour interval");
        auto m=c.value("labels",json::array());
        if(m.is_string()){auto extra=json::parse(readstr(p.file(m)));m=extra.at("labels");}
        check(m.is_array()&&m.size()<=300,"Specify a labels array or a picker file (maximum 300)");
        for(auto& v:m){
            double x=v.at("xy").at(0),y=v.at("xy").at(1);xy(x,y,p.w,p.h);string title=v.at("name");
            check(title.size()&&title.size()<=256,"Empty or too long label");
            marks.push_back({{"name",title},{"local",v.value("local","")},{"x",x/(p.w-1)},{"y",y/(p.h-1)}});
        }
    }
};
} 
