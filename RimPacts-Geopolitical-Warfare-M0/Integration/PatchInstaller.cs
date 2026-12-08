using System.Reflection;
using HarmonyLib;
using RimWorld;

namespace GeopoliticalWarfare.Integration;

// Explicit opt-in installer. Exact binary and IL fingerprints are checked before any patch.
internal static class PatchInstaller
{
    internal const string HarmonyId = "luckierboria.rimpacts.geopoliticalwarfare";
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    private static bool installed;
    private static readonly HashSet<MethodInfo> patchedTargets = new();
    internal static int InstalledMethodCount => patchedTargets.Count;

    private static MethodInfo Hook(Type owner,string name) =>
        owner.GetMethod(name,All) ?? throw new MissingMethodException(owner.FullName,name);

    private static HarmonyMethod H(Type owner,string name) => new(Hook(owner,name));

    private static void Patch(Harmony harmony,MethodInfo original,MethodInfo? prefix=null,
        MethodInfo? postfix=null,MethodInfo? transpiler=null,MethodInfo? finalizer=null)
    {
        harmony.Patch(original,
            prefix:prefix==null?null:new HarmonyMethod(prefix),
            postfix:postfix==null?null:new HarmonyMethod(postfix),
            transpiler:transpiler==null?null:new HarmonyMethod(transpiler),
            finalizer:finalizer==null?null:new HarmonyMethod(finalizer));
        patchedTargets.Add(original);
    }

    private static void PatchScoped(Harmony harmony,MethodInfo original,MethodInfo transpiler)
    {
        Patch(harmony,original,
            prefix:Hook(typeof(AuditHooks),nameof(AuditHooks.BeginScope)),
            transpiler:transpiler,
            finalizer:Hook(typeof(AuditHooks),nameof(AuditHooks.EndScope)));
    }

    internal static bool IsInstalled => installed;

    internal static void Uninstall()
    {
        if (!installed) return;
        new Harmony(HarmonyId).UnpatchAll(HarmonyId);
        installed = false;
        patchedTargets.Clear();
        AuditHooks.Unbind();
    }

