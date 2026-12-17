# MedievalVehicle — Real Draft Animals (MVRDA) 项目完整开发历程
# Complete Project Development History

> 文档用途：这是 MVRDA 项目的可读总历史与决策索引，记录项目起因、用户冻结需求、技术路线、各里程碑、贴图决策、编译/测试证据及未解决事项。详细源码级检查点和逐提交记录仍保存在同目录 DEVELOPMENT.md；运行验收清单保存在 Tests/RUNTIME-ACCEPTANCE.md。
>
> Purpose: This is the readable project history and decision index. It records the origin, frozen requirements, technical direction, milestones, artwork decisions, build/test evidence and unresolved work. Detailed source-level checkpoints and commit records remain in DEVELOPMENT.md; runtime acceptance cases are in Tests/RUNTIME-ACCEPTANCE.md.

**当前状态 / Current status（2026-12-15）**

- MVRDA 0.2.0-alpha 的 HorseCal01 + PackVisual01 + WorkDispatch01 组合测试包已编译、打包，并通过 XML/ZIP/资源完整性检查；CI run 49436956682 两种 DLL 构建均为 0 warnings、0 errors。
- WorkDispatch01 将待处理申请改为地图索引驱动的 NonScanJob，并增加 WorkGiver 启动验证与开发者诊断。真实游戏是否接单仍须执行 T00 验收。
- 本地测试包：`MVRDA-0.2.0-alpha-GAMEPLAY-TEST-HorseCal01-PackVisual01-WorkDispatch01.zip`，680380 bytes，SHA256 `3ea11653ba4bf63e92f0842f65abbd1f165748b3091ba717fcaa260ec24d5dca`。保留14张临时 v0.1.7 去牲畜贴图及已批准的 HorseCal01/PackVisual01；不包含旧 DLL/旧玩法代码。
- 尚未在 RimWorld 实际运行：不能宣称 23 个核心 Harmony Hook 已在游戏中成功应用，也不能宣称殖民者已接单、上挽/卸挽、需求、远行、存读档、PackVisual01 或兼容性已经通过。
- Current candidate: MVRDA 0.2.0-alpha HorseCal01 + PackVisual01 + WorkDispatch01 has compiled, packaged and passed XML/ZIP/asset-integrity checks; both CI DLL builds in run 49436956682 report 0 warnings and 0 errors.
- WorkDispatch01 dispatches pending requests from the map-local index through NonScanJob and adds startup verification plus developer diagnostics. Actual colonist job assignment still requires T00 in-game acceptance.
- Local test package: `MVRDA-0.2.0-alpha-GAMEPLAY-TEST-HorseCal01-PackVisual01-WorkDispatch01.zip`, 680380 bytes, SHA256 `3ea11653ba4bf63e92f0842f65abbd1f165748b3091ba717fcaa260ec24d5dca`. It preserves 14 temporary v0.1.7 animal-free sprites and approved HorseCal01/PackVisual01; no legacy DLL or gameplay code is included.
- It has NOT been run in RimWorld. Do not claim the 23 core Harmony hooks have successfully applied in-game, or that a colonist has accepted work, hitching/unhitching, needs, caravans, save/load, PackVisual01 or compatibility passed.

---

## 1. 项目起因与范围 / Origin and scope

### 中文

项目目标是让 RX97 Medieval Vehicle: Cammel 中的马车和牦牛车使用真正的动物役畜，而不是把动物画在车上并通过虚拟燃料/组件模拟牵引。开发对象是原有车辆的兼容性补丁，不是另造一套车辆 Mod。

项目范围明确为：
- RX97_HorseCart：使用两头真实动物作为役畜。
- RX97_YackCart：使用两头真实动物作为役畜。
- RX97_Cammel：原版是两名殖民者操作的人力车，保留原有两名人力操作员需求、速度与机制，不把人类转换成役畜，也不改成“核动力役畜”。
- 其他 Vehicle Framework 车辆不应受到全局行为改变。

项目经历了“寻找现成驮畜牵引车辆 Mod → 检查 RX97 现有车辆定义 → 恢复并审计旧补丁 → 决定重做轻量化 1.7 补丁”的过程。用户允许重做，不要求保留旧补丁的错误内部架构。

### English

The goal is to make the horse cart and yak cart in RX97 Medieval Vehicle: Cammel use actual animal pawns as draft animals, rather than baked-in animal sprites and simulated traction through fake fuel/components. This is a compatibility patch for existing RX97 vehicles, not a separate vehicle mod.

Scope:
- RX97_HorseCart: two actual animal pawns as draft animals.
- RX97_YackCart: two actual animal pawns as draft animals.
- RX97_Cammel: the original two-human handcart remains unchanged, including its two human operators and original mechanics. Humans are not converted into draft animals; no “nuclear-powered draft animal”.
- Other Vehicle Framework vehicles must not receive global behavior changes.

The work evolved from searching for an existing pack-animal cart mod, inspecting RX97 definitions, recovering/auditing the previous patch, and then rebuilding a lightweight RimWorld 1.7 compatibility patch. The user explicitly allowed a rewrite rather than preserving flawed legacy internals.

---

## 2. 冻结的核心设计要求 / Frozen core design requirements

### 中文

1. **真实役畜与岗位**
   - 马车和牦牛车各有左右两个独立役畜岗位，每个岗位一只真实动物 Pawn。
   - 役畜使用 Vehicle Framework 原生角色/持有容器；不建立第二套私有 ThingOwner，不复制 Pawn，不重复登记 WorldPawns。
   - 驭手仍是原车的人类驾驶岗位。役畜不能替代驭手；两只合格役畜和原有驭手都满足时车辆才可正常移动。
   - 选择动物只建立申请，不得瞬间上挽。

