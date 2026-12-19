# Alpha 1 安装与测试 / Installation and test guide
版本：0.1.0-alpha.1。目标实际游戏 RimWorld 1.7.9790 + Medieval Overhaul；编译参考为公开 RimRef 1.7.5028 / Harmony 3.0.0-rc.2。**仅实验测试，不建议用于唯一主存档。**

## 安装 / Install
1. 备份存档和 ModsConfig.xml；关闭游戏。先使用独立测试存档或新殖民地。
2. GitHub Actions 的 MFSF Alpha 1 package 产物 MFSF-Alpha1-RW17 是外层下载包；打开后有 MFSF-Alpha1-RW17-<commit>.zip 和 SHA256SUMS.txt。可用 PowerShell Get-FileHash -Algorithm SHA256 校验内层 ZIP。
3. 解压内层 ZIP，将 Medieval-Stealth-Framework 文件夹放到 RimWorld/Mods/，不要套多一层。确认 About/About.xml、LoadFolders.xml、1.7/Assemblies/MedievalStealth.dll 均存在。
4. 在 RimSort 或游戏内启用，放在实际游戏必需框架之后；如运行环境使用独立 Harmony provider，应使用与 1.7 实际运行时相容的版本，不要把编译引用 DLL 或旧 Harmony 随意复制进 Mod。MO 不是强制依赖。
5. 首次先关闭 MFSF 总开关进行加载测试；检查主菜单红字、Def 加载、游戏内设置。设置保存后逐项启用，不要同时打开全部实验开关。默认 core、巡逻开，其余实验功能默认关。可在设置中恢复默认值。

## 测试顺序 / Test matrix
| ID | 启用项目 | 验收观察 |
|---|---|---|
| A01 | Mod 已安装、总开关关闭 | 新档与备份档进入地图；无持续红字，普通工作/战斗和原版迷雾不受影响 |
| A02 | 总开关开启，其他实验开关关闭 | 地图初始化、保存/读档；探索状态保留、普通工作正常 |
| A03 | 迷雾预览、Pawn 隐藏 | 不同地图范围、盟友、敌对/中立/野生动物；失联、读档、设置刷新不闪现；墙和屋顶 |
| A04 | 潜行、NPC 潜行、攻击暴露、听觉（逐项） | 征召切换、速度、光照植被掩体、声音与实际视觉分离；进入潜行后健康页出现“潜行”Hediff，退出/取消征召/倒地/关闭设置后消失；视野内（含视野锥与视线）发现时间与距离无关，只随移动/潜行与光照变化；正常光照下目标无论潜行、掩体或植被，最迟约 3 秒必确认（设置可调“最长发现时间”）；黑暗按亮度延长该上限（默认全黑约 12 秒），潜行只对视野盲区生效 |
| A05 | 战斗目标过滤，既有攻击失联限制，有限搜索（逐项） | 有合法替代目标、原版任务正常、攻击失联不读实时目标位置、重获确认、无循环取消和 idle |
| A06 | 延迟袭击通知 | 未发现不通知、发现后通知、不可识别信件原版处理；通知不追踪实体 |
| A07 | 巡逻 | 无实物路标、创建/编辑/多路线/优先级/Loop/PingPong、手动征召及工作模式、编辑中断与存读档 |
| A08 | 瞭望塔 | 3×3 占地/绘制、中心格驻守、征召攻击仅原版 LOS、自动驻守单塔开关、换岗/中断、离岗/失能/拆除；检查九格寻路、遮挡与 Pawn 贴图层次 |
| A09 | 乌鸦塔 | MO 食物、实际营养、搬运预约、补给中断、耗尽/恢复、拆除、读档；原版“存储”页签的 ThingFilter 食物筛选（分类树、搜索、允许/禁止、复制粘贴），补给只搬被允许的食物并随存档保存 |
| A10 | 设施侦察及报警 | 普通墙和屋顶穿透，天然岩石/厚岩顶阻挡，确认进度，敌群合并、冷却；不会穿墙射击 |
| A11 | 全部预期功能 | 参考 docs/M7-performance-test.md 同档 A/B，观察 P95/P99/最大、TPS、GC、攻击任务取消与 idle |
| A12 | 安全移除 | 仅备份测试档：按 SAFE-REMOVAL.md 清理、另存、退出移除再读档；直接卸载独立测试，失败恢复备份 |
| A14 | 望远镜（MFSF_Telescope，需 MO 配方或调试生成） | 物品栏携带后 Gizmo 出现/停止；地图选格含迷雾区与直径 15 格轮廓；180 ticks 瞄准进度条与原地面向；持续观测视野、LOS 遮挡/临时障碍恢复、瞭望塔高架、瞭望中同时使用望远镜并自动恢复瞭望、盟友共享/私用网格、重叠并集；取消/移动/攻击/击倒/失能/死亡/丢物/离图/丢望远镜中断撤销；存读档恢复；NPC 携带与自动使用/战斗中断/设置关闭；无 CE 武器参数改动 |

