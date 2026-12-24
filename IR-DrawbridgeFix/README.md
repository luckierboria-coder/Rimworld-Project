# IR-DrawbridgeFix | 吊桥车辆通行修复

## 问题
RX97 动物车（`RX97_Animal_Cart`，占地 3x7）无法通过 [sd] Bridges 放下的吊桥（`sd_bridges_*_down`）。

## 原因
1. Vehicle Framework 的寻路要求车辆**整个占地矩形**（`VehicleRect`）内每个格子都可通行：
   - `VehiclePathFinder` 对候选中心格遍历 `VehicleRect` 逐格 `Drivable`；
   - `RegionSourceNormal.ExpectedRegionType` / `VehicleRegionTypeUtility` 用 `FullRectWalkable` 校验车体空间。
2. 放下的吊桥只有 1~2 格宽（单桥 1、双桥 2），两侧是水面；动物车 3 格宽，车体矩形必然压到两侧水面。
3. 动物车 `customTerrainCosts` 用 `DisallowTerrainWithTag="Water"` 把所有带 `Water` 标签的地形（1.7 中所有水体都继承 `WaterBase` 的 `Water` 标签）设为不可通行（10000）。
4. 虽然 `sd_bridges` 会把桥面格地形替换成 `sd_bridges_fake*`（`PassThroughOnly`、`pathCost 0`、无 `Water` 标签），桥面本身对车辆可走，但车体矩形仍会覆盖桥面两侧的真实水面，于是寻路判定无路可走。

## 修复
Harmony 补丁（不修改任何原始 Def，不需要编译期引用第三方模组 DLL）：

- `Vehicles.VehiclePathGrid.CalculatedCostAt` 后置补丁：若某格原本不可通行（>=10000），且
  - 该格地形是水体（`IsWater` / `Water` 标签 / defName 含 Water）；
  - 该格 8 邻域内有放下的吊桥桥面（`sd_bridges_fake*` 地形）；
  - 该格没有被墙/门/栅栏等建筑阻挡（仅地形阻挡）；
  - 车辆宽度（`min(size.x, size.z)`）>= 2；
  
  则把该格代价改为 1（可通行）。相当于允许宽车车体在桥面两侧各探出 1 格，从而通过 1~2 格宽的吊桥。
  车辆中心仍必须落在桥面或紧邻桥面的格子上，再往外的水面依旧不可通行，宽车只能沿桥面中心线通过。
- `TerrainGrid.DoTerrainChangedEffects` 后置补丁：当某格地形在 `sd_bridges_fake*` 与真实地形之间切换（吊桥放下/收起）时，立即通过 `PathingHelper.RecalculatePerceivedPathCostAt` 重算周围 8 格的车辆通行代价，桥收起后状态立刻恢复。

## 依赖
- Harmony（`brrainz.harmony`）
- Vehicle Framework（`SmashPhil.VehicleFramework`）
- 建议 loadAfter：`Mlie.SDBridges`、`RX97.MapVehiclesCarts`、`OELS.VehicleMapFramework`

## 构建
通过 `luckierboria-coder/Rimworld-Project` 仓库 `build-rw17-dotnet.yml` 工作流构建，产物 `IR_DrawbridgeFix.dll` 放入 `Assemblies/`。
