using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace WaterMovementRealismPatch
{
    [StaticConstructorOnStartup]
    internal static class Bootstrap
    {
        static Bootstrap()
        {
            var harmony = new Harmony("allen.watermovementrealismpatch");
            MeleeInDeepWaterPatch.Apply(harmony);
            Log.Message("[Water Movement Realism Patch] Initialized (0.1.2).");
        }
    }

    internal static class MeleeInDeepWaterPatch
    {
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static Func<TerrainDef, bool> swimmingDetector;
        private static Func<Pawn, IntVec3, CellRect> effectiveSquare;
        private static Func<Pawn, float> meleeRange;
        private static Func<bool> largePawnsEnabled;
        private static bool warned;
        private static readonly HashSet<MethodBase> patched = new HashSet<MethodBase>();

        internal static void Apply(Harmony harmony)
        {
            Type water = AccessTools.TypeByName("DeepSwimming.DeepSwimmingUtility")
                ?? AccessTools.TypeByName("DeepSwimmingUtility");
            ApplySDBridgeCompatibility(harmony, water);
            swimmingDetector = Bind<Func<TerrainDef, bool>>(water, "IsDeepOrChestDeepWater", typeof(TerrainDef));
            Type large = AccessTools.TypeByName("LargePawns.LargePawnUtility");
            effectiveSquare = Bind<Func<Pawn, IntVec3, CellRect>>(large, "OccupiedSquareEffective", typeof(Pawn), typeof(IntVec3));
            meleeRange = Bind<Func<Pawn, float>>(large, "MeleeReachRange", typeof(Pawn));
            largePawnsEnabled = Bind<Func<bool>>(large, "get_IsEnabled");
            if (large != null)
            {
                MethodInfo anchor = large.GetMethod("MeleeReachAnchor", Static, null,
                    new[] { typeof(Pawn), typeof(IntVec3), typeof(LocalTargetInfo), typeof(Map) }, null);
                if (effectiveSquare != null && anchor != null && anchor.ReturnType == typeof(IntVec3))
                {
                    Patch(harmony, anchor, null, nameof(AnchorPostfix));
                    Log.Message("[Water Movement Realism Patch] Large Pawns effective footprint integration enabled.");
                }
                else
                    Log.Warning("[Water Movement Realism Patch] Large Pawns API mismatch; using standard footprint fallback.");
            }

            PatchVerbType(harmony, typeof(Verb), true);
            // Concrete melee overrides (including optional CE variants) can bypass the base implementation.
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch (Exception) { continue; }
                foreach (Type type in types)
                    if (type != null && type != typeof(Verb) && typeof(Verb).IsAssignableFrom(type) && IsMeleeType(type))
                        PatchVerbType(harmony, type, true);
            }
        }

        // Same fake-water identifier and NMW entry points as the earlier SDBridgeNMWFix.
        // Do not double-patch a method already handled by the separately installed fix.
        private static void ApplySDBridgeCompatibility(Harmony harmony, Type water)
        {
            if (water == null) return;
            foreach (string name in new[] { "TerrainAt", "IsDeepTerrain", "MatchesDeepName" })
            {
                bool terrainLookup = name == "TerrainAt";
                MethodInfo method = water.GetMethod(name, Static, null,
                    new[] { terrainLookup ? typeof(Pawn) : typeof(TerrainDef) }, null);
                if (method == null || method.ReturnType != (terrainLookup ? typeof(TerrainDef) : typeof(bool)))
                    continue;
                if (Harmony.GetPatchInfo(method)?.Owners.Contains("allen.sdbridge.nmwfix") == true)
                    continue;
                Patch(harmony, method, null, terrainLookup ? nameof(BridgeTerrainPostfix) : nameof(BridgeDeepPostfix));
            }
        }

        private static bool IsSDBridgeFakeWater(TerrainDef terrain) =>
            terrain?.defName?.StartsWith("sd_bridges_fakeWater", StringComparison.Ordinal) == true;

        private static void BridgeTerrainPostfix(ref TerrainDef __result)
        {
            if (IsSDBridgeFakeWater(__result)) __result = null;
        }

        private static void BridgeDeepPostfix(TerrainDef __0, ref bool __result)
        {
            if (__result && IsSDBridgeFakeWater(__0)) __result = false;
        }

        private static T Bind<T>(Type type, string name, params Type[] arguments) where T : Delegate
        {
            try
            {
                MethodInfo method = type?.GetMethod(name, Static, null, arguments, null);
                return method == null ? null : (T)method.CreateDelegate(typeof(T));
            }
            catch (Exception) { return null; }
        }

        private static void PatchVerbType(Harmony harmony, Type type, bool includeExecution)
        {
            foreach (MethodInfo method in type.GetMethods(Instance))
            {
                if (method.IsAbstract || method.ReturnType != typeof(bool) || method.ContainsGenericParameters)
                    continue;
                var p = method.GetParameters();
                if ((method.Name == "CanHitTargetFrom" || method.Name == "TryFindShootLineFromTo")
                    && p.Length >= 2 && p[0].ParameterType == typeof(IntVec3)
                    && p[1].ParameterType == typeof(LocalTargetInfo))
                    Patch(harmony, method, null, nameof(QueryPostfix));
                else if (method.Name == "TryStartCastOn" && p.Length >= 1 && p[0].ParameterType == typeof(LocalTargetInfo))
                    Patch(harmony, method, nameof(StartPrefix), null);
                else if (includeExecution && method.Name == "TryCastShot" && p.Length == 0)
                    Patch(harmony, method, nameof(ExecutePrefix), null);
            }
        }

        private static void Patch(Harmony harmony, MethodInfo original, string prefix, string postfix)
        {
            if (!patched.Add(original)) return;
            try
            {
                HarmonyMethod pre = prefix == null ? null : new HarmonyMethod(typeof(MeleeInDeepWaterPatch).GetMethod(prefix, Static)) { priority = Priority.First };
                HarmonyMethod post = postfix == null ? null : new HarmonyMethod(typeof(MeleeInDeepWaterPatch).GetMethod(postfix, Static)) { priority = Priority.Last };
                harmony.Patch(original, prefix: pre, postfix: post);
            }
            catch (Exception ex)
            {
                Log.Warning("[Water Movement Realism Patch] Could not patch " + original.DeclaringType + "." + original.Name + ": " + ex.Message);
            }
        }

        private static void QueryPostfix(Verb __instance, IntVec3 __0, LocalTargetInfo __1, ref bool __result)
        {
            if (__result && IsMeleeVerb(__instance) && Blocked(__instance.Caster as Pawn, __0, __1))
                __result = false;
        }

        private static bool StartPrefix(Verb __instance, LocalTargetInfo __0, ref bool __result)
        {
            Pawn pawn = __instance?.Caster as Pawn;
            if (pawn == null || !IsMeleeVerb(__instance) || !Blocked(pawn, pawn.Position, __0))
                return true;
            __result = false;
            return false;
        }

        private static bool ExecutePrefix(Verb __instance, ref bool __result)
        {
            Pawn pawn = __instance?.Caster as Pawn;
            if (pawn == null || !IsMeleeVerb(__instance) || !Blocked(pawn, pawn.Position, __instance.CurrentTarget))
                return true;
            __result = false;
            return false;
        }

        // Large Pawns also calls its reach helper directly from melee job logic.
        private static void AnchorPostfix(Pawn __0, IntVec3 __1, LocalTargetInfo __2, Map __3, ref IntVec3 __result)
        {
            if (__result.IsValid && __0 != null && __0.Map == __3
                && TryLargeRect(__0, __1, out CellRect rect)
                && BlockedLarge(__0, rect, __2))
                __result = IntVec3.Invalid;
        }

        private static bool IsMeleeType(Type type)
        {
            for (; type != null; type = type.BaseType)
                if (type.Name == "Verb_MeleeAttack" || type.Name == "Verb_MeleeAttackDamage"
                    || type.Name.StartsWith("Verb_MeleeAttack", StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static bool IsMeleeVerb(Verb verb) =>
            verb != null && (IsMeleeType(verb.GetType()) || verb.verbProps?.IsMeleeAttack == true);

        private static bool TryLargeRect(Pawn pawn, IntVec3 root, out CellRect rect)
        {
            rect = default;
            if (pawn == null || !pawn.Spawned || pawn.Map == null || !root.InBounds(pawn.Map))
                return false;
            try
            {
                if (effectiveSquare != null && (largePawnsEnabled == null || largePawnsEnabled()))
                {
                    rect = effectiveSquare(pawn, root);
                    return rect.Width > 1 || rect.Height > 1;
                }
                // Also support modded vanilla rectangular pawns without Large Pawns.
                rect = GenAdj.OccupiedRect(root, pawn.Rotation, pawn.def.size);
                return rect.Width > 1 || rect.Height > 1;
            }
            catch (Exception ex)
            {
                if (!warned)
                {
                    warned = true;
                    Log.Warning("[Water Movement Realism Patch] Footprint lookup failed: " + ex.Message);
                }
                return false;
            }
        }

        private static bool Blocked(Pawn pawn, IntVec3 root, LocalTargetInfo target)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
                return false;
            if (TryLargeRect(pawn, root, out CellRect rect))
                return BlockedLarge(pawn, rect, target);
            // Preserve the original one-cell rule, including its current-position semantics.
            return IsSwimmingTerrain(pawn.Map.terrainGrid.TerrainAt(pawn.Position));
        }

        private static bool BlockedLarge(Pawn pawn, CellRect rect, LocalTargetInfo target)
        {
            Map map = pawn.Map;
            if (!target.IsValid || !target.Cell.InBounds(map))
                return false; // Original targeting validates invalid or despawned targets.
            CellRect targets = CellRect.SingleCell(target.Cell);
            if (target.HasThing && target.Thing.Spawned && target.Thing.Map == map)
            {
                if (target.Thing is Pawn other && TryLargeRect(other, other.Position, out CellRect otherRect))
                    targets = otherRect;
                else
                    targets = GenAdj.OccupiedRect(target.Thing);
            }

            float range = 1f;
            try { if (meleeRange != null) range = Math.Max(1f, meleeRange(pawn)); }
            catch (Exception) { }
            // Adjacent diagonal contact is vanilla touch range. Extended reach uses
            // the Large Pawns range, not a new range invented by this mod.
            float maxDistanceSquared = Math.Max(2f, range * range);
            int nearestDistance = int.MaxValue;
            bool nearestDry = false, anyEligible = false;
            foreach (IntVec3 cell in targets)
            {
                if (!cell.InBounds(map)) continue;
                // Project each target cell onto the facing part of the body.
                // A dry cell diagonally behind the wet facing cell never substitutes for it.
                var face = new IntVec3(Clamp(cell.x, rect.minX, rect.maxX), 0, Clamp(cell.z, rect.minZ, rect.maxZ));
                int dx = cell.x - face.x, dz = cell.z - face.z;
                int distance = dx * dx + dz * dz;
                bool dry = face.InBounds(map) && !IsLargeSwimmingTerrain(map.terrainGrid.TerrainAt(face));
                if (distance < nearestDistance) { nearestDistance = distance; nearestDry = dry; }
                else if (distance == nearestDistance) nearestDry |= dry;
                if (distance <= maxDistanceSquared)
                {
                    anyEligible = true;
                    if (dry)
                        return false;
                }
            }
            // Let the host determine actual range; if no cell is within the known range,
            // still apply the water-facing rule to the closest contact(s).
            return anyEligible || (nearestDistance != int.MaxValue && !nearestDry);
        }

        internal static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));

        private static bool IsLargeSwimmingTerrain(TerrainDef terrain) =>
            terrain != null && !IsSDBridgeFakeWater(terrain)
                && (string.Equals(terrain.defName, "WaterOceanDeep", StringComparison.OrdinalIgnoreCase)
                || IsSwimmingTerrain(terrain));

        private static bool IsSwimmingTerrain(TerrainDef terrain)
        {
            if (terrain == null || IsSDBridgeFakeWater(terrain)) return false;
            try { if (swimmingDetector != null) return swimmingDetector(terrain); }
            catch (Exception) { }
            string defName = terrain.defName ?? string.Empty;
            return defName.IndexOf("WaterDeep", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("WaterChestDeep", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
