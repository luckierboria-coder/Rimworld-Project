# MCS 开发进度

## 中文

- 日期：2026-12-15
- 项目：Medieval Combat Stances (MCS)
- 权威仓库：luckierboria-coder/Rimworld-Project
- 项目路径：Medieval-Combat-Stances-1.7/
- 当前分支：agent/gpt62/medieval-combat-stances-20261215-m0
- 初始规格提交：c7bd3bb817bc3930f9f7c5a88abf00c7dde045a0
- 阶段：M0 规格冻结；核心设置框架已建立；CE API 审计继续进行。
- 已完成：M0 规格、项目指南、路线图、验收矩阵、Mod 元数据、.NET 10 项目、可配置数值设置注册表与 UI、初始 CI 构建工作流。
- CE 源码审计：Development 分支 commit bc7503827000a336c1aaec6016ef865cf34bfc6b（2026-12-13）；确认 CE 命中、闪避、招架、暴击、反击/反刺流程；命中率读取 MeleeHitChance；Pawn 侧提供 MeleeCritChance、MeleeDodgeChance、MeleeParryChance；DoParry 接收 isRiposte 参数。
- 编译状态：GitHub Actions 工作流已添加，等待首次 CI 结果；当前尚未声称编译通过。
- 未完成：疲劳事件 Hook、反击伤害作用点、大师击倒/击杀事件归属、攻击冷却/伤害 StatDef 的目标版本验证、姿态与熟练度运行逻辑、武器分类 XML、NPC AI、训练器生成、游戏内验证和性能测试。
- 验证状态：文档与上游源码审计已完成初步阶段；首次 CI 待运行；未进行游戏内验证。
- 许可：项目许可证待用户确定；Combat Stands PNG 图标未提交，待授权确认。
- 下一步：运行首次 CI，修复构建问题；完成 CE 攻击、受击、反击和击倒/击杀 Hook 审计；随后实现姿态状态与疲劳核心。

## English

- Date: 2026-12-15
- Project: Medieval Combat Stances (MCS)
- Authoritative repository: luckierboria-coder/Rimworld-Project
- Project path: Medieval-Combat-Stances-1.7/
- Current branch: agent/gpt62/medieval-combat-stances-20261215-m0
- Initial specification commit: c7bd3bb817bc3930f9f7c5a88abf00c7dde045a0
- Stage: M0 requirements frozen; core settings framework created; CE API audit continues.
- Completed: M0 specification, project guide, roadmap, acceptance matrix, mod metadata, .NET 10 project, configurable numeric-settings registry/UI, and initial CI build workflow.
- CE source audit: Development branch commit bc7503827000a336c1aaec6016ef865cf34bfc6b (2026-12-13); confirmed CE hit, dodge, parry, critical, and riposte flows; hit chance reads MeleeHitChance; Pawn stats include MeleeCritChance, MeleeDodgeChance, and MeleeParryChance; DoParry receives an isRiposte parameter.
- Build status: GitHub Actions workflow added; awaiting first CI result. No successful compilation is claimed yet.
- Outstanding: fatigue event hooks, riposte-damage integration point, Master down/kill attribution, target-build verification of cooldown/damage StatDefs, runtime stance/mastery logic, weapon-classification XML, NPC AI, trainer generation, in-game validation, and performance tests.
- Verification status: initial documentation and upstream source audit complete; first CI pending; no in-game validation.
- Licensing: project license pending user decision; Combat Stands PNG icons are not committed and require permission confirmation.
- Next: run first CI and fix build issues; finish CE attack/received-hit/riposte/down/kill hook audit; then implement core stance state and fatigue.
