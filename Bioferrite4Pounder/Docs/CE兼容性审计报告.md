# Combat Extended（CE）兼容性审计报告

- 审计对象：CE `17.8.0.0`（工坊 `2890901044`，packageId `CETeam.CombatExtended`，程序集 `Assemblies/CombatExtended.dll`）
- 配套环境：RimWorld `1.7.5028 rev893`（Waylith `.NET 10` 分支）、Anomaly DLC、MO `3219596926`（`1.7.0.0`）、TA Core（`3469863391`）与 TA Fire and Steel（`3469863838`）的 CE 子目录内容、Bioferrite Napalm（`3299064922`）
- 审计方法：ILSpy 反编译 `Assembly-CSharp.dll` 与 `CombatExtended.dll` 核对方法签名/可见性/执行流 + 真实 Mod 程序集编译（0 警告 0 错误）+ 真实游戏内运行测试验证。
- 结论：**兼容**。无 Harmony Patch、不覆写任何 CE 类、不修改 CE/MO/TA 文件；仅通过继承 `ProjectileCE`、覆写 `public virtual Impact(Thing)`、调用 CE 公开 API `GenExplosionCE.DoExplosion` / `CompAmmoUser` / `DamageDefExtensionCE` 实现。

---

## 1. Bioferrite Napalm（工坊 3299064922）为什么不能照搬

| 项 | Bioferrite Napalm 原实现 | 风险（若在 CE 下直接复用） | 本 Mod 的处理 |
|---|---|---|---|
| 弹丸类 | 原版 `Projectile_Explosive` + `Bioferrite_napalm`（100 伤害、0.8 穿甲） | 绕过 CE 的弹道/碰撞/`ProjectileCE` 体系；100 伤害不符合 4 磅炮“小范围爆燃、不秒杀”定位 | 继承 CE `ProjectileCE`，基础伤害 12、AP 0 |
| 持续燃烧介质 | CE 下可能生成 `IncendiaryFuel`（`FilthPrometheum`）或 `LiquidFuel` | `IncendiaryFuel` **无时间自毁**，且每 tick 强制补火（`1.75`），会永久残留、无限燃烧；`LiquidFuel` 只是 25 秒干燥的污渍、自身不点火不持续伤害 | 自研限时 `BioferriteBurnZone`（900 ticks 硬到期 `Destroy`）+ 原生地面火尺寸上限控制，存档完整 Scribe |
| 原版爆炸逻辑 | 原版 `Explosion` / `Projectile_Explosive.Impact` | CE 护甲与抑制逻辑走 `ExplosionCE` 更一致；原版爆炸对护甲结算不同 | 只调用 CE `GenExplosionCE.DoExplosion` 一次 |

---

## 2. `ProjectileCE` 弹丸审计与本 Mod `Impact` 覆写

