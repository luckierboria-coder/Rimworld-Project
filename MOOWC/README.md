# MOOWC / Medieval Overhaul — 旧世界转换

**0.1.0 — 阶段 1A（栽培作物，静态测试版）**

RimWorld 1.7 + Medieval Overhaul 1.7.0.0；在 MO 和冲突贴图后加载；将 `Mod/` 复制为独立 Mod 文件夹。

| 作物 | 替换 | Plant Def | Harvest Def |
|---|---|---|---|
| 土豆 | 芜菁 | Plant_Potato | RawPotatoes |
| 玉米 | 高粱 | Plant_Corn | RawCorn |
| 番茄 | 黄瓜 | DankPyon_Plant_Tomatoes | DankPyon_RawTomatoes |
| 南瓜 | 冬瓜 | DankPyon_Plant_Pumpkins | DankPyon_RawPumpkins |

保留全部 ID、收获链接、RecipeDefs、属性、生长与研究设置；仅修改 label、description、texPath、immatureGraphicPath。12 张独特 RGBA 精灵图；原版土豆另有两张相同单图回退文件。无新 Def、DLL 或 Tick 逻辑。英文 XML 标签与简中 DefInjected 翻译。

源图为 AI 生成，未复制 MO 资产。ArtSource/ 保存源图；asset-manifest.json 记录分割精灵图。

**验证：** XML 语法、允许补丁字段、PNG 模式/尺寸/alpha、MO 番茄/南瓜 Def 与收获链接已对照 3219596926.zip 验证。原版 Core XML 与真实运行时不可用，尚未实机测试。SeedPlease 专用种子显示、可可、可选 Mod 作物、餐品、储物与动物不属阶段 1A，待办。现有食谱 Def ID 不变但显示名称可能仍旧。

第一批四种作物保留 ID、数值、配方；静态测试版，未实机验证。种子、可可、加工品、储物及动物后续处理。

---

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
