# 武器熟练度分类映射 / Weapon Mastery Category Mapping

## 分类规则

- 11 类：OneHandedSword、TwoHandedSword、OneHandedAxe、TwoHandedAxe、OneHandedBlunt、TwoHandedBlunt、Spear、Polearm、Dagger、Other、Unarmed。
- 显式 DefName 映射优先于 ThingDef.IsMeleeWeapon，以支持同时具有投掷/远程与近战角色的混合武器。
- 未映射但属于近战武器的 Def 归入 Other。
- 未装备近战武器、以徒手攻击的 Pawn 使用 Unarmed。
- 未知 Mod 武器通过 Defs/Compatibility/<ModName>/ 下独立的 MeleeWeaponCategoryDef XML 扩展；不修改原版、CE、MO 或其他 Mod 的武器 Def。
- 当前已映射的武器列为可招架；徒手也可获得招架熟练度。未知近战武器在添加兼容映射前不获得武器招架熟练度收益。

## Vanilla / CE 环境基础映射

| 类别 | DefName |
|---|---|
| OneHandedSword | Gladius, Longsword, PlasteelLongsword, Monosword, Plasmasword |
| OneHandedBlunt | Club, Mace |
| TwoHandedBlunt | Zeushammer |
| Spear | Pila |
| Dagger | Knife, Shiv |

CE 1.7 当前上游源码不提供一套独立于原版/其他 Mod 的基础近战武器 Def 集合；CE 负责近战计算，武器分类读取实际装备武器的 DefName。

## Medieval Overhaul 1.7

来源仓库：ViralReaction/MedievalOverhaul  
来源分支：master  
来源提交：b511e106647c18ea47e75f0048e8cc87e0bf7483

来源 XML：
- 1.7/Defs/ThingDefs_Misc/Weapons/MeleeMedieval_Axes.xml
- 1.7/Defs/ThingDefs_Misc/Weapons/MeleeMedieval_Hammers.xml
- 1.7/Defs/ThingDefs_Misc/Weapons/MeleeMedieval_Maces.xml
- 1.7/Defs/ThingDefs_Misc/Weapons/MeleeMedieval_Spears.xml
- 1.7/Defs/ThingDefs_Misc/Weapons/MeleeMedieval_Swords.xml
- 1.7/Defs/ThingDefs_Misc/Weapons/MeleeMedieval_Named.xml

映射清单（52 个 DefName）：
- OneHandedSword：Falchion、ArmingSword、FencingSword、NobleSword、Longsword。
- TwoHandedSword：Greatsword、NamedGreatsword、NamedGreatsword1c、NamedGreatsword2c。
- OneHandedAxe：ButcherCleaver、Hatchet、Handaxe、FightingAxe。
- TwoHandedAxe：WoodcuttersAxe、Greataxe、Longaxe、NamedGreataxe。
- OneHandedBlunt：BlacksmithHammer、Pickaxe、MilitaryPick、Warhammer、Bludgeon、NomadMace、MorningStar、WingedMace、Goedendag。
- TwoHandedBlunt：TwoHandedMallet、TwoHandedHammer、TwoHandedMace、TwoHandedFlangedMace、NamedTwoHandedFlangedMace、NamedTwoHandedHammer、NamedTwoHandedHammer1c。
- Spear：MilitiaSpear、BoarSpear、FightingSpear。
- Polearm：Bardiche、Polehammer、Warfork、Spetum、Pitchfork、HookedBlade、Billhook、Pike、PikeAmboise、PikeSoren、PikeOswin、PikeHesse、Swordlance、Halberd、NamedHalberd、NamedHalberd1c。

手持方式分类是 MSC 的武器类别归属，不是 MO XML 中一个统一的 handedness 字段。若实测认为个别武器应归入另一类，只调整 MSC 自己的兼容 XML。

## 运行时验证状态

- DefName 清单来自上游 MO 1.7 XML。
- 当前分类 XML 已加入 MSC: Melee。
- 仍需在实际 RimWorld 1.7 + CE + MO 环境验证 Def 加载、实际装备分类、徒手归类和招架能力。