- `ProjectileCE` 声明：`public abstract class ProjectileCE : ThingWithComps`（无抽象成员需要实现）。
- `public virtual void Launch(Thing launcher, Vector2 origin, float shotAngle, float shotRotation, float shotHeight = 0f, float shotSpeed = -1f, Thing equipment = null, float distance = -1f)`：本 Mod **不覆写飞行/弹道/碰撞**，因此不会触发旧版 `CheckForLegacyProjectile` 轨迹回退，CE 的真实飞行、旋转角计算、重力与 `TryCollideWith` 全部保留。
- `public virtual void Impact(Thing hitThing)`：由 `TryCollideWith` / `ImpactSomething` 虚调用。
- **为何不调 `base.Impact(hitThing)`**：CE 默认 `Impact` 内含按剩余动能缩放爆炸伤害与穿甲的逻辑（动能穿甲存在 `PressurePerDamage = 0.3f` 等换算，`basePen = Max(damAmount * 0.3, armorPenetration)`，无法直接得到“固定 12 伤害 + 0 穿甲”），且 `preExplosionSpawnThingDef` 在部分分支会重复生成。
- **本 Mod `Impact` 防护细节**：
  - 首行 `if (detonated || Destroyed) return; detonated = true; landed = true;`（`detonated` 经 `ExposeData` 写入存档），并在最后 `Destroy(DestroyMode.Vanish)`。实测连续调用两次 `Impact` 只爆炸一次、只产生 1 个燃烧区。
  - 不直接提前销毁弹丸再算 Instigator：`effectiveInstigator = (launcher != null && !launcher.Destroyed) ? launcher : this`，保证传给爆炸的 `instigator` 非空；`weaponDef` 也保证非空（回退到弹丸 `def`），避免 CE `GenExplosionCE.DoExplosion` 在 `explosionSound == null` 时报错并访问空对象（本 Mod 还配置了 `soundExplode = MortarIncendiary_Explode` 并带 `?? damageDef.soundExplosion` 兜底）。
  - `direction: null`（全向 360°）、`damageFalloff: false`、`applyDamageToExplosionCellsNeighbors: false`、`armorPenetration: 0f`、`damAmount = def.projectile.GetDamageAmount((Thing)null)`（=12）。
  - 1.7 版本注意：`ProjectileProperties.damageAmountBase` 是 **private 字段**（子类/外部直接访问编译不过），公开读取接口为 `GetDamageAmount(Thing weapon, ...)`（传 `(Thing)null` 明确消除重载歧义）。
  - 命中 Pawn 时将爆心对齐目标 `DrawPos`；非 Pawn 命中按 CE 惯例处理西/南边界减 0.5 修正并赋 `Position = center`（`Position` setter 安全维护 `thingGrid` / `coverGrid` / Region）。
  - 撞击局部抑制：仅做 `ApplySuppression(p, 0.5f)` 小范围去重抑制，不追加破片、不 spawn 其他伤害 Thing。

---

## 3. CE 伤害、护甲与 DamageDefExtensionCE 审计

- CE 补丁 `Patches/Core/DamageDefs/Damages_LocalInjury.xml` 通过 `PatchOperationAddModExtension` **只给 `Flame` 这一个 Def** 添加 `DamageDefExtensionCE`（`harmOnlyOutsideLayers=true`、`isAmbientDamage=true`、`canCauseWallFragmentation=false`）。
- **关键坑（已在实现中规避）**：RimWorld XML 继承解析发生在 Patch 执行**之前**，所以 `<DamageDef ParentName="Flame">` 不会自动继承到 Patch 后来添加的 `<modExtensions>`。若漏写，子 DamageDef 将丢失 `isAmbientDamage` 从而走错误的 CE 穿甲路径。本 Mod 在 `BF4P_BioferriteFlame` 与 `BF4P_BioferriteBurn` 中均**显式写出 `<modExtensions>`**。
- `ArmorUtilityCE.GetAfterArmorDamage` 早退条件：当 `armorCategory == null`，或既非 CE 弹丸/近战、又 `Weapon == null` 且 `Instigator == null` 时会跳过护甲。本 Mod 两条伤害路径均提供非空 `armorCategory = Heat`（继承 `Flame`）以及非空 `Instigator` 与 `weaponDef`，确保进入 CE 护甲结算。
- ambient 伤害结算特征：`isAmbientDamage` 忽略 `DamageInfo` 上传入的穿甲值，使用 `DamageDef.defaultArmorPenetration`（本 Mod 设为 `0`），结合 `Heat` 护甲（`ArmorRating_Heat`）计算减伤倍率；护甲减伤后为 0 时安全触发 deflected，后续 `DamageWorker_AddInjury.Apply` 对 `Amount <= 0` 直接返回不报错。
- 为什么 `BF4P_BioferriteBurn` 用 `workerClass = DamageWorker_AddInjury` 而不是 `DamageWorker_Flame`：
  - `DamageWorker_Flame.Apply` 会概率 `TryAttachFire` 给 Pawn 挂附带火；
  - 而 `ExplosionCE` 内部对 `def == DamageDefOf.Flame` 有额外的地火触发判断，自定义 `BF4P_BioferriteFlame` 不会重复触发那条判断（爆燃地火只由 `chanceToStartFire = 0.25` 控制）。
  - 第二阶段如果用 `DamageWorker_Flame` 每秒给 Pawn 挂火，会脱离燃烧区寿命控制持续扩大伤害，因此第二阶段明确用 `DamageWorker_AddInjury`（只造成 `Burn` 伤情伤害，不额外挂附带火），由 `BioferriteBurnZone` 严格控制 15 秒生命周期。