2. **真实牵引与上挽**
   - 殖民者必须实际走到动物身边，使用原版牵绳/牵引流程，将动物牵到车辆附近。
   - 到达车辆旁后执行计时上挽工作；仅在工作完成、请求令牌有效、动物/车辆/殖民者状态均通过复核后，才把同一只 Pawn 转入对应岗位。
   - 中断、取消、路径失败、动物受伤/倒地、车辆移动或请求过期都不能提前完成上挽；必须释放正确的牵绳和预订。
   - 卸挽同样由殖民者执行计时工作；紧急释放、死亡、车辆销毁等仍尊重 VF 原生安全生命周期。

3. **轻量化生理需求**
   - 使用动物原生饥饿、休息、健康、年龄和死亡机制。
   - 不添加虚假干草燃料、无限饲料、凭空恢复营养、额外耐力条、复杂牵引力/体型/地形公式或每 Pawn 自定义 Tick。
   - 只有在实际饥饿且缺营养时才检查车内食物；实际进食必须真实扣除库存。
   - 行进消耗休息；停车时才允许正常休息恢复。世界地图夜间休息应使用 VF/原版机制做窄范围适配。
   - 不做全地图/全远行队高频扫描，不复制旧补丁每30 Tick 的全局修复循环，不手动重复 Pawn.Tick。

4. **兼容性与存档**
   - 原有 RX97 车辆 Def 原位补丁；保留原驾驶员、乘客、货物、轮子、质量、速度、尺寸及组件索引。
   - 保留原版人力车与普通 VF 车辆。
   - 尽可能复用 VF 的远行队、地图切换、持有、缓存和 Pawn 生命周期；不得重复生成或注册役畜。
   - 对旧存档的空岗位初始化与旧私有容器版迁移必须区分；不能承诺旧版私有 Holder 车辆可直接热替换迁移。

5. **绘制与美术**
   - 动物通过 PawnRenderer/Vehicle Framework 角色绘制，不把役畜永久烘焙进车身贴图。
   - 车辆四方向锚点独立配置；保留原车体货物层与遮罩。
   - 正式车辆贴图必须以 RX97 原始贴图为基础，保留原版线重、投影、比例、轮廓和画布；不得把被否决的生成图作为正式素材。
   - 用户后来批准仅在玩法测试包中临时使用 v0.1.7 的14张去牲畜图/遮罩；不恢复旧 DLL 或旧玩法代码，不将第三方衍生素材提交公共仓库。
   - 上挽时显示原生动物驮载装备层是独立的 PackVisual01 视觉扩展，不生成真实装备、物品、负重或坐骑状态。

### English

1. **Actual draft animals and roles**
   - Horse and yak carts each have two independent left/right draft roles, one real animal Pawn per role.
   - Use native Vehicle Framework roles/holders. No second private ThingOwner, Pawn duplication or duplicate WorldPawns registration.
   - Keep the original human driver role. Draft animals do not replace the driver; normal movement requires two eligible draft animals plus the original driver.
   - Selecting an animal creates a request only; it must never hitch instantly.

2. **Physical leading and hitching**
   - A colonist physically walks to the animal, uses vanilla rope/leading behavior and leads it to the cart.
   - At the cart, a timed hitch job runs. Only after completion and revalidation of request token, animal, cart and worker may the same Pawn transfer into the designated role.
   - Interruption, cancellation, path failure, animal injury/downing, cart movement or stale requests must not complete the hitch; release the correct rope and reservations.
   - Unhitching is also a timed colonist job. Emergency release, death and vehicle destruction retain VF's native safety lifecycle.

3. **Lightweight biological needs**
   - Use native animal hunger, rest, health, age and death.
   - No fake hay fuel, infinite feed, fabricated nutrition recovery, extra stamina bar, complex traction/body-size/terrain formula or custom per-Pawn ticking.
   - Inspect vehicle cargo for food only when the animal is hungry and lacks nutrition; actual eating must reduce inventory.
   - Travel consumes rest; parked animals may recover through normal rest. World-map night rest uses narrow VF/vanilla integration.
   - No frequent global map/caravan scans, no legacy every-30-tick repair loop and no duplicate Pawn.Tick.

4. **Compatibility and saves**
   - Patch existing RX97 vehicle defs in place; preserve original driver, passenger, cargo, wheels, mass, speed, size and component indices.
   - Preserve the original human handcart and ordinary VF vehicles.
   - Reuse VF caravan, map transition, holder, cache and Pawn lifecycle; never duplicate/register draft pawns twice.
   - Distinguish adding empty roles to an existing vanilla RX97 save from migrating an old private-holder version; do not promise hot migration of legacy private-holder carts.

5. **Rendering and art**
   - Render animals through PawnRenderer/Vehicle Framework roles; do not bake the draft animals permanently into cart textures.
   - Configure cardinal anchors independently and preserve original cargo layers/masks.
   - Final art must derive from original RX97 textures, preserving style, projection, proportions, outlines and canvas. Rejected generated artwork is not approved content.
   - The user later approved temporary reuse of 14 animal-free v0.1.7 sprites/masks in gameplay test packages only. Do not restore legacy DLL/gameplay code or commit third-party derivative art to the public repository.
   - Showing the native animal-pack overlay while hitched is a separate PackVisual01 visual feature; it creates no real apparel, item, mass or mount state.

