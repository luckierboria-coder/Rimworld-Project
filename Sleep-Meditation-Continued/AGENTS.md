# Sleep Meditation Continued — AGENTS

## 中文

### 必读
- 仓库根目录 `AGENTS.md) 与 `GAME-PROJECTS.md)。
- 跨仓库规范：General-Projects 的 `PROJECT-MANAGEMENT.md`。
- 本项目：`README.md`、`ROADMAP.md)、`PROGRESS.md)。

### 冻结需求
只实现一项功能：拥有 Royalty Psylink 的 Pawn 在真正睡眠时，按原版冥想速率增长 Psyfocus。调用原生 `GainPsyfocus_NewTemp(delta))，由 VPE 自身的原生方法补丁自然取得经验。不得另算 XP。

### 禁止事项
- 不替换或修改任何 JobDriver、Toil、`Wait_Asleep` 或睡眠 Job。
- 不实现独立冥想公式、独立经验系统或自定义恢复速率。
- 不增加设置、建筑、研究、特性或其他玩法。
- 不提交游戏原版程序集、反编译源码或未授权第三方代码。
- 不将“编译通过”描述为“游戏内验证通过”。

### 验证
1. RimWorld 1.7 编译。
2. 静态审计 Harmony 目标与睡眠标记检测，确认不会改变 Job/Toil。
3. 游戏内验证：灵能 Pawn 睡眠时 Psyfocus 增长；VPE XP 同步且不重复；普通 Pawn、动物、清醒躺卧 Pawn 无效果；Pawn 正常入睡/醒来。
4. 记录游戏版本、DLC、VPE 版本、日志与测试结果。

## English

### Required reading
- Repository root `AGENTS.md` and `GAME-PROJECTS.md`.
- Cross-repository standard: `PROJECT-MANAGEMENT.md` in General-Projects.
- Project files: `README.md`, `ROADMAP.md`, and `PROGRESS.md`.

### Frozen requirement
Implement one feature only: Pawns with a Royalty Psylink gain Psyfocus at the vanilla meditation rate while actually asleep. Call native `GainPsyfocus_NewTemp(delta)`; VPE's own patch on that native method supplies experience. Do not calculate XP separately.

### Prohibited
- Do not replace or modify any JobDriver, Toil, `Wait_Asleep`, or sleep job.
- Do not implement separate meditation formulas, XP systems, or recovery rates.
- Do not add settings, buildings, research, traits, or other gameplay.
- Do not commit original game assemblies, decompiled source, or unauthorized third-party code.
- Do not describe compilation as in-game validation.

### Validation
1. Compile against RimWorld 1.7.
2. Statically audit the Harmony target and asleep-state check; verify no Job/Toil changes.
3. In-game tests: sleeping psycasters gain Psyfocus; VPE XP follows once without duplication; ordinary Pawns, animals, and awake resting Pawns are unaffected; normal sleep/wake behavior remains intact.
4. Record game/DLC/VPE versions, logs, and test results.
