# 更新日志 / Changelog

## Unreleased — 2026-12-15

### 中文
- 正式名称为 MSC: Melee，作为 MSC 统一近战/远程体系的近战模块。
- 新增 Pawn 近战状态、姿态、疲劳、CE 近战事件接入和首批姿态属性。
- 新增 11 类武器熟练度、生成 Pawn 专精、命中/落空/招架经验与存档。
- 新增原版和 Medieval Overhaul 1.7 武器 DefName 映射。
- 新增 Pawn Character 熟练度摘要、装备武器 Inspect 信息和 Gizmo 熟练度提示。
- 新增武器适配系数、游击重型装备惩罚、Master 击倒/击杀疲劳恢复归属。
- GitHub Actions run #52 编译成功；尚未进行游戏内验证。
- 明确 MSC: Range 必须复用 MSC 疲劳框架；单池/双通道和共享 Core/API 架构仍待最终冻结。

### English
- Official name is MSC: Melee, the melee module in the unified MSC melee/ranged system.
- Added Pawn melee state, stances, fatigue, CE melee-event integration, and initial stance stats.
- Added 11-category weapon mastery, generated-Pawn specialization, hit/miss/parry XP, and persistence.
- Added vanilla and Medieval Overhaul 1.7 weapon DefName mappings.
- Added Pawn Character mastery summary, equipped-weapon Inspect information, and Gizmo mastery tooltip.
- Added weapon-fit coefficients, Skirmish heavy-gear penalties, and Master down/kill fatigue attribution.
- GitHub Actions run #52 compiled successfully; no in-game validation has been performed.
- Confirmed MSC: Range must reuse the MSC fatigue framework; single-pool/dual-channel and shared Core/API architecture remain to be frozen.
