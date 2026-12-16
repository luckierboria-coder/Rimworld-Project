using MSC.Core;

int passed = 0;
void Check(bool value, string name)
{
    if (!value) throw new Exception("FAIL: " + name);
    passed++;
    Console.WriteLine("PASS: " + name);
}
void Near(float actual, float expected, string name)
    => Check(Math.Abs(actual - expected) < 0.0001f, name);

float n = StaminaMath.AttackThreshold(10f, 100f);
float m = StaminaMath.SlowThreshold(30f, n, 100f);
Near(n, 10f, "N default");
Near(m, 30f, "M default");
Check(!StaminaMath.CanAttack(9.99f, n), "below N blocks attack");
Check(StaminaMath.CanAttack(10f, n), "at N permits attack");
Near(StaminaMath.MovementFactor(0f, m, 0.5f), 0.5f, "exhausted slowdown");
Near(StaminaMath.MovementFactor(9.99f, m, 0.5f), 0.5f, "below N no duplicate slowdown");
Near(StaminaMath.MovementFactor(10f, m, 0.5f), 0.5f, "at N still slow");
Near(StaminaMath.MovementFactor(29.99f, m, 0.5f), 0.5f, "below M slow");
Near(StaminaMath.MovementFactor(30f, m, 0.5f), 1f, "at M normal movement");
Check(StaminaMath.SlowThreshold(1f, n, 100f) > n, "M greater than N despite invalid input");
Check(StaminaMath.SlowThreshold(1f, StaminaMath.AttackThreshold(100f, 1f), 1f) > StaminaMath.AttackThreshold(100f, 1f), "threshold ordering at minimal max");
Check(!StaminaMath.CanActivate(0f, 0f), "zero stamina cannot activate");
Check(!StaminaMath.CanActivate(24.99f, 25f), "below activation threshold");
Check(StaminaMath.CanActivate(25f, 25f), "at activation threshold");
Near(StaminaMath.Recover(50f, 60, 0.5f, 100f), 50.5f, "one second recovery");
Near(StaminaMath.Recover(99.9f, 60, 0.5f, 100f), 100f, "recovery cap");
Near(StaminaMath.Recover(10f, -60, 0.5f, 100f), 10f, "negative elapsed ignored");
Near(StaminaMath.Recover(10f, 600, 0f, 100f), 10f, "disabled recovery");
Near(StaminaMath.Recover(StaminaMath.Recover(20f, 30, 0.5f, 100f), 30, 0.5f, 100f), StaminaMath.Recover(20f, 60, 0.5f, 100f), "lazy split recovery");
Near(StaminaMath.Adjust(2f, -10f, 100f), 0f, "debit clamps to zero");
Near(StaminaMath.Adjust(98f, 10f, 100f), 100f, "restore clamps to maximum");
Near(StaminaMath.StanceMultiplier(1f, 1f), 1f, "no stance");
Near(StaminaMath.StanceMultiplier(1.25f, 1.5f), 1.5f, "dual stance uses maximum not product");
Near(StaminaMath.WeightedTerm(15f, 15f, 0.7f), 0f, "reference neutral");
Check(StaminaMath.WeightedTerm(30f, 15f, 0.7f) > StaminaMath.WeightedTerm(5f, 15f, 0.7f), "stronger incoming attack increases cost");
Near(StaminaMath.WeightedTerm(-1f, 15f, 0.7f), 0f, "missing source neutral");
Near(StaminaMath.WeightedTerm(float.NaN, 15f, 0.7f), 0f, "nonfinite source neutral");
Near(StaminaMath.WeightedTerm(30f, 15f, 0f), 0f, "disabled weight neutral");
Console.WriteLine($"MSC policy checks passed: {passed}");
