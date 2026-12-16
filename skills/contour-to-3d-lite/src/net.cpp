// Two small map + relief networks, implemented with x64 baseline SSE2.
// No GPU runtime, Python, ONNX library or remote service is required.
#include "common.hpp"
#include <immintrin.h>
namespace c3 {
namespace {
using namespace std;
template<class Func> void rows(int n,const Func& fn){
    int count=min({8,int(thread::hardware_concurrency()),(n+4)/5});
    if(count<2){fn(0,n);return;}
    vector<thread> workers;
    try{for(int i=1;i<count;i++)workers.emplace_back(fn,n*i/count,n*(i+1)/count);}
    catch(...){for(auto& w:workers)w.join();throw;}
    fn(0,n/count);for(auto& w:workers)w.join();
}
int refl(int a,int n,bool edge){
    while(a<0||a>=n){a=a<0?-a-int(edge):2*n-a-2+int(edge);}return a;
}
Grid smooth(const Grid& a,float sigma){
    int W=a.w,H=a.h,d=int(4*sigma+.5f);
    F k(2*d+1);
    for(int i=-d;i<=d;i++)k[i+d]=expf(-.5f*i*i/(sigma*sigma));
    float sum=accumulate(k.begin(),k.end(),0.f);
    for(float& v:k)v/=sum;
    Grid b(W,H),c(W,H);
    for(int y=0;y<H;y++)for(int j=-d;j<=d;j++){
        const float* s=&a.p[refl(y+j,H,true)*W];
        float* t=&b.p[y*W];float f=k[j+d];for(int x=0;x<W;x++) t[x]+=s[x]*f;
    }
    for(int y=0;y<H;y++)for(int j=-d;j<=d;j++){
        const float* s=&b.p[y*W];float* t=&c.p[y*W];float f=k[j+d];int low=max(0,-j),high=min(W,W-j);
        for(int x=0;x<low;x++)t[x]+=s[refl(x+j,W,true)]*f;
        for(int x=low;x<high;x++)t[x]+=s[x+j]*f;
        for(int x=high;x<W;x++)t[x]+=s[refl(x+j,W,true)]*f;
    }
    return c;
}
struct Tensor{
    int w,h,c;F p;
    Tensor(int w,int h,int c):w(w),h(h),c(c),p(size_t(w)*h*c){}
    const float* at(int x,int y)const{return &p[(y*w+x)*c];}
    float* at(int x,int y){return &p[(y*w+x)*c];}
};
Tensor features(const Rgb& im,const Grid& g,double sx,double sy){
    int W=g.w,H=g.h;
    Grid cyan(W,H),slope(W,H);
    Tensor f(W,H,16);
    auto sorted=g.p;sort(sorted.begin(),sorted.end());
    auto q=[&](double p){double a=p*(sorted.size()-1);size_t b=size_t(a);return float(sorted[b]+(a-b)*(sorted[b+1]-sorted[b]));};
    float lo=q(.03),hi=q(.97);
    auto v=smooth(g,.9f);
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){
        auto t=im(x,y);
        float r=t[0]/255.f,u=t[1]/255.f,b=t[2]/255.f;
        float cy=cyan(x,y)=min(u-r,b-r);
        float dx=float((v.at(x+1,y)-v.at(x-1,y))/((x&&x<W-1?2:1)*sx));
        float dy=float((v.at(x,y+1)-v.at(x,y-1))/((y&&y<H-1?2:1)*sy));
        float grad=slope(x,y)=sqrtf(dx*dx+dy*dy);
        auto a=f.at(x,y);
        a[0]=3*(r-.7f);a[1]=3*(u-.7f);a[2]=3*(b-.7f);a[3]=5*(b-r);a[4]=8*cy;a[5]=9*(b-u);
        a[6]=(g(x,y)-1750)/2000;a[7]=(g(x,y)-(lo+hi)*.5f)/max(25.f,hi-lo);a[8]=3*grad;
    }
    for(int d:{3,14}){
        auto sm=smooth(g,float(d));
        Grid low(W,H),high(W,H);
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            float mn=g(x,y),mx=mn;
            for(int i=max(0,x-d);i<=min(x+d,W-1);i++){mn=min(mn,g(i,y));mx=max(mx,g(i,y));}
            low(x,y)=mn;high(x,y)=mx;
        }
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            float mn=low(x,y),mx=high(x,y);
            for(int i=max(y-d,0);i<=min(y+d,H-1);i++){mn=min(mn,low(x,i));mx=max(mx,high(x,i));}
            float h=g(x,y);auto a=f.at(x,y)+(d==3?9:11);
            a[0]=(h-mn)/(mx-mn+1)*2-1;a[1]=float((h-sm(x,y))*10/(d*(sx+sy)));
        }
    }
    auto a=smooth(cyan,3),b=smooth(cyan,10),c=smooth(slope,5);
    for(int i=0;i<W*H;i++){auto t=&f.p[i*16]; t[13]=a.p[i]*14;t[14]=b.p[i]*14;t[15]=c.p[i]*3;}
    for(float& k:f.p)k=clamp(k,-4.f,4.f);
    return f;
}
Tensor padded(const Tensor& in,bool swap){
    int iw=swap?in.h:in.w,ih=swap?in.w:in.h;Tensor out(((iw+7)&~7)+32,((ih+7)&~7)+32,in.c);
    for(int y=0;y<out.h;y++)for(int x=0;x<out.w;x++){
        int j=refl(y-16,ih,false),i=refl(x-16,iw,false);
        memcpy(out.at(x,y),swap?in.at(j,i):in.at(i,j),in.c*4);
    }return out;
}
struct Layer{
    int ic,oc,k;F bias,w;
    Layer(const Bytes& b,size_t& offset){
        auto take=[&](void* dest,size_t len){check(len<=b.size()-offset,"Truncated network data");memcpy(dest,b.data()+offset,len);offset+=len;};
        take(&ic,4);take(&oc,4);take(&k,4);
        check(ic>=1&&ic<=160&&oc>=1&&oc<=96&&((k==3&&oc%8==0)||(k==1&&oc==3)),"Invalid model layer");
        F scale(oc);bias.resize(oc);
        take(bias.data(),4*oc);take(scale.data(),4*oc);
        const int n=ic*k*k;
        vector<int8_t> data(n*oc);take(data.data(),data.size());w.resize(n*oc);
        int step=k==3?8:3;
        for(int j=0;j<oc;j+=step)for(int i=0;i<n;i++)for(int t=0;t<step;t++)
            w[j*n+i*step+t]=data[i*oc+j+t]*scale[j+t];
    }
    Tensor operator()(const Tensor& x)const{
        check(ic==x.c,"Incompatible network dimensions");int W=x.w,H=x.h;
        Tensor y(W,H,oc);
        if(k==1){
            for(int i=0;i<W*H;i++){
                const float* s=&x.p[i*ic];float* d=&y.p[3*i];
                for(int j=0;j<3;j++){
                    float v=bias[j];for(int a=0;a<ic;a++)v+=s[a]*w[a*3+j];d[j]=v;
                }
            }return y;
        }
        check(W%4==0,"Bad tensor width");
        Tensor pad(W+2,H+2,ic);
        for(int i=0;i<H;i++)memcpy(pad.at(1,i+1),x.at(0,i),ic*W*4);
        rows(H,[&](int low,int high){
            for(int j=low;j<high;j++){
                for(int q=0;q<oc;q+=8){
                    for(int i=0;i<W;i+=4){
                        __m128 a=_mm_loadu_ps(&bias[q]),b=_mm_loadu_ps(&bias[q+4]),c=a,d=b,e=a,f=b,g=a,h=b;
                        const float* weights=&w[q*9*ic];
                        for(int r=0;r<3;r++){
                            const float* s=pad.at(i,j+r);
                            for(int l=0;l<3*ic;l++,weights+=8,s++){
                                __m128 w0=_mm_loadu_ps(weights),w1=_mm_loadu_ps(weights+4);
                                __m128 v=_mm_set1_ps(s[0]);
                                a=_mm_add_ps(a,_mm_mul_ps(v,w0));b=_mm_add_ps(b,_mm_mul_ps(v,w1));
                                v=_mm_set1_ps(s[ic]);c=_mm_add_ps(c,_mm_mul_ps(v,w0));d=_mm_add_ps(d,_mm_mul_ps(v,w1));
                                v=_mm_set1_ps(s[ic*2]);e=_mm_add_ps(e,_mm_mul_ps(v,w0));f=_mm_add_ps(f,_mm_mul_ps(v,w1));
                                v=_mm_set1_ps(s[ic*3]);g=_mm_add_ps(g,_mm_mul_ps(v,w0));h=_mm_add_ps(h,_mm_mul_ps(v,w1));
                            }
                        }
                        float* dest=y.at(i,j)+q;
                        _mm_storeu_ps(dest,a);_mm_storeu_ps(dest+4,b);dest+=oc;
                        _mm_storeu_ps(dest,c);_mm_storeu_ps(dest+4,d);dest+=oc;
                        _mm_storeu_ps(dest,e);_mm_storeu_ps(dest+4,f);dest+=oc;
                        _mm_storeu_ps(dest,g);_mm_storeu_ps(dest+4,h);
                    }
                }
                for(int i=j*oc*W;i<(j+1)*oc*W;i++){float v=y.p[i];y.p[i]=v/(1+expf(-v));}
            }
        });
        return y;
    }
};

