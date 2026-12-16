# M0 验收矩阵 / M0 Acceptance Matrix

状态：测试用例已定义，尚未执行。

## 中文

| ID | 测试 | 验收标准 |
|---|---|---|
| T01 | RimWorld 1.7 + CE + MO 加载 | 无启动异常；依赖检查正确；无 Def 冲突 |
| T02 | 五种姿态 Gizmo | 解锁后显示；点击开关/切换正确；同一 Pawn 绝不同时拥有两种姿态 |
| T03 | 冷却与切换 | 无冷却；直接切换；切换不额外增加疲劳 |
| T04 | 姿态疲劳事件 | 近战攻击命中/落空均增加；实际近战受击增加；成功闪避/招架不增加受击疲劳 |
| T05 | 远程排除与恢复 | 自身远程攻击、远程命中不产生疲劳；姿态维持期间仍随时间恢复疲劳 |
| T06 | 疲劳阈值 | 超过启动阈值禁止开启新姿态/切换；当前姿态保持；达到最大值立即解除 |
| T07 | 征召与 Pawn 状态 | 玩家未征召不能开启；解除征召立即解除；倒地/失去意识立即解除 |
| T08 | 武器切换 | 无近战武器也能开启；切换远程武器保留姿态但无远程效果；切回近战恢复效果 |
| T09 | 技能解锁 | Melee 6/12/18 解锁正确；技能降级失去资格 |
| T10 | 姿态训练器 | 五种一次性消耗品；任意阵营人形 Pawn 可用；永久解锁；已解锁不能重复使用 |
| T11 | 训练器生成 | 仅稀有战斗/武器商人；每商人一种类型；指定任务类型可奖励一种；数量/概率可配置 |
| T12 | NPC AI | 所有非玩家阵营人形 Pawn 适用；动态选择与切换；只选已解锁姿态；设置可关闭 |
| T13 | NPC AI 性能 | 仅战斗中评估；脱战解除；无每 Tick 全地图扫描；Pawn 数增加时开销受控 |
| T14 | 武器分类 | 11 类正确；未知武器归 Other；徒手独立；分类只存在 MSC: Melee 文件 |
| T15 | 武器熟练度成长 | 命中正常经验、落空较少、成功招架少量；独立 Pawn 存档；1–10 封顶 |
| T16 | 生成 Pawn 专精 | 所有阵营人形 Pawn 适用；偏向生成时携带武器类别；格斗技能越高主修初始等级越高 |
| T17 | 熟练度效果 | 命中、攻击冷却、可招架武器招架正确；徒手同样生效；不增加伤害/穿甲 |
| T18 | UI 与设置 | Skills 页面与武器提示显示正确；每个数值可在 Mod Settings 调整并保存 |
| T19 | 存档兼容 | 新存档、旧存档加入、保存/重载、移除后行为均有记录 |
| T20 | MO/CE 兼容 | MO 武器分类完整；CE 机制未被重复实现或破坏 |
| T21 | 性能回归 | 在代表性 Pawn 数量下记录 TPS/帧耗时；无显著额外 Tick 尾部开销 |

## English

| ID | Test | Acceptance criteria |
|---|---|---|
| T01 | Load RimWorld 1.7 + CE + MO | No startup exception; dependency checks correct; no Def conflicts |
| T02 | Five stance Gizmos | Visible when unlocked; toggle/switch works; a Pawn never maintains two stances |
| T03 | Cooldown and switching | No cooldown; direct switching; switching adds no fatigue |
| T04 | Stance fatigue events | Melee hit and miss both add attack fatigue; actual received melee hit adds fatigue; successful dodge/parry adds no received-hit fatigue |
| T05 | Ranged exclusion and recovery | Own ranged attacks and ranged hits add no fatigue; fatigue recovers over time while a stance remains active |
| T06 | Fatigue thresholds | Above activation threshold, new stance/switch is blocked; current stance remains; maximum immediately cancels |
| T07 | Drafting and Pawn state | Undrafted player Pawn cannot activate; undrafting cancels; downed/unconscious cancels |
| T08 | Weapon switching | Can activate without a melee weapon; ranged weapon preserves stance but has no ranged effect; melee effects resume after switching back |
| T09 | Skill unlocks | Melee 6/12/18 unlock correctly; skill loss removes eligibility |
| T10 | Stance trainers | Five one-use consumables; any faction's humanlike Pawn can use; permanent unlock; no duplicate learning |
| T11 | Trainer generation | Only rare combat/weapon traders; one type per trader; supported quests may reward one type; quantity/chance configurable |
| T12 | NPC AI | All non-player factions' humanlike Pawns; dynamic selection/switching; unlocked stances only; can be disabled in settings |
| T13 | NPC AI performance | Evaluates only in combat; cancels after combat; no every-tick full-map scan; bounded overhead as Pawn count grows |
| T14 | Weapon classification | All 11 categories correct; unknown weapons fall back to Other; Unarmed separate; classification exists only in MSC: Melee files |
| T15 | Weapon mastery growth | Normal XP on hit, lower on miss, small XP on successful parry; Pawn-local save; cap at 1–10 |
| T16 | Generated Pawn specialization | All factions' humanlike Pawns; favors generated starting weapon category; higher Melee skill yields higher primary starting level |
| T17 | Mastery effects | Hit, attack cooldown, and parry for parry-capable weapons work; Unarmed works too; no damage/penetration increase |
| T18 | UI and settings | Skills page and weapon tooltip display correctly; every numeric value can be adjusted and saved in Mod Settings |
| T19 | Save compatibility | Record new saves, adding to existing saves, save/load, and removal behavior |
| T20 | MO/CE compatibility | MO weapon mapping complete; CE mechanisms are neither duplicated nor broken |
| T21 | Performance regression | Record TPS/frame cost at representative Pawn counts; no significant additional Tick-tail overhead |
