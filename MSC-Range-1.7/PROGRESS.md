# MSC: Range 开发进度 / MSC: Range Progress

## 中文

**日期：** 2026-12-15  
**阶段：** M0 — 框架基础  
**状态：** MSC 命名与内部身份已统一；MCS 事件疲劳模型已实现；本分支 CI 待运行；游戏内验证尚未进行。

### 本次变更
- 正式名称确定为 MSC: Range，与 MSC: Melee 组成 MSC 统一近战/远程战斗体系。
- 项目目录为 MSC-Range-1.7/；Package ID 为 allen.msc.range；Assembly 为 MSC.Range；Namespace 为 MSC.Range。
- 两模块独立安装，不互相依赖；疲劳规则一致，但近战和远程疲劳分别计量、分别存档。
- 对照 MSC-Melee-1.7/SPEC/M0-SPEC.md、Source/MeleeSettingsCatalog.cs 与 docs/MSC-SYSTEM-ARCHITECTURE.md，实现远程事件疲劳。
- 远程姿态开启期间：每次发起远程攻击（命中或落空）增加疲劳；每次实际受到远程命中增加疲劳。
- 疲劳每 Tick 持续恢复，即使姿态仍开启也恢复；超过阈值阻止新姿态；达到最大值立即解除当前姿态。
- 默认值对齐 MSC: Melee：最大疲劳 100、启动阈值 75、攻击事件 +1、受击事件 +1、每秒恢复 0.5、每姿态倍率 1.0。
- 所有疲劳数值和每姿态倍率均可在 Mod Settings 调整。
- 增加 AddRangedAttackFatigue 与 AddReceivedRangedHitFatigue 事件入口；实际 CE Hook 尚未接入，计划在 M1 完成。

### 关键参考与验证
- MSC: Melee 权威规格：MSC-Melee-1.7/SPEC/M0-SPEC.md。
- MSC 体系架构：MSC-Melee-1.7/docs/MSC-SYSTEM-ARCHITECTURE.md。
- 近战疲劳数值目录：MSC-Melee-1.7/Source/MeleeSettingsCatalog.cs。
- MSC: Melee 分支：agent/gpt62/medieval-combat-stances-20261215-m0；对应 PR #84。
- 本分支源码与 CI：待运行。
- 游戏内：未测试。CE 远程攻击/受击事件尚未连接。

### 下一步
1. 确认 MSC: Range CI 编译通过。
2. M1 对照用户实际 CE 版本接入远程攻击尝试与实际受击事件。
3. 在 RimWorld 1.7 + CE + MO 环境验证姿态、疲劳、存档及性能。

## English

**Date:** 2026-12-15  
**Phase:** M0 — Framework foundation  
**Status:** MSC naming and internal identity aligned; MCS event-fatigue model implemented; CI for this branch is pending; no in-game validation yet.

### Changes in this update
- Official name is MSC: Range, forming the unified MSC melee/ranged combat system with MSC: Melee.
- Project directory: MSC-Range-1.7/; Package ID: allen.msc.range; Assembly: MSC.Range; Namespace: MSC.Range.
- The modules are independently installable and do not depend on one another; fatigue rules match, but melee and ranged fatigue are counted and persisted separately.
- Implemented ranged-event fatigue against MSC-Melee-1.7/SPEC/M0-SPEC.md, Source/MeleeSettingsCatalog.cs and docs/MSC-SYSTEM-ARCHITECTURE.md.
- While a ranged stance is active, each initiated ranged attack (hit or miss) adds fatigue; each actual received ranged hit also adds fatigue.
- Fatigue recovers every tick even while a stance remains active; above the threshold new stances are blocked; reaching the maximum immediately cancels the active stance.
- Defaults align with MSC: Melee: maximum 100, activation threshold 75, +1 per attack event, +1 per received-hit event, recovery 0.5 per second, per-stance multiplier 1.0.
- All fatigue values and per-stance multipliers are adjustable in Mod Settings.
- Added AddRangedAttackFatigue and AddReceivedRangedHitFatigue event entry points. Actual CE hooks are not connected yet and are planned for M1.

### References and validation
- MSC: Melee authoritative specification: MSC-Melee-1.7/SPEC/M0-SPEC.md.
- MSC system architecture: MSC-Melee-1.7/docs/MSC-SYSTEM-ARCHITECTURE.md.
- Melee fatigue numeric catalog: MSC-Melee-1.7/Source/MeleeSettingsCatalog.cs.
- MSC: Melee branch: agent/gpt62/medieval-combat-stances-20261215-m0; corresponding PR #84.
- Source and CI for this branch: pending.
- In-game: not tested. CE ranged attack/received-hit events are not connected yet.

### Next steps
1. Confirm the MSC: Range CI build passes.
2. In M1, connect ranged attack-attempt and actual received-hit events against the user's installed CE build.
3. Validate stances, fatigue, saves and performance in RimWorld 1.7 + CE + MO.
