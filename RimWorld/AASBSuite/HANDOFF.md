# 简体中文

接手分支 `feature/aasb-suite-1.7`，目录 `RimWorld/AASBSuite`。先核对 PR 和最新 SHA，再从该提交创建自己的分支。四个项目互不依赖。

1. 优先检查 TL2AASB/Source/TL2AASB.cs。当前只接受一张 TL 玩家主图。按层号迁移，不移动 VMF 子图坐标。先用可丢弃副本，检查报告、所有连接、门口占地、DBH、区域、载具上下车与二次读档。缺少完整目标档的本地副本，禁止将模拟通过写成实机通过。
2. AASBPerf 的 Hooks.cs 固定 AASB MVID 为 e4f08b0d-c93a-4bf0-953d-ac2ef50caf89。升级前重新核验 IL。不要盲目去掉版本检查。对比 200 Pawn 搬运与战斗的帧时间、Tick 和 GC。
3. AASBHeat 的 Heat.cs 管配对，Exchange.cs 管公式。检查拆墙、开洞及存读档。木梯只改 XML 和贴图，检查已有金属电梯。

# English

Use branch `feature/aasb-suite-1.7`, path `RimWorld/AASBSuite`. Check the PR and tip SHA before branching from it. The four projects are independent.

1. Start with TL2AASB/Source/TL2AASB.cs. It accepts one TL player map. Remap by level without shifting VMF interior coordinates. Test on a disposable copy, inspect the report, links, entry footprints, DBH, zones, vehicle boarding and a second reload. A local copy of the full target was unavailable. Keep simulations distinct from in-game validation.
2. AASBPerf Hooks.cs pins AASB MVID e4f08b0d-c93a-4bf0-953d-ac2ef50caf89. Recheck IL before upgrading. Keep the version guard. Compare frame time, ticks and GC with 200 pawns hauling and fighting.
3. AASBHeat Heat.cs pairs rooms and Exchange.cs calculates transfers. Check wall removal, holes and reloads. The lift changes only XML and art. Check pre-existing metal lifts.