---

## 3. 旧版本恢复与反编译审计 / Legacy recovery and IL audit

### 中文

- 恢复到 Library 的旧测试包：MedievalVehicle_RealDraftAnimals_1.5_v0.1.7_WorldPawnFix_Playtest.zip，645,697 bytes，SHA256 9ec81af92c6ed1fd69d4d58bf8eb2266e995af20574aa18944406050abc3c492。
- 该包包含 DLL、README、XML、本地化和去牲畜贴图；不是原始 C# 源码，也不是后续 1.6 移植的完整源码。
- 对 DLL 做 ECMA-335 元数据与 CIL 级审计：80 个 MethodDef、2,432 行解析结果。明确发现旧版使用私有 ThingOwner、每30 Tick 扫描地图/远行队、反复重新附着 Pawn、额外 HolderTick，以及世界地图重复转移/需求修复逻辑。
- 结论：保留旧版的有用玩法目标（两只大型真实役畜、无虚假燃料、独立驭手/货物、条件不满足时停止），不复制旧版私有 Holder、瞬间上挽、重复 Tick 和全局扫描。
- 同时审计 VF develop 提交 68a297416fdc0ee6137e8080baed64dd1054058d 的关键角色持有、TryAddPawn、TryRemovePawn、DisembarkPawn、自动分配、远行队和 Pawn 生命周期 API。
- 历史分支 medieval-real-draft-animals-v01（2026-09-01，旧 1.5 私有容器架构）保留作历史参考；当前唯一开发主线是 Rimworld-Project/main/MedievalVehicle-RealDraftAnimals，不把旧分支直接合并为新架构。

### English

- Recovered the Library test archive MedievalVehicle_RealDraftAnimals_1.5_v0.1.7_WorldPawnFix_Playtest.zip (645,697 bytes; SHA256 9ec81af92c6ed1fd69d4d58bf8eb2266e995af20574aa18944406050abc3c492).
- It contains a DLL, README, XML, localization and animal-free sprites; it is not original C# source and is not the complete source of the later 1.6 port.
- Audited ECMA-335 metadata and CIL: 80 MethodDef rows and 2,432 lines of resolved output. Confirmed legacy private ThingOwner, global map/caravan scans every 30 ticks, repeated Pawn reattachment, extra holder ticking and world-map transfer/needs repair logic.
- Decision: retain useful gameplay goals (two large real draft animals, no fake fuel, separate driver/cargo, stop when requirements fail), but do not copy private-holder architecture, instant hitching, duplicate ticking or global scans.
- Also audited key role ownership, TryAddPawn/TryRemovePawn/DisembarkPawn, auto-assignment, caravan and Pawn lifecycle APIs in VF develop commit 68a297416fdc0ee6137e8080baed64dd1054058d.
- Historical branch medieval-real-draft-animals-v01 (2026-09-01, old RW1.5 private-holder architecture) remains historical reference. The sole active development line is Rimworld-Project/main/MedievalVehicle-RealDraftAnimals; do not merge the old architecture wholesale.

---

## 4. 按里程碑的开发时间线 / Milestone timeline

### M0 — 输入恢复、范围和架构审计 / Input recovery, scope and architecture audit

- 确认原 RX97 压缩包 3040815967.zip，SHA256 5d87bc13e08f546547976d3ea11a71730ca4690a1da8dfff6d528d7437e47c79；packageId RX97.Medieval.Cart.Cammel。原包声明支持 1.4–1.6，1.7 加载必须实测。
- 确认 HorseCart、YackCart 原本带有假动物部件与 Hay FueledTravel；RX97_Cammel 是两人操作的人力车。
- 建立旧版 IL 审计 AUDIT-v0.1.7.md，冻结轻量化和真实牵引要求。
- Result: requirements and reference audit established; no 1.7 runtime implementation yet.

### M1 — 请求、牵引和定时上挽 / Requests, leading and timed hitch

主要源代码与提交：
- c2474db54b43a28a728edaa4aa73a821870f60b1：初始纯岗位资格策略。
- e44612a65389b1fb273d158e87b1d70f322d44d8：地图级上挽请求索引、请求令牌、槽位/动物唯一性与存档引用。
- 0e8f6c0ea1b870dc7af9a490b552595b37cbce52：WorkGiver 只选择有效待处理申请，检查动物/车辆预订、可达性与接近点。
- 3662ffdea8e16a4aba75915f232f65ffa26ba936：基础 JobDriver，使用原版牵绳 Toils，等待真实到达并执行计时工作；180 tick 上挽与300 tick牵引等待为临时默认值，不是用户指定的平衡值。
- a2d594b561781e64822e5e52b396763deb99eff3：具体上挽 JobDriver 接入实际岗位转移。

关键结果：上挽设计不再瞬间传送。此阶段主要是源码实现，尚未构成可玩版本。

### M2 — VF 原生持有、岗位分配、卸挽与需求 / Native VF ownership, role assignment, unhitching and needs

