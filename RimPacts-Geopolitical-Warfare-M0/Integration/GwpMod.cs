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

    public override string SettingsCategory() => "RimPacts Geopolitical Warfare / RimPacts 地缘战争";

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
                AuditLog.Event(1,"integration-discovery-failed","expected exactly one RimPacts assembly / 预期恰好加载一个 RimPacts 程序集；found / 实际数量="+candidates.Length);
                Log.Warning("[RimPacts GWP] Integration remains disabled / 集成未启用：expected exactly one loaded RimPacts assembly / 预期恰好加载一个 RimPacts 程序集，found / 实际数量 " + candidates.Length + ".");
                return;
            }

            PatchInstaller.Install(candidates[0]);
            AuditLog.Event(1,"integration-installed","structurally resolved hooks / 已按结构解析并安装钩子="+PatchInstaller.InstalledMethodCount);
            Log.Message("[RimPacts GWP] Distance eligibility hooks installed / 距离准入补丁已安装。Patched methods / 已补丁方法数: " + PatchInstaller.InstalledMethodCount + ".");
        }
        catch (Exception ex)
        {
            PatchInstaller.Uninstall();
            AuditLog.Event(1,"integration-failed-closed",ex.ToString());
            Log.Error("[RimPacts GWP] Integration could not be installed; all GWP-owned hooks were rolled back / 集成安装失败；已回滚全部由 GWP 安装的钩子。 " + ex);
        }
    }
}
