using System;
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
            Log.Message("[Water Movement Realism Patch] Initialized.");
        }
    }

    internal static class MeleeInDeepWaterPatch
    {
        private static readonly MethodInfo PrefixMethod = typeof(MeleeInDeepWaterPatch).GetMethod(
            nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic);

        private static MethodInfo swimmingDetector;

        internal static void Apply(Harmony harmony)
        {
            PatchNamedMethods(harmony, typeof(Verb), "CanHitTargetFrom");
            PatchNamedMethods(harmony, typeof(Verb), "TryStartCastOn");

            Type meleeVerbType = AccessTools.TypeByName("Verse.Verb_MeleeAttack");
            if (meleeVerbType != null)
                PatchNamedMethods(harmony, meleeVerbType, "TryCastShot");
        }

        private static void PatchNamedMethods(Harmony harmony, Type declaringType, string methodName)
        {
            var methods = declaringType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.Name == methodName && !m.IsAbstract)
                .ToArray();

            foreach (var method in methods)
                harmony.Patch(method, prefix: new HarmonyMethod(PrefixMethod));
        }

        private static bool Prefix(Verb __instance, ref bool __result)
        {
            if (!IsMeleeVerb(__instance) || !CasterIsSwimming(__instance))
                return true;

            __result = false;
            return false;
        }

        private static bool IsMeleeVerb(Verb verb)
        {
            for (Type type = verb?.GetType(); type != null; type = type.BaseType)
            {
                if (type.Name == "Verb_MeleeAttack" || type.Name == "Verb_MeleeAttackDamage")
                    return true;
            }
            return false;
        }

        private static bool CasterIsSwimming(Verb verb)
        {
            Pawn pawn = verb?.Caster as Pawn;
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
                return false;

            TerrainDef terrain = pawn.Map.terrainGrid.TerrainAt(pawn.Position);
            if (terrain == null)
                return false;

            try
            {
                if (swimmingDetector == null)
                {
                    Type utility = AppDomain.CurrentDomain.GetAssemblies()
                        .Select(a => a.GetType("DeepSwimmingUtility", false))
                        .FirstOrDefault(t => t != null);
                    swimmingDetector = utility?.GetMethod("IsDeepOrChestDeepWater",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                        null, new[] { typeof(TerrainDef) }, null);
                }

                if (swimmingDetector != null)
                    return (bool)swimmingDetector.Invoke(null, new object[] { terrain });
            }
            catch (Exception)
            {
                // Reflection mismatch must not break combat; use the def-name fallback.
            }

            string defName = terrain.defName ?? string.Empty;
            return defName.IndexOf("WaterDeep", StringComparison.OrdinalIgnoreCase) >= 0
                || defName.IndexOf("WaterChestDeep", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
