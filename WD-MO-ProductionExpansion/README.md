# WD-MO 生产扩展 — M0 v0.1.0

目标 RimWorld 1.7 + World Domination 2.0 + Medieval Overhaul。WD 公开源码审查提交 c476f355b031765a1bf2886e17c1d4845ead9e0e。独立 XML 补丁，无 DLL/Tick 补丁。

已实现：13 种额外牧场候选产物（WD 跳过缺失 ThingDef；防重复）；独立 T1 中世纪工坊生产 WoodLog、DankPyon_Coal、DankPyon_IronIngot、DankPyon_ComponentBasic；牧场管理与农田排水各加 15 个百分点；简体、繁体中文与默认英文。既有生产率、周期、物流及工业厂不变。新工坊使用 WD 虚拟生产，无配方输入，暂定产率。

在 WD 和 MO 后加载，启用 WD Medieval Mode 并手动设置 WTL Medieval，加入前备份。XML 和建模防重复检查通过；尚未实机验证兼容、产物存在、UI、交付、存读档。含新工坊或升级的存档不可直接移除。

M1：自动发现家畜产物、MO 生皮、WTL API 集成及缓存过滤。实现前审计农业（WD 已枚举可播种植物）及消耗输入工坊设计。不改变 GWP、阵营或 NPC 战争。

---

# WD-MO Production Expansion — M0 v0.1.0

Target RimWorld 1.7 + World Domination 2.0 + Medieval Overhaul. WD public source inspected at c476f355b031765a1bf2886e17c1d4845ead9e0e. Independent XML patch; no DLL and no tick patches.

Implemented: 13 extra candidate ranch products (missing ThingDefs skipped by WD; duplicate guards); separate T1 medieval workshop for WoodLog, DankPyon_Coal, DankPyon_IronIngot, DankPyon_ComponentBasic; pasture management and field drainage (+15 percentage points each); Simplified and Traditional Chinese plus English defaults. Existing production rates, cycles, logistics, and industrial factory untouched. New workshop uses WD's virtual production, no recipe inputs; provisional rates.

Install folder as a mod after WD and MO; enable WD Medieval Mode and set WTL Medieval manually. Backup before adding. XML and modeled duplicate guard checks passed for local package; actual in-game compatibility, product existence, UI, delivery and save/reload not yet tested. Do not remove from save with new workshop or upgrades.

M1: automatic domestic animal product discovery, MO raw hides, WTL API integration and cached filtering. Audit agriculture (WD already enumerates sowable plants) and input-consuming workshop design before implementation. No changes to GWP, factions or NPC warfare.
