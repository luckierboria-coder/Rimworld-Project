using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    internal static class RaidNoticeScope
    {
        [ThreadStatic] internal static IncidentParms Current;
    }

    [HarmonyPatch]
    internal static class Patch_RaidNoticeScope
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(IncidentWorker), "TryExecute", new[] { typeof(IncidentParms) });
        private static bool Prepare() => TargetMethod() != null;
        private static void Prefix(IncidentWorker __instance, IncidentParms __0, out IncidentParms __state)
        {
            __state = RaidNoticeScope.Current;
            var config = MedievalStealthMod.Config;
            RaidNoticeScope.Current = config.Enabled && config.ExperimentalDelayedRaidNotice &&
                __instance is IncidentWorker_RaidEnemy && __0?.target is Map ? __0 : null;
        }
        private static Exception Finalizer(Exception __exception, IncidentParms __state)
        {
            RaidNoticeScope.Current = __state;
            return __exception;
        }
    }

    [HarmonyPatch]
    internal static class Patch_RaidNoticeLetter
    {
        private static readonly MemberInfo LookMember = FindMember(typeof(Letter), "LookTargets", "lookTargets");
        private static readonly MemberInfo TargetMember = FindMember(typeof(LookTargets), "Targets", "targets");
        private static readonly MemberInfo LabelMember = FindMember(typeof(Letter), "Label", "label");

        private static MemberInfo FindMember(Type type, string property, string field) =>
            (MemberInfo)AccessTools.Property(type, property) ?? AccessTools.Field(type, field);

        private static object Read(MemberInfo member, object instance) =>
            member is PropertyInfo property ? property.GetValue(instance) :
            member is FieldInfo field ? field.GetValue(instance) : null;

        private static MethodBase TargetMethod()
        {
            MethodInfo match = null;
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(LetterStack)))
            {
                if (method.Name != "ReceiveLetter" || method.ReturnType != typeof(void)) continue;
                var parameters = method.GetParameters();
                if (parameters.Length == 0 || parameters[0].ParameterType != typeof(Letter)) continue;
                if (match != null) return null;
                match = method;
            }
            return match;
        }

        private static bool Prepare()
        {
            if (TargetMethod() != null && LookMember != null && TargetMember != null) return true;
            Log.Warning("[MFSF] Raid letter API could not be resolved; original raid notifications remain enabled.");
            return false;
        }

        [HarmonyPriority(Priority.Last)]
        private static bool Prefix(Letter __0)
        {
            var parms = RaidNoticeScope.Current;
            if (parms?.target is not Map map || __0 == null || __0.def != LetterDefOf.ThreatBig ||
                Faction.OfPlayer == null) return true;
            var component = MSFSightMapComponent.Get(map);
            if (component == null || !component.Ready) return true;
            try
            {
                // Unknown/quest/custom letters and non-Pawn look targets fail open.
                var look = Read(LookMember, __0);
                if (look == null || Read(TargetMember, look) is not IEnumerable targets) return true;
                var ids = new List<int>();
                var seen = new HashSet<int>();
                Faction faction = null;
                foreach (var target in targets)
                {
                    if (target == null) return true;
                    var member = FindMember(target.GetType(), "Thing", "thing");
                    if (Read(member, target) is not Pawn pawn || !pawn.Spawned || pawn.Map != map ||
                        pawn.Faction == null || !pawn.Faction.HostileTo(Faction.OfPlayer) ||
                        (faction != null && pawn.Faction != faction) ||
                        (parms.faction != null && pawn.Faction != parms.faction)) return true;
                    faction = pawn.Faction;
                    if (seen.Add(pawn.thingIDNumber)) ids.Add(pawn.thingIDNumber);
                    if (ids.Count > 2048) return true;
                }
                if (ids.Count == 0) return true;
                string label = Read(LabelMember, __0)?.ToString();
                string text = Read(FindMember(__0.GetType(), "Text", "text"), __0)?.ToString();
                return !component.TryQueueRaidNotice(ids, label, text);
            }
            catch (Exception ex)
            {
                Log.Warning("[MFSF] Could not classify raid letter; keeping original notification: " + ex.GetType().Name);
                return true;
            }
        }
    }
}
