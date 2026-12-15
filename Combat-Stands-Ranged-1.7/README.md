# Combat Stands: Ranged

## 中文

**状态：M0 开发中；尚未发布，也尚未完成游戏内验证。**

Combat Stands: Ranged 是面向 RimWorld 1.7 的通用远程战斗姿态框架，首要目标环境为 Combat Extended（CE）+ Medieval Overhaul（MO）。

- CE 负责弹道、命中、弹药、装填、穿甲和伤害结算。
- 本 Mod 负责姿态状态、技能解锁、姿态互斥及疲劳。
- 姿态不与单一武器绑定，通过通用规则适配弓、弩、投掷武器、火器及其他远程武器。
- MO 是优先适配环境，但不是硬依赖；不硬编码 MO 武器 Def 名称。
- CE Tactical Actions 是可选共存对象，不作为依赖，也不重复实现蹲伏、卧倒和匍匐等战术动作。
- 本项目独立实现姿态框架，不依赖原版 Combat Stands 的程序集或内部类。

| 项目 | 状态 |
| --- | --- |
| RimWorld 1.7 | 目标版本 |
| Combat Extended | 必需依赖；CE 1.7 运行时验证待完成 |
| Medieval Overhaul | 优先适配；不设硬依赖 |
| Harmony | 必需依赖 |
| CE Tactical Actions | 计划共存；尚未实测 |
| 其他远程武器 Mod | 通过通用 Def/扩展配置逐步适配 |

### 构建

仓库 CI 使用共享 RimWorld 1.7 / .NET 10 构建环境：

    dotnet build Combat-Stands-Ranged-1.7/Source/CombatStandsRanged.csproj -c Release -f net10.0

M0 不包含可供玩家使用的姿态效果；当前重点是状态、存档和基础规则框架。

## English

**Status: M0 in development; not released and not yet validated in-game.**

Combat Stands: Ranged is a general ranged-combat stance framework for RimWorld 1.7. Its primary target environment is Combat Extended (CE) + Medieval Overhaul (MO).

- CE remains responsible for projectile simulation, hit resolution, ammunition, reloading, armor penetration and damage.
- This mod owns stance state, skill unlocks, stance exclusivity and fatigue.
- Stances are not hard-bound to individual weapons. Generic rules will support bows, crossbows, thrown weapons, firearms and other ranged weapons.
- MO is a priority compatibility target, not a hard dependency. MO weapon Def names must not be hardcoded.
- CE Tactical Actions is an optional coexistence target, not a dependency. This mod will not duplicate crouching, prone or crawling tactical actions.
- The stance framework is independently implemented and does not depend on the original Combat Stands assembly or internal classes.

| Item | Status |
| --- | --- |
| RimWorld 1.7 | Target version |
| Combat Extended | Required dependency; CE 1.7 runtime validation pending |
| Medieval Overhaul | Priority compatibility target; no hard dependency |
| Harmony | Required dependency |
| CE Tactical Actions | Planned coexistence; not yet tested |
| Other ranged-weapon mods | Gradual support through generic Def/extension configuration |

### Build

Repository CI uses the shared RimWorld 1.7 / .NET 10 build environment:

    dotnet build Combat-Stands-Ranged-1.7/Source/CombatStandsRanged.csproj -c Release -f net10.0

M0 does not yet provide player-facing stance effects. Its focus is the state, save-persistence and foundational rules framework.
