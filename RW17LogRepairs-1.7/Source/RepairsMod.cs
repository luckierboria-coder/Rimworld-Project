using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Verse;

namespace RW17LogRepairs;

/// <summary>
/// RimWorld 1.7 log-repair compatibility mod.
/// Existing hooks (Vehicle Framework, Romance on the Rim, RimDoctor, Privacy Please) are preserved
/// and new targeted guards are added for errors observed in the 1.7.4985 Waylith runtime logs.
/// </summary>
public sealed class RepairsMod : Mod
{
    private static readonly object IndexLock = new object();
    private static readonly Dictionary<Assembly, Type[]> SafeTypesCache = new Dictionary<Assembly, Type[]>();

    public RepairsMod(ModContentPack content)
        : base(content)
    {
        Harmony harmony = new Harmony("allen.rw17.logrepairs");

        Install("Vehicle Framework", delegate
        {
            MethodInfo target = Find("Vehicles.GraphicOverlayRenderer", "Init");
            harmony.Patch(target, Hook("SkipDestroyedVehicle"), null, null, null);
        });

        Install("Romance on the Rim", delegate
        {
            MethodInfo target = Find("RomanceOnTheRim.RomanticInteractionUtility", "Toil_WaitForPartner");
            harmony.Patch(target, Hook("GuardPartnerDestination"), null, null, null);
        });

        Install("RimDoctor", delegate
        {
            MethodInfo build = Find("RimDoctor.ModAssemblyIndex", "Build");
            MethodInfo identify = Find("RimDoctor.ModAssemblyIndex", "IdentifyFromText");
            HarmonyMethod enter = Hook("EnterIndex");
            HarmonyMethod exit = Hook("ExitIndex");
            harmony.Patch(build, enter, null, null, exit);
            try
            {
                harmony.Patch(identify, Hook("TryEnterIndex"), null, null, exit);
            }
            catch
            {
                harmony.Unpatch(build, HarmonyPatchType.All, harmony.Id);
                throw;
            }
        });

        Install("Privacy Please", delegate
        {
            MethodInfo target = Find("Privacy_Please.SexActReactionDef", "TryGainMemory");
            harmony.Patch(target, Hook("HasMemoryTracker"), null, null, null);
        });

        // 160-251x "Exception ticking MinifiedThing... at VFEMedieval.Building_Apiary.CellsAroundA":
        // a minified apiary still ticks its inner building while Map is null.
        InstallOptional(harmony, "VFE Medieval 2 apiary", "VFEMedieval.Building_Apiary", delegate(Type type)
        {
            MethodInfo target = Require(type, "TickRare");
            harmony.Patch(target, Hook("SkipMaplessApiaryTick"), null, null, null);
        });

        // 23x "[Children Wear Anything/GraphicRedirect] Prefix error: NullReferenceException":
        // the mod's Graphic_Multi.Init prefix dereferences GraphicRequest.path without a null check.
        InstallOptional(harmony, "Children Wear Anything graphic redirect",
            "ChildClothingUnrestricted.TextureRouting.Graphic_Multi_Init_ChildRedirect_Patch", delegate(Type type)
            {
                MethodInfo target = Require(type, "Prefix");
                harmony.Patch(target, Hook("SkipNullGraphicPath"), null, null, null);
            });

        // 21x "[SpeakUp] Error processing extra rules: NullReferenceException":
        // ExtraRulesForPawn assumes the initiator has mood/thoughts/traits/skills etc.
        InstallOptional(harmony, "SpeakUp extra rules", "SpeakUp.ExtraGrammarUtility", delegate(Type type)
        {
            MethodInfo target = Require(type, "ExtraRulesForPawn");
            harmony.Patch(target, Hook("SkipIncompletePawnForExtraRules"), null, null, null);
        });

        // ReflectionTypeLoadException in HarmonyMod.RuntimeIL / RimWorldLoadingOptimizer.Stage
        // aborts MeleeAnim's "Apply final patches" and spams CE compat scanning.
        // RLO's Assembly.GetTypes cache rethrows for dynamic/broken assemblies; answer those safely.
        InstallOptional(harmony, "RLO assembly type cache", "RimWorldLoadingOptimizer.TypesCache", delegate(Type type)
        {
            MethodInfo target = AccessTools.Method(typeof(Assembly), "GetTypes", Type.EmptyTypes, null);
            if (target == null)
            {
                throw new MissingMethodException("System.Reflection.Assembly", "GetTypes");
            }
            harmony.Patch(target, Hook("SafeGetTypesPrefix"), null, null, null);
        });
    }

    private static MethodInfo Find(string type, string method)
    {
        return AccessTools.DeclaredMethod(AccessTools.TypeByName(type), method, null, null)
               ?? throw new MissingMethodException(type, method);
    }

