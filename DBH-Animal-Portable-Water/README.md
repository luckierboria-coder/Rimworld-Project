# DBH 动物随身饮水补丁 / DBH Animal Portable Water

状态：**0.1.0 候选版；已审计原生 DBH 1.7 程序集 API/IL，候选构建和实机测试待办**（2026-12-14）。目标：RimWorld 1.7 / Dubs Bad Hygiene 完整版，MO 友好；无新建筑或科技。

## 范围
- 玩家所有、已生成、清醒、未睡眠动物：达到 DBH 原地图饮水阈值（口渴值 <=30%）时直接消费自身库存一个 DBH_WaterBottle，无新 Job 或寻路。
- 普通玩家世界远行队：DBH 原口渴类别（低于 20%，含极度口渴）先喝自身水，再喝其他活队员携带水；在原远行队口渴处理前执行，补水动物不重复消费。无合适水则保留原逻辑。
- 每个库存内处理水优先于未处理水；污染随身水仅口渴值 <=10% 时使用（原版回退不变）。这是补丁选择规则，不保证原 DBH 永不选污染水。
- 每次补充饮水精确分离销毁一单位；调用 DBH Need_Thirst.Drink，使用 WaterExt.water 和原 SanitationUtil.ContaminationCheckDrinking。不得调用可能按营养需求计算数量的食物 ingestion，不直接设需求值、禁用需求或造水。消费后重建远行队库存缓存。
- 无自动打包水、全图共享、VF 专属货舱/容纳 Pawn 支持、新存档数据；组建远行队期间地图共享库存不在范围。

## 审计基线
上游 https://github.com/Dubwise56/Dubs-Bad-Hygiene 提供 1.7 定义和已编译程序集，未找到原 C# 工程。固定 commit 96ec4b51efaf9ef4baa98aa832a8078be09d3f45，BadHygiene.dll Git blob ad03c6c3b1c28011697c586de5603115eed040f9。
About modVersion 3.2.3260；1.7 XML：DBH_WaterBottle、WaterExt.water=1、SeekForThirst=true、CompContamination、DBHThirst/Need_Thirst。
核验二进制元数据及选定 IL：Need_Thirst.NeedInterval()、Drink(float)、get_CurCategory（Parched <=0、Thirsty <0.20）、JobGiver_DrinkWater.MinLevel=0.30、HarmonyPatches_Thirst.IngestedPostfix 原补水/污染效果、Harmony_TrySatisfyPawnNeeds.Prefix 原远行队处理（含库存 recache、按 nutrition wanted 调用 Thing.Ingested）。旧 1.5 分支 dbh-animal-water-source-fix 故意优先水盆而非库存任务避免循环；本版独立实现，无新增 Job。不分发上游 DLL 或反编译代码。

## 构建
CI：.github/workflows/build-dbh-animal-portable-water.yml；沿用 RimWorld 1.7.5028 参考包及 Harmony 3.0.0-rc.10 基线，仅下载固定 DBH DLL 用于编译参考，打包自有补丁。
本地 .NET 10 SDK 示例：
~~~powershell
dotnet build Source/DBHAnimalPortableWater.csproj -c Release "-p:RimWorldManaged=D:\RimWorld\RimWorldWin64_Data\Managed" "-p:HarmonyDll=D:\Mods\Harmony\1.7\Assemblies\0Harmony.dll" "-p:DBHDll=D:\Mods\DBH\1.7\Assemblies\BadHygiene.dll"
~~~
复制 About 与 Assemblies 至新 Mods 文件夹；Harmony 和 DBH 后加载。

## 验收
1. 验证当前游戏及 DBH 程序集签名匹配，Harmony 绑定地图和逐 Pawn 远行队 hook（必要时才 batch prefix 回退）。
2. 地图动物带 1/10 瓶：仅减一瓶、口渴改善、饥饿不变；睡眠/倒地/冻结动物不变；无水走原 DBH。
3. 世界远行队：自身水、其他驮畜/人携水、空库存、多口渴动物、污染水；追踪数量、原口渴进度和库存 recache。
4. 原 DBH 正常需求仍有效，无重复消费、存读档、地图/远行队往返；观察日志和 TPS。
5. 无人形或野生动物副作用、不改 MO 科技/生产链；VF 货舱与组建共享库存为独立后续范围。
6. CI 成功后仍须实机验证。

---

