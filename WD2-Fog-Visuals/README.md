# WD2 Fog Visuals / WD2 战争迷雾显示优化

Version 0.1.0 — RimWorld 1.7.

A standalone Harmony add-on for World Domination 2.0 (TSA.WorldDominationExperimental). Install after Harmony and WD2. Keep WD2's Enable Fog of War mechanic and Activate FoW for the Player enabled.

## Modes / 模式
- No fill (default) / 无填色: hides Incognita, Shroud and temporary Blackout rendering. World terrain remains visible.
- Light translucent / 轻度半透明: unexplored ~30% black; explored outside LOS ~12% black; no temporary blackout. Uses MetaOverlay shader.
- Original / 原版: restores original WD2 rendering.

Mod settings / Mod 设置 → WD2 Fog Visuals. If an existing overlay persists after switching, reload the save.

## Scope
Only patches the two fog layer visibility getters and the tile material initialization. Does not modify WdFowDraw, discovery, knownSites, sight, target selection, diplomacy, NPC AI, save structures or settlement ownership. No exact assembly hash gate. Does not alter WD2 files. Removing the add-on restores WD2 rendering. The add-on does not resolve RimPacts vassal discovery.

## Source audit
Target API verified against Likewise87/World-Domination-2.0 commit c476f355b031765a1bf2886e17c1d4845ead9e0e, Source/RaidLogic/WD_WorldLayer_FowTileBase.cs. Settings remain global.

## Build and validation
dotnet build Source/WD2.FogVisuals.csproj -c Release (SDK 10; Krafs.Rimworld.Ref 1.7.5028, Lib.Harmony 3.0.0-rc.10). Optionally use -p:GameRefs=<actual game and Harmony reference directory>. Only distribute WD2.FogVisuals.dll and About.xml, not game or Harmony libraries.

Runtime checklist: back up save; ensure WD2 player FoW enabled; confirm terrain visible and previously hidden sites/travelers still hidden; scout and verify discovery; switch all three modes; save/reload; remove addon and verify original rendering. No live runtime validation claimed.
