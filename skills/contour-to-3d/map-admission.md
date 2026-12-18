# 生成前先检查地图

适用于此预览版的完整版和轻量版。收到新任务时先确认预期和最近观察尺度，再针对目标收图，已明确的条件可直接沿用。先由有看图能力的 Agent 对原图核验。只收到无法看清的截图、没有依据的地形示意图或来源不明的贴图时，列出缺项，提供标定入口，不得填写虚构的检查数值。不能看图时让用户提供测量依据，保留 REVIEW。

1. 确认原图、裁切范围、图例、北向和单位。拍照存在透视变形时须先校正。确认 DEM、影像与水体覆盖同一范围。有像素坐标的标注要落在地物上。
2. 比例依据必须来自配准数据、明确标尺或可靠控制距离。已配准地图记录坐标系及范围或原始精度。手工测量须在横纵方向分别核对至少一条不短于 50 像素的已知距离，和项目推算的距离差不得超过 3%。一条标尺图可在校正形变并取得独立纵向依据后复核。
3. 先将高程转为米。DEM 必须有可核对来源，提供实测有效像素比例，低于 95% 先补齐或裁切。影像亮度、坡面阴影、卫星图、建筑地图本身都不能作高程。线图至少需要三个不同的已标定高度，核对顺序与间距、断线串线、立交和湖海。按标高线估出来的是插值地形。水体逐一核实标高和掩膜。以上阈值是预览版的保守规则，尚未针对全部地图类型标定。
4. 在本技能目录执行以下命令。将结果中的 input_sha256 原样复制进独立的 review.json，按下方字段完成证据记录。输入内容改变后重新核查。没有依据不得自动全填 true。
   ```powershell
   & .\map-check.exe -Project 'D:\Map\project.json'
   & .\map-check.exe -Project 'D:\Map\project.json' -Review 'D:\Map\review.json' -Build -OutputDirectory 'D:\Map\new-result'
   ```
5. 准入工具会实际验证输入文件、哈希、尺寸、基本格式、线值和核验字段，不会替 Agent 核实图例、来源真伪、标尺读数、有效率或影像是否真的对齐。发现证据冲突时即使检查结果为 PASS 也须停止。生成后对照原图复验，确认交互正常。检查和构建通过自带 map-check.exe 完成，命令可直接由 Agent 进程调用。自带工具只会调用旁边的 terrain.exe。无需更改系统执行策略。如果客户端不能运行入口，报告未完成检查。

## 核查字段

```json
{
  "input_sha256": {},
  "goal": {
    "confirmed": false, "evidence": "", "purpose": "",
    "detail": "", "detail_checked": false, "required_layers": []
  },
  "references": {}, "overlay_references": [], "unresolved_conflicts": false,
  "site_check": {"footprints": false, "water": false, "roads": false, "method": ""},
  "transport_verified": false, "transport_evidence": "",
  "north_up": false, "rectified": false, "aligned": false,
  "legend_checked": false, "water_checked": false, "elevation_checked": false,
  "elevation_unit": "m", "elevation_evidence": "",
  "valid_fraction": null, "scale_method": "georeferenced", "scale_evidence": "",
  "check_distances": [],
  "overlay_verified": false, "registration_error_px": null,
  "road_origin": "", "road_evidence": "",
  "building_origin": "", "building_evidence": "", "typical_short_side_px": null
}
```

