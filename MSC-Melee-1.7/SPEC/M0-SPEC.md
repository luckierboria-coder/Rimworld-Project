# 2026-12-16 approved amendment / 已批准修订
The shared [combat stamina specification](../docs/COMBAT-STAMINA-SPEC.md) supersedes all earlier fatigue-resource terminology, values, storage and module-separation rules in this document. All other approved mechanics remain unchanged.
战斗耐力统一规格优先于以下历史疲劳条款；其他已批准玩法不变。

# M0 功能规格 / M0 Functional Specification

状态：用户批准并冻结（2026-12-15）。任何变更必须由用户明确批准。

## 1. 项目范围与 MSC 体系 / Scope and MSC System

### 中文
- 目标：RimWorld 1.7，Combat Extended 必需，Medieval Overhaul 优先适配。
- MSC: Melee 是 MSC 统一体系中的近战模块，不依赖 Combat Stands；MSC: Range 是同体系的远程兄弟模块。两个模块保持独立安装，不建立未经批准的硬依赖。
- 仅人形 Pawn 适用姿态与武器熟练度。
- 所有姿态效果仅影响近战机制；远程战斗由其他 Mod 管理，MSC: Melee 不改变远程属性或远程疲劳。
- 不开发独立耐力系统。
- 所有有数值的参数都必须能在游戏内 Mod Settings 调整，不允许把平衡数值硬编码为不可配置项。

### English
- Target: RimWorld 1.7, Combat Extended required, Medieval Overhaul prioritized.
- MSC: Melee is the melee module in the unified MSC system and does not depend on Combat Stands; MSC: Range is its ranged sibling. The two modules remain independently installable and have no unapproved hard dependency.
- Stances and weapon mastery apply only to humanlike pawns.
- All stance effects are melee-only. Ranged combat is managed by another mod; MSC: Melee does not modify ranged stats or ranged fatigue.
- No separate stamina system.
- Every numeric parameter must be adjustable in in-game Mod Settings; balance values must not be hard-coded as non-configurable constants.

## 2. 五种姿态 / Five Stances

### 防御 Guard
- 提高近战招架能力。
- 提高近战闪避能力。
- 降低近战攻击速度。
- 降低近战攻击伤害。
- 不降低受到的伤害。
- 疲劳事件倍率：正常。

### 进攻 Offense
- 降低近战招架能力。
- 降低近战闪避能力。
- 提高近战攻击速度。
- 提高近战攻击伤害。
- 不提高暴击，不增加受到的伤害。
- 疲劳事件倍率：正常。
- 防御与进攻在招架、闪避、攻击速度、攻击伤害四项上互为反面；二者不改变承受伤害。

### 游击 Skirmish
- 侧重机动性，适合一打多。
- 提高闪避、移动速度和主动近战攻击速度。
- 降低招架与主动近战攻击伤害。
- 降低反击倾向/反击能力。
- 重型武器或重型护甲降低其姿态收益。
- 疲劳事件倍率高于正常。

### 反击 Counter
- 侧重招架与反击，适合一防多。
- 提高招架、反击触发概率和反击伤害。
- 降低闪避、移动速度和主动近战攻击速度。
- 提高反击倾向/反击能力。
- 疲劳事件倍率高于正常。
- 游击与反击按已批准的镜像关系设计：游击偏机动、闪避、主动攻击；反击偏招架、反击。共同属性方向相反。

### 大师 Master
- 提高近战命中能力。
- 提高暴击能力。
- 提高招架能力。
- 疲劳事件倍率：正常。
- 当开启大师姿态的 Pawn 通过近战行为造成一次 Pawn 击倒事件或击杀事件时，恢复可配置比例的最大疲劳值。
- 每次事件单独结算；不按目标 Pawn 去重；同一目标先被击倒、后被杀死可触发两次。
- 不区分目标阵营；友军、中立和敌对 Pawn 均可触发。
- 只有当前开启大师姿态的 Pawn 自己执行事件才触发恢复。

### English
#### Guard
- Increases melee parry and dodge.
- Reduces melee attack speed and melee damage.
- Does not reduce incoming damage.
- Uses the normal fatigue event multiplier.

#### Offense
- Reduces melee parry and dodge.
- Increases melee attack speed and melee damage.
- Does not increase critical chance or incoming damage.
- Uses the normal fatigue event multiplier.
- Guard and Offense are opposites for parry, dodge, attack speed, and attack damage; neither changes incoming damage.

#### Skirmish
- Mobility-focused, intended for fighting multiple opponents.
- Increases dodge, movement speed, and active melee attack speed.
- Reduces parry and active melee attack damage.
- Reduces counter/riposte tendency.
- Heavy weapons or heavy armor reduce its stance benefit.
- Uses a higher-than-normal fatigue event multiplier.

