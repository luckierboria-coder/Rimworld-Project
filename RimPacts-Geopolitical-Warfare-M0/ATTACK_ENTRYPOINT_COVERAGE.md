# RimPacts GWP M0 — military-entry coverage audit

Compatibility note / 兼容性说明：these hashes are historical audit references only and are not checked by GWP. GWP resolves methods by name and validates live API/IL structure. / 这些哈希仅为历史审计参考，GWP 不再检查它们；GWP 按名称解析方法并检查实时 API／IL 结构。

## Direct PendingConquest construction call sites

| Original caller | GWP hook | Check placement |
|---|---|---|
| AtFrontRoll | AtFrontAttackTranspiler | Delegates to checked method |
| AtFrontAttack | AtFrontAttackTranspiler | Before RNG delay and plan queue |
| AtTargetStrike | AtTargetStrikeTranspiler | After attacker selection, before active-target state/message |
| MpQueueOffensive | OrderedTargetTranspiler | Filter original sorted target pool |
| MpPurgeQueue | OrderedTargetTranspiler | Filter original sorted target pool |
| MhOrderAttack | BeforeCharge | Before silver is consumed |
| AxRaidOpen | AxRaidOpenTranspiler | Before raid log and plan creation |
| N6OffensiveNow | OrderedTargetTranspiler | Filter original sorted target pool |
| AdRetakeTry | AdRetakeTryTranspiler | Before RNG delay |
| HyLandRequest | BeforeCharge | Before royal favor is consumed |
| MlQueueCrusadeOffensive | OrderedTargetTranspiler | Filter original sorted target pool |
| MlSkyRequest | MlSkyReqTargetTranspiler + SkyBeforeCharge | Filter static target selector; guard before silver |
| OsOrderAttack | OsCandidates | Filter both original attacker pools |
| NxDevSpectatePair | NxDevSpectatePairTranspiler | Before plan creation |
| TtWarnChosen | TtWarnChosenTranspiler | Before plan creation |
| RkPmcRogueStrike | RkPmcRogueStrikeTranspiler | Before plan creation |
| RkSdPurgeStart | RkSdPurgeStartTranspiler | Before plan creation |
| VnPunitiveRun | VnPunitiveRunTranspiler | Preflight exact original candidate predicate before OffsetPower; filter ordered pool |
| AnnounceOffensive | AnnouncePrefix | Central final barrier before announcement/plan creation |
| OrderPuppetAttack | PuppetOrderPrefix | Before puppet order side effects |
| ResolveConquestAfterDefendLoss | ResolveConquestPrefix | Before follow-up plan creation |

## Other strategic action paths

- PickTarget, TtWarTry and ProcessOffensivePlans: additional qualification on original CanTarget calls.
- YrFateTarget: fallback settlement pool filtered.
- WorldWarTreeQuarterAutoRetake: original faction candidate pool filtered.
- WorldWarQuestPickAssault: only this attack caller wraps OrderLikeReachable; the shared helper is not globally patched because land-purchase code also calls it.
- WorldWarRaidPickSender: candidate sender list filtered against the actual map parent faction and tile.
- CanOrderPuppetAttack: result post-filtered; OrderPuppetAttack also has a pre-entry guard.
- MlSkyReqTarget: its second (enemy settlement) Where pipeline is filtered; its first Where remains the original own-settlement input to RimPacts' ordering logic.
- LgcRiseAnnounce, EpPendAnnounce and WfAnnounce: pre-entry checks prevent their pending records/logs from being created for remote targets.
- RlKnPurgeRaidStart: rechecks PickTarget's selected target before creating its purge record.
- Ft2StartTrack: checks actual resolved attacker/target before creating its persistent tracking record.
- TryRevertConquered: checks original-owner retake before revolt/corridor state is changed.
- AnnounceOffensive central prefix covers LgcRiseAnnounce, RlKnPurgeRaidStart, EpPendAnnounce, TtWarTry, WfAnnounce, Ft2StartTrack, TryRevertConquered, RunOffensiveDirection and ProcessOffensivePlans when they funnel through it.

## Important limits still open

- Runtime Harmony transpiler application and branch/exception-region verification have not yet been executed in RimWorld.
- External CBF/VOE/EES or other mods may create independent military actions outside RimPacts; they are not silently claimed as covered.
- GWP no longer requires an exact binary fingerprint. Required method/API discovery and live IL-anchor validation determine compatibility. / GWP 不再要求二进制指纹完全一致；兼容性由必要方法／API 发现和实时 IL 锚点验证决定。
- Save compatibility, TPS overhead, long-run faction simulation and world-war regression testing remain release gates.


## 中文说明 / Chinese summary
本清单记录 GWP 当前覆盖的 RimPacts 军事入口，以及各入口执行距离准入检查的位置。它不代表这些入口已经在真实游戏中全部通过运行验证。任何缺失、歧义或 IL 结构不兼容的目标都会导致安装回滚，而不会继续盲目注入。程序集哈希变化本身不再构成拒绝理由。
