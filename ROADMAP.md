# ROADMAP.md — 《雨夜基地防线》5 阶段总完成计划与资产指南

本文件记录当前与后续开发总路线图，供开发者与 Antigravity 实时对照进度。

## 阶段总览

- [x] **基线已完成**：Godot 4.8 (.NET) + .NET 10.0 环境就绪、60Hz 零 Godot 依赖内核、搜刮/建家/`FlowField`/工作台/昼夜尸潮/存档、15 项单测与实机截屏验收。
- [x] **阶段 A（已完成，2026-12-26）：口径对齐与战斗爽感升级**
  - 全面对齐 [01](file:///c:/Users/84843/Desktop/ARCHITECTURE/01_gdd_gameplay_and_systems.md) / [02](file:///c:/Users/84843/Desktop/ARCHITECTURE/02_animation_and_action_spec.md) / [03](file:///c:/Users/84843/Desktop/ARCHITECTURE/03_art_style_and_model_catalog.md) / [04](file:///c:/Users/84843/Desktop/ARCHITECTURE/04_ui_audio_and_data_schema.md)：
    - 三材料（`scrap` 废金属 / `parts` 精密零件 / `electronics` 电子元件）
    - 新增 `Data/zombies.json`、`silenced_pistol`、`barbed_wire` 铁丝网（-55% 减速+流血）、`searchlight` 探照灯（范围暴击加成）、`generator_core` 发电机电力联动（断电关灯停炮台）
    - `Space` 战术翻滚（无敌帧）、右键专注瞄准（ADS 收窄散布）、`Q` 燃烧瓶、`E` 诱饵、`G` 医疗包、`U` 工作台、`B` 建造、`F` 搜刮/维修、`T` 提前迎战
    - 工作台 3 条火力词条（`穿甲弹` / `燃烧弹头` / `震荡弹`）
    - 5 项打击感（白闪、击退、28ms 微顿帧、曳光+抛壳、伤害飘字）与 4 路 `AudioBus` 音效框架
- [x] **阶段 B（已完成，2026-12-26）：首批真模型 + 骨骼动画 + Kenney 音效接入**
  - *已解包导入 `Zombie Apocalypse Kit`、`Ultimate Gun Pack`、`Universal Animation Library 1 & 2`、`Kenney Impact Sounds` & `Kenney UI Audio`（共 270 个原始资产 / 740 个 Godot 导入缓存）并完成实机截屏验收*
- [x] **阶段 C（已完成，2026-12-26）：NPC 生态与世界演化（Task 5）**
  - 18 人幸存者池、白天限时无线电求救光柱与方向倒计时、顶部幸存者实时追踪、`N` 键岗位面板（警戒/维修/医疗）、跨日衰减尸变精英池与掉落、基地感染度预警与抗生素救治、`SaveSystem` v3 持久化
- [x] **阶段 D（已完成，2026-12-26）：4 阶段特感 + `InfluenceMap` 火力绕后 + 血月大潮（Task 6）**
  - 破门巨尸 / 尖啸者（召唤跑尸+紫色声波环）/ 吐酸者（腐蚀酸液池伤人伤建筑）/ 敏捷潜行者（`InfluenceMap` EMA 慢衰减 + 1.75s 路径承诺与滞回防振荡绕后）、4 阶段威胁演化、Day 3/6/9/12 血月猩红氛围与红框 HUD、特感分色头顶标识
- [x] **阶段 E（已完成，2026-12-27）：街区真模型替换 + 200+ 骨骼 LOD + 独立导出准备**
  - 精准提取并导入第 2 批 4 大 CC0 资产包（`Downtown City MegaKit` / `Cyberpunk Game Kit` / `Survival Pack` / `Ultimate House Interior Pack`，共 40 文件 / `46.51 MB`，零 `.blend`）；接入双联炮台/赛博发电机/工作台/防爆门/外围砖墙城市大楼与霓虹灯牌；实现 3 级骨骼距离 LOD（`<20m` 全帧率上限 60 / `20–35m` 12.5Hz 降频 / `>35m` 冻结省耗）；升级燃烧瓶火花粒子、柔化酸液持续掉血白闪；新增 220 丧尸压力测试与 `export_presets.cfg`（Windows x86_64）导出预设
- [x] **阶段 F（已完成，2026-12-27）：都市模式·6 栋可进屋建筑与室内家具搜刮系统**
  - 精准提取并导入 `Ultimate House Interior Pack` 24 个室内家具 `.fbx` 与 `Downtown City MegaKit` 5 个街头道具 `.gltf`（零 `.blend`）；构建 6 栋带真实门洞、主题地板、暖色室内灯、家具陈设与潜伏丧尸的可进入建筑（居民公寓 A/B、社区诊所、街角便利店、五金汽修店、街区警务亭）；实现斜 45° **进屋屋顶自动隐藏（Roof Cutaway）**；新增 7 套家具差异化掉落表（衣柜/五斗柜/冰箱/货架/医药柜高掉医疗与抗生素/工具柜/警用装备柜）与 `[F] 翻找 <家具>` 交互；补齐斑马线/花坛/井盖/防撞柱街景
- [x] **阶段 G（已完成，2026-12-27）：`120×120` 僵毁式程序化大都市 + 大型多房间住宅 + 战术小地图**
  - 新增 `UrbanCityGenerator.cs` 构建 `180m × 180m`（面积 3.5×）主干道/次干道城市路网，生成 **10 栋大型多房间建筑**（面积 `272–297 m²`，含大型超市/综合医院/警察局/汽修五金仓库 + 6 栋 4 房独栋住宅，全部双出口防死胡同 + 室内隔墙与子房间门洞）；50 个可翻找家具容器 100% 通过 `FlowField` 连通性验证；接入 2 盏动态池化室内灯、子房间异色地板、左上角战术小地图 `MinimapPanel.cs`、跟随玩家雨幕与更广镜头缩放（`MaxZoom=48m`），稳锁 **60 FPS**
- [x] **阶段 H（已完成，2026-12-27）：`384×384` 分块流式真城市（`urban_metro_384`）+ 5 大城区 + 全城大地图**
  - 新增 `MetroCityGenerator.cs` 生成 **`576m × 576m`**（面积为 `120×120` 的 **10.24 倍**）真城市：5 大风车式无重叠功能分区（市中心核心商圈 / 北城住宅社区 / 东城医疗市政区 / 南城工业物流区 / 西城老街生活区）、**89 栋可进屋多房间建筑**、**428 处可搜刮家具/物资点**；新增 `CityChunkStreamer.cs`（`32×32` 区块流式加载/卸载）、局部窗口 `FlowField`（`WindowRadius=56`）、稀疏 `InfluenceMap`、虚拟分区室内伏击刷怪、左上角跟随局部雷达 + **`[M]` 键全城战术大地图 `FullCityMapPanel.cs`**
- [x] **阶段 H 实机整改（已完成，2026-12-28）：P0 性能/光照合批 + `0.25m` 薄墙与家具碰撞 + 48° 等轴视角 + UI 打磨**
  - `CityChunkStreamer` 收紧至 `3×3` 块（`25 -> 9` 块）、`UrbanInteriorLayer` 按 `65m/76m` 半径流式（`17 -> 5` 栋）且 `46m` 家具显隐裁切、`ModelRegistry` 缓存湿润材质、全工程仅保留主方向光 `1` 个阴影光源、内圈 `4` 盏路灯发光（`draw_calls=206`、稳锁 **60 FPS**）；新增 `InteriorCollisionHelper.cs` 实现 `0.25m` 薄墙（南/东/内隔墙进屋半透明 Cutaway）+ 全大型家具碰撞 + 人体比例校准（`Data/assets.json`）；相机调为经典 `48°` 俯仰 / `45°` 方位 / `32°` FOV；移除常驻粗黄圆圈改为 `4m` 柔和交互高亮，长段快捷键默认折叠（`[H]` 展开/收起）；`52/52` 单测通过
- [x] **阶段 I（已完成，2026-12-28）：《僵尸毁灭工程》风格建筑建模深化 + 3 轮×12 图实机 QA**
  - 新增 `PzBuildingDetails.cs`：带框冷暖透光窗户、门框过梁、屋顶女儿墙/HVAC、住宅草坪+`1.04m`木栅栏+步道、商超停车位白线、工业黄黑边装卸坪；5 类建筑主题墙体材质与室内干燥哑光材质分流；补登 `prop_bath_sink`/`prop_bed_bunk`；确定性横纵黄虚线 + 四向平行斑马线；完成 **3 轮 × 12 张 = 36 张实机截图巡检与迭代修复**（详情见 `pz_visual_qa_log.md`），稳锁 **60 FPS（16.66 mspf）**

## 开发者操作指引（极简）

将下载的 `.zip` 压缩包原封不动放入 `Assets/Downloads/` 即可，无需手动重命名或改代码，完成后告知 Antigravity 自动解压、校验并归位。

### 第 1 批（解锁阶段 B，最优先）
1. **角色 / NPC / 丧尸 / 废车**：Quaternius *Zombie Apocalypse Kit* → `https://quaternius.com/packs/zombieapocalypsekit.html`
2. **40 把风格统一枪械**：Quaternius *Ultimate Guns Pack* → `https://quaternius.com/packs/ultimategun.html`
3. **通用战斗/移动动作库（120+/130+）**：Quaternius *Universal Animation Library 1 & 2*（优先选 Godot / No Root Motion `.glb` 版）
4. **打击与 UI 音效**：Kenney *Impact Sounds* & *UI Audio*

### 第 2 批（阶段 E 使用，可随时补）
1. Quaternius *Downtown City MegaKit*
2. Quaternius *Survival Pack*
3. Quaternius *Cyberpunk Game Kit*（炮台/发光工业件）
4. Quaternius *Ultimate House Interior Pack*
