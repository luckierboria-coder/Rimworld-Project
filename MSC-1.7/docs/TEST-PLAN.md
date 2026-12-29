# MSC 测试候选验收 / MSC test candidate acceptance

## 中文
自动测试复用生产 StaminaMath 源码，覆盖 N/M 边界、阈值关系、启动条件、惰性恢复、上下限、共用姿态倍率、武器参数单调性。它不启动 RimWorld 或 CE，不证明 Harmony 运行正常。CI 另核对两种语言 Keyed 键集合、XML、单 DLL、安装包目录并生成测试候选产物。测试包只包含 About、LoadFolders、Defs、Languages、可选 Compatibility 和 1.7/Assemblies/MSC.dll，不复制游戏/CE/RimHUD 文件。正式图标尚未授权或完成，使用原版运行时临时图标。

实机验收（全部未执行）：记录实际 RimWorld、CE、MO、RimHUD、Harmony 版本及完整 Player.log；用同一存档、相同模组顺序、速度和战斗条件对比 MSC 关闭/开启；比较 TPS、帧时间、Pawn.Tick、Verb、StatPart、工作分配。至少覆盖无姿态攻击与受击、近战落空和闪避、盾反及特殊 Hediff 反击、普通远程、投掷、单次使用、连发、第三方 CE 武器、不同弹丸、爆炸/附加伤害去重、N/M 边界、恢复、十姿态、NPC、技能降级后永久解锁、保存重载、RimHUD 敌我显示及无 RimHUD 启动。性能需用代表性大规模战斗与平时工作负载比较；未设用户批准的量化性能阈值，不宣称性能验收通过。CI 测试候选不是正式发行。

## English
Automated tests link the production StaminaMath source and cover N/M boundaries, threshold ordering, activation, lazy recovery, bounds, shared stance multiplier and monotonic weapon contributions. They do not start RimWorld or CE or establish working Harmony hooks. CI also checks bilingual keyed resource parity, XML, single DLL and package structure and produces a test candidate artifact. Package contains only About, LoadFolders, Defs, Languages, optional Compatibility and 1.7/Assemblies/MSC.dll, not game/CE/RimHUD files. Final art is not yet authorized or completed; native runtime placeholder remains.

In-game acceptance (all not run): record exact RimWorld, CE, MO, RimHUD and Harmony versions and Player.log. Compare the same save, load order, speed and combat conditions with MSC disabled/enabled; measure TPS, frame time, Pawn.Tick, Verb, StatPart and work assignment. Cover un-stanced attacks/hits, melee misses/dodges, shield and special Hediff ripostes, ranged fire, throwing, single-use, bursts, third-party CE weapons, differing projectiles, blast/secondary damage dedup, N/M boundaries, recovery, ten stances, NPCs, permanent unlock after skill loss, reloads, friendly/hostile RimHUD and startup without RimHUD. Compare representative large battles and ordinary workload; no user-approved quantitative performance threshold yet, so no performance acceptance claim. A CI test candidate is not a formal release.


健康栏新增验收：玩家、盟友、敌对 Humanlike 健康概览的生育能力下方应显示战斗耐力；无生育能力项目时在原版概览末尾。核对当前/上限与 RimHUD 一致，颜色随 N/M 变化，不覆盖其他行；测试无 RimHUD、不同健康栏 UI Mod、存档重新载入。/ Additional health UI acceptance: show stamina below fertility in the native overview for player, allied and hostile humanlikes; append at the overview end if fertility is absent. Verify identical value/colors to RimHUD, no overlap, without RimHUD, with health UI mods and after reload.

- 健康概览显示百分比而非进度条；例如上限200、当前150时显示75%，RimHUD仍显示150/200及彩色条。/ Health overview shows a percentage, not a bar; e.g. 150 of 200 is 75%, while RimHUD retains 150/200 and its colored bar.