# DBH Animal Portable Water / DBH 动物随身饮水补丁

Status: **0.1.0 candidate; native DBH 1.7 assembly API/IL audited, candidate build and in-game testing pending** (2026-12-14).
Target: RimWorld 1.7 / Dubs Bad Hygiene full version, MO-friendly. No new buildings or technologies.

## Scope / 规则
- Player-owned spawned, conscious, awake animals: when DBH's normal map drinking threshold is reached (thirst <=30%), directly consume one DBH_WaterBottle from own inventory without adding a job or path search.
- Ordinary player world caravans: at DBH's native thirst category (below 20%, including parched), consume own water first, then other living caravan members' carried water. Run before existing caravan thirst processing so a hydrated animal does not consume again. If no suitable portable water, keep the normal DBH water logic intact.
- Prefer treated over untreated water within each inventory; contaminated portable water only <=10% thirst (the upstream fallback is left untouched). This is a patch selection policy, not a guarantee that original DBH will never select contaminated water.
- Exactly one unit is detached and destroyed for each supplemental drink. Call DBH Need_Thirst.Drink with WaterExt.water and native SanitationUtil.ContaminationCheckDrinking. Do not call food ingestion, which may calculate a count from nutrition wanted. Do not directly set the need value, disable any existing need, or create water. Recache the caravan inventory after consuming.
- No automatic water packing, no map-wide inventory sharing, no VF-specific cargo or contained-pawn support, no new save data. Map-side shared caravan stock during formation is not included.

## Audited baseline / 源码与程序集
Upstream https://github.com/Dubwise56/Dubs-Bad-Hygiene exposes 1.7 definitions and compiled assemblies; original C# project not found. Pinned commit 96ec4b51efaf9ef4baa98aa832a8078be09d3f45; BadHygiene.dll Git blob ad03c6c3b1c28011697c586de5603115eed040f9.
About modVersion 3.2.3260. 1.7 XML: DBH_WaterBottle, WaterExt.water=1, SeekForThirst=true, CompContamination, DBHThirst/Need_Thirst.
Binary metadata and selected IL verified: Need_Thirst.NeedInterval(), Drink(float), get_CurCategory (Parched <=0, Thirsty <0.20), JobGiver_DrinkWater.MinLevel=0.30, HarmonyPatches_Thirst.IngestedPostfix's native hydration/contamination effects, Harmony_TrySatisfyPawnNeeds.Prefix's native caravan handling (including inventory recache and Thing.Ingested with nutrition wanted). The earlier 1.5 Water Source Fix in branch dbh-animal-water-source-fix deliberately preferred basins over inventory jobs to avoid animal job loops; this is a separate implementation with no added job. Do not distribute upstream DLL or decompiled code.

## Build / 编译
CI: .github/workflows/build-dbh-animal-portable-water.yml. Uses the existing RimWorld 1.7.5028 reference package and Harmony 3.0.0-rc.10 baseline, downloads pinned DBH DLL only as a compile reference, packages only our patch.
Local .NET 10 SDK example:
```powershell
dotnet build Source/DBHAnimalPortableWater.csproj -c Release "-p:RimWorldManaged=D:\RimWorld\RimWorldWin64_Data\Managed" "-p:HarmonyDll=D:\Mods\Harmony\1.7\Assemblies\0Harmony.dll" "-p:DBHDll=D:\Mods\DBH\1.7\Assemblies\BadHygiene.dll"
```
Copy About and Assemblies into a new Mods folder. Load after Harmony and DBH.

## Acceptance gate / 验收
1. Verify current installed RimWorld 1.7 and DBH assemblies match signatures, Harmony binds the map and per-pawn caravan hooks (batch prefix fallback only if needed).
2. Map animal carrying 1/10 bottles: only one bottle removed, thirst rises, hunger unaffected; sleeping/downed/frozen animal unchanged; no water -> original DBH behaviour.
3. World caravan animal with own water, water on another pack animal/human, empty stock, multiple thirsty animals, contaminated water; track count, native thirst progression and inventory recache.
4. Verify ordinary DBH water needs still work; no duplicate consumption, save/load, map-to-caravan transition and back. Observe logs and TPS.
5. Verify no side effects on humanlike or wild animals; no change to MO tech/production chain. VF cargo and forming-caravan shared stock are separate follow-up scope.
6. In-game verification remains required even after CI succeeds.
