# ARCHITECTURE.md — 雨夜基地防线（Godot 4 + C# / Antigravity 架构宪章）

本文件是整个项目的最高架构与协作规范。**Antigravity 在执行任何编码、重构或调试任务前，必须先通读并严格遵守本规范。**

## 1. 项目定位与核心玩法循环

- **游戏类型**：斜 45° 俯视角 3D 生存防御射击（类《僵尸毁灭工程》氛围 + 强射击爽感 + 基地建造 + NPC 协防 + 定时丧尸潮）。
- **核心循环**：
  1. **白天搜刮与备战（倒计时）**：玩家在城市街区清理零散丧尸、搜刮物资箱（建材、弹药、武器配件、医疗包）、营救发出求救信号的野外 NPC；返回基地在网格上建造/升级防线，并在工作台强化装备。提供「**提前迎战 / 按铃开潮**」主动跳过剩余倒计时按钮，避免玩家备战完毕后干等。
  2. **定时丧尸潮攻城**：白天倒计时归零（或玩家主动触发，或每 N 天爆发血月大潮），AI 导演按当前天数刷出对应数值与策略的尸潮；玩家与基地 NPC 共同守住核心。
  3. **跨日世界演化**：扛过尸潮进入下一天。丧尸数值与战术算法升级；未被救入基地的野外 NPC 数量随天数衰减，并有概率转化为**保留生前装备的精英丧尸**出现在后续波次中。基地内若发生 NPC 被咬感染，必须提供**潜伏期预警与可控处置**（症状倒计时、使用医疗包救治、隔离或主动驱逐），杜绝无预警后院起火造成的挫败感。

## 2. 技术栈与开发环境

