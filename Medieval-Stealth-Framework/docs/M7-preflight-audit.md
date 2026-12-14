# Alpha 冻结前审计（2026-12-14）

基线 7f8bbaab4b2a02746c6fd246296f0f56ac9246e6：独立回归 49198916148 与完整打包 49198916121 成功。目标真实版本 1.7.9790 + MO 未实测。下列为源码审计，不是运行时验收。

| 项目 | 结论及后续 |
|---|---|
| 待处理遮挡 | 原实现普通发现采样可能使用未处理遮挡，设施则会全图积压时错误负采样。新增 PendingOpacityQueue：16格区块占用、FIFO 去重；局部保守重叠时跳过采样且不推进 LastSample，旧租约仍按原时间过期；无关区块继续。普通实时确认使用现有原版 LOS 回退，设施局部不确定时不授权。区块粗粒度可能多延期；未改变格子渲染暂存旧覆盖的限制。 |
| 调度与确认过期 | 三通道预算保证稳定列表中有进度，但不能保证接触租约始终在180 ticks内续期；候选轮转、移动、队列及大半径会增加延迟。禁止自动延长租约或虚构曝光，需实测。UpdateIntervalTicks > ContactMaxGapTicks 可导致难以积累确认，待设置提示及实际平衡。 |
| 存档与缓存 | 探索 bitset 和必要持久状态保存；局部队列、掩码、见证提示、接触书在 ResetTransient 重建。新增队列随 ResetTransient 清空。安全卸载及加入仍需真实存档测试。 |
| 功能依赖 | 呈现需迷雾+Pawn隐藏，NPC潜行需潜行开关，既有攻击/搜索需战斗目标过滤；默认实验关。当前未强制自动开启依赖。 |
| 盟友共享 | 实时目标确认已查询同阵营/盟友见证者，但 MapComponentUpdate 的地形迷雾只传玩家阵营网格，尚不满足第16节盟友地形视野共享。必须补齐并验证关系变化/探索记忆/渲染预算，不能称该功能完整。 |
| 文档 | 新增本双语审计及项目 AGENTS。历史根路线第1–45节、README/ALPHA-TEST/SAFE-REMOVAL及既有审计指南仍存在单语或部分翻译，需逐步全译，未冒充双语完成。 |

下一步：验证本轮CI；处理盟友地形视野合并及撤销，完善设置依赖提示与 Alpha 验收说明，然后冻结测试候选。不要继续扩展无关机制。所有实测需用户游戏环境；不声称性能达标。

---

# Pre-Alpha freeze audit (2026-12-14)

Baseline 7f8bbaab4b2a02746c6fd246296f0f56ac9246e6: standalone regression 49198916148 and full packaging 49198916121 succeeded. Actual target 1.7.9790 + MO has not been tested. The following is a source audit, not runtime acceptance.

| Item | Finding and next action |
|---|---|
| Pending opacity | Previously ordinary discovery samples could use unprocessed opacity, while facilities could produce false negative samples during a map-wide backlog. New PendingOpacityQueue: 16-cell chunk occupancy and coalesced FIFO; conservative local overlap skips sampling without advancing LastSample, existing leases still expire normally, unrelated chunks continue. Ordinary live confirmation retains native LOS fallback; facilities do not authorize when locally uncertain. Chunk granularity may over-defer; temporary stale rendering coverage remains a limitation. |
| Scheduling and confirmation expiry | Three lanes ensure progress on stable lists but cannot guarantee renewal within 180 ticks; candidate rotation, movement, queues and large radii increase latency. Do not automatically extend leases or invent exposure; measure in game. UpdateIntervalTicks > ContactMaxGapTicks can prevent accumulation, pending settings guidance and real balancing. |
| Saves and caches | Exploration bitset and necessary durable state are serialized; local queues, masks, witness hints and contact books rebuild at ResetTransient. The new queue clears on ResetTransient. Safe removal and addition still require real save tests. |
| Feature dependencies | Presentation requires fog plus Pawn concealment, NPC sneak requires sneak, existing attack/search require combat targeting; experiments default off. Dependencies are not automatically enabled. |
| Allied sharing | Live target confirmation already checks same-faction/allied witnesses, but MapComponentUpdate passes only the player faction grid to terrain fog. Section 16 allied terrain visibility is therefore incomplete. Implement and verify alliance changes, exploration memory and render budgets before claiming completion. |
| Documentation | New bilingual audit and project AGENTS. Legacy root Sections 1–45, README/ALPHA-TEST/SAFE-REMOVAL and older audit guides are monolingual or partially translated; full translation remains pending and is not claimed complete. |

Next: verify this CI; implement allied terrain visibility union and withdrawal, improve dependency guidance and Alpha acceptance instructions, then freeze a test candidate. Do not expand unrelated mechanics. Actual testing requires the user's game environment; no claim of performance acceptance.
