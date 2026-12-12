using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    public enum NoiseKind { Melee, Bow, Crossbow, Firearm, UnknownRanged, Footstep, SneakFootstep, Explosion, Door }

    public static class NoisePolicy
    {
        public static NoiseKind ClassifyRanged(string defName, string bowOverrides, string crossbowOverrides, string firearmOverrides)
        {
            if (string.IsNullOrEmpty(defName)) return NoiseKind.UnknownRanged;
            if (ContainsExact(crossbowOverrides, defName)) return NoiseKind.Crossbow;
            if (ContainsExact(bowOverrides, defName)) return NoiseKind.Bow;
            if (ContainsExact(firearmOverrides, defName)) return NoiseKind.Firearm;
            if (defName.Contains("crossbow", StringComparison.OrdinalIgnoreCase) ||
                defName.Contains("cross_bow", StringComparison.OrdinalIgnoreCase)) return NoiseKind.Crossbow;
            if (defName.Contains("bow", StringComparison.OrdinalIgnoreCase)) return NoiseKind.Bow;
            foreach (string token in FirearmTokens)
                if (defName.Contains(token, StringComparison.OrdinalIgnoreCase)) return NoiseKind.Firearm;
            return NoiseKind.UnknownRanged;
        }

        private static readonly string[] FirearmTokens = { "gun", "rifle", "pistol", "revolver", "musket", "carbine", "shotgun", "blunderbuss" };

        private static bool ContainsExact(string list, string name)
        {
            if (string.IsNullOrWhiteSpace(list)) return false;
            foreach (string token in list.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                if (string.Equals(token.Trim(), name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal static int Expiry(int now, int duration) =>
            (int)Math.Min(int.MaxValue, (long)now + Math.Clamp(duration, 1, 60000));

        internal static bool IsLive(int now, int expiry) => now < expiry;

        public static int ApproximateCoordinate(int cell, int span, int mapSize)
        {
            span = Math.Clamp(span, 1, 64);
            return Math.Clamp(cell / span * span + span / 2, 0, Math.Max(0, mapSize - 1));
        }

        public static bool InHearingRange(int dx, int dz, int radius, float hearing)
        {
            if (radius <= 0 || !float.IsFinite(hearing) || hearing <= 0f) return false;
            double range = radius * Math.Clamp(hearing, 0f, 1f);
            return (long)dx * dx + (long)dz * dz <= range * range;
        }

        internal static bool AllowsMeleeContact(int dx, int dz, int radius, bool hostile,
            bool sameMap, bool observerCapable, bool actualDamage, bool unobstructed)
        {
            if (!hostile || !sameMap || !observerCapable || !actualDamage || !unobstructed) return false;
            radius = Math.Clamp(radius, 1, 8);
            return (long)dx * dx + (long)dz * dz <= (long)radius * radius;
        }

        public static float Exposure(float visibility, bool active, float multiplier)
        {
            if (!active) return visibility;
            float factor = float.IsFinite(multiplier) ? Math.Clamp(multiplier, 1f, 20f) : 2f;
            return visibility * factor;
        }
    }

    // No source entity or target ID is retained in delivered hints.
    internal readonly struct NoiseHint
    {
        internal readonly int X, Z, ExpiryTick;
        internal NoiseHint(int x, int z, int expiry) { X = x; Z = z; ExpiryTick = expiry; }
    }

    internal sealed class NoiseHintBook
    {
        private readonly Dictionary<int, NoiseHint> hints = new Dictionary<int, NoiseHint>();
        internal void Set(int listenerId, NoiseHint hint) => hints[listenerId] = hint;
        internal bool TryGet(int listenerId, int now, out NoiseHint hint)
        {
            if (hints.TryGetValue(listenerId, out hint) && NoisePolicy.IsLive(now, hint.ExpiryTick)) return true;
            hint = default;
            return false;
        }
        internal void Prune(int listenerId, int now)
        {
            if (hints.TryGetValue(listenerId, out var hint) && !NoisePolicy.IsLive(now, hint.ExpiryTick))
                hints.Remove(listenerId);
        }
        internal void Remove(int listenerId) => hints.Remove(listenerId);
        internal void Clear() => hints.Clear();
    }
}
