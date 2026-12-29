# DefName 与依赖清单

## 1. 本 Mod 新增 DefName 汇总

| 类别 | DefName | 关键字段/父类 | 中文标签 | 英文标签 |
|---|---|---|---|---|
| `ThingDef`（弹药，`CombatExtended.AmmoDef`） | `Ammo_4lbsCannonBall_Bioferrite` | `ParentName="Ammo_4lbsCannonBall_Base"`，`ammoClass=FireShell`，`cookOffProjectile=Bullet_4lbsCannonBall_Bioferrite` | 生物铁素燃烧弹 | Bioferrite Incendiary Shell |
| `ThingDef`（弹丸，`thingClass` 自定义） | `Bullet_4lbsCannonBall_Bioferrite` | `ParentName="Projectile_4lbsCannonBall_Base"`，`thingClass=Bioferrite4Pounder.BioferriteIncendiaryProjectile`，`ProjectilePropertiesCE` | 生物铁素燃烧弹 | bioferrite incendiary shell |
| `RecipeDef` | `MakeAmmo_4lbsCannonBall_Bioferrite` | `ParentName="AmmoRecipeBase"`，`workAmount=2600`，产物 5 发 | 制造四磅生物铁素燃烧弹 x5 | make 4-pounder bioferrite incendiary shells x5 |
| `DamageDef`（爆燃） | `BF4P_BioferriteFlame` | `ParentName="Flame"`，`defaultDamage=12`，`defaultArmorPenetration=0`，`DamageDefExtensionCE(isAmbientDamage=true)` | 生物铁素爆燃 | bioferrite incendiary blast |
| `DamageDef`（余燃） | `BF4P_BioferriteBurn` | `ParentName="Flame"`，`workerClass=DamageWorker_AddInjury`，`defaultDamage=4`，`defaultArmorPenetration=0` | 生物铁素余燃 | bioferrite lingering fire |
| `ThingDef`（燃烧区） | `BF4P_BioferriteBurnZone` | `ParentName="EtherealThingBase"`，`thingClass=Bioferrite4Pounder.BioferriteBurnZone`，`tickerType=Normal` | （不可选隐形控制器） | bioferrite burning zone |

C# 程序集：`Assemblies/Bioferrite4Pounder.dll`
- 命名空间：`Bioferrite4Pounder`
- 类：`BioferriteIncendiaryProjectile : CombatExtended.ProjectileCE`、`BioferriteBurnZone : Verse.Thing`
- 存档字段前缀：`BF4P_`（`BF4P_detonated`、`BF4P_expiryTick`、`BF4P_zoneRadius`、`BF4P_instigator`、`BF4P_weaponDef`、`BF4P_ownedFireCells`、`BF4P_nextPulseTick`、`BF4P_nextFireMaintenanceTick`）

## 2. 通过 Patch 修改的既有 Def

仅一个 XML Patch 文件 `Patches/AmmoSet_4lbsCannon.xml`（`PatchOperationAdd`）：

| 目标 DefName | 类型 | 修改内容 |
|---|---|---|
| `AmmoSet_4lbsCannon` | `CombatExtended.AmmoSetDef` | 在 `ammoTypes` 列表末尾追加 `<Ammo_4lbsCannonBall_Bioferrite>Bullet_4lbsCannonBall_Bioferrite</Ammo_4lbsCannonBall_Bioferrite>` |

未做任何 `Replace`/`Remove`/`SetValue` 操作，不触碰以下既有内容（均已在游戏内实测未变）：

- `Ammo_4lbsCannonBall_Round` → `Bullet_4lbsCannonBall_Round`（`ammoClass=CannonBall`，`MakeAmmo_4lbsCannonBall_Round`：Steel×22，work 2200，产量 5）
- `Ammo_4lbsCannonBall_Grape` → `Bullet_4lbsCannonBall_Grape`（`ammoClass=Grapeshot`，`MakeAmmo_4lbsCannonBall_Grape`：Steel×24，work 2400，产量 5）
- `Ammo_4lbsCannonBall_Canister` → `Bullet_4lbsCannonBall_Canister`（`ammoClass=BuckShot`，`MakeAmmo_4lbsCannonBall_Canister`：Steel×20，work 2200，产量 5）
- CE 通用 `AmmoSet_CannonBall`（保持 4 项：`Ammo_CannonBall_Round`、`Ammo_CannonBall_Bursting`、`Ammo_CannonBall_Incendiary`、`Ammo_CannonBall_Grape`）

