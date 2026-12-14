# World Tech Level — 最终兜底（RimWorld 1.5）

World Tech Level 兼容补丁，不替换 WTL、不另建科技数据库；复用其 MinRequiredTechLevel、阵营排除、override、替代品与过滤开关。

## 保护点
- PawnGenerator.GeneratePawn 后置保护，含后置 PawnKind 替换。
- 生成及装备生成后最终清理 Pawn。
- GenSpawn.Spawn 前立即清理非玩家 Pawn，捕获生成后其他 Mod 追加装备或植入体。
- 武器、服装、库存/持有物：有 WTL 替代品则替换，否则移除。
- 义肢/植入：按关联 ThingDef 科技等级移除超科技人工 Hediff。
- 特性及异种基因：按 WTL 科技分类最终复查。
- ThingSetMaker 结果：战利品/奖励/一般物品集最终过滤。
- 商队库存生成器：惰性结果封装过滤超过阵营 WTL 限制的注入物品。
- 后置 Quest 和 Incident 门槛。

事件驱动，不每 Tick 扫描 Pawn 或地图。用于堵住 WTL 原过滤后其他 Mod 注入高科技内容，例如袭击者生成后追加仿生腿、枪械、护甲或库存。只在生成出口执行检查。

---

# World Tech Level - Final Guard (RimWorld 1.5)

Compatibility patch for **World Tech Level**. It does not replace WTL and does not maintain a second tech-level database; it reuses WTL's own calculated `MinRequiredTechLevel`, faction exclusions, overrides, alternatives and filter switches.

## Guard points

- Late `PawnGenerator.GeneratePawn` guard, including a late PawnKind replacement pass.
- Final pawn sanitation after generation and gear generation.
- Non-player pawn sanitation immediately before `GenSpawn.Spawn`, catching mods that add equipment or implants after pawn generation.
- Weapons, apparel, inventory/possessions: replace with WTL alternatives when possible, otherwise remove.
- Prosthetics / implants: remove over-tech artificial Hediffs using their associated ThingDef tech level.
- Traits and xenotypes: final re-check against WTL's tech classification.
- `ThingSetMaker` results: final filter for generated loot/rewards/general item sets.
- Trader stock generators: lazy result wrapper filters anything injected above the faction's WTL limit.
- Late Quest and Incident gates.

The patch is event-driven. It does **not** scan pawns or maps every tick.

## 中文

这是 World Tech Level 的最终兜底兼容补丁，不另建科技等级数据库，而是直接复用 WTL 自己的科技等级判定、Override、阵营排除和替代品逻辑。

重点用于堵住其他 Mod 在 WTL 原过滤流程结束后又注入高科技内容的情况，例如袭击者生成完成后被追加仿生腿、枪械、护甲或库存物品。

补丁不进行 Tick 扫描，只在 Pawn/物品集/商队库存/任务事件等生成出口执行一次检查。