    private static MethodInfo Require(Type type, string method)
    {
        return AccessTools.DeclaredMethod(type, method, null, null)
               ?? throw new MissingMethodException(type.FullName, method);
    }

    private static HarmonyMethod Hook(string name)
    {
        return new HarmonyMethod(AccessTools.DeclaredMethod(typeof(RepairsMod), name, null, null));
    }

    private static void Install(string name, Action patch)
    {
        try
        {
            patch();
            Log.Message("[RW17 Log Repairs] " + name + " installed.");
        }
        catch (Exception ex)
        {
            Log.Warning($"[RW17 Log Repairs] {name} could not be installed: {ex}");
        }
    }

    private static void InstallOptional(Harmony harmony, string name, string typeName, Action<Type> patch)
    {
        try
        {
            Type type = AccessTools.TypeByName(typeName);
            if (type == null)
            {
                return;
            }
            patch(type);
            Log.Message("[RW17 Log Repairs] " + name + " installed.");
        }
        catch (Exception ex)
        {
            Log.Warning($"[RW17 Log Repairs] {name} could not be installed: {ex}");
        }
    }

    // ---- existing fixes -------------------------------------------------

    private static bool SkipDestroyedVehicle(Pawn ___vehicle)
    {
        if (___vehicle != null)
        {
            return !___vehicle.Destroyed;
        }
        return false;
    }

    private static void GuardPartnerDestination(Pawn __1, ref Func<IntVec3> __2, JobDef __4)
    {
        if (__4?.defName != "RotR_Job_SwimTogether" || __2 == null)
        {
            return;
        }
        Func<IntVec3> destination = __2;
        __2 = delegate
        {
            Pawn pawn = __1;
            return pawn?.CurJobDef != __4 ? IntVec3.Invalid : destination();
        };
    }

    private static void EnterIndex(out bool __state)
    {
        __state = false;
        Monitor.Enter(IndexLock, ref __state);
    }

    private static bool TryEnterIndex(out bool __state)
    {
        __state = Monitor.TryEnter(IndexLock);
        return __state;
    }

    private static void ExitIndex(bool __state)
    {
        if (__state)
        {
            Monitor.Exit(IndexLock);
        }
    }

    private static bool HasMemoryTracker(Pawn __0)
    {
        return __0?.needs?.mood?.thoughts?.memories != null;
    }

    // ---- new fixes ------------------------------------------------------

    private static bool SkipMaplessApiaryTick(Building __instance)
    {
        return __instance != null && __instance.Spawned && __instance.Map != null;
    }

    private static bool SkipNullGraphicPath(ref GraphicRequest req)
    {
        return !string.IsNullOrEmpty(req.path);
    }

    private static bool SkipIncompletePawnForExtraRules(Pawn pawn)
    {
        if (pawn == null)
        {
            return false;
        }
        if (pawn.needs?.mood?.thoughts?.memories == null)
        {
            return false;
        }
        if (pawn.story?.traits?.allTraits == null)
        {
            return false;
        }
        if (pawn.skills?.skills == null)
        {
            return false;
        }
        if (pawn.pather == null || pawn.inventory?.innerContainer == null)
        {
            return false;
        }
        if (pawn.apparel?.WornApparel == null || pawn.health == null || pawn.relations == null)
        {
            return false;
        }
        return true;
    }

    [HarmonyPriority(900)]
    private static bool SafeGetTypesPrefix(Assembly __instance, ref Type[] __result)
    {
        if (__instance == null)
        {
            return true;
        }
        string name;
        bool dynamic;
        try
        {
            name = __instance.GetName().Name;
            dynamic = __instance.IsDynamic;
        }
        catch
        {
            return true;
        }
        if (!dynamic
            && name != "RimWorldLoadingOptimizer.Stage"
            && !name.StartsWith("HarmonyMod.", StringComparison.Ordinal))
        {
            return true;
        }
        lock (SafeTypesCache)
        {
            if (SafeTypesCache.TryGetValue(__instance, out Type[] cached))
            {
                __result = (Type[])cached.Clone();
                return false;
            }
        }
        List<Type> types = new List<Type>();
        try
        {
            foreach (Module module in __instance.GetModules())
            {
                try
                {
                    types.AddRange(module.GetTypes());
                }
                catch (ReflectionTypeLoadException ex)
                {
                    if (ex.Types != null)
                    {
                        foreach (Type type in ex.Types)
                        {
                            if (type != null)
                            {
                                types.Add(type);
                            }
                        }
                    }
                }
                catch
                {
                    // ignore module-level load failures
                }
            }
        }
        catch
        {
            // ignore assembly-level failures
        }
        Type[] safe = types.ToArray();
        lock (SafeTypesCache)
        {
            SafeTypesCache[__instance] = safe;
        }
        __result = (Type[])safe.Clone();
        return false;
    }
}