## 反馈 / Report
记录游戏准确版本、MFSF BUILD-MANIFEST.json 的 source_commit、完整 ModsConfig.xml、Player.log、发生步骤及截图（如有）。若使用后续集成审计候选，在 Mod Settings 常规区点击“输出运行时接口诊断”，将 [MFSF] runtime integration audit 一并提供；not observed 仅表示未观察到绑定，不代表所有可选接口必然出错。优先报告启动或读档红字、Pawn idle、持续任务中断、不可见敌方被攻击或仍能看到信息、严重性能尖峰；性能报告在设置“渲染及性能预算”中手动输出。若发现任何无法恢复的存档异常，停止使用该测试档并恢复备份。真实游戏中的可用性由以上测试证明，不能仅以 CI 编译成功替代。

## 已知限制 / Known limitations
新版已改用静态贴图：瞭望塔为 3×3 占地的石材塔贴图（绘制 3×4.39 格，仅可用石材，四方向同图），乌鸦塔为 1×1 占地、绘制 1 格宽 3 格高的像素风木屋乌鸦塔贴图；默认造价翻倍为 90/150 木材；已有显式自定义造价不自动改写（若需新默认值请关闭覆盖或重置设置）；旧 b7e6372f 基线仍为临时木凳图。更新已有测试档之前，先拆除旧 1×1 瞭望哨与未完成的蓝图/框架并另存，以免扩大占地时与周围建筑重叠。新版的绘制层、中心格驻守及九格占地需实测；工作优先级换岗不是无缝交接。悬停、目标预览、原版信件和渲染反射 hook 尚待实际运行验证；战斗特效、飘字、声音、其他事件提示和第三方 UI 未全面覆盖。AI 既有任务限制仅针对明确原版自主 NPC 攻击任务；其他任务/动物/第三方 AI 未保证。静态地形建筑为实时状态，不保存历史快照。安全卸载预检仅覆盖可访问已知对象，不能保证直接移除无损；没有真实 MO 性能数据。请勿将 Alpha 当作正式发布。

### A03a — 地图指示与伤害飘字（可选实验开关）
先开启迷雾和单位隐藏，再分别开启伤害飘字、地图指示过滤。比较已确认/未确认 Pawn、玩家殖民者、普通格子标记、世界地图提示及切换地图；检查实际战斗伤害、弹道、爆炸、声音、信件与任务导航不变。使用运行时接口诊断确认适配绑定；单独记录信件跳转/第三方提示仍可能泄漏的位置，不能视为全覆盖。

### A09 — 乌鸦塔食物设置（原版存储页签）
- 选中玩家乌鸦塔，打开原版“存储”页签：分类树、搜索、允许/禁止与复制/粘贴均为原版 ThingFilter 界面，筛选树只显示可接受的食物（药物、尸体、非食物不会出现）。新建塔按全局默认分类初始化（植物与肉类允许、餐食禁止）。
- 补给验证：只搬运被允许的食物；在存储页签禁止某分类或具体食物后搬运工不会拿取；允许餐食后可搬运餐食；药物、尸体、非食物始终不接受。
- 存档验证：修改筛选后保存读档，筛选保留；旧存档中的乌鸦塔读取时按当前全局默认分类重建筛选。

