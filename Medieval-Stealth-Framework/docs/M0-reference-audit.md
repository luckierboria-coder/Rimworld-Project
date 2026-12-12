# MFSF M0 — 参考资料审计记录（2026-12-12）

本文件服务于根目录开发路径.md 的已冻结需求，不改变产品范围。参考项目不是运行时依赖。

## 输入证据
| 文件 | 实际内容 |
|---|---|
| 3830124904.zip | CAI 5000 1.7 (Unofficial), radmiko.cai500017, 1.7.0.1, 237 个 .cs, 1.7/Assemblies/CombatAI.dll |
| 3827953715.zip | CAI 5000 Performance Fix (1.7), local.cai17.standalonepatch, README 标注 0.1.0 alpha, DLL 无源码 |
| 3820003593.zip | Total Fog 1.0.6, brrainz.totalfog, 1.6/1.7 DLL，无 .cs；LICENSE.md、README 与公开 GitHub |
| 3819508584.zip | Surveillance Shift, ferny.SurveillanceShift, 1.6/1.7, 161 个 .cs；LoadFolders 将 1.6 与 1.7 内容用于 1.7，依赖 VEF |
| 3807968361.zip | 此前 NNE 0.5.0 源码审计，1.6 参考 |

Total Fog 上游源码快照：pardeike/TotalFog commit c8bc5ec7f446ddb8efd86f030e60313bc978a734。尚未证明与上传的 1.0.6 DLL 完全一致。当前仅定位、抽查相关源码，不宣称完成全部 API/渲染审计。

## 1. CAI 性能反例
- Source/MapComponent_FogGrid.cs:820–917 的 OffThreadLoop；891–909 停止 Stopwatch 后按其固定 elapsed 进入 SpinWait，若 remaining>0 且 while 条件成立则存在无限忙等待风险。
- 同一循环每轮处理屏幕 section 与背景预算；有批量主线程提交（929–1155），思想值得参考，但不复制工作线程、原版迷雾写入或全套战斗 AI。
- Source/ShadowCastingUtility.cs / Extras、SightGrid.cs、SightTracker.cs 是算法/网格/阵营视野研究入口。SightGrid.cs 232/670 排队后台动作，需谨慎区分游戏对象线程安全；不直接采用。
- 性能补丁 README：只针对旧 continuation 特定 CombatAI.dll SHA256 34D036A2A119153BC686E76C68C0313EDD26DBA212F027D2A722F39D203B7333；声明测试 1.7.4979/4990，不能认为与此次原生 port 相容。作者短窗口观察每核心 98.87% -> 4.06%，另一次约 98–99% -> 6.70%；非受控 TPS/FPS 实验，不能作为 MFSF 性能承诺。包未提供源码，不反向复制其实现。
- 决策：初版单主线程，预算驱动、事件失效、无空转/忙等待、无 Thread.Abort；只有经过 profiling 且可安全快照纯数据后才考虑后台任务。

## 2. Total Fog 1.7
- Source/Core/FieldOfView.cs：方向扫描、遮挡角、闭合角落、连续区间写入。Source/Core/VisibilityGrid.cs：按阵营计数与已探索状态。优先研究对称 shadowcasting 与可见性差分，不采用逐格 LOS。
- Source/TotalFog/Sight/SectionLayerFog.cs：SectionLayer、Regenerate、Upload、DrawLayer；需核验 1.7 目标签名与 Mesh 生命周期。
- Source/TotalFog/Presentation/ThingVisibility.cs：显示与已知可操作对象分离，Source/TotalFog/Detours/Selector.cs、MouseoverReadout.cs、GenMapUI.cs、Pawn.cs 等为信息泄漏审计入口。
- HaulAIUtility.cs/ReservationUtility.cs 有工作/预约补丁；本项目禁止直接用视觉状态否决日常工作。Source/Tests/HaulingVisibilityTests.cs、OwnedWorkVisibilityTests.cs、TargetCandidateTests.cs、VisibilityLifecycleTests.cs、FogMeshInvalidationTests.cs、FieldOfViewCornerTests.cs 为测试设计参考。
- README 的瞭望塔可驻守/射击、摄像头、声音提示、通知过滤及公平敌人都是玩法参考，MFSF 不引入全套内容；独立战术迷雾不得写原版 FogGrid。Apache-2.0 授权须保留来源及 NOTICE 等义务；目前独立实现，不复制代码。

## 3. Surveillance Shift
- 1.6/Source/MapComponent_FogOfWar.cs:20/115–129 每 12 Tick RecalculateVisibility，并处理通知/警报；383–415 遍历殖民者与建筑进行视野计算，522–536 再提交网格或重建 sections。参考视野源注册与展示，拒绝定时重算所有视野。
- 1.6/Source/ShadowCaster.cs：八分区迭代遮挡扫描，静态 512 容量栈与静态 bounds，未经验证不适合并发/重入；seeOverWalls 仍受天然岩石和屋顶影响。MFSF 按冻结规格默认普通墙穿透，岩石屋顶语义需验证，不能误称 SS 所有阻挡均可穿透。
- 1.6/Source/Buildings/Building_Watchtower.cs:43–86：驻守状态、中心半径、视力倍率；MannedPawn 可能遍历全地图 Pawn，拒绝该高频策略，用驻守任务生命周期登记、轻量验证与退出撤销。
- 1.6/Source/AI/JobDriver_PatrolDuty.cs：移动、抵达、停留、下一个路点、循环；参考原版 Toil 生命周期。不要照搬建筑型路点、完整 guard framework、VEF 依赖或复杂 AI。路点采用轻量坐标数据，处理被命令中断及不可达。
- 乌鸦塔由冻结规格独立设计：Nutrition 缓存、低频结算、固定视野贡献、报警去重，不生成 Pawn。
- CAI port 与 Surveillance Shift 上传包未发现明确 LICENSE；仅独立设计参考，第三方受限文件不得公开再发布。

## 4. M0 实验性源码与验收
已存在 Source/Core/FactionVisibilityGrid.cs，阵营单网格、来源 ID -> 排序唯一格子列表、引用计数、探索标记、差分增删、FIFO 脏格预算。新增 Tests/GridTests/（纯 .NET 10，不依赖 Verse/Unity）、独立 .github/workflows/mfsf-grid-tests.yml。
验证点：重叠贡献、来源移除、探索保留、无变化不刷新、非法 mask 不破坏状态、FIFO 预算、3000 次确定性随机差分测试。GitHub Actions run 48920081591（push 7b10fdbe49531b5293eb75ce65c6ef47e1442715）状态 completed / success；仅证明独立网格测试通过；网格仍未接入真实地图/存档/渲染。
下一步：精确核验 1.7 API 与 Total Fog 版本、制定对称扫描/墙角规则、普通 Pawn 视野缓存失效事件、局部候选发现、设施静态圆形视野掩码与报警；后续测试实际 TPS/P99、既有档加入/卸载、MO 与正常工作。
