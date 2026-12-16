#pragma once
#define NOMINMAX
#define WIN32_LEAN_AND_MEAN
#include "common.hpp"
#include <windows.h>
#include <commdlg.h>
#include <shellapi.h>
#include <wincodec.h>
#include <objbase.h>
#include <nlohmann/json.hpp>
#include <iomanip>
#include <sstream>
#include <cctype>
#include <cstdio>
#include <set>
namespace c3{
using json=nlohmann::json;
inline Path root(){
    vector<wchar_t> buf(32768);DWORD n=GetModuleFileNameW(NULL,buf.data(),DWORD(buf.size()));
    check(n&&n<buf.size(),"Unable to find program folder");return Path(buf.data()).parent_path();
}
inline void ensure(HRESULT r,const string& error){if(FAILED(r))throw runtime_error(error);}
template<class T> struct Ptr{
    T* p=nullptr;Ptr()=default;Ptr(const Ptr&)=delete;~Ptr(){if(p)p->Release();}
    T* operator->(){return p;} T** put(){return &p;}
};
inline void sizeCheck(int w,int h){
    check(w>=2&&h>=2&&max(w,h)<=12288&&int64_t(w)*h<=16000000,"Need a 2D map up to 16 MP, 12 288 px/side");
}
struct Wic{
    Ptr<IWICImagingFactory> f;
    Wic(){
        ensure(CoCreateInstance(CLSID_WICImagingFactory,nullptr,CLSCTX_INPROC_SERVER,IID_IWICImagingFactory,(void**)f.put()),"Windows image service unavailable");
    }
    Bytes load(const Path& file,int& w,int& h,bool gray=false){
        Ptr<IWICBitmapDecoder> d;Ptr<IWICBitmapFrameDecode> frame;Ptr<IWICFormatConverter> conv;
        ensure(f->CreateDecoderFromFilename(file.c_str(),nullptr,GENERIC_READ,WICDecodeMetadataCacheOnDemand,d.put()),"Cannot read the input image "+file.u8string());
        ensure(d->GetFrame(0,frame.put()),"Invalid image");UINT W=0,H=0;
        ensure(frame->GetSize(&W,&H),"Invalid dimensions");sizeCheck(int(W),int(H));w=int(W);h=int(H);
        if(gray){
            WICPixelFormatGUID fmt;frame->GetPixelFormat(&fmt);
            check(IsEqualGUID(fmt,GUID_WICPixelFormat16bppGray),"DEM images must be 16-bit grayscale");
        }
        ensure(f->CreateFormatConverter(conv.put()),"Missing image converter");
        ensure(conv->Initialize(frame.p,gray?GUID_WICPixelFormat16bppGray:GUID_WICPixelFormat24bppRGB,WICBitmapDitherTypeNone,nullptr,0,WICBitmapPaletteTypeCustom),"Image format not supported");
        int stride=w*(gray?2:3);Bytes out(stride*h);
        ensure(conv->CopyPixels(nullptr,stride,UINT(out.size()),out.data()),"Incomplete image");return out;
    }
    Rgb image(const Path& path){Rgb im;im.p=load(path,im.w,im.h);return im;}
    Bytes png(int w,int h,const Bytes& bytes,bool mask=false){
        check(bytes.size()==size_t(w)*h*(mask?1:3),"Invalid image buffer");
        Ptr<IStream> stream;Ptr<IWICBitmapEncoder> enc;Ptr<IWICBitmapFrameEncode> frame;
        ensure(CreateStreamOnHGlobal(nullptr,TRUE,stream.put()),"Memory stream failed");
        ensure(f->CreateEncoder(GUID_ContainerFormatPng,nullptr,enc.put()),"Missing PNG encoder");
        ensure(enc->Initialize(stream.p,WICBitmapEncoderNoCache),"PNG encoder init failed");
        ensure(enc->CreateNewFrame(frame.put(),nullptr),"PNG frame failed");
        ensure(frame->Initialize(nullptr),"PNG frame init failed");
        ensure(frame->SetSize(w,h),"Invalid PNG size");
        auto expected=mask?GUID_WICPixelFormat8bppGray:GUID_WICPixelFormat24bppRGB;
        auto pix=expected;ensure(frame->SetPixelFormat(&pix),"PNG format failed");
        Bytes bgr;const Bytes* data=&bytes;
        if(!mask&&IsEqualGUID(pix,GUID_WICPixelFormat24bppBGR)){
            bgr=bytes;for(size_t i=0;i<bgr.size();i+=3)swap(bgr[i],bgr[i+2]);data=&bgr;
        }else check(IsEqualGUID(pix,expected),"Missing PNG format");
        ensure(frame->WritePixels(h,w*(mask?1:3),UINT(bytes.size()),const_cast<BYTE*>(data->data())),"Cannot encode PNG pixels");
        ensure(frame->Commit(),"Invalid PNG frame");ensure(enc->Commit(),"Invalid PNG stream");
        STATSTG stat{};stream->Stat(&stat,STATFLAG_NONAME);check(stat.cbSize.QuadPart>0&&stat.cbSize.HighPart==0,"PNG size error");
        Bytes b(stat.cbSize.LowPart);stream->Seek({},STREAM_SEEK_SET,nullptr);ULONG got=0;
        ensure(stream->Read(b.data(),ULONG(b.size()),&got),"Cannot read PNG bytes");check(got==b.size(),"PNG size mismatch");return b;
    }
    Bytes png(const Rgb& x){return png(x.w,x.h,x.p);}
};
inline string lower(string s){for(char& c:s)c=char(tolower(static_cast<unsigned char>(c)));return s;}
inline Path safe(const Path& dir,const string& name){
    Path rel=fs::u8path(name);
    check(!name.empty()&&!rel.has_root_path()&&name.find(':')==string::npos&&name.find('\0')==string::npos,"Use a relative path inside the project");
    auto folder=fs::canonical(dir);
    auto file=fs::canonical(folder/rel);
    auto r=file.lexically_relative(folder);
    check(!r.empty()&&*r.begin()!=L".."&&fs::is_regular_file(file),"Input must be a regular file inside the project");
    return file;
}
inline string b64(const unsigned char* b,size_t n){
    const char* a="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    string result;result.reserve(((n+2)/3)*4);
    for(size_t i=0;i<n;i+=3){
        unsigned v=(unsigned(b[i])<<16)|(i+1<n?unsigned(b[i+1])<<8:0)|(i+2<n?b[i+2]:0);
        result.push_back(a[(v>>18)&63]);result.push_back(a[(v>>12)&63]);
        result.push_back(i+1<n?a[(v>>6)&63]:'=');result.push_back(i+2<n?a[v&63]:'=');
    }return result;
}
inline string b64(const Bytes& b){return b64(b.data(),b.size());}
inline void substitute(string& s,const string& a,const string& b){
    auto p=s.find(a);check(p!=string::npos,"Invalid template, missing "+a);s.replace(p,a.size(),b);
}
inline string jsval(const json& x){
    auto s=x.dump(-1,' ',true);string out;out.reserve(s.size());
    for(char c:s){if(c=='<')out+="\\u003c";else if(c=='>')out+="\\u003e";else if(c=='&')out+="\\u0026";else out+=c;}return out;
}
template<class T> inline T getnum(const unsigned char* p){T out;memcpy(&out,p,sizeof(out));return out;}
inline Grid npy(const Path& path){
    auto b=read(path,140u<<20);check(b.size()>20&&!memcmp(b.data(),"\x93NUMPY",6)&&b[6]>=1&&b[6]<=3,"Need a numeric 2D NPY grid");
    size_t base=b[6]==1?10:12,n=b[6]==1?getnum<uint16_t>(&b[8]):getnum<uint32_t>(&b[8]);
    check(n<=65536&&n+base<=b.size(),"Bad NPY header");
    string s((char*)b.data()+base,n);auto pos=s.find("'shape'"),dt=s.find("'descr'");
    check(s.find("False")!=string::npos&&s.find("True")==string::npos&&pos!=string::npos&&dt!=string::npos,"Use C-order NPY arrays");
    auto left=s.find('(',pos);int x=0,y=0;char close=0;check(left!=string::npos&&sscanf(s.c_str()+left,"( %d , %d %c",&y,&x,&close)==3&&close==')',"Need a two-dimensional DEM");
    sizeCheck(x,y);auto quote=s.find('\'',dt+7);check(quote!=string::npos,"Missing dtype");
    string type=s.substr(quote+1,3);int l=type.size()==3?type[2]-'0':0;
    check((type=="<f4"||type=="<f8"||type=="<i2"||type=="<u2"||type=="<i4"||type=="<u4"||type=="|u1")&&n+base+size_t(x)*y*l==b.size(),"DEM must use little-endian f4, f8, i2, u2, i4, u4 or u1");
    Grid g(x,y);for(int i=0;i<x*y;i++){
        auto p=b.data()+n+base+i*l;
        g.p[i]=type=="<f4"?getnum<float>(p):type=="<f8"?float(getnum<double>(p)):type=="<i2"?float(getnum<int16_t>(p)):type=="<u2"?float(getnum<uint16_t>(p)):type=="<i4"?float(getnum<int32_t>(p)):type=="<u4"?float(getnum<uint32_t>(p)):float(*p);
    }return g;
}
inline Grid demfile(const Path& path,Wic& wic){
    string ext=lower(path.extension().u8string());
    if(ext==".npy")return npy(path);
    if(ext==".csv"||ext==".txt"){
        istringstream file(readstr(path,100u<<20));string line;Grid g;int w=0;
        while(getline(file,line)){
            if(line.rfind("\xef\xbb\xbf",0)==0)line.erase(0,3);
            if(line.find_first_not_of(" \t\r")==string::npos)continue;
            if(ext==".csv"){
                size_t a=0;for(;;){auto b=line.find(',',a);check(line.substr(a,b-a).find_first_not_of(" \t\r")!=string::npos,"Empty CSV cell");if(b==string::npos)break;a=b+1;}
            }
            replace(line.begin(),line.end(),',',' ');istringstream s(line);float q;int n=0;
            while(s>>q){g.p.push_back(q);n++;}
            check(n>0&&s.eof()&&(!w||n==w)&&g.p.size()<=16000000,"Invalid numeric grid or inconsistent row length");w=n;g.h++;
        }g.w=w;sizeCheck(g.w,g.h);return g;
    }
    int w,h;auto p=wic.load(path,w,h,true);Grid g(w,h);for(int i=0;i<w*h;i++)g.p[i]=getnum<uint16_t>(&p[i*2]);return g;
}
inline void gridfile(const Grid& g,const Path& path){
    string header="{'descr': '<f4', 'fortran_order': False, 'shape': ("+to_string(g.h)+", "+to_string(g.w)+"), }";
    header+=string(63-(header.size()+10)%64,' ')+"\n";
    string s="\x93NUMPY\x01\x00"s;auto n=uint16_t(header.size());s.append((char*)&n,2);s+=header;
    s.append((const char*)g.p.data(),g.p.size()*4);write(path,s);
}
}