- **引擎**：Godot 4.8+ (.NET / C# 版，已实装 `4.8.stable.mono.official.6b1d9928d`)
- **运行时与编译**：.NET 10.0 SDK (LTS，`net10.0`，已实装 `10.0.405`；与 Godot 4.8 的 `GodotTools.runtimeconfig.json` 对齐)，C# 14（开启 `<Nullable>enable</Nullable>` 与严格警告）
- **单元测试**：xUnit（用于无头验证 `Core/` 全部游戏逻辑，无需启动 Godot 图形界面）
- **配置格式**：JSON（`System.Text.Json`，支持纯 JSON 存档/读档）
- **3D 资产**：详见 [assets_plan.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/assets_plan.md)。采用「**`Data/assets.json` 驱动 + CC0 开源 `.glb`（Kenney / Quaternius）+ 程序化风格化灰盒自动兜底**」机制，任何阶段缺失模型文件均不阻塞编译、测试与试玩。

### 人机协作与自动化边界（尽可能由 Antigravity 自动完成）

| 责任方 | 职责范围 |
| :--- | :--- |
| **Antigravity（自动执行）** | 1. 探测本机工具链环境（`.NET 10` / `Godot 4.8 .NET` / `Blender`）并输出清晰提示。<br>2. 初始化 `Game.sln`、`project.godot`、`Core/`、`Tests/`、`Game/` 与 `Scenes/Main.tscn` 完整骨架。<br>3. 编写全部纯 C# 模拟内核、Godot 表现层代码、JSON 数据表与 `Game/UI/` 模块化界面。<br>4. 编写并运行 xUnit 单元测试、10 天无头压力演练及存档等价校验，确保 `0 Error` 与 `100% 通过`。<br>5. 维护 `Data/assets.json` 资产清单、编写 `Tools/fetch_cc0_assets.ps1` 自动拉取/校验脚本，以及 `ModelRegistry` 的程序化风格化低模兜底。 |
| **开发者（人工介入）** | 1. 在环境缺失时确认安装基础运行时（.NET 10 SDK、Godot 4.8 .NET 版；可选 Blender 用于批量转换 `.fbx`）。<br>2. 在 Godot 4.8 编辑器中按 **F5** 执行手感、画面可读性、UI 交互与节奏验收。 |

## 3. Antigravity 开发铁律（防翻车约束）

1. **严禁手写或大改复杂 `.tscn` / `.tres` 文件**
   - 仅保留极简入口场景 `Scenes/Main.tscn`（仅包含根节点挂载 `Game/GameRoot.cs`）。
   - 地面网格、光照、相机、建筑、丧尸、NPC、弹道特效和 HUD 面板，**全部通过 C# 代码在运行时动态构建或从简洁 Prefab/Model 实例化**，避免 `.tscn` 资源 ID 错乱导致场景损坏。
2. **模拟内核与 Godot 引擎彻底解耦**
   - `Core/` 项目为纯 .NET 类库，**严禁出现 `using Godot;`**。
   - 所有游戏状态（地块、建筑、武器、背包、NPC、丧尸、波次、世界时间）全部存在于 `Core/` 的纯数据结构中，渲染层 `Game/` 只负责读取状态做视觉同步与输入转发。
3. **单文件体量与职责上限**
   - 单个 `.cs` 文件控制在 **150–350 行**以内，严禁出现超过 600 行的“上帝类”。
   - 任何新系统优先通过事件（C# `event` / `EventBus`）通信，禁止跨模块循环引用。
4. **数据驱动优先**
   - 武器属性、改造词条、建筑造价与耐久、丧尸变体、尸潮波次表、地图预设尺寸与模型映射全部外置到 `Data/*.json`，禁止在算法代码里硬编码平衡数值或模型路径。
5. **强制门禁（每次提交前必须执行）**
   - 终端执行 `dotnet build` 必须 **0 Error**。
   - 终端执行 `dotnet test` 必须 **100% 通过**。
   - 每次修改涉及画面/手感/UI 时，向开发者列出清晰的 **Godot 编辑器 F5 验收清单**。
6. **数据路径统一抽象**
   - `Core/` 严禁硬编码相对路径或依赖 `Godot.FileAccess`。
   - 统一通过 `Core/Config/IDataSource.cs` 接口注入加载 `Data/*.json`（测试端注入文件系统实现，Godot 端注入 `res://Data/` 读取实现），保证 `dotnet test` 与 Godot 运行/导出包双端一致。
7. **UI 按面板模块化拆分**
   - 严禁将所有 HUD、建造栏、工作台、NPC 面板堆进单个 `HudBuilder.cs`。
   - 统一拆分至 `Game/UI/` 下独立文件，每个面板独立管理显隐、订阅事件与刷新逻辑，单文件严格保持在 **150–350 行**以内。
8. **后勤清单同步维护**
   - 每次安装新工具、下载外部模型/素材或增删重要项目模块时，必须同步更新根目录 [INVENTORY.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/INVENTORY.md)，确保系统环境与项目文件长期可盘点、可清理、可溯源。

## 4. 工程目录结构

```text
ProjectRoot/
├── ARCHITECTURE.md               # 本架构宪章
├── INVENTORY.md                  # 后勤物品管理清单（环境安装、环境变量、项目文件、素材与清理台账）
├── assets_plan.md                # CC0 开源 3D 模型清单、映射规范与自动获取管线
├── task_01_prompt.md             # Task 1 一键执行指令
├── Game.sln                      # .NET 解决方案（包含 Core、Tests、Godot 主项目）
├── project.godot                 # Godot 4 工程配置
├── Tools/
│   └── fetch_cc0_assets.ps1      # CC0 开源模型自动拉取、魔数校验、许可汇总与可选转换脚本
├── Data/                         # 纯 JSON 数据配置表（经 IDataSource 统一加载）
│   ├── weapons.json              # 武器基础数值、射速、弹匣、升级词条
│   ├── buildings.json            # 墙/门/铁丝网/探照灯/炮台的造价、耐久、破坏代价
│   ├── zombies.json              # 丧尸变体、解锁天数、基础属性与 AI 策略标签
│   ├── loot_tables.json          # 商铺/街区容器掉落表
│   ├── waves.json                # 定时尸潮时间表与跨日强化曲线
│   ├── world_presets.json        # 地图预设（Task 1: 40x40；Task 2+: 100x100~120x120）
│   └── assets.json               # 3D 模型映射表（.glb 路径、缩放/旋转偏移、动画映射、兜底形状）
├── Core/                         # 纯 C# 模拟内核（独立 .csproj，零 Godot 依赖）
│   ├── Config/                   # IDataSource.cs、JsonDataLoader.cs
│   ├── Math/                     # 轻量 Vec2 / GridPos / 空间哈希 SpatialHash.cs
│   ├── Entities/                 # PlayerState.cs、ZombieState.cs
│   ├── World/                    # WorldGrid.cs、BuildingState.cs、LootContainer.cs
│   ├── AI/                       # FlowField.cs、InfluenceMap.cs、UtilityBrain.cs
│   ├── Combat/                   # CombatSystem.cs、WeaponConfig.cs、WeaponState.cs、UpgradeSystem.cs
│   ├── Director/                 # HordeDirector.cs（倒计时、提前迎战、定时尸潮、阶段进化）
│   ├── Npc/                      # NpcSystem.cs（基地岗位 AI、感染潜伏期预警/处置、野外衰减尸变）
│   ├── Save/                     # SaveSystem.cs（全状态纯 JSON 序列化）
│   └── GameSimulation.cs         # 60Hz 固定步长主循环 + AI 分频调度 + 事件总线
├── Tests/                        # xUnit 自动化无头测试（独立 .csproj）
│   ├── CombatAndWorldTests.cs    # IDataSource 加载、60Hz 步进、射击/散射衰减/击退/防穿墙测试
│   ├── FlowFieldTests.cs         # 封路改道、砸最薄弱门、防迷宫阈值、火力绕后防振荡测试
│   ├── CombatAndUpgradeTests.cs  # 搜刮掉落、升级词条叠加与存档往返等价测试
│   ├── HordeDirectorTests.cs     # 10 天无头演化、提前迎战、定时波次触发测试
│   └── NpcDecayTests.cs          # 野外 NPC 衰减、求救超时尸变、基地感染预警与治疗/驱逐测试
├── Game/                         # Godot 4 表现层与输入层（挂接 Core）
│   ├── GameRoot.cs               # 入口节点：注入 IDataSource、驱动 Simulation.Tick() 与同步
│   ├── IsoCameraRig.cs           # 斜 45° 俯视角相机（跟随、滚轮缩放、受击震屏）
│   ├── InputController.cs        # WASD 移动、枪口高度平面 (y=1.2m) 瞄准、射击/建造/交互输入
│   ├── WorldRenderer.cs          # 网格地面、建筑实体、雨夜冷暖光对比氛围
│   ├── EntityViewPool.cs         # 丧尸/NPC/弹壳对象池 + 渲染插值（Lerp）+ 骨骼 LOD 控制
│   ├── ModelRegistry.cs          # Data/assets.json 解析、.glb 优先加载、程序化低模兜底与材质统一
│   └── UI/                       # 按面板拆分的纯代码 UI
│       ├── HudRoot.cs            # UI 总装配与事件分发
│       ├── CombatHudPanel.cs     # 血量、武器弹药、换弹进度、击杀数、倒计时/提前迎战、FPS
│       ├── BuildBarPanel.cs      # 基地建造快捷栏与资源消耗提示
│       ├── WorkbenchPanel.cs     # 工作台武器改造词条面板
│       └── NpcRosterPanel.cs     # 幸存者岗位分配、感染预警倒计时与治疗/驱逐操作
├── Scenes/
│   └── Main.tscn                 # 极简空壳入口场景（仅挂载 GameRoot.cs）
└── Assets/
    └── Models/                   # CC0 开源 .glb 资产目录（由 fetch_cc0_assets.ps1 管理）
        ├── LICENSES.md           # 自动汇总的 CC0 版权来源记录
        ├── Characters/           # 玩家与幸存者 NPC 模型
        ├── Zombies/              # 丧尸与特感模型
        ├── Weapons/              # 枪械与配件模型
        ├── Buildings/            # 基地墙体、门、工作台、防御设施模型
        └── Props/                # 城市街区建筑、道路、路灯、物资箱与掩体模型
```

## 5. 核心系统与算法契约

| 模块 | 核心机制与算法 | 性能与设计要点 |
| :--- | :--- | :--- |
| **GameSimulation（主循环与插值）** | 采用 **60Hz 固定步长**（`FixedDt = 1/60s`）驱动移动、瞄准、弹道与击退；`FlowField` / `InfluenceMap` / `UtilityBrain` 做 **5–10Hz 分帧或事件驱动**降频更新。 | 纯 C# 演算 200+ 单位毫无压力；渲染层 `EntityViewPool` 使用帧间插值系数 `alpha` 对位置与朝向做 Lerp，保证 60/144Hz 屏幕顺滑射击手感。 |
| **InputController（斜 45° 瞄准与可读性）** | 鼠标屏幕射线优先与**枪口高度平面（`y = 1.2m`）**求交，而非地面 `y = 0`，消除近距俯视视差。 | 视觉上采用「冷色暗夜蓝灰环境光 + 高对比暖色探照灯/路灯/枪口强光 + 角色轮廓/受击白闪」方案，确保雨夜氛围同时不丢失目标可读性。 |
| **WorldGrid（尺度、网格与防迷宫）** | 尺寸由 `Data/world_presets.json` 驱动（Task 1：`40×40` 灰盒靶场；Task 2+：`100×100`~`120×120` 城市街区，单格 `1.5m`）。每个格子记录地形、建筑 ID、耐久、`BreakCost`、光照与噪音。 | 合理标定 `BreakCost`（例如普通木墙 `8–15`，加固墙/铁门更高），使绕路超过 `10–15` 格时尸潮自然转为破墙，**防止超长蛇形迷宫无伤溜尸**。 |
| **FlowField（反向流场寻路）** | 从基地核心与玩家位置反向计算 Dijkstra 积分场，输出每个格子的移动方向向量。 | 仅在建筑增删/摧毁或目标跨格时重算；大地图下优先局部或降频更新，同屏 200+ 丧尸 O(1) 查表。 |
| **InfluenceMap（火力热度与防振荡）** | 实时记录玩家与防守 NPC 的火力覆盖热度与击杀密度，采用**指数移动平均（EMA）慢衰减**平滑热度尖峰。 | 普通炮灰无视热度正面抗线；高阶敏捷丧尸对高热度格子施加惩罚权重，并配备 **1.5–2.0s 路径承诺冷却 + 滞回阈值**，**杜绝玩家扫射时丧尸原地左右抽搐**，自然涌现侧翼/后门包抄。 |
| **HordeDirector（AI 导演与节奏）** | 管理白天倒计时、「提前迎战」主动触发与夜晚定时尸潮，按天数切换 4 阶段进化曲线（散兵 → 破障 → 战术包抄 → 攻城领主）。 | 变强同时提升数值系数与解锁策略标签（如优先破坏探照灯/发电机、尖啸召唤）。 |
| **NpcSystem（幸存者、尸变与感染可控性）** | 维护全局 `SurvivorPool`。基地内 NPC 按岗位（警戒/维修/医疗）通过效用打分行动；野外未救 NPC 跨日检定存活并有概率转为带装备精英丧尸。 | 基地内被咬感染必须触发明确**潜伏期倒计时与症状预警事件**，并提供「医疗包救治 / 隔离 / 主动驱逐」三种玩家可控处置分支。 |
| **ModelRegistry & 骨骼性能预算** | 基于 `Data/assets.json` 优先加载 `Assets/Models/*.glb`，缺失时无缝构建风格化组合低模灰盒。 | 同屏 200+ 骨骼采用**距离分级 LOD**：`<20m` 全帧率骨骼动画、`20–35m` 降频更新动画；超过 80–100 个活跃蒙皮单位时，远景自动切换简化网格或静帧降载，保护帧率。 |
| **SaveSystem（纯 JSON 存档）** | 直接序列化 `GameSimulation` 的 DTO 快照到 `user://save_slot_1.json`。 | 因为 `Core/` 零 Godot 依赖且经 `IDataSource` 解耦，存档兼容性可用 xUnit 直接做“存→读→等价校验”。 |

## 6. 6 阶段开发里程碑（供 Antigravity 逐阶段推进）

| 阶段 | 目标与核心产出 | 自动化验证（Antigravity 执行） | 人工验收（Godot F5） |
| :--- | :--- | :--- | :--- |
| **Task 1** | 工程骨架 + `IDataSource` 数据抽象 + **60Hz** 核心射击灰盒 + **枪口平面(`y=1.2m`)瞄准** + 2 把枪 + `Game/UI/` 基础拆分布局 + 轻量化 `ModelRegistry`（`.glb` 优先/风格化灰盒兜底） | `dotnet build` + `dotnet test`（JSON 加载、60Hz 步进、射击/散射衰减/击退/击杀/防穿透单测） | 丝滑走位与插值、精准鼠标瞄准无近距视差、击退与受击闪烁、冷暖光对比与右上角基础 HUD |
| **Task 2** | 切换 `world_presets.json` 大地图街区（`100×100`~`120×120`）+ 物资箱搜刮 + 背包 + 工作台武器升级词条 + `Game/UI/` 面板扩展 + JSON 存档 | 搜刮掉落、升级属性叠加、存读档往返等价测试 | F 键开箱、工作台升级后伤害/射速明显变化、重启读档保留进度 |
| **Task 3** | 网格基地建造（墙/门/铁丝网/灯/哨戒塔）+ `FlowField` 破坏代价寻路与防迷宫阈值标定 | 封死正门改道、全封死砸最薄弱门、蛇形迷宫破墙触发单测 | 蓝图吸附建造、拆建触发尸潮实时改道或拍门破障 |
| **Task 4** | 白天备战倒计时 + **「提前迎战」主动触发** + 定时尸潮导演 + 建筑损毁警报与战后修复 | 10 天无头波次演算测试（含提前迎战、无崩溃、波次按时触发） | 完整打通“白天搜刮建家 → 提前/定时警报尸潮来袭 → 守完进下一天” |
| **Task 5** | 野外求救 NPC + 基地招募与岗位 AI（站岗/维修）+ 跨日 NPC 衰减尸变 + **基地感染潜伏期预警与治疗/驱逐** | 跨日幸存者减少与精英尸变转化、感染预警与治疗/驱逐状态测试 | 救回 NPC 进家自动开火与修墙、跨日面板显示幸存者变化、感染后有明确倒计时与处置入口 |
| **Task 6** | `InfluenceMap` **EMA 慢衰减 + 防振荡绕后策略** + 4 阶段特感进化 + 全量接入 CC0 开源 `.glb`（详见 `assets_plan.md`）+ **骨骼距离分级 LOD** | 敏捷丧尸避开正面火力网绕后且不原地抖动单测 | 观察到明显侧翼包抄与特感协同，200+ 尸潮流畅运行，雨夜霓虹场景与正式 `.glb` 渲染正常 |
