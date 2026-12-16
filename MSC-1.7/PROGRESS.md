# MSC 开发进度 / Progress

## 中文
- 2026-12-16：用户批准从三个安装包合并成一个 MSC Mod。权威路径 MSC-1.7/，分支 agent/gpt62/msc-unified-20261216，PR #88。集成基线 b2ebd15e21938d0664ed3f07371bfa82d6b7c5ca 的两个模块 CI 49681844213、49681844226 均成功。
- 本次迁移保留全部功能源码、分类 XML、历史规格/审计/测试文档；单项目 MSC.csproj、单 DLL MSC.dll、单 Package ID allen.msc，统一设置页签（耐力、近战、远程）。旧三项目安装目录及旧 CI 在当前分支移除，历史仍可从原提交恢复。唯一 Core 耐力存档保留现有 Scribe key；旧原型设置及包 ID 迁移未实现。
- 现有近战逻辑与远程框架保留；增加销毁 Pawn 时共用耐力/远程状态清理。尚未确认统一构建结果。远程 CE Hook、实际姿态及 AI、近战训练器/奖励、图标与双语游戏本地化、真实游戏/性能/存档验证未完成。跨模块姿态互斥未冻结。
- 下一步：统一 CI；远程事件和近战训练器。

## English
- 2026-12-16: User approved merging three install packages into one MSC mod. Authoritative path MSC-1.7/, branch agent/gpt62/msc-unified-20261216, PR #88. Both module CI runs 49681844213 and 49681844226 passed at integration baseline b2ebd15e21938d0664ed3f07371bfa82d6b7c5ca.
- This migration retains functional sources, classification XML and historical specs/audits/tests; single MSC.csproj, MSC.dll, package ID allen.msc, and one settings page with stamina/melee/range tabs. Old install directories and CI are removed on this branch; history remains recoverable from prior commits. The existing sole Core stamina Scribe key is retained; old prototype settings/package-ID migration not implemented.
- Existing melee logic and ranged framework retained; shared stamina and ranged state cleanup on Pawn destruction added. Unified build not yet confirmed. Range CE hooks, actual stances and AI, melee trainers/rewards, art and bilingual in-game localization, runtime/performance/save tests remain outstanding. Cross-module stance exclusivity remains unfrozen.
- Next: unified CI, then ranged events and melee trainers.

## 2026-12-16 — 全战斗事件耐力 / All combat events stamina
中文：用户确认所有攻击及实际受击均扣耐力，无姿态时采用基础倍率 1；整个 MSC 必须兼容 CE。移除近战/远程姿态扣费门槛。基于 CE Development bc7503827000a336c1aaec6016ef865cf34bfc6b 的源码，新增远程成功发射、BulletCE 碰撞及 ExplosionCE 爆炸事件接入初稿；每次发射只计一次，不按弹丸数量计攻击。爆炸对同一目标按一次爆炸计。特殊 Verb、盾牌拦截及附加伤害去重、实际运行尚待验证。修正统一 CI 49682317950 发现的两份分类 XML 结束标签错误；此前该 CI 在 XML 阶段失败，尚未编译。新提交需重新验证。

English: User confirmed every attack and actual received hit costs stamina, with baseline multiplier 1 when no stance is active; CE compatibility is mandatory for all MSC. Removed stance gates from melee/ranged spending. Added preliminary CE ranged successful launch, BulletCE impact and ExplosionCE event hooks based on Development bc7503827000a336c1aaec6016ef865cf34bfc6b; one attack per launch call, not per pellet. One blast debit per target per explosion. Special verbs, shield interception, secondary damage deduplication and runtime behavior remain to be verified. Fixed mismatched XML closing tags in both classification files found by unified CI 49682317950, which failed before compilation. New commit requires validation.


