# Combat Stands: Ranged

## 中文

**状态：M0 开发中；尚未发布，也尚未完成游戏内验证。**

Combat Stands: Ranged 是面向 RimWorld 1.7 的通用远程战斗姿态框架，首要目标环境为 Combat Extended（CE）+ Medieval Overhaul（MO）。

- CE 负责弹道、命中、弹药、装填、穿甲和伤害结算。
- 本 Mod 负责姿态状态、技能解锁、姿态互斥及 MCS 同款疲劳规则。
- 姿态不与单一武器绑定，通过通用规则适配弓、弩、投掷武器、火器及其他远程武器。
- MO 是优先适配环境，但不是硬依赖；不硬编码 MO 武器 Def 名称。
- CE Tactical Actions 是可选共存对象，不作为依赖，也不重复实现蹲伏、卧倒和匍匐等战术动作。
- 疲劳不作为单独的战斗体力条；维持姿态时增长，无姿态时恢复，达到阈值阻止新姿态，达到上限暂定自动解除当前姿态。
- 所有疲劳数值和每种姿态的增长倍率均可在 Mod Settings 调整。
- 本项目不依赖 MCS Mod 的程序集；只在本 Mod 内实现相同规则。

## English

**Status: M0 in development; not released and not yet validated in-game.**

Combat Stands: Ranged is a general ranged-combat stance framework for RimWorld 1.7. Its primary target environment is Combat Extended (CE) + Medieval Overhaul (MO).

- CE remains responsible for projectile simulation, hit resolution, ammunition, reloading, armor penetration and damage.
- This mod owns stance state, skill unlocks, stance exclusivity and MCS-style fatigue rules.
- Stances are not hard-bound to individual weapons. Generic rules will support bows, crossbows, thrown weapons, firearms and other ranged weapons.
- MO is a priority compatibility target, not a hard dependency. MO weapon Def names must not be hardcoded.
- CE Tactical Actions is an optional coexistence target, not a dependency. This mod will not duplicate crouching, prone or crawling tactical actions.
- Fatigue is not a separate stamina bar: it rises while maintaining a stance, recovers while no stance is active, blocks new stances at a threshold and provisionally cancels the active stance at the cap.
- All fatigue values and per-stance accumulation multipliers are adjustable in Mod Settings.
- This project does not depend on the MCS assembly; it implements the same rules locally.