    internal static void Install(Assembly rimPacts)
    {
        if(installed)return;
        // Verify both exact binaries and every target method before changing any live method.
        var targets=TargetFingerprint.Verify(rimPacts,typeof(Faction).Assembly);
        var bridge=new RimPactsBridge(rimPacts);
        AuditHooks.Bind(bridge);
        var harmony=new Harmony(HarmonyId);
        try
        {
            // Main RimPacts selection and plan-processing paths.
            PatchScoped(harmony,targets["PickTarget"],Hook(typeof(AuditHooks),nameof(AuditHooks.TargetTranspiler)));
            PatchScoped(harmony,targets["TtWarTry"],Hook(typeof(AuditHooks),nameof(AuditHooks.TargetTranspiler)));
            // Plan processing can resolve multiple attacks and mutate ownership in one call.
            // Do not share a selection snapshot across that potentially mutating loop.
            Patch(harmony,targets["ProcessOffensivePlans"],transpiler:Hook(typeof(AuditHooks),nameof(AuditHooks.TargetTranspiler)));

            // Special target candidate pools.
            PatchScoped(harmony,targets["MpQueueOffensive"],Hook(typeof(SpecialCandidateHooks),nameof(SpecialCandidateHooks.OrderedTargetTranspiler)));
            PatchScoped(harmony,targets["MpPurgeQueue"],Hook(typeof(SpecialCandidateHooks),nameof(SpecialCandidateHooks.OrderedTargetTranspiler)));
            PatchScoped(harmony,targets["MlQueueCrusadeOffensive"],Hook(typeof(SpecialCandidateHooks),nameof(SpecialCandidateHooks.OrderedTargetTranspiler)));
            PatchScoped(harmony,targets["N6OffensiveNow"],Hook(typeof(SpecialCandidateHooks),nameof(SpecialCandidateHooks.OrderedTargetTranspiler)));
            PatchScoped(harmony,targets["YrFateTarget"],Hook(typeof(SpecialCandidateHooks),nameof(SpecialCandidateHooks.FatedTargetTranspiler)));
            PatchScoped(harmony,targets["WorldWarTreeQuarterAutoRetake"],Hook(typeof(SpecialCandidateHooks),nameof(SpecialCandidateHooks.AutoRetakeTranspiler)));
            Patch(harmony,targets["WorldWarQuestPickAssault"],transpiler:Hook(typeof(SpecialCandidateHooks),nameof(SpecialCandidateHooks.QuestTranspiler)));

            // Player-directed orders and world-war map raids.
            Patch(harmony,targets["MhOrderAttack"],transpiler:Hook(typeof(DirectOrderHooks),nameof(DirectOrderHooks.BeforeCharge)));
            Patch(harmony,targets["HyLandRequest"],transpiler:Hook(typeof(DirectOrderHooks),nameof(DirectOrderHooks.BeforeCharge)));
            PatchScoped(harmony,targets["MlSkyRequest"],Hook(typeof(DirectOrderHooks),nameof(DirectOrderHooks.SkyBeforeCharge)));
            Patch(harmony,targets["MlSkyReqTarget"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.MlSkyReqTargetTranspiler)));
            PatchScoped(harmony,targets["OsOrderAttack"],Hook(typeof(DirectOrderHooks),nameof(DirectOrderHooks.OsCandidates)));
            PatchScoped(harmony,targets["WorldWarRaidPickSender"],Hook(typeof(DirectOrderHooks),nameof(DirectOrderHooks.RaidCandidates)));

            // Remaining direct PendingConquest creation paths.
            Patch(harmony,targets["AtFrontAttack"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.AtFrontAttackTranspiler)));
            Patch(harmony,targets["AtTargetStrike"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.AtTargetStrikeTranspiler)));
            Patch(harmony,targets["AxRaidOpen"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.AxRaidOpenTranspiler)));
            Patch(harmony,targets["AdRetakeTry"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.AdRetakeTryTranspiler)));
            Patch(harmony,targets["NxDevSpectatePair"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.NxDevSpectatePairTranspiler)));
            Patch(harmony,targets["TtWarnChosen"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.TtWarnChosenTranspiler)));
            Patch(harmony,targets["RkPmcRogueStrike"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.RkPmcRogueStrikeTranspiler)));
            Patch(harmony,targets["RkSdPurgeStart"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.RkSdPurgeStartTranspiler)));
            PatchScoped(harmony,targets["VnPunitiveRun"],Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.VnPunitiveRunTranspiler)));
            Patch(harmony,targets["AnnounceOffensive"],prefix:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.AnnouncePrefix)));
            Patch(harmony,targets["OrderPuppetAttack"],prefix:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.PuppetOrderPrefix)));
            Patch(harmony,targets["ResolveConquestAfterDefendLoss"],prefix:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.ResolveConquestPrefix)));
            Patch(harmony,targets["CanOrderPuppetAttack"],postfix:Hook(typeof(AuditHooks),nameof(AuditHooks.PuppetPostfix)));

            // Remaining AnnounceOffensive callers with upstream state/record side effects.
            Patch(harmony,targets["LgcRiseAnnounce"],prefix:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.LgcRisePrefix)));
            Patch(harmony,targets["EpPendAnnounce"],prefix:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.EpPendPrefix)));
            Patch(harmony,targets["WfAnnounce"],prefix:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.WfAnnouncePrefix)));
            Patch(harmony,targets["RlKnPurgeRaidStart"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.RlKnPurgeRaidStartTranspiler)));
            Patch(harmony,targets["Ft2StartTrack"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.Ft2StartTrackTranspiler)));
            Patch(harmony,targets["TryRevertConquered"],transpiler:Hook(typeof(DirectSpecialHooks),nameof(DirectSpecialHooks.TryRevertConqueredTranspiler)));

            var expected=targets.Where(kv=>kv.Key!="VnPunitiveRun>b__7").Select(kv=>kv.Value).ToHashSet();
            if(!expected.SetEquals(patchedTargets))
                throw new InvalidOperationException("Not all fingerprinted strategic attack targets received GWP hooks.");
            installed=true;
        }
        catch
        {
            harmony.UnpatchAll(HarmonyId);
            patchedTargets.Clear();
            AuditHooks.Unbind();
            throw;
        }
    }
}
