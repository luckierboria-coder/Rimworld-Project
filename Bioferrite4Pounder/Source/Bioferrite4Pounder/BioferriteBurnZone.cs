using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Bioferrite4Pounder
{
    [StaticConstructorOnStartup]
    internal static class ShellStartup
    {
        static ShellStartup()
        {
            LongEventHandler.ExecuteWhenFinished(ShellRegistration.Restore);
        }
    }

    // Save compatibility only. No new controller or damage ticks.
    public sealed class BurnCooldowns : MapComponent
    {
        public BurnCooldowns(Map map) : base(map) { }
    }

    public class BioferriteBurnZone : Thing
    {
        protected override void TickInterval(int delta)
        {
            if (Spawned) Destroy(DestroyMode.Vanish);
        }
    }
}
