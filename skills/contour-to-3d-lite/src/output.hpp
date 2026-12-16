#pragma once
namespace c3 {
using Col=array<double,3>;
inline Col mix(Col a,Col b,double t){for(int i=0;i<3;i++)a[i]+=(b[i]-a[i])*t;return a;}
inline Col times(Col a,double t){for(double& v:a)v*=t;return a;}
inline void pixel(unsigned char* p,Col a){for(int i=0;i<3;i++)p[i]=static_cast<unsigned char>(clamp(int(a[i]+.5),0,255));}
inline vector<Bytes> atlas(Mesh& m,const Masks& masks){
    Inputs& p=m.p;
    int N=clamp(m.c.value("texture_size",900),320,2048);
    int w=max(3,int(round(N*p.sx/max(p.sx,p.sy)))),h=max(3,int(round(N*p.sy/max(p.sx,p.sy))));
    const bool thematic=!masks.water.empty();
    Rgb relief(w,h),lines(w,h),shade(w,h),cover;if(thematic)cover=Rgb(w,h);
    const Grid& g=m.g;bool warm=m.c.value("palette","alpine")=="canyon";
    vector<Col> colors={{51,110,103},{104,152,118},{169,190,140},{217,207,166},{192,164,131},{160,150,142},{206,209,213},{248,250,255}};
    if(warm)colors={{74,117,102},{147,155,103},{212,184,128},{207,142,85},{177,93,58},{205,152,122},{235,197,156},{250,233,203}};
    double step=m.step,dx=p.sx/(g.w-1),dy=p.sy/(g.h-1),gx=double(g.w-1)/(w-1),gy=double(g.h-1)/(h-1);
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
        double u=x*gx,v=y*gy,z=g.sample(u,v);
        int k=int(round(u))+g.w*int(round(v));
        double a=(g.sample(u+1,v)-g.sample(u-1,v))/(2*dx),b=(g.sample(u,v+1)-g.sample(u,v-1))/(2*dy);
        double light=(.46*a+.54*b+.70)/sqrt(1+a*a+b*b);
        double l=clamp(1+(light-.70)*.59,.42,1.18);
        double t=clamp((z-m.lo)/max(.01,double(m.hi-m.lo)),0.,1.)*(colors.size()-1);
        int j=min(int(t),int(colors.size()-2));Col c=times(mix(colors[j],colors[j+1],t-j),l);
        double dh=max(.0001,hypot(a*dx*gx,b*dy*gy));double i=round(z/step);
        double dist=abs(z-step*i)/dh;
        double strength=dh<.00011?0:clamp((fmod(abs(i),5.)<.01?1.48:1.02)-dist,0.,1.);
        Col ink=mix(times({245,244,229},.45+.55*l),{125,79,49},strength*.95);
        if(m.wet[k]){c=m.wet[k]==1?Col{72,157,197}:Col{98,181,199};ink=mix(c,{226,249,252},.53);}
        pixel(relief(x,y),c);pixel(lines(x,y),ink);pixel(shade(x,y),times({201,202,203},l));
        if(thematic){
            int tx=int(round(x*double(p.w-1)/(w-1))),ty=int(round(y*double(p.h-1)/(h-1)));
            int id=tx+ty*p.w;
            if(masks.water[id]){
                bool edge=(tx>0&&!masks.water[id-1])||(tx+1<p.w&&!masks.water[id+1])||(ty>0&&!masks.water[id-p.w])||(ty+1<p.h&&!masks.water[id+p.w]);
                c=edge?Col{126,218,245}:Col{25,131,188};
            }else if(masks.ice[id])c=times({198,237,255},.65*l+.34);
            else c=mix(times({177,161,137},l),c,.67);
            pixel(cover(x,y),c);
        }
    }
    vector<Bytes> r;r.push_back(p.wic.png(relief));r.push_back(p.wic.png(lines));r.push_back(p.wic.png(shade));
    if(thematic)r.push_back(p.wic.png(cover));return r;
}
// Y-up, real scale. The neutral plinth is a separate primitive and does not alter the DEM.
inline void glb(const Mesh& m,const Bytes& tex,const Path& dest,const json& sources){
    int w=m.W,h=m.H,n=w*h;double width=m.p.sx,depth=m.p.sy;
    float dx=float(width/(w-1)),dy=float(depth/(h-1));
    const Grid& g=m.g;
    F xyz,normal,uv;vector<uint32_t> tri;
    xyz.reserve(n*3);normal.reserve(n*3);uv.reserve(n*2);tri.reserve(6*(w-1)*(h-1));
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
        double u=double(x)/(w-1),v=double(y)/(h-1);uint32_t i=x+y*w,j=i+w;
        xyz.insert(xyz.end(),{float((u-.5)*width),g(x,y),float((v-.5)*depth)});
        float a=(g.at(x-1,y)-g.at(x+1,y))/((x&&x+1<w?2:1)*dx),b=(g.at(x,y-1)-g.at(x,y+1))/((y&&y+1<h?2:1)*dy);
        float mag=sqrtf(1+a*a+b*b);normal.insert(normal.end(),{a/mag,1/mag,b/mag});
        uv.insert(uv.end(),{float(u),float(v)});if(x<w-1&&y<h-1)tri.insert(tri.end(),{i,j,i+1,i+1,j,j+1});
    }
    json views=json::array(),access=json::array();Bytes bin;
    auto align4=[&](){while(bin.size()%4)bin.push_back(0);};
    auto view=[&](const auto& vec,int target){
        align4();int idx=int(views.size());
        auto first=reinterpret_cast<const unsigned char*>(vec.data());size_t len=vec.size()*sizeof(*vec.data());
        json item={{"buffer",0},{"byteOffset",bin.size()},{"byteLength",len}};if(target)item["target"]=target;
        views.push_back(item);bin.insert(bin.end(),first,first+len);return idx;
    };
    auto attr=[&](const auto& vec,int stride,int comp,string type,bool pos=false){
        int v=view(vec,stride==1?34963:34962);
        json item={{"bufferView",v},{"componentType",comp},{"count",vec.size()/stride},{"type",type}};
        if(pos){
            json lo=json::array(),hi=json::array();for(int j=0;j<3;j++){
                float mn=vec[j],mx=mn;
                for(size_t k=j;k<vec.size();k+=3){mn=min(mn,float(vec[k]));mx=max(mx,float(vec[k]));}lo.push_back(mn);hi.push_back(mx);
            }item["min"]=lo;item["max"]=hi;
        }
        access.push_back(item);return int(access.size()-1);
    };
    json attrs;attrs["POSITION"]=attr(xyz,3,5126,"VEC3",true);attrs["NORMAL"]=attr(normal,3,5126,"VEC3");attrs["TEXCOORD_0"]=attr(uv,2,5126,"VEC2");
    int topTri=attr(tri,1,5125,"SCALAR");json top={{"attributes",attrs},{"indices",topTri},{"material",0}};
    F base,sideNormals;tri.clear();
    float floor=m.lo-float(.032*max(width,depth));
    auto side=[&](int start,int step,int count,float a,float b){
        uint32_t k=uint32_t(base.size()/3);
        for(int j=0;j<count;j++){
            int i=(start+j*step)*3;
            base.insert(base.end(),{xyz[i],xyz[i+1],xyz[i+2],xyz[i],floor,xyz[i+2]});
            sideNormals.insert(sideNormals.end(),{a,0,b,a,0,b});if(j){tri.insert(tri.end(),{k-2,k,k-1,k-1,k,k+1});}k+=2;
        }
    };
    side(0,1,w,0,-1);side(w-1,w,h,1,0);side(n-1,-1,w,0,1);side(n-w,-w,h,-1,0);
    uint32_t z=uint32_t(base.size()/3);
    for(int i:{0,w-1,n-w,n-1}){base.insert(base.end(),{xyz[i*3],floor,xyz[i*3+2]});sideNormals.insert(sideNormals.end(),{0,-1,0});}
    tri.insert(tri.end(),{z,z+1,z+2,z+1,z+3,z+2});
    json mat;
    mat["POSITION"]=attr(base,3,5126,"VEC3",true);mat["NORMAL"]=attr(sideNormals,3,5126,"VEC3");
    json plinth={{"attributes",mat},{"indices",attr(tri,1,5125,"SCALAR")},{"material",1}};
    int bitmap=view(tex,0);align4();
    json doc;
    doc["asset"]={{"version","2.0"},{"generator","Contour to 3D Lite"},{"extras",{{"sources",sources},{"units","metres"},{"base","Illustrative plinth, not subsurface data"}}}};
    doc["scene"]=0;doc["scenes"]=json::array({{{"nodes",{0}}}});doc["nodes"]=json::array({{{"mesh",0},{"name","Terrain"}}});
    doc["meshes"]=json::array({{{"primitives",json::array({top,plinth})}}});
    doc["buffers"]=json::array({{{"byteLength",bin.size()}}});doc["bufferViews"]=views;doc["accessors"]=access;
    doc["images"]=json::array({{{"mimeType","image/png"},{"bufferView",bitmap}}});
    doc["samplers"]=json::array({{{"wrapS",33071},{"wrapT",33071},{"magFilter",9729},{"minFilter",9987}}});
    doc["textures"]=json::array({{{"source",0},{"sampler",0}}});
    json face={{"metallicFactor",0},{"roughnessFactor",1},{"baseColorTexture",{{"index",0}}}};
    json trim={{"metallicFactor",0},{"roughnessFactor",.91},{"baseColorFactor",{.31,.36,.42,1.}}};
    doc["materials"]=json::array({{{"name","Map"},{"pbrMetallicRoughness",face},{"doubleSided",true}},{{"name","Base"},{"pbrMetallicRoughness",trim},{"doubleSided",true}}});
    string j=doc.dump();while(j.size()%4)j+=' ';
    Bytes file;file.reserve(28+bin.size()+j.size());
    auto add=[&](uint32_t x){auto d=(const unsigned char*)&x;file.insert(file.end(),d,d+4);};
    add(0x46546c67);add(2);add(uint32_t(28+j.size()+bin.size()));add(uint32_t(j.size()));add(0x4e4f534a);
    file.insert(file.end(),j.begin(),j.end());add(uint32_t(bin.size()));add(0x004e4942);
    file.insert(file.end(),bin.begin(),bin.end());write(dest,file);
}
}

