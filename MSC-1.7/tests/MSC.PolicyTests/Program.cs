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
Check(StaminaMath.CanRiposteAfterDefense(15f, 5f, 10f), "riposte at N after defense");
Check(!StaminaMath.CanRiposteAfterDefense(14f, 5f, 10f), "riposte blocked after defense dips below N");
float reserve = StaminaMath.ReserveThreshold(100f, 10f, 0.35f);
float resume = StaminaMath.ResumeThreshold(100f, reserve, 0.15f, 25f);
Check(StaminaMath.ShouldConserve(true, reserve, reserve, resume), "NPC drops stance at reserve");
Check(StaminaMath.ShouldConserve(false, reserve + 1f, reserve, resume), "NPC waits for resume hysteresis");
Check(!StaminaMath.ShouldConserve(false, resume, reserve, resume), "NPC can resume at threshold");
Check(StaminaMath.ReserveThreshold(100f, 10f, 1f) < 100f, "reserve cannot equal full stamina");
Check(StaminaMath.ResumeThreshold(100f, 99.99f, 1f, 25f) <= 100f, "resume bounded by pool");
Check(StaminaMath.CanRiposteAfterDefense(10f, 0f, 10f), "free parry permits riposte at N");
Check(!StaminaMath.CanRiposteAfterDefense(9f, 0f, 10f), "free parry below N cannot lead to riposte");
Near(StaminaMath.ParryEfficiency(30f, 30f, 0.5f), 1f, "parry unchanged at M");
Near(StaminaMath.ParryEfficiency(15f, 30f, 0.5f), 0.75f, "parry declines continuously below M");
Near(StaminaMath.ParryEfficiency(0f, 30f, 0.5f), 0.5f, "free parry retains exhausted floor");
Near(StaminaMath.CombatRecoveryFactor(0.5f, 0.8f, true), 0.5f, "stance recovery never exceeds unposed combat recovery");
Near(StaminaMath.RecoverSegmented(20f, 0, 60, 0, 1f, 0.5f, 0.25f, false, 100f), 21f, "noncombat recovery");
Near(StaminaMath.RecoverSegmented(20f, 0, 60, 60, 1f, 0.5f, 0.25f, false, 100f), 20.5f, "combat no stance recovery");
Near(StaminaMath.RecoverSegmented(20f, 0, 60, 60, 1f, 0.5f, 0.25f, true, 100f), 20.25f, "combat stance recovery");
Near(StaminaMath.RecoverSegmented(20f, 0, 120, 60, 1f, 0.5f, 0.25f, true, 100f), 21.25f, "combat expires mid lazy interval");
float beforeSwitch = StaminaMath.RecoverSegmented(20f, 0, 60, 120, 1f, 0.5f, 0.25f, true, 100f);
Near(StaminaMath.RecoverSegmented(beforeSwitch, 60, 120, 120, 1f, 0.5f, 0.25f, false, 100f), 20.75f, "stance switch settles old rate before new rate");
Near(StaminaMath.RiposteChance(0.2f, 0.1f, 1f, true), 0.3f, "Counter changes riposte only");
Near(StaminaMath.RiposteChance(0.2f, -0.1f, 1f, true), 0.1f, "Skirmish reduces riposte");
Near(StaminaMath.RiposteChance(0.2f, 0.5f, 1f, false), 0f, "exhaustion denies riposte");
Near(StaminaMath.RiposteChance(0.9f, 0.5f, 1f, true), 1f, "riposte capped at unity");
Near(StaminaMath.RiposteChance(0.1f, -0.5f, 1f, true), 0f, "riposte bounded at zero");
Console.WriteLine($"MSC policy checks passed: {passed}");