#### Counter
- Parry/counter-focused, intended for defending against multiple opponents.
- Increases parry, riposte trigger probability, and riposte damage.
- Reduces dodge, movement speed, and active melee attack speed.
- Increases counter/riposte tendency.
- Uses a higher-than-normal fatigue event multiplier.
- Skirmish and Counter follow the approved mirror relationship: Skirmish favors mobility, dodge, and proactive attacks; Counter favors parry and riposte. Shared attributes use opposite directions.

#### Master
- Increases melee hit accuracy, critical chance, and parry.
- Uses the normal fatigue event multiplier.
- When a Pawn with Master active personally causes a Pawn-down event or a kill event through melee, it restores a configurable percentage of maximum fatigue.
- Each event is counted separately; targets are not deduplicated. The same target being downed and later killed can trigger two recoveries.
- No faction restriction: friendly, neutral, and hostile Pawns can trigger the event.
- Only the Pawn currently using Master can trigger its own recovery.

## 3. 姿态状态与操作 / Stance State and Controls

### 中文
- 同一 Pawn 同时只能维持一种姿态。
- 无冷却机制；满足条件即可开启、关闭或直接切换。
- 切换姿态不产生额外疲劳。
- 玩家殖民者由玩家手动选择；通过 Ability Gizmo 操作：点击未启用姿态开启，点击当前姿态关闭，点击另一姿态直接切换。
- 玩家 Pawn 必须处于征召状态才能开启姿态；解除征召立即解除姿态。
- 非玩家 Pawn 无需征召；处于战斗状态时由 AI 管理姿态。
- Pawn 被击倒或失去意识时立即解除姿态。
- 不要求装备近战武器；任何装备状态均可开启。
- 切换为远程武器时保留姿态，但所有姿态效果对远程战斗无效；切回近战武器后近战效果恢复。
- 姿态与武器适配：所有武器均可使用所有姿态，通过可配置适配系数调整收益。
- 通过 Combat Stands 的 Ability Gizmo 呈现方式实现；图标复用须遵守资源授权要求。

### English
- A Pawn can maintain only one stance at a time.
- No cooldown. A stance can be activated, deactivated, or directly switched whenever its conditions are met.
- Switching stances adds no fatigue.
- Player colonists choose manually through Ability Gizmos: click an inactive stance to activate, click the active stance to deactivate, or click another stance to switch directly.
- A player Pawn must be drafted to activate a stance; undrafting immediately cancels it.
- Non-player Pawns do not need to be drafted; their stance is managed by AI while in combat.
- A downed or unconscious Pawn immediately loses its stance.
- No melee-weapon requirement; any equipment state may activate a stance.
- Switching to a ranged weapon preserves the stance, but stance effects do not affect ranged combat. Melee effects resume when a melee weapon is equipped again.
- Every weapon may use every stance; configurable weapon-fit coefficients scale the benefits.
- Use the Combat Stands Ability-Gizmo presentation pattern; icon reuse remains subject to asset permission.

## 4. 疲劳 / Fatigue

### 中文
- 疲劳不是按维持姿态的时间累积，而是由姿态维持期间的近战事件累积。
- 开启姿态时每发动一次近战攻击都增加疲劳，无论命中或落空。
- 开启姿态时每实际受到一次近战攻击命中都增加疲劳。
- 成功闪避或成功招架不增加受击疲劳。
- 自身发动远程攻击、受到远程攻击命中均不增加疲劳。
- 单纯维持姿态不会增加疲劳；疲劳仍随时间恢复，而且即使正在维持姿态也持续恢复。
- 不维持姿态时同样随时间恢复。
- 防御、进攻、大师的攻击/受击疲劳倍率为正常；游击、反击高于正常。
- 疲劳超过启动阈值时禁止开启新姿态或切换到另一新姿态；当前姿态可以继续维持。
- 疲劳达到最大值时立即自动解除当前姿态。
- 疲劳暂不直接降低基础近战能力，只用于姿态开启限制和满值解除（暂定，用户之后可修改）。
- 所有事件增量、姿态倍率、恢复速率、启动阈值和最大值均可配置。

### English
- Fatigue is event-based, not accumulated merely from the time spent maintaining a stance.
- While a stance is active, each initiated melee attack adds fatigue whether it hits or misses.
- While a stance is active, each actual received melee hit adds fatigue.
- Successful dodge or parry does not add received-hit fatigue.
- Ranged attacks initiated by the Pawn and ranged hits received do not add fatigue.
- Merely maintaining a stance does not increase fatigue. Fatigue continues to recover over time even while a stance is active.
- Fatigue also recovers over time when no stance is active.
- Guard, Offense, and Master use the normal attack/received-hit fatigue multipliers; Skirmish and Counter use higher multipliers.
- Above the activation threshold, a Pawn cannot start a new stance or switch to another stance; its current stance may remain active.
- Reaching the fatigue maximum immediately cancels the current stance.
- Fatigue does not directly reduce baseline melee capability for now; it only gates stance activation and cancels the stance at the cap (provisional and changeable by the user).
- Event increments, stance multipliers, recovery rate, activation threshold, and maximum are all configurable.

