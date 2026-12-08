# RimPacts GWP M0 — military-entry coverage audit

Target binaries: RimPacts SHA-256 `96435aec35c7bd84c435597a04aadf978bda985cec60b16cd0a2ac76878c8422`; RimWorld Assembly-CSharp SHA-256 `0be7a7ea4b3111d4430f45b36c234a5e43287880b0514b23915f2ef9a0629e16`.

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
- The actual game version and RimPacts binary must match the recorded fingerprints. Any mismatch aborts installation.
- Save compatibility, TPS overhead, long-run faction simulation and world-war regression testing remain release gates.
