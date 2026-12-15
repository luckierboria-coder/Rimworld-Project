# 开发进度 / Progress

## 中文

**日期：** 2026-12-15  
**阶段：** M0 — 框架基础  
**状态：** MCS 疲劳规则已接入源码；等待 CI 编译。游戏内验证尚未进行。

### 本阶段工作

- 已检索仓库和分支，确认没有同名 Ranged 项目；沿用 Rimworld-Project 作为权威仓库。
- 已建立独立 Agent 分支，未修改 main。
- 已审阅 CE 公开 1.7-Test 源码，确认 CE 侧可研究的 Pawn 瞄准精度与武器晃动接口。
- 已建立 M0 项目文档、Def 类型、Pawn 状态存档组件和构建工作流。
- 按 MCS 规则接入姿态疲劳：维持姿态增长、无姿态恢复、阈值阻止新姿态、无切换冷却、达到上限自动解除（暂定）。
- 增加 Mod Settings：全局增长/恢复、阻断阈值、上限、每姿态疲劳倍率。
- 没有将 MCS 设置为运行时依赖；本 Mod 独立保存和计算自己的 Pawn 疲劳状态。

### 验证

- 上一版源码提交：454b802e78edfdf666fe4e45cafd5a05ab2023bc；CI run 49502398185 成功，0 编译错误。
- 本次 MCS 疲劳接入：等待 CI。
- 当前疲劳默认值为本 Mod 的可调初始值，不是已核实的 MCS 原始数值：增长 5 点/游戏小时、恢复 10 点/游戏小时、阻断阈值 75、上限 100、每姿态倍率 1.0。
- 游戏内：未测试。
- 用户当前游戏记录为 RimWorld 1.7.4984/4985；仓库共享 CI 引用版本为 1.7.5028。

### 下一步

1. 确认 CI 编译通过。
2. 在实际 RimWorld 1.7 + CE + MO 环境验证设置菜单、疲劳增长/恢复、阈值阻断和封顶解除。
3. 继续 M1：第一个真实远程姿态与 CE 属性适配。

## English

**Date:** 2026-12-15  
**Phase:** M0 — Framework foundation  
**Status:** MCS fatigue rules have been integrated into source; awaiting CI. In-game validation has not been performed.

### Work completed

- Searched repositories and branches; retained Rimworld-Project as the authoritative repository.
- Created an isolated Agent branch; main was not modified.
- Reviewed public CE 1.7-Test source and identified Pawn-side aiming accuracy and weapon sway interfaces.
- Established M0 documentation, Def type, persisted Pawn state and build workflow.
- Integrated MCS fatigue behavior: fatigue rises while a stance is maintained, recovers while inactive, blocks new stances at the threshold, has no switching cooldown, and provisionally cancels the active stance at the cap.
- Added Mod Settings for global gain/recovery, activation threshold, cap and per-stance multipliers.
- MCS is not a runtime dependency; this mod owns and persists its own Pawn fatigue state.

### Validation

- Previous source commit: 454b802e78edfdf666fe4e45cafd5a05ab2023bc; CI run 49502398185 passed with zero compile errors.
- Current MCS fatigue integration: CI pending.
- Current fatigue defaults are adjustable initial values for this mod, not verified MCS originals: gain 5 points/in-game hour, recovery 10 points/in-game hour, activation threshold 75, cap 100, per-stance multiplier 1.0.
- In-game: not tested.
- The user's recorded game version is RimWorld 1.7.4984/4985; the repository's shared CI reference is 1.7.5028.

### Next steps

1. Confirm CI compilation.
2. Validate settings UI, fatigue gain/recovery, threshold blocking and cap cancellation in RimWorld 1.7 + CE + MO.
3. Continue M1: the first functional ranged stance and CE stat integration.
