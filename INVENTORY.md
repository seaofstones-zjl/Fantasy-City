# INVENTORY.md — 后勤物品管理清单（环境 / 下载 / 资产 / 清理台账）

本文件用于统一登记本项目涉及的所有**系统级软件安装、环境变量改动、外部下载素材、项目核心文件及可清理缓存**，方便日后盘点、迁移电脑或安全释放磁盘空间。

> **记账规则（维护约定）**
> 1. 每次在本机安装新软件、SDK、CLI 或工具时，立即在「一、本机运行环境与外部工具台账」登记真实版本号、安装路径、缓存目录与卸载命令。
> 2. 每次修改系统/用户环境变量时，立即在「二、系统环境变量改动台账」登记变更项与还原方式。
> 3. 每次新增/删除核心文档、重要模块或外部开源模型时，同步更新「三、工作空间台账」与「四、外部下载素材台账」。
> 4. 每次出入库动作均在「六、后勤出入库变更日志」追加一条带日期的流水记录。

---

## 一、本机运行环境与外部工具台账（系统级）

| 名称 | 类型 | 实测版本号 | 安装方式 | 真实安装路径 | 实测占用 | 关联用户配置 / 缓存目录 | 当前状态 | 一键卸载 / 彻底清理命令 | 记录日期 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Godot Engine (Mono) 4.8** | 游戏引擎（.NET / C# 版） | `4.8.stable.mono.official.6b1d9928d` | WinGet：`GodotEngine.GodotEngine.Mono`（便携包解压，免提权） | 包目录：`C:\Users\84843\AppData\Local\Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono_Microsoft.Winget.Source_8wekyb3d8bbwe`<br>主程序：`...\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64.exe`<br>控制台：`...\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe`<br>C# 运行时目录：`...\Godot_v4.8-stable_mono_win64\GodotSharp` | `238.59 MB` | `%APPDATA%\Godot`（已生成）<br>`%LOCALAPPDATA%\Godot`（尚未生成） | ✅ 已安装并验证（注：因非管理员权限，WinGet 未创建 `Links\godot.exe` 符号链接，可直接用完整 exe 名启动） | `winget uninstall --id GodotEngine.GodotEngine.Mono --exact`（如需连带清理配置，另行删除 `%APPDATA%\Godot` 与 `%LOCALAPPDATA%\Godot`） | 2026-12-24 |
| **.NET 10.0 SDK (LTS)** | 编译与测试工具链（匹配 Godot 4.8 `net10.0`） | SDK `10.0.405`<br>Runtime：`Microsoft.NETCore.App 10.0.16`、`Microsoft.AspNetCore.App 10.0.16`、`Microsoft.WindowsDesktop.App 10.0.16` | 微软官方免提权脚本 `dotnet-install.ps1 -Channel 10.0`（安装至用户目录，免 UAC） | `C:\Users\84843\.dotnet`<br>SDK：`C:\Users\84843\.dotnet\sdk\10.0.405` | `774.54 MB` | `%USERPROFILE%\.nuget\packages`（已生成，实测 `89.83 MB`） | ✅ 已安装并验证 | 删除目录 `C:\Users\84843\.dotnet`，并按第二节命令移除用户级 `DOTNET_ROOT` 与 `PATH` 条目（无系统注册表残留） | 2026-12-26 |
| **Blender** | 3D 建模/格式转换工具 | 未安装 | WinGet：`BlenderFoundation.Blender`（按需） | — | — | `%APPDATA%\Blender Foundation` | ⚪ 可选 / 暂未安装（仅当需要把 `.fbx`/`.blend` 源包无头转为 `.glb` 时使用） | 按需安装命令：`winget install --id BlenderFoundation.Blender --exact` | 2026-12-24 |

> **版本对齐说明**：此前计划初稿按 `.NET 8.0 SDK` 编写，但在实际安装并检查 Godot 4.8 的 `GodotSharp` 目录下 `*.runtimeconfig.json` 后确认，Godot 4.8 明确要求 `tfm: "net10.0"`（`Microsoft.NETCore.App 10.0.0`）。同时非提权终端下 WinGet 无法弹出 UAC 安装系统级 MSI，因此改用微软官方 `dotnet-install.ps1` 免提权安装 `.NET 10.0.405 SDK` 到单用户目录 `C:\Users\84843\.dotnet`，并已清理此前失败遗留的临时安装包。

---

## 二、系统环境变量改动台账（用户级，未改动系统级变量）