- b7dc5d5ce883f4fb8f39a25d8725058fd442efc9：DraftRoleTransfer 通过 VF 原生 TryAddPawn(Pawn, VehicleRoleHandler) 转移真实 Pawn，检查真实 Holder 身份，不信任返回布尔值；不另建私有 Holder。
- f8171cb8ec568a15e6537694c309eee3f6754bd0：目标车辆范围内的岗位资格与转移保护。
- c1e5f33591eb8aa7b5fe59edbbd3487446e270e2：座位自动分配、对话框确认、乘客面板直接转移的窄范围保护；普通车辆/人类岗位保持原逻辑。
- 2f1d9a62d7ffc892a19589298613b707074c42fe：只替换 VF 五小时闲置自动卸载中的目标车辆行为，保留紧急 DisembarkAll 语义。
- c7f31d44e8f34a8925c27260e9fab292010139e4：上挽/卸挽请求操作类型与冲突令牌。
- 93962d00575e1c86d98ec75719bbf97be3a21689：WorkGiver 支持卸挽申请。
- 6d63bae942f86c6103187c942dcaffe5bdef1d82：通过 VF 原生 DisembarkPawn 执行安全释放。
- 7f0c07d120ec2df8a1848097f8920041d1ad4e1c：定时卸挽 JobDriver；取消/中断不提前释放。
- 123525593b08a0578b26838d1fd9e0c5070eec4b：地图内真实饲料摄入与停车休息钩子草稿；仅饥饿时查库存，实际 Thing.Ingested 记账；不手动重复 Pawn.Tick。
- 272a5fd1474abb238ffd5d910010aced703d03a8：使用原生饥饿/休息状态的岗位资格门槛；低休息阈值和恢复效率属于临时默认参数。
- Result: core source architecture drafted; exact installed assembly behavior and real game acceptance remained pending.

### M3 — RX97 Def、工作 UI、存档初始化与方向绘制 / RX97 defs, work UI, save initialization and directional rendering

- ac677fd3a0d4f741b5c04f5346b0846b7e10c891：Staging XML 在马车与牦牛车各增加两个一槽 Movement 役畜岗位；保留原七个组件索引顺序及原车驾驶员/乘客/货物/轮子/质量/速度/尺寸；移除虚假干草燃料与假动物推进机制；保留原组件槽位用于存档安全；人力车不变。
- 4ef55ae293d93d237153e7f31c113f50cb67d183：上挽/卸挽 JobDef 与 Handling WorkGiver Def。
- f748898c1bb0af912f2a87bff28c6f1cfcf714ea：Tools/validate_rx97.py 对用户原始 RX97 1.6 Def fixture 验证20个 XPath 各匹配一次、两辆动物车各七个原组件顺序不变、添加四个独立役畜槽、移除假燃料/假推进、原人力车不变、14个图像路径齐全。该结果只证明原始1.6 XML fixture，不证明1.7游戏加载。
- M3.T：用户要求贴图必须依赖 RX97 原始 Mod 重制；第一张东向生成预览被拒绝，原因是画风不符原版。后续又拒绝另一张重绘方案。正式美术转交 RVTS 专业 Skill，不能将被拒绝图作为正式资产。
- M3.3：增加岗位选择、请求状态、取消和双语 keyed 标签；设计存档中缺失岗位初始化与车辆 DeSpawn 时请求清理。旧版私有 Holder 不做自动迁移。
- Result: XML fixture and source definitions prepared; UI/role initialization source drafted. No visual generation was approved as final artwork.

### M3.4 — 实际 1.7 编译环境 / Actual RimWorld 1.7 build integration

- 使用仓库已有 ci/rw17/RimWorld17.props 和专用 workflow；目标 RimWorld 1.7.5028、.NET 10，VF 参考 1.7.2563，Harmony 3.0.0-rc.2。用户机器实际安装的游戏/VF 构建仍须核实。
- 6e0a00d12b0357e0d2f819f9320970bc372b1ce7：项目 csproj 接入实际 VF DLL 引用，不用 Mock/Stubs。
- 53a9ba9451234b91ed74f8c20b92b434ea6c862b：建立 MVRDA 专用编译 workflow，不修改共享 CI。
- 首次编译错误 JobDriver_HitchDraftAnimalBase.cs:76 CS1593：RW1.7 的 AddFinishAction 需要 Action<JobCondition>；修复为接收条件参数的回调。
- M3.4D 的 CI 两次成功，最新编译基线 01d52e57193a78eabb26177d47d8c33fbff371d0，0 warnings/0 errors；产物为 compile-only DLL，明确不可安装，不代表 Harmony 已执行。
- Result: compile baseline verified; no runtime hook activation or gameplay test at that point.

### M4 — 远行队、世界地图需求、生命周期与诊断 / Caravans, world needs, lifecycle and diagnostics

