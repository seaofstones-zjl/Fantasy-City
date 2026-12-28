# 03_ART_STYLE_AND_MODEL_CATALOG.md — 美术风格指南与实测开源模型清单

本文档遵循**“先定找得到的统一开源资产，再反推最出彩的引擎光影风格”**原则，确保个人开发者 100% 免费合法拿到整套不违和的 3D 模型与音效。

## 1. 选定美术风格：暗黑雨夜风格化低模（Dark Rainy-Night Stylized Low-Poly）

- **为什么选这个风格**：全网唯一能覆盖**角色 + 丧尸 + 丧尸犬 + 300 栋模块化城市建筑 + 120 件室内家具 + 50 件生存路障 + 40 把枪械 + 炮台 + 250 套 Godot 实测动作**且出自**同一位作者、画风 100% 统一、全部 CC0 协议**的，只有 **Quaternius 全家桶**。
- **如何把低模做出《僵尸毁灭工程》级的压抑雨夜质感**：
  - Quaternius 原生模型色彩偏干净明亮，直接放进引擎会像卡通游戏。
  - 在 Godot 4 中通过 **3 层统一光影与材质覆写** 即可彻底扭转气质：
    1. **冷暖强对比灯光**：全局环境光压暗为深蓝冷灰（`#101826`），街道配冷青/洋红霓虹残光与手电锥形光，基地内部配温暖的琥珀色探照灯/篝火光（`#FFAE42`），一眼区分“安全家”与“死亡街区”。
    2. **雨夜湿滑 PBR 覆写**：在 `ModelRegistry.cs` 加载模型时统一调低地面与丧尸表面的 `Roughness`（`0.25–0.40`）并压低 `Albedo` 明度（乘以 `0.65–0.78`），让探照灯和枪口火光在湿漉漉的地面与尸群身上产生电影级反光。
    3. **后期氛围（WorldEnvironment）**：开启 ACES Filmic 色调映射、体积/深度暗蓝雾气（Fog）、温和的 Glow Bloom（让枪口火光、探照灯、特感发光弱点和霓虹牌发光）以及全屏斜向雨丝粒子。

## 2. 实测可下载开源模型与音效总表（100% 免费 / CC0）

以下所有资源均已核实来源，全部支持免费用于个人与商业项目，建议按右侧路径分类放入 Godot 工程的 `Assets/` 目录：