## 5. 技能解锁与训练器 / Skill Unlocks and Trainers

### 中文
- 格斗技能 6 级：解锁防御、进攻。
- 格斗技能 12 级：解锁游击、反击。
- 格斗技能 18 级：解锁大师。
- 技能降级低于门槛时失去对应姿态资格；通过训练器获得的姿态永久保留，不因降级丢失。
- 制作五种独立姿态训练器；一次性消耗品。
- 任何阵营的人形 Pawn 均可使用训练器，不受格斗技能等级限制；使用后永久解锁对应姿态；已掌握时不能重复使用。
- 不提供制造配方。
- 训练器仅有机会出现在特定稀有战斗类/武器类商人库存；每个符合条件的商人随机出现一种训练器类型。
- 战斗、军事、救援类任务可奖励训练器；每个任务随机出现一种类型，数量随任务难度变化。
- NPC 持有训练器时自动使用（普通实现规则，由开发者决定）。

### English
- Melee skill level 6 unlocks Guard and Offense.
- Melee skill level 12 unlocks Skirmish and Counter.
- Melee skill level 18 unlocks Master.
- Falling below the required skill level removes the skill-based unlock. A stance learned from a trainer remains permanently unlocked despite skill loss.
- Add five distinct stance trainers as one-use consumables.
- Humanlike Pawns of every faction may use trainers regardless of Melee skill; use permanently unlocks the stance, and an already learned stance cannot be learned again.
- No crafting recipes.
- Trainers may appear only in the stock of specific rare combat/weapon traders; each eligible trader randomly receives one trainer type.
- Battle, military, and rescue quests may reward trainers; each quest randomly receives one trainer type, with quantity scaled by quest difficulty.
- NPCs automatically use trainers they possess (implementation detail delegated to the developer).

## 6. NPC 姿态 AI / NPC Stance AI

### 中文
- 玩家殖民者手动控制；所有非玩家阵营人形 Pawn（盟友、中立、敌对等）由 AI 自动选择。
- Mod Settings 提供关闭 NPC 自动姿态的选项。
- NPC 可以根据战况动态切换姿态。
- 战况变化时重新评估；只有新姿态评分相对当前姿态高出可配置优势阈值才切换；不设置固定姿态冷却。
- 评估因素：敌我人数、自身与敌人的武器类型、自身与敌人的护甲、自身健康状况、疲劳、格斗技能、武器/姿态适配。
- AI 只选择已解锁姿态；NPC 解锁规则与玩家相同。
- 只有处于战斗状态的 NPC 运行姿态 AI；脱离战斗后停止评估并自动解除姿态。
- 性能硬性要求：不做每 Tick 全地图 Pawn 扫描；采用事件驱动、缓存和低频评估，控制每次评估成本。

### English
- Player colonists control stances manually. All non-player humanlike Pawns, including allies, neutrals, and hostiles, use AI.
- Mod Settings includes an option to disable NPC auto-stance.
- NPCs may dynamically switch stances as combat conditions change.
- Re-evaluate when battle conditions change. Switch only when the new stance score exceeds the current stance by a configurable advantage threshold; no fixed stance cooldown.
- Evaluation factors: local ally/enemy counts, own and enemy weapon types, own and enemy armor, own health, fatigue, Melee skill, and weapon/stance fit.
- AI may choose only unlocked stances; NPC unlock rules match player rules.
- Stance AI runs only for NPCs in combat. When combat ends, evaluation stops and the stance is automatically cancelled.
- Performance is a hard requirement: no every-tick full-map Pawn scan; use events, caching, and low-frequency evaluation with bounded per-evaluation cost.

## 7. 武器熟练度 / Weapon Mastery

