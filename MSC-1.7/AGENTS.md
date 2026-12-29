# MSC Agent 指南 / Agent instructions

## 中文
先阅读仓库根 AGENTS.md、统一项目管理规范、README.md、ROADMAP.md、PROGRESS.md。历史 M0 规格保留在 docs/history/Melee/SPEC/M0-SPEC.md 与 docs/history/Range/docs/M0-TECHNICAL-SPEC.md，共享耐力规格见 docs/history/Core/README.md。最新用户决策优先：一个 Mod、一个程序集、一个设置入口、一个耐力池。所有攻击及实际受击不论姿态均消耗耐力，整个 Mod 必须兼容 CE。历史文档中的独立安装与疲劳条款不得恢复。近战和远程独立事件归属，禁止重复扣费、全地图每 Tick 扫描、复制 CE 底层战斗计算、注入第三方武器分类 Def。仅 Humanlike；CE 必需、MO 优先适配。美术与反编译遵循仓库共享规则。所有平衡数值可调；保留原有冻结玩法。仅在统一开发分支推进，更新进度并通过 PR；CI 编译、自动测试、真实游戏验收分别记录。

## English
Read root AGENTS.md, canonical project rules, README.md, ROADMAP.md and PROGRESS.md first. Historical M0 specs remain at docs/history/Melee/SPEC/M0-SPEC.md and docs/history/Range/docs/M0-TECHNICAL-SPEC.md; shared stamina spec at docs/history/Core/README.md. Latest user decision controls: one mod, one assembly, one settings entry, one stamina pool. All attacks and actual received hits cost stamina regardless of stance, and the entire mod must be CE-compatible. Do not revive old independent packaging/fatigue rules. Separate melee/ranged event ownership; no duplicate debits, every-tick full-map scans, duplicate CE low-level combat calculations or third-party weapon classification Def injection. Humanlike only; CE required, MO priority. Follow repository art and reverse-engineering policies. Balance parameters adjustable; preserve frozen gameplay. Work on unified development branch, update progress and use PRs; distinguish CI build, automated tests and real game acceptance.

最新硬约束见 docs/STAMINA-UNLOCK-PERFORMANCE.md：不恢复熟练度运行或训练器，姿态终身解锁；N/M 阈值和攻击门控、可选 RimHUD、轻量高性能为硬要求。 Latest amendment overrides historical specs; no mastery runtime or trainers; permanent unlocks, N/M gates, optional RimHUD and high performance mandatory.
