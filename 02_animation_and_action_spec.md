# 02_ANIMATION_AND_ACTION_SPEC.md — 角色、丧尸、NPC 动作与打击感规格

本文档定义所有实体的动作状态机、动画混合规则与战斗打击感参数，**全部直接对齐 Quaternius 开源骨骼动作库**（`Zombie Apocalypse Kit` 与 `Universal Animation Library 1 & 2`），确保 Godot 4 导入后零重定向障碍。

## 1. 动画来源与骨骼复用策略

- **基础开箱动作**：`Quaternius Zombie Apocalypse Kit` 自带 4 名可玩角色（每人 20 套基础动作）、4 种丧尸敌人和 2 只丧尸犬，满足前期快速落地。
- **进阶全套动作**：接入 `Quaternius Universal Animation Library`（120+ 动作，含 8 向移动、慢跑、冲刺、持枪战斗、死亡）与 `Universal Animation Library 2`（130+ 动作，含近战连击、翻越、丧尸步态），两者均已做过 Godot 4 导出测试且提供关闭 Root Motion 的版本，最适合俯视角代码驱动位移。
- **核心原则**：**全部使用 In-Place（非 Root Motion）动画**，位移严格由 `Core/` 模拟层速度驱动，避免动画位移与 `WorldGrid` 网格碰撞脱节。

## 2. 玩家动作状态机（上下半身分离混合）

斜 45° 俯视角射击最关键的质感是**“边往左退、边朝右开枪”**，在 Godot 4 的 `AnimationTree` 中使用 `BoneMap / SkeletonMask` 将角色拆为两层：

### 下半身状态（移动层）
| 状态 | 触发条件 | 对应动作资产 | 过渡时间 |
| :--- | :--- | :--- | :--- |
| `Idle` | 速度 < 0.1 | `Idle_Gun` / `Idle_Melee` | 0.15s |
| `Locomotion_8Dir` | 移动中（按角色朝向与速度夹角映射到 8 方向 BlendSpace2D） | `Walk/Run` 8 向移动（前进/后退/左右横移） | 0.12s |
| `Sprint` | 按住 Shift 且未开火 | `Sprint_Forward` | 0.10s |
| `DodgeRoll` | 按 Space 翻滚（0.35s 无敌帧） | `Roll_Forward` | 0.05s |
| `Dead` | HP <= 0 | `Death_Back` | 0.08s |

### 上半身状态（覆盖混合层，权重 1.0）
| 状态 | 触发条件 | 对应动作与关键帧事件 |
| :--- | :--- | :--- |
| `Aim_Idle` | 持枪瞄准 | 按武器类型切换 `Rifle_Aim` / `Pistol_Aim` / `Shotgun_Aim` |
| `Fire_Recoil` | 开火触发 OneShot 叠加 | 枪身与肩膀后坐力抖动（0.08–0.15s），第 0 帧触发枪口火光、弹道线、抛壳与枪声 |
| `Reload` | 按 R 或空仓自动触发 | `Reload_Rifle` / `Reload_Pistol`，进度条与动作时长严格绑定武器 `reloadTime` |
| `Melee_Swing` | 持近战或右键紧急推击 | `Melee_Slash` / `Push`，动作 25%–55% 区间开启扇形伤害与强击退判定 |
| `Interact_Build` | 搜刮物资箱 / 建造维修 | `Interact_Crouch` / `Hammer_Work`，持续播放直到读条结束 |

## 3. 丧尸与特感动作状态机

| 状态 | 适用类型 | 动画表现与逻辑同步 |
| :--- | :--- | :--- |
| `Wander` | 全部 | 慢速拖行步态（`Zombie_Walk`），播放速率按随机系数 `0.85–1.15` 微调，避免尸群齐步走 |
| `Alert_Scream` | 普通 / 尖啸者 | 发现目标或尖啸召唤时播放 0.6s 仰头嘶吼（尖啸者触发扩散红环特效） |
| `Chase` | 普通 / 跑尸 / 潜行者 | 普通用快步扑行，跑尸与潜行者用前倾疾跑（`Zombie_Run`） |
| `Attack_Melee` | 全部近战丧尸 | `Zombie_Attack` / `Bite`，动作 40% 帧结算伤害与 NPC 感染检定 |
| `Attack_Barricade` | 攻城破障期 | 面对墙/门时循环播放双手砸门动作，每次砸击帧触发木屑/火花粒子与受击音效 |
| `Attack_Spit` | 吐酸者 | 停步蓄力 0.5s 后前倾喷吐酸液抛射物，落地生成腐蚀毒潭 |
| `Hit_Stagger` | 全部 | 受强击退武器（霰弹/重击）命中时播放 0.2s 后仰硬直并打断攻击前摇 |
| `Death` | 全部 | 播放倒地死亡动画，尸体保留 8 秒后渐隐回收进 `EntityViewPool` 对象池 |

## 4. 基地 NPC 动作状态机

基地 NPC 直接复用与玩家相同的 `Universal Animation Library` 骨骼，通过状态驱动：
- `Guard_Aim` / `Guard_Fire` / `Guard_Reload`：在分配的防线点位朝目标自动旋转、点射并在弹药耗尽时自动跑向弹药箱补给。
- `Repair_Wall`：工程师或维修岗 NPC 跑到残血建筑旁播放 `Hammer_Work`，每秒恢复建筑耐久并冒出火花/绿字。
- `Heal_Ally`：医生走到受伤队友身旁播放 `Interact_Heal`。
- `Downed_Infected` → `Turn_Zombie`：被咬后感染度达 100% 时播放抽搐倒地（1.5s 警告红圈），随后原地替换为敌对丧尸材质与 AI。

## 5. “突出攻击爽感”的 5 项必做打击感细节

即使在灰盒阶段（Task 1–4），以下 5 项反馈必须全部用代码做实，决定射击是否上头：
1. **命中受击白闪（Hit Flash）**：丧尸受击瞬间材质叠加 0.08s 高亮白色/红边自发光。
2. **物理击退与硬直（Knockback）**：霰弹枪和重火力把尸群明显轰退半格到一格，能实打实把拍门的丧尸从门前轰开。
3. **微量顿帧与震屏（Hitstop & Trauma Shake）**：霰弹近距暴击或击杀精英时给 25–40ms 局部特效顿帧 + 相机高频衰减微震。
4. **瞬时弹道与抛壳（Tracer & Shell Eject）**：每一发子弹都有 0.05s 亮黄曳光弹道线，枪口闪光实时照亮周围地面 1 帧，枪侧弹出旋转金属弹壳。
5. **清晰伤害数字与弱点反馈**：普通命中白字、暴击/弱点放大金红字、建筑受损跳橙色耐久警报。
