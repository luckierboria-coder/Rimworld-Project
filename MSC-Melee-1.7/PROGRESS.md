# MSC: Melee 开发进度 / MSC: Melee Progress

## 中文

- 日期：2026-12-15
- 体系：MSC 统一近战/远程战斗体系
- 模块：MSC: Melee
- 权威仓库：luckierboria-coder/Rimworld-Project
- 项目路径：MSC-Melee-1.7/
- 当前分支：agent/gpt62/medieval-combat-stances-20261215-m0（历史分支名暂保留，不影响 Mod 正式命名）
- 上一阶段提交：10d4fcbc647dbef4a5ca6b653689767d3ea6bea2
- 阶段：M0 规格冻结；MSC 命名统一与核心姿态/疲劳状态实现中。
- 已完成：M0 规格、双语项目管理文档、CE 1.7 源码初步审计、.NET 10 工程、数值设置注册表与 UI、此前 CI 编译骨架通过。
- 本轮新增：正式名称改为 MSC: Melee；与 MSC: Range 建立兄弟模块约定；包 ID / Assembly / namespace / Harmony ID 统一采用 MSC 前缀；新增 Pawn 近战状态存档、姿态开关控制、疲劳恢复、CE 近战攻击/受击 Hook 与姿态 Gizmo。
- CE Hook 依据：TryCastShot 在 FullBodyBusy 检查后进行攻击解析；正常命中及武器反刺调用 ApplyMeleeDamageToTarget；盾牌反刺直接对攻击者 TakeDamage，另由 DoParry Hook 捕获；反刺攻击疲劳由 DoParry Prefix 记录。
- 编译状态：此前设置框架 CI 成功；本轮新增代码等待 GitHub Actions 验证。
- 未完成：五种姿态的实际 Stat 修正、熟练度逻辑与分类、NPC AI、训练器生成/使用、Master 击倒/击杀恢复、MO 武器映射、特殊 Hediff 反刺覆盖、存档与游戏内测试、性能测试。
- 已知限制：当前疲劳 Hook 以 CE 1.7 Development 源码接口为目标；特殊 Hediff 反刺路径仍需单独验证。当前 Gizmo 使用原版临时图标，不包含未授权 Combat Stands PNG。
- 验证状态：文档与上游源码审计；先前骨架编译通过；本轮完整代码编译待验证；未进行真实游戏运行验证。
- 许可：项目许可证待确定；第三方图标未提交。
- 下一步：通过 CI 编译后修复 API 差异；继续实现姿态 StatPart/属性接入，再进入武器熟练度。

## English

- Date: 2026-12-15
- System: MSC unified melee/ranged combat system
- Module: MSC: Melee
- Authoritative repository: luckierboria-coder/Rimworld-Project
- Project path: MSC-Melee-1.7/
- Current branch: agent/gpt62/medieval-combat-stances-20261215-m0 (the historical branch slug is retained and does not affect the official mod name)
- Previous-stage commit: 10d4fcbc647dbef4a5ca6b653689767d3ea6bea2
- Stage: M0 requirements frozen; MSC naming alignment and core stance/fatigue state implementation in progress.
- Completed: M0 specification, bilingual project-management docs, preliminary CE 1.7 source audit, .NET 10 project, numeric-settings registry/UI, and successful CI compilation of the earlier scaffold.
- Added in this phase: official rename to MSC: Melee; sibling-module conventions with MSC: Range; MSC-prefixed package ID/assembly/namespace/Harmony ID; Pawn melee-state persistence, stance toggle controller, fatigue recovery, CE melee attack/received-hit hooks, and stance Gizmos.
- CE hook basis: TryCastShot performs attack resolution after its FullBodyBusy guard; normal hits and weapon ripostes call ApplyMeleeDamageToTarget; shield ripostes damage the attacker directly through TakeDamage and are separately captured through a DoParry hook; riposte attack fatigue is recorded by the DoParry prefix.
- Build status: the previous settings-framework CI passed; this phase's new code is awaiting GitHub Actions validation.
- Outstanding: actual stat modifiers for all five stances, mastery logic and classification, NPC AI, trainer generation/use, Master down/kill recovery, MO weapon mapping, special Hediff riposte coverage, save and in-game testing, and performance tests.
- Known limitations: fatigue hooks target CE 1.7 Development source interfaces; special Hediff riposte paths still need separate verification. Current Gizmos use vanilla placeholder icons and do not include unauthorized Combat Stands PNGs.
- Verification status: documentation and upstream source audit; earlier scaffold compiled; this phase's full code build is pending; no actual in-game runtime validation.
- Licensing: project license pending; third-party icons are not committed.
- Next: pass CI compilation and fix API differences; implement stance StatParts/stat integration, then proceed to weapon mastery.