## 2026-12-16 — 独立耐力与差异化消耗 / Independent stamina and differentiated costs
中文：前一提交 92f95196b6c59d99be7bd26181097c8f2f7d4a22 的统一 CI 49683210930 成功。按用户确认，四类成本独立，任何攻击/实际受击均扣费；启用姿态只提高成本。Core 统一计算倍率，避免近远程交叉事件重复扣费。暂定双姿态取较高倍率一次；数值默认见 docs/ALL-COMBAT-STAMINA.md。当前实现待新 CI 与 CE 游戏内实测，特别是特殊攻击、盾牌及命中去重。旧原型设置若保留历史自定义值，仍按其设置及新下限执行。
English: Unified CI 49683210930 succeeded at previous commit 92f95196b6c59d99be7bd26181097c8f2f7d4a22. User confirmed four independent costs, spending for all attacks/actual received hits, and stance activation only increasing expenditure. Core centralizes multiplier calculation. For simultaneous stances provisionally use the higher multiplier once; defaults are in docs/ALL-COMBAT-STAMINA.md. New changes require CI and CE runtime verification, notably special attacks, shields, and hit deduplication. Previously customized settings remain subject to the new minimums.

## 2026-12-16 — 武器相关耐力 / Weapon-dependent stamina
中文：上一提交 1a1f3f5499e337934e00a3c2711f7fc4c02cb7c3 的 CI 49684475638 成功。按用户批准增加动态武器/弹药成本模型、按首个入射 DamageInfo 结算的近战/弹丸受击、独立权重/参考值/上下限和来源倍率设置。见 docs/WEAPON-STAMINA.md。当前新提交待 CI、真实 CE+MO 测试；特殊 Hediff 反击和特殊 Verb、盾牌拦截、附加伤害、实际数值仍需审计。
English: Prior CI 49684475638 succeeded at 1a1f3f5499e337934e00a3c2711f7fc4c02cb7c3. Added user-approved dynamic weapon/ammo cost model, first incoming DamageInfo accounting for melee/projectile hits, adjustable weights/references/bounds and source overrides. See docs/WEAPON-STAMINA.md. New commit requires CI and real CE+MO validation; special Hediff ripostes/verbs, shield interception, secondary damage and actual values still need audit.

中文：耐力设置页已增加全部武器模型权重、参考值、上下限以及输入实际 ThingDef DefName 后独立调整/重置来源倍率的界面。徒手时排除 Pawn 自身作为武器质量。CI 仍未完成。
English: Stamina settings now expose all weapon-model weights, references, bounds, and exact loaded ThingDef source multiplier editing/reset. Exclude the Pawn itself from unarmed weapon mass. CI is pending.

## 2026-12-16 — 五远程姿态 / Five ranged stances
中文：用户批准精确、速射、游射、固守、大师。新增五个 Def、可调解锁与属性、CE 瞄准/准备/晃动 getter、移动修正、玩家 Gizmo、状态取消及大师命中事件恢复初稿。修复上一 CI 49686158435 的 DamageArmorCategoryDefOf.Blunt 编译错误（按 DefName 区分）。远程 NPC AI、额外 AimedShot 瞄准阶段、特殊 Verb、实际游戏兼容及事件去重仍需验证。默认值及暂定技术决策见 docs/RANGED-STANCES.md。
English: Added five approved ranged stance Defs, configurable unlocks/effects, CE accuracy/warmup/sway hooks, movement modifier, player Gizmos, cancellation and preliminary Master impact recovery. Fixed CI 49686158435's missing DamageArmorCategoryDefOf.Blunt using DefName. Ranged NPC AI, extra AimedShot aim phase, special verbs, runtime compatibility and event dedup remain outstanding. Defaults and provisional technical decisions documented in docs/RANGED-STANCES.md.

## 2026-12-16 — 远程 NPC AI / Ranged NPC AI
- 上一提交 51eae5aca808aa31b2b4324522915ce5f56e53fc CI 49687944891 成功。新增共用 NPC AI 调度下的远程姿态评分、武器/攻击工作分流、共用开关和切换阈值；远程专用评分权重及参考值进入 Mod Settings。无新增全图扫描。NPC 自动策略仅维护当前战斗类型的姿态，玩家跨类型互斥规则仍未决定。修正近战熟练度收益被错误地绑定到开启姿态的问题，并在持远程武器时禁用近战移速修正。详见 docs/NPC-STANCE-AI.md。新 CI、游戏内兼容及性能待验证。训练器、奖励与完整本地化/贴图未完成。
- Prior CI 49687944891 succeeded at 51eae5aca808aa31b2b4324522915ce5f56e53fc. Added ranged stance scoring using the shared NPC scheduler, weapon/job dispatch, common toggle and switch threshold; adjustable ranged scoring weights/references. No new whole-map scan. NPC auto policy maintains the current combat-type stance only; player cross-type exclusivity remains undecided. Fixed mastery benefits incorrectly requiring an active melee stance and gated melee movement modifiers while holding a ranged weapon. See docs/NPC-STANCE-AI.md. New CI, runtime compatibility and performance pending. Trainers/rewards, full localization and icons outstanding.

