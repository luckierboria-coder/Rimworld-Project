# 开发进度 / Progress

## 中文

**日期：** 2026-12-15  
**阶段：** M0 — 框架基础  
**状态：** 框架源码已建立；CI 已通过 XML 检查，当前在修复首轮 C# 编译错误。

### 本阶段工作

- 已检索仓库和分支，确认没有同名 Ranged 项目；沿用 Rimworld-Project 作为权威仓库。
- 已创建独立 Agent 分支，未修改 main。
- 已审阅 CE 公开 1.7-Test 源码，确认 CE 侧可研究的 Pawn 瞄准精度与武器晃动接口。
- 已建立 M0 项目文档、Def 类型、Pawn 状态存档组件和独立构建工作流。
- M0 暂不加入实际射击 Buff、姿态 Gizmo 或 NPC AI。

### 验证

- 初始提交：e2686f7e334bf0f726c1a89294fd5e07c74e2ea8。
- 元数据修正提交：4f6d37fe2a000d21ff8cd930e5f72d374df4dfc2。
- CI run 49501788501：XML 检查失败，原因是 PowerShell 错误引用 v1.7 节点；已修正。
- CI run 49502069395：XML 检查通过；C# 编译发现 GameComponent 不接受 Game 参数，已移除该构造函数，等待下一轮构建。
- 游戏内：未测试。
- 用户当前游戏记录为 RimWorld 1.7.4984/4985；仓库共享 CI 引用版本为 1.7.5028，必须区分编译参考版本与用户运行版本。
- CE API 探针来自上游 1.7-Test 分支，commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096（2026-10-25）；不能据此宣称已验证用户安装的 CE 构建。

### 下一步

1. 确认修正后的 C# 编译通过。
2. 核对存档读写、姿态互斥和技能门槛。
3. 准备 M1：第一个真实姿态与 CE 属性适配。

## English

**Date:** 2026-12-15  
**Phase:** M0 — Framework foundation  
**Status:** Framework source is in place. CI passes XML validation; the first C# compilation error is being corrected.

### Work completed in this phase

- Searched repositories and branches; confirmed no existing project with this name and retained Rimworld-Project as the authoritative repository.
- Created an isolated Agent branch; main was not modified.
- Reviewed public CE 1.7-Test source and identified Pawn-side aiming accuracy and weapon sway interfaces for further integration research.
- Added M0 project documentation, a stance Def type, persisted Pawn-state component and dedicated build workflow.
- M0 does not yet add actual shooting buffs, stance Gizmos or NPC AI.

### Validation

- Initial commit: e2686f7e334bf0f726c1a89294fd5e07c74e2ea8.
- Metadata-fix commit: 4f6d37fe2a000d21ff8cd930e5f72d374df4dfc2.
- CI run 49501788501: XML validation failed because the PowerShell check addressed the v1.7 node incorrectly; fixed.
- CI run 49502069395: XML validation passed. C# compilation found that GameComponent does not accept a Game constructor argument; that constructor has been removed and the next build is pending.
- In-game: not tested.
- The user's recorded game version is RimWorld 1.7.4984/4985; the repository's shared CI reference is 1.7.5028. Build-reference and user-runtime versions must not be conflated.
- The CE API probe uses upstream 1.7-Test commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096 (2026-10-25). This does not prove compatibility with the user's installed CE build.

### Next steps

1. Confirm the corrected C# code compiles.
2. Verify save/load, stance exclusivity and skill gates.
3. Prepare M1: the first functional stance and CE stat integration.
