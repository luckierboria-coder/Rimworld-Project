# Sleep Meditation Continued

## 中文

### 目标
为拥有 Royalty 灵能连接（Psylink）的 Pawn 提供睡眠期间的正常冥想 Psyfocus 增长。通过调用 RimWorld 原生 `Pawn_PsychicEntropyTracker.GainPsyfocus_NewTemp(delta)`，复用原版冥想效率与 Psyfocus 增长计算；不重写冥想公式，不替换或修改睡眠 JobDriver。

VPE 通过自身对该原生增长方法的 Harmony 补丁获得对应灵能经验。本 Mod 不引用 VPE 程序集、不重复发放经验，也不需要 VPE 专用适配。

### 当前状态
- 阶段：M1 已实现，RimWorld 1.7 CI 编译与打包通过；尚未游戏内验证。
- 目标游戏版本：RimWorld 1.7。
- 必需 DLC：Royalty。
- VPE：可选；若加载，由 VPE 自身的 Psyfocus 增长补丁处理经验。
- 其他 Mod：不做专门适配。

### 功能边界
- 仅对拥有 Psylink 且真正处于睡眠状态的 Pawn 生效。
- 仅在原版睡眠 JobDriver 的睡眠状态标记为 true 时生效。
- 不接管 `JobDriver_LayDown`、`Wait_Asleep` 或其他睡眠流程。
- 不增加建筑、研究、设置菜单、特性或额外机制。
- 不对普通 Pawn、动物或仅仅躺下休息的 Pawn 生效。

### 构建
使用仓库共享 RimWorld 1.7 构建配置：
`dotnet build Sleep-Meditation-Continued/Source/SleepMeditationContinued.csproj -c Release`

## English

### Goal
Allow Pawns with a Royalty Psylink to gain Psyfocus while asleep at the normal vanilla meditation rate. The mod calls the native `Pawn_PsychicEntropyTracker.GainPsyfocus_NewTemp(delta)` method so vanilla meditation efficiency and Psyfocus calculations are reused. It does not reimplement meditation formulas or replace/modify sleep JobDrivers.

VPE grants its corresponding psycast experience through its own Harmony patch on this native gain method. This mod does not reference the VPE assembly, duplicate XP, or require a VPE-specific adapter.

### Status
- Stage: M1 implemented; RimWorld 1.7 CI compilation and packaging passed; in-game testing is pending.
- Target game version: RimWorld 1.7.
- Required DLC: Royalty.
- VPE: Optional; when loaded, VPE's own Psyfocus-gain patch handles experience.
- Other mods: No dedicated compatibility patches.

### Scope
- Only Pawns with a Psylink that are actually asleep are affected.
- The vanilla sleep JobDriver's asleep state flag must be true.
- Does not take over `JobDriver_LayDown`, `Wait_Asleep`, or any other sleep flow.
- No buildings, research, settings UI, traits, or extra mechanics.
- No effect on ordinary Pawns, animals, or Pawns merely resting while awake.

### Build
Uses the repository's shared RimWorld 1.7 build configuration:
`dotnet build Sleep-Meditation-Continued/Source/SleepMeditationContinued.csproj -c Release`
