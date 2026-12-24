# WD – Medieval Overhaul Production Expansion / WD-MOPE 0.3.2
M3 开发版 / Development build. Target: RimWorld 1.7, World Domination 2.0 (3680501610), Medieval Overhaul, World Tech Level, Harmony. Load after these and the WTL patch. No upstream files edited.
M0: inspected installed assemblies and Defs, not an upstream source checkout. Ranch TSA_WD_Outpost_Ranch: nine base options, Animals, 20 days. GetProductionOptions is the only ranch hook. WD uses GetProductionOption for delivery and applies eligible skills and GetRanchTileProductionFactor. Base XML remains unchanged.
M1: startup scan of resolved animal Defs. Milk, unfertilized eggs, wool, meat, MO CompGenericHide only. No cured leather fallback. Excludes insects, mechanoids, non-flesh races, fertilized-only eggs, stuff-dependent products and items without positive market value. Predators and wild animals may qualify. Does not require owning a breeding herd. Third-party nonstandard production components are outside this build.
试验参数 / Provisional balancing: new rate = clamp(20 / market value, 0.1, category cap). Milk/egg 20, wool 18, meat 12, hide 8. Animals threshold = 2/2/4/6/6 + round(wildness * 6) limited to 0–6 bonus. WD retains its own existing rows. Only added rows use the new rates. New rows must pass both source and product tech limits, with a Medieval ceiling. The original rows are filtered by product tech and WD medieval mode. Cached per original list, world, tech limit and mode; no per-tick Def scans.
启用前备份存档。中途停用前选回 WD 原有产物并完成当前周期。补丁不写入自定义世界组件，但 WD 自身会保存选中的产物名。未验证旧档停用。
Smoke test: enable after dependencies, restart, search Player.log for [WD-MOPE]. Verify original products are not duplicated. Compare preview and delivery in ranch, inspect an MO hide on the tanning rack. Compare WTL worlds. Test save/reload and switching back before disable. Candidate count is before final filtering. Report actual product list, timing and exceptions.
M4–M7 pending. No live colony delivery, save migration or FPS benchmark yet.


## M2 农场与狩猎 / Farms and hunting
新增两个独立开关，默认开启。加载后建立索引，保留 WD 主产量、地块猎物、技能与周期。农场按收获物去重，同一产品采用首个符合科技和播种研究的来源。狩猎遇到有效 MO 生皮保留生皮。关闭对应开关恢复 WD 行为。停用前请备份，完成生产并检查所有前哨选择。
Two switches default on. Cached sowable crops use the first eligible source per product. WD chooses local prey and determines primary amounts. Valid MO hides remain unprocessed. Disable a switch to restore WD behavior for that feature.
- SecondaryPlantDropExtension = delivered crop / harvestYield × mean amount × chance.
- AdditionalButcherProducts = delivered meat / WD meat per kill × mean amount × chance.
每次交付四舍五入，不累计小数。极低概率产品可能一直取整为零。没有肉产量时不追加屠宰副产品。已存在的产品不重复添加。仅识别上述标准 MO 扩展。
Rounded per delivery with no carry. Rare drops may round to zero. No meat means no extra butcher products. Existing rows take precedence. Only the MO extensions above are supported.
实测步骤 / In-game checks
1. 重启后查找 [WD-MOPE] M2 ready，核对候选统计。Restart and check the startup counts.
2. 对照同一农场开启与关闭扩展的主产量，检查研究锁和副产物。Compare primary yield, research locks and secondary drops.
3. 对照狩猎预览与实际交付，确认生皮可鞣制，读档复核。Compare hunting preview and delivery, test tanning and reload.


## M3 加工前哨 / Processing outposts
启用前备份。停用或退回 M2 前先收齐在途货物、撤销所有新增前哨并另存。旧版缺少这些世界对象定义。
Back up first. Finish shipments and disband all M3 sites before disabling or reverting to M2. Save separately.
WD simple production, tier 2, 2 founders, combined skill 10, 20 base days. Local inputs are abstract. No recurring warehouse deductions or automatic tanning. English labels in Defs, Chinese in DefInjected.
所有站要求中世纪世界等级。以下为试验基础值，格式为产品每技能点产量 / 最低技能。Rates per skill point / minimum skill.
- 锯木场 Sawmill — Lumber, Crafting, 120 WoodLog. WoodLog 10/4, DarkWood 6/7.
- 冶炼场 Bloomery — Smithing, Crafting, 160 WoodLog. IronIngot 5/6, Coal 6/5, Tar 2/7 (also requires DankPyon_Tar).
- 鞣液工坊 Tanning liquor workshop — LeatherTanning, Cooking, 100 WoodLog. TanningLiquor 5/4.
验证 / Verify: check M3 and M2 startup logs, compare Neolithic and Medieval founding lists, check tar before/after research, compare preview to delivery, save and reload each site. If M3 startup fails, avoid founding or using workshops.


