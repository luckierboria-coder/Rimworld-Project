using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimWorld17.CompileProbe;

// Compile-only probe; never installed into the user's game.
public static class Probe
{
    public static System.Type[] ReferencedTypes() =>
        new[] { typeof(Pawn), typeof(ThingDefOf), typeof(Vector3), typeof(Harmony) };

    public static void CompileHarmonyApi() =>
        new Harmony("compile.probe").PatchAll(typeof(Probe).Assembly);
}
