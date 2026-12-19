using System;
using System.Collections.Generic;
using MedievalStealth;

internal static class CrowFoodPolicyTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }

        // Category flags.
        CrowFoodCategories defaults = CrowFoodPolicy.FromFlags(true, true, false);
        Check(CrowFoodPolicy.HasCategory(defaults, CrowFoodCategories.Plants), "Plants default on");
        Check(CrowFoodPolicy.HasCategory(defaults, CrowFoodCategories.Meat), "Meat default on");
        Check(!CrowFoodPolicy.HasCategory(defaults, CrowFoodCategories.Meals), "Meals default off");
        Check(CrowFoodPolicy.FromFlags(false, false, false) == CrowFoodCategories.None, "No flags");
        Check(CrowFoodPolicy.FromFlags(true, true, true) == CrowFoodCategories.All, "All flags");
        CrowFoodCategories toggled = CrowFoodPolicy.WithCategory(defaults, CrowFoodCategories.Meals, true);
        Check(CrowFoodPolicy.HasCategory(toggled, CrowFoodCategories.Meals), "Enable meals");
        toggled = CrowFoodPolicy.WithCategory(toggled, CrowFoodCategories.Plants, false);
        Check(!CrowFoodPolicy.HasCategory(toggled, CrowFoodCategories.Plants), "Disable plants");
        Check(!CrowFoodPolicy.HasCategory(toggled, CrowFoodCategories.None), "None flag never matches");

        // State precedence and cycling.
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "MealSimple", "Berries" };
        var forbidden = new HashSet<string>(StringComparer.Ordinal) { "Meat_Human", "Berries" };
        Check(CrowFoodPolicy.StateOf("MealSimple", allowed, forbidden) == CrowFoodOverride.Allowed, "Explicit allow");
        Check(CrowFoodPolicy.StateOf("Meat_Human", allowed, forbidden) == CrowFoodOverride.Forbidden, "Explicit forbid");
        Check(CrowFoodPolicy.StateOf("Berries", allowed, forbidden) == CrowFoodOverride.Forbidden, "Forbidden wins over allowed");
        Check(CrowFoodPolicy.StateOf("RawPotatoes", allowed, forbidden) == CrowFoodOverride.Default, "Default state");
        Check(CrowFoodPolicy.StateOf("", allowed, forbidden) == CrowFoodOverride.Default, "Empty def is default");
        Check(CrowFoodPolicy.StateOf(null, null, null) == CrowFoodOverride.Default, "Null sets are default");
        Check(CrowFoodPolicy.Next(CrowFoodOverride.Default) == CrowFoodOverride.Allowed, "Cycle default -> allowed");
        Check(CrowFoodPolicy.Next(CrowFoodOverride.Allowed) == CrowFoodOverride.Forbidden, "Cycle allowed -> forbidden");
        Check(CrowFoodPolicy.Next(CrowFoodOverride.Forbidden) == CrowFoodOverride.Default, "Cycle forbidden -> default");

        // Effective allow decision.
        CrowFoodCategories plantOnly = CrowFoodCategories.Plants;
        Check(CrowFoodPolicy.Allows(plantOnly, CrowFoodOverride.Default, CrowFoodCategories.Plants), "Category allows plants");
        Check(!CrowFoodPolicy.Allows(plantOnly, CrowFoodOverride.Default, CrowFoodCategories.Meat), "Category rejects meat");
        Check(!CrowFoodPolicy.Allows(plantOnly, CrowFoodOverride.Default, CrowFoodCategories.None), "Other food needs explicit allow");
        Check(CrowFoodPolicy.Allows(plantOnly, CrowFoodOverride.Allowed, CrowFoodCategories.Meat), "Allow overrides category");
        Check(CrowFoodPolicy.Allows(plantOnly, CrowFoodOverride.Allowed, CrowFoodCategories.None), "Allow accepts other food");
        Check(!CrowFoodPolicy.Allows(CrowFoodCategories.All, CrowFoodOverride.Forbidden, CrowFoodCategories.Plants), "Forbid overrides category");
        Check(CrowFoodPolicy.Allows(CrowFoodCategories.All, allowed, forbidden, "MealSimple", CrowFoodCategories.Meals), "Set-based allow");
        Check(!CrowFoodPolicy.Allows(CrowFoodCategories.All, allowed, forbidden, "Meat_Human", CrowFoodCategories.Meat), "Set-based forbid");
        Check(!CrowFoodPolicy.Allows(plantOnly, allowed, forbidden, "Berries", CrowFoodCategories.Plants), "Set-based forbidden wins");

        // Search.
        Check(CrowFoodPolicy.MatchesSearch("Raw potatoes", "RawPotatoes", ""), "Empty query matches");
        Check(CrowFoodPolicy.MatchesSearch("Raw potatoes", "RawPotatoes", "  "), "Whitespace query matches");
        Check(CrowFoodPolicy.MatchesSearch("Raw potatoes", "RawPotatoes", "POTATO"), "Label search is case-insensitive");
        Check(CrowFoodPolicy.MatchesSearch("Raw potatoes", "RawPotatoes", "rawpot"), "DefName search is case-insensitive");
        Check(!CrowFoodPolicy.MatchesSearch("Raw potatoes", "RawPotatoes", "berry"), "Unrelated query rejected");
        Check(!CrowFoodPolicy.MatchesSearch(null, null, "x"), "Null fields rejected");
        Check(CrowFoodPolicy.MatchesSearch(null, null, ""), "Null fields with empty query match");

        // List normalization: trim, dedupe, drop empty, forbidden wins, sorted output.
        var listAllowed = new List<string> { " MealSimple ", "Berries", "Berries", "", null, "Meat_Human", "RawPotatoes" };
        var listForbidden = new List<string> { "Meat_Human", " Meat_Human ", "Kibble", null, "" };
        CrowFoodPolicy.NormalizeLists(listAllowed, listForbidden);
        Check(listAllowed.Count == 3, "Allowed deduplicated and overlap removed");
        Check(listAllowed[0] == "Berries" && listAllowed[1] == "MealSimple" && listAllowed[2] == "RawPotatoes", "Allowed sorted");
        Check(listForbidden.Count == 2, "Forbidden deduplicated");
        Check(listForbidden[0] == "Kibble" && listForbidden[1] == "Meat_Human", "Forbidden sorted");
        CrowFoodPolicy.NormalizeLists(null, listForbidden);
        Check(listForbidden.Count == 2, "Null list is ignored");

        Console.WriteLine("MFSF watchcrow food policy: categories, allow/forbid precedence, search and list normalization passed.");
    }
}
