using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MSC.Core
{
    // Pure balancing layer: CE continues to resolve actual combat.
    public sealed class WeaponStaminaSettings : IExposable
    {
        public float massReference = 2f, damageReference = 15f, recoilReference = 1f;
        public float sharpPenetrationReference = 5f, bluntPenetrationReference = 20f;
        public float meleeMassWeight = 0.6f, meleeDamageWeight = 0.4f;
        public float rangedMassWeight = 0.3f, rangedRecoilWeight = 0.4f;
        public float meleeHitDamageWeight = 0.7f, meleeHitPenetrationWeight = 0.3f;
        public float rangedHitDamageWeight = 0.7f, rangedHitPenetrationWeight = 0.3f;
        public float minimumFactor = 0.25f, maximumFactor = 4f;
        // Optional exact source DefName overrides; no edits to external Defs.
        public Dictionary<string, float> sourceFactors = new();
        public void ExposeData()
        {
            Scribe_Values.Look(ref massReference, "massReference", 2f);
            Scribe_Values.Look(ref damageReference, "damageReference", 15f);
            Scribe_Values.Look(ref recoilReference, "recoilReference", 1f);
            Scribe_Values.Look(ref sharpPenetrationReference, "sharpPenetrationReference", 5f);
            Scribe_Values.Look(ref bluntPenetrationReference, "bluntPenetrationReference", 20f);
            Scribe_Values.Look(ref meleeMassWeight, "meleeMassWeight", 0.6f);
            Scribe_Values.Look(ref meleeDamageWeight, "meleeDamageWeight", 0.4f);
            Scribe_Values.Look(ref rangedMassWeight, "rangedMassWeight", 0.3f);
            Scribe_Values.Look(ref rangedRecoilWeight, "rangedRecoilWeight", 0.4f);
            Scribe_Values.Look(ref meleeHitDamageWeight, "meleeHitDamageWeight", 0.7f);
            Scribe_Values.Look(ref meleeHitPenetrationWeight, "meleeHitPenetrationWeight", 0.3f);
            Scribe_Values.Look(ref rangedHitDamageWeight, "rangedHitDamageWeight", 0.7f);
            Scribe_Values.Look(ref rangedHitPenetrationWeight, "rangedHitPenetrationWeight", 0.3f);
            Scribe_Values.Look(ref minimumFactor, "minimumFactor", 0.25f);
            Scribe_Values.Look(ref maximumFactor, "maximumFactor", 4f);
            Scribe_Collections.Look(ref sourceFactors, "sourceFactors", LookMode.Value, LookMode.Value);
            sourceFactors ??= new Dictionary<string, float>();
        }
    }

    internal static class WeaponStaminaCost
    {
        private static readonly WeaponStaminaSettings defaults = new();
        private static WeaponStaminaSettings S => global::MSC.MSCMod.Settings?.core?.weaponCosts ?? defaults;
        private static readonly MethodInfo recoilGetter = AccessTools.PropertyGetter(
            AccessTools.TypeByName("CombatExtended.Verb_LaunchProjectileCE") ?? typeof(Verb), "RecoilAmount");
        private static readonly MethodInfo projectileGetter = AccessTools.PropertyGetter(
            AccessTools.TypeByName("CombatExtended.Verb_LaunchProjectileCE") ?? typeof(Verb), "Projectile");
        private static bool recoilFailureLogged, projectileFailureLogged;

        private static float Term(float value, float reference, float weight)
        {
            if (!float.IsFinite(value) || value < 0f) return 0f;
            return Mathf.Clamp(weight, 0f, 2f) *
                (Mathf.Sqrt(value / Mathf.Max(0.01f, reference)) - 1f);
        }

        private static float SourceMultiplier(ThingDef source)
            => source != null && S.sourceFactors.TryGetValue(source.defName, out float modifier) && float.IsFinite(modifier)
                ? Mathf.Clamp(modifier, 0.05f, 10f) : 1f;

        private static float Final(float factor, ThingDef source, ThingDef ammo = null)
        {
            factor *= SourceMultiplier(source);
            if (ammo != source) factor *= SourceMultiplier(ammo);
            float min = Mathf.Clamp(S.minimumFactor, 0.05f, 10f);
            return Mathf.Clamp(factor, min, Mathf.Max(min, Mathf.Clamp(S.maximumFactor, 0.05f, 20f)));
        }

        private static float MassTerm(Thing weapon, float weight)
            => weapon == null ? Term(0f, S.massReference, weight)
                : Term(weapon.GetStatValue(StatDefOf.Mass), S.massReference, weight);

        public static float MeleeAttack(Verb verb)
        {
            if (verb == null) return 1f;
            Thing weapon = verb.EquipmentSource;
            if (weapon == verb.CasterPawn) weapon = null;
            float damage = verb.verbProps.AdjustedMeleeDamageAmount(verb, verb.CasterPawn);
            return Final(1f + MassTerm(weapon, S.meleeMassWeight) +
                Term(damage, S.damageReference, S.meleeDamageWeight), weapon?.def);
        }

        public static float ShieldAttack(Thing shield)
            => Final(1f + MassTerm(shield, S.meleeMassWeight) +
                Term(6f, S.damageReference, S.meleeDamageWeight), shield?.def);

        public static float RangedAttack(Verb verb)
        {
            if (verb == null) return 1f;
            Thing weapon = verb.EquipmentSource;
            float recoil = -1f;
            if (recoilGetter != null)
            {
                try { if (recoilGetter.Invoke(verb, null) is float value) recoil = value; }
                catch (Exception e)
                {
                    if (!recoilFailureLogged)
                    { recoilFailureLogged = true; Log.Warning("[MSC] CE recoil read failed; using weapon mass only: " + e.Message); }
                }
            }
            ThingDef ammo = null;
            if (projectileGetter != null && S.sourceFactors.Count > 0)
            {
                try { ammo = projectileGetter.Invoke(verb, null) as ThingDef; }
                catch (Exception e)
                {
                    if (!projectileFailureLogged)
                    { projectileFailureLogged = true; Log.Warning("[MSC] CE projectile read failed: " + e.Message); }
                }
            }
            return Final(1f + MassTerm(weapon, S.rangedMassWeight) +
                Term(recoil, S.recoilReference, S.rangedRecoilWeight), weapon?.def, ammo);
        }

        public static float Hit(DamageInfo info, bool ranged, ThingDef source = null)
        {
            float damageWeight = ranged ? S.rangedHitDamageWeight : S.meleeHitDamageWeight;
            float penetrationWeight = ranged ? S.rangedHitPenetrationWeight : S.meleeHitPenetrationWeight;
            var armorCategory = info.Def?.armorCategory;
            float reference = armorCategory == DamageArmorCategoryDefOf.Sharp
                ? S.sharpPenetrationReference : S.bluntPenetrationReference;
            float penetration = armorCategory != null && (armorCategory.defName == "Sharp" || armorCategory.defName == "Blunt") ? info.ArmorPenetrationInt : -1f;
            return Final(1f + Term(info.Amount, S.damageReference, damageWeight) +
                Term(penetration, reference, penetrationWeight), source ?? info.Weapon);
        }
    }
}
