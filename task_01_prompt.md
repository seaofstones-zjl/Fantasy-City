# Task 1 执行指令（直接复制发给 Antigravity）

```text
请先完整阅读项目根目录的 `ARCHITECTURE.md` 和 `assets_plan.md`，严格遵守其中的全部架构约束与防翻车铁律（特别是：Core/ 零 Godot 依赖、统一通过 IDataSource 读取 Data/*.json、严禁手写复杂 .tscn、单文件控制在 150-350 行、UI 按面板拆到 Game/UI/、所有数值和模型映射放 Data/*.json）。

请**尽可能由你自动完成**环境检查、工程骨架、数据配置、模拟内核、单元测试、表现层代码以及 CC0 开源模型映射/兜底脚本，仅在需要我确认安装缺失运行时或进行 Godot F5 试玩验收时再通知我。

现在开始执行 **Task 1：工程骨架与斜 45° 俯视角核心射击原型（60Hz + 枪口平面瞄准 + .glb/灰盒双模）**，目标是在本机构建一个可编译、有完整 xUnit 单测、且在 Godot 4 (.NET/C#) 中按 F5 就能流畅试玩的最小可玩原型。

### 一、先检查本机环境
1. 在终端检查 `dotnet --version`（确认 .NET 10 SDK 可用，实装为 `10.0.405`）、`Godot_v4.8-stable_mono_win64_console.exe --version`（Windows 上勿直接对 GUI exe 执行 `--version`，需调用同目录 `*_console.exe`）以及 `blender --version`（若 `blender` 未在 PATH 中请提示我，但不阻塞工程文件生成、`dotnet build` 和 `dotnet test`）。
2. 初始化标准解决方案结构 `Game.sln`，包含 3 个项目：
   - `Core/Core.csproj`（net10.0 纯类库，开启 `<Nullable>enable</Nullable>`，零 Godot 引用）
   - `Tests/Tests.csproj`（net10.0 xUnit 测试项目，引用 `Core`）
   - 根目录 Godot 4.8 C# 主项目（引用 `Core`，配置好 `project.godot`）

### 二、数据配置与路径抽象（`Data/*.json` + `Core/Config/`）
1. 创建 `Core/Config/IDataSource.cs` 与 `JsonDataLoader.cs`：
   - `Core/` 严禁硬编码相对路径或引用 `Godot.FileAccess`，统一通过 `IDataSource` 注入读取 JSON（测试端提供文件系统实现，Godot 端提供 `res://Data/` 实现）。
2. 创建 `Data/weapons.json`，包含 2 把手感差异明显的武器：
   - `m4a1`（突击步枪）：高射速、精准单发/连发、弹匣 30、中等击退。
   - `shotgun_870`（泵动霰弹枪）：单次 6 颗弹丸扇形散射、近距高爆发、强击退、弹匣 6。
3. 创建 `Data/world_presets.json`：
   - 定义 `task1_arena` 预设（`40x40` 格、单格尺寸 `1.5m`、外围边界墙、中央预留基地空地与若干街区掩体方块），并预留后续大地图预设结构（如 `city_block_100`）。
4. 创建 `Data/assets.json`：
   - 按 `assets_plan.md` 规范登记 `player`、`zombie_basic`、`m4a1`、`shotgun_870`、`wall_cover`、`crate_prop` 的 `.glb` 目标路径、缩放、旋转/高度偏移、动画名映射与程序化 `fallback_shape` 参数。

### 三、纯 C# 模拟内核（`Core/`）
实现 **60Hz 固定步长**（`FixedDt = 1/60f`）模拟内核，保持小文件拆分（150-350 行/文件）：
- `Core/Math/Vec2.cs` & `GridPos.cs`：基础二维向量与格子坐标。
- `Core/World/WorldGrid.cs`：从 `Data/world_presets.json` 初始化 `40x40` 灰盒测试街区（含边界墙与掩体格碰撞判定）。
- `Core/Combat/WeaponConfig.cs`、`WeaponState.cs` & `CombatSystem.cs`：经 `IDataSource` 加载 `Data/weapons.json`；实现开火冷却、枪口高度平面（`y = 1.2m`）弹道射线/散射命中、换弹、距离衰减伤害与击退位移。
- `Core/Entities/PlayerState.cs` & `ZombieState.cs`：玩家移动与碰撞、基础丧尸直线追击 + 简易分离推挤 + 近战攻击玩家（AI 决策/分离逻辑支持按 10Hz 子步频或按需降频调度）。
- `Core/GameSimulation.cs`：统一管理 60Hz 固定步长 Tick、定时刷出测试丧尸波次，以及 `OnShotFired`、`OnZombieHit`、`OnZombieKilled`、`OnPlayerDamaged` 事件。

### 四、xUnit 无头单元测试（`Tests/CombatAndWorldTests.cs`）
编写并跑通至少 6 个核心单测：
1. 通过 `IDataSource` 成功加载 `Data/weapons.json` 与 `Data/world_presets.json`，且 2 把武器参数合法。
2. 60Hz 固定步长推进稳定（连续推进 600 Tick 无 NaN/异常，计时精确推进 10s）。
3. 玩家开火消耗弹药、弹匣空后无法开火、换弹完成后恢复满弹匣。
4. 枪口高度平面弹道命中丧尸造成扣血、击退位移，并在血量归零时触发 `OnZombieKilled`。
5. 霰弹枪单次射击发射多颗弹丸且对近距目标伤害高于远距。
6. 玩家与丧尸移动不会穿透 `WorldGrid` 边界和掩体格。

### 五、Godot 4 表现层（`Game/` 与极简 `Scenes/Main.tscn`）
- `Scenes/Main.tscn` 仅包含一个 `Node3D` 根节点并挂载 `Game/GameRoot.cs`，其余全部由 C# 代码动态生成：
- `Game/IsoCameraRig.cs`：斜 45° 俯视角正交或窄 FOV 透视相机，平滑跟随玩家，支持鼠标滚轮缩放与开火轻微震屏。
- `Game/InputController.cs`：`WASD` 相对相机方向移动、鼠标射线投射到**枪口高度平面（`y = 1.2m`）**控制角色朝向以消除近距视差、左键按住/点射开火、`1/2` 切枪、`R` 换弹。
- `Game/ModelRegistry.cs`：读取 `Data/assets.json`，优先加载 `Assets/Models/*.glb` 并自动归一化缩放/朝向与雨夜微反光材质；文件缺失时自动生成**风格化组合低模灰盒**（玩家/丧尸具备身体、头部、朝向标识与手持枪管区别，掩体带边缘倒角/高对比色带），后续放入开源 `.glb` 无需改代码。
- `Game/WorldRenderer.cs` & `Game/EntityViewPool.cs`：冷色暗夜蓝灰地面网格 + 暖色路灯氛围光（高对比可读性）；对角色位置与朝向执行渲染层插值（Lerp）；实现枪口闪烁火光、瞬时弹道线（Tracer）、丧尸受击白闪和击退表现。
- `Game/UI/HudRoot.cs` & `Game/UI/CombatHudPanel.cs`：纯代码模块化构建极简 HUD，显示玩家血量、当前武器与弹药、换弹进度、击杀数、当前帧率（FPS）及操作提示。
- 若方便，同步生成 `Tools/fetch_cc0_assets.ps1` 骨架脚本（详见 `assets_plan.md`），但不阻塞编译与测试。

### 六、完成标准（必须全部满足后再汇报）
1. 在终端运行 `dotnet build` 且 **0 Error**，运行 `dotnet test` 且 **全部测试通过**。
2. 汇报本次新建的文件清单、测试结果，同步更新 `INVENTORY.md`，并给我一份在 Godot 4.8 编辑器里按 **F5** 试玩验收的 5 项检查清单（含：60Hz 插值走位顺滑度、枪口平面近距瞄准精准度、两把枪手感差异、雨夜冷暖光可读性、`.glb` 兜底模型渲染）。
```
