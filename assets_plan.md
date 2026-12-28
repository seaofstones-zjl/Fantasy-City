# assets_plan.md — 开源 3D 模型（CC0 `.glb`）清单与自动接入方案

本文件定义《雨夜基地防线》的开源 3D 资产选型、目录映射、`Data/assets.json` 配置规范、自动获取/校验管线，以及同屏 200+ 丧尸的雨夜材质统一与骨骼 LOD 性能规范。

## 1. 版权红线与选型原则

- **严格限定 CC0 1.0 Public Domain（公共领域）**：可自由商用、修改、重新分发，无强制署名风险，彻底避免素材授权纠纷。
- **格式优先顺序**：原生 `.glb` / `.gltf`（Godot 4 零转换直读）> `.fbx` / `.blend`（若本机安装 Blender，由脚本无头批量转 Y-up `.glb`）。
- **低模风格统一**：优先选用风格清爽、色块明快、顶点数低的低模包（Kenney / Quaternius），在暗夜冷蓝环境光下搭配暖色探照灯与轻微湿地高光，能以极低性能成本做出高可读性雨夜质感。

## 2. 推荐 CC0 开源模型包与目录映射

| 资产类别 | 推荐 CC0 资源包 | 官方来源 | 原生格式 | 落盘目录 | 用途说明 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **丧尸与特感** | Quaternius *Animated Zombie Pack* / *Zombie Apocalypse Kit* | [quaternius.com](https://quaternius.com) / [quaternius.itch.io](https://quaternius.itch.io) | FBX / OBJ / Blender（社区镜像含 `.glb`，如 `poly.pizza` 或 `trebeljahr/quaternius-showcase`） | `Assets/Models/Zombies/` | 普通追击丧尸、奔跑敏捷丧尸、重甲/精英尸变体（带 Idle / Walk / Run / Attack / Death 骨骼动画） |
| **玩家与幸存者 NPC** | Kenney *Mini Characters* / *Blocky Characters*（或 Kay Lousberg 合作 CC0 角色包） | [kenney.nl](https://kenney.nl) / [kaylousberg.com](https://kaylousberg.com) | `.glb` / `.gltf` / FBX | `Assets/Models/Characters/` | 玩家主角、基地警戒/维修/医疗幸存者 NPC，风格统一且极轻量 |
| **现代枪械与弹药** | Kenney *Blaster Kit*（首选原生 `.glb`）；可选 Quaternius *Ultimate Gun Pack*（偏写实低模） | [kenney.nl](https://kenney.nl) / [quaternius.com](https://quaternius.com) | `.glb` / `.gltf` | `Assets/Models/Weapons/` | 突击步枪、霰弹枪、冲锋枪、手枪、弹匣与枪口附件 |
| **基地防御与生存物件** | Kenney *Survival Kit* | [kenney.nl](https://kenney.nl) | `.glb` / `.gltf` | `Assets/Models/Buildings/` | 木墙、栅栏、路障、铁门、工作台、物资箱、营火/照明架、医疗箱 |
| **城市街区与道路** | Kenney *City Kit (Commercial / Roads / Suburban)* | [kenney.nl](https://kenney.nl) | `.glb` / `.gltf` | `Assets/Models/Props/` | 城市道路、人行道、街区建筑外壳、路灯、车辆掩体、街边道具 |

## 3. `Data/assets.json` 标准配置示例

`Game/ModelRegistry.cs` 通过 `IDataSource` 读取 `Data/assets.json` 实现**数据驱动模型绑定**。当目标 `.glb` 文件存在且合法时优先实例化；缺失时自动按 `fallback_shape` 构建程序化风格化组合低模灰盒，**零代码改动即可随时热替换正式模型**。

```json
{
  "version": 1,
  "assets": [
    {
      "id": "player",
      "glb_path": "res://Assets/Models/Characters/survivor_main.glb",
      "scale": 1.0,
      "rotation_offset_deg": [0.0, 180.0, 0.0],
      "y_offset": 0.0,
      "animations": {
        "idle": "Idle",
        "walk": "Walk",
        "run": "Run",
        "attack": "Shoot",
        "death": "Death"
      },
      "fallback_shape": "survivor_capsule",
      "lod_tier": "hero"
    },
    {
      "id": "zombie_basic",
      "glb_path": "res://Assets/Models/Zombies/zombie_walker.glb",
      "scale": 1.0,
      "rotation_offset_deg": [0.0, 180.0, 0.0],
      "y_offset": 0.0,
      "animations": {
        "idle": "Idle",
        "walk": "Walk",
        "run": "Run",
        "attack": "Attack",
        "death": "Death"
      },
      "fallback_shape": "zombie_box",
      "lod_tier": "crowd"
    },
    {
      "id": "m4a1",
      "glb_path": "res://Assets/Models/Weapons/rifle_a.glb",
      "scale": 1.0,
      "rotation_offset_deg": [0.0, 90.0, 0.0],
      "y_offset": 1.2,
      "animations": {},
      "fallback_shape": "rifle_block",
      "lod_tier": "prop"
    },
    {
      "id": "shotgun_870",
      "glb_path": "res://Assets/Models/Weapons/shotgun_a.glb",
      "scale": 1.0,
      "rotation_offset_deg": [0.0, 90.0, 0.0],
      "y_offset": 1.2,
      "animations": {},
      "fallback_shape": "shotgun_block",
      "lod_tier": "prop"
    },
    {
      "id": "wall_cover",
      "glb_path": "res://Assets/Models/Buildings/fence_wood.glb",
      "scale": 1.0,
      "rotation_offset_deg": [0.0, 0.0, 0.0],
      "y_offset": 0.0,
      "animations": {},
      "fallback_shape": "cover_block",
      "lod_tier": "static"
    },
    {
      "id": "crate_prop",
      "glb_path": "res://Assets/Models/Buildings/crate.glb",
      "scale": 1.0,
      "rotation_offset_deg": [0.0, 0.0, 0.0],
      "y_offset": 0.0,
      "animations": {},
      "fallback_shape": "crate_block",
      "lod_tier": "static"
    }
  ]
}
```

### 字段说明
- `id`：逻辑资产 ID，与 `Core/` 实体或 `Data/weapons.json`、`Data/buildings.json` 对应。
- `glb_path`：Godot 资源路径（位于 `res://Assets/Models/` 下）。
- `scale` / `rotation_offset_deg` / `y_offset`：用于一键对齐不同作者包的尺寸、朝向（统一前向 `+Z` / `-Z` 约定）和脚底贴地高度。
- `animations`：将项目统一状态机键名（`idle` / `walk` / `run` / `attack` / `death`）映射到 `.glb` 内实际的 `AnimationPlayer` 剪辑名。
- `fallback_shape`：缺失 `.glb` 时的程序化兜底低模样式（区分玩家、丧尸、枪械与建筑掩体轮廓）。
- `lod_tier`：性能分级标签（`hero` 始终全帧率 / `crowd` 适用骨骼距离 LOD / `prop` & `static` 静态合批）。

## 4. 自动化获取与零阻塞管线（`Tools/fetch_cc0_assets.ps1`）

为了尽可能由 Antigravity 自动完成资产落地并保证过程安全可靠，`Tools/fetch_cc0_assets.ps1` 应遵循以下流程：

1. **目录初始化**：自动创建 `Assets/Models/{Characters,Zombies,Weapons,Buildings,Props}` 目录结构。
2. **直连拉取可下载 CC0 资源**：从配置的官方或可直连镜像 URL 列表下载 `.glb` / `.zip` 资产包到临时缓存并解压归位。若网络受限或个别源需要网页确认，仅输出对应缺失项的官方链接与本地放置路径，**不中断其他已成功资产**。
3. **`.glb` 二进制魔数头校验**：逐个检查文件前 4 字节是否为 ASCII `glTF`（`0x67 0x6C 0x54 0x46`）以及文件大小合理性，自动剔除错误下载的 HTML 报错页或损坏文件。
4. **可选 Blender 无头批量转换**：检测到本机安装 `blender` 且存在 `.fbx` / `.blend` 源包时，自动调用 `blender --background --python ...` 批量导出 Godot 标准 Y-up `.glb`（勾选应用变换与骨骼动画）。
5. **自动生成版权清单**：输出 `Assets/Models/LICENSES.md`，逐文件记录来源名称、作者、URL、License（`CC0 1.0`）与校验时间。
6. **零依赖兜底**：无论脚本是否执行完毕或下载了多少模型，`Game/ModelRegistry.cs` 均能无缝回退至程序化组合灰盒模型，**绝不阻塞 Task 1–6 的开发、编译与 xUnit 无头测试**。

## 5. 雨夜视觉统一与 200+ 同屏性能规范

### 5.1 材质后处理与高对比可读性
- **统一湿地微反光**：`ModelRegistry` 在实例化 `.glb` 时，按类别轻度覆写 `StandardMaterial3D` 的 `Roughness`（路面/建筑约 `0.35–0.55`、角色衣物 `0.70–0.85`），营造雨夜微湿质感。
- **冷暖光强对比**：环境光保持暗夜冷蓝灰基调，基地探照灯、街道路灯、篝火/警示灯与枪口火光采用暖黄/琥珀/冷红高对比色，确保斜 45° 视角下敌人轮廓与战线一眼可辨。
- **受击反馈统一覆写**：所有实体（无论 `.glb` 还是兜底低模）预留共享的受击闪白材质/Shader 参数（持续约 `0.06–0.08s`），保证射击反馈锐利干脆。

### 5.2 同屏 200+ 丧尸骨骼动画距离分级 LOD

| 距离相机区间 | 档位 | 动画更新策略 | 目标上限 / 备注 |
| :--- | :--- | :--- | :--- |
| **`< 20m`** | 近景（高精） | 全帧率更新 `AnimationPlayer` 与骨骼蒙皮 | 优先保证主角周围交战区丝滑打击感 |
| **`20m – 35m`** | 中景（降频） | 每 `2–3` 帧步进一次动画（或 15–20Hz 更新） | 显著降低 Godot CPU 骨骼蒙皮开销 |
| **`> 35m` 或活跃蒙皮 `> 80–100`** | 远景（降载） | 冻结骨骼在关键帧姿势 / 切换无骨骼简化网格或仅保留程序化摇晃 | 确保 200+ 尸潮同屏时仍能稳定维持高帧率 |