## 2026-12-16 — N/M、永久解锁、RimHUD、轻量化
上一阶段 NPC AI 提交 29205c9 的 CI 49688712546 成功。按最新用户需求增加独立 N/M（10/30）及减速倍率（0.5）；复用 CE/原版 Verb 入口阻断攻击，近战反击单独门控。共十种姿态永久技能解锁位，技能变动/SpawnSetup/查询事件记录。熟练度经验、初始专精、属性/UI/AI收益停用，源码与记录框架保留；移除训练器/奖励设置。可选 RimHUD API v1 小部件及条件加载 Def；复用耐力记录对象。新 CI、实机 RimHUD、特殊攻击及 CE+MO 高负载性能仍待验证。详细限制见 docs/STAMINA-UNLOCK-PERFORMANCE.md。
Prior NPC AI CI 49688712546 passed at 29205c9. Added independent N/M exhaustion gates and configurable slowdown; permanent skill unlock masks; dormant mastery framework, trainer/reward cancellation; optional RimHUD API v1 widget and conditional Def; reuses stamina records. New CI, runtime RimHUD, special attacks and CE+MO performance still need validation. See latest amendment.

- 性能补充：N/M 与熟练度停用的中间提交 f3109dd04fa13d5dbac1d59a5d8b8c96e2e04136 CI 49692880766 成功。新增原版攻击 Verb 选择门控、一次性发现已加载武器的自定义 Verb 覆盖、GameComponent 实例缓存，避免高频重复查找。最终提交 CI 未确认，真实游戏测试仍待完成。


- 本轮核对：最新功能提交 998c726b0557cf41a07a3e980c7880267ce619e9 的 GitHub Actions run 49693207665 已成功。核对源码确认 N/M、永久解锁、熟练度停用、RimHUD 可选兼容均已存在；更新路线图移除废止事项。未执行游戏内或压力测试。
- Review: GitHub Actions run 49693207665 succeeded at feature commit 998c726b0557cf41a07a3e980c7880267ce619e9. Source review confirms the requested N/M gates, permanent unlocks, dormant mastery and optional RimHUD integration. Removed superseded roadmap items. No in-game or stress testing performed.


## 2026-12-16 — 镜像修正、额外瞄准、性能 / Mirror correction, extra aim, performance
- 近战防御/进攻、游击/反击的基础属性与耐力倍率改为联动设置，偏移取负、倍率以1为中心镜像。游击与反击均不修改攻击伤害（含反击伤害）；反击触发概率改为对 CE 原生比较结果施加 ±0.10 偏移。保留原有独立武器姿态适配及游击重装折减，因此装备修正后实际效果可能不完全镜像。旧自定义反面设置不再生效，以防御/游击为准。远程额外 AimedShot 准备时间通过 CE 原生 BurstWarmupTicksLeft 调整一次。熟练度空列表改为按需创建；已有 Pawn 状态中缓存同 Tick 护甲质量，复用 AI 与姿态属性查询。没有新增全图扫描。CI 与游戏内验证待完成。
- Linked melee pair settings (offset negation, factors mirrored around 1, paired stamina costs). Skirmish/Counter no longer alter damage including riposte damage; mirrored ±0.10 offset on CE's native defender riposte roll. Retain independent weapon fit and Skirmish heavy-gear reduction, so actual fitted effects may differ. Prior customized opposite-side settings are superseded by Guard/Skirmish. Additional CE aiming phase scaled once via native BurstWarmupTicksLeft. Lazy dormant mastery lists; reuse same-tick armor mass in existing pawn state. No new full-map scan; CI and runtime pending.


