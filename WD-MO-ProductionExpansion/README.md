# WD-MO Production Expansion — M0 v0.1.0

Target RimWorld 1.7 + World Domination 2.0 + Medieval Overhaul. WD public source inspected at c476f355b031765a1bf2886e17c1d4845ead9e0e. Independent XML patch; no DLL and no tick patches.

Implemented: 13 extra candidate ranch products (missing ThingDefs skipped by WD; duplicate guards); separate T1 medieval workshop for WoodLog, DankPyon_Coal, DankPyon_IronIngot, DankPyon_ComponentBasic; pasture management and field drainage (+15 percentage points each); Simplified and Traditional Chinese plus English defaults. Existing production rates, cycles, logistics, and industrial factory untouched. New workshop uses WD's virtual production, no recipe inputs; provisional rates.

Install folder as a mod after WD and MO; enable WD Medieval Mode and set WTL Medieval manually. Backup before adding. XML and modeled duplicate guard checks passed for local package; actual in-game compatibility, product existence, UI, delivery and save/reload not yet tested. Do not remove from save with new workshop or upgrades.

M1: automatic domestic animal product discovery, MO raw hides, WTL API integration and cached filtering. Audit agriculture (WD already enumerates sowable plants) and input-consuming workshop design before implementation. No changes to GWP, factions or NPC warfare.
