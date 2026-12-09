using System.Reflection;

namespace GeopoliticalWarfare.Integration;

// Resolves required RimPacts entry points by declaring type and semantic method name.
// No assembly hash, metadata-token allowlist, or pre-recorded IL hash is consulted.
// Each transpiler validates the live IL pattern it is about to modify.
internal static class TargetResolver
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private static readonly string[] RequiredMethods =
    {
        "PickTarget",
        "TtWarTry",
        "ProcessOffensivePlans",
        "CanOrderPuppetAttack",
        "MpQueueOffensive",
        "MpPurgeQueue",
        "MlQueueCrusadeOffensive",
        "N6OffensiveNow",
        "YrFateTarget",
        "WorldWarTreeQuarterAutoRetake",
        "WorldWarQuestPickAssault",
        "MhOrderAttack",
        "HyLandRequest",
        "OsOrderAttack",
        "MlSkyRequest",
        "WorldWarRaidPickSender",
        "AtFrontAttack",
        "AtTargetStrike",
        "AxRaidOpen",
        "AdRetakeTry",
        "NxDevSpectatePair",
        "TtWarnChosen",
        "RkPmcRogueStrike",
        "RkSdPurgeStart",
        "VnPunitiveRun",
        "AnnounceOffensive",
        "OrderPuppetAttack",
        "ResolveConquestAfterDefendLoss",
        "MlSkyReqTarget",
        "LgcRiseAnnounce",
        "RlKnPurgeRaidStart",
        "EpPendAnnounce",
        "WfAnnounce",
        "Ft2StartTrack",
        "TryRevertConquered"
    };

    internal static IReadOnlyDictionary<string, MethodInfo> Resolve(Assembly rimPacts)
    {
        var component = rimPacts.GetType("RimPacts.WorldComponent_RimPacts", false)
            ?? throw new TypeLoadException("RimPacts.WorldComponent_RimPacts was not found / 未找到 RimPacts 主世界组件。");
        var declared = component.GetMethods(All);
        var resolved = new Dictionary<string, MethodInfo>(StringComparer.Ordinal);
        foreach (string name in RequiredMethods)
        {
            var matches = declared.Where(method => method.Name == name && method.GetMethodBody() != null).ToArray();
            if (matches.Length == 0)
                throw new MissingMethodException(component.FullName, name + " / 未找到必需的军事入口方法");
            if (matches.Length != 1)
                throw new AmbiguousMatchException("Ambiguous RimPacts entry point / RimPacts 方法重载不明确: " + name);
            resolved.Add(name, matches[0]);
        }
        return resolved;
    }
}
