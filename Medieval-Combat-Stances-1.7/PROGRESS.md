# MCS 开发进度

## 中文

- 日期：2026-12-15
- 项目：Medieval Combat Stances (MCS)
- 权威仓库：luckierboria-coder/Rimworld-Project
- 项目路径：Medieval-Combat-Stances-1.7/
- 当前分支：agent/gpt62/medieval-combat-stances-20261215-m0
- 基线提交：645fc47bea812fba3316004789edcab5c8436af8
- 阶段：M0 规格冻结；工程初始化与 CE API 审计中。
- 用户决策：最后五项待确认决策全部批准（人形 Pawn 范围、NPC 非征召战斗门控、游击/反击镜像关系、大师事件恢复、熟练度实战成长）。
- 已完成：M0 规格文件、项目指南、路线图、验收矩阵初稿、Mod 元数据。
- CE 源码初步审计：CE 1.7-Test 分支 commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096；确认 Verb_MeleeAttackCE.TryCastShot 包含命中、闪避、招架、反击/反刺及暴击流程；CE_StatDefOf 包含 MeleeCritChance、MeleeDodgeChance、MeleeParryChance、MeleeCounterParryBonus 等属性。
- 未完成：命中率与攻击冷却的准确 StatDef/调用链、疲劳事件 Hook、击倒/击杀事件归属、武器熟练度 StatPart 接入、CE 实际版本核对、MO DefName 分类、源码、编译、自动测试、游戏内测试。
- 验证状态：仅文档和上游源码初步审计；未编译、未运行、未进行游戏内验证。
- 许可：项目许可证待用户确定；Combat Stands PNG 图标未提交，待授权确认。
- 下一步：完成 CE 1.7 API 审计，建立最小可编译 net10.0 项目，再实现核心姿态状态与 Mod Settings。

## English

- Date: 2026-12-15
- Project: Medieval Combat Stances (MCS)
- Authoritative repository: luckierboria-coder/Rimworld-Project
- Project path: Medieval-Combat-Stances-1.7/
- Current branch: agent/gpt62/medieval-combat-stances-20261215-m0
- Base commit: 645fc47bea812fba3316004789edcab5c8436af8
- Stage: M0 requirements frozen; repository bootstrap and CE API audit in progress.
- User decisions: all five final design questions approved (humanlike-only scope, non-player combat gating without draft requirement, Skirmish/Counter mirror relationship, Master event recovery, and combat-based mastery growth).
- Completed: M0 specification, project guide, roadmap, initial acceptance matrix, and mod metadata.
- Initial CE source audit: CE 1.7-Test branch commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096; confirmed that Verb_MeleeAttackCE.TryCastShot contains hit, dodge, parry, riposte, and critical-hit flows; CE_StatDefOf includes MeleeCritChance, MeleeDodgeChance, MeleeParryChance, and MeleeCounterParryBonus.
- Outstanding: exact hit-chance and attack-cooldown StatDefs/call paths, fatigue event hooks, attribution of down/kill events, mastery StatPart integration, installed CE version verification, MO DefName classification, source code, compilation, automated tests, and in-game tests.
- Verification status: documentation and preliminary upstream source audit only; not compiled, executed, or in-game tested.
- Licensing: project license pending user decision; Combat Stands PNG icons are not committed and require permission confirmation.
- Next: finish CE 1.7 API audit, create a minimal compilable net10.0 project, then implement core stance state and Mod Settings.