## 2026-12-16 — CE 特殊发射路径审计 / Special CE launch path audit
- 先前提交 83c90d2280bc7ae05195e72c7adf4af41fdf37a1 CI 49698847978 已成功。审核 CE Development bc7503827000a336c1aaec6016ef865cf34bfc6b：手榴弹 TryCastShot 不调用基类；跨地图迫击炮路径亦绕过基类。新增两者及已有一次性武器 Def 扫描中发现的 CE 派生发射 Verb 覆盖；线程局部结构体范围合并基类/派生调用，只对成功发射扣一次，发射前捕获实际武器/弹药以兼顾一次性武器消耗。远程攻击可应用弹丸 DefName 倍率，爆炸受击使用可获得的原生 projectile Def；盾反类型与 CE Apparel_Shield 对齐。核实 RimHUD main CustomWidgetDef API v1 的签名及字段，增加可选加载顺序，修正 About 过时的熟练度描述。CI/真实游戏尚待验证。未宣称非 CE 继承的任意直接伤害、特殊 Hediff 反击、爆炸合并/存档、第三方自定义发射语义全覆盖。
- Prior CI 49698847978 passed. CE source audit found grenade and global mortar launch overrides bypass the base. Scoped single-charge launch accounting now includes them and discovered CE-derived weapon overrides; pre-shot snapshot protects single-use equipment/ammo. Optional projectile factor on outgoing attacks, native explosive projectile identity, exact shield type, optional RimHUD load order and metadata cleanup. New CI and runtime still pending. Arbitrary non-CE direct-damage paths, special Hediff ripostes, explosion merging/saves and third-party custom semantics remain unverified.

- CI 49699296787 failed: Apparel_Shield is a CE-defined class rather than a vanilla reference. Switched to cached CE type lookup (CombatExtended.Apparel_Shield), preserving exact shield identification without adding CE compile dependency. New CI pending.

## UI and localization / 界面及本地化
- Added English and Simplified Chinese keyed resources for stance labels/descriptions, stamina HUD, activation errors, numeric settings and AI/weapon-fit settings. Ranged Def labels have Chinese DefInjected translations. Gizmos distinguish melee/ranged and show active/disabled status; low stamina disables inactive stance commands, active stance can always be toggled off. Cache original game fallback icon and static melee stance list; no combat-time art loading. RimHUD optional translation is conditional. Real UI layout/translation loading and final art remain untested. No third-party textures copied without permission.
- 增加中英 Keyed 资源、远程 DefInjected 翻译及可选 RimHUD 翻译；姿态命令区分近/远程，显示激活状态，耐力不足时禁用未启用命令但保留关闭功能。原版临时图标与近战列表缓存。未复制未获授权的第三方贴图。真实 UI、语言加载及正式图标仍待验证。


## 2026-12-16 — 回归测试与安装候选包 / Regression tests and install candidate
上一版本 e6fbf8d7c96a7135e8c6f7e898d40ece638c4559 本地化 CI 49699963771 成功。提取生产耐力策略纯函数 StaminaMath，新增同源码28项策略边界检查（以实际运行输出为准），CI 增加双语键集合校验及仅包含必要文件的单 DLL 测试候选 ZIP。CE 特殊 Hediff 反击添加可选原版方法 Hook：反击扣攻击者耐力，实际 DamageInfo 才扣受击耐力；无法识别签名则警告，非伤害 Hediff 是否属于受击仍不擅自推断。当前新 CI 尚待确认；不代表实机兼容。测试计划见 docs/TEST-PLAN.md。正式图标仍为原版临时图标。
Prior localization CI 49699963771 passed at e6fbf8d7c96a7135e8c6f7e898d40ece638c4559. Extracted production StaminaMath policy, added linked-source regression checks, bilingual key parity and single-DLL install candidate ZIP to CI. Optional native Hediff riposte hook charges attacker and charges victim only for actual DamageInfo; warns on unavailable signature, does not infer non-damage Hediff hit semantics. New CI pending; no runtime compatibility claim. See docs/TEST-PLAN.md. Native temporary icon remains.


