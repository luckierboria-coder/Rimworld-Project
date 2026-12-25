# IR-DrawbridgeFix | 吊桥车辆通行修复

## 问题
RX97 动物车（`RX97_Animal_Cart`，占地 3x7）无法通过 [sd] Bridges 放下的吊桥（`sd_bridges_*_down`）：
路径只要经过或到达放下的吊桥就判定不可达，车只有已经越过吊桥、中心完全落在岸上时才能继续走。

## 原因
1. Vehicle Framework 的寻路、区域可达性、移动全部依赖 `VehiclePathGrid` 的逐格代价（costGrid），且都按**整个车体矩形**（`VehicleRect`）校验：
   - `VehiclePathFinder` 对候选中心格遍历 `VehicleRect` 逐格 `Drivable`；
   - `RegionSourceNormal.ExpectedRegionType` 用 `FullRectWalkable` 校验整个车体矩形来生成区域（Region）；
   - `VehiclePathFollower` 用 `DrivableFast` + `LocationRestrictedBySize` 校验下一格。
2. 放下的吊桥只有 1~2 格宽，桥面两侧、桥头仍是真实水面；动物车 3 格宽，中心落在桥面时车体矩形必然压到水面。
3. 动物车 `customTerrainCosts` 用 `DisallowTerrainWithTag="Water"` 把所有带 `Water` 标签的地形设为不可通行（10000）。
4. 于是桥面格虽然自身地形可走（`sd_bridges_fake*`），但 `FullRectWalkable` 不通过 → 桥面格生成不了区域 → 可达性（`ChunkSearch`）无法把桥面与两岸连起来 → 经过/到达吊桥的路径全部非法。

## 修复（v1.0.1）
Harmony 补丁（不修改任何原始 Def，不需要编译期引用第三方模组 DLL）：

- `Vehicles.VehiclePathGrid.CalculatedCostAt` 后置补丁：若某格原本不可通行（>=10000），且
  - 该格地形是水体（`IsWater` / `Water` 标签 / defName 含 Water）；
  - 该格是**纯地形阻挡**（没有被墙/门/栅栏等建筑阻挡）；
  - 存在一个**真正放下的吊桥建筑**（`sd_bridges_*drawbridge_down`）的桥面格，使得车辆中心位于该桥面格时，`VehicleRect`（东西朝向或南北朝向）会覆盖该格；
  
  则把该格代价改为 1（可通行）。也就是“车中心在桥面上时整个车体矩形覆盖到的水面”对该车辆临时开放：
  桥面格本身成为合法的寻路格与区域格，车可以从远处直接规划一条穿过吊桥的路线并顺利通过；不会越过墙/门，吊桥收起后立即恢复。
- `TerrainGrid.DoTerrainChangedEffects` 后置补丁 + `Thing.SpawnSetup` / `Thing.DeSpawn` 补丁：吊桥放下/收起（假地形切换或 `*_down` 建筑生成/移除）时，立即按最大车辆尺寸重算周围半径内的车辆通行代价。
- 只认“已放下的吊桥建筑”，收起状态的桥基假地形不再放宽。

## 依赖
- Harmony（`brrainz.harmony`）
- Vehicle Framework（`SmashPhil.VehicleFramework`）
- 建议 loadAfter：`Mlie.SDBridges`、`RX97.MapVehiclesCarts`、`OELS.VehicleMapFramework`

## 构建
通过 `luckierboria-coder/Rimworld-Project` 仓库 `build-rw17-dotnet.yml` 工作流构建，产物 `IR_DrawbridgeFix.dll` 放入 `Assemblies/`。