### A14 — 望远镜
- 获得方式：MO 环境在 `DankPyon_Workbench` 用秘银 15 + 铁 15 制作（需 `DankPyon_Engineering`、Crafting 6、3000 ticks）；无 MO 时可调试生成 `MFSF_Telescope` 放入物品栏（右键地面物品“拾取到物品栏”）。确认物品不是武器/服装：不占槽位、不卸原武器、CE 下计入携带重量。
- 观测：选中携带望远镜的殖民者（征召/非征召均可，地面/瞭望塔均可），点击“望远观测”，悬停任意有效格（含迷雾区）只显示直径 15 格（半径 7 格）轮廓与方向线，不泄露迷雾内敌人/建筑；点击后原地站立、面向目标、原版进度条 180 ticks，随后持续观测并点亮直径 15 格内 LOS 通过的所有格子。切换目标应重新瞄准 180 ticks；取消/停止立即撤销视野。
- 瞭望同时使用：让一名守卫在瞭望塔上执行瞭望工作，在观测状态下点击“用望远镜观测”并选格，确认瞭望塔视野/高架仍有效、岗位未释放；停止观测后守卫自动恢复瞭望；征召或禁用/摧毁瞭望塔时按原规则处理。
- LOS 与遮挡：墙、关闭的门、山体阻挡；部分遮挡只亮未遮挡格；在观测路径上放置/移除临时障碍（门开关、建筑）应自动撤销/恢复，无需重瞄且不中断；天然岩石/厚岩顶在高架规则下仍阻挡。
- 共享与重叠：开启盟友共享时同阵营/盟友按现有规则共享；关闭时只照亮己方网格与迷雾记忆；两台望远镜重叠视野取并集，停止其中一台不影响另一台。
- 中断与存读档：分别测试移动、攻击、征召攻击、击倒、失能、死亡、丢弃望远镜、离开地图、Job 被替换，均应立即撤销视野且无残留；瞄准中/观测中存读档后恢复目标、进度与视野来源，无幽灵视野或重复注册。
- NPC：新生成的中世纪及以上敌对/防守战斗 NPC 按概率携带（非全部、非商队/访客默认），空闲时自动观测、切换方向、到时长结束进入冷却；战斗中立即中断；关闭“NPC 自动使用”后不再开始观测。
- 性能：观察无望远镜使用者时无额外周期开销；多望远镜+瞭望塔+CE 大规模战斗下用性能报告确认 `telescope*` 计数与 `TelescopeUpdate` 阶段无异常尖峰。
- 素材：当前望远镜物品与手持叠加层为透明占位（许可阻塞，见 docs/telescope-assets.md）；游戏内不应出现不可见幽灵 Mote，Gizmo 使用原版图标。获得授权贴图后再验证四方向手持渲染、瞭望塔高架层次、CE 武器绘制与 Waylith 兼容。

### A13 — 盟友共享与调度预算
- 两个盟友与己方覆盖重叠，直接盟友可共享地形及目标情报，中立和间接盟友不可。结盟、解盟、关闭共享后比较实时权限、分块画面与已探索记忆。检查关闭渲染时探索仍被记录、保存/重载仍保留记忆。初次覆盖导入与分块渲染可能滞后。
- 分别测试普通Pawn、设施、遮挡重建三类预算；同档改变预算进行A/B。密集单位、门开关、移动和大视野条件下，记录发现时间、确认过期、失联及P95/P99。不得为了通过测试自动延长接触租约。
- 在设置窗口末尾检查“设置一致性检查”。提示仅供诊断，不自动打开依赖或改变数值。采样间隔不小于确认有效间隔、基础发现速率为0、全部地图范围关闭、乌鸦塔补给类别全关或消耗为0时，应显示相应提示。

---

# Alpha 1 installation and test guide (English)

Version: 0.1.0-alpha.1. Intended runtime: RimWorld 1.7.9790 + Medieval Overhaul; public compile references: RimRef 1.7.5028 / Harmony 3.0.0-rc.2. **Experimental testing only; do not use your sole primary save.**

## Install
1. Back up saves and ModsConfig.xml; close the game. Start with an independent test save or a new colony.
2. GitHub Actions MFSF Alpha 1 package artifact MFSF-Alpha1-RW17 is the outer download. It contains MFSF-Alpha1-RW17-<commit>.zip and SHA256SUMS.txt. Use PowerShell Get-FileHash -Algorithm SHA256 to verify the inner ZIP.
3. Extract the inner ZIP and place Medieval-Stealth-Framework directly in RimWorld/Mods/ without an extra nested directory. Verify About/About.xml, LoadFolders.xml and 1.7/Assemblies/MedievalStealth.dll.
4. Enable in RimSort or the game after required runtime frameworks. If using a separate Harmony provider, use a version compatible with the actual 1.7 runtime; do not copy build-reference DLLs or old Harmony into the mod. MO is not a mandatory dependency.
5. First test loading with the MFSF master switch off. Check main-menu errors, Def loading and in-game settings. Save settings and enable features individually, not every experiment together. Core and work patrol default on; other experiments default off. Settings can be reset.

