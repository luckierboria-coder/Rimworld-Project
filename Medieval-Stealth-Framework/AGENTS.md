# MFSF 项目接手规范

- 先读取默认分支的根 AGENTS.md、GAME-PROJECTS.md 及 General-Projects 的 PROJECT-MANAGEMENT.md（统一规范维护源）；不要为获取新文档合并整个 main。
- 权威源码：luckierboria-coder/Rimworld-Project / feature/medieval-stealth-framework-1.7 / Medieval-Stealth-Framework。根《开发路径.md》是冻结规格及历史进度；最新批准章节优先。main 的路线是镜像，不是第二源码线。
- 阅读 README.md、ALPHA-TEST.md、SAFE-REMOVAL.md、docs/M7-performance-test.md、docs/M7-information-boundary.md 、docs/M7-preflight-audit.md 及 docs/ALPHA-RUNTIME-ACCEPTANCE.md；先核验当前 SHA、CI 与待批准增量。
- 聊天内开发，复用现有 CI；不得破坏原版工作、预约、寻路、战斗或 FogGrid。避免全图扫描、任务循环、盲目多线程及无证据安全锁。
- 美术由独立 RVTS Skill 工作流负责，本开发聊天不生成。遵守默认分支美术规则；未获批准贴图仅为占位。
- 用户批准后归档开发路径至两个分支，报告提交与真实验证结果，每轮附不超过500字中文接续提示词。新增/修改管理文档双语；历史单语文件逐步全译并明确记录未完成覆盖，不重写冻结需求。
- 公开引用编译与独立测试不是游戏内验收；不得上传受限游戏/第三方二进制、源码、日志或存档。

---

# MFSF project handoff rules

- First read root AGENTS.md and GAME-PROJECTS.md on the default branch, and General-Projects PROJECT-MANAGEMENT.md (canonical standard); do not merge all of main merely to obtain current guidance.
- Authoritative source: luckierboria-coder/Rimworld-Project / feature/medieval-stealth-framework-1.7 / Medieval-Stealth-Framework. Root 开发路径.md contains frozen requirements and historical progress; latest approved sections take precedence. The main roadmap is a mirror, not a second source line.
- Read README.md, ALPHA-TEST.md, SAFE-REMOVAL.md, docs/M7-performance-test.md, docs/M7-information-boundary.md docs/M7-preflight-audit.md and docs/ALPHA-RUNTIME-ACCEPTANCE.md; first verify current SHA, CI and the unapproved increment.
- Develop in chat using existing CI; preserve native work, reservations, pathfinding, combat and FogGrid. Avoid full-map scans, job loops, indiscriminate multithreading and unsupported safety locks.
- Art belongs to the separate RVTS Skill workflow, not this development chat. Follow default-branch art rules; unapproved sprites are placeholders only.
- After user approval archive progress on both branches, report commits and actual validation, and include a Chinese handoff prompt of at most 500 characters each round. New/modified management documents are bilingual; progressively translate legacy monolingual files fully and explicitly record incomplete coverage without rewriting frozen requirements.
- Public-reference builds and standalone tests are not in-game acceptance; do not upload restricted game/third-party binaries, source, logs or saves.

---

## Telescope workstream / 望远镜工作流
- Branch `feature/mfsf-telescope` integrates the telescope into MFSF; do not split it into a standalone Mod, do not regress or overwrite other MFSF work, and do not modify CE weapon range/ballistics/hit chance/shooting LOS/penetration/damage.
- Surveillance Shift has no LICENSE/license field; its art and code are **not** authorized for redistribution. Keep the transparent placeholders only, never copy SS assets or use AI-generated art, and keep the licensing blocker reported in `docs/telescope-assets.md` until written permission exists.
- Compilation and `Tests/GridTests` are not in-game acceptance; runtime verification in real RimWorld 1.7 (+ MO, CE, Waylith) is still pending and must be reported as not done, without fabricated screenshots or runtime claims.
- 分支 `feature/mfsf-telescope` 将望远镜集成进 MFSF；不得拆成独立 Mod，不得回退或覆盖其他 MFSF 成果，不得改动 CE 武器射程/弹道/命中/射击 LOS/穿透/伤害。
- Surveillance Shift 没有 LICENSE 或许可字段，其素材与代码**未**获再分发授权；只能保留透明占位，不得复制 SS 素材或使用 AI 生图；在获得书面许可前必须在 `docs/telescope-assets.md` 持续报告该许可阻塞。
- 编译与 `Tests/GridTests` 不是游戏内验收；真实 RimWorld 1.7（含 MO、CE、Waylith）运行时验证仍未完成，必须如实标注，不得伪造截图或运行结论。
