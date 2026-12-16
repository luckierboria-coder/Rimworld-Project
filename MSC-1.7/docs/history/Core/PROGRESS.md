# MSC 统一开发入口 / MSC unified development entry

## 中文
- 2026-12-16：用户决定将 MSC: Melee 与 MSC: Range 放在同一对话统一开发。工程管理采用同一集成开发分支 `agent/gpt62/msc-unified-20261216`，避免共享 Core 在两条分支上独立演进。
- 保留三个安装模块：MSC: Core（唯一战斗耐力池）、MSC: Melee、MSC: Range。保留历史项目目录和构建文件名，暂不移动目录。
- 源码入口：`MSC-Core-1.7/`、`MSC-Melee-1.7/`、`Combat-Stands-Ranged-1.7/`。共享耐力规则见 Core README；各模块读取自身 AGENTS、规格及 PROGRESS。
- 集成基线：Melee 3fb39d755de07066e263dfb5f063595da4bc9f08（CI 49680074265 成功）；Range 202c2424c42ed88dd5c003eb322298012f7948ca（CI 49680193710 成功）。两个基线的 Core 文件 blob 完全一致，只保留一份。集成后的构建与游戏内共存仍需验证。
- 原开发分支及 PR 保留历史记录，不再作为并行开发主线；不要分别合入以免重复或冲突。集成分支不直接合入 main。
- 下一步：验证统一分支两模块编译；接入 Range 的 CE 远程攻击/受击事件；完成 Melee 的训练器与奖励机制；测试耐力池共用、恢复一次、归零取消及存档。
- 限制：Range 目前仅有耐力事件适配器，无实际 CE 远程事件绑定；未完成真实游戏测试。跨模块姿态互斥未冻结。

## English
- 2026-12-16: User requested one conversation for MSC: Melee and MSC: Range development. Engineering uses a single integration branch, `agent/gpt62/msc-unified-20261216`, to avoid parallel divergence of shared Core.
- Retain three installable modules: MSC: Core (sole combat stamina pool), MSC: Melee, MSC: Range. Retain historical project directory and build filenames for now.
- Source entry points: `MSC-Core-1.7/`, `MSC-Melee-1.7/`, `Combat-Stands-Ranged-1.7/`. Core README owns shared stamina rules; read each module's AGENTS, specification and PROGRESS.
- Integration baselines: Melee 3fb39d755de07066e263dfb5f063595da4bc9f08 (CI 49680074265 succeeded); Range 202c2424c42ed88dd5c003eb322298012f7948ca (CI 49680193710 succeeded). Core file blobs match exactly and are retained once. Integrated build and in-game coexistence still need validation.
- Preserve prior branches and PRs as historical records, not parallel development tracks; do not merge them separately to avoid duplication/conflict. Do not merge the integration branch directly into main.
- Next: validate both builds on the integrated branch; bind Range CE ranged attack/hit events; implement Melee trainers and rewards; test shared stamina, single recovery, depletion cancellation and saves.
- Limitations: Range currently has event adapters only, no actual CE ranged-event binding; no real game test yet. Cross-module stance exclusivity remains unresolved.
