# 游戏运行验收 / Runtime acceptance

**中文**

状态：测试规程已编写，以下所有游戏测试均未执行。编译通过不代表本规程通过。使用备份或新建测试存档；仅安装 WorkDispatch01 玩法测试包，不安装 compile-only DLL。记录实际 RimWorld、VF、RX97、MO、Harmony、DBH 版本及 Mod 顺序。

在开发者模式中选择目标车辆或含该车辆的远行队，点击“开发者：役畜状态快照”，保存 Player.log 中的 [MVRDA] 记录。此指令仅检查选定对象，不修改存档或数值。每个正常上挽角色应有一个实际 Pawn、同一 LoadID、holder=true、spawned=false、worldPawn=false、aboard=1；在世界地图上另需 roster=1、topLevel=false。空岗位合法，不能把空岗位报告的零违规误当成已完成上挽。记录实际截图、日志及测试前后食物数量，不只看 ownershipViolations。

**新增工作派发诊断：** 开启开发者模式的 Show dev gizmos，选中马车/牦牛车，点击“DEV: diagnose hitch work”。保存 Player.log 中完整的 `[MVRDA] workgiver diagnostic`。重点检查：
- `giverDefLoaded=true`、`workerInstance=true`、`handlingDefLoaded=true`、`registeredInHandling=true`：WorkGiver 定义和 Handling 注册已加载。
- 殖民者的 `giverInNormalList=true`：该 WorkGiver 实际进入此殖民者的正常工作列表。
- `missingCapacity=-` 且 `shouldSkip=false`：没有缺少 Manipulation 能力，也未被 ShouldSkip 排除。
- `canFindJob=true`、`rejection=eligible`：当前殖民者通过了待处理申请、预订、动物、路径和接近点检查。
- `canFindJob=false` 时，以 `rejection=` 的具体原因作为下一步依据。
- 若 `giverInNormalList=false`，检查该殖民者是否启用了 Handling；若 `missingCapacity=Manipulation`，说明该殖民者缺少操作能力。“没有暴力能力”本身不是本 WorkGiver 的要求。

| ID | 操作 | 验收 |
|---|---|---|
| T00 | 创建待上挽申请并运行“DEV: diagnose hitch work”，记录 WorkGiver 注册、殖民者工作列表及过滤原因 | startup 有 WorkGiver verified 日志；Def/Handling 注册正确；至少一名殖民者在正常工作列表且 `canFindJob=true`；若未分配，记录 `currentJob`、`rejection` 和完整日志 |
| T01 | 从无动物车辆选择两只合格动物，分别中断牵引、上挽、重试 | 工作有实际牵绳、走到车辆旁和计时；失败不瞬移或完成；成功每槽一只原 Pawn |
| T02 | 完成卸挽前取消，再执行成功；受伤/倒地时重复 | 中断保留所有权；完成后原 Pawn 恢复地图实体；无复制；紧急销毁不被拦截 |
| T03 | 在地图保存/重载（空、单只、双只、等待上挽/卸挽及执行中） | 岗位数不增加；LoadID/请求令牌一致；仅终止失效任务；从未装旧私有容器版的原 RX97 存档增添空岗位 |
| T04 | 正常组建、取消、重新组建、送出；分别缺一只役畜、缺驭手或待卸挽 | 不合格选项在打包/创建 Lord 前拒绝；合法队伍保存原角色与身份；无额外世界 Pawn |
| T05 | 到达其他地图、返回、再次出发；远行途中保存/重载 | 快照身份一致、实际持有正确、世界名单仅一份、无重复 Tick/丢失；普通 VF 车辆不变 |
| T06 | 远行队拆分/合并（整辆车及役畜一起、试图单选已上挽动物、不同车辆）、即时重组、留下车辆、Dev 即时出发 | 不允许无意脱离/复制；缺合格团队不出发；未完成的特殊路径如实记失败，不用快照自动修复 |
| T07 | 地图及世界各试有食物、无食物、夜间行进、耗尽休息及恢复 | 真正减少饲料，饥饿/休息自然变化，停止及恢复实际行进；无凭空补给、卡在阈值、递归或持续停走 |
| T08 | 世界出售/放逐、暂存车辆并取回、死亡/销毁 | 明确用户操作走原生释放，不遗失 Pawn 或留在无需求更新的容器；取回后无瞬时自动上挽。若原生暂存恢复导致无法行进，记录为待设计事项 |
| T09 | MO、DBH、常用 VF 扩展和普通人力车 A/B | 普通车辆、动物需求和兼容机制无回归；DBH 实际供水/排泄待证实 |
| T10 | 同一存档、同一配置、同样操作 A/B，多辆目标车行进、停驻和工作 | 比较 TPS、单 Tick CPU、p95/p99 与异常日志；无新增全局扫描或周期性日志；快照不计入稳态测试 |
| T11 | 马/牦牛空载时完成上挽、停车、卸挽、存读档；比较普通自由活动/待上挽/牵引中的动物，启用 MO/VEF 及 Giddy-up! 再比较 | 仅已实际持有的役畜显示原生驮载装备层；停车保持，卸挽恢复原生逻辑；无相应贴图不报错；不增加物品、负重或改变骑乘；无多余鞍具、缓存残留或绘制异常 |
| T12 | 选择役畜产生待上挽申请，选中一名殖民者并右键车辆；分别测试双槽、多名殖民者、无效/已过期申请、已有牵引绳及自动派工并发 | 仅当前选中殖民者收到对应役畜的强制工作；每个槽位选项准确；不受 Handling 优先级影响；无效条件不显示或拒绝；自动派工与手动派工共用请求令牌、预订及 JobDriver，不重复接单、不复制 Pawn |
| T13 | 选中空槽位和已上挽槽位，检查两个普通 Gizmo；检查待处理申请的取消按钮 | 空槽显示原版 AddToCaravan 图标；已上挽槽显示原版 RemoveFromCaravan 图标；待处理状态继续显示原版取消图标；图标清晰、无 missing texture 日志 |

