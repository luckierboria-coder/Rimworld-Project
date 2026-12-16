# MSC 开发进度 / Progress

## 中文
- 2026-12-16：用户批准从三个安装包合并成一个 MSC Mod。权威路径 MSC-1.7/，分支 agent/gpt62/msc-unified-20261216，PR #88。集成基线 b2ebd15e21938d0664ed3f07371bfa82d6b7c5ca 的两个模块 CI 49681844213、49681844226 均成功。
- 本次迁移保留全部功能源码、分类 XML、历史规格/审计/测试文档；单项目 MSC.csproj、单 DLL MSC.dll、单 Package ID allen.msc，统一设置页签（耐力、近战、远程）。旧三项目安装目录及旧 CI 在当前分支移除，历史仍可从原提交恢复。唯一 Core 耐力存档保留现有 Scribe key；旧原型设置及包 ID 迁移未实现。
- 现有近战逻辑与远程框架保留；增加销毁 Pawn 时共用耐力/远程状态清理。尚未确认统一构建结果。远程 CE Hook、实际姿态及 AI、近战训练器/奖励、图标与双语游戏本地化、真实游戏/性能/存档验证未完成。跨模块姿态互斥未冻结。
- 下一步：统一 CI；远程事件和近战训练器。

## English
- 2026-12-16: User approved merging three install packages into one MSC mod. Authoritative path MSC-1.7/, branch agent/gpt62/msc-unified-20261216, PR #88. Both module CI runs 49681844213 and 49681844226 passed at integration baseline b2ebd15e21938d0664ed3f07371bfa82d6b7c5ca.
- This migration retains functional sources, classification XML and historical specs/audits/tests; single MSC.csproj, MSC.dll, package ID allen.msc, and one settings page with stamina/melee/range tabs. Old install directories and CI are removed on this branch; history remains recoverable from prior commits. The existing sole Core stamina Scribe key is retained; old prototype settings/package-ID migration not implemented.
- Existing melee logic and ranged framework retained; shared stamina and ranged state cleanup on Pawn destruction added. Unified build not yet confirmed. Range CE hooks, actual stances and AI, melee trainers/rewards, art and bilingual in-game localization, runtime/performance/save tests remain outstanding. Cross-module stance exclusivity remains unfrozen.
- Next: unified CI, then ranged events and melee trainers.
