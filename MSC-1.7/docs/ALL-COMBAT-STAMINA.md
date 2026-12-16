# 所有战斗事件消耗耐力 / All combat events spend stamina

## 中文
用户 2026-12-16 批准：所有攻击与实际受击均消耗唯一战斗耐力，无需启用姿态；完整 MSC 必须兼容 Combat Extended。取代历史的仅姿态启用时扣费规则。近战/远程基础消耗分别可调，无对应姿态倍率为 1。攻击落空也消耗攻击耐力；被闪避或成功招架不计受击。维持姿态不消耗，持续恢复、耐力归零取消姿态，不改变原有解锁规则。仍仅 Humanlike 拥有耐力。CE 负责底层战斗判定；禁止重复扣费和重复实现 CE。
实施口径：一次实际发射（非空枪或失败发射）计一次主动攻击，每个弹丸实际命中各自计受击，附加伤害不另算；爆炸每目标每次计一次。非战斗伤害（饥饿、疾病等）不属于受击。特殊攻击、盾牌拦截和 CE 版本差异必须实测。全部模块 CE 运行兼容为发布硬性门槛。
验收：无姿态与有姿态分别近战命中/落空/受击、远程命中/落空/受击、连射与散弹、盾牌/招架、反击、爆炸、切换武器、耐力归零、存档重载，检查只扣一次应扣的事件、无双重恢复、无 CE 异常。

## English
User approval 2026-12-16: every attack and actual received hit spends the sole combat stamina pool, whether or not a stance is active; all MSC must be compatible with Combat Extended. Supersedes the historical active-stance-only gate. Melee/ranged base costs are separately configurable; without the corresponding stance the multiplier is 1. Missed attacks spend attack stamina; a successfully dodged/parried blow does not count as received. Maintaining a stance alone costs nothing; continuous regeneration, cancellation at zero and prior unlock rules remain. Only humanlike pawns own stamina. CE owns combat resolution; no duplicate debits or reimplementation.
Implementation convention: one actual ranged launch (not a dry fire or failed launch) per attack, each actual pellet impact a received hit, no extra debit for secondary damage; each explosion counts once per target. Non-combat damage (starvation, disease etc.) is not a combat hit. Special attacks, shield interception and CE version differences require runtime verification. CE compatibility across all modules is a hard release gate.
Acceptance: with and without stances, melee hit/miss/received hit, ranged hit/miss/received hit, burst/pellets, shields/parries, riposte, explosions, weapon switching, depletion and save/reload; verify one debit per intended event, no double recovery and no CE exceptions.
