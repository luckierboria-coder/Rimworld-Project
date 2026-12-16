# MSC 远程姿态 / Ranged stances

2026-12-16 用户批准五姿态，两组镜像 + 大师；所有数值可调。User approved the five stances, two mirrored pairs and Master; all values adjustable.

| Stance | Shooting | Aim accuracy offset | CE base warmup factor | Sway factor | Move factor | Stamina multiplier |
|---|---:|---:|---:|---:|---:|---:|
| Precision / 精确 | 6 | 0.1 | 1.2 | 1 | 1 | 1.25 |
| Rapid / 速射 | 6 | -0.1 | 0.8 | 1 | 1 | 1.25 |
| Skirmish / 游射 | 12 | 0 | 1 | 1.2 | 1.1 | 1.5 |
| Steady / 固守 | 12 | 0 | 1 | 0.8 | 0.9 | 1.5 |
| Master / 大师 | 18 | 0.1 | 0.85 | 0.8 | 1 | 1.25 |

中文：精确/速射互为反面；游射/固守互为反面；大师击倒/击杀恢复共用耐力，初始各10%。以上数值为开发默认，未经游戏平衡测试。CE getter 接入保持 CE 自身 1.5 瞄准上限；射击准备时间目前只改变 WarmupTime，不改变 CE 额外 AimedShot 距离瞄准阶段；晃动只修改基类，避免重复叠加。移动效果仅持远程武器时生效。远程姿态互斥、玩家征召、取消征召/倒地/失去意识/失去解锁资格取消；跨近远程互斥仍未冻结。大师恢复暂按实际命中时射手仍处于大师姿态判断，具体弹丸/爆炸归属及去重待真实测试。所有 CE 武器通用，不按固定武器名单。特殊 Verb、炮塔和额外瞄准阶段覆盖仍需审计。

English: Precision/Rapid and Skirmish/Steady are mirrored pairs. Master restores shared stamina on down/kill (10% each by default). Values are developer defaults, not playtested. CE getter hooks preserve the 1.5 aiming cap; preparation currently affects base WarmupTime, not CE's additional distance-dependent AimedShot phase. Base sway is patched once. Movement modifier only applies when holding a ranged weapon. One ranged stance at a time; player draft required; undraft/down/unconscious/skill loss cancels. Cross-melee/ranged exclusivity remains undecided. Master provisionally requires the shooter to have Master active at impact; projectile/explosion attribution and deduplication require runtime validation. Generic CE weapon coverage, not a fixed weapon list. Special verbs, turrets and extra aim phase remain to audit.


2026-12-16 实现补充：通过 CE Verb_ShootCE.WarmupComplete 的 _isAiming 状态转换及原生 BurstWarmupTicksLeft 属性，额外瞄准阶段也使用同一准备时间倍率，仅新阶段产生时调整一次。未修改 CE 的瞄准阶段选择、射程公式或射击模式；若版本接口缺失，记录警告，仅基础准备时间修正。实机待验。 / Additional aim stage scales the native CE BurstWarmupTicksLeft once upon transition into _isAiming in WarmupComplete. Native aim selection and range formula are unchanged. Missing API falls back to base warmup only; runtime validation pending.