- 建筑与地形：Core `Flame` 继承 `Heat` armorCategory，`minDamageToFragment = 15`（大于基础伤害 12/4，因此不会把墙炸成破片），`canCauseWallFragmentation = false`；配合 `buildingDamageFactor = 0.5` 与 `scaleDamageToBuildingsBasedOnFlammability`（默认启用，乘以 `Max(0.05, Flammability)`），实测木材受损、花岗岩建筑与地形不受破坏。

---

## 4. CE 炮塔、装填与切弹机制审计（TA 四磅炮）

- TA 四磅炮真实 DefName（经 TA XML 与游戏内实测核对）：
  - 炮管 `TA_FourPounderCannon_Gun`（`ParentName="BaseTurretGun"`，`ammoSet = AmmoSet_4lbsCannon`、`magazineSize = 1`、`reloadTime = 6.9`，verb `CombatExtended.Verb_ShootCE`，CE 加载 `LoadFolders.xml` `<v1.7>` 中的 `1.6/CE` 目录）。
  - 炮座 `TA_FourPounderCannon_Turret`（`ParentName="TurretMannedBuildableBase"`，`<turretGunDef>TA_FourPounderCannon_Gun</turretGunDef>`）。
- **CE 17.8 炮塔类继承注意**：`TurretBase` 的 `thingClass` 为 `CombatExtended.Building_TurretGunCE`，而它**直接继承 `Building_Turret` 而非 `Building_TurretGun`**（其内部炮管属性名为 `public Thing Gun`）。对普通用户不影响（本 Mod 不修改炮塔类）；我们的游戏内自动化测试首轮因写成 `Building_TurretGun` 断言炮管为空，改用 `Building_TurretGunCE.Gun` 后实测验证通过。
- `CompAmmoUser`：
  - `SelectedAmmo` 是弹药选择属性，`CurrentAmmo` 是已装填弹药，`CurAmmoProjectile` 按 `Props.ammoSet.ammoTypes` 映射弹丸。
  - `LoadAmmo(Thing ammo = null, bool emptyMag = false)` 要求 `Holder` 或 `turret` 非空；在 `Building_TurretGunCE` 的 `InitGun()` 中已自动把 `compAmmo.turret = this` 并把 `AttackVerb` 的 `caster` 设为炮塔。
  - `LoadAmmo(ammoThing, true)` 将弹匣装为 1 发生物铁素燃烧弹，同时从传入弹药堆叠扣减 1 发（测试传入 5 发堆叠，装填后剩 4 发，非凭空复制）。
  - `Verb_ShootCE.Projectile` 在 `CompAmmo.CurrentAmmo != null` 时取 `CompAmmo.CurAmmoProjectile` → 切弹后 `AttackVerb` 的真实投射物就是 `Bullet_4lbsCannonBall_Bioferrite`。实测 `AttackVerb` 反射触发 `TryCastShot()` 返回 `true`，弹匣从 1 变为 0，场上出现真实飞行弹丸并在落点生成燃烧区。

---

## 5. `AmmoSet`、配方注入与工作台绑定审计