## Test matrix
| ID | Enabled features | Acceptance observations |
|---|---|---|
| A01 | Installed, master switch off | New and backed-up saves enter a map; no persistent errors; ordinary work/combat and native fog unaffected |
| A02 | Master on, other experiments off | Map initialization, save/load; exploration persists, ordinary work continues |
| A03 | Tactical fog, Pawn concealment | Map scopes, allies, hostile/neutral/wildlife; no flashes on lost contact, loading or settings refresh; walls and roofs |
| A04 | Sneak, NPC sneak, attack exposure, hearing individually | Draft transitions, speed, lighting/plants/cover, sound separate from visual confirmation; Health tab shows a "sneaking" hediff while active and removes it on exit/undraft/downed/settings-off; detection time inside sight (cone plus line of sight) is independent of distance and depends only on movement/sneak and light; targets inside the sight cone with line of sight are confirmed within about 3 s in normal light regardless of sneak, cover or plants (configurable Maximum detection time); darkness extends that cap by light level (about 12 s at full dark by default), so sneak only works in blind spots |
| A05 | Combat targeting, existing attack guard, limited search individually | Legal alternatives, native jobs continue, no live position tracking after lost contact, reacquisition, no repeated cancellation or idle |
| A06 | Delayed raid notice | No notice before discovery, notice on discovery, unrecognized letters use native handling; no entity tracking |
| A07 | Patrol | No physical markers; creation/edit/multiple routes/priority/Loop/PingPong; drafted and work modes, edit interruption, save/load |
| A08 | Lookout | 3×3 footprint/drawing, center-cell staffing, drafted attacks use native LOS, per-post automatic staffing, shifts/interruption/withdrawal/incapacity/demolition; nine-cell pathing, cover and Pawn draw layers |
| A09 | Watchcrow | MO foods, actual nutrition, hauling reservations, refill interruption, depletion/recovery, demolition, save/load; per-tower food filter through the vanilla Storage tab (ThingFilter tree, search, allow/forbid, copy/paste), hauling only accepted foods, persisted in saves |
| A10 | Facility reconnaissance and alarms | Penetrates ordinary walls/roofs, natural rock/thick roofs block; confirmation progress, group coalescing, cooldown; no shooting through walls |
| A11 | Intended features | Same-save A/B per docs/M7-performance-test.md; P95/P99/max, TPS, GC, job cancellation and idle |
| A12 | Safe removal | Backed-up test save only: follow SAFE-REMOVAL.md, clean up, save separately, exit, remove, reload; independent direct removal test, restore backup on failure |
| A14 | Telescope (`MFSF_Telescope`, MO recipe or dev spawn) | Gizmo appears/stops when carried; cell targeting incl. fog and diameter-15 outline; 180-tick aim bar and facing; continuous reveal, LOS occlusion/temporary obstacle recovery, lookout elevation, simultaneous lookout + telescope use with automatic watch resume, ally sharing/private grid, overlap union; cancel/move/attack/down/incapacitated/death/drop/leave-map/telescope-loss interruption withdraws sight; save/load restore; NPC carrying and auto-use/combat interruption/setting off; no CE weapon parameter changes |

## Report
Record exact game version, source_commit in MFSF BUILD-MANIFEST.json, complete ModsConfig.xml, Player.log, reproduction steps and screenshots if relevant. In later integration-audit candidates, use the General settings runtime integration report button and include [MFSF] runtime integration audit. "not observed" means a binding was not observed, not necessarily that every optional interface failed. Prioritize startup/load errors, Pawn idle, repeated job interruption, attacks against invisible enemies, leaked information and severe performance spikes. Output the performance report manually in Rendering and Performance Budget settings. Stop using a test save and restore its backup if an unrecoverable save problem appears. Runtime usability must be demonstrated by these tests, not CI compilation alone.

## Known limitations
The facilities now use static sprites: the 3×3 lookout uses a stone tower sprite (drawn 3×4.39 cells, stone Stuff only, identical in all four rotations) and the 1×1 watchcrow uses a pixel-art wooden crow-tower sprite drawn 1 cell wide and 3 cells tall above its footprint. Default costs doubled to 90/150 wood; explicit existing custom costs are not overwritten (disable overrides or reset settings for defaults). Old b7e6372f baseline used stool placeholders. Before updating a test save, dismantle old 1×1 lookouts and unfinished blueprints/frames, then save separately to avoid expanded footprints overlapping nearby buildings. Draw layers, center-cell staffing and nine-cell footprint require runtime verification; work-priority staffing is not a seamless handoff. Hover, target previews, native letters and rendering reflection hooks require runtime validation. Combat effects, floating text, sounds, other events and third-party UI are not completely covered. Existing AI job restrictions target identifiable native autonomous NPC attacks only; other jobs/animals/third-party AI are not guaranteed. Static terrain/buildings remain live state, without historical snapshots. Safe-removal preflight covers accessible known objects only, not guaranteed lossless direct removal; no real MO performance measurements. Alpha is not a stable release.

