using Verse;
using UnityEngine;

namespace GeopoliticalWarfare.Integration;

public sealed class GwpSettings : ModSettings
{
    public const int MinLimit = 1, MaxLimit = 300;
    public int NormalWarLimit = 60;
    public bool EnableIntegration;
    public bool DebugLogging;
    public int AuditLevel=2;
    public int AllyHalf=2,FriendlyHalf=3,OceanHalf=3,WorldWarHalf=4,ThirdPartyHalf=2;
    public bool EnemyDepthBlock=true,TargetAllyBlock=true;
    internal static bool DebugLoggingEnabled => Instance?.DebugLogging ?? false;
    internal static int CurrentAuditLevel => Instance?.AuditLevel ?? 2;
    private string buffer = "60";
    internal static GwpSettings? Instance { get; private set; }
    internal static RuleOptions CurrentRules => Instance?.Rules ?? RuleOptions.Default;
    internal static decimal CurrentLimit => Instance?.NormalWarLimit ?? Policy.DefaultLimit;
    internal RuleOptions Rules => new RuleOptions { AllyHalf=AllyHalf,FriendlyHalf=FriendlyHalf,
        OceanHalf=OceanHalf,WorldWarHalf=WorldWarHalf,ThirdPartyHalf=ThirdPartyHalf,
        EnemyDepthBlock=EnemyDepthBlock,TargetAllyBlock=TargetAllyBlock };
    private void Normalize()
    {
        AuditLevel=Math.Clamp(AuditLevel,0,3);
        AllyHalf=Math.Clamp(AllyHalf,1,8);FriendlyHalf=Math.Clamp(FriendlyHalf,1,8);
        OceanHalf=Math.Clamp(OceanHalf,1,8);WorldWarHalf=Math.Clamp(WorldWarHalf,1,8);
        ThirdPartyHalf=Math.Clamp(ThirdPartyHalf,1,8);
        int old=NormalWarLimit;
        NormalWarLimit=Math.Clamp(NormalWarLimit,1,Rules.MaxNormalLimit);
        if(old!=NormalWarLimit)buffer=NormalWarLimit.ToString();
    }
    public override void ExposeData()
    {
        Scribe_Values.Look(ref NormalWarLimit,"normalWarLimit",60);
        Scribe_Values.Look(ref EnableIntegration,"enableIntegration",false);
        Scribe_Values.Look(ref DebugLogging,"debugLogging",false);
        Scribe_Values.Look(ref AuditLevel,"auditLevel",2);
        Scribe_Values.Look(ref AllyHalf,"allyHalf",2);
        Scribe_Values.Look(ref FriendlyHalf,"friendlyHalf",3);
        Scribe_Values.Look(ref OceanHalf,"oceanHalf",3);
        Scribe_Values.Look(ref WorldWarHalf,"worldWarHalf",4);
        Scribe_Values.Look(ref ThirdPartyHalf,"thirdPartyHalf",2);
        Scribe_Values.Look(ref EnemyDepthBlock,"enemyDepthBlock",true);
        Scribe_Values.Look(ref TargetAllyBlock,"targetAllyBlock",true);
        if(Scribe.mode==LoadSaveMode.PostLoadInit){Normalize();buffer=NormalWarLimit.ToString();}
        base.ExposeData();
    }
    internal void Bind(){Normalize();buffer=NormalWarLimit.ToString();Instance=this;}
    private void RestoreRules()
    {
        NormalWarLimit=60;AllyHalf=2;FriendlyHalf=3;OceanHalf=3;WorldWarHalf=4;ThirdPartyHalf=2;
        EnemyDepthBlock=true;TargetAllyBlock=true;buffer="60";
        // Do not change activation or diagnostic logging as a side effect of resetting rules.
    }
    private static void Factor(Listing_Standard listing,string label,ref int half)
    {
        listing.Label(label+"  ×"+(half/2m).ToString("0.0"));
        half=Math.Clamp((int)Math.Round(listing.Slider(half,1f,8f)),1,8);
    }
    private Vector2 scroll;
    internal void Draw(Rect rect)
    {
        var view=new Rect(0,0,rect.width-20,960);
        Widgets.BeginScrollView(rect,ref scroll,view);
        var listing=new Listing_Standard();
        listing.Begin(view);
        listing.CheckboxLabeled("Enable experimental RimPacts distance restrictions / 启用 RimPacts 实验性距离限制",ref EnableIntegration);
        listing.CheckboxLabeled("Log rejected route details (debug) / 记录被拒绝的路线详情（调试）",ref DebugLogging);
        listing.Label("Integration status / 集成状态: "+(PatchInstaller.IsInstalled?"active / 已启用":"inactive / 未启用")+" (activation applied when settings are saved / 保存设置后生效).");
        listing.Label("Audit log level / 审计日志级别: "+AuditLog.LevelName(AuditLevel));
        AuditLevel=Math.Clamp(Mathf.RoundToInt(listing.Slider(AuditLevel,0f,3f)),0,3);
        listing.Label("0 Off / 关闭 | 1 Basic events / 基础事件 | 2 Military decision audit / 军事决策审计 | 3 Detailed search trace / 详细搜索追踪");
        listing.Label("GWP audit folder / GWP 审计日志目录: "+AuditLog.DirectoryPath);
        listing.GapLine();
        Factor(listing,"World war budget multiplier / 世界大战预算倍率",ref WorldWarHalf);
        Normalize();
        listing.Label("Normal war maximum movement cost / 常规战争最大移动成本 (default / 默认 60; max / 上限 "+Rules.MaxNormalLimit+")");
        listing.TextFieldNumeric(ref NormalWarLimit,ref buffer,1,Rules.MaxNormalLimit);
        Normalize();
        listing.Label("World war maximum movement cost / 世界大战最大移动成本: "+Policy.Limit(NormalWarLimit,true,Rules));
        Factor(listing,"Allies / same world-war bloc / 盟友及同一世界大战阵营",ref AllyHalf);
        Factor(listing,"Friendly treaty / active NPC trade league / 友好条约及有效 NPC 贸易联盟",ref FriendlyHalf);
        Factor(listing,"Natively passable ocean / 原版允许通行的海洋地块",ref OceanHalf);
        Factor(listing,"Unallied third party (fraction of current war budget per tile) / 非盟友第三方（每格按当前战争预算比例计费）",ref ThirdPartyHalf);
        listing.CheckboxLabeled("Block intermediate enemy settlements on all minimum-cost routes / 禁止所有最短成本路线穿越中间敌方据点",ref EnemyDepthBlock);
        listing.CheckboxLabeled("Block transit through the defender's allies / 禁止穿越防守方盟友领土",ref TargetAllyBlock);
        listing.Label("Own, declared-war and unowned land retain native movement cost. Native impassability always applies. / 己方、正式交战方及无主地块沿用原版移动成本；原版不可通行规则始终有效。");
        if(listing.ButtonText("Restore original design defaults / 恢复原始设计默认值"))RestoreRules();
        if(listing.ButtonText("Military route diagnostic (loaded world only) / 军事路线诊断（仅限已加载世界）"))
            RouteDiagnosticWindow.Open(null);
        listing.Label("Experimental build; use a disposable save. Values are half-step multipliers; total war budget cannot exceed 600. / 实验版本，请使用存档副本测试。倍率按 0.5 递增；战争预算总上限为 600。");
        listing.End();
        Widgets.EndScrollView();
    }
}
