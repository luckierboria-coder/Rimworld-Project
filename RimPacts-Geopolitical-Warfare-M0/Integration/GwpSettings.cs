using Verse;
using UnityEngine;

namespace GeopoliticalWarfare.Integration;

// Development-only settings component; not yet wired into a Mod constructor.
public sealed class GwpSettings : ModSettings
{
    // World-war double and scaled native integer cost must remain exact in the float callback.
    // This is a proposed technical UI bound, not a change to the default 60/120.
    public const int MinLimit = 1, MaxLimit = 300;
    public int NormalWarLimit = 60;
    private string buffer = "60";
    internal static GwpSettings? Instance {get; private set;}
    internal static decimal CurrentLimit => Instance?.NormalWarLimit ?? Policy.DefaultLimit;
    public override void ExposeData()
    {
        Scribe_Values.Look(ref NormalWarLimit,"normalWarLimit",60);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)
        {
            NormalWarLimit=Math.Clamp(NormalWarLimit,MinLimit,MaxLimit);
            buffer=NormalWarLimit.ToString();
        }
        base.ExposeData();
    }
    internal void Bind()
    {
        NormalWarLimit=Math.Clamp(NormalWarLimit,MinLimit,MaxLimit);
        buffer=NormalWarLimit.ToString();
        Instance=this;
    }
    internal void Draw(Rect rect)
    {
        var listing=new Listing_Standard();
        listing.Begin(rect);
        listing.Label("Normal war maximum movement cost (default 60)");
        listing.TextFieldNumeric(ref NormalWarLimit,ref buffer,MinLimit,MaxLimit);
        NormalWarLimit=Math.Clamp(NormalWarLimit,MinLimit,MaxLimit);
        listing.Label("World war maximum movement cost: "+NormalWarLimit*2);
        listing.Label("Native terrain, season, roads and passability; political route rules apply.");
        listing.End();
    }
}