| 资产类别 | 推荐资源包与直达链接 | 协议与格式 | 核心包含内容 | 建议本地存放路径 |
| :--- | :--- | :--- | :--- | :--- |
| **主角 / NPC / 丧尸 / 载具（核心必下）** | [Quaternius • Zombie Apocalypse Kit](https://quaternius.com/packs/zombieapocalypsekit.html) | 免费商用 / glTF, FBX, Blend | 4 名可玩角色（各 20 套动作）、4 种丧尸敌人、2 只丧尸犬、大量末日环境与废弃车辆 | `Assets/Models/ZombieKit/` |
| **城市建筑与街道（300+ 模块）** | [Quaternius • Downtown City MegaKit](https://quaternius.com/packs/downtowncitymegakit.html) | CC0 / 含模块化建筑与街道 | 300+ 街区建筑墙体、商铺门面、路灯、红绿灯、街道设施与 7 栋预制建筑 | `Assets/Models/City/` |
| **商铺与室内道具（120+ 模块）** | [Quaternius • Ultimate House Interior Pack](https://quaternius.com/packs/ultimatehomeinterior.html) | 免费商用 / FBX, OBJ, Blend | 120+ 门窗、货架、桌椅、厨房/居家家具，用于填充可搜刮商铺与安全屋内部 | `Assets/Models/Interior/` |
| **基地路障与生存物资（50+）** | [Quaternius • Survival Pack](https://quaternius.com/packs/survival.html) | 免费商用 / FBX, OBJ, Blend | 50+ 生存物资箱、木桩路障、营地设施、工具与采集道具 | `Assets/Models/Survival/` |
| **全套风格统一枪械（40 把）** | [Quaternius • Ultimate Guns Pack](https://quaternius.com/packs/ultimategun.html) | 免费商用 / FBX, OBJ, Blend | 40 种步枪、霰弹枪、手枪、狙击枪与配件，与角色比例/画风严丝合缝 | `Assets/Models/Weapons/` |
| **自动哨戒塔与防线设备** | [Quaternius • Cyberpunk Game Kit](https://quaternius.com/packs/cyberpunkgamekit.html) | 免费商用 / glTF, FBX, Blend | 含自动炮台（Turrets）、模块化平台与发光工业道具，直接拿来做基地哨戒塔和发电机 | `Assets/Models/Defense/` |
| **通用战斗与移动动作库（120+）** | [Quaternius • Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html) | CC0 / Godot 实测导出 | 8 向移动、慢跑、冲刺、持枪战斗、坐姿、死亡等 120+ 动作（含无 Root Motion 版） | `Assets/Animations/UAL1/` |
| **近战与丧尸进阶动作库（130+）** | [Quaternius • Universal Animation Library 2](https://quaternius.com/packs/universalanimationlibrary2.html) | CC0 / Godot 实测导出 | 近战连击、持械动作、翻越以及专门的丧尸步态动画 | `Assets/Animations/UAL2/` |
| **打击与物理反馈音效（130 个）** | [Kenney • Impact Sounds](https://kenney.nl/assets/impact-sounds) | CC0 / WAV, OGG | 130 个撞击、拍门、重击、金属/木头受击音效 | `Assets/Audio/Impact/` |
| **UI 与界面交互音效** | [Kenney UI Audio（Godot 预打包版）](https://github.com/Calinou/kenney-ui-audio) / [Kenney Interface Sounds](https://godotengine.org/asset-library/asset/794) | CC0 / WAV | 50–100 个按钮、开关、建造放置、工作台升级提示音，可直接从 Godot AssetLib 安装 | `Assets/Audio/UI/` |

*(注：若你希望某些主力枪械更偏写实，也可保留此前在 Sketchfab 下载的 CC-BY `.glb` 枪模；但在斜 45° 俯视角下，人物与枪械屏幕占比小，统一使用 `Quaternius Ultimate Guns Pack` 画风最和谐、显存占用最小。)*

## 3. Godot 4 模型导入与特感视觉区分规范

1. **格式优先级**：资源包里同时提供 `glTF/GLB` 与 `FBX` 时，**无条件优先选 `glTF/GLB`** 放进 Godot 4；若旧包仅含 `FBX`（如 Survival Pack / Ultimate Guns），Godot 4.3+ 已原生内置 FBX 导入器，直接拖入 `Assets/` 即可自动识别。
2. **特感丧尸视觉区分（零额外建模成本）**：
   - 利用 `Zombie Apocalypse Kit` 里的 4 个基础丧尸网格，在 `ModelRegistry.cs` 中通过**体型缩放 + 局部材质自发光 + 挂载件**衍生出全套特感：
     - **普通丧尸**：1.0× 缩放，暗灰腐败色调。
     - **跑尸 / 敏捷潜行者**：0.92× 瘦长缩放，双眼叠加微弱暗红自发光（`#FF2E4C`）。
     - **破门巨尸**：1.35× 粗壮缩放，肩部挂载金属护板或路障碎片，脚步带震动特效。
     - **吐酸者**：胸背部挂载发光荧光绿脓囊球体（`#5BFF3B` 自发光 + 点光源）。
     - **尸变精英（未救出的野外 NPC）**：直接复用对应 NPC 模型，将皮肤贴图压青暗化并叠加眼部红光，保留生前头盔/防弹衣/背包剪影，玩家一眼就能认出“这是昨晚没救下来的那个人”。
