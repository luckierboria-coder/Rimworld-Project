using System.Reflection;
using RimWorld;
using Verse;

namespace GeopoliticalWarfare.Integration;

// Mod bootstrap. The integration is opt-in until the exact binary hooks pass an in-game smoke test.
public sealed class GwpMod : Mod
{
    private readonly GwpSettings settings;

    public GwpMod(ModContentPack content) : base(content)
    {
        settings = GetSettings<GwpSettings>();
        settings.Bind();
        LongEventHandler.ExecuteWhenFinished(() => { DiagnosticGizmo.Install(); ApplyIntegrationSetting(); });
    }

    public override string SettingsCategory() => "RimPacts Geopolitical Warfare";

    public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
    {
        settings.Draw(inRect);
    }

    public override void WriteSettings()
    {
        base.WriteSettings();
        settings.Bind();
        ApplyIntegrationSetting();
    }

    private void ApplyIntegrationSetting()
    {
        if (!settings.EnableIntegration)
        {
            bool wasInstalled=PatchInstaller.IsInstalled;
            PatchInstaller.Uninstall();
            if(wasInstalled)AuditLog.Event(1,"integration-uninstalled","user disabled experimental integration");
            return;
        }

        try
        {
            var candidates = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetType("RimPacts.WorldComponent_RimPacts", false) != null)
                .ToArray();
            if (candidates.Length != 1)
            {
                AuditLog.Event(1,"integration-discovery-failed","expected exactly one RimPacts assembly; found "+candidates.Length);
                Log.Warning("[RimPacts GWP] Integration remains disabled: expected exactly one loaded RimPacts assembly, found " + candidates.Length + ".");
                return;
            }

            PatchInstaller.Install(candidates[0]);
            AuditLog.Event(1,"integration-installed","fingerprint-verified hooks="+PatchInstaller.InstalledMethodCount);
            Log.Message("[RimPacts GWP] Distance eligibility hooks installed for the fingerprint-verified RimPacts/RimWorld build. Patched methods: " + PatchInstaller.InstalledMethodCount + ".");
        }
        catch (Exception ex)
        {
            PatchInstaller.Uninstall();
            AuditLog.Event(1,"integration-failed-closed",ex.ToString());
            Log.Error("[RimPacts GWP] Integration failed closed; no GWP hooks remain installed. " + ex);
        }
    }
}