## 2026-12-16 — Alpha 测试候选构建通过 / Alpha candidate build passed
- 源码 cbb75a71d6b700691f48c9ee6dc36004c3d2e1a2，GitHub Actions run 49700326374（job 153095793220）成功；28/28 生产策略检查通过，XML、双语键集合检查通过，编译 0 警告、0 错误。已下载 artifact 16954038783 并检查内部 ZIP CRC、单 MSC.dll、About、Defs、Languages、Compatibility 和 LoadFolders。内层安装 ZIP SHA-256：304268a28bda4b1def2e1a6c47f09cf254c896720edde7f5ce6ae647e95cf285。可交用户私下实机测试；未发布正式版本。实际 Harmony Hook、CE/MO 兼容、RimHUD、存档及性能仍未验证。
- Source cbb75a71d6b700691f48c9ee6dc36004c3d2e1a2, Actions run 49700326374 (job 153095793220) succeeded: 28/28 production policy checks, XML and bilingual key parity passed, 0 build warnings and errors. Downloaded artifact 16954038783 and checked inner ZIP CRC, single MSC.dll and required folders/files. Inner install ZIP SHA-256: 304268a28bda4b1def2e1a6c47f09cf254c896720edde7f5ce6ae647e95cf285. Ready for private user runtime testing, not a formal release. Real Harmony hooks, CE/MO compatibility, RimHUD, saves and performance remain unverified.


## 2026-12-16 — 原版健康栏战斗耐力 / Native health overview stamina
用户要求在 Pawn 健康概览生育能力下方显示战斗耐力，并保留 RimHUD。实现为原版 HealthCardUtility.DrawOverviewTab 返回布局游标后的独立一行（优先于普通 postfix）；复用已有耐力条、颜色、数值和阈值提示，所有存活 Humanlike 均适用；原版健康页增加 28px 预留空间。没有新增 Hediff、CapacityDef、保存字段、Tick 或全图扫描。参考公开 Mod AutoExtractGenes 的 HealthCardUtilityPatches.cs 接口用法，未反编译游戏。实际 1.7.4984/4985 的生育能力行顺序、其他健康 UI Mod 覆盖以及最终布局尚待实机验证；若接口缺失则警告，不影响核心。新 CI 待验证。
User requests stamina immediately below fertility in the Pawn health overview, while keeping RimHUD. Implemented a separate row appended at the native HealthCardUtility.DrawOverviewTab layout cursor (early postfix), sharing the existing bar, colors, values and threshold tooltip for all living humanlikes. Reserve 28px in the native health inspect tab. No new Hediff, CapacityDef, save field, tick or map scan. Public AutoExtractGenes HealthCardUtilityPatches.cs confirms the UI hook pattern; no game decompilation. Actual fertility ordering on 1.7.4984/4985 and other health UI mods/layout require runtime verification; missing hooks warn without affecting the core. New CI pending.

- 用户修订：原版健康概览战斗耐力仅显示整数百分比（当前值/可调上限），不绘制进度条，采用普通文字；RimHUD 原有彩色条不变。只改 UI，不改耐力计算。CI 与实际布局待验证。
- User amendment: native health overview displays plain whole-percent stamina (current/configurable maximum), no bar. Existing colored RimHUD bar unchanged. UI only; CI and real layout pending.

- 用户要求健康概览耐力百分比沿用原版健康能力文字配色。启动时尝试绑定 HealthCardUtility.GetEfficiencyLabel 的原生颜色接口，使用 Moving 作为能力颜色参考，保留整数百分比文字；不使用 MSC 自定义阈值配色，不新增 Hediff。签名不匹配时回退普通白字并提示日志；RimHUD 不变。实际签名和颜色显示待游戏验证。
- User requested native capacity text colors for the health stamina percentage. Bind the native GetEfficiencyLabel palette once, with Moving as the capacity reference; retain integer percentage text, no MSC-specific threshold colors or Hediff. Fall back to white and log a warning if the API signature is unavailable. RimHUD unchanged; runtime signature and appearance unverified.