每条记录：ID、环境版本、步骤、实际值/日志、通过/失败/未执行、复现方式及修复提交。当前没有任何实测通过记录。

---

**English**

Status: test procedure authored; none of the gameplay tests below have been executed. Compilation does not establish a pass. Use a backup or new test save; install only the WorkDispatch01 gameplay-test package, never the compile-only DLL. Record actual RimWorld, VF, RX97, MO, Harmony, DBH versions and mod order.

In developer mode select the target cart or its caravan, click "DEV: draft animal snapshot", and retain [MVRDA] records in Player.log. This command only inspects selected objects, without mutating saves or values. Each normally occupied draft role should contain one actual Pawn with unchanged LoadID, holder=true, spawned=false, worldPawn=false, aboard=1; in the world also roster=1 and topLevel=false. An empty role is legal; zero violations for an empty role is not proof of a completed hitch. Record real screenshots, logs and food quantity before/after, not merely ownershipViolations.

**New work-dispatch diagnostic:** Enable developer mode's Show dev gizmos, select the horse/yak cart and click "DEV: diagnose hitch work". Save the complete `[MVRDA] workgiver diagnostic` block from Player.log. Check:
- `giverDefLoaded=true`, `workerInstance=true`, `handlingDefLoaded=true`, `registeredInHandling=true`: WorkGiver Def and Handling registration loaded.
- `giverInNormalList=true` for a colonist: this WorkGiver is in that pawn's normal work list.
- `missingCapacity=-` and `shouldSkip=false`: Manipulation is not missing and ShouldSkip did not exclude the pawn.
- `canFindJob=true` and `rejection=eligible`: the pawn passed pending-request, reservation, animal, path and approach-cell checks.
- When `canFindJob=false`, use the exact `rejection=` reason instead of guessing.
- If `giverInNormalList=false`, check whether Handling is enabled for that colonist. If `missingCapacity=Manipulation`, that pawn lacks Manipulation. Lack of violence capacity is not itself a requirement for this WorkGiver.

| ID | Action | Acceptance |
|---|---|---|
| T00 | Create a pending hitch request and run "DEV: diagnose hitch work"; record WorkGiver registration, colonist work lists and rejection reasons | Startup logs WorkGiver verified; Def/Handling registration is correct; at least one colonist is in the normal work list with `canFindJob=true`; if no job is assigned, record `currentJob`, `rejection` and the complete diagnostic log |
| T01 | Select two eligible animals on an empty cart, interrupt leading/hitching separately and retry | Physical rope/arrival/timed work; failure neither teleports nor completes; success holds one original Pawn per slot |
| T02 | Cancel before unhitch completes, then complete it; repeat when injured/downed | Interruption preserves ownership; completion restores original map Pawn; no copies; emergency destruction not blocked |
| T03 | Save/reload on map (empty, one, two, pending hitch/unhitch and active jobs) | No role proliferation; LoadID/request token consistent; only terminal requests discarded; original RX97 save never using legacy private holder gains empty roles |
| T04 | Normal formation, cancel, form again, depart; separately omit one draft animal, driver, or leave pending unhitch | Invalid selections rejected before packing/lord creation; valid team preserves roles/identity; no extra world Pawn |
| T05 | Enter another map, return, depart again; save/reload in transit | Snapshot IDs consistent, actual holder correct, world roster exactly once, no double ticking/loss; ordinary VF vehicles unchanged |
| T06 | Split/merge (whole cart and team, attempt to select attached animal alone, different carts), instant reform, leave vehicles, dev instant depart | No accidental detachment/copies; unqualified team cannot depart; report incomplete special paths as failures, no snapshot repair |
| T07 | Map and world: stocked, no food, night travel, exhausted rest and recovery | Actual feed consumed, native hunger/rest changes, actual stop/resume; no invented supply, threshold deadlock, recursion or persistent oscillation |
| T08 | World sale/banishment, stash/recover vehicles, death/destruction | Explicit actions use native release, no lost Pawn or frozen-needs holder; no instant automatic hitch after recovery. If native stash recovery strands the cart, record as unresolved design issue |
| T09 | A/B MO, DBH, common VF extensions and ordinary human cart | No regression for ordinary vehicles, animal needs or compatibility; DBH actual water/excretion unproven |
| T10 | Same save/settings/actions A/B, multiple target carts moving, parked, working | Compare TPS, single-tick CPU, p95/p99, errors; no new global scans or periodic logs; exclude snapshots from steady-state benchmark |
| T11 | Hitch empty-inventory horses/yaks, park, unhitch, save/reload; compare free/pending/roped animals, repeat with MO/VEF and Giddy-up! | Only actually held draft animals show the native pack layer; retain while parked, restore native logic on release; missing textures do not error; no added items, mass or mount changes; no duplicate pack, stale cache or rendering errors |

Each result: ID, environment versions, steps, actual values/logs, pass/fail/not run, reproduction and corrective commit. No real pass records yet.