## M3.1 VOE production gaps / VOE 实物生产扩展
三种新增 WD 原生生产站，独立于 VOE，无需安装 VOE。所有站要求中世纪世界科技。采用 WD 20 日周期和技能倍率；不直接扣除殖民地库存。
- Logging camp / 伐木营地: 3 workers, Plants combined 15, WoodLog 80. RawWood 18 per skill point, minimum skill 4. Desert and ExtremeDesert excluded; fertility 15% gate. Raw wood still needs sawing.
- Field kitchen / 餐馆: 2 workers, Cooking combined 8, WoodLog 100. Simple meal 5/4, fine meal 3/8, lavish meal 1.5/12, pemmican 30/4, both MO packaged ration variants 4/8 (Pemmican research), gold coin 6/6 if present. Meals may spoil in shipment. No industrial survival packs.
- Medical supply outpost / 医疗物资: 2 workers, Medicine combined 8, WoodLog 120. Herbal medicine 4/4, MO herbal extract 2/8 (Alchemy research), gold coin 6/6 if present. No direct treatment of visiting pawns.
Each rate is per WD scaling skill point / minimum skill. Coin_Gold is optional: omitted when the dynamically generated currency is absent or blocked by WTL. No silver or physical gold substitution. Pure revenue sites (construction workers, circus), nonproduction services and overlapping WD functions excluded.
产率为试验值；新增站尚未在游戏内验证创立和交付。撤销全部新增前哨、收齐在途货物并另存后才可回退。


## v0.3.2 / VOE production calibration
Based on the active 1.6 VOE/Additional Outposts assemblies and current 1.7 VEF settings (100% global multiplier, 15 day reference, hunting 50%). WD settings were reset to defaults. WD retains its 20-day cycles, world ecology factors, upgrades, skill diminishing returns, technology restrictions, delivery and selected output. All rates normalize to daily production, not identical shipment size.
- Farms: floor(45 / growDays * harvestYield) × 20/15 × WD fertility. Highest eligible harvest-yield source selected; MO secondary output retained.
- Mining: VOE ore/stone work formula divided by reference Mining 10, times 20/15. WD geology and skill scaling retained.
- Hunting: VOE 50% production, 50% meat/leather coefficients, ceil(commonality/15). WD Animals equivalent to VOE Animals and Shooting of equal levels. WD local richness and slaughter byproducts still apply. Uses WD per-kill quantities and falls back when VOE has no comparable local commonality.
- Fishing: comparison to VOE full-health Animals 10 worker (100% fishing speed/yield, 33% rest, 6 fish per catch). WD selects a single fish and retains tile factor; VOE can split mixed catches.
- Ranch: mature full herd at 20 total Animals points, body-size capacity curve plus two base animals, 50% female. Milk/eggs/wool use actual component amounts/intervals; meat/raw hides use expected full-herd births and VOE maturity factor. WD has no physical breeding herd; reference rates are scalable approximations. Asexual/non-comparable reproduction or missing stats retain WD rate.
- Fixed products per effective skill per 20 days: raw logs 15 (VOE 225 timber per worker/15d, MO 1:2, Plants 10), simple meal 13.6, fine meal 9.333333, lavish meal 4.266667, pemmican 133.333333, both MO ration variants 8, herbal medicine 8.
- Unique MO products and non-production/financial services unchanged. No upstream mod edits, no direct VOE dependency.
- The bilingual setting toggles dynamic calibration, fixed v0.3.2 XML rates remain. Startup scans only, no per-tick DefDatabase scans.
- Offline formula tests and 5 dynamic Harmony hook install tests passed against local WD. Live preview and actual shipment amounts still need in-game verification.

## v0.3.2.1 / 本地调整 2026-12-20
- 秘银矿石（DankPyon_PlasteelOre）在 WD 采矿前哨的 VOE 平衡产量改为原来的 1/10（VoeBalance.Mine 中对该产物乘 0.1）。
- 删除冶炼场（WDMOPE_Foundry）的全部锭类产物：移除 DankPyon_IronIngot（铁锭）生产选项，保留木炭与焦油。
- Raw mithril (DankPyon_PlasteelOre) WD mining-outpost VOE-calibrated yield reduced to 1/10 in VoeBalance.Mine.
- Removed the only ingot option from WDMOPE_Foundry (DankPyon_IronIngot); charcoal and tar remain.

## v0.3.3 / 前哨产量调节 2026-12-24
- 模组设置新增产量倍率滑条：一个总倍率 + 各前哨分类倍率（农场、采矿、狩猎、捕鱼、牧场、锯木场、冶炼场、鞣液工坊、伐木营地、餐馆、医疗物资前哨、其他生产前哨），范围 10%–400%，默认 100%，另有重置按钮。
- 最终产量 = 总倍率 × 对应前哨倍率；通过 Harmony 后缀补丁挂在 WD 的 Outpost_Production_Utils.GetEffectiveProductionOutputMultiplier 上，因此预览、工具提示和实际交付同步生效，并可与 WD 自带全局产量倍率及 VOE 平衡叠加。
- 设置实时生效，无需重启；仅影响前哨物品产量，不改变生产周期、技能需求、科技限制或配方筛选。
- Mod settings add yield multiplier sliders: one global multiplier plus per-outpost multipliers (farming, mining, hunting, fishing, ranch, sawmill, bloomery, tanning liquor workshop, logging camp, field kitchen, medical supply outpost, other production outposts), 10%–400%, default 100%, with a reset button.
- Final yield = global × outpost multiplier. A Harmony postfix on WD's Outpost_Production_Utils.GetEffectiveProductionOutputMultiplier keeps previews, tooltips and actual deliveries in sync; it stacks with WD's own global output multiplier and VOE balance. Changes apply immediately without restart; cycles, skill requirements, tech limits and option filtering are unchanged.