### 中文
- 与姿态完全独立：姿态选择不增加熟练度经验；熟练度不决定姿态解锁。
- 仅人形 Pawn 适用；每个 Pawn 独立记录，不共享。
- 11 类：单手剑、双手剑、单手斧、双手斧、单手锤、双手锤、长矛、长柄武器、匕首、其他、徒手。
- 每类 1–10 级；所有类别初始基准为 1 级；不随时间衰退；10 级封顶且不再获得经验。
- 自然生成 Pawn 的初始熟练度按其格斗技能随机生成一项主修类别；优先使用生成时携带的近战武器类别。格斗技能越高，主修类别的初始熟练度越高。所有阵营，包括玩家殖民者，均适用。
- 对应类别的近战攻击命中获得正常经验；落空获得较少经验；成功招架获得少量经验。
- 熟练度影响近战命中、攻击速度/攻击冷却，以及武器具备招架能力时的招架能力；徒手熟练度也影响徒手命中、攻击速度和招架。
- 不直接增加武器伤害或护甲穿透。
- 显示在 Pawn 信息卡 Skills 页面新增的武器熟练度区域；当前装备武器类别的熟练度也显示在武器信息/提示中。
- 分类数据只存在 MSC: Melee 自己的 XML/Defs 中：显式 DefName 映射，内置原版、CE、MO 分类；其他 Mod 可通过独立兼容 XML 扩展；未识别近战武器归入“其他”；徒手是独立类别。
- 严禁向原版、CE、MO 或其他 Mod 的 Def 注入分类字段或修改其底层 Def。
- 所有经验值、成长曲线、等级影响和 NPC 初始随机分布均可配置。

### English
- Fully independent from stances: stance use grants no mastery XP, and mastery does not unlock stances.
- Humanlike Pawns only; each Pawn has its own mastery data.
- Eleven categories: one-handed sword, two-handed sword, one-handed axe, two-handed axe, one-handed blunt, two-handed blunt, spear, polearm, dagger, other, and unarmed.
- Each category ranges from level 1 to 10. Baseline starting level is 1; mastery does not decay; level 10 is capped and grants no further XP.
- Naturally generated Pawns receive a random primary weapon specialization based on Melee skill, prioritizing the category of their generated starting melee weapon. Higher Melee skill produces higher starting mastery in the primary category. This applies to all factions, including player colonists.
- A hit with the corresponding melee weapon category grants normal XP; a miss grants less; a successful parry grants a small amount.
- Mastery affects melee hit accuracy, attack speed/cooldown, and parry when the weapon supports parrying. Unarmed mastery affects unarmed hit accuracy, attack speed, and parry as well.
- Mastery does not directly increase weapon damage or armor penetration.
- Display mastery in a new Weapon Mastery section on the Pawn Skills page; show the equipped weapon category's mastery in weapon information/tooltips.
- Classification data exists only in MSC: Melee-owned XML/Defs: explicit DefName mappings, built-in vanilla/CE/MO mappings, and separate compatibility XML for other mods. Unknown melee weapons fall back to Other; Unarmed is separate.
- Never inject classification fields into or modify the underlying Defs of vanilla, CE, MO, or other mods.
- XP values, growth curves, level effects, and NPC starting distributions are configurable.

## 8. Mod Settings 数值清单 / Numeric Settings

### 中文
所有数值均须进入 Mod Settings，至少包括：
- 五种姿态的每项属性修正和武器适配系数。
- 疲劳最大值、启动阈值、攻击疲劳、受击疲劳、姿态倍率、时间恢复速率、大师事件恢复比例。
- 格斗技能解锁等级。
- 训练器商人出现概率、库存数量、价格、任务奖励概率与数量分级。
- NPC AI 评估间隔/触发参数、姿态评分权重、切换优势阈值。
- 武器熟练度经验增量、命中/落空/招架经验比例、等级经验曲线、等级属性收益、生成 Pawn 初始专精随机区间。
- 任何新增数值参数。

### English
All numeric values must be exposed in Mod Settings, including at minimum:
- Every stat modifier and weapon-fit coefficient for all five stances.
- Fatigue maximum, activation threshold, attack fatigue, received-hit fatigue, stance multipliers, time recovery rate, and Master event-recovery percentage.
- Melee-skill unlock thresholds.
- Trainer trader chance, stock count, price, quest reward chance, and quantity tiers.
- NPC AI evaluation intervals/triggers, stance score weights, and switch-advantage threshold.
- Weapon-mastery XP increments, hit/miss/parry XP ratios, level XP curve, per-level stat effects, and generated-Pawn specialization ranges.
- Any numeric parameter added during implementation.

## 9. 存档与验收 / Saves and Acceptance

### 中文
- 支持在现有存档中加入 MSC: Melee；Pawn 姿态、疲劳、训练器解锁和熟练度数据必须正确保存/读取。
- 测试矩阵见 Tests/M0-ACCEPTANCE.md。
- 只有编译、自动测试和真实游戏验证分别通过后，才能分别标记对应状态；不得用编译通过代替游戏内验收。

### English
- MSC: Melee must be addable to existing saves. Pawn stance, fatigue, trainer unlocks, and mastery data must save/load correctly.
- See Tests/M0-ACCEPTANCE.md for the acceptance matrix.
- Compilation, automated tests, and actual in-game validation must be tracked separately; compilation must never be presented as in-game acceptance.
