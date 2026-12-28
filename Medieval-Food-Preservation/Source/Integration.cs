using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProcessorFramework;
using RimWorld;
using Verse;
using Verse.AI;

namespace MOFP;

public class SaltCuringExtension : DefModExtension
{
    public float saltPerIngredient;
    public int HalfUnits => (int)Math.Round(saltPerIngredient * 2f);
}

public class CompProperties_SaltCuring : CompProperties
{
    public ThingDef saltDef;
    public int maxSaltStock = 500;
    public CompProperties_SaltCuring() { compClass = typeof(CompSaltCuring); }
}

public class CompProperties_InitializeHam : CompProperties
{
    public CompProperties_InitializeHam() { compClass = typeof(CompInitializeHam); }
}

public class CompInitializeHam : ThingComp
{
    private bool initialized;
    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref initialized, "MOFP_hamInitialized");
    }
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (initialized) return;
        var processor = parent.TryGetComp<CompProcessor>();
        var process = DefDatabase<ProcessDef>.GetNamedSilentFail("MOFP_AgedHamProcess");
        if (processor != null && process != null) { processor.ToggleProcess(process, true); initialized = true; }
    }
}

public class CompSaltCuring : ThingComp
{
    public int available;
    public Dictionary<string, int> reserved = new();
    private List<string> keys;
    private List<int> values;
    private bool initialized;
    public CompProperties_SaltCuring Props => (CompProperties_SaltCuring)props;
    public CompProcessor Processor => parent.TryGetComp<CompProcessor>();
    public int TotalReserved => reserved.Values.Sum();
    public int WholeItemsThatFit => Math.Max(0, (Props.maxSaltStock * 2 - available - TotalReserved) / 2);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref available, "MOFP_saltAvailable");
        Scribe_Values.Look(ref initialized, "MOFP_initialized");
        Scribe_Collections.Look(ref reserved, "MOFP_saltReserved", LookMode.Value, LookMode.Value, ref keys, ref values);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) reserved ??= new();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (!initialized && Processor != null && parent.def.defName != "MOFP_PicklingVat")
        {
            foreach (var process in Processor.Props.processes)
                if (process.HasModExtension<SaltCuringExtension>()) Processor.ToggleProcess(process, true);
            initialized = true;
        }
    }

    public bool Lock(ActiveProcess process)
    {
        var ext = process.processDef.GetModExtension<SaltCuringExtension>();
        if (ext == null) return true;
        string key = process.processDef.defName;
        int held = reserved.TryGetValue(key, out var n) ? n : 0;
        int required = checked(process.ingredientCount * ext.HalfUnits);
        bool covered = SaltMath.Reserve(ref available, ref held, required);
        reserved[key] = held;
        return covered;
    }

    public void Reconcile()
    {
        if (Processor == null) return;
        foreach (string key in reserved.Keys.ToList())
            if (!Processor.activeProcesses.Any(p => p.processDef.defName == key))
            { available += reserved[key]; reserved.Remove(key); }
        foreach (var process in Processor.activeProcesses)
            if (process.processDef.HasModExtension<SaltCuringExtension>()) Lock(process);
    }

    public bool NeedsSalt => Processor != null && WholeItemsThatFit > 0 &&
        Processor.activeProcesses.Any(p => p.processDef.HasModExtension<SaltCuringExtension>() &&
            Processor.enabledProcesses.ContainsKey(p.processDef) &&
            (!reserved.TryGetValue(p.processDef.defName, out int n) || n < p.ingredientCount * p.processDef.GetModExtension<SaltCuringExtension>().HalfUnits));

    public override string CompInspectStringExtra()
    {
        int needed = Processor?.activeProcesses.Where(p => p.processDef.HasModExtension<SaltCuringExtension>())
            .Sum(p => Math.Max(0, p.ingredientCount * p.processDef.GetModExtension<SaltCuringExtension>().HalfUnits - (reserved.TryGetValue(p.processDef.defName, out int n) ? n : 0))) ?? 0;
        return "MOFP_SaltStatus".Translate((available / 2f).ToString("0.#"), (TotalReserved / 2f).ToString("0.#"), (needed / 2f).ToString("0.#"));
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        int amount = (available + TotalReserved) / 2;
        available = 0;
        reserved.Clear();
        while (amount > 0 && previousMap != null && Props.saltDef != null)
        {
            Thing salt = ThingMaker.MakeThing(Props.saltDef);
            salt.stackCount = Math.Min(amount, salt.def.stackLimit);
            amount -= salt.stackCount;
            GenPlace.TryPlaceThing(salt, parent.Position, previousMap, ThingPlaceMode.Near);
        }
    }
}

[StaticConstructorOnStartup]
public static class Bootstrap
{
    static Bootstrap() => new Harmony("mofp.foodpreservation").PatchAll(typeof(Bootstrap).Assembly);
}

