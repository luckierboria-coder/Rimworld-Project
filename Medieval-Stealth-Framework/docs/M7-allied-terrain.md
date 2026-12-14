# 盟友地形视野共享

- 原有阵营独立网格保留；玩家渲染读取己方与当前直接盟友的可见并集，通用地形查询也校验当前关系。不会通过盟友的盟友传递视野，不共享其历史探索位图。
- 现有盟友候选列表按 FactionSharingRefreshTicks 更新（默认60）；新联盟发现有相应延迟。每次目标确认及地形授权复核当前关系，解除同盟立即不再授权；每个地图 Tick/当前地图帧刷新玩家并集。渲染仍按原分块预算更新，旧网格画面可能暂时滞后，不能宣称瞬间重绘。
- 玩家已实际获得的视野记忆并入原探索 bitset，拆除联盟不会撤销已保存记忆。盟友新掩码构建时记录可见格，初次共享的已有覆盖按小片导入；若在导入前失去视野，尚未采集的旧覆盖可能不保留。非玩家阵营的永久探索不额外存档。
- 总脏格预算跨所有共享网格轮转；新增盟友已有覆盖导入预算受 OpacityInitCellsPerTick 限制，每盟友每 Tick 最多256格；不逐帧合并整图或复制盟友掩码。每次掩码记录有额外 O(掩码格数) 成本；多盟友渲染查询增加开销。性能需实测。
- 验收：敌/中立/盟友、两个盟友重叠、解盟/重结盟、无渲染情况下记忆、停用共享、保存重载、地图切换、覆盖更新延迟和 P99；原版 FogGrid 不改。仍需实际1.7.9790＋MO验证。

---

# Allied terrain visibility

- Independent faction grids remain intact; the player renderer reads the union of own and current direct-allied visibility, and the general terrain query checks current relations. No transitive allies-of-allies sharing or allied historical exploration bitsets.
- Existing ally candidates refresh via FactionSharingRefreshTicks (default 60); acquiring a new alliance has corresponding discovery latency. Every target confirmation and terrain authorization revalidates the current relation, so revocation stops authorization immediately; the player union refreshes each map tick/current-map frame. Rendering remains chunk-budgeted and stale visuals may briefly persist; instantaneous redraw is not claimed.
- Actually acquired player visibility is recorded in the original exploration bitset; revocation does not erase saved memory. New ally masks record visible cells when built; existing coverage at initial sharing is imported in small slices. Coverage lost before import may not be retained if not yet sampled. Non-player durable exploration is not newly serialized.
- The total dirty-cell budget rotates across shared grids; importing existing allied coverage is bounded by OpacityInitCellsPerTick, at most 256 cells per ally per tick. No full-map merge per frame or copied ally masks. Remembering masks adds O(mask cells) work; many allies increase render lookup cost. Performance requires measurement.
- Acceptance: hostile/neutral/allied factions, two overlapping allies, revocation/re-alliance, memory with rendering off, disabling sharing, save/reload, map switching, coverage-update latency and P99; original FogGrid unchanged. Actual 1.7.9790 + MO verification remains outstanding.