## 2026-12-16 — 用户审查修订第一批 / Review amendments batch 1
- 完成中文架势改名、全局单一架势切换及旧双架势回退（保留近战）、CE 闪避和招架资格门控及动作成功后扣费、近战攻击与受击延后扣费、近战大师恢复延后、发射时大师标记（CE 普通弹丸、爆炸及 Scribe）和近战攻击实际 Verb 武器适配。CE 复合招架/反击按一次原生判定进入，两项费用各自结算，不复制 CE 随机判定。原版没有相应 CE 接口则记录警告；跨地图旅行炮弹、碎片、特殊派生弹丸、合并爆炸、反击冷却及动作间嵌套仍有待核对。NPC 动态节省、评分及护甲调整下一批。CI 未验证。
- Chinese stance naming, global single stance with legacy melee precedence, CE dodge/parry gate and post-action charges, deferred melee attack/received costs and Master recovery, launch-time Master tagging for ordinary CE projectiles/explosions with Scribe, actual melee Verb weapon fit. Native composite parry/riposte is one CE decision, separate costs; no duplicate random rolls. Missing hooks log warnings. World-travel shell, fragments, custom projectile overrides, merged explosions, riposte cooldown and nested action paths need audit. NPC conservation/dynamic scoring/armor changes next batch. CI pending.


## 用户审查修订第二批 / Review amendments batch 2
NPC 统一保留耐力与恢复滞回，主动关闭架势；保持错峰局部抽样，仅战况签名发生有效变化时重新评分，新增变化精度及评分混合参数。近远程均在计数及人数上限之前排除中立，敌方护甲评分使用 CE AverageSharpArmor，装备质量仅作为机动性因素；CE 接口缺失不自行计算防护。原版健康栏沿用已实现的百分比及原版颜色接口，实际验证由用户进行。新 CI 待验证；动态采样不是全事件驱动，尚未完成所有特殊 CE 路径。
NPCs conserve stamina with reserve/resume hysteresis; bounded staggered sampling, rescoring only on meaningful snapshot changes; configurable change precision and score mixes. Neutrals excluded before counting/scan limit. Enemy protection uses CE AverageSharpArmor, mass remains a mobility factor; missing CE stat left neutral. Existing native health percentage/palette retained, user performs runtime tests. CI pending; dynamic sampling is not a fully event-driven architecture, exceptional CE paths still need audit.


## 用户审查修订第三批 / Review amendments batch 3
首批 CI 49754049073 通过，第二批 CI 49754302233 已完成编译、28 项数学策略测试和打包步骤。新增独立格挡、招架、闪避、反击基础成本；原版 CE 复合招架先预判扣费后的耐力是否仍达到 N，再允许反击，费用均于各动作完成后支付。若 CE 调用方已选中反击分支，阻止反击可能仍显示 CE 反击战报文字。近战普通攻击只在原方法实际执行后扣费，修正嵌套上下文。远程大师记录补充原生 TravelingShell/TravelingRaycast 生命周期，爆炸归属验证 instigator；同一爆炸上下文不额外作为直接弹丸受击收费。降低 Pawn.Tick 入口的设置查询和动态评估步长查询，旧双架势在读取时清理；原版健康栏配色异常仅回退一次。新 CI 待验证。游戏实测由用户执行；特殊 CE 派生接口、碎片与合并爆炸、实际冷却武器上下文及健康页准确行序尚未实测/完全覆盖。
First CI 49754049073 passed; second CI 49754302233 passed compilation, 28 policy tests and packaging steps. Independent block/parry/dodge/riposte base costs; native compound parry projects remaining stamina against N before permitting riposte, debits after actions. Native CE may still show the preselected riposte combat text when the riposte itself is suppressed. Charge ordinary melee only when native execution ran; guard nested state. Extend launch credit through native TravelingShell/TravelingRaycast and validate explosion instigator; avoid counting blast scope also as bullet hit. Cache scheduler parameters, reconcile legacy dual stances on read, fail health palette once. New CI pending. User handles runtime testing; exceptional derived CE hooks, fragments/merged blasts, actual cooldown weapon context and exact health layout are not fully verified/covered.