Tensor shrink(const Tensor& a){
    Tensor b(a.w/2,a.h/2,a.c);int m=a.c;
    for(int j=0;j<b.h;j++)for(int i=0;i<b.w;i++){
        auto u=a.at(i*2,j*2),v=a.at(i*2,j*2+1);auto s=b.at(i,j);
        for(int k=0;k<m;k++)s[k]=(u[k]+u[m+k]+v[k]+v[m+k])*.25f;
    }return b;
}
Tensor merge(const Tensor& a,const Tensor& b,bool up=true){
    Tensor t(b.w,b.h,a.c+b.c);
    for(int j=0;j<b.h;j++)for(int i=0;i<b.w;i++){
        auto p=t.at(i,j);memcpy(p+a.c,b.at(i,j),b.c*4);
        if(!up){memcpy(p,a.at(i,j),a.c*4);continue;}
        int u=i/2,v=j/2,uu=ix(u+(i%2?1:-1),a.w),vv=ix(v+(j%2?1:-1),a.h);
        auto c=a.at(u,v),d=a.at(uu,v),e=a.at(u,vv),f=a.at(uu,vv);
        for(int k=0;k<a.c;k++)p[k]=(9*c[k]+3*(d[k]+e[k])+f[k])*.0625f;
    }return t;
}
struct Net{
    vector<Layer> m;
    Net(const Path& path){
        auto b=read(path,1300000);check(b.size()>=4&&!memcmp(b.data(),"C3D2",4),"Invalid network file");
        size_t off=4;for(int j=0;j<16;j++)m.emplace_back(b,off);
        check(off==b.size()&&m.back().oc==3&&m.back().k==1,"Bad weights");
    }
    Tensor block(int index,const Tensor& f)const{return m[index+1](m[index](f));}
    Tensor run(const Tensor& x)const{
        auto a=block(0,x);auto b=block(2,shrink(a));auto c=block(4,shrink(b));auto d=block(6,shrink(c));
        auto r=block(8,merge(d,c));c.p.clear();d.p.clear();
        auto s=block(10,merge(r,b));auto t=block(12,merge(s,a));
        return block(14,merge(t,x,false));
    }
};
void prune(Bytes& mask,int W,int H,size_t limit){
    Bytes seen(mask.size());vector<int> q;
    for(int i=0;i<W*H;i++){
        if(seen[i]||!mask[i])continue;
        seen[i]=1;q.clear();q.push_back(i);
        for(size_t j=0;j<q.size();j++){
            int u=q[j]%W,v=q[j]/W;
            for(int y=max(v-1,0);y<=min(H-1,v+1);y++)for(int x=max(u-1,0);x<=min(W-1,u+1);x++){
                int z=y*W+x;if(!seen[z]&&mask[z]){q.push_back(z);seen[z]=1;}
            }
        }
        if(q.size()<limit)for(int z:q)mask[z]=0;
    }
}
}
Masks infer(const Rgb& im,const Grid& dem,double width,double depth,const Path& assets){
    int W=im.w,H=im.h;
    check(min(W,H)>=24&&max(W,H)<=1200&&W*H<=410000,"For recognition, downsize the aligned map to 410 000 pixels or fewer (24..1200 px/side)");
    auto f=features(im,dem.scale(W,H),width/(W-1),depth/(H-1));
    F ice(W*H),water(W*H);
    auto once=[&](const Net& net,bool swap,float factor){
        auto result=net.run(padded(f,swap));
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            auto s=result.at(16+(swap?y:x),16+(swap?x:y));float hi=max({s[0],s[1],s[2]});
            float a=expf(s[0]-hi),b=expf(s[1]-hi),c=expf(s[2]-hi),frac=factor/(a+b+c);
            ice[y*W+x]+=b*frac;water[y*W+x]+=c*frac;
        }
    };
    once(Net(assets/"context.c3d"),false,.5f);Net map(assets/"map.c3d");
    once(map,false,.25f);once(map,true,.25f);
    Masks m{Bytes(W*H),Bytes(W*H)};for(int j=0;j<W*H;j++){
        if(ice[j]>=.5f)m.ice[j]=255;if(water[j]>=.5f)m.water[j]=255;
    }
    prune(m.ice,W,H,20);prune(m.water,W,H,60);return m;
}
}