- goal 的 purpose 写用途，evidence 简要记录用户目标的依据。确认后再设 confirmed。detail 取 overview、district 或 building。后两者须检查近看分辨率，写入 detail_checked。required_layers 只放用户要求的图层名，可用 terrain、labels、roads、buildings、water、route、airport、runway、station、rail。单体级还须提供 position_tolerance_m、verified_error_m 及 accuracy_source。若要求真实建筑形状、高度和立面，设 requires_exact_models，预制件达不到该要求，应暂停并说明。
- 输出 ASK_GOAL 时先确认需求，ASK_FOR_MAPS 时指出受影响区域、缺失证据和可接受的替代图。任何缺失或冲突先处理再构建。只有用户接受后才能调整目标。辅助图、建筑与路网的具体字段见 [配准与图层](multi-map.md)。
- 无水体也要检查图例后确认。仅 DEM 需要 valid_fraction。scale_method 可用 georeferenced、measured，或仅用于明确标记的 synthetic 示例。手动量距 check_distances 每条含 axis（x 或 y）、pixels、metres。文件路径相对于项目目录。
- 附加图层分别核验，默认 OFF。启用必须提供对应来源，且在至少三个分散地标人工复核，最大偏差不超过 2 个原图像素。原生几何用 source_vectors，已复核的人工描线用 reviewed_trace。单栋描线要求代表性短边至少 8 像素。只有房区色块时最多标为示意，未经确认不自动铺房。用真实路网或已核实的描线，不可用规则网格补路。
- 预览版使用随包工具准入。直接调用原生程序将绕过该检查。地形通过不代表所有附加图层可用。视觉核验由有看图能力的 Agent 或人工完成，检查工具核对数据、声明和文件指纹。默认压缩网页显示纹理并无损压缩高程和几何。需要保留原有显示纹理时使用 -KeepTextures，原始 DEM、输入图片和 GLB 不修改。
- 水面沿用项目中的 water 数组，每项包括 mask 和 level_m。仅有通行约束时也可单独用项目字段 route_mask 提供同尺寸二值 PNG，白色表示水域，黑色表示陆地，禁止透明像素。不得同时填写两种水域方案。完全无水且经过核验的图可在 review.json 中声明 no_water_in_extent 为 true，仅允许车辆。缺证据时禁用路线。路径按水体栅格和地表网格筛查，像素以下的水道、桥梁、堤岸、植被或建筑引起的高程偏差可能影响结果。不能用于实际通行决策。
- 地图上存在足够证据时提取设施，项目字段 transport 指向同目录内的 JSON 文件。优先使用来源矢量，或核对地物轮廓与标识后描线。按已裁切地图左上原点归一化至 0 至 1，右为 u 正向，下为 v 正向。填写 review.json 的 overlay_verified、transport_verified、registration_error_px（不超过 2）及 transport_evidence 说明来源、校验点和方法。证据不足则不放置。不要用模型猜测道路或把相邻滑行道当成跑道。核对建成状态，只保留铁路主线可见段。自动设施在生成的网页可见，基础地形 GLB 不嵌入演示图层。

```json
{"locations":[],"runways":[],"rail":[]}
```

- locations 每项包括 id（airport、tower 或 station）和 uv 坐标。heading 可选，相对正右顺时针，单位为度。自动机场使用核实的航站楼位置，塔台另列 tower，跑道的 a、b 是端点，width 是米数，缺乏证据的组件留空。rail 为坐标对折线数组。手动机场属于示意预制件，应与核实的位置区分。
- 有路网时须按 [道路验收](multi-map.md#道路验收) 复测。检查工具、地名、缩放、标记和另存后重开。未检出设施、缺少水域证据或无法测试时须在交付中说明。纯地形 GLB 不含网页交互图层。

## 工程字段

下列为有地理参考的 DEM 工程字段示意，尺寸、角度、名称、文件名与地标必须按实际数据填写。将它们和所需的几何、配准字段放在同一个 project.json 中。不要把样例数字当作核验结果。

~~~json
{
  "title": "中文地名", "subtitle": "当地名称",
  "texture": "base.png", "dem": "height.npy", "size_m": [1500, 1000],
  "native_grid": true, "exaggeration": 1,
  "style": 1, "azimuth": 0, "tilt": 35, "interval_m": 50,
  "labels": [{"name": "中文名", "local": "当地名称", "xy": [240, 320]}],
  "sources": [{"label": "数据集与提供者", "url": "https://example.org/replace-with-source"}]
}
~~~

- style 用整数，0 为原图，1 为分层设色，2 为等高线。azimuth 为方位角，0 从南朝北看，180 取相反方向。tilt 为相对水平面的仰角。用 1 倍高程判断坡度和遮挡。xy 使用主图从左上角起算的像素坐标，勿直接填经纬度、地图米坐标或辅助图像素。
- sources 首项写主图来源，另列实测高程、路网、辅助图与著作权说明。feature_source.label 写矢量来源的简明署名，完整明细另写入 sources。不要照搬别的案例的署名。无公开链接时如实记录本地来历。
- 检查和生成用以上两条命令即可。PowerShell 从工作区执行时可将入口换成项目实际安装位置的完整路径，输出目录取尚不存在的路径。预检输出中的 input_sha256 为整个对象，原样写进 review.json。已提供的目标与资料齐全时不再额外询问。DSH 的项目沙盒可能限制写到其他项目或桌面。优先使用 project.json 同目录下未占用的输出文件夹。遇到权限报错不要修改文件夹权限或系统限制，告知使用者当前可写的项目位置。
- 网页中高程按浮点位模式做可逆压缩，色表可无损保存等高线通道。渲染器在慢设备连续操作时可暂时降低绘制分辨率，停下恢复该设备静止时的画质。软件模式可能抽稀显示网格，测量和比对仍参考原始资料与 height.npy。