| 变量名 | 作用域 | 本次写入的值 | 变更说明 | 清理/还原状态 |
| :--- | :--- | :--- | :--- | :--- |
| `DOTNET_ROOT` | User（用户级） | `C:\Users\84843\.dotnet` | 新增，供 Godot 4.8 与 CLI 定位 .NET 10 hostfxr 与 SDK | 待随 `.NET` 卸载时清除 |
| `Path` | User（用户级） | `C:\Users\84843\.dotnet` | 本次去重后新增（末尾追加） | 待随 `.NET` 卸载时移除 |
| `Path` | User（用户级） | `C:\Users\84843\AppData\Local\Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono_Microsoft.Winget.Source_8wekyb3d8bbwe\Godot_v4.8-stable_mono_win64` | 由 WinGet 安装 Godot 4.8 时自动写入用户 `Path`，本次检测已存在未重复添加 | 随 `winget uninstall` 移除或手动清理 |

**一键还原本次手动新增的用户级环境变量（仅在决定卸载 `.NET 10` 时执行）：**

```powershell
[Environment]::SetEnvironmentVariable('DOTNET_ROOT', $null, 'User')
$p = ([Environment]::GetEnvironmentVariable('Path', 'User') -split ';' | Where-Object { $_ -and $_ -ne 'C:\Users\84843\.dotnet' }) -join ';'
[Environment]::SetEnvironmentVariable('Path', $p, 'User')
```

---

## 三、工作空间文档与代码资产台账（项目级）

工作空间根目录：`C:\Users\84843\Desktop\ARCHITECTURE`

### 3.1 当前已入库文件

