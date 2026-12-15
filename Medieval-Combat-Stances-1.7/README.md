# Medieval Combat Stances (MCS)

## 中文

**项目状态：M0 规格已冻结；工程初始化与 CE API 审计进行中。尚未编译、尚未进行游戏内验证。**

MCS 是面向 RimWorld 1.7 + Combat Extended 的近战姿态与武器熟练度 Mod，优先适配 Medieval Overhaul。MCS 独立实现，不依赖 Combat Stands；Combat Stands 仅作为设计参考。

### M0 功能

- 五种近战姿态：防御、进攻、游击、反击、大师。
- 事件驱动的疲劳系统；疲劳只影响姿态开启与解除，不直接削弱基础近战属性（此项暂定）。
- 格斗技能解锁与五种一次性姿态训练器。
- 所有阵营人形 Pawn 的低开销动态姿态 AI。
- 11 类独立武器熟练度，1–10 级。
- 游戏内 Mod Settings：所有数值参数均可调整。
- CE 负责底层近战计算；MCS 不重做 CE 的伤害、招架、闪避与反击系统。

### 依赖与兼容

- 必需：RimWorld 1.7、Harmony、Combat Extended。
- 优先适配：Medieval Overhaul。
- 姿态与熟练度只适用于人形 Pawn；所有姿态效果只作用于近战。
- 不修改或注入其他 Mod 的 Def；武器分类数据库只保存在 MCS 自己的 Def/XML 中。
- 不包含独立耐力系统。

### 当前状态

当前分支：`agent/gpt62/medieval-combat-stances-20261215-m0`

当前阶段：M0 规格冻结、仓库初始化、CE 1.7 源码接口审计。源码实现、编译和运行测试尚未完成。

### 资产与许可

用户希望复用 Combat Stands 的姿态 PNG 图标。由于本仓库为公开仓库，在确认原作者许可前，不会把第三方 PNG 资源提交到仓库；开发阶段使用临时占位图标。项目自身许可证待确定，未完成许可审查前不发布发行包。

## English

**Status: M0 requirements frozen; repository bootstrap and CE API audit in progress. Not yet compiled or runtime-tested.**

MCS is a melee stance and weapon-mastery mod for RimWorld 1.7 with Combat Extended, prioritizing Medieval Overhaul compatibility. It is an independent implementation and does not depend on Combat Stands; Combat Stands is a design reference only.

### M0 scope

- Five melee stances: Guard, Offense, Skirmish, Counter, and Master.
- Event-driven fatigue. Fatigue gates stance activation and forces stance cancellation at the cap; it does not directly reduce baseline melee stats for now (provisional).
- Melee-skill unlocks and five one-use stance trainers.
- Low-overhead dynamic stance AI for non-player humanlike pawns of all factions.
- Eleven independent weapon-mastery categories, each from level 1 to 10.
- In-game Mod Settings for every numeric parameter.
- CE remains responsible for low-level melee calculations; MCS does not reimplement CE damage, parry, dodge, or riposte systems.

### Dependencies and compatibility

- Required: RimWorld 1.7, Harmony, Combat Extended.
- Priority compatibility: Medieval Overhaul.
- Stances and mastery apply only to humanlike pawns; all stance effects are melee-only.
- No edits or injections into other mods' Defs. Weapon classification data lives only in MCS-owned Def/XML files.
- No separate stamina system.

### Current status

Current branch: `agent/gpt62/medieval-combat-stances-20261215-m0`

Current phase: frozen M0 specification, repository bootstrap, and CE 1.7 source/API audit. Source implementation, compilation, and runtime testing are not complete.

### Assets and licensing

The user requested reuse of Combat Stands stance PNG icons. Because this is a public repository, third-party PNGs will not be committed until the original author's permission is confirmed. Temporary placeholder icons will be used during development. The project's own license remains pending; no release package will be published before license review.
