# CE 接口覆盖审计 / CE hook coverage audit

Source basis: CombatExtended-Continued/CombatExtended Development bc7503827000a336c1aaec6016ef865cf34bfc6b, not the user's installed assembly. RimHUD main source/External/CustomWidgetDef.cs and ExternalWidgetDef.cs.

| 路径 / Path | 审计结果 / Finding |
|---|---|
| 普通弓、枪及 CE 派生发射 / CE base launch | TryCastShot true; debit one launch, not each pellet |
| 手榴弹 / Grenade | Override launches directly, consumes equipment; pre-shot scope added |
| 迫击炮 / Mortar | Local path calls base; global path bypasses base; nested scope counts once |
| 单次使用、能力发射 / One-use and ability launch | CE calls base; discovered derived overrides share scope |
| 第三方 CE 派生武器 / Third-party derived weapon verbs | One-time Def discovery; no fixed list or combat-time scan |
| CE 弹丸、爆炸 / Bullet and explosion | First primary incoming damage, projectile identity; explosion per victim; merge/save and secondary effects runtime pending |
| CE 近战 / Melee | TryCastShot and ApplyMeleeDamageToTarget; native parry/crit rolls |
| 盾反 / Shield riposte | Exact Apparel_Shield branch; native CE damage |
| 特殊 Hediff 反击 / Hediff riposte | Separate native path, not yet fully covered |
| 非 CE 自定义直接伤害 / Arbitrary non-CE direct damage | Not universally attributable to an attack; do not misclassify fire, disease or bleeding |
| RimHUD | API v1 source signatures match OnDraw(Pawn,Rect):bool, GetMaxHeight():float; conditional XML and optional loadAfter; actual rendering untested |

性能：发射上下文为线程局部值类型，仅在战斗发射调用中工作。复用已有一次性 Def 扫描、原生 CE 数据和 GameComponent；无新增每 Tick 全图扫描。仍需测量实际 CE+MO 装载后 Harmony 开销、武器属性调用、AI、RimHUD 开启/关闭时的帧时间和 TPS。

Performance: value-type thread-local launch scope; reuses existing one-time Def discovery and native CE data. No new every-tick map scan. Real loaded CE+MO runtime/profiling remains mandatory. Do not infer complete compatibility from compilation.
