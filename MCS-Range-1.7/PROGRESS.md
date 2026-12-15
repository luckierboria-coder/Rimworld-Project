# MCS: Range 开发进度 / Development Progress

## 中文

**日期：** 2026-12-15  
**阶段：** M0 — 框架基础  
**状态：** 名称/目录迁移完成；MCS 事件疲劳框架已实现；GitHub Actions 编译通过；游戏内验证尚未进行。

### 本次变更
- 用户界面名称统一为 MCS: Range，作为 MCS（Medieval Combat Stances）体系的远程模块。
- 近战姊妹模块为现有 Medieval Combat Stances（MCS）；本项目不依赖其程序集。
- 项目目录为 MCS-Range-1.7/；构建工作流为 build-mcs-range-rw17.yml。
- 保留 packageId、AssemblyName、RootNamespace、Scribe 类型名和已有存档键，避免不必要的设置/存档断裂。
- 对照近战 MCS 的 SPEC/M0-SPEC.md 与 MCSSettingsCatalog.cs，纠正此前按姿态维持时间增加疲劳的错误实现，改为事件驱动模型。
- 远程姿态开启期间：每次发起远程攻击（命中或落空）增加疲劳；每次实际受到远程命中增加疲劳。
- 疲劳持续按时间恢复，即使姿态仍开启也恢复；超过阈值阻止新姿态；达到最大值立即解除当前姿态。
- 默认值对齐近战 MCS：最大疲劳 100、启动阈值 75、攻击事件 +1、受击事件 +1、每秒恢复 0.5、每姿态倍率 1.0。
- 所有疲劳数值和每姿态倍率均可在 Mod Settings 调整。
- 增加 NotifyRangedAttackInitiated 与 NotifyReceivedRangedHit 事件入口；实际 CE Hook 尚未接入，计划在 M1 完成。

### 关键参考与验证
- 近战 MCS 权威规格：Medieval-Combat-Stances-1.7/SPEC/M0-SPEC.md。
- 近战 MCS 数值目录：Medieval-Combat-Stances-1.7/Source/MCSSettingsCatalog.cs。
- 近战 MCS 分支：agent/gpt62/medieval-combat-stances-20261215-m0；对应 PR #84。
- 本次源码提交：cf092693d1f47762465808fb459d6816c88931fe。
- Push CI run 49515222051：成功；元数据检查、C# 编译和 DLL 上传全部通过。
- PR CI run 49515348017：成功；元数据检查、C# 编译和 DLL 上传全部通过。
- Draft PR：#85，目标分支暂为 MCS Melee PR #84 的开发分支；待 #84 合并后将 PR #85 的 base retarget 到 main。
- 游戏内：未测试。CE 远程攻击/受击事件尚未连接。

### 下一步
1. 等待近战 MCS PR #84 合并；随后将 Range PR #85 的目标分支改为 main。
2. M1 对照用户实际 CE 版本接入远程攻击尝试与实际受击事件。
3. 在 RimWorld 1.7 + CE + MO 环境验证姿态、疲劳、存档及性能。

## English

**Date:** 2026-12-15  
**Phase:** M0 — Framework foundation  
**Status:** Naming/directory migration completed; MCS event-fatigue framework implemented; GitHub Actions compilation passed; no in-game validation yet.

### Changes in this update
- Unified the user-facing name as MCS: Range, the ranged module in the MCS (Medieval Combat Stances) family.
- The melee sibling is the existing Medieval Combat Stances (MCS) project; this project does not depend on its assembly.
- Project directory: MCS-Range-1.7/. Build workflow: build-mcs-range-rw17.yml.
- Preserved packageId, AssemblyName, RootNamespace, Scribe type names and existing save keys to avoid unnecessary settings/save breakage.
- Compared the implementation with the melee MCS SPEC/M0-SPEC.md and MCSSettingsCatalog.cs. Replaced the incorrect stance-duration-based fatigue gain with the MCS event-driven model.
- While a ranged stance is active, each initiated ranged attack (hit or miss) adds fatigue; each actual received ranged hit also adds fatigue.
- Fatigue recovers continuously over time even while a stance remains active; above the threshold new stances are blocked; reaching the maximum immediately cancels the active stance.
- Defaults align with melee MCS: maximum 100, activation threshold 75, +1 per attack event, +1 per received-hit event, recovery 0.5 per second, per-stance multiplier 1.0.
- All fatigue values and per-stance multipliers are adjustable in Mod Settings.
- Added NotifyRangedAttackInitiated and NotifyReceivedRangedHit event entry points. Actual CE hooks are not connected yet and are planned for M1.

### References and validation
- Melee MCS authoritative specification: Medieval-Combat-Stances-1.7/SPEC/M0-SPEC.md.
- Melee MCS numeric catalog: Medieval-Combat-Stances-1.7/Source/MCSSettingsCatalog.cs.
- Melee MCS branch: agent/gpt62/medieval-combat-stances-20261215-m0; corresponding PR #84.
- Source commit: cf092693d1f47762465808fb459d6816c88931fe.
- Push CI run 49515222051 passed: metadata validation, C# compilation and DLL upload all succeeded.
- PR CI run 49515348017 passed: metadata validation, C# compilation and DLL upload all succeeded.
- Draft PR: #85. Its base is temporarily the MCS Melee PR #84 development branch; after #84 merges, retarget PR #85 to main.
- In-game: not tested. CE ranged attack/received-hit events are not connected yet.

### Next steps
1. Wait for melee MCS PR #84 to merge, then retarget Range PR #85 to main.
2. In M1, connect ranged attack-attempt and actual received-hit events against the user's installed CE build.
3. Validate stances, fatigue, saves and performance in RimWorld 1.7 + CE + MO.