public class WorkGiver_SupplySalt : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial);
    private static Thing FindSalt(Pawn pawn, Thing building, bool forced)
    {
        var comp = building.TryGetComp<CompSaltCuring>();
        if (comp == null || !comp.NeedsSalt || comp.Props.saltDef == null || building.IsForbidden(pawn) || !pawn.CanReserve(building, 1, -1, null, forced)) return null;
        var salt = building.Map.listerThings.ThingsOfDef(comp.Props.saltDef);
        return GenClosest.ClosestThing_Global_Reachable(pawn.Position, pawn.Map, salt, PathEndMode.ClosestTouch,
            TraverseParms.For(pawn, Danger.Some, TraverseMode.ByPawn), 9999f,
            x => !x.IsForbidden(pawn) && pawn.CanReserve(x, 1, -1, null, forced));
    }
    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => FindSalt(pawn, t, forced) != null;
    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        var salt = FindSalt(pawn, t, forced);
        if (salt == null) return null;
        Job job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("MOFP_SupplySalt"), t, salt);
        job.count = Math.Min(salt.stackCount, t.TryGetComp<CompSaltCuring>().WholeItemsThatFit);
        return job;
    }
}

public class JobDriver_SupplySalt : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed) && pawn.Reserve(job.targetB, job, 1, job.count, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return Toils_Haul.StartCarryThing(TargetIndex.B);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch);
        yield return Toils_General.Wait(120, TargetIndex.A).FailOnCannotTouch(TargetIndex.A, PathEndMode.ClosestTouch);
        var deposit = ToilMaker.MakeToil("DepositSalt");
        deposit.initAction = () =>
        {
            var comp = job.targetA.Thing.TryGetComp<CompSaltCuring>();
            Thing carried = pawn.carryTracker.CarriedThing;
            if (comp == null || carried == null || carried.def != comp.Props.saltDef) return;
            int count = Math.Min(carried.stackCount, comp.WholeItemsThatFit);
            if (count <= 0) return;
            Thing taken = carried.SplitOff(count);
            comp.available += 2 * count;
            taken.Destroy();
            comp.Reconcile();
        };
        deposit.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return deposit;
    }
}

[HarmonyPatch(typeof(CompProcessor), nameof(CompProcessor.DoTicks))]
public static class ProcessorTicksPatch
{
    static void Prefix(CompProcessor __instance) => __instance.parent.TryGetComp<CompSaltCuring>()?.Reconcile();
}

[HarmonyPatch(typeof(ActiveProcess), nameof(ActiveProcess.DoTicks))]
public static class ActiveTicksPatch
{
    static readonly AccessTools.FieldRef<ActiveProcess, CompProcessor> Processor = AccessTools.FieldRefAccess<ActiveProcess, CompProcessor>("processor");
    static bool Prefix(ActiveProcess __instance)
    {
        if (!__instance.processDef.HasModExtension<SaltCuringExtension>()) return true;
        var salt = Processor(__instance).parent.TryGetComp<CompSaltCuring>();
        return salt != null && salt.Lock(__instance);
    }
}

[HarmonyPatch(typeof(ActiveProcess), "get_Complete")]
public static class CompletionPatch
{
    static readonly AccessTools.FieldRef<ActiveProcess, CompProcessor> Processor = AccessTools.FieldRefAccess<ActiveProcess, CompProcessor>("processor");
    static void Postfix(ActiveProcess __instance, ref bool __result)
    {
        if (!__result || !__instance.processDef.HasModExtension<SaltCuringExtension>()) return;
        var salt = Processor(__instance).parent.TryGetComp<CompSaltCuring>();
        if (salt == null || !salt.Lock(__instance)) __result = false;
    }
}

[HarmonyPatch(typeof(CompProcessor), nameof(CompProcessor.TakeOutProduct))]
public static class TakeOutPatch
{
    static readonly System.Reflection.MethodInfo RemoveIngredients = AccessTools.Method(typeof(CompProcessor), "RemoveProcessIngredients");
    static bool Prefix(CompProcessor __instance, ActiveProcess activeProcess, ref int __state)
    {
        if (activeProcess.processDef.defName == "MOFP_AgedHamProcess")
        {
            __state = activeProcess.ingredientCount;
            if (__state < 5)
            {
                RemoveIngredients.Invoke(__instance, new object[] { activeProcess });
                if (__instance.Empty) __instance.GraphicChange(true);
                if (!__instance.activeProcesses.Any(p => p.processDef.usesQuality)) __instance.emptyNow = false;
                return false;
            }
            activeProcess.ingredientCount = ProductionMath.HamYield(__state) * 5;
        }
        if (!activeProcess.processDef.HasModExtension<SaltCuringExtension>()) return true;
        var salt = __instance.parent.TryGetComp<CompSaltCuring>();
        return salt != null && salt.Lock(activeProcess) && activeProcess.Complete;
    }
    static void Postfix(CompProcessor __instance, ActiveProcess activeProcess, int __state)
    {
        if (__state > 0) activeProcess.ingredientCount = __state;
        if (activeProcess.processDef.HasModExtension<SaltCuringExtension>() && !__instance.activeProcesses.Contains(activeProcess))
            __instance.parent.TryGetComp<CompSaltCuring>()?.reserved.Remove(activeProcess.processDef.defName);
    }
}