## 3. 外部引用到的真实 DefName（均经源码/游戏实测核对）

| 用途 | DefName | 所属包 |
|---|---|---|
| XML 父类 | `Ammo_4lbsCannonBall_Base`、`Projectile_4lbsCannonBall_Base`、`AmmoRecipeBase`、`BaseTurretGun`（外部） | TA Core / TA Fire and Steel（经 CE/Core 链） |
| XML 父类 | `Flame` | Core |
| XML 父类 | `EtherealThingBase` | Core |
| 研究前置 | `CE_Gunpowder` | Combat Extended |
| 研究前置 | `DankPyon_Gunpowder` | Medieval Overhaul |
| 研究前置 | `BioferriteIgnition` | Anomaly（前置 `BioferriteShaping`、`PrecisionRifling`） |
| 配方材料 | `DankPyon_IronIngot` | Medieval Overhaul |
| 配方材料 | `DankPyon_Gunpowder` | Medieval Overhaul |
| 配方材料 | `Bioferrite` | Anomaly |
| 配方材料 | `DankPyon_Tar` | Medieval Overhaul |
| 工作台（`recipeUsers`） | `FueledSmithy`、`ElectricSmithy`（TA 原标签）、`DankPyon_Anvil`、`DankPyon_Workbench`（MO） | Core / TA / Medieval Overhaul |
| 爆炸音效 | `MortarIncendiary_Explode` | Core |
| 尾烟 Fleck | `Fleck_CEBlackpowderSmoke` | Combat Extended |
| 贴图 | `Things/Ammo/Cannon/BlackPowder/Roundshot`、`Things/Projectile/Cannon/Blackpowder/CannonBall` | Combat Extended |
| 测试用炮塔/炮管（非本 Mod 定义） | `TA_FourPounderCannon_Turret`、`TA_FourPounderCannon_Gun` | TA Fire and Steel（CE 子目录） |

## 4. 依赖清单（PackageId、版本与工坊 ID）

### Mod 硬依赖（写入 `About.xml` 的 `modDependencies` 与 `loadAfter`）

| Mod | PackageId | 实测版本 | Steam 工坊 ID |
|---|---|---|---|
| Harmony | `brrainz.harmony` | 3.0.5.0（支持 1.7） | 2009463077（本地为 `Mods/Harmony`） |
| RimWorld - Anomaly | `Ludeon.RimWorld.Anomaly` | 1.7.5028 | 官方 DLC（`Data/Anomaly`） |
| Combat Extended | `CETeam.CombatExtended` | 17.8.0.0 | 2890901044 |
| Medieval Overhaul | `DankPyon.Medieval.Overhaul` | 1.7.0.0 | 3219596926（1.7 维护版） |
| Tasty Armory - Core | `al9000.tastycore` | 本地工坊版（`LoadFolders` `<v1.7>` 映射至 `Common` + `1.6` + `1.6/CE`） | 3469863391 |
| Tasty Armory - Fire and Steel | `al9000.fireandsteel` | 本地工坊版（同上，四磅炮本体在此包） | 3469863838 |

### 传递依赖（由 Medieval Overhaul 要求，测试时已一并加载）

| Mod | PackageId | 实测版本 | Steam 工坊 ID |
|---|---|---|---|
| Vanilla Expanded Framework (VEF) | `OskarPotocki.VanillaFactionsExpanded.Core` | 1.7 支持版本 | 2023507013 |
| Processor Framework | `syrchalis.processor.framework` | 1.7 支持版本 | 3818640415 |

### 不依赖但已审计兼容的 Mod

- **Bioferrite Napalm**（工坊 `3299064922`，`EnTIG.Bioferritenapalm`）：本 Mod 不依赖它、也不修改它；仅借鉴燃烧物质思路，未复用其原版弹丸或 `IncendiaryFuel`（详见审计报告）。
- 官方其他 DLC（Royalty / Ideology / Biotech / Odyssey）：非硬依赖，本 Mod 未引用其专属 DefName。

## 5. 依赖声明说明

- `Anomaly` 依赖项未填 `steamWorkshopUrl`（官方 DLC 标准写法），其他 5 项依赖均填写了 `<displayName>` 与 `steam://url/CommunityFilePage/<id>`，游戏内启动无本 Mod 依赖格式警告。
- 本 Mod 无 `HarmonyLib` 引用、无 Harmony Patch 类，但将 `brrainz.harmony` 列为依赖，因为 CE、MO、TA 本身均依赖 Harmony，保持统一加载顺序。
