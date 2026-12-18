// Edition-specific legend and interpolation rules.
if(D.surface&&D.surface.show)kind=4;
const introProfile={
 grid:dims,
 customTexture:true,
 reducedGrid:!!D.fast,
 surfaceTitle:'冰雪与水体',
 waterTitle:'水体',
 waterOutline:'水体边缘为示意，需核对原图',
 interpolation:'根据标定线和已知高程进行调和插值。控制范围外及未标定的峰谷仅供示意。',
 waterNote:'蓝色表示推测的水体覆盖范围，亮色边线帮助远距离识别。水体分类的范围不能直接用于测量河宽、河深或流速。',
};
