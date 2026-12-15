# CE 1.7 API 审计 / CE 1.7 API Audit

状态：基于上游源码的初步审计；不是已安装游戏环境的运行验证。

## 审计来源 / Source snapshot

- Repository: CombatExtended-Continued/CombatExtended
- Branch: Development
- Commit: bc7503827000a336c1aaec6016ef865cf34bfc6b (2026-12-13)
- CE About.xml declares packageId CETeam.CombatExtended and supports RimWorld 1.7.
- CE build toolchain: net10.0, Krafs.Rimworld.Ref 1.7.5021-unstable, Lib.Harmony 3.0.0-rc.4.
- Main source: Source/CombatExtended/CombatExtended/Verbs/Verb_MeleeAttackCE.cs.
- Stat source: Defs/Stats/Stats_Pawns_Combat.xml and Patches/Core/Stats/Stats.xml.

## 已确认 / Confirmed

- Verb_MeleeAttackCE.TryCastShot contains the CE melee attack resolution path: hit roll, dodge, parry, critical hit, and damage application.
- CE GetHitChance reads StatDefOf.MeleeHitChance.
- CE defines/patches the Pawn melee stats MeleeCritChance, MeleeDodgeChance, and MeleeParryChance.
- MeleeDodgeChance is processed by CE.StatWorker_MoveSpeed and is related to movement capacity.
- CE's parry path checks CanDoParry and the map-level ParryTracker.
- DoParry receives an isRiposte flag. On riposte it applies damage using the defender's melee verb or shield bash; this is the correct narrow integration point to audit for counter fatigue and Master recovery.
- MeleeCounterParryBonus is an equipped weapon stat used in the attacker's effect on the defender's parry chance. It is not itself a direct riposte-damage multiplier.
- CE's current source project targets net10.0 and uses the same RimWorld reference and Harmony package versions selected for MCS.

## 尚未确认 / Outstanding

- Exact behavior and formula of the vanilla MeleeWeapon_CooldownMultiplier and MeleeDamageFactor in the exact target game build.
- Whether stance attack-speed changes should use MeleeWeapon_CooldownMultiplier only or require a CE-specific hook.
- Exact method signature and invocation coverage for received-hit fatigue, including CE's direct riposte damage path.
- Robust source attribution for downed/kill transitions caused by normal melee attacks and ripostes.
- Actual installed CE version and exact RimWorld 1.7 runtime version used for user acceptance.
- Full MO weapon DefName list and classification coverage.
- Actual runtime compatibility, save/load, and performance.

## 初步实现原则 / Preliminary implementation rules

- Use StatDef offsets/factors where possible: MeleeHitChance, MeleeCritChance, MeleeDodgeChance, MeleeParryChance, MoveSpeed, MeleeWeapon_CooldownMultiplier, and MeleeDamageFactor after exact target-build verification.
- Use reflection-based Harmony targeting for CE types so MCS does not redistribute or require a compile-time copy of CombatExtended.dll.
- Count attack fatigue once for a valid melee attack attempt; skip calls rejected before the attack due to FullBodyBusy or equivalent preconditions.
- Count received-hit fatigue only for an actual connected melee hit. Dodge and parry must not count as received hits.
- Audit DoParry(isRiposte) separately because CE ripostes can apply damage directly without running the normal TryCastShot path.
- Attribute Master down/kill recovery only to the Pawn that actually caused the transition while Master is active.
- Ranged verbs are excluded from MCS stance and fatigue hooks.
- Every Harmony patch must have target-version checks, fail-safe behavior, and rate-limited logging.
