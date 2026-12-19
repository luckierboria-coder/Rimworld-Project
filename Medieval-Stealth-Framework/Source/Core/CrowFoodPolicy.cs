using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    [Flags]
    internal enum CrowFoodCategories
    {
        None = 0,
        Plants = 1,
        Meat = 2,
        Meals = 4,
        All = Plants | Meat | Meals
    }

    internal enum CrowFoodOverride
    {
        Default = 0,
        Allowed = 1,
        Forbidden = 2
    }

    /// <summary>
    /// Pure per-tower watchcrow food filter rules. Categories provide the
    /// default decision; explicit per-def overrides win over categories and
    /// a forbidden entry always wins over an allowed entry.
    /// </summary>
    internal static class CrowFoodPolicy
    {
        internal static CrowFoodCategories FromFlags(bool allowPlants, bool allowMeat, bool allowMeals)
        {
            CrowFoodCategories categories = CrowFoodCategories.None;
            if (allowPlants) categories |= CrowFoodCategories.Plants;
            if (allowMeat) categories |= CrowFoodCategories.Meat;
            if (allowMeals) categories |= CrowFoodCategories.Meals;
            return categories;
        }

        internal static bool HasCategory(CrowFoodCategories categories, CrowFoodCategories flag) =>
            flag != CrowFoodCategories.None && (categories & flag) != 0;

        internal static CrowFoodCategories WithCategory(CrowFoodCategories categories, CrowFoodCategories flag,
            bool enabled) => enabled ? (categories | flag) : (categories & ~flag);

        internal static CrowFoodOverride StateOf(string defName, HashSet<string> allowed, HashSet<string> forbidden)
        {
            if (string.IsNullOrEmpty(defName)) return CrowFoodOverride.Default;
            if (forbidden != null && forbidden.Contains(defName)) return CrowFoodOverride.Forbidden;
            if (allowed != null && allowed.Contains(defName)) return CrowFoodOverride.Allowed;
            return CrowFoodOverride.Default;
        }

        internal static CrowFoodOverride Next(CrowFoodOverride state) =>
            state == CrowFoodOverride.Default ? CrowFoodOverride.Allowed :
            state == CrowFoodOverride.Allowed ? CrowFoodOverride.Forbidden : CrowFoodOverride.Default;

        internal static bool Allows(CrowFoodCategories categories, CrowFoodOverride state,
            CrowFoodCategories foodCategories)
        {
            if (state == CrowFoodOverride.Forbidden) return false;
            if (state == CrowFoodOverride.Allowed) return true;
            return foodCategories != CrowFoodCategories.None && (categories & foodCategories) != 0;
        }

        internal static bool Allows(CrowFoodCategories categories, HashSet<string> allowed,
            HashSet<string> forbidden, string defName, CrowFoodCategories foodCategories) =>
            Allows(categories, StateOf(defName, allowed, forbidden), foodCategories);

        internal static bool MatchesSearch(string label, string defName, string query)
        {
            if (string.IsNullOrEmpty(query)) return true;
            string trimmed = query.Trim();
            if (trimmed.Length == 0) return true;
            if (!string.IsNullOrEmpty(label) &&
                label.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return !string.IsNullOrEmpty(defName) &&
                defName.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Trims, removes empty/duplicate entries, removes forbidden defs from
        // the allowed list and sorts both lists for stable save output.
        internal static void NormalizeLists(List<string> allowed, List<string> forbidden)
        {
            if (allowed == null || forbidden == null) return;
            var forbiddenSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < forbidden.Count; i++)
            {
                string name = forbidden[i]?.Trim();
                if (!string.IsNullOrEmpty(name)) forbiddenSet.Add(name);
            }
            var allowedSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < allowed.Count; i++)
            {
                string name = allowed[i]?.Trim();
                if (!string.IsNullOrEmpty(name) && !forbiddenSet.Contains(name)) allowedSet.Add(name);
            }
            Rewrite(allowed, allowedSet);
            Rewrite(forbidden, forbiddenSet);
        }

        private static void Rewrite(List<string> list, HashSet<string> set)
        {
            list.Clear();
            list.AddRange(set);
            list.Sort(StringComparer.Ordinal);
        }
    }
}
