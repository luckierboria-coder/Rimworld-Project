# CE 1.7 API 审计 / CE 1.7 API Audit

状态：基于上游源码的接口审计；不是已安装游戏环境的运行验证。

## 审计来源 / Source snapshot

- Repository: CombatExtended-Continued/CombatExtended
- Branch: Development
- Commit: bc7503827000a336c1aaec6016ef865cf34bfc6b (2026-12-13)
- CE About.xml declares packageId CETeam.CombatExtended and supports RimWorld 1.7.
- CE build toolchain: net10.0, Krafs.Rimworld.Ref 1.7.5021-unstable, Lib.Harmony 3.0.0-rc.4.
- Main source: Source/CombatExtended/CombatExtended/Verbs/Verb_MeleeAttackCE.cs.

## 已确认 / Confirmed

- Verb_MeleeAttackCE.TryCastShot contains the CE melee attack resolution path: hit roll, dodge, parry, critical hit, and damage application.
- TryCastShot first checks CasterPawn.stances.FullBodyBusy and returns false before attack resolution. The MSC: Melee prefix therefore skips fatigue when FullBodyBusy is true.
- Normal connected melee attacks call ApplyMeleeDamageToTarget(LocalTargetInfo). Its postfix records received-hit fatigue only for Pawn targets; misses, dodges, and parries do not call this damage method.
- CE weapon ripostes inside DoParry call the defender's CE melee verb's ApplyMeleeDamageToTarget(caster), so the same received-hit hook catches weapon ripostes.
- Shield ripostes are a special case: DoParry directly calls caster.TakeDamage(DamageInfo) when parryThing is Apparel_Shield, bypassing ApplyMeleeDamageToTarget. A DoParry postfix records the received hit for this shield-riposte branch only.
- DoParry(Pawn defender, Thing parryThing, bool isRiposte, bool deflected) is the event point for a riposte. Its prefix records the defender's attack fatigue when isRiposte is true.
- CE GetHitChance reads StatDefOf.MeleeHitChance.
- CE defines/patches the Pawn melee stats MeleeCritChance, MeleeDodgeChance, and MeleeParryChance.
- CE's parry path checks CanDoParry and the map-level ParryTracker.
- MSC: Melee does not create a second parry tracker or reimplement CE hit/damage resolution.

## 当前实现边界 / Current implementation boundaries

- Harmony targets CE types by reflection; MSC: Melee does not compile against or redistribute CombatExtended.dll.
- Attack fatigue is recorded in the TryCastShot prefix after checking FullBodyBusy.
- Received-hit fatigue is recorded in ApplyMeleeDamageToTarget postfix for Pawn targets.
- Riposte attack fatigue is recorded in DoParry prefix. Shield-bash received-hit fatigue is recorded in DoParry postfix only when parryThing is Apparel.
- Special Verb_MeleeApplyHediff riposte behavior still requires exact coverage verification; do not claim all possible third-party melee verbs are covered.
- No Harmony patch changes CE damage, armor, hit resolution, dodge, parry, critical, or riposte formulas.

## 尚未确认 / Outstanding

- Exact behavior and formula of vanilla MeleeWeapon_CooldownMultiplier and MeleeDamageFactor in the exact target game build.
- Whether stance attack-speed changes should use MeleeWeapon_CooldownMultiplier only or require a CE-specific hook.
- Robust source attribution for Master down/kill transitions caused by normal melee attacks and ripostes.
- Full MO weapon DefName list and classification coverage.
- Actual installed CE version and exact RimWorld runtime version used for acceptance.
- Actual runtime compatibility, save/load, and performance.

## 初步实现原则 / Preliminary implementation rules

- Use StatDef offsets/factors where possible: MeleeHitChance, MeleeCritChance, MeleeDodgeChance, MeleeParryChance, MoveSpeed, MeleeWeapon_CooldownMultiplier, and MeleeDamageFactor after exact target-build verification.
- Count attack fatigue once per valid melee attack attempt. Skip TryCastShot calls rejected by FullBodyBusy.
- Count received-hit fatigue only for an actual connected melee hit. Dodge and parry do not count.
- Count a riposte as a melee attack by the riposting Pawn; do not count the defender's successful parry as a received hit.
- Every Harmony patch must have target-version checks, fail-safe behavior, and rate-limited logging.