- M4.1：审计 VF 远行队创建流程，发现组建时默认 DisembarkAll 会错误卸载役畜；增加目标车辆专属组建前置校验与 passenger-only dismount 处理，保留原生顶层 Pawn/WorldPawns 规则。明确要求两只役畜和明确驭手；阻止单独选择已上挽动物而不带车。
- a008ec4b19a278cef0abef31c589f467fa8a5e0d：DraftCaravanFormationHooks。
- cbded7f968e148c40eac77e94d348acadf54d8bf：远行队组建期间阻止新增上挽/卸挽申请。
- M4.2：使用 VF 原生 NightResting、MovingNow、RecacheVehicles 机制，只对包含目标马车/牦牛车的远行队实施休息与移动适配；不全局改动其他车辆。
- 2b6083bb930c2f1d3730f17de23b0d82aa9cf5a4、95355e0f53a1a4e2cd6f02cb9b7ed168916c595e：世界地图夜间休息/移动门控。
- 4d5ef8c8f3b99ac15512871f159ab5112f9a7950：世界地图与地图内需求逻辑关联。
- 400084beaf3b8cc21514201eb0db1b88d6db59a6：原生饥饿和休息资格检查。
- M4.3A：审计 VF 地图/世界地图转换，使用原生 holder 与 caravan roster，修复隐式 TryAddPawn(Pawn) 绕过显式角色保护的风险；在 UI/保存时清理过期申请，不新增 Tick。
- aec2bb0f007d38580228bb3dede7de090386708e、5b1bbc3f0653b5f861e2813b75a4532c124939cb、74ed60530fbf82fa3b39ebedf1535cb582785811、321431556aaf9f55a06cc1ed2ccab3a0db49b092、4ebc879d91efb7a90fedbfbb03283378b90d89e3。
- M4.3B：审计普通组建、即时组建、拆分/合并、留车、暂存、交易、放逐与死亡路径；增加前置检查与开发者快照按钮。尚有复杂特殊路径需实际验证。
- 80ddeb78fac60116326e32253edf4e5391a026ec、95ed0bf4508cbeda45cb9305685f2445e15dc40b：普通组建与开发者即时出发前置校验。
- 03918817a108c3fb63c186d1986600d3b5e2f187、256ea584f29e386d2642d6189e6823040b70415f、5e315773a94e1044232bb279e939eaff8c1dc374：开发者状态快照和诊断。
- 421fff3200d9c40b7ac2a8512c6182b49bdb41c0：双语 T01–T10 运行验收规程。
- M4.2、M4.3B CI 编译成功记录只证明编译；没有任何实际游戏测试或 TPS A/B 结果。DBH 饮水/排泄兼容仍未实现/验证。

### M5 — 运行时测试候选与首次安装包 / Runtime test candidate and first installable package

1. **M5.1 runtime startup**
   - 添加条件编译的 DraftStartup.cs，仅 MvrdaRuntimeTest=true 测试配置包含 StaticConstructorOnStartup 入口。
   - 启动时验证 RX97_HorseCart 与 RX97_YackCart 定义存在且各自具有两个单槽 Movement 役畜岗位；随后调用集中 DraftPatchInstaller。
   - 普通 compile-only DLL 不含启动入口；测试构建失败时明确记录初始化 FAILED。23 个绑定仅代表代码中的预期绑定数量，不等于在真实游戏中已应用成功。

2. **首个玩法测试包**
   - M5.1 CI run 49203579730/job 151366517916：普通与 runtime-test DLL 均 Build succeeded、0 Warning、0 Error；测试包生成和上传成功。
   - 初始候选只使用 RX97 原始带假牲畜贴图，不能用于视觉验收；用户随后要求临时恢复旧版去牲畜贴图。
   - 通用 CI artifact 不含第三方贴图；本地测试包变体从用户 Library 的 v0.1.7 ZIP 取出14张去牲畜车体/遮罩 PNG，不改像素，不恢复旧 DLL/旧逻辑。

3. **HorseCal01**
   - 用户要求先用真实 Horse Pawn 贴图理解 PawnRenderer，后批准坐标校准。
   - 以 RX97 旧版空车贴图、VF 方向偏移和层级、真实 Horse1 三方向素材做离线模拟。
   - 用户明确认可 HorseCal01，并要求以此为基线；直接旋转南北车图的方案和后续整车/连接件重绘草稿均被否决。
   - HorseCal01 仅修改马车两个 PawnRenderer 岗位的四方向偏移及东西方向层级；牦牛车参数不变。坐标：
     - North：left (-0.60, 0, 2.10)，right (0.60, 0, 2.10)。
     - East：left (1.50, 0, 0.30), layer 3；right (1.50, 0, -0.80), layer 4。
     - South：left (0.55, 0, -1.95)，right (-0.55, 0, -1.95)。
     - West：left (-1.50, 0, -0.80), layer 4；right (-1.50, 0, 0.30), layer 3。
   - These are provisional offline-calibrated anchors, not final in-game measurements. Horse draw size was estimated at 2.5 x 2.5 tiles.

4. **PackVisual01**
   - 用户批准上挽役畜显示游戏原生驮载装备/带鞍视觉层。
   - 新增 DraftPackVisuals.cs，对 PawnRenderNodeWorker_AnimalPack.CanDrawNow 做可选 Postfix：只处理已实际持有在目标役畜岗位中的活体动物、目标车辆已 Spawn、非头像绘制；只允许已有 AnimalPack 节点且已有 PrimaryGraphic、通过基础节点可见性条件时显示。
   - 不覆盖 GraphicFor、不硬编码纹理、不生成真实装备/物品/负重、不修改骑乘机制、不添加独立 Tick/全局扫描。原版驮载图层可能包含驮包，不一定是单纯马鞍。
   - 外观 Hook 使用独立 Harmony ID；若外观 Hook 安装失败，只回滚外观 Hook，不影响核心玩法绑定。完整原版 1.7 CanDrawNow 行为、缓存恢复、MO/VEF/Giddy-up! 实际兼容仍需实机验证。

5. **PackVisual01 package**
   - CI run 49225369141/job 151436372662：普通 DLL 和 runtime-test DLL 均 Build succeeded、0 warnings、0 errors；上传成功。
   - Runtime artifact 16723175250，51274 bytes，外层 SHA256 68987acc41be9fc9ac4cb52ce630f6d275d5212c5d8b54484b91c021d5a159c1。
   - 本地最终测试包：MVRDA-0.2.0-alpha-GAMEPLAY-TEST-HorseCal01-PackVisual01.zip，675462 bytes，SHA256 c8233415ce5cb178ffc3eeba348fc3f3221948e6981bc5eccb7415e466de9eca。22 files, one first-party DLL, 14 legacy textures, valid XML/ZIP. Keep only one mod with packageId Allen.MedievalVehicle.RealDraftAnimals. Use a new test save only.
   - This is a developer test candidate, not a release and not game-validated. DBH, special caravan transitions, save/load, performance and full compatibility remain open.