- 补充原版 VerbProperties 实际近战攻击 Verb 上下文（准备、冷却与伤害查询），只在实际 Verb 属于请求 Pawn 时使用。成功闪避回调兼容实例及静态 SoundDodge 签名；NPC 保留阈值与恢复滞回、招架后反击阈值抽为生产数学策略并新增七项 CI 检查。接口未找到则保持 CE 默认，不自建替代机制。/ Scoped actual attacking melee Verb across native cooldown/damage queries, support both instance/static SoundDodge callback signatures. Added seven linked-source checks for post-defense riposte eligibility and conservation hysteresis; missing CE hooks remain unbound. Runtime not tested.


## 用户更正：招架免费 / Free parry correction
- 上一版 63354e9 CI 49755070035 通过。取消普通武器/徒手招架耐力消耗和 N 限制，删除招架消耗设置及翻译。保留盾牌格挡、闪避、反击消耗与门控。优先在 CE TryCastShot 原生盾牌类型检查处过滤低耐力盾牌，仍由 CE 判定武器/徒手招架；若 IL 锚点缺失，在 DoParry 改用 CE 原生非盾牌招架对象，调用方可能仍显示盾牌音效/战报。新增两项反击边界策略测试；旧存档设置中的 ParryBase 不再读取。新 CI 待验证，实际 CE 盾牌分支、徒手招架及低耐力行为由用户实测。
- Previous CI 49755070035 passed. Ordinary weapon/unarmed parry no longer costs stamina or gates on N. Shield block, dodge and riposte still cost and gate. Filter exhausted shield selection in native CE TryCastShot, preserving the native non-shield parry branch; fallback uses CE's non-shield parry object in DoParry if the IL anchor is missing (caller text/sound may differ). Two additional riposte-boundary policy checks. Legacy ParryBase setting unused. New CI pending; runtime tests by user.


## 2026-12-16 平衡修订 / Balance amendment
- 上一版免费招架 CI 49755627595 已通过。本轮批准四项：低耐力招架效率渐降但不禁用；自然恢复分状态，复用 CE 事件和已有错峰调度；降低盾牌格挡消耗；反击主动攻击冷却独立调整，防御上下文不施加反击架势主动冷却惩罚。大师恢复原样。新增生产数学策略九项检查（共46项）。具体默认及迁移见 docs/2026-12-16-BALANCE-AMENDMENT.md。未新增全图扫描，额外只在已有调度周期处理有人形耐力记录者。CE 格挡与招架共用概率，实际行为、性能和存档待用户实测。CI 待验证。
- Prior free-parry CI 49755627595 passed. Approved four changes: fatigue-scaled free parry, state-dependent recovery with existing events/scheduler, lower shield block cost, independently slower Counter active attack cooldown exempting defensive context. Master rewards unchanged. Nine new production math checks (46 total). Selected defaults/migration documented. No new map scan. Native parry/block share a roll; runtime and performance user-tested. CI pending.


## CE 反击与完全偏转分离 / Separate CE riposte from deflection
- 用户批准：CE 原生比较暴击概率用于两次独立随机判定，MSC 不再修改共用计算结果。只对 TryCastShot 中第二次、确定为 DoParry(true) 的反击判定插入调整；第一次完全偏转、主动暴击均维持原生属性计算（含现有大师暴击属性修正）。游击/反击架势及 N 限制只改变反击判定。验证 IL 唯一锚点（同一局部变量、比较暴击调用、第一次保存布尔值、第二次条件分支及反击调用），找不到时跳过概率调整并记录警告；DoParry 的耐力门控保留。五项新增生产策略测试，共51项。实际 CE 程序集 IL 锚点尚待实机验证，CI 待验证。
- Approved: preserve native shared comparative crit calculation and first deflection roll; inject adjustment only before the second roll leading to DoParry(true). Active crit and native deflection keep their native stat-based calculation, including existing Master crit stat offsets. Unique IL anchor validation; if unavailable, skip stance-specific chance adjustment with warning and retain DoParry stamina gate. Five linked policy checks (51 total). Actual CE assembly IL anchor requires in-game verification; CI pending.


