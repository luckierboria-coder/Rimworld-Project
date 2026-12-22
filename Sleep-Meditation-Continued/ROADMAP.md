# ROADMAP

## 中文
- **M0 — 需求与 API 核验：** 已确认 VPE 1.7 对 `Pawn_PsychicEntropyTracker.GainPsyfocus_NewTemp` 的 Postfix 按 `MeditationUtility.PsyfocusGainPerTick(pawn, focus) * delta` 计算 XP。实现必须调用该原生增长入口，避免自行发放 XP。
- **M1 — 最小实现：** Harmony 监听 PsychicEntropyTracker 的常规 interval；仅当 Pawn 有 Psylink、当前 JobDriver 为原版 `JobDriver_LayDown` 且其 asleep 标记为 true 时，调用 `GainPsyfocus_NewTemp(delta)`。
- **M2 — 编译与静态审计：** 使用仓库 RW1.7 .NET 构建链；检查引用、方法签名、空值保护和无 JobDriver 替换。
- **M3 — 游戏内验收：** 由用户在 1.7 存档中验证 Psyfocus、VPE XP、睡眠行为及排除对象。

## English
- **M0 — Requirements and API verification:** Confirmed that VPE 1.7's Postfix on `Pawn_PsychicEntropyTracker.GainPsyfocus_NewTemp` calculates XP from `MeditationUtility.PsyfocusGainPerTick(pawn, focus) * delta`. The implementation must call this native gain entry point and must not grant XP independently.
- **M1 — Minimal implementation:** Harmony observes the regular PsychicEntropyTracker interval. Only when the Pawn has a Psylink, its current JobDriver is vanilla `JobDriver_LayDown`, and the driver's asleep flag is true, call `GainPsyfocus_NewTemp(delta)`.
- **M2 — Build and static audit:** Use the repository RimWorld 1.7 .NET build chain; check references, method signatures, null guards, and absence of JobDriver replacement.
- **M3 — In-game acceptance:** User validates Psyfocus, VPE XP, sleep behavior, and excluded Pawn types in a RimWorld 1.7 save.
