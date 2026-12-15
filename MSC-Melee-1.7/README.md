# MSC: Melee

## 中文

**项目状态：M0 规格已冻结；工程骨架此前已通过 CI 编译；当前正在实现姿态状态、疲劳与 Gizmo，等待本轮 CI。尚未进行游戏内验证。**

MSC 是统一近战/远程战斗体系。**MSC: Melee** 与 **MSC: Range** 是同一体系下的两个独立模块：

- **MSC: Melee**：近战姿态、近战疲劳、近战武器熟练度。
- **MSC: Range**：远程战斗模块，作为同体系的兄弟模块规划；本目录不包含其实现。
- 两个模块共享命名、版本、文档与 API 设计约定，但保持独立安装；当前不建立硬依赖或强制公共核心。
- 近战疲劳目前只属于 MSC: Melee。是否与远程模块共享疲劳，留待 MSC: Range 规格确定。

### M0 功能范围

- 五种近战姿态：防御、进攻、游击、反击、大师。
- 事件驱动疲劳：近战攻击尝试、实际受到近战命中时累积；持续时间恢复；达到上限解除姿态。
- 格斗技能解锁与五种一次性姿态训练器。
- 所有非玩家阵营人形 Pawn 的低开销动态姿态 AI。
- 11 类独立武器熟练度，1–10 级。
- 游戏内 Mod Settings：所有数值参数均可调整。
- CE 负责底层近战计算；MSC: Melee 不重做 CE 的伤害、招架、闪避与反击系统。

### 依赖与兼容

- 必需：RimWorld 1.7、Harmony、Combat Extended。
- 优先适配：Medieval Overhaul。
- 姿态与熟练度只适用于人形 Pawn；所有姿态效果只作用于近战。
- 不修改或注入其他 Mod 的 Def。
- 不包含独立耐力系统。

### 构建与验证

- 源码工程：`Source/MSC.Melee.csproj`
- GitHub Actions：`MSC: Melee RimWorld 1.7 build`
- CI 编译产物仅用于编译验证，不是可直接安装的发行包。
- 真实游戏运行、存档兼容、性能与用户验收尚未完成。

### 资产与许可

Combat Stands 姿态 PNG 图标在确认原作者授权前不会提交到公开仓库；开发阶段使用原版临时图标。项目自身许可证待确定，完成许可审查前不发布发行包。

## English

**Status: M0 requirements are frozen; the initial project scaffold previously compiled in CI; stance state, fatigue, and Gizmo implementation is now in progress and awaiting this commit's CI. No in-game validation has been performed.**

MSC is a unified melee/ranged combat system. **MSC: Melee** and **MSC: Range** are two independent sibling modules:

- **MSC: Melee**: melee stances, melee fatigue, and melee weapon mastery.
- **MSC: Range**: the ranged-combat sibling module planned under the same system; its implementation is not contained in this directory.
- Both modules share naming, versioning, documentation, and API conventions, but remain independently installable. No hard dependency or mandatory shared core is introduced at this stage.
- Fatigue currently belongs only to MSC: Melee. Whether it is shared with the ranged module is deferred to the MSC: Range specification.

### M0 scope

- Five melee stances: Guard, Offense, Skirmish, Counter, and Master.
- Event-based fatigue: accumulated on initiated melee attacks and actual received melee hits; recovered over time; stance ends at the cap.
- Melee-skill unlocks and five one-use stance trainers.
- Low-overhead dynamic stance AI for non-player humanlike Pawns of all factions.
- Eleven independent weapon-mastery categories, each from level 1 to 10.
- In-game Mod Settings for every numeric parameter.
- CE remains responsible for low-level melee calculations; MSC: Melee does not reimplement CE damage, parry, dodge, or riposte systems.

### Dependencies and compatibility

- Required: RimWorld 1.7, Harmony, Combat Extended.
- Priority compatibility: Medieval Overhaul.
- Stances and mastery apply only to humanlike Pawns; all stance effects are melee-only.
- No edits or injections into other mods' Defs.
- No separate stamina system.

### Build and validation

- Source project: `Source/MSC.Melee.csproj`
- GitHub Actions: `MSC: Melee RimWorld 1.7 build`
- CI compile artifacts are for build verification only, not directly installable releases.
- Actual game runtime, save compatibility, performance, and user acceptance remain outstanding.

### Assets and licensing

Combat Stands stance PNGs will not be committed to the public repository until the original author's permission is confirmed; vanilla placeholder icons are used during development. The project's own license remains pending, and no release package will be published before license review.
