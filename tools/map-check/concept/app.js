(function () {
  'use strict';

  var loaderEl = document.getElementById('loader');
  var loaderMsg = document.getElementById('loaderMsg');

  function fail(message) {
    if (loaderEl) {
      loaderEl.classList.add('error');
      var t = loaderEl.querySelector('.loader-title');
      if (t) t.textContent = '沙盘加载失败';
      if (loaderMsg) loaderMsg.textContent = message;
    }
  }

  if (!window.THREE) {
    fail('未能载入 3D 渲染库。请确认这个 HTML 文件完整，且没有被下载工具截断。');
    return;
  }

  const cfg=JSON.parse(new TextDecoder().decode(Uint8Array.from(atob(window.CT3_CONFIG),c=>c.charCodeAt(0))));
  const festival=cfg.preset==='festival';
  const image=new Image();
  document.title=cfg.title+' · Contour to 3D';
  document.querySelector('.brand h1').textContent=cfg.title;
  const seedHTML='<!doctype html>'+document.documentElement.outerHTML;
  image.onerror=()=>fail('图像解码失败');
  image.onload=()=>{try{init()}catch(err){console.error(err);fail('初始化失败 · '+err.message)}};
  image.src=window.__PLAN_REF__;
  function init(){
    // The construction space for the three prefabs is independent of input image coordinates.
    const W=150*Math.min(1,cfg.w/cfg.h),H=150*Math.min(1,cfg.h/cfg.w);
    const model=planConcept(image,cfg,W,H);
    const sceneScale=model.scale;
    if(!festival&&!model.objects.length)document.querySelector('.brand p').textContent='概念示意 · 点「布局」添加标记';
    function world(q){return {x:(q[0]-.5)*W,z:(q[1]-.5)*H}}
    function assetPoint(q){const a=world(q);return [1375+a.x/SX,740+a.z/SZ]}
    function esc(t){const e=document.createElement('span');e.textContent=t;return e.innerHTML}
    if(!festival)document.querySelectorAll('.loc:not([data-focus="overview"])').forEach(b=>b.remove());
    if(!model.paths.length)document.querySelectorAll('#btnFlow,.panel-head.sub,.legend-row').forEach(b=>b.hidden=true);
    if(model.missing)document.querySelector('.legend-note').textContent='部分入口无法连通';
    document.querySelector('.brand p').textContent=cfg.layout.width_m?'设计比例 · 距离为估算':'概念示意 · 无实测比例';
    var MAP_W = 2750, MAP_H = 1480;
    var SITE_W = 150, SITE_D = 80;
    var SX = SITE_W / MAP_W, SZ = SITE_D / MAP_H;
    var M_PER_UNIT = (cfg.layout.width_m||0)/W;
    var TAU = Math.PI * 2;

    function P(px, py) { return [(px - MAP_W / 2) * SX, (py - MAP_H / 2) * SZ]; }
    function V3(px, py, y) { var p = P(px, py); return new THREE.Vector3(p[0], y || 0, p[1]); }
    function clamp(v, a, b) { return Math.max(a, Math.min(b, v)); }
    function lerp(a, b, t) { return a + (b - a) * t; }

    function mulberry32(a) {
      return function () {
        a |= 0; a = (a + 0x6D2B79F5) | 0;
        var t = Math.imul(a ^ (a >>> 15), 1 | a);
        t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
      };
    }
    var rnd = mulberry32(20261218);

    function pointInPoly(poly, x, y) {
      var inside = false;
      for (var i = 0, j = poly.length - 1; i < poly.length; j = i++) {
        var xi = poly[i][0], yi = poly[i][1], xj = poly[j][0], yj = poly[j][1];
        if (((yi > y) !== (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) inside = !inside;
      }
      return inside;
    }
    function distPointSeg(px, py, ax, ay, bx, by) {
      var dx = bx - ax, dy = by - ay;
      var l2 = dx * dx + dy * dy;
      if (l2 === 0) return Math.hypot(px - ax, py - ay);
      var t = clamp(((px - ax) * dx + (py - ay) * dy) / l2, 0, 1);
      return Math.hypot(px - (ax + t * dx), py - (ay + t * dy));
    }
    function distToPolyline(px, py, pts, closed) {
      var d = Infinity;
      for (var i = 0; i < pts.length - 1; i++) d = Math.min(d, distPointSeg(px, py, pts[i][0], pts[i][1], pts[i + 1][0], pts[i + 1][1]));
      if (closed && pts.length > 2) d = Math.min(d, distPointSeg(px, py, pts[pts.length - 1][0], pts[pts.length - 1][1], pts[0][0], pts[0][1]));
      return d;
    }
    function roundedRectPx(x1, y1, x2, y2, r, seg) {
      seg = seg || 5; var pts = [];
      function arc(cx, cy, a0) {
        for (var i = 0; i <= seg; i++) {
          var a = a0 + (Math.PI / 2) * (i / seg);
          pts.push([cx + Math.cos(a) * r, cy + Math.sin(a) * r]);
        }
      }
      arc(x2 - r, y1 + r, -Math.PI / 2);
      arc(x2 - r, y2 - r, 0);
      arc(x1 + r, y2 - r, Math.PI / 2);
      arc(x1 + r, y1 + r, Math.PI);
      return pts;
    }
    function hexColor(c) { return new THREE.Color(c); }
    function shadeHex(hex, amt) {
      var c = new THREE.Color(hex);
      c.offsetHSL(0, 0, amt);
      return '#' + c.getHexString();
    }
    var AUDIENCE_PX = [[1696, 412], [1896, 412], [1922, 442], [1932, 490], [1929, 542], [1910, 588], [1854, 612], [1788, 613], [1736, 598], [1702, 568], [1676, 528], [1668, 480], [1678, 438]];
    var FOOD_RECT_PX = [1428, 586, 1624, 728];
    var MEDICAL_PAD_PX = [1826, 622, 1936, 708];
    

    var STAGE = (function () { var p = P(1792, 365); return { x: p[0], z: p[1] }; })();
    var FOOD_CENTER = (function () { var p = P(1526, 657); return { x: p[0], z: p[1] }; })();
    var MEDICAL_CENTER = (function () { var p = P(1872, 656); return { x: p[0], z: p[1] }; })();

    const ROUTE_DEFS=model.paths.map((path,i)=>{
      const label=String.fromCharCode(65+i),end=world(path[path.length-1]),start=world(path[0]);
      return {id:label,title:'入口 '+label,gateName:'入口 '+label,sub:festival?'前往观众区':'场地动线',
        px:path.map(assetPoint),color:['#ff5b39','#3279fa','#00ac9a','#b54dc4','#db8922','#3c617b','#915ac1','#b83a5c'][i],
        view:{target:[(start.x+end.x)/2,0,(start.z+end.z)/2],radius:Math.max(40,Math.hypot(start.x-end.x,start.z-end.z)*1.7+18),theta:.13,phi:.58}};
    });
    var canvas = document.getElementById('scene');
    var renderer = new THREE.WebGLRenderer({ canvas: canvas, antialias: true, alpha: true, powerPreference: 'default' });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.35));
    renderer.setSize(window.innerWidth, window.innerHeight, false);
    renderer.setClearColor(0x000000, 0);
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.02;

    var scene = new THREE.Scene();
    var camera = new THREE.PerspectiveCamera(34, window.innerWidth / window.innerHeight, 0.2, 900);

    var hemi = new THREE.HemisphereLight(0xfff6e4, 0x7b9566, 1.05);
    scene.add(hemi);

    var sun = new THREE.DirectionalLight(0xfff0d2, 2.85);
    sun.position.set(-48, 98, 62);
    sun.castShadow = true;
    sun.shadow.mapSize.set(1024, 1024);
    sun.shadow.camera.left = -95; sun.shadow.camera.right = 95;
    sun.shadow.camera.top = 68; sun.shadow.camera.bottom = -68;
    sun.shadow.camera.near = 10; sun.shadow.camera.far = 260;
    sun.shadow.bias = -0.00035;
    sun.shadow.normalBias = 0.035;
    sun.shadow.radius = 2.2;
    scene.add(sun);
    scene.add(sun.target);

    var DAY_SUN = new THREE.Color(0xfff0d2), NIGHT_SUN = new THREE.Color(0x9db2ff);
    var DAY_SKY = new THREE.Color(0xfff6e4), NIGHT_SKY = new THREE.Color(0x5c72b8);
    var DAY_GROUND = new THREE.Color(0x7b9566), NIGHT_GROUND = new THREE.Color(0x1d2440);

    function resize() {
      var w = window.innerWidth, h = window.innerHeight;
      renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.35));
      renderer.setSize(w, h, false);
      camera.aspect = w / h;
      camera.updateProjectionMatrix();
    }
    window.addEventListener('resize', resize);

    /* =====================================================================
       3. 程序化贴图与通用几何工具
       ===================================================================== */
    function makeGrassTexture(base, specks, seed) {
      var c = document.createElement('canvas'); c.width = 256; c.height = 256;
      var x = c.getContext('2d'); var r = mulberry32(seed || 7);
      x.fillStyle = base; x.fillRect(0, 0, 256, 256);
      for (var i = 0; i < 2400; i++) {
        x.globalAlpha = 0.08 + r() * 0.13;
        x.fillStyle = specks[Math.floor(r() * specks.length)];
        var px = r() * 256, py = r() * 256, rr = 0.5 + r() * 1.7;
        x.beginPath(); x.ellipse(px, py, rr * 1.9, rr, r() * 3.14, 0, TAU); x.fill();
      }
      x.globalAlpha = 1;
      var t = new THREE.CanvasTexture(c);
      t.wrapS = t.wrapT = THREE.RepeatWrapping;
      t.colorSpace = THREE.SRGBColorSpace;
      t.anisotropy = 4;
      return t;
    }
    var grassTex = makeGrassTexture('#93c65c', ['#b9de7c', '#76b24c', '#a3d168', '#6ca746', '#c6e48d'], 11);
    grassTex.repeat.set(1 / 11.5, 1 / 11.5);
    var lawnTex = makeGrassTexture('#afd970', ['#c9e892', '#99c95c', '#bfe283', '#8fc053', '#d4eca2'], 23);
    lawnTex.repeat.set(1 / 9, 1 / 9);
    var baseTex = makeGrassTexture('#e6decf', ['#d8cfbd', '#f0e9db', '#cfc6b4'], 31);
    baseTex.repeat.set(13, 7);

    function roundRectPath(ctx, x, y, w, h, r) {
      r = Math.min(r, w / 2, h / 2);
      ctx.beginPath();
      ctx.moveTo(x + r, y); ctx.lineTo(x + w - r, y); ctx.quadraticCurveTo(x + w, y, x + w, y + r);
      ctx.lineTo(x + w, y + h - r); ctx.quadraticCurveTo(x + w, y + h, x + w - r, y + h);
      ctx.lineTo(x + r, y + h); ctx.quadraticCurveTo(x, y + h, x, y + h - r);
      ctx.lineTo(x, y + r); ctx.quadraticCurveTo(x, y, x + r, y); ctx.closePath();
    }
    function fitFont(ctx, text, weight, family, maxSize, maxWidth, minSize) {
      var size = maxSize;
      while (size > (minSize || 14)) {
        ctx.font = weight + ' ' + size + 'px ' + family;
        if (ctx.measureText(text).width <= maxWidth) break;
        size -= 2;
      }
      return size;
    }
    function makeSignTexture(text, bg, fg, opts) {
      opts = opts || {};
      var w = opts.w || 512, h = opts.h || 112;
      var c = document.createElement('canvas'); c.width = w; c.height = h;
      var x = c.getContext('2d');
      x.fillStyle = bg; x.fillRect(0, 0, w, h);
      if (opts.inner) {
        x.strokeStyle = opts.inner; x.lineWidth = Math.max(3, h * 0.035);
        roundRectPath(x, 6, 6, w - 12, h - 12, h * 0.2); x.stroke();
      }
      x.fillStyle = fg; x.textAlign = 'center'; x.textBaseline = 'middle';
      var size = fitFont(x, text, '900', '"Arial Black", Arial, "Microsoft YaHei", sans-serif', opts.size || h * 0.46, w - 44, 16);
      x.font = '900 ' + size + 'px "Arial Black", Arial, "Microsoft YaHei", "PingFang SC", sans-serif';
      x.fillText(text, w / 2, h / 2 + 2);
      var t = new THREE.CanvasTexture(c);
      t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
      return t;
    }
    function makeTextPlane(texture, w, h, opts) {
      opts = opts || {};
      var m = new THREE.MeshBasicMaterial({ map: texture, transparent: !!opts.transparent, toneMapped: false, side: opts.doubleSide ? THREE.DoubleSide : THREE.FrontSide, depthWrite: opts.depthWrite !== false });
      var mesh = new THREE.Mesh(new THREE.PlaneGeometry(w, h), m);
      return mesh;
    }

    function groundLabelTexture(text, opts) {
      opts = opts || {};
      var fs = 132, pad = 40;
      var c = document.createElement('canvas');
      var x = c.getContext('2d');
      x.font = '900 ' + fs + 'px "Arial Black", Arial, Impact, sans-serif';
      if ('letterSpacing' in x) x.letterSpacing = (opts.tracking || 8) + 'px';
      var tw = x.measureText(text).width;
      c.width = Math.ceil(tw + pad * 2); c.height = 180;
      x = c.getContext('2d');
      x.font = '900 ' + fs + 'px "Arial Black", Arial, Impact, sans-serif';
      x.textAlign = 'center'; x.textBaseline = 'middle';
      if ('letterSpacing' in x) x.letterSpacing = (opts.tracking || 8) + 'px';
      x.lineJoin = 'round';
      x.strokeStyle = opts.halo || 'rgba(20,52,34,.22)'; x.lineWidth = 12;
      x.strokeText(text, c.width / 2, c.height / 2 + 6);
      x.fillStyle = opts.color || 'rgba(255,250,235,.9)';
      x.fillText(text, c.width / 2, c.height / 2 + 6);
      var t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
      var mat = new THREE.MeshBasicMaterial({ map: t, transparent: true, depthWrite: false, toneMapped: false, opacity: opts.opacity == null ? 0.92 : opts.opacity });
      var geo = new THREE.PlaneGeometry(1, 1);
      geo.rotateX(-Math.PI / 2);
      var mesh = new THREE.Mesh(geo, mat);
      var big = opts.size || text.length * 1.65;
      var aspect = c.width / c.height;
      mesh.scale.set(big, 1, big / aspect);
      mesh.renderOrder = 3;
      return mesh;
    }
    function addGroundLabel(text, px, py, size, rotation, opts) {
      var m = groundLabelTexture(text, opts || {});
      var p = P(px, py);
      m.position.set(p[0], opts && opts.y != null ? opts.y : 0.145, p[1]);
      if (rotation) m.rotation.y = rotation;
      scene.add(m);
      return m;
    }

    /* 平面多边形 -> 水平朝上 mesh */
    function worldPolyFromPx(pxPts) { return pxPts.map(function (p) { return P(p[0], p[1]); }); }
    function flatPolyGeometry(worldPts) {
      var shape = new THREE.Shape(worldPts.map(function (p) { return new THREE.Vector2(p[0], -p[1]); }));
      var geo = new THREE.ShapeGeometry(shape, 16);
      geo.rotateX(-Math.PI / 2);
      return geo;
    }
    function addFlatPoly(pxPts, material, y, receiveShadow) {
      var geo = flatPolyGeometry(worldPolyFromPx(pxPts));
      var mesh = new THREE.Mesh(geo, material);
      mesh.position.y = y;
      mesh.receiveShadow = receiveShadow !== false;
      scene.add(mesh);
      return mesh;
    }
    function addFlatWorldPoly(worldPts, material, y, receiveShadow) {
      var mesh = new THREE.Mesh(flatPolyGeometry(worldPts), material);
      mesh.position.y = y;
      mesh.receiveShadow = receiveShadow !== false;
      scene.add(mesh);
      return mesh;
    }
    function pathMaterial(color, opts) {
      opts = opts || {};
      return new THREE.MeshStandardMaterial({ color: color, roughness: 1, metalness: 0, side: THREE.DoubleSide, transparent: !!opts.transparent, opacity: opts.opacity == null ? 1 : opts.opacity, depthWrite: opts.depthWrite !== false, toneMapped: opts.toneMapped !== false });
    }
    function curveFromPx(pxPts, tension) {
      var pts = pxPts.map(function (p) { var q = P(p[0], p[1]); return new THREE.Vector3(q[0], 0, q[1]); });
      return new THREE.CatmullRomCurve3(pts, false, 'catmullrom', tension == null ? 0.5 : tension);
    }
    function curveFromWorld(worldPts, tension) {
      var pts = worldPts.map(function (p) { return new THREE.Vector3(p[0], 0, p[1]); });
      return new THREE.CatmullRomCurve3(pts, false, 'catmullrom', tension == null ? 0.5 : tension);
    }
    function ribbonFromCurve(curve, width, material, y, segs) {
      var n = segs || Math.max(10, Math.min(160, Math.round(curve.getLength() * 1.15)));
      var pts = curve.getSpacedPoints(n);
      var pos = [], nor = [], idx = [];
      for (var i = 0; i <= n; i++) {
        var u = Math.min(i / n, 0.999999);
        var p = pts[i];
        var tan = curve.getTangentAt(u); tan.y = 0; tan.normalize();
        var nx = -tan.z, nz = tan.x;
        pos.push(p.x + nx * width / 2, 0, p.z + nz * width / 2, p.x - nx * width / 2, 0, p.z - nz * width / 2);
        nor.push(0, 1, 0, 0, 1, 0);
      }
      for (var k = 0; k < n; k++) { var a = 2 * k, b = a + 1, c = a + 2, d = a + 3; idx.push(a, b, c, b, d, c); }
      var g = new THREE.BufferGeometry();
      g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
      g.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3));
      g.setIndex(idx);
      g.computeBoundingSphere();
      var m = new THREE.Mesh(g, material);
      m.position.y = y;
      m.receiveShadow = true;
      scene.add(m);
      return m;
    }
    function addPathPx(pts, width, mat, y, tension, segs) {
      var c = curveFromPx(pts, tension);
      return ribbonFromCurve(c, width, mat, y, segs);
    }

    function cylinderBetween(a, b, radius, mat, radialSegs) {
      var dir = new THREE.Vector3().subVectors(b, a);
      var len = dir.length();
      var geo = new THREE.CylinderGeometry(radius, radius, len, radialSegs || 8, 1);
      var mesh = new THREE.Mesh(geo, mat);
      mesh.position.copy(a).addScaledVector(dir, 0.5);
      mesh.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir.normalize());
      mesh.castShadow = true;
      return mesh;
    }
    function boxMesh(w, h, d, mat, x, y, z) {
      var m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
      m.position.set(x || 0, y || 0, z || 0);
      m.castShadow = true; m.receiveShadow = true;
      return m;
    }

    /* =====================================================================
       4. 材质库
       ===================================================================== */
    var MAT = {
      baseDark: new THREE.MeshStandardMaterial({ color: 0x183a31, roughness: 0.72, metalness: 0.05 }),
      baseRim: new THREE.MeshStandardMaterial({ color: 0xf2eadb, roughness: 0.85, metalness: 0 }),
      baseGold: new THREE.MeshStandardMaterial({ color: 0xcfa85a, roughness: 0.42, metalness: 0.55 }),
      ground: new THREE.MeshStandardMaterial({ color: 0xffffff, map: baseTex, roughness: 1 }),
      park: new THREE.MeshStandardMaterial({ color: 0xffffff, map: grassTex, roughness: 1 }),
      lawn: new THREE.MeshStandardMaterial({ color: 0xffffff, map: lawnTex, roughness: 1 }),
      path: pathMaterial('#f7efdd'),
      pathWarm: pathMaterial('#f1e4c8'),
      road: pathMaterial('#c9c2b6'),
      roadLight: pathMaterial('#d8d1c4'),
      water: new THREE.MeshStandardMaterial({ color: 0x59b8e8, roughness: 0.22, metalness: 0.08, emissive: 0x164a73, emissiveIntensity: 0.14 }),
      waterEdge: new THREE.MeshStandardMaterial({ color: 0xf0ead7, roughness: 1 }),
      sand: new THREE.MeshStandardMaterial({ color: 0xf3e7cd, roughness: 1 }),
      dark: new THREE.MeshStandardMaterial({ color: 0x131923, roughness: 0.58, metalness: 0.25 }),
      black: new THREE.MeshStandardMaterial({ color: 0x0e131b, roughness: 0.62, metalness: 0.2 }),
      metal: new THREE.MeshStandardMaterial({ color: 0xb7c1cb, roughness: 0.3, metalness: 0.82 }),
      wood: new THREE.MeshStandardMaterial({ color: 0xc99a63, roughness: 0.82, metalness: 0.02 }),
      woodDark: new THREE.MeshStandardMaterial({ color: 0x8c5d38, roughness: 0.84, metalness: 0.02 }),
      cream: new THREE.MeshStandardMaterial({ color: 0xfff4dd, roughness: 0.86, metalness: 0.02 }),
      white: new THREE.MeshStandardMaterial({ color: 0xfdfcf7, roughness: 0.84, metalness: 0.02 }),
      tentWhite: new THREE.MeshStandardMaterial({ color: 0xf6f7f4, roughness: 0.72, metalness: 0.02 }),
      stone: new THREE.MeshStandardMaterial({ color: 0xe6dcc8, roughness: 0.94, metalness: 0.02 }),
      red: new THREE.MeshStandardMaterial({ color: 0xe5484d, roughness: 0.52, metalness: 0.05, emissive: 0x7a1114, emissiveIntensity: 0.25 }),
      trunk: new THREE.MeshStandardMaterial({ color: 0x7c5a3c, roughness: 1 })
    };

    // Image texture stays registered to [0,1]². Keep its aspect ratio, without guessed elevation.
    const boardDepth=H*model.bottom,boardZ=(boardDepth-H)/2;
    // Under an outdoor audience, mute printed labels with a feathered lawn.
    // The reference and editing views always show the complete source.
    let surface=image;
    if(model.park&&festival){
      const pad=document.createElement('canvas');pad.width=image.width;pad.height=image.height;
      const c=pad.getContext('2d');c.drawImage(image,0,0);
      c.save();c.scale(image.width/W,image.height/H);
      const a=model.stage[0]*W,b=model.stage[1]*H+5*sceneScale;
      const shade=c.createRadialGradient(a,b,6*sceneScale,a,b,14*sceneScale);
      shade.addColorStop(0,'rgba(159,190,94,.98)');shade.addColorStop(1,'rgba(167,190,91,0)');
      c.fillStyle=shade;c.fillRect(0,0,W,H);c.restore();surface=pad;
    }
    const mapTex=new THREE.Texture(surface);
    mapTex.repeat.y=model.bottom;mapTex.offset.y=1-model.bottom;mapTex.colorSpace=THREE.SRGBColorSpace;
    mapTex.anisotropy=Math.min(4,renderer.capabilities.getMaxAnisotropy());mapTex.needsUpdate=true;
    const boardMat=new THREE.MeshStandardMaterial({map:mapTex,roughness:1});
    const ground=new THREE.Mesh(new THREE.PlaneGeometry(W,boardDepth),boardMat);
    ground.position.z=boardZ;ground.rotation.x=-Math.PI/2;ground.receiveShadow=true;scene.add(ground);
    scene.add(boxMesh(W+2.7,3,boardDepth+2.7,MAT.baseDark,0,-1.72,boardZ));
    scene.add(boxMesh(W+1.2,.4,boardDepth+1.2,MAT.baseRim,0,-.21,boardZ));
    scene.add(boxMesh(W+2.75,.08,boardDepth+2.75,MAT.baseGold,0,-.65,boardZ));
    const treeList=model.trees.map(q=>{
      const a=assetPoint(q);return {px:a[0],py:a[1],s:(.38+.45*rnd())*Math.min(1,model.scale+.38),lean:rnd()*.13,rot:rnd()*6,kind:rnd()<.2?'cone':'round',
         color:['#2e7451','#70ac5c','#477b44','#96bb57','#407b53'][Math.floor(rnd()*5)]}
    });
    // Reparent a prefab's children without cloning geometry or materials.
    function relocate(first,anchor,position){
      const bundle=new THREE.Group(),target=world(position);
      for(const child of scene.children.slice(first)) bundle.add(child);
      bundle.position.set(target.x-anchor.x*sceneScale,0,target.z-anchor.z*sceneScale);
      bundle.scale.setScalar(sceneScale);scene.add(bundle);return target;
    }
      var roundTrees = treeList.filter(function (t) { return t.kind !== 'cone'; });
      var coneTrees = treeList.filter(function (t) { return t.kind === 'cone'; });
      var trunkGeo = new THREE.CylinderGeometry(0.11, 0.17, 1, 5); trunkGeo.translate(0, 0.5, 0);
      var trunkMesh = new THREE.InstancedMesh(trunkGeo, MAT.trunk, treeList.length);
      trunkMesh.castShadow = true; trunkMesh.receiveShadow = true; trunkMesh.frustumCulled = false;
      var roundGeo = new THREE.IcosahedronGeometry(1, 0);
      var roundMat = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.94, metalness: 0, flatShading: true });
      var roundMesh = new THREE.InstancedMesh(roundGeo, roundMat, roundTrees.length);
      roundMesh.castShadow = true; roundMesh.receiveShadow = true; roundMesh.frustumCulled = false;
      var coneGeo = new THREE.ConeGeometry(1, 1.8, 7);
      var coneMat = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.94, metalness: 0, flatShading: true });
      var coneMesh = new THREE.InstancedMesh(coneGeo, coneMat, coneTrees.length);
      coneMesh.castShadow = true; coneMesh.receiveShadow = true; coneMesh.frustumCulled = false;
      var dummy = new THREE.Object3D(); var col = new THREE.Color();
      treeList.forEach(function (t, i) {
        var p = P(t.px, t.py);
        dummy.position.set(p[0], 0.03, p[1]); dummy.rotation.set(t.lean, t.rot, t.lean * 0.6); dummy.scale.set(t.s, 0.9 * t.s, t.s); dummy.updateMatrix();
        trunkMesh.setMatrixAt(i, dummy.matrix);
        t.wx = p[0]; t.wz = p[1];
      });
      roundTrees.forEach(function (t, i) {
        dummy.position.set(t.wx, 1.34 * t.s, t.wz); dummy.rotation.set(t.lean, t.rot, t.lean * 0.6); dummy.scale.set(0.86 * t.s, 0.98 * t.s, 0.86 * t.s); dummy.updateMatrix();
        roundMesh.setMatrixAt(i, dummy.matrix); roundMesh.setColorAt(i, col.set(t.color));
      });
      coneTrees.forEach(function (t, i) {
        dummy.position.set(t.wx, 1.38 * t.s, t.wz); dummy.rotation.set(t.lean, t.rot, t.lean * 0.6); dummy.scale.set(0.62 * t.s, 0.80 * t.s, 0.62 * t.s); dummy.updateMatrix();
        coneMesh.setMatrixAt(i, dummy.matrix); coneMesh.setColorAt(i, col.set(t.color));
      });
      trunkMesh.instanceMatrix.needsUpdate = true; roundMesh.instanceMatrix.needsUpdate = true; coneMesh.instanceMatrix.needsUpdate = true;
      if (roundMesh.instanceColor) roundMesh.instanceColor.needsUpdate = true;
      if (coneMesh.instanceColor) coneMesh.instanceColor.needsUpdate = true;
      scene.add(trunkMesh); scene.add(roundMesh); scene.add(coneMesh);

    const showStart=scene.children.length;
    var beams=[],stagePointLights=[],crowd=[];
    function drawLED(t) {
      var x = ledCtx, w = 1024, h = 416;
      var g = x.createLinearGradient(0, 0, w, h);
      var hueA = 314 + Math.sin(t * 0.45) * 20;
      g.addColorStop(0, '#190a4c');
      g.addColorStop(0.30, 'hsl(' + hueA + ', 88%, 55%)');
      g.addColorStop(0.62, 'hsl(' + (18 + Math.sin(t * 0.35) * 14) + ', 96%, 57%)');
      g.addColorStop(1, '#ffe287');
      x.fillStyle = g; x.fillRect(0, 0, w, h);
      // 复古太阳圆环
      x.save();
      x.strokeStyle = 'rgba(255,255,255,.32)'; x.lineWidth = 5;
      for (var i = 0; i < 4; i++) { x.beginPath(); x.arc(818, 150, 46 + i * 36 + Math.sin(t * 1.5 + i) * 6, 0, TAU); x.stroke(); }
      x.fillStyle = 'rgba(255,246,210,.9)'; x.beginPath(); x.arc(818, 150, 56, 0, TAU); x.fill();
      x.fillStyle = 'rgba(255,132,80,.55)';
      for (var s = 0; s < 4; s++) x.fillRect(760, 150 + s * 12, 116, 5 + s);
      x.restore();
      // 底部暗区 + 均衡器
      x.fillStyle = 'rgba(22,8,54,.30)'; x.fillRect(0, 288, w, h - 288);
      var bars = 28;
      for (var b = 0; b < bars; b++) {
        var bh = 16 + Math.abs(Math.sin(t * 3.0 + b * 0.72)) * 46 + Math.abs(Math.sin(t * 5.1 + b * 1.7)) * 18;
        x.fillStyle = 'rgba(255,255,255,' + (0.28 + 0.45 * Math.abs(Math.sin(t * 2.1 + b * 1.1))) + ')';
        x.fillRect(38 + b * (w - 76) / bars, h - 22 - bh, (w - 76) / bars * 0.60, bh);
      }
      // 文案
      x.textAlign = 'left'; x.textBaseline = 'alphabetic';
      x.fillStyle = 'rgba(255,255,255,.86)'; x.font = '700 29px Arial, sans-serif';
      x.fillText('NOW PLAYING  ·  MAIN STAGE', 46, 68);
      x.lineJoin = 'round'; x.lineWidth = 10; x.strokeStyle = 'rgba(30,10,62,.42)'; x.fillStyle = '#fff8e6';
      x.font = '900 114px "Arial Black", Arial, Impact, sans-serif';
      x.strokeText('NEON TIDE', 38, 196); x.fillText('NEON TIDE', 38, 196);
      x.font = '700 31px Arial, sans-serif'; x.fillStyle = 'rgba(255,255,255,.92)';
      x.fillText('21:00  ·  LIVE IN OPEN AIR', 46, 246);
      ledTexture.needsUpdate = true;
    }
    function updateCrowd(t) {
      if (!crowdBodyMesh) return;
      var dummy = updateCrowd._d || (updateCrowd._d = new THREE.Object3D());
      var n = crowd.length;
      for (var i = 0; i < n; i++) {
        var c = crowd[i];
        var bob = Math.sin(t * c.speed + c.phase) * c.amp;
        var sway = Math.sin(t * c.speed * 0.62 + c.phase * 1.7) * 0.045;
        dummy.position.set(c.x + sway, cobbleY(bob), c.z); dummy.rotation.set(c.lean, c.rot + sway * 1.8, sway * 0.8); dummy.scale.set(c.s, c.s, c.s); dummy.updateMatrix();
        crowdBodyMesh.setMatrixAt(i, dummy.matrix);
        dummy.position.set(c.x + sway, (0.47 + bob / c.s) * c.s, c.z + sway * 0.4); dummy.rotation.set(0, c.rot + sway * 1.8, 0); dummy.scale.set(c.s, c.s, c.s); dummy.updateMatrix();
        crowdHeadMesh.setMatrixAt(i, dummy.matrix);
      }
      crowdBodyMesh.instanceMatrix.needsUpdate = true;
      crowdHeadMesh.instanceMatrix.needsUpdate = true;
    }
    function cobbleY(v) { return Math.max(0, v); }

    if(festival){
    var stageGroup = new THREE.Group();
    stageGroup.position.set(STAGE.x, 0.03, STAGE.z);
    scene.add(stageGroup);
    var ledTexture, ledCtx, ledCanvas, drawLedLast = -1;
    
    
    (function buildStage() {
      var G = stageGroup;
      // 台面与底座
      var deckMat = new THREE.MeshStandardMaterial({ color: 0x1b2330, roughness: 0.55, metalness: 0.25 });
      G.add(boxMesh(12.4, 1.05, 4.75, deckMat, 0, 0.525, 0));
      G.add(boxMesh(12.0, 0.88, 4.5, new THREE.MeshStandardMaterial({ color: 0x242e3c, roughness: 0.6 }), 0, 1.06, 0));
      // 舞台前裙边渐变标识
      (function () {
        var c = document.createElement('canvas'); c.width = 1024; c.height = 96; var x = c.getContext('2d');
        var g = x.createLinearGradient(0, 0, 1024, 0);
        g.addColorStop(0, '#ff5f6d'); g.addColorStop(0.45, '#ff8b4c'); g.addColorStop(0.72, '#8a5cff'); g.addColorStop(1, '#4c8cff');
        x.fillStyle = g; x.fillRect(0, 0, 1024, 96);
        x.globalAlpha = 0.16; x.fillStyle = '#ffffff';
        for (var i = 0; i < 16; i++) { x.beginPath(); x.moveTo(i * 74 - 20, 96); x.lineTo(i * 74 + 14, 0); x.lineTo(i * 74 + 34, 0); x.lineTo(i * 74, 96); x.fill(); }
        x.globalAlpha = 1; x.fillStyle = '#fff8e8'; x.textAlign = 'center'; x.textBaseline = 'middle';
        x.font = '900 40px "Arial Black", Arial, sans-serif'; x.fillText('OPEN AIR LIVE  ✦  MUSIC FESTIVAL', 512, 50);
        var t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
        var m = makeTextPlane(t, 12.1, 0.86, { depthWrite: false });
        m.position.set(0, 0.54, 2.385); G.add(m);
      })();

      // 舞台背墙与大屏边框
      G.add(boxMesh(11.7, 5.15, 0.42, MAT.black, 0, 4.15, -1.92));
      // LED 屏幕
      ledCanvas = document.createElement('canvas'); ledCanvas.width = 1024; ledCanvas.height = 416;
      ledCtx = ledCanvas.getContext('2d');
      ledTexture = new THREE.CanvasTexture(ledCanvas); ledTexture.colorSpace = THREE.SRGBColorSpace; ledTexture.anisotropy = 8;
      var ledMat = new THREE.MeshBasicMaterial({ map: ledTexture, toneMapped: false });
      var led = new THREE.Mesh(new THREE.PlaneGeometry(10.8, 4.38), ledMat);
      led.position.set(0, 4.18, -1.695); G.add(led);
      // 屏幕外发光边
      var glowEdge = new THREE.Mesh(new THREE.PlaneGeometry(11.15, 4.72), new THREE.MeshBasicMaterial({ color: 0xff8b5a, transparent: true, opacity: 0.26, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false }));
      glowEdge.position.set(0, 4.18, -1.705); G.add(glowEdge);

      // 屋顶（进深缩短，俯视时也能看到 LED 大屏）
      G.add(boxMesh(13.6, 0.36, 4.35, MAT.black, 0, 8.62, -0.55));
      G.add(boxMesh(13.6, 0.72, 0.20, MAT.dark, 0, 8.27, 1.66));
      // 屋顶细节：中央深蓝顶板 + 银色桁架压条
      G.add(boxMesh(12.3, 0.06, 3.45, new THREE.MeshStandardMaterial({ color: 0x202b3d, roughness: 0.62, metalness: 0.25 }), 0, 8.83, -0.55));
      [-2.25, 1.30].forEach(function (z) {
        G.add(cylinderBetween(new THREE.Vector3(-6.15, 8.92, z), new THREE.Vector3(6.15, 8.92, z), 0.055, MAT.metal, 6));
      });
      [-4.8, -2.4, 0, 2.4, 4.8].forEach(function (x) {
        G.add(cylinderBetween(new THREE.Vector3(x, 8.94, -2.3), new THREE.Vector3(x, 8.94, 1.35), 0.04, MAT.metal, 6));
      });
      // 屋顶两侧小旗
      [-1, 1].forEach(function (s) {
        G.add(cylinderBetween(new THREE.Vector3(s * 6.05, 8.8, -2.35), new THREE.Vector3(s * 6.05, 10.45, -2.35), 0.035, MAT.metal, 6));
        var flagTex = (function () {
          var fc = document.createElement('canvas'); fc.width = 128; fc.height = 80; var fx = fc.getContext('2d');
          fx.fillStyle = s < 0 ? '#ff6b4a' : '#16b5a3'; fx.fillRect(0, 0, 128, 80); fx.fillStyle = '#fff8e8'; fx.font = '900 54px "Arial Black", Arial, sans-serif'; fx.textAlign = 'center'; fx.textBaseline = 'middle'; fx.fillText('CT', 64, 43);
          var ft = new THREE.CanvasTexture(fc); ft.colorSpace = THREE.SRGBColorSpace; return ft;
        })();
        var flag = new THREE.Mesh(new THREE.PlaneGeometry(0.82, 0.5), new THREE.MeshBasicMaterial({ map: flagTex, side: THREE.DoubleSide, toneMapped: false }));
        flag.position.set(s * 6.05 + 0.43, 10.18, -2.35); G.add(flag);
      });
      // 屋顶前沿渐变色条
      (function () {
        var c = document.createElement('canvas'); c.width = 1024; c.height = 56; var x = c.getContext('2d');
        var g = x.createLinearGradient(0, 0, 1024, 0); g.addColorStop(0, '#ff6b4a'); g.addColorStop(0.5, '#ffd56e'); g.addColorStop(1, '#16b5a3');
        x.fillStyle = g; x.fillRect(0, 0, 1024, 56);
        var t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace;
        var m = makeTextPlane(t, 13.2, 0.11, { depthWrite: false });
        m.position.set(0, 7.90, 1.768); G.add(m);
      })();
      // 屋顶大招牌
      var headTex = (function () {
        var c = document.createElement('canvas'); c.width = 1024; c.height = 88; var x = c.getContext('2d');
        x.fillStyle = '#0e131b'; x.fillRect(0, 0, 1024, 88);
        x.fillStyle = '#ffb24d'; x.beginPath(); x.arc(72, 44, 24, 0, TAU); x.fill();
        x.fillStyle = '#0e131b'; x.beginPath(); x.arc(72, 44, 14, 0, TAU); x.fill();
        x.fillStyle = '#ffb24d'; x.beginPath(); x.arc(72, 44, 6, 0, TAU); x.fill();
        x.fillStyle = '#fff6e4'; x.font = '900 52px "Arial Black", Arial, sans-serif'; x.textAlign = 'left'; x.textBaseline = 'middle';
        x.fillText('OPEN AIR', 120, 47);
        x.fillStyle = '#ffb24d'; x.fillText('LIVE', 492, 47);
        x.fillStyle = 'rgba(255,246,228,.72)'; x.font = '700 24px Arial, sans-serif'; x.fillText('MAIN STAGE  ·  LIVE', 706, 49);
        var t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t;
      })();
      var headSign = makeTextPlane(headTex, 10.6, 0.91, { depthWrite: false });
      headSign.position.set(0, 8.27, 1.772); G.add(headSign);

      // 桁架立柱与横梁
      var trussMat = MAT.metal;
      [[-6.2, 1.52], [6.2, 1.52], [-6.2, -2.68], [6.2, -2.68]].forEach(function (c) {
        var post = cylinderBetween(new THREE.Vector3(c[0], 1.04, c[1]), new THREE.Vector3(c[0], 8.48, c[1]), 0.11, trussMat, 8);
        G.add(post);
        var baseFoot = boxMesh(0.55, 0.18, 0.55, MAT.dark, c[0], 1.12, c[1]); G.add(baseFoot);
      });
      [[-6.2, 1.52, 6.2, 1.52], [-6.2, -2.68, 6.2, -2.68], [-6.2, 1.52, -6.2, -2.68], [6.2, 1.52, 6.2, -2.68]].forEach(function (b) {
        G.add(cylinderBetween(new THREE.Vector3(b[0], 8.28, b[1]), new THREE.Vector3(b[2], 8.28, b[3]), 0.10, trussMat, 8));
      });
      // 顶部交叉桁架斜撑
      [-4.6, 0, 4.6].forEach(function (x) {
        G.add(cylinderBetween(new THREE.Vector3(x, 8.30, 1.52), new THREE.Vector3(x, 8.30, -2.68), 0.055, trussMat, 6));
      });
      for (var s = -1; s <= 1; s += 2) {
        G.add(cylinderBetween(new THREE.Vector3(s * 6.2, 4.8, 1.52), new THREE.Vector3(s * 6.2, 8.28, -0.2), 0.055, trussMat, 6));
      }

      // 两侧 LED 侧屏
      [-1, 1].forEach(function (s) {
        var screenMat = new THREE.MeshBasicMaterial({ map: ledTexture, toneMapped: false });
        var screen = new THREE.Mesh(new THREE.PlaneGeometry(2.15, 2.85), screenMat);
        screen.position.set(s * 7.55, 5.55, 0.62); screen.rotation.y = s * 0.52; G.add(screen);
        var frame = boxMesh(2.34, 3.05, 0.16, MAT.black, s * 7.58, 5.55, 0.55); frame.rotation.y = s * 0.52; G.add(frame);
        var tower = cylinderBetween(new THREE.Vector3(s * 7.75, 1.04, 0.9), new THREE.Vector3(s * 7.75, 7.0, 0.9), 0.085, trussMat, 8); G.add(tower);
        var tower2 = cylinderBetween(new THREE.Vector3(s * 7.75, 1.04, 0.15), new THREE.Vector3(s * 7.75, 7.0, 0.15), 0.085, trussMat, 8); G.add(tower2);
        G.add(cylinderBetween(new THREE.Vector3(s * 7.75, 4.1, 0.9), new THREE.Vector3(s * 7.75, 4.1, 0.15), 0.05, trussMat, 6));
        G.add(cylinderBetween(new THREE.Vector3(s * 7.75, 7.0, 0.9), new THREE.Vector3(s * 7.1, 8.3, 0.8), 0.05, trussMat, 6));
        G.add(boxMesh(0.3, 0.14, 1.1, MAT.dark, s * 7.75, 1.1, 0.52));
      });

      // 两侧线阵音箱
      [-1, 1].forEach(function (s) {
        for (var k = 0; k < 5; k++) {
          var sp = boxMesh(0.95, 0.42, 0.62, MAT.black, s * 5.55, 7.5 - k * 0.39, 1.82);
          sp.rotation.x = 0.14 + k * 0.035; G.add(sp);
          var front = boxMesh(0.82, 0.30, 0.05, new THREE.MeshStandardMaterial({ color: 0x20242c, roughness: 0.8 }), s * 5.55, 7.5 - k * 0.39, 2.145);
          front.rotation.x = 0.14 + k * 0.035; G.add(front);
        }
        G.add(cylinderBetween(new THREE.Vector3(s * 5.55, 7.7, 1.85), new THREE.Vector3(s * 5.55, 8.3, 1.85), 0.03, MAT.metal, 6));
      });

      // 屋顶射灯与光束
      var lightCols = [0xff4fa3, 0x39d7ff, 0xffc44d, 0x8f6cff, 0x39e0a0, 0xff7b54, 0x4c8cff];
      [-4.5, -3.0, -1.5, 0, 1.5, 3.0, 4.5].forEach(function (x, i) {
        var c = lightCols[i];
        var fixture = boxMesh(0.42, 0.34, 0.42, MAT.black, x, 8.12, 1.32); G.add(fixture);
        var lens = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 6), new THREE.MeshBasicMaterial({ color: c, toneMapped: false }));
        lens.position.set(x, 7.93, 1.43); G.add(lens);
        // 光束：顶点在灯头，向观众方向散开并渐隐
        var H = 25;
        var coneGeo = new THREE.ConeGeometry(2.25, H, 22, 1, true);
        coneGeo.translate(0, -H / 2, 0);
        var beamMat = new THREE.ShaderMaterial({
          uniforms: { uColor: { value: new THREE.Color(c) }, uOpacity: { value: 0.0 } },
          vertexShader: 'varying float vT; void main(){ vT = clamp(-position.y / ' + H.toFixed(1) + ', 0.0, 1.0); gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }',
          fragmentShader: 'uniform vec3 uColor; uniform float uOpacity; varying float vT; void main(){ float a = (1.0 - vT); a = a * a * uOpacity; gl_FragColor = vec4(uColor, a); }',
          transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide
        });
        var beam = new THREE.Mesh(coneGeo, beamMat);
        var pivot = new THREE.Group(); pivot.position.set(x, 7.9, 1.42);
        pivot.add(beam);
        beam.rotation.x = -(1.78 + (i % 2) * 0.10);
        pivot.userData = { phase: i * 0.9, baseX: -(1.78 + (i % 2) * 0.10), speed: 0.55 + (i % 3) * 0.12 };
        G.add(pivot);
        beams.push({ pivot: pivot, mat: beamMat, beam: beam });
      });

      // 台口返听音箱 / 设备
      [-3.8, -1.6, 1.6, 3.8].forEach(function (x) {
        var mon = boxMesh(0.7, 0.34, 0.45, MAT.black, x, 1.36, 1.9); mon.rotation.x = -0.35; G.add(mon);
      });
      // 舞台中央 DJ 台
      var booth = boxMesh(2.6, 0.82, 1.15, MAT.black, 0, 1.75, 0.55); G.add(booth);
      var boothGlow = boxMesh(2.2, 0.08, 0.04, new THREE.MeshBasicMaterial({ color: 0x37e0ff, toneMapped: false }), 0, 1.98, 1.14); G.add(boothGlow);
      [-0.62, 0.0, 0.62].forEach(function (x) { G.add(boxMesh(0.34, 0.05, 0.28, new THREE.MeshStandardMaterial({ color: 0x2e3542, roughness: 0.5 }), x, 2.18, 0.52)); });

      // 台上乐手剪影（低多边形）
      function performer(x, z, shirt, scale, facing) {
        var g = new THREE.Group(); g.position.set(x, 1.5, z); g.scale.setScalar(scale || 1); g.rotation.y = facing || 0;
        var legs = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.16, 0.52, 6), new THREE.MeshStandardMaterial({ color: 0x1b2029, roughness: 0.8 })); legs.position.y = 0.26; legs.castShadow = true; g.add(legs);
        var torso = new THREE.Mesh(new THREE.CylinderGeometry(0.17, 0.21, 0.52, 6), new THREE.MeshStandardMaterial({ color: shirt, roughness: 0.8 })); torso.position.y = 0.76; torso.castShadow = true; g.add(torso);
        var head = new THREE.Mesh(new THREE.SphereGeometry(0.14, 8, 6), new THREE.MeshStandardMaterial({ color: 0xf1c29b, roughness: 0.85 })); head.position.y = 1.14; head.castShadow = true; g.add(head);
        g.add(boxMesh(0.42, 0.07, 0.16, new THREE.MeshStandardMaterial({ color: 0x1b2029, roughness: 0.8 }), 0, 0.52, 0.02));
        G.add(g); return g;
      }
      performer(-3.1, 0.9, '#ff6b4a', 0.95, 0.2);
      performer(3.0, 0.8, '#16b5a3', 0.95, -0.25);
      performer(0, 1.42, '#ffd166', 0.9, 0);
      // 鼓台与鼓
      G.add(boxMesh(1.8, 0.36, 1.4, MAT.dark, 1.65, 1.5, -1.0));
      var drum = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.42, 0.34, 12), new THREE.MeshStandardMaterial({ color: 0xf1e5cf, roughness: 0.55 })); drum.rotation.x = Math.PI / 2; drum.position.set(1.65, 2.15, -0.72); drum.castShadow = true; G.add(drum);
      performer(1.65, -1.15, '#8a6cff', 0.9, 0.1);

      // 台口隔离栏
      G.add(cylinderBetween(new THREE.Vector3(-6.0, 0.56, 2.95), new THREE.Vector3(6.0, 0.56, 2.95), 0.055, MAT.metal, 6));
      for (var bx = -6; bx <= 6; bx += 1.5) {
        G.add(cylinderBetween(new THREE.Vector3(bx, 0.06, 2.95), new THREE.Vector3(bx, 0.56, 2.95), 0.045, MAT.metal, 6));
      }
      // 舞台前沿踏步
      [-4.2, 4.2].forEach(function (x) {
        G.add(boxMesh(1.2, 0.34, 1.0, MAT.dark, x, 0.17, 2.78));
      });

      // 夜间舞台染色灯
      var p1 = new THREE.PointLight(0xff4fa3, 0, 52, 2.0); p1.position.set(STAGE.x - 3.5, 6.5, STAGE.z + 7); scene.add(p1);
      var p2 = new THREE.PointLight(0x35c8ff, 0, 52, 2.0); p2.position.set(STAGE.x + 4.2, 6.5, STAGE.z + 7); scene.add(p2);
      var p3 = new THREE.PointLight(0xffb347, 0, 42, 2.0); p3.position.set(STAGE.x, 7.5, STAGE.z + 3.5); scene.add(p3);
      stagePointLights.push(p1, p2, p3);
    })();
    drawLED(0);

    /* =====================================================================
       9. 观众区（草坪、1,200+ 小人、FOH）
       ===================================================================== */
    
    var crowdBodyMesh, crowdHeadMesh, phoneMesh, phoneMat;
    var FOH_PX = [1792, 506];
    (function buildAudience() {
      // 观众区地面：半透明暖色 + 白色虚线边
      var audMat = new THREE.MeshBasicMaterial({ color: 0xffd9a8, transparent: true, opacity: 0.26, depthWrite: false, toneMapped: false });
      var aud = addFlatPoly(AUDIENCE_PX, audMat, 0.072, false);
      aud.renderOrder = 1;
      // 边界虚线
      var boundary = new THREE.Line(
        new THREE.BufferGeometry().setFromPoints(AUDIENCE_PX.map(function (p) { var q = P(p[0], p[1]); return new THREE.Vector3(q[0], 0.085, q[1]); }).concat([(function () { var q = P(AUDIENCE_PX[0][0], AUDIENCE_PX[0][1]); return new THREE.Vector3(q[0], 0.085, q[1]); })()])),
        new THREE.LineDashedMaterial({ color: 0xfff1d4, dashSize: 0.75, gapSize: 0.45, transparent: true, opacity: 0.9 })
      );
      boundary.computeLineDistances(); scene.add(boundary);

      // 站位采样
      var xs = AUDIENCE_PX.map(function (p) { return p[0]; }), ys = AUDIENCE_PX.map(function (p) { return p[1]; });
      var minX = Math.min.apply(null, xs), maxX = Math.max.apply(null, xs), minY = Math.min.apply(null, ys), maxY = Math.max.apply(null, ys);
      var fohP = P(FOH_PX[0], FOH_PX[1]);
      var TARGET = 850, guard = 0;
      var r = mulberry32(909);
      while (crowd.length < TARGET && guard < 60000) {
        guard++;
        var px = minX + r() * (maxX - minX), py = minY + r() * (maxY - minY);
        if (!pointInPoly(AUDIENCE_PX, px, py)) continue;
        if (distToPolyline(px, py, AUDIENCE_PX, true) < 9) continue;
        var depth = (py - 412) / (613 - 412);
        if (r() > 1.18 - depth * 0.42) continue; // 前密后疏
        // FOH 控制台周围留空
        if (Math.abs(px - FOH_PX[0]) < 48 && Math.abs(py - FOH_PX[1]) < 40) continue;
        // 中央通道
        if (Math.abs(px - 1792) < 9 && py > 450) continue;
        var p = P(px, py);
        // 相邻距离检查
        var ok = true;
        for (var i = 0; i < crowd.length; i++) {
          var dx = crowd[i].x - p[0], dz = crowd[i].z - p[1];
          if (dx * dx + dz * dz < 0.054) { ok = false; break; }
        }
        if (!ok) continue;
        crowd.push({
          x: p[0], z: p[1], s: 0.80 + r() * 0.36,
          phase: r() * TAU, speed: 2.3 + r() * 1.9, amp: 0.018 + r() * 0.03,
          rot: r() * TAU, lean: (r() - 0.5) * 0.2,
          shirt: ['#ff6b4a', '#ffd166', '#16b5a3', '#4c8cff', '#8a6cff', '#f25f8c', '#fff0dc', '#2f7a57', '#ff9a3c', '#e5484d'][Math.floor(r() * 10)],
          skin: ['#f2c39c', '#e0a97e', '#c6885c', '#f6d3b3', '#9c6a47'][Math.floor(r() * 5)]
        });
      }

      var bodyGeo = new THREE.CylinderGeometry(0.105, 0.145, 0.38, 5); bodyGeo.translate(0, 0.19, 0);
      var bodyMat = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.88 });
      crowdBodyMesh = new THREE.InstancedMesh(bodyGeo, bodyMat, crowd.length);
      crowdBodyMesh.castShadow = true; crowdBodyMesh.receiveShadow = true; crowdBodyMesh.frustumCulled = false;
      var headGeo = new THREE.SphereGeometry(0.092, 6, 5);
      var headMat = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.9 });
      crowdHeadMesh = new THREE.InstancedMesh(headGeo, headMat, crowd.length);
      crowdHeadMesh.castShadow = true; crowdHeadMesh.frustumCulled = false;
      var dummy = new THREE.Object3D(); var col = new THREE.Color();
      crowd.forEach(function (c, i) {
        dummy.position.set(c.x, 0, c.z); dummy.rotation.set(c.lean, c.rot, 0); dummy.scale.set(c.s, c.s, c.s); dummy.updateMatrix();
        crowdBodyMesh.setMatrixAt(i, dummy.matrix); crowdBodyMesh.setColorAt(i, col.set(c.shirt));
        dummy.position.set(c.x, 0.47 * c.s, c.z); dummy.rotation.set(0, c.rot, 0); dummy.scale.set(c.s, c.s, c.s); dummy.updateMatrix();
        crowdHeadMesh.setMatrixAt(i, dummy.matrix); crowdHeadMesh.setColorAt(i, col.set(c.skin));
      });
      crowdBodyMesh.instanceMatrix.needsUpdate = true; crowdHeadMesh.instanceMatrix.needsUpdate = true;
      if (crowdBodyMesh.instanceColor) crowdBodyMesh.instanceColor.needsUpdate = true;
      if (crowdHeadMesh.instanceColor) crowdHeadMesh.instanceColor.needsUpdate = true;
      scene.add(crowdBodyMesh); scene.add(crowdHeadMesh);

      // 夜间手机灯海
      var phoneGeo = new THREE.SphereGeometry(0.065, 6, 4);
      phoneMat = new THREE.MeshBasicMaterial({ color: 0xffffff, toneMapped: false, transparent: true, opacity: 0, depthWrite: false });
      var phoneCount = Math.min(150, Math.floor(crowd.length * 0.12));
      phoneMesh = new THREE.InstancedMesh(phoneGeo, phoneMat, phoneCount);
      phoneMesh.frustumCulled = false; phoneMesh.visible = false;
      var pr = mulberry32(77); var pcol = new THREE.Color();
      for (var k = 0; k < phoneCount; k++) {
        var c = crowd[Math.floor(pr() * crowd.length)];
        dummy.position.set(c.x + (pr() - 0.5) * 0.16, (0.68 + pr() * 0.10) * c.s, c.z + (pr() - 0.5) * 0.12); dummy.rotation.set(0, 0, 0); dummy.scale.setScalar(0.8 + pr() * 0.7); dummy.updateMatrix();
        phoneMesh.setMatrixAt(k, dummy.matrix);
        phoneMesh.setColorAt(k, pcol.set(['#ffe6a6', '#ffd0e0', '#bfe9ff', '#fff4d6'][Math.floor(pr() * 4)]));
      }
      phoneMesh.instanceMatrix.needsUpdate = true; if (phoneMesh.instanceColor) phoneMesh.instanceColor.needsUpdate = true;
      scene.add(phoneMesh);

      // FOH 调音台（架空钢架 + 顶棚 + 台面）
      var foh = new THREE.Group(); foh.position.set(fohP[0], 0.095, fohP[1]);
      foh.add(boxMesh(3.1, 0.10, 2.05, MAT.dark, 0, 0.42, 0));
      [[-1.42, -0.92], [1.42, -0.92], [-1.42, 0.92], [1.42, 0.92]].forEach(function (c) {
        foh.add(cylinderBetween(new THREE.Vector3(c[0], 0.0, c[1]), new THREE.Vector3(c[0], 0.42, c[1]), 0.05, MAT.metal, 6));
        foh.add(cylinderBetween(new THREE.Vector3(c[0], 0.42, c[1]), new THREE.Vector3(c[0], 2.26, c[1]), 0.042, MAT.metal, 6));
      });
      // 侧面斜撑
      [-1, 1].forEach(function (s) {
        foh.add(cylinderBetween(new THREE.Vector3(s * 1.42, 0.46, 0.92), new THREE.Vector3(s * 1.42, 1.55, -0.92), 0.028, MAT.metal, 5));
        foh.add(cylinderBetween(new THREE.Vector3(s * 1.42, 1.55, -0.92), new THREE.Vector3(s * 1.42, 2.22, 0.92), 0.028, MAT.metal, 5));
      });
      // 顶棚与前沿
      foh.add(boxMesh(3.35, 0.10, 2.28, MAT.black, 0, 2.31, 0));
      foh.add(boxMesh(3.35, 0.28, 0.08, new THREE.MeshStandardMaterial({ color: 0x1a4137, roughness: 0.7 }), 0, 2.18, 1.13));
      foh.add(boxMesh(2.9, 0.05, 0.04, new THREE.MeshBasicMaterial({ color: 0xffb24d, toneMapped: false }), 0, 2.055, 1.175));
      foh.add(boxMesh(2.4, 0.13, 0.92, MAT.black, 0, 1.12, 0.12));
      // 调音台彩色推子
      for (var f = 0; f < 8; f++) {
        foh.add(boxMesh(0.08, 0.04, 0.08, new THREE.MeshBasicMaterial({ color: ['#ff6b4a', '#ffd166', '#16b5a3', '#4c8cff', '#f25f8c', '#8a6cff', '#ffd166', '#16b5a3'][f], toneMapped: false }), -0.84 + f * 0.24, 1.215, 0.28));
      }
      var fohSignTex = makeSignTexture('FOH  ·  调音台', '#12251e', '#fff2d2', { w: 512, h: 96, size: 42, inner: 'rgba(255,210,130,.55)' });
      var fohSign = makeTextPlane(fohSignTex, 2.45, 0.44, { depthWrite: false });
      fohSign.position.set(0, 2.30, 1.205); foh.add(fohSign);
      var fohBack = makeTextPlane(fohSignTex, 2.45, 0.44, { depthWrite: false });
      fohBack.position.set(0, 2.30, -1.205); fohBack.rotation.y = Math.PI; foh.add(fohBack);
      // 一个调音师
      var tech = new THREE.Group(); tech.position.set(0.4, 0.47, 0.15);
      var legs = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.16, 0.5, 6), new THREE.MeshStandardMaterial({ color: 0x1b2029, roughness: 0.8 })); legs.position.y = 0.25; tech.add(legs);
      var torso = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.2, 0.48, 6), new THREE.MeshStandardMaterial({ color: 0x243b55, roughness: 0.8 })); torso.position.y = 0.72; tech.add(torso);
      var head = new THREE.Mesh(new THREE.SphereGeometry(0.13, 8, 6), new THREE.MeshStandardMaterial({ color: 0xe6b58e, roughness: 0.85 })); head.position.y = 1.08; tech.add(head);
      foh.add(tech);
      scene.add(foh);
    })();


      STAGE=relocate(showStart,STAGE,model.stage);
      const foodStart=scene.children.length;
    var stringBulbMat;
    (function buildFoodCourt() {
      var x1 = FOOD_RECT_PX[0], y1 = FOOD_RECT_PX[1], x2 = FOOD_RECT_PX[2], y2 = FOOD_RECT_PX[3];
      // 广场铺地（外浅内暖）
      addFlatPoly(roundedRectPx(x1 - 10, y1 - 10, x2 + 10, y2 + 10, 28), new THREE.MeshStandardMaterial({ color: 0xfff3df, roughness: 1 }), 0.064, true);
      addFlatPoly(roundedRectPx(x1, y1, x2, y2, 22), new THREE.MeshStandardMaterial({ color: 0xf4dfba, roughness: 1 }), 0.074, true);
      // 中轴浅色地毯
      var aisleC = P((x1 + x2) / 2, (y1 + y2) / 2);
      var aisle = boxMesh(9.0, 0.035, 1.75, new THREE.MeshStandardMaterial({ color: 0xf9d79f, roughness: 1 }), 0, 0.087, 0);
      aisle.position.x = FOOD_CENTER.x; aisle.position.z = FOOD_CENTER.z; aisle.castShadow = false; aisle.receiveShadow = true; scene.add(aisle);

      var stallDefs = [
        { px: 1462, py: 616, color: '#ff6b4a', name: 'TACOS · 塔可', rot: 0 },
        { px: 1504, py: 616, color: '#e9a22b', name: 'BURGERS · 汉堡', rot: 0 },
        { px: 1546, py: 616, color: '#16b5a3', name: 'COFFEE · 咖啡', rot: 0 },
        { px: 1588, py: 616, color: '#7b6cf6', name: 'BAR · 酒水', rot: 0 },
        { px: 1462, py: 699, color: '#ff8b3d', name: 'PIZZA · 披萨', rot: Math.PI },
        { px: 1504, py: 699, color: '#f25f8c', name: 'NOODLES · 面', rot: Math.PI },
        { px: 1546, py: 699, color: '#4c8cff', name: 'ICE CREAM · 冰', rot: Math.PI },
        { px: 1588, py: 699, color: '#7ab648', name: 'JUICE · 鲜榨', rot: Math.PI }
      ];
      var stripeCream = MAT.cream;
      stallDefs.forEach(function (d, idx) {
        var p = P(d.px, d.py); var g = new THREE.Group(); g.position.set(p[0], 0.088, p[1]); g.rotation.y = d.rot;
        var colMat = new THREE.MeshStandardMaterial({ color: d.color, roughness: 0.78 });
        var colDark = new THREE.MeshStandardMaterial({ color: shadeHex(d.color, -0.12), roughness: 0.82 });
        // 底垫
        var mat0 = boxMesh(2.16, 0.06, 1.9, MAT.cream, 0, 0.03, 0); g.add(mat0);
        // 后墙与侧板
        g.add(boxMesh(2.06, 1.55, 0.13, colDark, 0, 0.84, -0.84));
        g.add(boxMesh(0.11, 1.35, 1.55, colDark, -0.99, 0.74, -0.10));
        g.add(boxMesh(0.11, 1.35, 1.55, colDark, 0.99, 0.74, -0.10));
        // 后墙小菜单
        g.add(boxMesh(1.25, 0.48, 0.04, MAT.cream, 0, 1.20, -0.76));
        for (var mk = 0; mk < 3; mk++) g.add(boxMesh(0.28, 0.05, 0.03, colMat, -0.38 + mk * 0.38, 1.21, -0.73));
        // 操作台
        g.add(boxMesh(2.06, 0.86, 0.42, MAT.wood, 0, 0.45, 0.63));
        g.add(boxMesh(2.14, 0.08, 0.50, MAT.cream, 0, 0.90, 0.62));
        // 台面器皿
        g.add(boxMesh(0.42, 0.22, 0.28, MAT.metal, -0.62, 1.05, 0.60));
        g.add(boxMesh(0.3, 0.16, 0.24, colMat, 0.55, 1.02, 0.60));
        [-0.15, 0.08].forEach(function (xx, ii) { var jar = new THREE.Mesh(new THREE.CylinderGeometry(0.075, 0.075, 0.26, 8), ii ? MAT.cream : colMat); jar.position.set(xx + 0.2, 1.07, 0.62); jar.castShadow = true; g.add(jar); });
        // 四角木柱
        [[-1.02, -0.9], [1.02, -0.9], [-1.02, 0.9], [1.02, 0.9]].forEach(function (c) {
          var post = new THREE.Mesh(new THREE.CylinderGeometry(0.055, 0.065, 2.22, 6), MAT.woodDark); post.position.set(c[0], 1.15, c[1]); post.castShadow = true; g.add(post);
        });
        // 条纹雨棚：6 条斜板
        var canopy = new THREE.Group(); canopy.position.set(0, 2.25, 0.02); canopy.rotation.x = -0.09;
        var strips = 6, sw = 2.24 / strips;
        for (var st = 0; st < strips; st++) {
          var strip = boxMesh(sw, 0.065, 2.12, st % 2 === 0 ? colMat : stripeCream, -1.12 + sw * (st + 0.5), 0, 0);
          strip.castShadow = true; canopy.add(strip);
        }
        // 雨棚前沿波浪边（用短条表现）
        for (var v = 0; v < 8; v++) {
          var vg = boxMesh(0.25, 0.20, 0.05, v % 2 === 0 ? colMat : stripeCream, -0.98 + v * 0.28, -0.11, 1.05);
          canopy.add(vg);
        }
        g.add(canopy);
        // 招牌（正面 + 背面，任意角度都能认出摊位）
        g.add(boxMesh(1.94, 0.54, 0.08, MAT.black, 0, 1.93, 0.97));
        var tex = makeSignTexture(d.name, '#14251f', '#fff6e4', { w: 512, h: 112, size: 48, inner: d.color });
        var sign = makeTextPlane(tex, 1.82, 0.44, { depthWrite: false });
        sign.position.set(0, 1.93, 1.018); g.add(sign);
        var signBack = makeTextPlane(tex, 1.80, 0.44, { depthWrite: false });
        signBack.position.set(0, 1.36, -0.912); signBack.rotation.y = Math.PI; g.add(signBack);
        g.add(boxMesh(1.92, 0.54, 0.05, MAT.cream, 0, 1.36, -0.86));
        // 摊前小保温箱 / 立牌
        g.add(boxMesh(0.42, 0.5, 0.32, colMat, -0.72, 0.30, 1.15));
        g.add(boxMesh(0.34, 0.46, 0.26, MAT.cream, 0.74, 0.28, 1.17));
        scene.add(g);
      });

      // 餐桌与遮阳伞
      var umbCols = ['#ff6b4a', '#16b5a3', '#e9a22b'];
      [5.6, 8.25, 10.9].forEach(function (tx, i) {
        var g = new THREE.Group(); g.position.set(tx, 0.092, FOOD_CENTER.z); g.rotation.y = (i - 1) * 0.22;
        var top = new THREE.Mesh(new THREE.CylinderGeometry(0.56, 0.56, 0.085, 18), MAT.cream); top.position.y = 0.80; top.castShadow = true; top.receiveShadow = true; g.add(top);
        var stem = new THREE.Mesh(new THREE.CylinderGeometry(0.055, 0.075, 0.78, 8), MAT.woodDark); stem.position.y = 0.39; stem.castShadow = true; g.add(stem);
        g.add(boxMesh(1.35, 0.075, 0.28, MAT.wood, 0, 0.43, 0.64));
        g.add(boxMesh(1.35, 0.075, 0.28, MAT.wood, 0, 0.43, -0.64));
        [0.42, -0.42].forEach(function (z) { g.add(boxMesh(0.08, 0.40, 0.24, MAT.woodDark, z, 0.21, 0.64)); g.add(boxMesh(0.08, 0.40, 0.24, MAT.woodDark, z, 0.21, -0.64)); });
        // 伞杆与伞面
        var pole = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.035, 2.45, 6), MAT.metal); pole.position.y = 1.30; pole.castShadow = true; g.add(pole);
        var umbMat = new THREE.MeshStandardMaterial({ color: umbCols[i], roughness: 0.75, flatShading: true });
        var umb = new THREE.Mesh(new THREE.ConeGeometry(0.98, 0.42, 12, 1, true), umbMat); umb.position.y = 2.53; umb.castShadow = true; g.add(umb);
        // 伞面奶油色边
        var trim = new THREE.Mesh(new THREE.TorusGeometry(0.95, 0.035, 6, 24), MAT.cream); trim.rotation.x = Math.PI / 2; trim.position.y = 2.33; g.add(trim);
        // 桌面小物
        [-0.2, 0.22].forEach(function (xx, k) { var cup = new THREE.Mesh(new THREE.CylinderGeometry(0.055, 0.045, 0.12, 8), k ? MAT.cream : new THREE.MeshStandardMaterial({ color: umbCols[i], roughness: 0.8 })); cup.position.set(xx, 0.90, k ? 0.1 : -0.08); g.add(cup); });
        scene.add(g);
      });

      // 跨街串灯
      (function () {
        var pts = [], bulbGeo = new THREE.SphereGeometry(0.085, 8, 6);
        stringBulbMat = new THREE.MeshBasicMaterial({ color: 0xffe0a0, toneMapped: false });
        var bulbCount = 0; var strings = [{ z: FOOD_CENTER.z - 1.25 }, { z: FOOD_CENTER.z + 1.35 }];
        strings.forEach(function (st, si) {
          var half = 4.55, N = 26, wirePts = [];
          for (var k = 0; k <= N; k++) {
            var u = k / N, xx = FOOD_CENTER.x - half + u * half * 2, sag = Math.sin(u * Math.PI) * 0.42;
            wirePts.push(new THREE.Vector3(xx, 3.05 - sag, st.z));
          }
          var wire = new THREE.Line(new THREE.BufferGeometry().setFromPoints(wirePts), new THREE.LineBasicMaterial({ color: 0x34443c }));
          scene.add(wire);
          for (var b = 2; b < N - 1; b += 2) {
            var p = wirePts[b]; var bulb = new THREE.Mesh(bulbGeo, stringBulbMat); bulb.position.set(p.x, p.y - 0.11, p.z); bulb.scale.setScalar(0.9); scene.add(bulb); bulbCount++;
          }
          [-1, 1].forEach(function (side) {
            var px = FOOD_CENTER.x + side * (half + 0.16), pz = st.z;
            var pole = new THREE.Mesh(new THREE.CylinderGeometry(0.045, 0.065, 3.15, 6), MAT.woodDark); pole.position.set(px, 1.57, pz); pole.castShadow = true; scene.add(pole);
            var cap = new THREE.Mesh(new THREE.SphereGeometry(0.11, 8, 6), MAT.baseGold); cap.position.set(px, 3.2, pz); scene.add(cap);
          });
        });
      })();

      // 餐饮区入口拱门（东侧，面对步道）
      (function () {
        var p = P(1628, 657); var g = new THREE.Group(); g.position.set(p[0], 0.09, p[1]); g.rotation.y = Math.PI / 2;
        var postMat = new THREE.MeshStandardMaterial({ color: 0xf7e7c6, roughness: 0.8 });
        [-1.85, 1.85].forEach(function (x) {
          var post = new THREE.Mesh(new THREE.CylinderGeometry(0.13, 0.16, 2.75, 8), postMat); post.position.set(x, 1.38, 0); post.castShadow = true; g.add(post);
          var cap = new THREE.Mesh(new THREE.SphereGeometry(0.2, 10, 8), new THREE.MeshStandardMaterial({ color: 0xff6b4a, roughness: 0.6 })); cap.position.set(x, 2.86, 0); cap.castShadow = true; g.add(cap);
        });
        g.add(boxMesh(4.25, 0.82, 0.22, MAT.dark, 0, 2.80, 0));
        var tex = makeSignTexture('FOOD COURT · 餐饮区', '#173a30', '#ffe3a3', { w: 640, h: 120, size: 50, inner: '#ffb24d' });
        var sign = makeTextPlane(tex, 4.05, 0.72, { depthWrite: false }); sign.position.set(0, 2.80, 0.125); g.add(sign);
        var back = makeTextPlane(tex, 4.05, 0.72, { depthWrite: false }); back.position.set(0, 2.80, -0.125); back.rotation.y = Math.PI; g.add(back);
        // 彩旗
        [['#ff6b4a', -1.3], ['#ffd166', -0.45], ['#16b5a3', 0.4], ['#f25f8c', 1.25]].forEach(function (f) {
          var triShape = new THREE.Shape(); triShape.moveTo(-0.16, 0); triShape.lineTo(0.16, 0); triShape.lineTo(0, -0.42); triShape.closePath();
          var flag = new THREE.Mesh(new THREE.ShapeGeometry(triShape), new THREE.MeshBasicMaterial({ color: f[0], side: THREE.DoubleSide, toneMapped: false }));
          flag.position.set(f[1], 3.48, 0);
          g.add(flag);
          var cord = new THREE.Mesh(new THREE.CylinderGeometry(0.018, 0.018, 0.66, 5), MAT.woodDark); cord.position.set(f[1], 3.5, 0); cord.rotation.z = Math.PI / 2; g.add(cord);
        });
        scene.add(g);
      })();
    })();

      FOOD_CENTER=relocate(foodStart,FOOD_CENTER,model.food);
      const medStart=scene.children.length;
    var beaconMat, beaconMesh;
    (function buildMedical() {
      // 医疗区地垫
      addFlatPoly(roundedRectPx(MEDICAL_PAD_PX[0], MEDICAL_PAD_PX[1], MEDICAL_PAD_PX[2], MEDICAL_PAD_PX[3], 14), new THREE.MeshStandardMaterial({ color: 0xf9f6ee, roughness: 1 }), 0.066, true);
      // 地面红十字
      (function () {
        var p = P(1872, 694);
        var m = new THREE.Mesh(new THREE.CircleGeometry(0.42, 24), new THREE.MeshBasicMaterial({ color: 0xffffff, toneMapped: false }));
        m.rotation.x = -Math.PI / 2; m.position.set(p[0], 0.082, p[1]); scene.add(m);
        var rMat = new THREE.MeshBasicMaterial({ color: 0xe5484d, toneMapped: false });
        var a = new THREE.Mesh(new THREE.PlaneGeometry(0.20, 0.56), rMat); a.rotation.x = -Math.PI / 2; a.position.set(p[0], 0.086, p[1]); scene.add(a);
        var b = new THREE.Mesh(new THREE.PlaneGeometry(0.56, 0.20), rMat); b.rotation.x = -Math.PI / 2; b.position.set(p[0], 0.087, p[1]); scene.add(b);
      })();

      var g = new THREE.Group(); g.position.set(MEDICAL_CENTER.x, 0.075, MEDICAL_CENTER.z);
      // 帐篷主体
      g.add(boxMesh(3.75, 2.45, 3.0, MAT.tentWhite, 0, 1.225, 0));
      // 充气拱顶
      var roof = new THREE.Mesh(new THREE.CylinderGeometry(1.50, 1.50, 3.86, 20, 1), MAT.tentWhite);
      roof.rotation.z = Math.PI / 2; roof.position.y = 2.43; roof.scale.set(1, 1, 1); roof.castShadow = true; roof.receiveShadow = true; g.add(roof);
      // 顶部红十字
      g.add(boxMesh(1.65, 0.08, 0.48, MAT.red, 0, 3.975, 0));
      g.add(boxMesh(0.48, 0.08, 1.65, MAT.red, 0, 3.98, 0));
      // 正面帆布贴图（门、窗、标识）
      (function () {
        var c = document.createElement('canvas'); c.width = 640; c.height = 416; var x = c.getContext('2d');
        x.fillStyle = '#fdfdf9'; x.fillRect(0, 0, 640, 416);
        // 顶部红条
        x.fillStyle = '#e5484d'; x.fillRect(0, 0, 640, 66);
        x.fillStyle = '#fffdf6'; x.font = '900 40px "Arial Black", Arial, "Microsoft YaHei", sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle';
        x.fillText('MEDICAL  ·  医疗点', 320, 35);
        // 红十字
        x.fillStyle = '#e5484d'; x.fillRect(64, 116, 64, 184); x.fillRect(4, 176, 184, 64);
        // 文字
        x.fillStyle = '#173a30'; x.textAlign = 'left'; x.font = '900 62px "Arial Black", Arial, sans-serif'; x.fillText('FIRST AID', 214, 138);
        x.fillStyle = '#557066'; x.font = '700 34px "Arial", "Microsoft YaHei", sans-serif'; x.fillText('急救 · 失物 · 无障碍协助', 214, 188);
        x.fillStyle = '#e5484d'; x.font = '900 31px Arial, sans-serif'; x.fillText('AED  ●  24H', 214, 232);
        // 门
        x.fillStyle = '#173a30'; roundRectPath(x, 458, 118, 140, 298, 18); x.fill();
        x.fillStyle = '#2c5a4a'; roundRectPath(x, 470, 132, 116, 284, 12); x.fill();
        x.fillStyle = '#bfe6dc'; x.fillRect(484, 150, 88, 92);
        x.fillStyle = '#f8f2df'; x.beginPath(); x.arc(566, 292, 7, 0, TAU); x.fill();
        // 侧窗
        x.fillStyle = '#bfdfe8'; roundRectPath(x, 214, 270, 190, 92, 12); x.fill();
        x.strokeStyle = '#a9cbd6'; x.lineWidth = 5; roundRectPath(x, 214, 270, 190, 92, 12); x.stroke();
        x.fillStyle = '#a9cbd6'; x.fillRect(308, 270, 4, 92);
        var t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
        var front = makeTextPlane(t, 3.55, 2.31, { depthWrite: false });
        front.position.set(0, 1.28, 1.512); g.add(front);
      })();
      // 侧面小窗
      [-1, 1].forEach(function (s) {
        var wMat = new THREE.MeshStandardMaterial({ color: 0xbfdfe8, roughness: 0.3, metalness: 0.1 });
        var win = boxMesh(0.04, 0.62, 1.15, wMat, s * 1.885, 1.52, 0.1); g.add(win);
        var wframe = boxMesh(0.035, 0.72, 1.28, MAT.tentWhite, s * 1.878, 1.52, 0.1); g.add(wframe);
      });
      // 顶灯 / 警闪
      beaconMat = new THREE.MeshBasicMaterial({ color: 0xff4951, toneMapped: false });
      beaconMesh = new THREE.Mesh(new THREE.SphereGeometry(0.14, 10, 8), beaconMat); beaconMesh.position.set(0, 4.10, 0.95); g.add(beaconMesh);
      g.add(cylinderBetween(new THREE.Vector3(0, 3.9, 0.95), new THREE.Vector3(0, 4.0, 0.95), 0.04, MAT.dark, 6));
      // 帐篷前两根旗杆
      [-2.05, 2.05].forEach(function (x) {
        var pole = new THREE.Mesh(new THREE.CylinderGeometry(0.035, 0.045, 3.3, 6), MAT.metal); pole.position.set(x, 1.65, 1.45); pole.castShadow = true; g.add(pole);
        var flagGeo = new THREE.PlaneGeometry(0.85, 0.52);
        var fc = document.createElement('canvas'); fc.width = 128; fc.height = 80; var fx = fc.getContext('2d');
        fx.fillStyle = '#f7f3ea'; fx.fillRect(0, 0, 128, 80); fx.fillStyle = '#e5484d'; fx.fillRect(48, 14, 32, 52); fx.fillRect(28, 26, 72, 28);
        var ft = new THREE.CanvasTexture(fc); ft.colorSpace = THREE.SRGBColorSpace;
        var flag = new THREE.Mesh(flagGeo, new THREE.MeshBasicMaterial({ map: ft, side: THREE.DoubleSide, toneMapped: false }));
        flag.position.set(x + 0.44, 3.05, 1.45); g.add(flag);
      });
      scene.add(g);

      // 救护车
      (function () {
        var p = P(1958, 682); var a = new THREE.Group(); a.position.set(p[0], 0.075, p[1]); a.rotation.y = -Math.PI / 2; // 车头朝西（-X）
        var whiteMat = new THREE.MeshStandardMaterial({ color: 0xfbfbf8, roughness: 0.5, metalness: 0.15 });
        var glassMat = new THREE.MeshStandardMaterial({ color: 0x1e3346, roughness: 0.2, metalness: 0.4 });
        // 车厢
        a.add(boxMesh(1.28, 1.42, 2.25, whiteMat, 0, 1.08, -0.32));
        // 驾驶室
        a.add(boxMesh(1.24, 1.14, 1.05, whiteMat, 0, 0.93, 1.24));
        // 挡风玻璃 / 侧窗
        a.add(boxMesh(1.02, 0.44, 0.05, glassMat, 0, 1.17, 1.785));
        [-1, 1].forEach(function (s) { a.add(boxMesh(0.04, 0.4, 0.62, glassMat, s * 0.625, 1.18, 1.26)); });
        // 红色腰线
        [-1, 1].forEach(function (s) {
          a.add(boxMesh(0.035, 0.16, 2.05, MAT.red, s * 0.65, 1.05, -0.32));
          // 侧面白底红十字
          a.add(boxMesh(0.04, 0.52, 0.18, MAT.red, s * 0.675, 1.38, -0.32));
          a.add(boxMesh(0.04, 0.18, 0.52, MAT.red, s * 0.675, 1.38, -0.32));
        });
        // 车顶警灯
        var bar = boxMesh(0.9, 0.13, 0.26, MAT.dark, 0, 1.79, 1.15); a.add(bar);
        var lampB = boxMesh(0.34, 0.12, 0.22, new THREE.MeshBasicMaterial({ color: 0x3f8cff, toneMapped: false }), -0.27, 1.80, 1.15); a.add(lampB);
        var lampR = boxMesh(0.34, 0.12, 0.22, new THREE.MeshBasicMaterial({ color: 0xff4d57, toneMapped: false }), 0.27, 1.80, 1.15); a.add(lampR);
        // 车轮
        var wheelMat = new THREE.MeshStandardMaterial({ color: 0x15181d, roughness: 0.9 });
        [[-0.63, 0.95], [0.63, 0.95], [-0.63, -1.05], [0.63, -1.05]].forEach(function (w) {
          var wh = new THREE.Mesh(new THREE.CylinderGeometry(0.27, 0.27, 0.2, 14), wheelMat); wh.rotation.z = Math.PI / 2; wh.position.set(w[0], 0.29, w[1]); wh.castShadow = true; a.add(wh);
          var hub = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.12, 0.22, 10), MAT.metal); hub.rotation.z = Math.PI / 2; hub.position.set(w[0], 0.29, w[1]); a.add(hub);
        });
        // 尾部细节
        a.add(boxMesh(1.12, 0.42, 0.05, MAT.metal, 0, 0.55, -1.455));
        scene.add(a);
      })();
    })();

      MEDICAL_CENTER=relocate(medStart,MEDICAL_CENTER,model.medical);
    }
    const objectViews=[];
    const palette={hall:'#497a95',tower:'#4a8994',tent:'#eb975f',house:'#d86c54',booth:'#427e71',flag:'#e35943',pin:'#f48c42',tree:'#427245'};
    model.objects.forEach((o,i)=>{
      const at=world(o.at),g=new THREE.Group(),size=o.size||1;
      const mat=new THREE.MeshStandardMaterial({color:palette[o.type]||0x478072,roughness:.9});
      const block=(x,y,z,w,h,d,m)=>g.add(boxMesh(w,h,d,m,x,y,z));
      function cone(y,r,b,h,n,m){const mesh=new THREE.Mesh(new THREE.CylinderGeometry(r,b,h,n),m);mesh.position.y=y;mesh.castShadow=true;g.add(mesh);return mesh}
      let h=5;
      switch(o.type){
        case 'tree':cone(1,.18,.2,2,7,MAT.trunk);cone(2.7,0,1.55,3.9,7,mat);break;
        case 'pin':case 'flag':cone(2.4,.07,.12,4.8,7,MAT.metal);block(1.2,4,0,2.4,1.4,.14,mat);break;
        case 'tent':case 'booth':
          for(const x of [-2.2,2.2])for(const z of [-1.4,1.4])block(x,1.5,z,.14,3,.14,MAT.metal);
          block(0,.6,1.3,4.5,1.2,.65,MAT.cream);block(0,3,0,5,.32,3.6,mat);
          cone(3.8,.45,3.5,1.65,4,mat).rotation.y=Math.PI/4;break;
        default:
          const w=o.type==='hall'?10:4.4;h=o.type==='tower'?10:o.type==='hall'?4:3;
          block(0,h/2,0,w,h,4.4,MAT.cream);block(0,h+.18,0,w+.32,.36,4.68,mat);
          for(let z=1;z<h;z+=1.65)block(0,z,2.21,w*.83,.63,.05,mat);
          if(o.type==='house')cone(h+1,.12,3.35,1.8,4,mat).rotation.y=Math.PI/4;
      }
      g.position.set(at.x,0,at.z);g.rotation.y=(o.angle||0)*Math.PI/180;g.scale.setScalar(size);scene.add(g);
      objectViews.push({name:o.name||'',pos:[at.x,h*size+.6,at.z],color:palette[o.type],key:'item'+i,size});
    });
    /* =====================================================================
       12. 入口大门、观众流线、终点门
       ===================================================================== */
    function makeArrowGeometry() {
      var g = new THREE.BufferGeometry();
      var y = 0;
      var pos = new Float32Array([
        0, y, 0.58, -0.44, y, -0.24, 0, y, 0.02,
        0, y, 0.58, 0, y, 0.02, 0.44, y, -0.24
      ]);
      g.setAttribute('position', new THREE.BufferAttribute(pos, 3));
      g.computeVertexNormals();
      return g;
    }
    var arrowGeo = makeArrowGeometry();

    function makeGate(def) {
      var p = P(def.px[0][0], def.px[0][1]);
      var p2 = P(def.px[1][0], def.px[1][1]);
      var dx = p2[0] - p[0], dz = p2[1] - p[1];
      var yaw = Math.atan2(dx, dz);
      var g = new THREE.Group(); g.position.set(p[0], 0.06, p[1]); g.rotation.y = yaw;
      var colMat = new THREE.MeshStandardMaterial({ color: def.color, roughness: 0.56, metalness: 0.06 });
      // 地面彩毯
      var mat = new THREE.Mesh(new THREE.PlaneGeometry(4.4, 2.2), new THREE.MeshBasicMaterial({ color: def.color, transparent: true, opacity: 0.25, depthWrite: false, toneMapped: false }));
      mat.rotation.x = -Math.PI / 2; mat.position.set(0, 0.03, 0.2); g.add(mat);
      // 气模立柱
      [-1.72, 1.72].forEach(function (x) {
        var post = new THREE.Mesh(new THREE.CylinderGeometry(0.20, 0.27, 3.25, 10), colMat); post.position.set(x, 1.63, 0); post.castShadow = true; g.add(post);
        var band = new THREE.Mesh(new THREE.CylinderGeometry(0.215, 0.215, 0.20, 10), MAT.cream); band.position.set(x, 0.5, 0); g.add(band);
        var top = new THREE.Mesh(new THREE.SphereGeometry(0.29, 10, 8), new THREE.MeshStandardMaterial({ color: 0xffd166, roughness: 0.45, metalness: 0.2 })); top.position.set(x, 3.35, 0); top.castShadow = true; g.add(top);
      });
      // 横梁与牌面
      g.add(boxMesh(4.25, 0.86, 0.28, MAT.dark, 0, 3.08, 0));
      var tex = makeSignTexture(def.id + ' 入口  ·  GATE ' + def.id, '#13261f', '#fff6e2', { w: 640, h: 124, size: 52, inner: def.color });
      var front = makeTextPlane(tex, 4.06, 0.76, { depthWrite: false }); front.position.set(0, 3.08, 0.155); g.add(front);
      var back = makeTextPlane(tex, 4.06, 0.76, { depthWrite: false }); back.position.set(0, 3.08, -0.155); back.rotation.y = Math.PI; g.add(back);
      // 顶端彩旗
      var flagCols = [def.color, '#ffd166', '#fff4dc', def.color, '#ffd166'];
      for (var i = 0; i < 5; i++) {
        var fx = -1.6 + i * 0.8;
        var fmat = new THREE.MeshBasicMaterial({ color: flagCols[i], side: THREE.DoubleSide, toneMapped: false });
        var f = new THREE.Mesh(new THREE.CircleGeometry(0.2, 3), fmat);
        f.position.set(fx, 3.68, 0); f.rotation.z = Math.PI; g.add(f);
      }
      // 发光地环
      var ring = new THREE.Mesh(new THREE.RingGeometry(2.05, 2.28, 44), new THREE.MeshBasicMaterial({ color: def.color, transparent: true, opacity: 0.66, side: THREE.DoubleSide, depthWrite: false, toneMapped: false }));
      ring.rotation.x = -Math.PI / 2; ring.position.set(0, 0.062, 0.15); g.add(ring);
      def.gateRing = ring;
      scene.add(g);
      def.gateWorld = new THREE.Vector3(p[0], 0, p[1]);
    }

    function makeEntryMarker(def, curve) {
      var p = curve.getPointAt(1), tan = curve.getTangentAt(0.985); tan.y = 0; tan.normalize();
      var yaw = Math.atan2(tan.x, tan.z);
      var g = new THREE.Group(); g.position.set(p.x, 0.08, p.z); g.rotation.y = yaw;
      var colMat = new THREE.MeshStandardMaterial({ color: def.color, roughness: 0.55 });
      [-0.95, 0.95].forEach(function (x) {
        var post = new THREE.Mesh(new THREE.CylinderGeometry(0.075, 0.10, 1.95, 8), colMat); post.position.set(x, 0.97, 0); post.castShadow = true; g.add(post);
        var flagGeo = new THREE.PlaneGeometry(0.62, 0.38);
        var fc = document.createElement('canvas'); fc.width = 128; fc.height = 80; var fx = fc.getContext('2d');
        fx.fillStyle = def.color; fx.fillRect(0, 0, 128, 80); fx.fillStyle = '#fff9ec'; fx.font = '900 58px "Arial Black", Arial, sans-serif'; fx.textAlign = 'center'; fx.textBaseline = 'middle'; fx.fillText(def.id, 64, 43);
        var ft = new THREE.CanvasTexture(fc); ft.colorSpace = THREE.SRGBColorSpace;
        var flag = new THREE.Mesh(flagGeo, new THREE.MeshBasicMaterial({ map: ft, side: THREE.DoubleSide, toneMapped: false }));
        flag.position.set(x + 0.36, 1.62, 0); g.add(flag);
      });
      g.add(cylinderBetween(new THREE.Vector3(-0.95, 1.93, 0), new THREE.Vector3(0.95, 1.93, 0), 0.035, colMat, 6));
      var ring = new THREE.Mesh(new THREE.RingGeometry(0.78, 0.96, 36), new THREE.MeshBasicMaterial({ color: def.color, transparent: true, opacity: 0.8, side: THREE.DoubleSide, depthWrite: false, toneMapped: false }));
      ring.rotation.x = -Math.PI / 2; ring.position.set(0, 0.035, 0); g.add(ring);
      def.entryRing = ring;
      scene.add(g);
    }

    var routes = [];
    var flowTime = 0;
    ROUTE_DEFS.forEach(function (def, idx) {
      var curve = curveFromPx(def.px, 0.5);
      var len = curve.getLength();
      var meters = len * M_PER_UNIT;
      var minutes = Math.max(1, Math.round(meters / 75));
      var r = {
        def: def, index: idx, curve: curve, len: len, meters: meters, minutes: minutes,
        color: new THREE.Color(def.color)
      };
      // 奶油色外描边 + 彩色半透明流线底带，让路线在草地和步道上都足够醒目
      var segs = Math.max(28, Math.round(len * 2.2));
      var underlayMat = new THREE.MeshBasicMaterial({ color: 0xfff5dd, transparent: true, opacity: 0.56, depthWrite: false, side: THREE.DoubleSide, toneMapped: false });
      r.underlayMat = underlayMat;
      underlayMat.opacity = 0.72;
      r.underlay = ribbonFromCurve(curve, 1.62, underlayMat, 0.150, segs);
      r.underlay.receiveShadow = false; r.underlay.renderOrder = 2;
      var ribbonMat = new THREE.MeshBasicMaterial({ color: def.color, transparent: true, opacity: 0.90, depthWrite: false, side: THREE.DoubleSide, toneMapped: false });
      r.ribbonMat = ribbonMat;
      r.ribbon = ribbonFromCurve(curve, 1.20, ribbonMat, 0.165, segs);
      r.ribbon.receiveShadow = false; r.ribbon.renderOrder = 3;
      // 静态箭头（白色描边 + 彩色箭头）
      var step = 2.0, nStatic = Math.max(3, Math.floor((len - 1.4) / step));
      var haloMat = new THREE.MeshBasicMaterial({ color: 0xfff9ed, transparent: true, opacity: 0.94, depthWrite: false, side: THREE.DoubleSide, toneMapped: false });
      var haloArrows = new THREE.InstancedMesh(arrowGeo, haloMat, nStatic);
      haloArrows.frustumCulled = false; haloArrows.renderOrder = 4;
      var staticMat = new THREE.MeshBasicMaterial({ color: def.color, transparent: true, opacity: 0.96, depthWrite: false, side: THREE.DoubleSide, toneMapped: false });
      var staticArrows = new THREE.InstancedMesh(arrowGeo, staticMat, nStatic);
      staticArrows.frustumCulled = false; staticArrows.renderOrder = 5;
      var dummy = new THREE.Object3D();
      for (var i = 0; i < nStatic; i++) {
        var u = (0.95 + i * step) / len;
        if (u > 0.985) u = 0.985;
        var p = curve.getPointAt(u), tan = curve.getTangentAt(Math.min(u, 0.999)); tan.y = 0; tan.normalize();
        var yaw = Math.atan2(tan.x, tan.z);
        dummy.position.set(p.x, 0.252, p.z); dummy.rotation.set(0, yaw, 0); dummy.scale.set(2.08, 1, 2.14); dummy.updateMatrix();
        haloArrows.setMatrixAt(i, dummy.matrix);
        dummy.position.set(p.x, 0.262, p.z); dummy.scale.set(1.62, 1, 1.68); dummy.updateMatrix();
        staticArrows.setMatrixAt(i, dummy.matrix);
      }
      haloArrows.instanceMatrix.needsUpdate = true; staticArrows.instanceMatrix.needsUpdate = true;
      scene.add(haloArrows); scene.add(staticArrows);
      r.haloArrows = haloArrows; r.haloMat = haloMat;
      r.staticArrows = staticArrows; r.staticMat = staticMat;
      // 动态箭头（沿曲线流动，表示行进方向）
      var nMove = 7;
      var moveMat = new THREE.MeshBasicMaterial({ color: def.color, transparent: true, opacity: 0.98, depthWrite: false, side: THREE.DoubleSide, toneMapped: false });
      var moveArrows = new THREE.InstancedMesh(arrowGeo, moveMat, nMove);
      moveArrows.frustumCulled = false; moveArrows.renderOrder = 6;
      scene.add(moveArrows);
      r.moveArrows = moveArrows; r.moveMat = moveMat; r.nMove = nMove;
      r.offset = idx * 0.137;
      // 入口与终点
      makeGate(def);
      makeEntryMarker(def, curve);
      routes.push(r);
    });

    function updateFlowArrows() {
      var dummy = arrowDummy || (arrowDummy = new THREE.Object3D());
      for (var ri = 0; ri < routes.length; ri++) {
        var r = routes[ri];
        if (r.moveMat.opacity < 0.02) continue;
        for (var k = 0; k < r.nMove; k++) {
          var phase = ((flowTime * 2.35) / r.len + k / r.nMove + r.offset) % 1;
          if (phase < 0.0005) phase = 0.0005;
          var u = clamp(phase, 0.002, 0.997);
          var p = r.curve.getPointAt(u), tan = r.curve.getTangentAt(u); tan.y = 0; tan.normalize();
          var pulse = 1 + 0.15 * Math.sin(flowTime * 5.2 - k * 0.8 + r.offset * 10);
          dummy.position.set(p.x, 0.276, p.z); dummy.rotation.set(0, Math.atan2(tan.x, tan.z), 0); dummy.scale.set(1.96 * pulse, 1, 2.06 * pulse); dummy.updateMatrix();
          r.moveArrows.setMatrixAt(k, dummy.matrix);
        }
        r.moveArrows.instanceMatrix.needsUpdate = true;
      }
    }
    var arrowDummy;

    function applyRouteHighlight() {
      routes.forEach(function (r, i) {
        var mode = (state.activeRoute == null) ? 'normal' : (state.activeRoute === i ? 'active' : 'dim');
        if (mode === 'normal') {
          r.underlayMat.opacity = 0.78; r.ribbonMat.opacity = 0.90; r.haloMat.opacity = 0.96; r.staticMat.opacity = 1.0; r.moveMat.opacity = state.flow ? 0.98 : 0;
        } else if (mode === 'active') {
          r.underlayMat.opacity = 0.95; r.ribbonMat.opacity = 1.0; r.haloMat.opacity = 1.0; r.staticMat.opacity = 1.0; r.moveMat.opacity = state.flow ? 1.0 : 0;
        } else {
          r.underlayMat.opacity = 0.07; r.ribbonMat.opacity = 0.12; r.haloMat.opacity = 0.12; r.staticMat.opacity = 0.16; r.moveMat.opacity = state.flow ? 0.12 : 0;
        }
        r.underlay.renderOrder = 2; r.ribbon.renderOrder = mode === 'active' ? 4 : 3;
        if (r.def.gateRing) { r.def.gateRing.material.opacity = mode === 'dim' ? 0.25 : 0.66; }
        if (r.def.entryRing) { r.def.entryRing.material.opacity = mode === 'dim' ? 0.3 : 0.8; }
      });
    }

    /* =====================================================================
       13. 夜间灯杆与光点
       ===================================================================== */
    var lampGroup = new THREE.Group(); lampGroup.visible = false; scene.add(lampGroup);
    (function () {
      var spots = [];
      var routeSamples = [0.18, 0.36, 0.54, 0.72, 0.88];
      routes.forEach(function (r) {
        routeSamples.forEach(function (u, i) {
          var p = r.curve.getPointAt(u), tan = r.curve.getTangentAt(u); tan.y = 0; tan.normalize();
          // 灯杆放在路线一侧，交替左右
          var side = (i % 2 === 0 ? 1 : -1);
          spots.push([p.x - tan.z * 1.15 * side, p.z + tan.x * 1.15 * side]);
        });
      });
      var poleGeo = new THREE.CylinderGeometry(0.035, 0.05, 1.75, 5); poleGeo.translate(0, 0.875, 0);
      var poleMat = new THREE.MeshStandardMaterial({ color: 0x1b2a25, roughness: 0.6, metalness: 0.3 });
      var poles = new THREE.InstancedMesh(poleGeo, poleMat, spots.length); poles.frustumCulled = false;
      var bulbGeo = new THREE.SphereGeometry(0.105, 8, 6);
      var bulbMat = new THREE.MeshBasicMaterial({ color: 0xffd88a, toneMapped: false });
      var bulbs = new THREE.InstancedMesh(bulbGeo, bulbMat, spots.length); bulbs.frustumCulled = false;
      var dummy = new THREE.Object3D();
      spots.forEach(function (s, i) {
        dummy.position.set(s[0], 0.06, s[1]); dummy.rotation.set(0, 0, 0); dummy.scale.set(1, 1, 1); dummy.updateMatrix(); poles.setMatrixAt(i, dummy.matrix);
        dummy.position.set(s[0], 1.87, s[1]); dummy.scale.set(1, 1.2, 1); dummy.updateMatrix(); bulbs.setMatrixAt(i, dummy.matrix);
      });
      poles.instanceMatrix.needsUpdate = true; bulbs.instanceMatrix.needsUpdate = true;
      lampGroup.add(poles); lampGroup.add(bulbs);
    })();
    /* =====================================================================
       14. 相机控制与视图预设
       ===================================================================== */
    var PRESETS = {
      overview: { target: [0, 0, 2.0], radius: 168, theta: 0.05, phi: 0.81 },
      stage: { target: [STAGE.x, 3.0, STAGE.z + 1.2], radius: 31, theta: 0.20, phi: 1.02 },
      crowd: { target: [STAGE.x, 0.9, STAGE.z + 8.0], radius: 35, theta: -0.16, phi: 0.86 },
      food: { target: [FOOD_CENTER.x, 1.0, FOOD_CENTER.z], radius: 23.5, theta: 0.30, phi: 0.88 },
      medical: { target: [MEDICAL_CENTER.x + 1.0, 1.0, MEDICAL_CENTER.z], radius: 21, theta: -0.26, phi: 0.92 },
      top: { target: [5, 0, -2.0], radius: 134, theta: 0.0, phi: 0.12 }
    };

    PRESETS.overview.radius=Math.max(W*1.39,boardDepth*1.95);
    PRESETS.overview.target=[window.innerWidth>=1050?-W*.082:0,0,boardZ+boardDepth*.082];
    if(festival){
      for(const k of ['stage','food','medical','crowd'])PRESETS[k].radius*=sceneScale;
      PRESETS.crowd.target[2]=STAGE.z+8*sceneScale;
    }
    objectViews.forEach(o=>{PRESETS[o.key]={target:[o.pos[0],o.pos[1]/2,o.pos[2]],radius:Math.max(18,26*o.size),theta:.25,phi:.87}});
    var view = { target: new THREE.Vector3(0, 0, 2.0), radius: 168, theta: 0.05, phi: 0.81 };
    var goal = { target: new THREE.Vector3(0, 0, 2.0), radius: 168, theta: 0.05, phi: 0.81 };
    var state = { night: false, nightFactor: 0, flow: true, labels: true, spin: false, activeRoute: null, modalOpen: false };

    function mobileFit() {
      var aspect = window.innerWidth / Math.max(1, window.innerHeight);
      if (aspect < 1.2) return clamp(1.32 / aspect, 1.05, 3.3);
      return 1;
    }
    function nearestAngle(cur, target) {
      var d = (target - cur) % TAU;
      if (d > Math.PI) d -= TAU;
      if (d < -Math.PI) d += TAU;
      return cur + d;
    }
    function setGoal(preset, opts) {
      opts = opts || {};
      var fit = mobileFit();
      var tgt = preset.target;
      goal.target.set(tgt[0], tgt[1], tgt[2]);
      goal.radius = clamp(preset.radius * (opts.noMobileFit ? 1 : fit), 9, 660);
      goal.theta = nearestAngle(view.theta, preset.theta);
      goal.phi = clamp(preset.phi, 0.09, 1.42);
    }
    function flyTo(name) {
      if(!festival && ['stage','food','medical','crowd'].includes(name))return;
      var p = PRESETS[name];
      if (!p) return;
      setGoal(p);
    }
    function rotateBy(dx, dy) {
      goal.theta -= dx * 0.0052;
      goal.phi = clamp(goal.phi - dy * 0.0046, 0.09, 1.42);
    }
    function panBy(dx, dy) {
      var k = goal.radius * 0.00125;
      var rightX = Math.cos(view.theta), rightZ = -Math.sin(view.theta);
      var fwdX = -Math.sin(view.theta), fwdZ = -Math.cos(view.theta);
      goal.target.x += (-dx * rightX + dy * fwdX) * k;
      goal.target.z += (-dx * rightZ + dy * fwdZ) * k;
      goal.target.x = clamp(goal.target.x, -76, 76);
      goal.target.z = clamp(goal.target.z, -76, 76);
    }
    function zoomBy(factor) {
      goal.radius = clamp(goal.radius * factor, 9, 660);
    }
    function stepCamera(dt) {
      if (state.spin && !state.modalOpen && !drag.active) goal.theta += dt * 0.085;
      var k = 1 - Math.exp(-dt * 8.5);
      view.target.lerp(goal.target, k);
      view.radius += (goal.radius - view.radius) * k;
      view.theta += (goal.theta - view.theta) * k;
      view.phi += (goal.phi - view.phi) * k;
      var sp = Math.sin(view.phi), cp = Math.cos(view.phi);
      camera.position.set(
        view.target.x + view.radius * sp * Math.sin(view.theta),
        view.target.y + view.radius * cp,
        view.target.z + view.radius * sp * Math.cos(view.theta)
      );
      camera.lookAt(view.target);
    }

    // 交互拖动
    var drag = { active: false, pointers: {}, mode: null, lastX: 0, lastY: 0, pinchDist: 0, pinchX: 0, pinchY: 0 };
    function stopSpin() {
      if (!state.spin) return;
      state.spin = false;
      document.getElementById('btnSpin').classList.remove('active');
    }
    canvas.addEventListener('contextmenu', function (e) { e.preventDefault(); });
    canvas.addEventListener('pointerdown', function (e) {
      canvas.setPointerCapture(e.pointerId);
      drag.pointers[e.pointerId] = { x: e.clientX, y: e.clientY, pointerType: e.pointerType, button: e.button, shift: e.shiftKey };
      var ids = Object.keys(drag.pointers);
      if (ids.length === 1) {
        drag.active = true; drag.mode = (e.pointerType === 'mouse' && (e.button === 2 || e.shiftKey)) ? 'pan' : 'rotate';
        drag.lastX = e.clientX; drag.lastY = e.clientY;
      } else if (ids.length === 2) {
        drag.mode = 'pinch'; drag.active = true;
        var a = drag.pointers[ids[0]], b = drag.pointers[ids[1]];
        drag.pinchDist = Math.hypot(a.x - b.x, a.y - b.y);
        drag.pinchX = (a.x + b.x) / 2; drag.pinchY = (a.y + b.y) / 2;
      }
      stopSpin();
      canvas.classList.add('dragging');
    });
    canvas.addEventListener('pointermove', function (e) {
      var ptr = drag.pointers[e.pointerId];
      if (!ptr) return;
      ptr.x = e.clientX; ptr.y = e.clientY;
      var ids = Object.keys(drag.pointers);
      if (ids.length === 1) {
        var dx = e.clientX - drag.lastX, dy = e.clientY - drag.lastY;
        drag.lastX = e.clientX; drag.lastY = e.clientY;
        if (drag.mode === 'pan') panBy(dx, dy); else rotateBy(dx, dy);
      } else if (ids.length === 2) {
        var a = drag.pointers[ids[0]], b = drag.pointers[ids[1]];
        var dist = Math.hypot(a.x - b.x, a.y - b.y);
        var mx = (a.x + b.x) / 2, my = (a.y + b.y) / 2;
        if (drag.pinchDist > 0) {
          zoomBy(drag.pinchDist / Math.max(dist, 10));
          var k = goal.radius * 0.00125 * 1.2;
          var rightX = Math.cos(view.theta), rightZ = -Math.sin(view.theta);
          var fwdX = -Math.sin(view.theta), fwdZ = -Math.cos(view.theta);
          var pdx = mx - drag.pinchX, pdy = my - drag.pinchY;
          goal.target.x += (-pdx * rightX + pdy * fwdX) * k;
          goal.target.z += (-pdx * rightZ + pdy * fwdZ) * k;
          goal.target.x = clamp(goal.target.x, -76, 76); goal.target.z = clamp(goal.target.z, -76, 76);
        }
        drag.pinchDist = dist; drag.pinchX = mx; drag.pinchY = my;
      }
    });
    function endPointer(e) {
      if (!drag.pointers[e.pointerId]) return;
      delete drag.pointers[e.pointerId];
      var ids = Object.keys(drag.pointers);
      if (ids.length === 0) { drag.active = false; drag.mode = null; canvas.classList.remove('dragging'); }
      else if (ids.length === 1) {
        var only = drag.pointers[ids[0]];
        drag.mode = only.pointerType === 'mouse' && only.button === 2 ? 'pan' : 'rotate';
        drag.lastX = only.x; drag.lastY = only.y;
      }
    }
    canvas.addEventListener('pointerup', endPointer);
    canvas.addEventListener('pointercancel', endPointer);
    canvas.addEventListener('lostpointercapture', function (e) { if (drag.pointers[e.pointerId]) endPointer(e); });
    canvas.addEventListener('wheel', function (e) {
      e.preventDefault();
      var delta = e.deltaMode === 1 ? e.deltaY * 16 : e.deltaY;
      zoomBy(Math.exp(clamp(delta, -240, 240) * 0.0013));
    }, { passive: false });

    /* =====================================================================
       15. HTML 标签
       ===================================================================== */
    var tags = [];
    var tagLayer = document.getElementById('tags');
    function addTag(opts) {
      var el = document.createElement('button');
      el.type = 'button';
      el.className = 'tag ' + (opts.cls || '');
      el.style.setProperty('--c', opts.color);
      el.innerHTML = '<span class="chip">' + opts.chip + '</span><span class="txt"><b>' + opts.title + '</b><small>' + opts.sub + '</small></span>';
      el.addEventListener('click', function (ev) {
        ev.stopPropagation();
        if (opts.route != null) {
          if (state.activeRoute === opts.route) { clearRouteHighlight(); flyTo('overview'); }
          else highlightRoute(opts.route, true);
        } else if (opts.focus) {
          clearRouteHighlight();
          flyTo(opts.focus);
        }
      });
      tagLayer.appendChild(el);
      var t = { el: el, anchor: new THREE.Vector3(opts.pos[0], opts.pos[1], opts.pos[2]), focus: opts.focus, route: opts.route, dim: false, dx: opts.dx || 0, dy: opts.dy || 0 };
      tags.push(t);
      return t;
    }

    if(festival){
    var tagStage = addTag({ chip: '舞', color: '#ff6b4a', title: '主舞台', sub: 'MAIN STAGE', pos: [STAGE.x, 8.45, STAGE.z + 0.2], focus: 'stage', dx: 94, dy: -2 });
    var tagCrowd = addTag({ chip: '众', color: '#f25f8c', title: '观众区', sub: 'AUDIENCE FIELD', pos: [STAGE.x, 1.0, AUDIENCE_Z_FRONT()], focus: 'crowd', cls: 'dark', dx: 6, dy: 42 });
    var tagFood = addTag({ chip: '食', color: '#e9a22b', title: '餐饮区', sub: 'FOOD COURT', pos: [FOOD_CENTER.x + 0.3, 4.35, FOOD_CENTER.z], focus: 'food', dx: -46 });
    var tagMed = addTag({ chip: '医', color: '#e5484d', title: '医疗点', sub: 'MEDICAL · FIRST AID · AED', pos: [MEDICAL_CENTER.x, 4.85, MEDICAL_CENTER.z], focus: 'medical', dx: 58 });

    }
    function AUDIENCE_Z_FRONT(){return STAGE.z+12*sceneScale}
    objectViews.forEach((o,i)=>{
      if(!o.name)return;
      addTag({chip:String(i+1),color:o.color,title:esc(o.name),sub:'',pos:o.pos,focus:o.key});
      const b=document.createElement('button');b.className='loc';b.dataset.focus=o.key;
      b.innerHTML='<i class="dot"></i><span><b>'+esc(o.name)+'</b></span>';
      b.firstChild.style.setProperty('--c',o.color);document.getElementById('locList').appendChild(b);
    });
    var gateTags = [];
    routes.forEach(function (r, i) {
      var gw = r.def.gateWorld;
      var offX = 0;
      var offY = 0;
      var gt = addTag({ chip: r.def.id, color: r.def.color, title:'入口 '+r.def.id, sub:'GATE '+r.def.id, pos: [gw.x, 4.45, gw.z], route: i, cls: 'entrance', dx: offX, dy: offY });
      gateTags.push(gt);
    });

    var projV = new THREE.Vector3();
    function updateTags() {
      var occupied=[];var offScale = clamp(window.innerWidth / 1440, 0.45, 1);
      for (var i = 0; i < tags.length; i++) {
        var t = tags[i];
        projV.copy(t.anchor).project(camera);
        var onScreen = projV.z > -1 && projV.z < 1 && projV.x > -1.08 && projV.x < 1.08 && projV.y > -1.06 && projV.y < 1.08;
        if (!onScreen) { t.el.style.opacity = '0'; t.el.style.pointerEvents = 'none'; continue; }
        var sx = (projV.x * 0.5 + 0.5) * window.innerWidth + t.dx * offScale;
        var sy = (-projV.y * 0.5 + 0.5) * window.innerHeight + t.dy * offScale;
        const tw=t.el.offsetWidth/2,th=t.el.offsetHeight+3;
        if(window.innerWidth>1100&&sx-tw<326&&sy>120&&sy<panel.offsetHeight+170)sx=330+tw;
        sx=clamp(sx,tw+3,window.innerWidth-tw-3);
        const positions=[0,-th,th,-th*2,th*2];
        const shift=positions.find(d=>sy+d>th+64&&sy+d<window.innerHeight-12&&
          !occupied.some(a=>Math.abs(a.x-sx)<tw+a.w+2&&Math.abs(a.y-(sy+d))<Math.max(th,a.h)-1));
        if(shift===undefined){t.el.style.opacity='0';t.el.style.pointerEvents='none';continue}
        sy+=shift;occupied.push({x:sx,y:sy,w:tw,h:th});
        t.el.style.transform = 'translate3d(' + sx.toFixed(1) + 'px,' + (sy - 9).toFixed(1) + 'px,0) translate(-50%,-100%)';
        t.el.style.opacity = '1';
        t.el.style.pointerEvents = state.labels && !state.modalOpen ? 'auto' : 'none';
        if (t.route != null) {
          var isDim = state.activeRoute != null && state.activeRoute !== t.route;
          t.el.classList.toggle('dim', isDim);
        }
      }
    }

    /* =====================================================================
       16. UI 构建与事件
       ===================================================================== */
    var routeListEl = document.getElementById('routeList');
    var routeButtons = [];
    routes.forEach(function (r) {
      var btn = document.createElement('button');
      btn.type = 'button'; btn.className = 'route'; btn.style.setProperty('--c', r.def.color);

      const status=M_PER_UNIT?'约 '+Math.round(r.meters)+' m · 约 '+r.minutes+' 分钟':'示意路线 · 点击聚焦';
      btn.innerHTML='<span class="rbadge">'+r.def.id+'</span><span class="rmeta"><b>'+r.def.title+'</b><small class="rsub">'+r.def.sub+'</small><small class="rstats">'+status+'</small></span><span class="rarrow">→</span>';
      btn.addEventListener('click', function () {
        if (state.activeRoute === r.index) {
          clearRouteHighlight();
          flyTo('overview');
        } else {
          highlightRoute(r.index, true);
        }
      });
      routeListEl.appendChild(btn);
      routeButtons.push(btn);
    });

    function highlightRoute(index, focus) {
      state.activeRoute = index;
      routeButtons.forEach(function (b, i) { b.classList.toggle('active', i === index); });
      applyRouteHighlight();
      if (focus) {
        var def = ROUTE_DEFS[index];
        var v = def.view;
        var fit = mobileFit();
        goal.target.set(v.target[0], v.target[1], v.target[2]);
        goal.radius = clamp(v.radius * fit, 18, 380);
        goal.theta = nearestAngle(view.theta, v.theta);
        goal.phi = v.phi;
      }
    }
    function clearRouteHighlight() {
      state.activeRoute = null;
      routeButtons.forEach(function (b) { b.classList.remove('active'); });
      applyRouteHighlight();
    }

    // 快速定位
    var locButtons = Array.prototype.slice.call(document.querySelectorAll('.loc'));
    locButtons.forEach(function (btn) {
      btn.addEventListener('click', function () {
        var key = btn.getAttribute('data-focus');
        clearRouteHighlight();
        flyTo(key === 'overview' ? 'overview' : key);
        closePanelOnMobile();
      });
    });

    var btnNight = document.getElementById('btnNight');
    var btnFlow = document.getElementById('btnFlow');
    var btnLabels = document.getElementById('btnLabels');
    var btnSpin = document.getElementById('btnSpin');
    var btnPlan = document.getElementById('btnPlan');
    var btnInfo = document.getElementById('btnInfo');
    var btnHome = document.getElementById('btnHome');
    var zoomIn = document.getElementById('zoomIn');
    var zoomOut = document.getElementById('zoomOut');
    var panel = document.getElementById('panel');
    var panelToggle = document.getElementById('panelToggle');
    var panelClose = document.getElementById('panelClose');

    function setNight(on) {
      state.night = !!on;
      document.body.classList.toggle('night', state.night);
      btnNight.classList.toggle('active', state.night);
      btnNight.querySelector('.ico').textContent = state.night ? '☀' : '☾';
      btnNight.querySelector('.lbl').textContent = state.night ? '日间模式' : '夜间模式';
      var meta = document.querySelector('meta[name="theme-color"]');
      if (meta) meta.setAttribute('content', state.night ? '#0c1430' : '#dbe8df');
    }
    function setFlow(on) {
      state.flow = !!on;
      btnFlow.classList.toggle('active', state.flow);
      applyRouteHighlight();
    }
    function setLabels(on) {
      state.labels = !!on;
      document.body.classList.toggle('hide-tags', !state.labels);
      btnLabels.classList.toggle('active', state.labels);
    }
    function setSpin(on) {
      state.spin = !!on;
      btnSpin.classList.toggle('active', state.spin);
    }
    btnNight.addEventListener('click', function () { setNight(!state.night); });
    btnFlow.addEventListener('click', function () { setFlow(!state.flow); });
    btnLabels.addEventListener('click', function () { setLabels(!state.labels); });
    btnSpin.addEventListener('click', function () { setSpin(!state.spin); });
    btnHome.addEventListener('click', function () { clearRouteHighlight(); flyTo('overview'); });
    zoomIn.addEventListener('click', function () { zoomBy(0.82); });
    zoomOut.addEventListener('click', function () { zoomBy(1 / 0.82); });

    function closePanelOnMobile() {
      panel.classList.remove('open');
      panelToggle.setAttribute('aria-expanded', 'false');
    }
    panelToggle.addEventListener('click', function () {
      var open = panel.classList.toggle('open');
      panelToggle.setAttribute('aria-expanded', open ? 'true' : 'false');
    });
    panelClose.addEventListener('click', closePanelOnMobile);

    /* 弹窗 */
    var modal = document.getElementById('modal');
    var modalBody = document.getElementById('modalBody');
    var modalClose = document.getElementById('modalClose');
    var modalCard = modal.querySelector('.modal-card');
    function openModal(html) {
      modalBody.innerHTML = html;
      modal.hidden = false;
      state.modalOpen = true;
      modalBody.scrollTop = 0;
      if (modalCard) modalCard.scrollTop = 0;
      closePanelOnMobile();
    }
    function closeModal() { modal.hidden = true; state.modalOpen = false; modalBody.innerHTML = ''; }
    modalClose.addEventListener('click', closeModal);
    modal.addEventListener('click', function (e) { if (e.target === modal) closeModal(); });


        function planHTML(){
      return '<div class="editor"><h2>原图对照</h2><div class="plan-wrap"><img src="'+window.__PLAN_REF__+'" alt="输入平面图"></div><p>模型按图上相对位置布置，保留图片方向。建筑高度、装饰、流线均为概念示意。</p></div>';
    }
    function infoHTML(){
      return '<div class="editor"><h2>调整布局</h2><p>选中设施或入口，点击图上新位置。另存后打开新文件查看，原文件保持不变。</p><div id="layoutMap"><img alt="原图" src="'+window.__PLAN_REF__+'"></div><select id="editItem" aria-label="调整对象"></select><button id="saveDesign">另存沙盘</button><p id="editHint">模型与动线是展示方案。颜色识别可能有误，请核对落点，勿用于实际导航或安全规划。</p></div>';
    }
    btnInfo.addEventListener('click',()=>setTimeout(()=>{
      const map=document.getElementById('layoutMap'),pick=document.getElementById('editItem');if(!map)return;
      map.style.maxWidth='min(100%, '+(56*cfg.w/cfg.h)+'vh)';map.style.margin='auto';
      const spec=JSON.parse(JSON.stringify(cfg)),L=spec.layout,entries=[];
      L.objects=JSON.parse(JSON.stringify(model.objects));
      const row=(name,owner,key,initial)=>{
        owner[key]=initial.slice();
        const t=document.createElement('i');t.textContent=name;map.appendChild(t);
        const locate=()=>{t.style.left=owner[key][0]*100+'%';t.style.top=owner[key][1]*100+'%'};
        pick.add(new Option(name,entries.length));
        entries.push({t,owner,key,locate});locate();
      };
      if(festival){row('主舞台',L,'stage',model.stage);row('餐饮区',L,'food',model.food);row('医疗点',L,'medical',model.medical)}
      if(L.paths){L.paths.forEach((path,i)=>path.forEach((q,j)=>row('线 '+(i+1)+' · '+(j+1),path,j,q)))}
      else {L.gates=model.paths.map(path=>path[0].slice());L.gates.forEach((p,i)=>row('入口 '+String.fromCharCode(65+i),L.gates,i,p))}
      L.objects.forEach((o,i)=>row(o.name||'构件 '+(i+1),o,'at',o.at));
      const addPoint=()=>{const obj={name:'标记 '+(1+L.objects.length),type:'flag',at:[.5,.5]};L.objects.push(obj);row(obj.name,obj,'at',obj.at);pick.selectedIndex=entries.length-1};
      if(!entries.length)addPoint();
      const button=document.createElement('button');button.textContent='加标记';pick.after(button);
      button.onclick=()=>{if(L.objects.length<96){addPoint();pick.onchange()}};
      pick.onchange=()=>entries.forEach((e,i)=>e.t.style.background=pick.selectedIndex===i?'#e05b36':'#16473e');pick.onchange();
      map.onclick=e=>{
        const a=entries[pick.selectedIndex],b=map.getBoundingClientRect();
        a.owner[a.key]=[clamp((e.clientX-b.left)/b.width,0,1),clamp((e.clientY-b.top)/b.height,0,1)];a.locate();
      };
      document.getElementById('saveDesign').onclick=()=>{
        const payload=btoa(Array.from(new TextEncoder().encode(JSON.stringify(spec)),c=>String.fromCharCode(c)).join(''));
        const html=seedHTML.replace('window.CT3_CONFIG="'+window.CT3_CONFIG+'"','window.CT3_CONFIG="'+payload+'"');
        const a=document.createElement('a');a.download='Concept-edited.html';
        a.href=URL.createObjectURL(new Blob([html],{type:'text/html;charset=utf-8'}));a.click();setTimeout(()=>URL.revokeObjectURL(a.href),15000);
      };
    },0));

    btnPlan.addEventListener('click', function () { openModal(planHTML()); });
    btnInfo.addEventListener('click', function () { openModal(infoHTML()); });

    window.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') {
        if (!modal.hidden) closeModal(); else { clearRouteHighlight(); closePanelOnMobile(); }
        return;
      }
      if (!modal.hidden) return;
      var k = e.key.toLowerCase();
      if (k === 'r') { clearRouteHighlight(); flyTo('overview'); }
      else if (k === 'n') setNight(!state.night);
      else if (k === 'f') setFlow(!state.flow);
      else if (k === 'l') setLabels(!state.labels);
      else if (k === ' ') { e.preventDefault(); setFlow(!state.flow); }
      else if (k === '1') { clearRouteHighlight(); flyTo('overview'); }
      else if (festival && k === '2') { clearRouteHighlight(); flyTo('stage'); }
      else if (k === '3') { clearRouteHighlight(); flyTo('crowd'); }
      else if (k === '4') { clearRouteHighlight(); flyTo('food'); }
      else if (k === '5') { clearRouteHighlight(); flyTo('medical'); }
    });

    /* =====================================================================
       17. 夜间模式、动态更新与渲染循环
       ===================================================================== */
    var compassRot = document.getElementById('compassRot');
    var lastCrowdT = -1, lastLedDraw = -1;
    var clock = new THREE.Clock();
    var elp = 0;
    function updateNight(dt, t) {
      var target = state.night ? 1 : 0;
      state.nightFactor += (target - state.nightFactor) * (1 - Math.exp(-dt * 3.4));
      if (Math.abs(target - state.nightFactor) < 0.001) state.nightFactor = target;
      var f = state.nightFactor;
      // 白天/夜间灯光过渡
      sun.intensity = lerp(2.85, 0.86, f);
      sun.color.copy(DAY_SUN).lerp(NIGHT_SUN, f);
      hemi.intensity = lerp(1.05, 0.78, f);
      hemi.color.copy(DAY_SKY).lerp(NIGHT_SKY, f);
      hemi.groundColor.copy(DAY_GROUND).lerp(NIGHT_GROUND, f);
      renderer.toneMappingExposure = lerp(1.02, 1.10, f);
      // 舞台光束
      var beamGroupOn = f > 0.015;
      for (var i = 0; i < beams.length; i++) {
        var b = beams[i];
        b.mat.uniforms.uOpacity.value = f * 0.23;
        b.pivot.visible = beamGroupOn;
        var d = b.pivot.userData;
        b.pivot.rotation.z = Math.sin(t * d.speed + d.phase) * 0.34;
        b.pivot.rotation.x = Math.sin(t * d.speed * 0.63 + d.phase * 1.7) * 0.10;
        b.beam.rotation.x = d.baseX;
      }
      // 舞台染色灯
      var pl = [f * 180, f * 160, f * 90];
      for (var p = 0; p < stagePointLights.length; p++) stagePointLights[p].intensity = pl[p];
      // 手机灯、路灯、警闪
      if (phoneMesh) { phoneMesh.visible = f > 0.015; phoneMat.opacity = f * 0.96; }
      lampGroup.visible = f > 0.015;
      if (beaconMat) {
        var pulse = 0.55 + 0.45 * Math.max(0, Math.sin(t * 4.2));
        beaconMesh.scale.setScalar(1 + 0.38 * pulse * (0.3 + 0.7 * f));
        beaconMat.color.setRGB(1.0, 0.20 + 0.1 * pulse, 0.22 + 0.08 * pulse);
      }
      if (stringBulbMat) stringBulbMat.color.setRGB(1.0, 0.86 + 0.06 * Math.sin(t * 2.2), 0.58 + 0.10 * f);
    }

    function updateDynamic(t, dt) {
      // LED 刷新（约 8 fps）
      if (festival && t - lastLedDraw > 0.115) { drawLED(t); lastLedDraw = t; }
      // 人流箭头
      if (state.flow) { flowTime += dt; updateFlowArrows(); }
      // 观众起伏（约 30 fps）
      if (festival && t - lastCrowdT > 0.062) {
        lastCrowdT = t;
        updateCrowd(t);
      }
      // 入口地环呼吸
      for (var ri = 0; ri < routes.length; ri++) {
        var rd = routes[ri];
        if (rd.def.entryRing) {
          var s = 1 + 0.08 * Math.sin(t * 2.6 + ri * 1.8);
          rd.def.entryRing.scale.set(s, s, 1);
        }
        if (rd.def.gateRing) {
          var s2 = 1 + 0.025 * Math.sin(t * 2.0 + ri);
          rd.def.gateRing.scale.set(s2, s2, 1);
        }
      }
      // 指北针
      if (compassRot) compassRot.style.transform = 'rotate(' + view.theta.toFixed(4) + 'rad)';
    }

    function animate() {
      requestAnimationFrame(animate);
      if(document.hidden || (state.modalOpen&&state.started))return;
      if(animate.prev && performance.now()-animate.prev<24)return;
      animate.prev=performance.now();
      var dt = Math.min(clock.getDelta(), 0.08);
      elp += dt;
      stepCamera(dt);
      updateNight(dt, elp);
      updateDynamic(elp, dt);
      updateTags();
      renderer.render(scene, camera);
      if (!state.started) {
        state.started = true;
        requestAnimationFrame(function () {
          requestAnimationFrame(function () {
            document.body.classList.add('ready');
            setTimeout(function () { if (loaderEl) loaderEl.classList.add('done'); }, 950);
          });
        });
      }
    }

    // Batch static opaque box parts by material. Lights, transparent meshes,
    // animated objects and signage keep their individual transforms.
    function batchBoxes(){
      const bins=new Map(),unit=new THREE.BoxGeometry(1,1,1);
      scene.updateMatrixWorld(true);
      scene.traverse(o=>{
        if(!o.isMesh||o.isInstancedMesh||o.geometry.type!=='BoxGeometry'||o.material.transparent||
           Array.isArray(o.material)||o.material.map||o.material===beaconMat||o.material===stringBulbMat||
           !o.material.isMeshStandardMaterial||!o.visible||o.geometry.attributes.position.count!==24)return;
        const key=[o.material.color.getHex(),o.material.roughness,o.material.metalness,
          o.material.emissive.getHex(),o.castShadow,o.receiveShadow].join(':');
        if(!bins.has(key))bins.set(key,[]);bins.get(key).push(o);
      });
      for(const nodes of bins.values()){
        if(nodes.length<3)continue;
        const first=nodes[0],batch=new THREE.InstancedMesh(unit,first.material,nodes.length);
        batch.castShadow=first.castShadow;batch.receiveShadow=first.receiveShadow;
        nodes.forEach((o,i)=>{
          const p=o.geometry.parameters;
          batch.setMatrixAt(i,o.matrixWorld.clone().scale(new THREE.Vector3(p.width,p.height,p.depth)));
          o.removeFromParent();
        });scene.add(batch);
      }
    }
    batchBoxes();
    // 初始视角
    view.target.set(PRESETS.overview.target[0], PRESETS.overview.target[1], PRESETS.overview.target[2]);
    goal.target.copy(view.target);
    view.radius = goal.radius = PRESETS.overview.radius * mobileFit();
    view.phi = goal.phi = PRESETS.overview.phi;
    view.theta = goal.theta = PRESETS.overview.theta;
    applyRouteHighlight();
    setFlow(true);
    setNight(false);
    updateCrowd(0);
    window.__SANDBOX__ = { scene: scene, camera: camera, renderer: renderer, state: state, routes: routes, model:model,treeCount: treeList.length, crowdCount: crowd.length };
    animate();
  }
})();