### M5.2 — 当前阶段：实机验收 / Current stage: in-game acceptance

- Tests/RUNTIME-ACCEPTANCE.md contains T01–T11. No actual pass record exists.
- P0: verify game load, RX97 cart definitions, core hook startup, physical lead/hitch, movement requirements, timed unhitch and role identity.
- P1: actual food consumption, hunger/rest, travel/night rest, save/load and map/world transitions.
- P2: split/merge/stash/recovery, DBH, MO/VEF/Giddy-up!, ordinary vehicle regression and TPS profiling.
- PackVisual01 T11: compare free/pending/roped/hitched/parked/unhitched horses and yaks; inspect native pack layer, missing graphics, release cache, duplicate overlays and mod retexture compatibility.
- No user Player.log or in-game result has been recorded as of this document. Compilation success must not be reported as gameplay acceptance.

---

## 5. 贴图与绘制尝试的完整决策 / Artwork and rendering decisions

### 中文

1. 最初联系表显示 RX97 原版马车/牦牛车的北、东、南原图、clean 图与 overlay。
2. 用户认为旧 clean 贴图过于敷衍，要求必须依赖 RX97 原始 Mod 重做；正式贴图方向转为原图保留车身、货物、轮子、画布和原版线稿，仅重建动物/挽具区域。
3. 首张 AI 东向贴图被用户明确否决，认为不符合原版风格。后续其他整车重绘和连接件草稿也被否决。它们不得作为资产或基线。
4. 玩法测试期间，用户明确要求暂时用回老版补丁的空车贴图。于是仅把 v0.1.7 的14张 PNG（马车7张、牦牛车7张，含基础、方向图和 mask）原样放入本地测试包；不恢复旧 C#、旧 DLL、旧 Holder 或旧工作流程。
5. 用户认可 HorseCal01：保留空车旧图，使用真实 Horse1 素材做 PawnRenderer 离线锚点校准，修改马车四向役畜偏移与东西层级；直接旋转整车南北图不正确，之后连接件重绘尝试停止。牦牛车坐标不变。
6. 用户批准 PackVisual01：上挽后尝试显示原版已有的 AnimalPack 节点，不制作新的动物身体或驮具贴图。
7. 最新四方向图 MVRDA-HorseCal01-PackVisual01-four-directions.png 是基于真实图像素材的离线组合示意：HorseCal01 车辆图、VTE Horse1 三方向 64x64 代理、VTE HorsePack 三方向 64x64 代理；西向按东西镜像处理；比例约62 px/tile，马体约2.5 x 2.5格。它不是游戏截图，也不是 Unity 的真实渲染输出。未模拟阵营染色、MO 驮载替换、游戏实际层级缓存及运行时绘制偏移。图片不上传公共仓库，因为仓库规范禁止发布第三方 Mod 参考图/衍生素材；仅作为本地会话下载文件。
8. 正式 M3.T 仍未完成：按 TEXTURE-SPEC.md 从 RX97 原始 PNG 制作三方向车体/颜色遮罩，并在游戏中验证空车/一只/两只役畜的连接结构。

### English

1. The initial contact sheet showed RX97 original north/east/south horse/yak cart sprites, clean variants and overlays.
2. The user considered the old clean art perfunctory and required a remake based on the original RX97 mod. Final art direction: preserve body, cargo, wheels, canvas and original linework; reconstruct only baked-animal/harness regions.
3. The first generated east-view texture was rejected for not matching the original art style. Later full-cart and hitch-part redraw drafts were also rejected. None may be used as assets or baselines.
4. During gameplay testing, the user explicitly asked to temporarily restore the old patch's animal-free cart sprites. Only the 14 original v0.1.7 PNGs (7 horse-cart, 7 yak-cart, including base, directional views and masks) were copied unchanged into the local test package. No old C#, DLL, holder or gameplay flow was restored.
5. The user approved HorseCal01: keep the legacy clean cart sprites and use real Horse1 artwork for offline PawnRenderer anchor calibration; update horse-cart four-direction animal offsets and east/west layer ordering. Rotating the entire north/south cart sprite was rejected; subsequent hitch-piece redraw attempts were stopped. Yak-cart offsets remain unchanged.
6. The user approved PackVisual01: attempt to show the existing native AnimalPack render node while hitched, without authoring new animal-body or pack textures.
7. The latest four-direction image MVRDA-HorseCal01-PackVisual01-four-directions.png is an offline composite preview based on actual image assets: HorseCal01 cart art, VTE Horse1 three-direction 64x64 proxies, and VTE HorsePack three-direction 64x64 proxies; west is mirrored from east. Scale is approximately 62 px/tile and horse body is assumed 2.5 x 2.5 tiles. It is not a game screenshot or actual Unity render. It does not simulate faction tint, MO pack retextures, actual game render caching or runtime draw offsets. It is not uploaded to the public repository because repository policy prohibits publishing third-party mod reference/derivative imagery; it remains a local conversation download.
8. Formal M3.T remains unfinished: author the three-direction cart sprites and masks from original RX97 PNGs according to TEXTURE-SPEC.md, then verify empty/one/two-animal hitching in game.

