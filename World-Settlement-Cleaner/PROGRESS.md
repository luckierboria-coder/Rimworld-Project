# 开发进度 / Development Progress

## 中文
- 日期：2026-12-20
- 阶段：实现草案，未编译、未验证。
- 已创建 RimWorld 1.7 Mod 结构、元数据、C# 开发者操作及中英双语说明。
- 已实现两种范围：仅敌对派系；全部非玩家派系（含中立及盟友）。
- 删除目标限定为 Settlement；玩家派系定居点及其他 WorldObject 类型不纳入目标。
- 两个操作均先显示数量和范围，再要求二次确认。
- 未完成：使用准确的 RimWorld 1.7.4985 参考程序集编译；确认 DebugAction 可见状态与 API 签名；在测试存档验证删除范围、世界对象索引一致性和存档重载。
- 当前没有编译或游戏运行证据，不提供可安装 DLL。

## English
- Date: 2026-12-20
- Stage: implementation draft; not compiled or verified.
- Created the RimWorld 1.7 mod structure, metadata, C# developer actions and bilingual documentation.
- Two scopes are implemented: hostile factions only; all non-player factions including neutral and allied factions.
- Targets are restricted to Settlement objects. Player-faction settlements and all other WorldObject types are excluded.
- Both actions display the target count and scope, then require explicit confirmation.
- Remaining: compile against the exact RimWorld 1.7.4985 reference assemblies; verify DebugAction availability and API signatures; test target filtering, world-object index consistency and save reload on a test save.
- No compilation or in-game evidence exists yet; no installable DLL is provided.
