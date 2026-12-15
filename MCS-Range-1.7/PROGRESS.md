# MCS: Range 开发进度 / Development Progress

## 中文

**日期：** 2026-12-15  
**阶段：** M0 — 框架基础  
**状态：** 已完成名称与目录迁移；疲劳实现已按近战 MCS 的正式 M0 规格纠正；本次 CI 待运行；尚无游戏内验证。

### 本次变更
- 将用户界面名称统一为 MCS: Range，明确其为 MCS（Medieval Combat Stances）体系的远程模块。
- 近战姊妹模块为现有 Medieval Combat Stances（MCS）；本项目不依赖其程序集。
- 项目目录改为 MCS-Range-1.7/；构建工作流改为 build-mcs-range-rw17.yml。
- 保留 packageId、AssemblyName、RootNamespace、Scribe 类型名和已有存档键，避免不必要的设置/存档断裂。
- 对照近战 MCS 的 SPEC/M0-SPEC.md 与 MCSSettingsCatalog.cs，发现此前 Range 版本错误地按姿态维持时间增加疲劳，现已改为事件驱动模型。
- 远程姿态开启期间：每次发起远程攻击（命中或落空）增加疲劳；每次实际受到远程命中增加疲劳。
- 疲劳按时间持续恢复，即使姿态仍开启也恢复；超过阈值阻止新姿态；达到最大值立即解除当前姿态。
- 增加远程攻击基础疲劳、远程受击基础疲劳、每秒恢复、最大疲劳、启动阈值和每姿态倍率的 Mod Settings。
- 增加 NotifyRangedAttackInitiated 与 NotifyReceivedRangedHit 事件入口；实际 CE Hook 尚未接入，计划在 M1 完成。

### 关键参考与验证
- 近战 MCS 权威规格：Medieval-Combat-Stances-1.7/SPEC/M0-SPEC.md；其疲劳模型为事件增量 + 姿态开启/关闭期间持续恢复。
- 近战 MCS 数值目录：Medieval-Combat-Stances-1.7/Source/MCSSettingsCatalog.cs。当前对齐默认值：最大疲劳 100、启动阈值 75、每次发起攻击疲劳 1、每次实际受击疲劳 1、每秒恢复 0.5；Range 每姿态倍率初始 1.0。
- 近战 MCS 分支：agent/gpt62/medieval-combat-stances-20261215-m0；对应 PR #84。
- 旧项目名分支的历史 CI run 49510252872 编译通过，但它不验证本次重命名及事件疲劳修订。
- 本次分支 CI：待运行。
- 游戏内：未测试。CE 远程攻击/受击事件尚未连接。

### 下一步
1. 确认本次 MCS: Range CI 编译通过。
2. M1 对照用户实际 CE 版本接入远程攻击尝试与实际受击事件。
3. 在 RimWorld 1.7 + CE + MO 环境验证姿态、疲劳、存档及性能。

## English

**Date:** 2026-12-15  
**Phase:** M0 — Framework foundation  
**Status:** Naming and directory migration completed; fatigue implementation corrected against the melee MCS M0 specification; this commit's CI is pending; no in-game validation yet.

### Changes in this update
- Renamed the user-facing mod to MCS: Range, identifying it as the ranged module in the MCS (Medieval Combat Stances) family.
- The melee sibling is the existing Medieval Combat Stances (MCS) project; this project does not depend on its assembly.
- Renamed the project directory to MCS-Range-1.7/ and the build workflow to build-mcs-range-rw17.yml.
- Preserved packageId, AssemblyName, RootNamespace, Scribe type names and existing save keys to avoid unnecessary settings/save breakage.
- Compared the ranged implementation with the melee MCS SPEC/M0-SPEC.md and MCSSettingsCatalog.cs. The previous Range version incorrectly accumulated fatigue from stance duration; it has now been changed to the event-driven model.
- While a ranged stance is active, each initiated ranged attack (hit or miss) adds fatigue; each actual received ranged hit also adds fatigue.
- Fatigue recovers continuously over time even while a stance remains active; above the threshold new stances are blocked; reaching the maximum immediately cancels the active stance.
- Added Mod Settings for ranged-attack fatigue, received-ranged-hit fatigue, per-second recovery, maximum fatigue, activation threshold and per-stance multipliers.
- Added NotifyRangedAttackInitiated and NotifyReceivedRangedHit event entry points. Actual CE hooks are not connected yet and are planned for M1.

### References and validation
- Melee MCS authoritative specification: Medieval-Combat-Stances-1.7/SPEC/M0-SPEC.md; its fatigue model uses event increments plus continuous recovery both during and outside a stance.
- Melee MCS numeric catalog: Medieval-Combat-Stances-1.7/Source/MCSSettingsCatalog.cs. Aligned defaults: maximum fatigue 100, activation threshold 75, fatigue per initiated attack 1, fatigue per actual received hit 1, recovery 0.5 per second; Range per-stance multiplier starts at 1.0.
- Melee MCS branch: agent/gpt62/medieval-combat-stances-20261215-m0; corresponding PR #84.
- Historical CI run 49510252872 passed for the old project-name branch, but it does not validate this rename or the event-fatigue correction.
- CI for this branch: pending.
- In-game: not tested. CE ranged attack/received-hit events are not connected yet.

### Next steps
1. Confirm this MCS: Range CI build passes.
2. In M1, connect ranged attack-attempt and actual received-hit events against the user's installed CE build.
3. Validate stances, fatigue, saves and performance in RimWorld 1.7 + CE + MO.
