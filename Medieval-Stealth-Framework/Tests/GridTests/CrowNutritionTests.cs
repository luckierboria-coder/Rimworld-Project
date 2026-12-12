using MedievalStealth;

internal static class CrowNutritionTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        Check(CrowNutritionPolicy.Consume(2, 2, .5f, 60000) == 1.5f, "Daily actual nutrition");
        Check(CrowNutritionPolicy.Consume(.2f, 2, .5f, 60000) == 0, "Empty clamps");
        Check(CrowNutritionPolicy.NeedsSupply(1, 2, 1), "Threshold");
        Check(!CrowNutritionPolicy.NeedsSupply(2, 2, 2), "Full no supply");
        Check(CrowNutritionPolicy.ItemsNeeded(1, 2, .25f, 10) == 4, "Nutrition-based amount");
        Check(CrowNutritionPolicy.ItemsNeeded(1, 2, .25f, 2) == 2, "Available stack bound");
        Check(CrowNutritionPolicy.ItemsNeeded(1.9f, 2, 1f, 10) == 1, "Indivisible final item");
        Check(CrowNutritionPolicy.ItemsNeeded(2, 2, 1f, 10) == 0, "No waste when full");
        Check(CrowNutritionPolicy.ItemsNeeded(0, 2, float.NaN, 10) == 0, "Invalid nutrition");
        Check(CrowNutritionPolicy.Add(1.9f, 2, 1, 1) == 2, "Overflow clamped");
        Check(CrowNutritionPolicy.Normalize(float.NaN, 2) == 0, "Invalid save");
        Console.WriteLine("MFSF watchcrow nutrition: actual item nutrition, supply threshold, consumption, bounds and capacity passed.");
    }
}
