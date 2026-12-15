# 开发进度 / Progress

## 中文

**日期：** 2026-12-15  
**阶段：** M0 — 框架基础  
**状态：** 初始框架已建立，RimWorld 1.7 / .NET 10 CI 编译通过；游戏内验证尚未进行。

### 本阶段工作

- 已检索仓库和分支，确认没有同名 Ranged 项目；沿用 Rimworld-Project 作为权威仓库。
- 已创建独立 Agent 分支，未修改 main。
- 已审阅 CE 公开 1.7-Test 源码，确认 CE 侧可研究的 Pawn 瞄准精度与武器晃动接口。
- 已建立 M0 项目文档、Def 类型、Pawn 状态存档组件和独立构建工作流。
- M0 暂不加入实际射击 Buff、姿态 Gizmo 或 NPC AI。

### 验证

- 初始提交：e2686f7e334bf0f726c1a89294fd5e07c74e2ea8。
- 元数据修正提交：4f6d37fe2a000d21ff8cd930e5f72d374df4dfc2。
- 当前已编译源码提交：454b802e78edfdf666fe4e45cafd5a05ab2023bc。
- CI run 49502398185：成功；XML 元数据检查通过，C# 编译 0 错误，DLL 已上传为构建产物。
- 游戏内：未测试；不能将 CI 编译通过等同于游戏运行兼容。
- 用户当前游戏记录为 RimWorld 1.7.4984/4985；仓库共享 CI 引用版本为 1.7.5028，必须区分编译参考版本与用户运行版本。
- CE API 探针来自上游 1.7-Test 分支，commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096（2026-10-25）；不能据此宣称已验证用户安装的 CE 构建。

### 下一步

1. 在实际 RimWorld 1.7 + CE + MO 环境验证 Mod 加载和存档。
2. 核对姿态互斥、技能门槛和疲劳结算。
3. 准备 M1：第一个真实姿态与 CE 属性适配。

## English

**Date:** 2026-12-15  
**Phase:** M0 — Framework foundation  
**Status:** Initial framework is in place. RimWorld 1.7 / .NET 10 CI compilation passed; in-game validation has not been performed.

### Work completed in this phase

- Searched repositories and branches; confirmed no existing project with this name and retained Rimworld-Project as the authoritative repository.
- Created an isolated Agent branch; main was not modified.
- Reviewed public CE 1.7-Test source and identified Pawn-side aiming accuracy and weapon sway interfaces for further integration research.
- Added M0 project documentation, a stance Def type, persisted Pawn-state component and dedicated build workflow.
- M0 does not yet add actual shooting buffs, stance Gizmos or NPC AI.

### Validation

- Initial commit: e2686f7e334bf0f726c1a89294fd5e07c74e2ea8.
- Metadata-fix commit: 4f6d37fe2a000d21ff8cd930e5f72d374df4dfc2.
- Source commit successfully compiled: 454b802e78edfdf666fe4e45cafd5a05ab2023bc.
- CI run 49502398185: passed. XML metadata validation succeeded, C# compilation reported zero errors, and the DLL was uploaded as a build artifact.
- In-game: not tested. CI compilation must not be treated as proof of runtime compatibility.
- The user's recorded game version is RimWorld 1.7.4984/4985; the repository's shared CI reference is 1.7.5028. Build-reference and user-runtime versions must not be conflated.
- The CE API probe uses upstream 1.7-Test commit bcdd75dc9522d526ff3bd9ffef14906c3d19f096 (2026-10-25). This does not prove compatibility with the user's installed CE build.

### Next steps

1. Validate mod loading and save behavior in the actual RimWorld 1.7 + CE + MO environment.
2. Verify stance exclusivity, skill gates and fatigue accounting.
3. Prepare M1: the first functional stance and CE stat integration.
