# Medieval Overhaul — 仅回收 1.5 v1.9

目标：RimWorld 1.5.4063 + Medieval Overhaul。

## v1.9 workAmount 修复
回收工作不再运行 MO 原 DoRecipeWork_Mend init/tick 逻辑。

回收配方：
- initAction 直接读取 job.RecipeDef.workAmount；
- workLeft 直接设为该值；
- tickAction 每游戏 Tick 精确减 1；
- 耐久、MaxHP、材料、Pawn 及工作台速度不影响时长；
- MO 修补配方仍完整沿用原逻辑。

Mod 在启动及回收任务开始时记录运行时 workAmount。

日志示例：
~~~text
[MO Recycle Only 1.5 v1.9] Runtime Allen_MO_RecycleWeapon.workAmount = 1000
[MO Recycle Only 1.5 v1.9] Recycle start: recipe=Allen_MO_RecycleWeapon, XML workAmount=1000, actual workLeft=1000, item=...
~~~

Mod Settings 也显示 Apparel / Armor / Weapon 当前加载的 workAmount，可立即确认所编辑 XML 是否为游戏实际加载文件。

Recipes_Recycle.xml 默认仍为：
~~~xml
<workAmount>5000</workAmount>
~~~
修改该值后重启 RimWorld；显示运行时值与实际 workLeft 必须匹配。

此前回收完成行为均保留：
- 允许满耐久物品；
- 消耗原物品；
- 生成返还材料；
- 绕过 MO hpHeal；
- 工作期间消耗 MO 修理工具燃料。

---

# Medieval Overhaul - Recycle Only 1.5 v1.9

Target: RimWorld 1.5.4063 + Medieval Overhaul.

## v1.9 workAmount fix
Recycle work no longer runs MO's original DoRecipeWork_Mend init/tick logic at all.

For recycle recipes:
- initAction reads job.RecipeDef.workAmount directly
- workLeft is set directly to that value
- tickAction subtracts exactly 1 per game tick
- durability, MaxHP, material, pawn work speed and bench work speed do not affect duration
- MO mending recipes still use the original MO logic unchanged

The mod now logs the runtime workAmount values at startup and again when a recycle job begins.

Example log:
[MO Recycle Only 1.5 v1.9] Runtime Allen_MO_RecycleWeapon.workAmount = 1000
[MO Recycle Only 1.5 v1.9] Recycle start: recipe=Allen_MO_RecycleWeapon, XML workAmount=1000, actual workLeft=1000, item=...

The Mod Settings page also shows the runtime workAmount currently loaded for Apparel / Armor / Weapon. This lets you immediately verify whether the XML file you edited is actually the one RimWorld loaded.

Default Recipes_Recycle.xml remains:
  <workAmount>5000</workAmount>

Change that XML value and restart RimWorld. The displayed runtime value and actual workLeft must match it.

All previous recycle completion behavior remains:
- full-durability items allowed
- original item is consumed
- returned materials are generated
- MO hpHeal is bypassed
- MO repair-tool fuel is consumed while working