---

## 6. 当前代码与文件地图 / Current code and file map

| Path | Purpose |
|---|---|
| Source/DraftRolePolicy.cs | Draft animal eligibility and movement policy |
| Source/DraftHitchRequests.cs | Map-local hitch/unhitch requests and tokens |
| Source/WorkGiver_HitchDraftAnimal.cs | Selects valid pending work |
| Source/JobDriver_HitchDraftAnimalBase.cs | Shared physical leading and timed work flow |
| Source/JobDriver_HitchDraftAnimal.cs | Commits completed hitch |
| Source/JobDriver_UnhitchDraftAnimal.cs | Timed manual unhitch |
| Source/DraftRoleTransfer.cs | VF native holder transfer/release adapter |
| Source/DraftRoleHooks.cs | Scoped role eligibility and boarding guards |
| Source/DraftAssignmentHooks.cs | Auto assignment, seat UI and direct transfer guards |
| Source/DraftIdleHooks.cs | Scoped idle dismount handling |
| Source/DraftCaravanFormationHooks.cs | Caravan formation and eligibility preflight |
| Source/DraftWorldRestHooks.cs | Target-caravan world rest/movement integration |
| Source/DraftNeedsHooks.cs | Native hunger/rest eligibility and local/world need hooks |
| Source/DraftLifecycleHooks.cs | Save/load, despawn and lifecycle hooks |
| Source/DraftGizmoHooks.cs | Player-facing role selection/cancellation gizmos |
| Source/DraftRuntimeDiagnostics.cs | Explicit developer snapshot diagnostics |
| Source/ManualDraftOrderHooks.cs | Selected-colonist right-click hitch orders |
| Source/DraftPackVisuals.cs | PackVisual01 native AnimalPack visibility postfix |
| Source/DraftPatchInstaller.cs | Centralized scoped Harmony registration |
| Source/DraftStartup.cs | Runtime-test-only startup entry behind MVRDA_RUNTIME_TEST |
| Staging/Patches/RealDraftAnimals.xml | Staged RX97 Def/role/rendering patch |
| Tests/RUNTIME-ACCEPTANCE.md | T00–T11 runtime test matrix |
| Tests/TEST-PACKAGE.md | Test package install/safety instructions |
| AUDIT-v0.1.7.md | Legacy IL audit |
| TEXTURE-SPEC.md | Formal RX97-original art specification |
| DEVELOPMENT.md | Detailed source-level checkpoint and commit history |

---

## 7. 当前未完成事项与下一步 / Open issues and next steps

### 未完成 / Not complete

- Actual game launch and successful application of the 23 gameplay hooks plus optional PackVisual01 hook.
- Physical leading/hitch/unhitch behavior, including interruption, blocked path and invalid animal cases.
- Actual animal hunger, cargo feeding, rest recovery, starvation and health/lifecycle.
- Caravan formation, split/merge, stash/recovery, map/world transition and save/load.
- PackVisual01 visibility, native node cache refresh on hitch/unhitch, no duplicate gear, no missing texture errors, MO/VEF/Giddy-up! compatibility.
- DBH thirst/excretion compatibility.
- TPS, tick CPU and spike profiling.
- Formal RX97-original art remake and final in-game four-direction alignment.
- Full bilingual backfill of older technical notes.

### 下一步顺序 / Next sequence

1. Use only the latest HorseCal01 + PackVisual01 + WorkDispatch01 test package and a NEW test save; disable all legacy versions.
2. Check Player.log for the 23-hook registration, runtime startup and optional pack-visual hook result. Any initialization failure is a stop condition.
3. Execute T00–T03 first: WorkGiver dispatch diagnosis, map spawn, real rope/lead/timed hitch, timed unhitch and same-Pawn ownership.
4. Execute T04–T08: driver requirement, caravan send/return, special split/merge/stash paths, food/rest and save/load.
5. Execute T09–T11: MO/DBH/VF/Giddy-up compatibility, performance A/B and PackVisual01.
6. Fix actual failures and record each result with game/VF/RX97 versions, logs, reproduction and commit. Only then mark a test as passed.
7. Continue formal art through RVTS from original RX97 sources; do not re-open rejected generated art experiments unless the user explicitly asks.

---

## 8. 重要交付物 / Key deliverables

- Legacy audit: AUDIT-v0.1.7.md.
- Formal art requirements: TEXTURE-SPEC.md.
- Runtime acceptance: Tests/RUNTIME-ACCEPTANCE.md (T00–T11).
- Test package instructions: Tests/TEST-PACKAGE.md.
- Latest local test package: MVRDA-0.2.0-alpha-GAMEPLAY-TEST-HorseCal01-PackVisual01-WorkDispatch01.zip; 680,380 bytes; SHA256 3ea11653ba4bf63e92f0842f65abbd1f165748b3091ba717fcaa260ec24d5dca.
- Latest offline render preview: MVRDA-HorseCal01-PackVisual01-four-directions.png; 2,864 x 2,222 RGB; SHA256 bf4c7030639064512a91910949736340d6dc30f5bf75e3f4554b44993b312acc.
- CI build for WorkDispatch01: run 49436956682, job 152176303834, head e0fac53ccd54a93bd977a656effcedd6fd908ace; both compile configurations succeeded with 0 warnings/errors and test package generation succeeded. This is compile/package evidence only, not gameplay evidence.

