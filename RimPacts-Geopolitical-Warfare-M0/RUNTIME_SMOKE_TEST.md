# RimPacts GWP M0 — disposable-save runtime smoke test / 独立测试存档运行验证

## English
This is an experimental development build, not a release. Do not enable integration in your primary save.

### Before starting
1. Back up the entire RimWorld save and current mod list/load order.
2. Install the CI ZIP as a local mod folder (it contains `About` and `Assemblies`).
3. Enable Harmony, RimPacts, then RimPacts GWP M0.
4. Start the game with GWP integration disabled. Confirm the main menu and settings page load.
5. In Mod Settings, enable **Enable experimental RimPacts distance restrictions / 启用 RimPacts 实验性距离限制**.
6. Load a disposable copy of a world save. Start with audit level 2.

### Startup pass criteria
- Player.log reports `Distance eligibility hooks installed / 距离准入补丁已安装` and `Patched methods / 已补丁方法数: 35`.
- No `Transpiler returned an invalid`, `InvalidProgramException`, or Harmony patch exception.
- A changed assembly hash alone must **not** block installation. Compatibility is decided by required API discovery and live transpiler structural checks.

### Route-policy cases
Test controlled factions/settlements and record attacker, target, native path cost and result:
1. Own territory and unowned tiles use native movement cost.
2. Passable ocean uses native movement cost ×1.5; natively impassable ocean remains impassable.
3. Friendly ally-of-attacker territory uses ×1.0.
4. Defender-ally territory blocks transit unless RimPacts treats the owner as an attacker-declared war enemy.
5. Friendly treaty without alliance uses ×1.5.
6. Neutral/no-friendly-treaty third-party tiles use the active war cap (60 normal / 120 world war), not a free route.
7. Exactly 60 (or 120 in world war) is allowed; above the cap is rejected.
8. If the cheapest route to B2 crosses enemy settlement B1, B2 is rejected unless a non-B1 route has exactly the same minimum cost.

### Military-entry cases
Exercise ordinary offensive selection, world-war offensive and auto-retake, puppet order, world-war assault quest and map raid, and every special direct-order route in `ATTACK_ENTRYPOINT_COVERAGE.md`. Confirm rejected player-paid orders consume neither silver nor royal favor. Confirm punitive actions deduct no power when no legal target exists.

### Persistence and rollback
- Save, exit, reload; verify settings persist.
- Disable integration and save settings; confirm GWP-owned hooks are removed.
- Repeat one legal and one illegal attack.
- Monitor errors and compare TPS during faction simulation.

Send the complete Player.log from this disposable run, the tested save's mod list/load order and case-by-case results. Do not send your primary save unless requested.

## 中文
这是实验性开发版本，不是正式发布版。不要在主存档中启用集成。

### 测试前准备
1. 备份完整 RimWorld 存档，以及当前 Mod 列表和加载顺序。
2. 将 CI ZIP 解压为本地 Mod 文件夹（压缩包内包含 `About` 和 `Assemblies`）。
3. 按顺序启用 Harmony、RimPacts、RimPacts GWP M0。
4. 首次启动时保持 GWP 集成关闭，确认主菜单和设置页面正常加载。
5. 在 Mod 设置中启用 **Enable experimental RimPacts distance restrictions / 启用 RimPacts 实验性距离限制**。
6. 加载世界存档的副本，审计等级先设为 2。

### 启动通过标准
- Player.log 出现 `Distance eligibility hooks installed / 距离准入补丁已安装`，以及 `Patched methods / 已补丁方法数: 35`。
- 不出现 `Transpiler returned an invalid`、`InvalidProgramException` 或 Harmony 补丁异常。
- 仅仅因为 DLL 哈希发生变化，**不得**阻止安装。兼容性由必要 API 检查和实时 Transpiler 结构检查决定。

### 路线规则测试
使用可控的阵营和据点，记录进攻方、目标、原生路径成本和判定结果：
1. 己方领土和无主地块使用原生移动成本。
2. 原版允许通行的海洋使用原生移动成本 ×1.5；原版不可通行的海洋仍不可通行。
3. 进攻方盟友领土使用 ×1.0。
4. 防守方盟友领土阻断通行，除非 RimPacts 将该领土所有者视为进攻方正式宣战的敌人。
5. 只有友好条约、没有军事同盟的领土使用 ×1.5。
6. 中立且没有友好条约的第三方地块按当前战争预算上限计费（常规战争 60／世界大战 120），不允许免费通行。
7. 成本恰好为 60（世界大战为 120）时允许；超过预算则拒绝。
8. 如果到 B2 的最低成本路线经过敌方据点 B1，则拒绝 B2；除非存在一条完全相同最低成本、但不经过 B1 的路线。

### 军事入口测试
测试常规进攻选择、世界大战进攻和自动收复、傀儡命令、世界大战突击任务、地图袭击，以及 `ATTACK_ENTRYPOINT_COVERAGE.md` 中列出的所有特殊直接命令。确认被拒绝的玩家付费命令不会消耗银币或王室恩惠；没有合法目标时，惩罚性行动不会扣除阵营力量。

### 设置保存与回滚
- 保存、退出、重新加载，确认设置持久化。
- 关闭集成并保存设置，确认 GWP 自己安装的钩子已卸载。
- 重新测试一次合法攻击和一次非法攻击。
- 观察错误日志，并比较阵营模拟期间的 TPS。

请回传这次独立测试的完整 Player.log、测试存档的 Mod 列表／加载顺序和逐项测试结果。除非明确要求，不要发送主存档。
