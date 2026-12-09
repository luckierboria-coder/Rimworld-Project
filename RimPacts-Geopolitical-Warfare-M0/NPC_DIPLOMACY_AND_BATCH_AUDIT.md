# Build 11: NPC diplomacy and bounded batch search audit

Historical source note / 历史源码依据：the supplied RimPacts 1.7 assembly was used to inspect the APIs and IL patterns below. Its SHA-256 is not enforced by GWP; current compatibility is checked structurally at runtime. / 下列 API 和 IL 结构依据用户提供的 RimPacts 1.7 程序集分析；GWP 不再强制校验其 SHA-256，运行时按结构检查兼容性。

## Verified diplomacy evidence
- MethodDef 4744 NpcTreatyBetween(Faction,Faction): IL 020328e91d000604fe012a = this.AllyOf(a)==b. No general NPC treaty index is consulted.
- ActiveTreaty FieldDef 47 faction is the only faction endpoint; FieldDef 46 def, 49 expireTick. get_TreatyIndex MethodDef 8709 groups the treaty list by that endpoint. Existing player-side treaty classification remains in use.
- MethodDef 7605 TradeExLeagueMemberPair checks distinct NPC factions and native membership of both. MethodDef 7579 TradeExLeagueActive requires membership, dues paid, and no returned war-with-member. The supplied Features_and_Numbers.md trade-league section describes an economic, not military, agreement.
- Decision: recognize only a mutually active NPC trade-league pair as friendly (x1.5), never as military alliance. Native active status takes precedence over any simplified interpretation of the guide. No ordinary goodwill or generic post-war cooldown is converted into a treaty. Special race-specific truce systems are not proven equivalent to friendly treaties and are not added here.
- AtWarBetween MethodDef 8139 calls FindWarBetween; unchanged. AllyOf 7657 already covers native NPC alliance and player treaty fallback; existing cached alliance handling retained.

## Native batching
No new pathfinder. On repeated requests in a single scope (third distinct query, at least four unqueried defender settlements), run bounded multi-source FloodPathsWithCost for all candidate tiles. First pass normal; second pass sets outgoing edges of every enemy settlement to a cost above the bound. Enemy settlements remain valid endpoints but are not legal intermediates. Positive edge costs ensure the cheapest clear endpoint cost equals the individual forbidden-intermediate query; a source that is also an enemy blocker falls back to individual searches. Store only target costs, not a global distance matrix. The original single-target path remains for small pools and arbitrary map targets.
- Pre-index origin tiles and enemy settlement sets; cache diplomacy by faction triple instead of re-evaluating it for every tile.
- Do not retain a scope across ProcessOffensivePlans, which may mutate ownership while iterating.
- Reject hard-blocked edges before attempting native difficulty reads, including impassable oceans.
- No cross-tick persistent route cache. No new tick processing. Live TPS improvements and same-tick mutation behavior still need testing; do not claim benchmark results.


## 中文摘要 / Chinese summary
- NPC 条约判定沿用 RimPacts 原生逻辑；仅将双方均处于有效状态的 NPC 贸易联盟视为友好关系（成本倍率 ×1.5），不将其视为军事同盟。
- 批量寻路复用 RimWorld 原生 `FloodPathsWithCost`，仅在重复目标查询达到阈值后启用有界多目标搜索；敌方据点可作为终点，但不能作为中间通路。
- 不跨 Tick 持久化外交或路线缓存，不新增 Tick 处理。TPS 和同 Tick 状态变化仍需在真实游戏中测试。
