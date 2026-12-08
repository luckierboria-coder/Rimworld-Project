using Verse;
using UnityEngine;

namespace GeopoliticalWarfare.Integration;

public sealed class GwpSettings : ModSettings
{
    public const int MinLimit = 1, MaxLimit = 300;
    public int NormalWarLimit = 60;
    public bool EnableIntegration;
    public bool DebugLogging;
    internal static bool DebugLoggingEnabled => Instance?.DebugLogging ?? false;
    private string buffer = "60";
    internal static GwpSettings? Instance { get; private set; }
    internal static decimal CurrentLimit => Instance?.NormalWarLimit ?? Policy.DefaultLimit;

    public override void ExposeData()
    {
        Scribe_Values.Look(ref NormalWarLimit, "normalWarLimit", 60);
        Scribe_Values.Look(ref EnableIntegration, "enableIntegration", false);
        Scribe_Values.Look(ref DebugLogging, "debugLogging", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            NormalWarLimit = Math.Clamp(NormalWarLimit, MinLimit, MaxLimit);
            buffer = NormalWarLimit.ToString();
        }
        base.ExposeData();
    }

    internal void Bind()
    {
        NormalWarLimit = Math.Clamp(NormalWarLimit, MinLimit, MaxLimit);
        buffer = NormalWarLimit.ToString();
        Instance = this;
    }

    internal void Draw(Rect rect)
    {
        var listing = new Listing_Standard();
        listing.Begin(rect);
        listing.Label("Normal war maximum movement cost (default 60)");
        listing.TextFieldNumeric(ref NormalWarLimit, ref buffer, MinLimit, MaxLimit);
        NormalWarLimit = Math.Clamp(NormalWarLimit, MinLimit, MaxLimit);
        listing.Label("World war maximum movement cost: " + NormalWarLimit * 2);
        listing.GapLine();
        listing.CheckboxLabeled("Enable experimental RimPacts distance restrictions", ref EnableIntegration);
        listing.CheckboxLabeled("Log rejected route details (debug)", ref DebugLogging);
        listing.Label("Disabled by default until tested in-game. Requires the exact audited RimWorld and RimPacts assemblies.");
        listing.Label("Native terrain, season, roads and passability; political route rules apply.");
        listing.End();
    }
}
