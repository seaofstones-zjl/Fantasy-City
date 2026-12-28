# Assets/Models/LICENSES.md — CC0 1.0 开源资产来源台账

本工程已提取并导入的第三方 3D 模型、骨骼动画与音效全部采用 **CC0 1.0（公有领域 / 免费商用）** 授权，未包含任何 `.blend` 源文件或商业受限资产。

最后更新日期：2026-12-28

| 目录 | 资产包名称 | 作者 | 授权协议 | 规模与用途 |
| :--- | :--- | :--- | :--- | :--- |
| `Assets/Models/ZombieKit/` | *Zombie Apocalypse Kit*（2024-03） | Quaternius | CC0 1.0 | 64 个 `.gltf`：主角/NPC（Matt、Lis、Sam、Shaun）、丧尸变体、枪械、路障、物资箱、废车与集装箱 |
| `Assets/Models/Weapons/` | *Ultimate Gun Pack*（2019-07） | Quaternius | CC0 1.0 | 23 个 `.fbx`：备用枪械扩充库 |
| `Assets/Animations/` | *Universal Animation Library 1 & 2* | Quaternius | CC0 1.0 | 2 个 `.glb`（Standard / 无 Root Motion）：通用角色与战斗动作库 |
| `Assets/Models/Defense/` | *Cyberpunk Game Kit* | Quaternius | CC0 1.0 | 10 个 `.gltf`：双联哨戒炮台、发电机、工作台、防爆门与霓虹标牌 |
| `Assets/Models/City/` | *Downtown City MegaKit* | Quaternius | CC0 1.0 | 2 栋城市大楼 + 5 个街头道具（斑马线、花坛、井盖、防撞柱、空调外机）及 PBR 贴图 |
| `Assets/Models/Survival/` | *Survival Pack*（2020-09） | Quaternius | CC0 1.0 | 5 个 `.fbx`：帐篷、篝火、油桶、急救箱与无线电 |
| `Assets/Models/Interior/` | *Ultimate House Interior Pack*（2020-06） | Quaternius | CC0 1.0 | 25 个 `.fbx`：可搜索衣柜/抽屉/冰箱/货架/医药柜/工具柜/书架/床头柜及床、沙发、桌椅、卫厨、灯具与地毯 |
| `Assets/Audio/Impact/` | *Impact Sounds* | Kenney | CC0 1.0 | 130 个 `.ogg`：枪击与受击音效 |
| `Assets/Audio/UI/` | *UI Audio* | Kenney | CC0 1.0 | 51 个 `.wav`：界面按钮与提示音 |

> 注：`Data/assets.json` 中指向未提供外部模型的个别条目（如 `searchlight`、`barbed_wire`、`wall_cover`）会在运行时自动使用 `Game/ModelRegistry.cs` 内置的风格化程序化模型兜底。
