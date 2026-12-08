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
            PatchInstaller.Uninstall();
            return;
        }

        try
        {
            var candidates = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetType("RimPacts.WorldComponent_RimPacts", false) != null)
                .ToArray();
            if (candidates.Length != 1)
            {
                Log.Warning("[RimPacts GWP] Integration remains disabled: expected exactly one loaded RimPacts assembly, found " + candidates.Length + ".");
                return;
            }

            PatchInstaller.Install(candidates[0]);
            Log.Message("[RimPacts GWP] Distance eligibility hooks installed for the fingerprint-verified RimPacts/RimWorld build. Patched methods: " + PatchInstaller.InstalledMethodCount + ".");
        }
        catch (Exception ex)
        {
            PatchInstaller.Uninstall();
            Log.Error("[RimPacts GWP] Integration failed closed; no GWP hooks remain installed. " + ex);
        }
    }
}
