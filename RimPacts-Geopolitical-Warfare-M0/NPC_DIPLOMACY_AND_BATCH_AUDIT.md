# Build 11: NPC diplomacy and bounded batch search audit

Target RimPacts DLL SHA-256: 96435aec35c7bd84c435597a04aadf978bda985cec60b16cd0a2ac76878c8422. Reopened 1.7/Assemblies/RimPacts.dll from the supplied 3762723122.zip.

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