### A03a — Target markers and floating damage text (optional experiments)
Enable fog and Pawn concealment, then damage text and target marker filters separately. Compare confirmed/unconfirmed Pawns, player colonists, ordinary cell markers, world-map hints and map switching. Check that damage, projectiles, explosions, sounds, letters and quest navigation remain unchanged. Use the runtime integration audit to verify adapter binding; separately record letter jumps/third-party hints that can still expose positions. Do not treat these as complete coverage.

### A09 — Watchcrow food settings (vanilla Storage tab)
- Select a player watchcrow tower and open the vanilla Storage tab: the category tree, search, allow/forbid and copy/paste controls all come from the vanilla ThingFilter window, and the tree only shows acceptable foods (drugs, corpses and non-food never appear). New towers initialise from the global default categories (plants and meat allowed, meals forbidden).
- Hauling: only allowed foods are hauled; forbidding a category or a specific food in the Storage tab stops hauling it; allowing meals permits meal hauling; drugs, corpses and non-food are never accepted.
- Save/load: the filter persists across saves; watchcrow towers in older saves rebuild it from the current global default categories.

### A14 — Telescope
- Acquisition: with MO, craft at `DankPyon_Workbench` from 15 mithril (`Plasteel`) + 15 iron (`DankPyon_IronIngot`) with `DankPyon_Engineering`, Crafting 6, 3000 ticks; without MO, dev-spawn `MFSF_Telescope` into inventory (or right-click a ground item and pick it up). Confirm it is not a weapon/apparel: no slot, original weapon stays equipped, CE counts its carried weight.
- Observation: select a colonist carrying a telescope (drafted or not, ground or lookout), click "Observe through telescope". Hovering any valid cell (including fog) shows only the diameter-15 (radius-7) outline and direction line, leaking no fogged enemies/buildings. Clicking stands still, faces the target, shows the native 180-tick progress bar, then continuously reveals all cells within diameter 15 passing LOS. Switching targets restarts the 180-tick aim; cancel/stop withdraws vision immediately.
- Lookout + telescope: have a guard working the watch on a lookout tower start observing through a telescope; confirm the tower sight/elevated rule stays active and the post is not released, and that the guard automatically resumes watching after stopping; draft or disable/destroy the tower to check existing rules.
- LOS and occlusion: walls, closed doors and rock block; partial occlusion reveals only unoccluded cells; placing/removing temporary obstacles on the ray path (doors, buildings) withdraws/restores automatically without re-aiming or interrupting; natural rock/thick roof still blocks under elevated rules.
- Sharing and overlap: with ally sharing on, same faction/allies share per existing rules; with telescope sharing off, only the owner's grid and fog memory are lit; two overlapping telescopes union and stopping one does not withdraw the other.
- Interruption and save/load: test move, attack, drafted attack, downing, incapacitation, death, dropping the telescope, leaving the map and job replacement — each withdraws vision with no residue; save/load mid-aim and mid-observation restores target, progress and source with no ghost vision or duplicate registration.
- NPC: newly generated medieval+ hostile/defender fighter NPCs carry probabilistically (not all; traders/ordinary visitors excluded by default), auto-observe when idle, rotate direction, end after duration and enter cooldown; combat interrupts immediately; turning off "NPC auto-use" stops new observations.
- Performance: confirm no extra periodic cost without telescope users; under many telescopes + lookouts + large CE battles check `telescope*` counters and the `TelescopeUpdate` phase for spikes in the performance report.
- Art: item and handheld overlay are transparent placeholders (licensing blocker, see docs/telescope-assets.md); no invisible ghost Mote should appear in game and Gizmos use vanilla icons. After authorized textures are supplied, verify four-direction handheld rendering, lookout elevated layers, CE weapon drawing and Waylith compatibility.

### A13 — Allied sharing and scheduling budgets
- Test two overlapping allies and own coverage: direct allies share terrain and target intelligence, not neutral or indirect allies. Compare live authorization, chunked visuals and explored memory after alliance formation, revocation and disabling sharing. Verify exploration recording with rendering off and preservation on save/reload. Initial coverage import and chunk rendering can lag.
- Test normal Pawn, facility and dirty-mask rebuild lanes separately; A/B budgets with the same save. Record discovery time, confirmation expiry, lost contact and P95/P99 with dense units, door changes, movement and large sight ranges. Do not automatically extend contact leases to pass the test.
- Check Settings consistency checks at the end of the settings window. These are advisory only; they do not automatically enable dependencies or alter values. Warnings should appear when sample interval is not less than the contact max gap, base detection rate is zero, all map scopes are off, or all watchcrow default food categories are disabled or consumption is zero.
