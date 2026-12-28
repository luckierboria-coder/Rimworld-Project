using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace WaterMovementRealismLargePawnCompatibility
{
    [StaticConstructorOnStartup]
    internal static class Bootstrap
    {
        static Bootstrap()
        {
            var harmony = new Harmony("allen.wmrp.largepawnmelee");
            LargePawnMeleePatch.Apply(harmony);
            Log.Message("[WMRP Large Pawn Melee Compatibility] Initialized.");
        }
    }

    internal static class LargePawnMeleePatch
    {
        private const string OriginalWmrpHarmonyId = "allen.watermovementrealismpatch";
        private static readonly MethodInfo PrefixMethod = typeof(LargePawnMeleePatch).GetMethod(
            nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic);

        private static MethodInfo swimmingDetector;

        internal static void Apply(Harmony harmony)
        {
            PatchNamedMethods(harmony, typeof(Verb), "CanHitTargetFrom");
            PatchNamedMethods(harmony, typeof(Verb), "TryStartCastOn");

            // The original WMRP checks only pawn.Position. For multi-cell pawns,
            // suppress that center-cell result so the per-cell checks below become
            // authoritative, without skipping the game's actual cast-start logic.
            Type originalPatch = AccessTools.TypeByName("WaterMovementRealismPatch.MeleeInDeepWaterPatch");
            MethodInfo originalDetector = originalPatch == null ? null :
                AccessTools.Method(originalPatch, "CasterIsSwimming");
            if (originalDetector != null)
                harmony.Patch(originalDetector, postfix: new HarmonyMethod(
                    typeof(LargePawnMeleePatch).GetMethod(nameof(OriginalSwimmingDetectorPostfix),
                        BindingFlags.Static | BindingFlags.NonPublic)));

            Type meleeVerbType = AccessTools.TypeByName("Verse.Verb_MeleeAttack");
            if (meleeVerbType != null)
                PatchNamedMethods(harmony, meleeVerbType, "TryCastShot");
            else
                Log.Warning("[WMRP Large Pawn Melee Compatibility] Verb_MeleeAttack was not found; hit-execution guard was not installed.");
        }

        private static void PatchNamedMethods(Harmony harmony, Type declaringType, string methodName)
        {
            MethodInfo[] methods = declaringType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.Name == methodName && !m.IsAbstract && m.ReturnType == typeof(bool))
                .ToArray();

            foreach (MethodInfo method in methods)
            {
                var prefix = new HarmonyMethod(PrefixMethod);
                prefix.priority = Priority.First;
                prefix.before = new[] { OriginalWmrpHarmonyId };
                harmony.Patch(method, prefix: prefix);
            }
        }

        // Only veto invalid attacks here. Allowed attacks must continue through the
        // original game method so cast-start side effects are preserved.
        private static bool Prefix(object __instance, object[] __args, ref bool __result)
        {
            Verb verb = __instance as Verb;
            if (verb == null || !IsMeleeVerb(verb))
                return true;

            Pawn pawn = verb.Caster as Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
                return true;

            CellRect attackerRect = OccupiedRect(pawn.Position, pawn.Rotation, pawn.def.size);
            if (attackerRect.Width <= 1 && attackerRect.Height <= 1)
                return true;

            object target = FindTarget(__args);
            if (target == null)
                target = ReadMember(__instance, "CurrentTarget");

            if (!TryGetTargetRect(target, out CellRect targetRect))
                return true; // Do not interfere if this overload has no resolvable target.

            foreach (IntVec3 attackCell in attackerRect.Cells)
            {
                if (IsWaterForbidden(pawn.Map, attackCell))
                    continue;

                if (Touches8Way(attackCell, targetRect))
                    return true;
            }

            __result = false;
            return false;
        }

        private static void OriginalSwimmingDetectorPostfix(Verb verb, ref bool __result)
        {
            Pawn pawn = verb?.Caster as Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
                return;

            CellRect rect = OccupiedRect(pawn.Position, pawn.Rotation, pawn.def.size);
            if (rect.Width > 1 || rect.Height > 1)
                __result = false;
        }

        private static bool IsMeleeVerb(Verb verb)
        {
            for (Type type = verb.GetType(); type != null; type = type.BaseType)
            {
                if (type.Name == "Verb_MeleeAttack" || type.Name == "Verb_MeleeAttackDamage")
                    return true;
            }
            return false;
        }

        private static object FindTarget(object[] args)
        {
            if (args == null)
                return null;

            // Prefer LocalTargetInfo/Thing over IntVec3: CanHitTargetFrom overloads
            // commonly carry the attacker's root cell before the actual target.
            foreach (object arg in args)
            {
                if (arg == null) continue;
                if (arg.GetType().Name == "LocalTargetInfo") return arg;
                if (arg is Thing) return arg;
            }
            foreach (object arg in args)
                if (arg is IntVec3) return arg;
            return null;
        }

        private static bool TryGetTargetRect(object target, out CellRect rect)
        {
            rect = default(CellRect);
            if (target == null)
                return false;

            Thing thing = target as Thing;
            if (thing == null)
                thing = ReadMember(target, "Thing") as Thing;

            if (thing != null)
            {
                if (!thing.Spawned)
                    return false;

                rect = OccupiedRect(thing.Position, thing.Rotation, thing.def.size);
                return true;
            }

            object cellValue = target is IntVec3 ? target : ReadMember(target, "Cell");
            if (cellValue is IntVec3 cell && cell.IsValid)
            {
                rect = CellRect.SingleCell(cell);
                return true;
            }

            return false;
        }

        private static CellRect OccupiedRect(IntVec3 position, Rot4 rotation, IntSize size)
        {
            return GenAdj.OccupiedRect(position, rotation, size);
        }

        private static bool Touches8Way(IntVec3 attackerCell, CellRect targetRect)
        {
            foreach (IntVec3 targetCell in targetRect.Cells)
            {
                int dx = Math.Abs(attackerCell.x - targetCell.x);
                int dz = Math.Abs(attackerCell.z - targetCell.z);
                if (dx <= 1 && dz <= 1 && (dx != 0 || dz != 0))
                    return true;
            }
            return false;
        }

        private static bool IsWaterForbidden(Map map, IntVec3 cell)
        {
            if (!cell.InBounds(map))
                return true;

            TerrainDef terrain = map.terrainGrid.TerrainAt(cell);
            if (terrain == null)
                return false;

            try
            {
                if (swimmingDetector == null)
                {
                    Type utility = AppDomain.CurrentDomain.GetAssemblies()
                        .Select(a => a.GetType("DeepSwimmingUtility", false))
                        .FirstOrDefault(t => t != null);

                    swimmingDetector = utility?.GetMethod(
                        "IsDeepOrChestDeepWater",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                        null,
                        new[] { typeof(TerrainDef) },
                        null);
                }

                if (swimmingDetector != null && (bool)swimmingDetector.Invoke(null, new object[] { terrain }))
                    return true;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[WMRP Large Pawn Melee Compatibility] DeepSwimmingUtility lookup failed; using terrain defName fallback. " + ex.GetType().Name,
                    78124091);
            }

            string defName = terrain.defName ?? string.Empty;
            return defName.IndexOf("WaterDeep", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("WaterChestDeep", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("WaterOceanDeep", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static object ReadMember(object instance, string name)
        {
            if (instance == null)
                return null;

            Type type = instance.GetType();
            PropertyInfo property = AccessTools.Property(type, name);
            if (property != null)
            {
                try { return property.GetValue(instance, null); }
                catch { }
            }

            FieldInfo field = AccessTools.Field(type, name);
            if (field != null)
            {
                try { return field.GetValue(instance); }
                catch { }
            }

            return null;
        }
    }
}