| 相对路径 | 类型 | 来源 | 核心职责 | 保留等级 | 最近更新日期 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| [architecture.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/architecture.md) | Markdown 文档 | 初始方案 + 修订 | 项目最高架构宪章、技术栈规范、防翻车铁律、目录结构、算法契约与 6 阶段里程碑（16.5 KB，已升级至 Godot 4.8 / `net10.0`） | 🔴 核心文档（永久保留） | 2026-12-24 |
| [task_01_prompt.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/task_01_prompt.md) | Markdown 文档 | 初始方案 + 修订 | Task 1 一键执行指令（已对齐 60Hz、`y=1.2m` 瞄准平面、`IDataSource`、`Game/UI/`、`ModelRegistry`、`net10.0`） | 🟡 阶段文档（长期保留备查） | 2026-12-24 |
| [assets_plan.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/assets_plan.md) | Markdown 文档 | Antigravity 创建 | CC0 开源 3D 模型清单、`Data/assets.json` 标准配置、`fetch_cc0_assets.ps1` 自动获取/校验流程与骨骼 LOD 规范 | 🔴 核心文档（永久保留） | 2026-12-24 |
| [ROADMAP.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/ROADMAP.md) | Markdown 文档 | Antigravity 创建 | 5 阶段总完成计划与用户 CC0 资源包极简下载放置指南 | 🔴 核心文档（永久保留） | 2026-12-26 |
| [01_gdd_gameplay_and_systems.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/01_gdd_gameplay_and_systems.md) ~ [04_ui_audio_and_data_schema.md](file:///c:/Users/84843/Desktop/ARCHITECTURE/04_ui_audio_and_data_schema.md) | 设计文档（4 份） | 开发者提供 | 完整玩法、动作规格、Quaternius/Kenney 资产目录与 UI/音效/JSON 契约 | 🔴 核心文档（永久保留） | 2026-12-26 |
| `INVENTORY.md` | Markdown 文档 | Antigravity 创建 | 本后勤物品管理清单（系统工具、环境变量、项目文件、外部素材、可清理缓存与变更日志） | 🔴 核心文档（永久保留） | 2026-12-26 |

### 3.2 Task 1 已入库工程与代码资产（2026-12-26）

| 相对路径 | 类型 | 来源 | 核心职责 | 保留等级 | 最近更新日期 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `.gitignore` | Git 配置 | Antigravity 创建 | 忽略 `bin/`、`obj/`、`.godot/`、`Builds/`、`Assets/Downloads/*.zip` 等可再生或大体积目录 | 🔴 核心配置 | 2026-12-28 |
| `README.md` | 仓库说明 | Antigravity 创建 | GitHub 首页文档：项目简介、核心特性、按键表、目录结构、Godot 4.8 + .NET 10 构建测试说明 | 🔴 核心文档 | 2026-12-28 |
| `Game.sln` | 解决方案 | `dotnet new sln --format sln` | 聚合 `Core`、`Tests`、`RainyNightDefense` 三项目 | 🔴 核心工程 | 2026-12-26 |
| `project.godot` | Godot 4.8 配置 | Antigravity 创建 | 入口场景 `Scenes/Main.tscn`、C#/.NET 4.8、1280×720、`Forward Mobile` 渲染、`vsync_mode=0`、`run/max_fps=60` | 🔴 核心工程 | 2026-12-26 |
| `RainyNightDefense.csproj` | Godot C# 项目 | Antigravity 创建 | `Godot.NET.Sdk/4.8.0` / `net10.0`，排除 `Core/**` 与 `Tests/**` | 🔴 核心工程 | 2026-12-26 |
| `Data/`（7 份 JSON） | JSON 配置 | Antigravity 创建 | 对齐 `04` 契约：`weapons.json`（3 枪）、`buildings.json`（含铁丝网/探照灯/发电机）、`zombies.json`（6 变体：含尖啸者/吐酸者/潜行者/破门巨尸）、`waves.json`（含 Day 3/6/9/12 血月大潮）、`loot_tables.json`、`world_presets.json`、`assets.json` | 🔴 核心配置 | 2026-12-26 |
| `Core/`（34 个 `.cs` + `Core.csproj`） | 纯 C# 内核 | Antigravity 创建 | 零 Godot 依赖；新增 `InteriorCollisionHelper.cs`（`0.25m` 薄墙几何 + 大型家具 AABB 碰撞与门洞保护）、`MetroCityGenerator.cs`（`384×384` 五大城区 / **89 栋多房间建筑** / **428 处搜刮点**）与 `UrbanCityGenerator.cs`；局部窗口 `FlowField`（`WindowRadius=56` + `RebuildCount`）、稀疏 `InfluenceMap`、虚拟分区室内刷怪、`SaveSystem` v3 | 🔴 核心源码 | 2026-12-28 |
| `export_presets.cfg` | Godot 导出预设 | Antigravity 创建 | `Windows Desktop (x86_64)` 导出配置，目标 `Builds/Windows/RainyNightDefense.exe`（自动包含 `Data/*.json`，排除源码文档与测试目录） | 🔴 核心工程 | 2026-12-27 |
| `Tests/`（10 个 `.cs` + `Tests.csproj`） | xUnit 测试 | Antigravity 创建 | 52 项无头单测（新增 3 项：`0.25m` 薄墙释放空间与防穿墙、大型家具阻挡与门洞保护、`FlowField` 稳态零多余重算） | 🔴 核心源码 | 2026-12-28 |
| `Game/`（24 个 `.cs`，含 `Game/UI/`） | Godot 表现层 | Antigravity 创建 | 新增 `PzBuildingDetails.cs`（PZ 风格带框透光窗户/门框过梁/屋顶女儿墙与空调/草坪木栅栏/停车坪白线/工业装卸台），升级 `CityChunkStreamer`（确定性横纵黄虚线+四向平行斑马线）、`UrbanInteriorLayer`（5 主题墙体+合并薄墙半透明 Cutaway）、`ModelRegistry`（室内外明暗分流材质缓存）、`IsoCameraRig` `48°/45°/FOV 32°` | 🔴 核心源码 | 2026-12-28 |
| `Assets/Downloads/` + `03` 规范目录 | 资产中转与目录 | Antigravity 创建 | 已建 `ZombieKit/City/Interior/Survival/Weapons/Defense`、`Animations/UAL1,UAL2`、`Audio/Impact,UI` 及 `Downloads/README.txt` | 🟡 外部素材区 | 2026-12-26 |
| `Scenes/Main.tscn` | Godot 极简场景 | Antigravity 创建 | 仅挂载 `Game/GameRoot.cs` 的空壳入口场景 | 🔴 核心场景 | 2026-12-26 |
| `Tools/fetch_cc0_assets.ps1` | PowerShell 工具 | Antigravity 创建 | 初始化 `Assets/Models/` 目录、校验 `.glb` `glTF` 魔数头、生成 `LICENSES.md` | 🟡 工具脚本 | 2026-12-26 |
| `Assets/Models/LICENSES.md` | 开源许可台账 | Antigravity 维护 | 已同步登记全部 9 套已入库 Quaternius / Kenney CC0 1.0 资产包来源与授权说明 | 🟡 外部素材台账 | 2026-12-28 |

---

## 四、外部下载素材与开源模型台账（待入库）

当前尚未下载任何 `.glb` 外部资产文件。后续执行 `Tools/fetch_cc0_assets.ps1` 或手动入库后，请按如下表头逐项登记：

| 资产 ID | 资源包名 | 授权协议 | 来源 URL | 本地路径 | 文件大小 / 魔数校验（`glTF`） | 下载日期 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `Assets/Models/ZombieKit/` | *Zombie Apocalypse Kit*（Quaternius，2024-03） | 免费商用 / CC0 | `C:\Users\84843\Downloads\Zombie Apocalypse Kit - March 2024-*.zip` | `Assets/Models/ZombieKit/{Characters,Environment,Vehicles,Weapons}/` | 64 个 `.gltf` + 贴图（含 `.import` 共 132 文件，`32.32 MB`），已导入 Godot 4.8 | 2026-12-26 |
| `Assets/Models/Weapons/` | *Ultimate Gun Pack*（Quaternius，2019-07） | 免费商用 / CC0 | `C:\Users\84843\Downloads\Ultimate Gun Pack - July 2019-*.zip` | `Assets/Models/Weapons/` | 23 个精选 `.fbx`（`0.79 MB`），备用武器扩充库 | 2026-12-26 |
| `Assets/Animations/` | *Universal Animation Library 1 & 2*（Quaternius） | CC0 1.0 | `C:\Users\84843\Downloads\Universal Animation Library*[Standard].zip` | `Assets/Animations/UAL1/UAL1_Standard.glb`<br>`Assets/Animations/UAL2/UAL2_Standard.glb` | 2 个 Godot 实测 `.glb`（`14.98 MB`，无 Root Motion 版） | 2026-12-26 |
| `Assets/Audio/Impact/` | *Kenney Impact Sounds* | CC0 1.0 | `C:\Users\84843\Downloads\kenney_impact-sounds.zip` | `Assets/Audio/Impact/` | 130 个 `.ogg`（`0.99 MB`），已接入命中/枪击质感 | 2026-12-26 |
| `Assets/Audio/UI/` | *Kenney UI Audio* | CC0 1.0 | `C:\Users\84843\Downloads\kenney-ui-audio-master.zip` | `Assets/Audio/UI/` | 51 个 `.wav`（`2.34 MB`），已接入界面按钮提示音 | 2026-12-26 |
| `Assets/Models/Defense/` | *Cyberpunk Game Kit*（Quaternius） | CC0 1.0 | `C:\Users\84843\Downloads\Cyberpunk Game Kit - Quaternius-*.zip` | `Assets/Models/Defense/` | 10 个自包含 `.gltf`（`2.17 MB`，零 `.blend`），已接入双联炮台/发电机/工作台/防爆门/霓虹标牌 | 2026-12-27 |
| `Assets/Models/City/` | *Downtown City MegaKit*（Quaternius） | CC0 1.0 | `C:\Users\84843\Downloads\Downtown City MegaKit[Standard].zip` | `Assets/Models/City/` | 2 栋外围大楼 + 5 个街头道具（斑马线/花坛/井盖/防撞柱/空调外机）及 26 张 PBR 贴图（零 `.blend`） | 2026-12-27 |
| `Assets/Models/Survival/` | *Survival Pack*（Quaternius） | CC0 1.0 | `C:\Users\84843\Downloads\Survival Pack - Sept 2020-*.zip` | `Assets/Models/Survival/` | 5 个精选 `.fbx`（`Tent`/`Bonfire`/`GasCan`/`FirstAidKit_Hard`/`Radio`，零 `.blend`） | 2026-12-27 |
| `Assets/Models/Interior/` | *Ultimate House Interior Pack*（Quaternius） | CC0 1.0 | `C:\Users\84843\Downloads\Ultimate House Interior Pack - June 2020-*.zip` | `Assets/Models/Interior/` | 24 个精选 `.fbx`（8 类可搜索衣柜/抽屉/冰箱/货架/医药柜/工具柜/书架/床头柜 + 16 类床/沙发/桌椅/地毯/卫厨/植物/灯具，零 `.blend`） | 2026-12-27 |

---

## 五、可安全清理的构建产物与缓存台账

以下目录在开发与编译过程中自动生成，**均可在需要释放磁盘空间或打包备份前安全删除**（下次 `dotnet build` / `dotnet test` / 打开 Godot 时自动重建）：

| 路径 | 产生来源 | 是否影响源码 | 清理与重建说明 |
| :--- | :--- | :--- | :--- |
| `Core/bin/`、`Core/obj/` | `dotnet build` | 否 | 删除后执行 `dotnet build` 自动重建 |
| `Tests/bin/`、`Tests/obj/` | `dotnet test` | 否 | 删除后执行 `dotnet test` 自动重建 |
| `.godot/` | Godot 4.8 编辑器导入与着色器缓存 | 否 | 删除后重新打开工程自动重新导入（若项目含大量 `.glb` 首次重建会稍慢） |
| `%USERPROFILE%\.nuget\packages` | NuGet 包本地缓存（Godot SDK / xUnit 等依赖） | 否 | 可运行 `dotnet nuget locals all --clear` 清理；当前实测 `89.83 MB` |
| `%TEMP%\WinGet\`、`%TEMP%\dotnet-install.ps1` | 安装器临时下载缓存 | 否 | 本次安装后的相关临时文件已核实清理完毕 |

---

## 六、后勤出入库变更日志

| 日期 | 类型 | 操作对象 | 变更摘要 |
| :--- | :--- | :--- | :--- |
| 2026-12-24 | 文档修订 | `architecture.md`、`task_01_prompt.md` | 融入 60Hz 主循环、枪口高度平面（`y=1.2m`）瞄准、`IDataSource` 抽象、`Game/UI/` 拆分、防迷宫/防振荡与感染预警设计 |
| 2026-12-24 | 文档新增 | `assets_plan.md` | 建立 CC0 开源 3D 模型清单、`Data/assets.json` 示例与骨骼距离分级 LOD 规范 |
| 2026-12-24 | 环境安装 | **Godot Engine (Mono) 4.8** | 通过 WinGet 安装 `GodotEngine.GodotEngine.Mono`，验证版本 `4.8.stable.mono.official.6b1d9928d` 与 `GodotSharp` 目录，占用 `238.59 MB` |
| 2026-12-24 | 失败并清理 | Microsoft .NET SDK 8.0 (`8.0.428`) | WinGet 安装包下载校验后因非提权终端无法弹出 UAC 提权退出（错误 `0x80070032`）；且核实 Godot 4.8 实际要求 `net10.0`，已清理 `%TEMP%\WinGet\Microsoft.DotNet.SDK.8.8.0.428` |
| 2026-12-24 | 环境安装 | **.NET 10.0 SDK (`10.0.405`)** | 改用微软官方 `dotnet-install.ps1 -Channel 10.0` 免提权安装至 `C:\Users\84843\.dotnet`，配置用户级 `DOTNET_ROOT` 并追加用户 `Path`，验证成功，占用 `774.54 MB`，已删除临时脚本 `dotnet-install.ps1` |
| 2026-12-24 | 文档对齐 | `architecture.md`、`task_01_prompt.md` | 引擎/SDK 目标由 Godot 4.3+ / `.NET 8` 升级对齐至 Godot 4.8+ / `.NET 10.0 (net10.0)`，新增 `INVENTORY.md` 同步维护铁律 |
| 2026-12-24 | 文档新增 | `INVENTORY.md` | 完成首版后勤物品管理清单建档，实测登记所有工具、路径、体积、环境变量与清理命令 |
| 2026-12-26 | Task 1 交付 | `Game.sln`、`Core/`、`Tests/`、`Game/`、`Data/`、`Scenes/Main.tscn`、`Tools/`、`Assets/Models/` | 完成 Task 1 工程骨架与 60Hz 斜 45° 核心射击原型；`dotnet build` 0 警告 0 错误，`dotnet test` 6/6 通过，Godot 4.8 无头加载退出码 0；NuGet 缓存实测 `89.83 MB` |
| 2026-12-26 | 实机冒烟验收 | `Game/SmokeTestRunner.cs`、`scratch/smoke_test/*.png` | 新增可选命令行实机截屏器，在 Vulkan Forward+ 窗口实测渲染并截取 3 张 1280×720 截图，确认中文显示正常，同时检出右侧 HUD 越界、弹道投射阴影、角色贴脸重叠及灰盒风格简陋等问题 |
| 2026-12-26 | 生存建家大版本 | `Data/`、`Core/`、`Tests/`、`Game/`、`Game/UI/` | 修复全部实机 Bug（HUD 贴四角/居中、弹道无阴影、角色防重叠、柏油噪点与雨丝）；新增程序化湿地材质与手电筒光锥；打通物资箱搜刮、网格庇护所建造（木墙/铁墙/木门/篝火/炮台）、`FlowField` 破坏代价寻路、工作台武器升级、昼夜尸潮导演与 JSON 存档；`dotnet build` 0 警告 0 错误，`dotnet test` 15/15 通过，4 张实机截图 `smoke_test_v3` 验收通过 |
| 2026-12-26 | 阶段 A 完成 | `ROADMAP.md`、`Data/`、`Core/`、`Tests/`、`Game/`、`Assets/` | 全面对齐 `01`–`04` 新设计：三材料体系、`Data/zombies.json`、铁丝网陷阱、发电机电力联动（修复被毁后判电 Bug）、`Space` 翻滚/ADS/燃烧瓶/诱饵、`穿甲/燃烧/震荡` 词条、5 项打击感（飘字/抛壳/激光/顿帧/白闪）、4 路 `AudioBus` 与雨夜 PBR 覆写；`dotnet build` 0 警告 0 错误，`dotnet test` 19/19 通过，4 张实机截图 `smoke_test_stage_a` 验收通过 |
| 2026-12-26 | 阶段 B 完成 | `Assets/`、`Data/assets.json`、`Game/CharacterAnimator.cs`、`EntityViewPool.cs`、`WorldRenderer.cs`、`AudioManager.cs` | 精准解包用户 `Downloads` 中 6 个 CC0 资产包（`51.69 MB`，含 270 个原始资产），通过 Godot 4.8 窗口模式导入 740 个缓存；接入 Matt 主角、3 种真丧尸（`Basic`/`Ribcage`/`Chubby`）、路障/物资箱/废车/集装箱/路灯与 Kenney 音效；`dotnet build` 0 警告 0 错误，`dotnet test` 19/19 通过，4 张实机截图 `smoke_test_stage_b` 验收通过 |
| 2026-12-26 | 全面 QA 测试与修复 | `project.godot`、`Core/World/ShelterSystem.cs`、`Core/GameSimulation.cs`、`Game/`、`Data/assets.json`、`Tests/QaSoakAndEdgeCaseTests.cs` | 完成 2 轮 QA 自测与修复：① `MultiMeshInstance3D` 合批地面/标线/掩体 + 移除 Triplanar/Glow + `Forward Mobile` + 关闭 V-Sync 并锁 `60 FPS`（Intel Iris Xe 实测由 ~17–23 FPS 提升至无上限 **136 FPS / 7.35 mspf**、稳锁 **60 FPS / 16.66 mspf**）；② 切换至 `Characters_Matt.gltf` 原生左手骨骼挂载 `Rifle`/`Shotgun` 与 `Middle1.L` 同级 `PistolMount`，隐藏内置冷兵器，启用循环骨骼动画；③ 废车/集装箱对齐内部 3×2 实心掩体彻底消除穿模；④ 激光瞄准线起点对齐枪口 `0.65m`；⑤ 修复 `IsCoreDestroyed` 在发电机被清理后回翻 `false` 的隐患；⑥ Toast 增加深色描边提升可读性；⑦ `ShelterViewLayer` 状态缓存与 `BuildBarPanel` 复用样式减少逐帧开销；`dotnet build` 0 警告 0 错误，`dotnet test` 22/22 通过，Godot 4.8 4 张实机截图 `qa_pass_2` 与 180 帧锁 60 FPS 验证通过 |
| 2026-12-26 | 阶段 C 完成 | `Core/Npc/`、`Core/Save/SaveSystem.cs`、`Data/assets.json`、`Game/NpcViewLayer.cs`、`Game/UI/NpcRosterPanel.cs`、`Tests/NpcEcosystemTests.cs` | 完成 NPC 幸存者生态与世界演化：18 人幸存者池（4 职业）、白天限时无线电求救与光柱、`F`/靠近营救、顶部幸存者实时追踪、`N` 键岗位管理面板（警戒/维修/医疗）、跨日衰减与尸变精英池/掉落、基地感染度预警与抗生素救治、`SaveSystem` v3 存档、`npc_lis/sam/shaun` 模型与精英头顶红标；`dotnet build` 0 警告 0 错误，`dotnet test` 29/29 通过，Godot 4.8 4 张截图 `stage_c` 与 180 帧稳锁 **60 FPS** 验证通过 |
| 2026-12-26 | 阶段 D 完成 | `Core/AI/InfluenceMap.cs`、`Core/AI/SpecialZombieSystem.cs`、`Core/AI/FlowField.cs`、`ZombieSteeringSystem.cs`、`TacticalHazardSystem.cs`、`Data/`、`Game/`、`Tests/TacticalAiAndSpecialsTests.cs` | 完成 4 阶段特感 + `InfluenceMap` EMA 慢衰减绕后（1.75s 路径承诺防振荡）+ Day 3/6/9/12 血月大潮：新增尖啸者（召唤跑尸+声波环）、吐酸者（毒液弹道+腐蚀毒池伤人伤建筑）、阶段 4 巨尸/精英优先砸灯与发电机、血月猩红氛围与红框 HUD；`dotnet build` 0 警告 0 错误，`dotnet test` 34/34 通过，Godot 4.8 4 张截图 `stage_d` 与 180 帧稳锁 **60 FPS** 验证通过 |
| 2026-12-27 | 阶段 E 完成 | `Assets/Models/{Defense,City,Survival,Interior}/`、`Data/assets.json`、`Game/{WorldRenderer,ShelterViewLayer,CharacterAnimator,EntityViewPool,CombatFeedbackLayer}.cs`、`Tests/PerformanceAndStressTests.cs`、`export_presets.cfg` | 精准解包第 2 批 4 个 CC0 资产包（40 文件 / `46.51 MB`，零 `.blend`，原包未动）并经窗口模式导入 Godot 4.8；接入双联炮台/赛博发电机/工作台/防爆门/8 栋街区大楼/霓虹标牌（探照灯与铁丝网经截图核验保留高辨识度程序化模型）；实现 200+ 丧尸 3 级骨骼距离 LOD（实测 `60/99/41`）、燃烧瓶火花粒子与酸液无白闪优化；新增 220 丧尸压力测试与 `Windows Desktop` 导出预设；`dotnet build` 0 警告 0 错误，`dotnet test` **36/36** 通过，`stage_e_v2` 截图与 60 FPS 验收通过 |
| 2026-12-27 | 阶段 F 完成（都市进屋搜家具） | `Assets/Models/{Interior,City}/`、`Core/World/{WorldGrid,WorldPreset,LootConfig,LootContainerState,InventoryState}.cs`、`Core/GameSimulation.cs`、`Data/{loot_tables,world_presets,assets}.json`、`Game/UrbanInteriorLayer.cs`、`ShelterViewLayer.cs`、`WorldRenderer.cs`、`CombatHudPanel.cs`、`Tests/UrbanInteriorTests.cs` | 精准提取 24 个室内家具 `.fbx` + 5 个都市街头道具 `.gltf`（41 文件 / `30.87 MB`，零 `.blend`）并导入 Godot 4.8；重构 `shelter_district_64` 新增 **6 栋可进入都市建筑**（居民公寓 A/B、社区诊所、街角便利店、五金汽修店、街区警务亭）带真实门洞、主题地板、暖光家具陈设与室内潜伏丧尸；实现斜 45° **进屋屋顶自动隐藏（Roof Cutaway）**；新增 7 套差异化家具掉落表（含医药柜高概率掉落医疗包/抗生素）与 `[F] 翻找 <家具>` 交互；补齐斑马线/花坛/井盖/防撞柱街景；`dotnet build` 0 警告 0 错误，`dotnet test` **40/40** 通过，`stage_f` 4 张截图与 180 帧稳锁 **60 FPS** 验收通过 |
| 2026-12-27 | 阶段 G 完成（`120×120` 僵毁式大都市） | `Core/World/{WorldPreset,UrbanCityGenerator,WorldGrid}.cs`、`Core/GameSimulation.cs`、`Data/{world_presets,assets}.json`、`Game/{UrbanInteriorLayer,WorldRenderer,IsoCameraRig,GameRoot}.cs`、`Game/UI/{MinimapPanel,HudRoot,CombatHudPanel}.cs`、`Tests/UrbanCityGeneratorTests.cs` | 新增确定性 *Project Zomboid* 风格都市生成器 `UrbanCityGenerator.cs`，默认地图切换至 **`urban_zomboid_120`**（`120×120`、`1.5m`/格 = **`180m × 180m`**，面积较 `64×64` 扩大 3.5 倍）：主干道/次干道分级路网、中央避难所广场、外围 8 栋高楼 + 4 组街面车流掩体、**10 栋大面积多房间可进屋建筑**（`11×11`~`12×11` 格，约 `272–297 m²`，均含双外门出口与带门洞内隔墙，如超市货架+冷库、医院大厅+药房、独栋四室住宅）与 **50 处可搜刮点位**；`InfluenceMap` 衰减移至 10Hz AI 子帧；新增左上角 **`164×164` 战术小地图** `MinimapPanel.cs`、2 盏动态池化室内灯、子房间异色地板、左下角精确房间位置指示、`30m` 跟随雨幕与镜头 `MaxZoom=48m`；`dotnet build` 0 警告 0 错误，`dotnet test` **44/44** 通过，`stage_g` 4 张截图与 180 帧稳锁 **60 FPS（16.66 mspf）** 验收通过；截图后微调 `Data/assets.json` 中 `furn_shelf` 缩放 `1.0 -> 0.68`（纯 JSON 微调，未重新截屏） |
| 2026-12-27 | 阶段 H 完成（`384×384` 分块流式真城市） | `Core/World/{WorldPreset,WorldGrid,UrbanCityGenerator,MetroCityGenerator}.cs`、`Core/AI/{FlowField,InfluenceMap,ZombieSteeringSystem}.cs`、`Core/Npc/SurvivorPoolSystem.cs`、`Core/GameSimulation.cs`、`Data/world_presets.json`、`Game/{CityChunkStreamer,WorldRenderer,UrbanInteriorLayer,ShelterViewLayer,InputController,GameRoot,SmokeTestRunner}.cs`、`Game/UI/{MinimapPanel,FullCityMapPanel,HudRoot,CombatHudPanel}.cs`、`Tests/{MetroCityStreamingTests,UrbanCityGeneratorTests}.cs` | 默认地图升级至 **`urban_metro_384`**（`384×384`、`1.5m`/格 = **`576m × 576m`**，面积较 `120×120` 扩大 **10.24 倍**）：5 大无重叠风车式功能城区、**89 栋可进屋多房间建筑**、**428 处可搜刮家具/物资点**；实现 `32×32` Chunk 动态流式加载/卸载（`CityChunkStreamer` + `UrbanInteriorLayer` 按块流式 + `ShelterViewLayer` 距离裁切）、局部窗口 `FlowField`（`WindowRadius=56`）、稀疏 `InfluenceMap`、虚拟分区接近刷怪、跟随局部雷达 + **`[M]` 键全城战术大地图**；`dotnet build` 0 警告 0 错误，`dotnet test` **49/49** 通过（全城外门与 428 物资点 100% 可达），Godot 4.8 4 张实机截图 `stage_h`（含风车分区地图修正复测）与 180 帧压测稳锁 **60 FPS（16.66 mspf）** |
| 2026-12-28 | 阶段 H 实机整改（P0/P1/P2） | `Core/World/{InteriorCollisionHelper,WorldGrid}.cs`、`Core/AI/FlowField.cs`、`Data/assets.json`、`Game/{ModelRegistry,WorldRenderer,CityChunkStreamer,UrbanInteriorLayer,ShelterViewLayer,EntityViewPool,CombatFeedbackLayer,IsoCameraRig,InputController,GameRoot,SmokeTestRunner}.cs`、`Game/UI/{CombatHudPanel,HudRoot}.cs`、`Tests/MetroCityStreamingTests.cs` | 落实 4 项实机反馈整改：① `CityChunkStreamer` 常驻 `25->9` 块、`UrbanInteriorLayer` 改为 `65m/76m` 流式（`17->5` 栋）+ `46m` 家具显隐裁切、`ModelRegistry` 湿润材质缓存、全工程仅留主方向光 `1` 个阴影光源 + 内圈 `4` 盏路灯发光（`draw_calls=206`、稳锁 **60 FPS**）、`FlowField` 新增 `RebuildCount` 确认稳态 0 重算；② 新增 `InteriorCollisionHelper.cs` 实现 `0.25m` 薄墙（碰撞渲染同源）+ 大型家具 AABB 碰撞与门洞保护 + `assets.json` 人体比例校准；③ `IsoCameraRig` 调为 `48°` 俯仰 / `45°` 方位 / `32°` FOV + 进屋南/东/内隔墙半透明 Cutaway；④ 移除常驻粗黄圆圈改为单池化 `4m` 柔和交互高亮，右上长段快捷键默认折叠（`[H]` 展开/收起）；`dotnet build` 0/0，`dotnet test` **52/52** 通过，`stage_h_fix` 4 截图验收通过 |
| 2026-12-28 | 截图自检精修（`self_check`） | `Game/{UrbanInteriorLayer,ModelRegistry,SmokeTestRunner}.cs`、`Data/assets.json`、`Core/World/UrbanCityGenerator.cs` | 逐像素自检 `stage_h_fix` 定位并消除 6 项细节问题：① 合并连续 `0.25m` 薄墙段、竖墙端点回缩 `0.125m`、Cutaway 时隐藏 `FrontCaps` 并开 `CullMode=Back`，彻底消除半透明竖向接缝条纹；② 主地板与屋顶精确对齐外薄墙，子房间地板钳制在内墙内消除冷库浅蓝地板溢出；③ 门垫改为 `0.48m` 方向窄条不再凸出墙外；④ `furn_shelf` 由空心框 `Shelf_Large.fbx` 换为多层实体架 `Bookshelf.fbx`（`scale: 0.80`）；⑤ 主卧大床柔和移至 `(x+2.65, y+2.35)` 拉开与衣柜间距；⑥ 升级探照灯兜底模型为工业三脚架+双立杆灯罩；`dotnet build` 0/0，`dotnet test` **52/52** 通过，`draw_calls` 降至 **192**、`objects=452`，`self_check` 5 张截图全通过，180 帧压测稳锁 **60 FPS（16.66 mspf）** |
| 2026-12-28 | PZ 建模深化 + 3 轮×12 图 QA | `Game/{PzBuildingDetails,CityChunkStreamer,UrbanInteriorLayer,ModelRegistry,CombatFeedbackLayer,SmokeTestRunner}.cs`、`Core/World/{UrbanCityGenerator,MetroCityGenerator,InteriorCollisionHelper}.cs`、`Data/assets.json` | 参考 *Project Zomboid* 完成 3 轮 × 12 张（共 **36 张**）实机游玩截图巡检与修复：新增带框冷暖透光窗户、门框过梁、屋顶女儿墙/HVAC、住宅草坪+`1.04m`木栅栏+步道、商超停车位白线、工业黄黑边装卸坪；补登 `prop_bath_sink`/`prop_bed_bunk` 并丰富 5 类建筑室内陈设（调整客厅沙发餐桌间距）；室内家具干燥柔和材质分流；确定性横纵黄虚线 + 四向平行斑马线；细化尖啸声波环并增加建筑伤害飘字防重叠散布；`dotnet build` 0/0，`dotnet test` **52/52** 通过，180 帧压测稳锁 **60 FPS（16.66 mspf）** |
| 2026-12-28 | 准备推送 GitHub | `.gitignore`、`README.md`、`Assets/Models/LICENSES.md`、`INVENTORY.md` | 补齐 `.gitignore`（排除 `Builds/` 与原始 `.zip`）、新增 `README.md`、更新 9 套 CC0 资产许可台账，初始化 Git 仓库并关联 `https://github.com/seaofstones-zjl/Fantasy-City.git` |
