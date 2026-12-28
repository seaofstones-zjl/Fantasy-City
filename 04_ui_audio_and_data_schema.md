# 04_UI_AUDIO_AND_DATA_SCHEMA.md — UI 布局、音效层级与 JSON 数据契约

本文档定义游戏的界面交互、音效混音层级以及 `Data/*.json` 标准字段结构，确保 Antigravity 在 Task 1–6 中编写的配置表与 `Core/` 解析代码前后完全兼容。

## 1. 斜 45° 俯视角战术 HUD 布局

所有 UI 均通过 `Game/HudBuilder.cs` 纯代码构建（采用暗色半透明磨砂面板 + 高对比度战术琥珀色/警示红配色）：

- **顶部中央（世界压迫感核心区）**
  - 当前天数（如 `DAY 03`）+ 状态横条：**白天备战倒计时**（琥珀色进度条，显示 `距离尸潮来袭 02:45`）或 **尸潮攻城剩余数**（血红色脉冲条，显示 `剩余丧尸 42 / 65`）。
  - 紧贴下方显示 **全城幸存者追踪**：`基地 NPC: 3 | 野外存活: 11 | 已尸变: 4`（随天数减少，直观传递紧迫感）。
- **左下角（玩家生存状态）**
  - 生命值条、体力/翻滚冷却条、当前所在区域安全度（基地内 / 危险街区）。
- **右下角（武器与战斗反馈）**
  - 当前主/副武器图标与名称、强化等级（如 `M4A1 Lv.3 [穿透][燃烧]`）、大号弹药读数（`30 / 180`）与 3 个战术消耗品快捷槽（`Q` 燃烧瓶 / `E` 诱饵 / `G` 医疗包）。
- **底部居中（基地建造快捷栏）**
  - 按 `B` 键进入/退出建造模式，显示 `1` 木墙、`2` 加固门、`3` 铁丝网、`4` 探照灯、`5` 哨戒塔、`6` 拆除/维修，悬停显示所需废金属/零件数量。
- **弹窗面板（暂停或安全区内呼出）**
  - **工作台面板（`U`）**：武器强化树、词条装配与弹药合成。
  - **基地 NPC 面板（`N`）**：查看每名已招募 NPC 的职业、血量、感染度，并一键切换岗位（`警戒` / `维修` / `医疗`）。

## 2. 音效分层与混音设计（Godot AudioBus）

在代码中建立 4 条独立音频总线，避免大波尸潮开火时声音糊成一团：
1. `Ambient`（环境层，-10 dB）：持续雨声循环 + 远方低频雷鸣，夜晚尸潮时叠加低沉心跳/警报底噪。
2. `Combat`（战斗层，0 dB，限制同帧最大并发数 8）：枪声（按武器区分频段）、命中肉体/护甲反馈音、丧尸嘶吼、拍门木裂声。
3. `Alert`（预警层，+2 dB）：尸潮来临防空警报、建筑被砸破警报、野外 NPC 无线电求救滴答声、基地内感染警告。
4. `UI`（界面层，-4 dB）：开箱拉链声、建造钉锤声、武器升级金属咔哒声（直接使用 Kenney UI Audio / Impact Sounds）。

## 3. 标准 JSON 数据表契约（`Data/`）

Antigravity 在创建和读取 `Data/*.json` 时遵循以下字段结构，后续新增装备、建筑或丧尸只需追加 JSON 条目，无需改核心代码：

### `Data/weapons.json`
```json
[
  {
    "id": "m4a1",
    "name": "M4A1 突击步枪",
    "slot": "primary",
    "damage": 24,
    "fireRate": 9.5,
    "magazineSize": 30,
    "reloadTime": 1.8,
    "pellets": 1,
    "spreadDeg": 2.5,
    "range": 24.0,
    "knockback": 1.2,
    "noiseRadius": 18.0,
    "pierceCount": 0,
    "modelKey": "AssaultRifle_1"
  },
  {
    "id": "shotgun_870",
    "name": "警用泵动霰弹枪",
    "slot": "primary",
    "damage": 16,
    "fireRate": 1.25,
    "magazineSize": 6,
    "reloadTime": 2.4,
    "pellets": 6,
    "spreadDeg": 16.0,
    "range": 11.0,
    "knockback": 4.5,
    "noiseRadius": 24.0,
    "pierceCount": 0,
    "modelKey": "Shotgun_1"
  }
]
```

### `Data/buildings.json`
```json
[
  {
    "id": "wood_barricade",
    "name": "木质路障",
    "maxHp": 180,
    "breakCost": 18.0,
    "blocksMovement": true,
    "blocksSight": false,
    "requiresPower": false,
    "cost": { "scrap": 10, "parts": 0 }
  },
  {
    "id": "reinforced_door",
    "name": "加固铁门",
    "maxHp": 320,
    "breakCost": 28.0,
    "blocksMovement": false,
    "blocksZombie": true,
    "requiresPower": false,
    "cost": { "scrap": 20, "parts": 4 }
  },
  {
    "id": "sentry_turret",
    "name": "自动哨戒塔",
    "maxHp": 220,
    "breakCost": 45.0,
    "blocksMovement": true,
    "requiresPower": true,
    "fireRange": 14.0,
    "damage": 15,
    "fireRate": 4.0,
    "cost": { "scrap": 35, "parts": 12, "electronics": 6 }
  }
]
```

### `Data/zombies.json`
```json
[
  {
    "id": "walker",
    "name": "普通行尸",
    "unlockDay": 1,
    "maxHp": 70,
    "speed": 2.6,
    "damage": 12,
    "structureDamageMultiplier": 1.0,
    "flankWeight": 0.0,
    "modelKey": "Zombie_Basic"
  },
  {
    "id": "flanker",
    "name": "敏捷潜行者",
    "unlockDay": 8,
    "maxHp": 85,
    "speed": 4.4,
    "damage": 18,
    "structureDamageMultiplier": 0.8,
    "flankWeight": 6.5,
    "modelKey": "Zombie_Runner"
  },
  {
    "id": "breacher",
    "name": "破门巨尸",
    "unlockDay": 4,
    "maxHp": 260,
    "speed": 2.1,
    "damage": 24,
    "structureDamageMultiplier": 3.0,
    "flankWeight": 0.0,
    "modelKey": "Zombie_Brute"
  }
]
```

### `Data/waves.json`
```json
[
  {
    "day": 1,
    "prepSeconds": 240,
    "isBloodMoon": false,
    "hpScale": 1.0,
    "speedScale": 1.0,
    "totalCount": 25,
    "composition": { "walker": 1.0 }
  },
  {
    "day": 3,
    "prepSeconds": 240,
    "isBloodMoon": true,
    "hpScale": 1.25,
    "speedScale": 1.08,
    "totalCount": 55,
    "composition": { "walker": 0.75, "breacher": 0.25 }
  },
  {
    "day": 8,
    "prepSeconds": 240,
    "isBloodMoon": false,
    "hpScale": 1.7,
    "speedScale": 1.18,
    "totalCount": 90,
    "composition": { "walker": 0.5, "breacher": 0.2, "flanker": 0.3 }
  }
]
```
