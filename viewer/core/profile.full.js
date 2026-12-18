// Edition-specific legend and interpolation rules.
if(D.surface)kind=4;
const introProfile={
 grid:D.shape,
 customTexture:false,
 reducedGrid:false,
 surfaceTitle:'冰雪与河流',
 waterTitle:'主河道',
 waterOutline:'河岸加描边，线宽仅作示意',
 interpolation:'由标定线和已知高程构建三角网。线间为插值，控制范围外沿用最近样本。',
 waterNote:'蓝色沿河谷叠加在原高程上，亮色边线帮助远距离识别。水体分类的范围不能直接用于测量河宽、河深或流速。',
};
