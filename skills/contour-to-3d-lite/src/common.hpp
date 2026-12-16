#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <functional>
#include <iostream>
#include <limits>
#include <memory>
#include <numeric>
#include <stdexcept>
#include <string>
#include <thread>
#include <vector>
namespace c3 {
using namespace std;
namespace fs=std::filesystem;
using Path=fs::path;
using Bytes=vector<unsigned char>;
using F=vector<float>;
inline void check(bool cond,const string& message){if(!cond)throw runtime_error(message);}
inline Bytes read(const Path& path,size_t cap=128u<<20){
    ifstream f(path,ios::binary|ios::ate);
    check(bool(f),"Cannot open "+path.u8string());
    auto n=f.tellg();check(n>0&&uint64_t(n)<=cap,"File is empty or too large: "+path.u8string());
    Bytes b(static_cast<size_t>(n));f.seekg(0);f.read(reinterpret_cast<char*>(b.data()),n);
    check(bool(f),"File read interrupted");return b;
}
inline string readstr(const Path& p,size_t cap=16u<<20){auto b=read(p,cap);return string(b.begin(),b.end());}
template<class T> inline void write(const Path& path,const T& v) {
    ofstream f(path,ios::binary|ios::trunc);check(bool(f),"Cannot write "+path.u8string());
    f.write(reinterpret_cast<const char*>(v.data()),v.size()*sizeof(*v.data()));f.close();check(bool(f),"Write failed: "+path.u8string());
}
inline int ix(int a,int n){return a<0?0:a>=n?n-1:a;}
struct Rgb{int w=0,h=0; Bytes p;
    Rgb()=default;
    Rgb(int x,int y):w(x),h(y),p(size_t(x)*y*3){}
    unsigned char* operator()(int x,int y){return p.data()+(y*w+x)*3;}
    const unsigned char* operator()(int x,int y)const{return p.data()+(y*w+x)*3;}
};
struct Grid{
    int w=0,h=0; F p;
    Grid()=default;
    Grid(int x,int y):w(x),h(y),p(size_t(x)*y){}
    float& operator()(int x,int y){return p[y*w+x];}
    float operator()(int x,int y)const{return p[iy(x,y)];}
    int iy(int x,int y)const{return ix(y,h)*w+ix(x,w);}
    float at(int x,int y)const{return p[iy(x,y)];}
    float sample(double x,double y)const{
        int x0=int(floor(x)),y0=int(floor(y));
        float u=float(x-x0),v=float(y-y0);
        return (at(x0,y0)*(1-u)+at(x0+1,y0)*u)*(1-v)+(at(x0,y0+1)*(1-u)+at(x0+1,y0+1)*u)*v;
    }
    Grid scale(int x,int y)const{
        if(w==x&&h==y)return *this;Grid g(x,y);
        for(int j=0;j<y;j++)for(int i=0;i<x;i++)g(i,j)=sample(i*double(w-1)/(x-1),j*double(h-1)/(y-1));return g;
    }
};
struct Masks{Bytes ice,water;};
Masks infer(const Rgb& im,const Grid& dem,double width,double depth,const Path& assets);
}

