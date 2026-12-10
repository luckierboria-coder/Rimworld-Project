# MOOWC / Medieval Overhaul – Old World Conversion

**0.1.0 — Phase 1A (cultivated crops, static test build)**

RimWorld 1.7 + Medieval Overhaul 1.7.0.0. Load after MO and conflicting retextures. Copy `Mod/` as a standalone mod folder.

| Crop | Replacement | Plant Def | Harvest Def |
|---|---|---|---|
| Potato | Turnip | Plant_Potato | RawPotatoes |
| Corn | Sorghum | Plant_Corn | RawCorn |
| Tomato | Cucumber | DankPyon_Plant_Tomatoes | DankPyon_RawTomatoes |
| Pumpkin | Winter melon | DankPyon_Plant_Pumpkins | DankPyon_RawPumpkins |

Preserves all IDs, harvest links, RecipeDefs, stats, growth and research settings. Only label, description, texPath and immatureGraphicPath are edited. 12 distinct RGBA sprites; two identical single-graphic fallback files for vanilla potato. No new Def, DLL or tick logic. English XML labels and Chinese DefInjected translations.

Source sheets: AI-generated, not copied MO assets. ArtSource/ contains source sheets; asset-manifest.json records split sprites.

**Validation:** XML syntax, allowed patch fields, PNG mode/size/alpha, MO tomato/pumpkin Def and harvest links verified against the supplied 3219596926.zip. Base-game Core XML and live runtime not available. Not yet game-tested. SeedPlease-specific seed displays, cocoa, optional mod crops, meals, storage, and animals are outside Phase 1A and remain pending. Existing food recipes still use identical Def IDs but may retain old displayed names.

中文：第一批4种作物，保留原有ID、数值、配方。此为静态测试版，尚未实机验证。种子、可可、加工品、储物及动物后续处理。
