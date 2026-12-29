# 开发进度 / Development Progress

## 中文
- 日期：2026-12-20
- 阶段：实现中；当前最新 CI 构建正在运行，尚无成功构建证据，尚未进行游戏内验证。
- 已创建 RimWorld 1.7 Mod 结构、元数据、C# 开发者操作及中英双语文档。
- 两种清理范围：仅敌对派系（保留中立/盟友）；全部非玩家派系（包括中立/盟友）。
- 删除目标严格限定为 Settlement 世界对象；玩家派系定居点及其他 WorldObject 类型不纳入目标。
- 执行前显示目标数量和删除范围，并要求二次确认。
- CI 首轮发现 DebugAction 在 RimWorld 1.7 位于 LudeonTK 命名空间，已修正。
- CI 第二轮发现 Dialog_MessageBox.CreateConfirmation 的参数签名与早期版本不同，已改用两参数安全重载。
- 最新提交：`de53cf94a31ab191cd8492d9723e22beada56c1b`；PR #96。
- 当前最新 CI：run `50635853086`，状态运行中。前两轮编译失败均已定位并修复，不能视为通过。
- 未完成：等待最新 CI；如编译通过，检查 DLL 输出位置并在 RimWorld 1.7.4985 测试存档验证菜单可见性、删除过滤、世界对象索引和存档重载。
- 安全要求：正式使用前先复制存档；本工具执行删除后无法由 Mod 撤销。

## English
- Date: 2026-12-20
- Stage: implementation in progress; the latest CI build is running. No successful build evidence yet; no in-game validation has been performed.
- Created the RimWorld 1.7 mod structure, metadata, C# developer actions and bilingual documentation.
- Two cleanup scopes: hostile factions only (keep neutral/allied); all non-player factions (including neutral/allied).
- Deletion is strictly limited to Settlement world objects. Player-faction settlements and every other WorldObject type are excluded.
- The tool displays the target count and scope and requires explicit confirmation before deletion.
- The first CI build identified that RimWorld 1.7 places DebugAction in the LudeonTK namespace; this was fixed.
- The second CI build identified a Dialog_MessageBox.CreateConfirmation signature mismatch with earlier versions; the implementation now uses the safe two-argument overload.
- Latest commit: `de53cf94a31ab191cd8492d9723e22beada56c1b`; PR #96.
- Latest CI: run `50635853086`, currently in progress. The first two compilation failures were diagnosed and fixed; they are not passes.
- Remaining: wait for latest CI; if compilation succeeds, verify the DLL output path and test menu visibility, deletion filtering, world-object indexes and save reload on a RimWorld 1.7.4985 test save.
- Safety: make a copy of the save before use; deletions cannot be undone by this mod.