- TA 四磅炮使用 `AmmoSet_4lbsCannon`，CE 普通火炮使用 `AmmoSet_CannonBall`。本 Mod **只追加 `AmmoSet_4lbsCannon`**，实测后该组恰好 4 项，`AmmoSet_CannonBall` 仍为 CE 原有 4 项未被污染。
- 配方命名必须是 `"Make" + ammoDef.defName`（`MakeAmmo_4lbsCannonBall_Bioferrite`），这是 CE `AmmoInjector` 自动挂载配方的命名约定。
- 工作台挂载的真实规则（审计 `WorkGiver_DoBill` 与 `AmmoInjector` 源码结论）：
  - RimWorld 1.7 **不存在 `requiredGivers` 字段**（切勿写伪字段）；`WorkGiver_DoBill` 除自身 `fixedBillGiverDefs` 外，只看 `recipe.requiredGiverWorkType`（为 `null` 时不额外限制 workType）。
  - CE `AmmoInjector` 扫描弹药 `<tradeTags>` 中的 `CE_AutoEnableCrafting_<工作台DefName>` 标签，在 `ToggleRecipeOnBench` 中增删 `recipe.recipeUsers`；`CE_AutoEnableTrade` 控制可交易性。
  - 因此本 Mod 不写死静态 `<recipeUsers>`（保留空非空列表防止 `AmmoRecipeBase` 空引用），而是让 `tradeTags` 包含：
    - `CE_AutoEnableTrade`（继承 TA 原有）
    - `CE_AutoEnableCrafting_FueledSmithy`、`CE_AutoEnableCrafting_ElectricSmithy`（TA 原有标签；对应 workGiver 本身在 `fixedBillGiverDefs` 含这两个工作台）
    - `CE_AutoEnableCrafting_DankPyon_Anvil`、`CE_AutoEnableCrafting_DankPyon_Workbench`（MO 工作台）
  - `<tradeTags Inherit="False">` 显式写全 5 个标签，避免 XML 列表继承歧义丢失 TA 原有 3 个标签。
- MO 工作台真实性核对：
  - `DankPyon_Anvil`（`Building_WorkTable`，有 `ITab_Bills`）被 MO 的 `Add_Workgiver.xml` 补丁加入 Core `DoBillsMakeWeapons` 的 `fixedBillGiverDefs`，与 `FueledSmithy`/`ElectricSmithy` 同组（`Smithing` workType）。
  - `DankPyon_Workbench` 在 MO `DankPyon_DoBillsWorkbench`（`Crafting` workType）中绑定。
  - 实测重复调用 `AmmoInjector.Inject()` 后 `recipeUsers` 恰好 4 个工作台（不重复膨胀），并能在真实生成的 `DankPyon_Anvil` 建筑 `BillStack` 上成功添加本配方账单（`AddBill` 成功）。

---

## 6. 性能、存档与地图 Tick 审计

- 燃烧区 `TickerType = Normal`，继承 `Verse.Thing`，重写 `protected override void TickInterval(int delta)`（1.7 中 `Entity.TickInterval` 为 `protected virtual`；1 个区只在维护间隔 `15` ticks 检查地火、每 `60` ticks 执行一次伤害脉冲）。
- 无每 tick 全场扫描：只遍历缓存的圆形区域格（半径 3 共 29 格）内 `thingGrid` 列表，且复制到 `cellBuffer` 后再 `TakeDamage` 防止遍历中销毁 Thing 导致列表修改异常；按 `HashSet<Thing>` 做脉冲级去重。
- 重叠合并半径 `2` 格避免多门炮齐射刷出大量 Zone Thing；存档中完整保存 `expiryTick`、`ownedFireCells` 与计时器字段，读档后按绝对 `TicksGame` 判定到期。
- `BF4P_BioferriteBurnZone` 基于 `EtherealThingBase`：`drawerType = None`、`selectable = false`、`fillPercent = 0`、`pathCost = 0`、`passability = PassThroughOnly`（`EtherealThingBase` 本身不可碰撞阻挡），不会阻挡 Pawn 寻路或干扰弹丸碰撞（已在真实飞行 C6 测试中验证）。