## 2026-12-16 — First runtime startup hotfix
User log 1.7.4985 rev1269 / Harmony 3.0.0-rc.11 shows MSCMod constructor failure at MeleeHarmonyPatches.cs:167: Harmony rejects inherited Pawn.TakeDamage and explicitly requests Thing.TakeDamage. Patch the declared Thing method (existing callbacks already take Thing and reject non-Pawns). Normalize inherited method reflection handles once at installation, isolate per-hook and per-stage failures with explicit error logs, and keep settings registration independent of bootstrap errors. No combat balance change. Other log errors in HarmonyMod.RuntimeIL and RimWorldLoadingOptimizer involve missing Waylith runtime types, independent of this MSC fix. CI and runtime retest pending.


## 2026-12-16 — Native health palette compatibility
Runtime log from 1.7.4985 rev1269 confirms no repeated MSC constructor or TakeDamage error; user confirms settings visible. The only explicit MSC warning is unavailable native health palette. Public decompiled HealthCardUtility shows GetEfficiencyLabel(Pawn, PawnCapacityDef) reads the Pawn's actual health; use native EfficiencyValueToEstimate(float) and efficiencyToColor instead, binding the typed delegate and palette once on first UI draw, retaining old numerical overload probes and neutral fallback. No gameplay changes. Other log errors (Harmony RuntimeIL / RLO missing runtime types, Melee Animation post-load error, external XML and CE unsupported weapon stats) are not patched in MSC: source/installed Defs and actual runtime DLLs needed to resolve them safely. Build reference is 1.7.5021-unstable, not the user's 1.7.4985; runtime UI verification remains required.


## 2026-12-16 — Display-only stance Hediff and safe uninstall
New transient marker displays current melee/ranged stance, numeric contributions, weapon fit and stamina multiplier, without actual Hediff stat modifiers. Save-time filter omits the derived marker, restores original list in finalizer, and does not enable marker if hook install fails. Existing staggered scheduler recreates active markers after loading. Preparation button requires pause, confirmation, backup and new save; marks current Game disabled, removes own GameComponents, removes known markers, clears projectile credits and prevents subsequent new MSC state. Actual save round trip and CE/Hediff interactions require runtime test. No balance change in code defaults.

- Follow-up: move generic stance marker mutations out of stat/health callbacks via per-game event queue and flush in existing game component tick, keeping player gizmo feedback immediate. Native health hover uses TipStringExtra. Cleanup failure UI remains explicit; no persistent game reference in uninstall latch. Display riposte offset only if CE transpiler matched. 


## 2026-12-16 — Native stance Gizmo icons
Assign all ten stance buttons to existing MO/CE/vanilla resources with per-key lazy cache and native fallback. No new textures or dependencies; mobility/master symbols intentionally shared across melee/ranged. Asset paths/Def names checked against upstream, actual in-game render pending.

- Gizmo icon refinement: audited CE texture tree at bc750382; use distinct CE icons and MO fencing/noble sword Def icons, vanilla weapon fallbacks. No bundled third-party art; cache once per stance. Actual rendering not verified.


## Numeric text input and health overview cleanup
All three settings pages now pair existing sliders with editable numeric fields. Typed drafts commit on Enter, focus loss, page change or settings write; finite numbers only, bounds clamped, integer unlock/tick/count settings enforced. Direct decimal edits preserve precision (melee slider still snaps to catalog step). No save schema or default balance changes. Removed native health stamina row and its resize/palette patches; stance Hediff and optional RimHUD widget retained. UI behavior needs runtime verification.


## 2026-12-16 — Idle regression isolation hotfix
User reports all pawns idle with c4e1b9d. Actual cause not yet proven; previous commit only changed settings UI and removed health overview row. Removed MSC patches on Verb.Available, Verb.TryStartCastOn and Pawn.TryGetAttackVerb entirely, retaining N threshold at concrete TryCastShot execution and existing CE melee/ranged accounting. No changes to job assignment or balance. Discovery limited to real attack verb definitions, not generic Verse.Verb. Queue marker regeneration out of Pawn.Tick; presentation failures disable that display path and log explicitly. Nonfinite stamina settings/records recover safely. CI checks finite-setting fallback; add registration scope guard. Actual same-save A/B test required; exhausted combat AI may retry an attack because native selection is now unchanged.
