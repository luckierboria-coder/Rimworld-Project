# CE 1.7 API 审计 / CE 1.7 API Audit

状态：基于上游源码的接口审计；不是已安装游戏环境的运行验证。

## 审计来源 / Source snapshot

- Repository: CombatExtended-Continued/CombatExtended
- Branch: Development
- Commit: bc7503827000a336c1aaec6016ef865cf34bfc6b (2026-12-13)
- CE supports RimWorld 1.7 and its current source build uses net10.0.
- Main source: Source/CombatExtended/CombatExtended/Verbs/Verb_MeleeAttackCE.cs.

## 已确认 / Confirmed

- Verb_MeleeAttackCE.TryCastShot contains CE hit, dodge, parry, critical, and damage resolution.
- TryCastShot checks CasterPawn.stances.FullBodyBusy before attack resolution. MSC: Melee skips attack fatigue when FullBodyBusy is true.
- Normal connected melee attacks call ApplyMeleeDamageToTarget(LocalTargetInfo). The postfix records received-hit fatigue only for Pawn targets; misses, dodges, and parries do not call this damage method.
- CE weapon ripostes inside DoParry call the defender's CE melee verb's ApplyMeleeDamageToTarget(caster), so the same hit hook covers weapon ripostes.
- Shield ripostes are a special case: DoParry directly calls caster.TakeDamage(DamageInfo) when parryThing is Apparel_Shield. MSC: Melee records the received hit in DoParry postfix and applies the riposte damage factor through Pawn.TakeDamage.
- DoParry(Pawn defender, Thing parryThing, bool isRiposte, bool deflected) is the riposte event point. Its prefix records the riposter's attack fatigue and opens a scoped riposte context.
- GetComparativeChanceAgainst(Pawn attacker, Pawn defender, StatDef stat, float baseChance, float defenderSkillMult) is used both for normal critical chance and the defender's riposte roll. MSC: Melee tracks the current TryCastShot caster and modifies only the MeleeCritChance comparison where the attacker is the parrying Pawn, avoiding a global Counter critical-chance increase.
- CE provides MeleeCritChance, MeleeDodgeChance, and MeleeParryChance; CE hit chance reads MeleeHitChance.
- CE's parry path uses CanDoParry and the map-level ParryTracker. MSC: Melee does not create a second parry tracker.

## MSC: Melee stat integration

- Runtime StatParts are registered after Def loading on MeleeHitChance, MeleeCritChance, MeleeDodgeChance, MeleeParryChance, MeleeDamageFactor, MeleeWeapon_CooldownMultiplier, and MoveSpeed.
- StatPart changes are Pawn-scoped and use the active melee stance.
- Counter and Skirmish riposte damage modifiers are scoped to the CE DoParry context and only scale Pawn.TakeDamage calls whose Instigator is the riposting Pawn.
- No Harmony patch changes CE hit resolution, armor, dodge, parry, critical, or riposte algorithms.

## 尚未确认 / Outstanding

- Exact behavior of every stat worker in the user's installed CE build.
- Whether weapon-specific cooldown requests need a second StatPart integration point.
- Full MO weapon DefName list and category mapping.
- Special Verb_MeleeApplyHediff and third-party riposte coverage.
- Actual installed CE/RimWorld versions, save/load behavior, and performance.

## Validation boundary

The current source compiles in GitHub Actions. No claim is made that runtime StatPart registration, Harmony patch coverage, save compatibility, or in-game behavior has passed testing.
