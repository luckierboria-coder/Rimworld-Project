using System;

namespace MOFP;

public static class ProductionMath
{
    public static int HamYield(int ingredientCount)
    {
        if (ingredientCount < 0) throw new ArgumentOutOfRangeException(nameof(ingredientCount));
        return ingredientCount / 5;
    }
}

public static class SaltMath
{
    public static bool Reserve(ref int available, ref int reserved, int required)
    {
        if (available < 0 || reserved < 0 || required < 0) throw new ArgumentOutOfRangeException();
        if (reserved > required) { available += reserved - required; reserved = required; }
        int take = Math.Min(available, required - reserved);
        available -= take;
        reserved += take;
        return reserved == required;
    }
}

// Each unit represents half of one item of salt.
public sealed class SaltLedger
{
    public int Available { get; private set; }
    public int Reserved { get; private set; }
    public int Capacity { get; }

    public SaltLedger(int capacity, int available = 0, int reserved = 0)
    {
        if (capacity < 0 || available < 0 || reserved < 0 || (long)available + reserved > capacity)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
        Available = available;
        Reserved = reserved;
    }

    public int WholeItemsThatFit => (Capacity - Available - Reserved) / 2;

    public void Deposit(int wholeItems)
    {
        if (wholeItems < 0 || wholeItems > WholeItemsThatFit)
            throw new ArgumentOutOfRangeException(nameof(wholeItems));
        Available += 2 * wholeItems;
    }

    public bool Reserve(int ingredientCount, int halfUnitsPerIngredient)
    {
        if (ingredientCount < 0 || halfUnitsPerIngredient < 0)
            throw new ArgumentOutOfRangeException(nameof(ingredientCount));
        int required = checked(ingredientCount * halfUnitsPerIngredient);
        int available = Available;
        int reserved = Reserved;
        bool covered = SaltMath.Reserve(ref available, ref reserved, required);
        Available = available;
        Reserved = reserved;
        return covered;
    }

    public void Cancel()
    {
        Available += Reserved;
        Reserved = 0;
    }

    public void Consume() => Reserved = 0;

    public int RemoveForDestruction()
    {
        int wholeItems = (Available + Reserved) / 2;
        Available = 0;
        Reserved = 0;
        return wholeItems;
    }
}
