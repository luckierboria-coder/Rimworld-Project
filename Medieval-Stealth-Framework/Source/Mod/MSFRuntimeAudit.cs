using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth
{
    // Explicit, read-only user diagnostic. No signature enforcement, unpatching,
    // assembly fingerprints or runtime dependency on the audit.
    internal static class MSFRuntimeAudit
    {
        internal static void WriteReport()
        {
            try
            {
                var output = new StringBuilder("[MFSF] runtime integration audit\n");
                var assembly = typeof(MedievalStealthMod).Assembly;
                output.AppendLine("Runtime=" + Environment.Version);
                output.AppendLine("Mod=" + assembly.FullName);
                output.AppendLine("Game=" + typeof(Pawn).Assembly.FullName);
                output.AppendLine("Harmony=" + typeof(Harmony).Assembly.FullName);
                output.AppendLine("Enabled=" + MedievalStealthMod.Config.Enabled);
                var installed = new HashSet<Type>();
                int methods = 0;
                foreach (MethodBase original in Harmony.GetAllPatchedMethods())
                {
                    var info = Harmony.GetPatchInfo(original);
                    if (info == null || !info.Owners.Contains(MedievalStealthMod.HarmonyId)) continue;
                    methods++;
                    output.AppendLine("target=" + original.DeclaringType?.FullName + "::" + original);
                    foreach (var patch in info.Prefixes.Concat(info.Postfixes)
                        .Concat(info.Transpilers).Concat(info.Finalizers))
                    {
                        if (patch.owner != MedievalStealthMod.HarmonyId) continue;
                        var method = patch.PatchMethod;
                        if (method?.DeclaringType != null) installed.Add(method.DeclaringType);
                        output.AppendLine("  patch=" + method?.DeclaringType?.FullName + "::" + method?.Name);
                    }
                }
                output.AppendLine("Patched target methods=" + methods);
                foreach (Type type in assembly.GetTypes().Where(t =>
                    t.GetCustomAttributes(typeof(HarmonyPatch), false).Length != 0).OrderBy(t => t.FullName))
                    output.AppendLine((installed.Contains(type) ? "bound " : "not observed (optional/unsupported/failed) ") + type.FullName);
                Check<JobDef>(output, "MFSF_Patrol", "MFSF_LostContactSearch", "MFSF_ManLookout", "MFSF_RefillWatchcrow",
                    "MFSF_UseTelescope");
                Check<ThingDef>(output, "MFSF_LookoutPost", "MFSF_WatchcrowTower", "MFSF_Telescope", "MFSF_Mote_Telescope");
                Check<WorkTypeDef>(output, "MFSF_PatrolWorkType", "MFSF_LookoutWorkType");
                Check<WorkGiverDef>(output, "WorkGiver_MFSFPatrol", "WorkGiver_MFSFManLookout", "WorkGiver_MFSFRefillWatchcrow");
                output.AppendLine("Binding/Def presence is not proof of correct runtime behavior.");
                Log.Message(output.ToString());
            }
            catch (Exception ex)
            {
                Log.Warning("[MFSF] Runtime audit could not finish: " + ex);
            }
        }

        private static void Check<T>(StringBuilder output, params string[] names) where T : Def, new()
        {
            foreach (string name in names)
                output.AppendLine(typeof(T).Name + " " + name + ": " +
                    (DefDatabase<T>.GetNamedSilentFail(name) != null ? "present" : "missing"));
        }
    }
}