**最终原则 / Final rule:** 任何后续 Agent 必须先阅读本文件、DEVELOPMENT.md、AUDIT-v0.1.7.md、TEXTURE-SPEC.md 与 Tests/RUNTIME-ACCEPTANCE.md；必须明确区分“源码存在”“CI 编译通过”“测试包完整性通过”“真实游戏验收通过”。前三级不能冒充最后一级。

**Final rule:** Every subsequent agent must read this file, DEVELOPMENT.md, AUDIT-v0.1.7.md, TEXTURE-SPEC.md and Tests/RUNTIME-ACCEPTANCE.md first. Always distinguish source implementation, CI compilation, package integrity and actual in-game acceptance. The first three must never be presented as the last.


## M5.2B — WorkDispatch01 工作派发修复 / Work dispatch correction (2026-12-15)

**中文**
- 用户报告待上挽申请无人执行；Handling 优先级 1 无效。旧 WorkGiver 依赖 Scanner 全局目标枚举，未显式声明车辆 ThingRequest。将入口改为 `NonScanJob`，从地图待处理车辆索引直接选取最近有效申请；`scanThings=false`、`scanCells=false`，不增加全局 Tick/扫描。
- 启动时验证 WorkGiverDef 与 Handling 注册。开发者命令 `DEV: diagnose hitch work` 输出工作列表、Manipulation 缺失、ShouldSkip、请求及过滤原因。
- CI run 49436956682/job 152176303834 成功：普通和 runtime-test DLL 均 0 warnings/0 errors，测试包生成成功。此为编译/打包证据，不是实机证据。
- 本地组合测试包及哈希见 DEVELOPMENT.md。下一步新测试存档先执行 T00，再执行 T01；目前没有真实游戏通过记录。

**English**
- User reported that pending hitch requests were not assigned; Handling priority 1 did not help. The old WorkGiver relied on Scanner global target enumeration without explicitly declaring the vehicle ThingRequest. Dispatch now uses `NonScanJob` to select the nearest valid request directly from the map's pending-cart index; `scanThings=false` and `scanCells=false`, with no new global Tick/scan.
- Startup verifies WorkGiverDef and Handling registration. The `DEV: diagnose hitch work` command reports work-list membership, missing Manipulation, ShouldSkip, request state and rejection reasons.
- CI run 49436956682/job 152176303834 succeeded: ordinary and runtime-test DLLs both built with 0 warnings/errors and the test package was generated. This is build/package evidence, not in-game evidence.
- See DEVELOPMENT.md for the local combined test package and hash. Next use a new test save for T00, then T01; no actual gameplay pass is recorded.


---

## M5.2C — Scanner 回退与手动右键派工 / Scanner rollback and manual right-click dispatch (2026-12-15)

**中文**
- 以用户确认可用的 HorseCal01 + PackVisual01 包为行为基线，撤回 WorkDispatch01 的 NonScanJob 改造和 XML 扫描关闭设置。
- 自动派工恢复 `WorkGiver_Scanner` 的 `PotentialWorkThingsGlobal` 路径。
- 新增 `Source/ManualDraftOrderHooks.cs`：当前选中殖民者右键车辆，针对有效待上挽请求显示“指定当前殖民者牵引”菜单；执行前重新校验并复用原 JobDriver/请求令牌。
- `WorkGiver_HitchDraftAnimal.TryCreateManualJob` 通过 request-filtered 查询定位具体槽位，避免多个待处理槽位时手动命令选错目标。
- 删除 WorkDispatch 专用诊断流程，恢复基线启动入口与只读快照诊断。
- 这是代码回退与功能移植检查点；等待 CI 编译、打包和用户新测试存档验收。旧日志中的 MVRDA 类型无法解析问题尚未在用户实际 1.7.4985 环境复测。

**English**
- Restored the known-working HorseCal01 + PackVisual01 WorkGiver behavior and reverted WorkDispatch01's NonScanJob route and XML scanner-disable flags.
- Automatic dispatch again uses `WorkGiver_Scanner.PotentialWorkThingsGlobal`.
- Added `Source/ManualDraftOrderHooks.cs`: the currently selected colonist can right-click a cart and receive a manual order for each live pending hitch request; execution revalidates and reuses the existing JobDriver/request token.
- `WorkGiver_HitchDraftAnimal.TryCreateManualJob` uses a request-filtered query so a manual order targets the exact pending slot when multiple slots exist.
- Removed WorkDispatch-specific diagnostic flow and restored baseline startup/read-only snapshot diagnostics.
- This is a rollback/feature-port checkpoint, pending CI compilation, package generation and user acceptance in a new test save. The MVRDA type-resolution errors from the supplied log have not yet been retested in the user's actual 1.7.4985 environment.



### M5.2C build handoff / 编译交付记录

- CI run `49545439864` succeeded for commit `f9f8ae4da5833fa744a8b3ecbd58d856450459cd`; both compile-only and runtime-test builds: 0 warnings, 0 errors.
- Gameplay-test artifact `MVRDA-0.2.0-alpha-GAMEPLAY-TEST-SCANNER-MANUAL-01`, artifact ID `16882301847`.
- Inner ZIP: 55,398 bytes; SHA-256 `93388c64cdbde1b63d399b4ca9972f049a7ad14a299289836ac723faa7fb7df7`. DLL: 73,728 bytes.
- DLL string audit: scanner path and `ManualDraftOrderHooks` present; `NonScanJob` absent.
- Draft PR #87 is open. Runtime acceptance remains pending in the user's RimWorld 1.7.4985 environment; build success is not gameplay validation.
