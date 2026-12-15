# 游戏运行验收 / Runtime acceptance

**中文**

状态：测试规程已编写，以下所有游戏测试均未执行。编译通过不代表本规程通过。使用备份或新建测试存档；仅安装 ScannerManual01 玩法测试包，不安装 compile-only DLL。记录实际 RimWorld、VF、RX97、MO、Harmony、DBH 版本及 Mod 顺序。

在开发者模式中选择目标车辆或含该车辆的远行队，点击“开发者：役畜状态快照”，保存 Player.log 中的 [MVRDA] 记录。此指令仅检查选定对象，不修改存档或数值。每个正常上挽角色应有一个实际 Pawn、同一 LoadID、holder=true、spawned=false、worldPawn=false、aboard=1；在世界地图上另需 roster=1、topLevel=false。空岗位合法，不能把空岗位报告的零违规误当成已完成上挽。记录实际截图、日志及测试前后食物数量，不只看 ownershipViolations。

**工作派发检查：** 本候选恢复已验证的 `WorkGiver_Scanner` / `PotentialWorkThingsGlobal` 自动派工路径。创建待上挽申请后，检查启用 Handling 的殖民者是否自动接单。另选中一名殖民者并右键点击已有待上挽申请的马车/牦牛车，确认出现“指定当前殖民者牵引”菜单项。菜单只应对仍有效、可执行的上挽请求出现；取消、过期或卸挽请求不得显示。记录完整 Player.log、工作设置和右键菜单截图；本候选不再包含 WorkDispatch01 的 NonScanJob 诊断 Gizmo。

| ID | 操作 | 验收 |
|---|---|---|
| T00 | 创建待上挽申请，检查 Handling 自动派工 | WorkGiverDef/Handling 正常加载；启用 Handling 的殖民者能够自动接单；若未分配，记录工作设置、预订、动物状态及路径条件 |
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
| T12 | 选中一名殖民者，右键点击有待上挽申请的车辆，执行菜单中的手动上挽；再取消申请或改为卸挽请求 | 仅有效上挽申请显示菜单；指定殖民者执行原 JobDriver；取消/过期后不再执行；卸挽请求不出现手动上挽选项 |

每条记录：ID、环境版本、步骤、实际值/日志、通过/失败/未执行、复现方式及修复提交。当前没有任何实测通过记录。

---

**English**

Status: test procedure authored; none of the gameplay tests below have been executed. Compilation does not establish a pass. Use a backup or new test save; install only the ScannerManual01 gameplay-test package, never the compile-only DLL. Record actual RimWorld, VF, RX97, MO, Harmony, DBH versions and mod order.

In developer mode select the target cart or its caravan, click "DEV: draft animal snapshot", and retain [MVRDA] records in Player.log. This command only inspects selected objects, without mutating saves or values. Each normally occupied draft role should contain one actual Pawn with unchanged LoadID, holder=true, spawned=false, worldPawn=false, aboard=1; in the world also roster=1 and topLevel=false. An empty role is legal; zero violations for an empty role is not proof of a completed hitch. Record real screenshots, logs and food quantity before/after, not merely ownershipViolations.

**Work dispatch check:** This candidate restores the previously working `WorkGiver_Scanner` / `PotentialWorkThingsGlobal` automatic-dispatch path. Create a pending hitch request and verify that a colonist with Handling enabled takes the job. Then select a colonist and right-click the horse/yak cart with a live hitch request; the menu should offer the selected colonist a manual hitch order. The option must appear only for a live, executable hitch request; cancelled, stale or unhitch requests must not expose it. Record Player.log, work settings and a screenshot of the right-click menu. The WorkDispatch01 NonScanJob diagnostic gizmo is not included.

| ID | Action | Acceptance |
|---|---|---|
| T00 | Create a pending hitch request and check automatic Handling dispatch | WorkGiverDef/Handling registration is correct; a colonist with Handling enabled receives the job; if no job is assigned, record work settings, reservations, animal state and path conditions |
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
| T12 | Select a colonist, right-click a cart with a pending hitch request, use the manual hitch option; then cancel the request or change it to an unhitch request | Only live hitch requests expose the option; the selected colonist runs the shared JobDriver; cancelled/stale requests cannot execute; unhitch requests do not expose a manual hitch option |

Each result: ID, environment versions, steps, actual values/logs, pass/fail/not run, reproduction and corrective commit. No real pass records yet.
