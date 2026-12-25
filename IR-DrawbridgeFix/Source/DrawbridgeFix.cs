using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace IR_DrawbridgeFix
{
    /// <summary>
    /// 让宽体车辆可以通过 [sd] Bridges 放下的吊桥（v1.0.1）。
    ///
    /// 根因：
    ///   Vehicle Framework 的寻路 / 可达性 / 移动全部依赖 VehiclePathGrid 的逐格代价（costGrid）：
    ///   1) VehiclePathFinder 对候选中心格遍历 VehicleRect 逐格调用 Drivable -> WalkableFast；
    ///   2) RegionSourceNormal.ExpectedRegionType 用 FullRectWalkable 校验整个车体矩形；
    ///   3) VehiclePathFollower 用 DrivableFast + LocationRestrictedBySize 校验下一格。
    ///   RX97 动物车占地 (3,7)，用 DisallowTerrainWithTag="Water" 禁掉了所有水面；
    ///   sd_bridges 放下的吊桥只有 1~2 格宽，桥面两侧（甚至桥头）都是真实水面。
    ///   只要车体矩形压到桥面以外的水面，该中心格就既不可走、也生成不了区域（Region），
    ///   于是“路径经过/到达放下的吊桥”整体被判为不可达；只有车身中心已经越过吊桥、完全落在岸上时才正常。
    ///
    /// 修复思路（v1.0.1）：
    ///   以“真正放下的吊桥建筑（*drawbridge_down）”的占地格作为桥面基准（不再把收起状态的假地形当成桥面），
    ///   在车辆寻路网格计算单格代价时，把“车辆中心位于桥面格时，车体矩形（VehicleRect）会覆盖到的水面格”
    ///   对该车辆改为可通行的小代价（纯水面阻挡、且没有墙/门等阻挡物时）。
    ///   这样桥面格本身对宽车就是合法的寻路格与区域格，车可以从远处直接规划一条穿过吊桥的路线，
    ///   路径中间格、桥面格、对岸格的可达性/寻路/移动全链路一致。
    ///   吊桥收起后（建筑消失 / 地形恢复），立即重算影响范围内的代价，恢复原状。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class DrawbridgeFixMod
    {
        public const string HarmonyId = "allen.irdrawbridgefix";
        public const string Version = "1.0.1";
        public const string DeckTerrainPrefix = "sd_bridges_fake";

        static DrawbridgeFixMod()
        {
            try
            {
                if (!DrawbridgeRefs.Init())
                {
                    Log.Warning("[IR-DrawbridgeFix] Vehicles (Vehicle Framework) not found; patch skipped.");
                    return;
                }

                Harmony harmony = new Harmony(HarmonyId);

                bool costPatched = false;
                MethodInfo calcMethod = AccessTools.Method(
                    DrawbridgeRefs.VehiclePathGridType,
                    "CalculatedCostAt",
                    new[] { typeof(IntVec3), typeof(StringBuilder) });
                if (calcMethod != null)
                {
                    harmony.Patch(
                        calcMethod,
                        postfix: new HarmonyMethod(typeof(DrawbridgePatches), nameof(DrawbridgePatches.CalculatedCostAtPostfix)));
                    costPatched = true;
                }
                else
                {
                    Log.Warning("[IR-DrawbridgeFix] Vehicles.VehiclePathGrid.CalculatedCostAt not found; bridge footprint patch skipped.");
                }

                bool terrainPatched = false;
                MethodInfo terrainChangedMethod = AccessTools.Method(typeof(TerrainGrid), "DoTerrainChangedEffects");
                if (terrainChangedMethod != null)
                {
                    harmony.Patch(
                        terrainChangedMethod,
                        postfix: new HarmonyMethod(typeof(DrawbridgePatches), nameof(DrawbridgePatches.DoTerrainChangedEffectsPostfix)));
                    terrainPatched = true;
                }
                else
                {
                    Log.Warning("[IR-DrawbridgeFix] TerrainGrid.DoTerrainChangedEffects not found; bridge refresh patch skipped.");
                }

                bool thingPatched = false;
                MethodInfo spawnMethod = AccessTools.Method(typeof(Thing), "SpawnSetup", new[] { typeof(Map), typeof(bool) });
                if (spawnMethod != null)
                {
                    harmony.Patch(
                        spawnMethod,
                        postfix: new HarmonyMethod(typeof(DrawbridgePatches), nameof(DrawbridgePatches.ThingSpawnedPostfix)));
                    thingPatched = true;
                }
                MethodInfo despawnMethod = AccessTools.Method(typeof(Thing), "DeSpawn", new[] { typeof(DestroyMode) });
                if (despawnMethod != null)
                {
                    harmony.Patch(
                        despawnMethod,
                        prefix: new HarmonyMethod(typeof(DrawbridgePatches), nameof(DrawbridgePatches.ThingDespawnPrefix)));
                    thingPatched = true;
                }

                Log.Message("[IR-DrawbridgeFix] v" + Version + " initialized (cost=" + costPatched + ", terrain=" + terrainPatched + ", thing=" + thingPatched + ").");
            }
            catch (Exception ex)
            {
                Log.Error("[IR-DrawbridgeFix] Failed to initialize: " + ex);
            }
        }

        public static bool IsBridgeDeckTerrain(TerrainDef terrain)
        {
            return terrain != null
                && terrain.defName != null
                && terrain.defName.StartsWith(DeckTerrainPrefix, StringComparison.Ordinal);
        }

        /// <summary>是否为已放下的吊桥建筑（sd_bridges_*drawbridge_down）。</summary>
        public static bool IsLoweredDrawbridge(Thing thing)
        {
            if (thing == null || thing.Destroyed || !thing.Spawned || thing.def == null) return false;
            string defName = thing.def.defName;
            if (defName == null) return false;
            return defName.IndexOf("drawbridge", StringComparison.OrdinalIgnoreCase) >= 0
                && defName.EndsWith("_down", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// 通过反射访问 Vehicle Framework 的程序集，避免编译期引用第三方模组 DLL。
    /// </summary>
    public static class DrawbridgeRefs
    {
        public static Type VehiclePathGridType;
        public static Type VehiclePawnType;

        private static PropertyInfo createdForProp;
        private static FieldInfo gridMapField;
        private static FieldInfo terrainGridMapField;
        private static MethodInfo terrainCostAtMethod;
        private static MethodInfo impassableForVehiclesMethod;
        private static MethodInfo recalcPathCostMethod;
        private static PropertyInfo allMoveableDefsProp;
        private static int cachedRecalcRadius = -1;

        public static bool Init()
        {
            VehiclePathGridType = AccessTools.TypeByName("Vehicles.VehiclePathGrid");
            if (VehiclePathGridType == null)
            {
                return false;
            }

            VehiclePawnType = AccessTools.TypeByName("Vehicles.VehiclePawn");
            createdForProp = FindProperty(VehiclePathGridType, "CreatedFor");
            gridMapField = FindField(VehiclePathGridType, "map");
            terrainGridMapField = FindField(typeof(TerrainGrid), "map");

            terrainCostAtMethod = FindMethod(VehiclePathGridType, "TerrainCostAt", BindingFlags.Public | BindingFlags.Static);

            Type genGridVehiclesType = AccessTools.TypeByName("Vehicles.GenGridVehicles");
            if (genGridVehiclesType != null)
            {
                impassableForVehiclesMethod = FindMethod(genGridVehiclesType, "ImpassableForVehicles", BindingFlags.Public | BindingFlags.Static);
            }

            Type pathingHelperType = AccessTools.TypeByName("Vehicles.PathingHelper");
            if (pathingHelperType != null)
            {
                foreach (MethodInfo m in pathingHelperType.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (m.Name == "RecalculatePerceivedPathCostAt")
                    {
                        ParameterInfo[] ps = m.GetParameters();
                        if (ps.Length == 2 && ps[0].ParameterType == typeof(IntVec3) && ps[1].ParameterType == typeof(Map))
                        {
                            recalcPathCostMethod = m;
                            break;
                        }
                    }
                }
            }

            Type vehicleHarmonyType = AccessTools.TypeByName("Vehicles.VehicleHarmony");
            if (vehicleHarmonyType != null)
            {
                allMoveableDefsProp = FindProperty(vehicleHarmonyType, "AllMoveableVehicleDefs");
            }

            if (createdForProp == null || gridMapField == null || terrainGridMapField == null || terrainCostAtMethod == null)
            {
                Log.Warning("[IR-DrawbridgeFix] Unexpected Vehicle Framework / RimWorld API layout; patch skipped. "
                    + $"CreatedFor={createdForProp != null} gridMap={gridMapField != null} terrainMap={terrainGridMapField != null} TerrainCostAt={terrainCostAtMethod != null}");
                return false;
            }
            return true;
        }

        private static PropertyInfo FindProperty(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (p != null) return p;
            }
            return null;
        }

        private static FieldInfo FindField(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (f != null) return f;
            }
            return null;
        }

        private static MethodInfo FindMethod(Type type, string name, BindingFlags flags)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                foreach (MethodInfo m in t.GetMethods(flags | BindingFlags.DeclaredOnly))
                {
                    if (m.Name == name) return m;
                }
            }
            return null;
        }

        public static Map GetGridMap(object pathGridInstance)
        {
            return gridMapField?.GetValue(pathGridInstance) as Map;
        }

        public static Map GetTerrainGridMap(TerrainGrid terrainGrid)
        {
            return terrainGridMapField?.GetValue(terrainGrid) as Map;
        }

        public static object GetVehicleDef(object pathGridInstance)
        {
            return createdForProp?.GetValue(pathGridInstance);
        }

        public static int TerrainCostAt(object vehicleDef, TerrainDef terrainDef)
        {
            if (terrainCostAtMethod == null || vehicleDef == null || terrainDef == null) return 0;
            return (int)terrainCostAtMethod.Invoke(null, new object[] { vehicleDef, terrainDef, null });
        }

        public static bool IsVehiclePawn(Thing thing)
        {
            return thing != null && VehiclePawnType != null && VehiclePawnType.IsInstanceOfType(thing);
        }

        public static bool ImpassableForVehicles(ThingDef def)
        {
            if (def == null) return false;
            if (impassableForVehiclesMethod == null) return def.passability == Traversability.Impassable || def.IsFence;
            return (bool)impassableForVehiclesMethod.Invoke(null, new object[] { def });
        }

        public static void RecalculatePathCostAt(IntVec3 cell, Map map)
        {
            if (recalcPathCostMethod == null || map == null) return;
            try
            {
                recalcPathCostMethod.Invoke(null, new object[] { cell, map });
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[IR-DrawbridgeFix] RecalculatePerceivedPathCostAt failed: " + ex, 0x1D0B1D6);
            }
        }

        /// <summary>地形/建筑状态变化后，需要重算代价的半径（覆盖最大车辆车体从桥面向外探出的距离）。</summary>
        public static int GetRecalcRadius()
        {
            if (cachedRecalcRadius > 0) return cachedRecalcRadius;
            int maxLen = 0;
            try
            {
                if (allMoveableDefsProp != null)
                {
                    IEnumerable list = allMoveableDefsProp.GetValue(null, null) as IEnumerable;
                    if (list != null)
                    {
                        foreach (object o in list)
                        {
                            ThingDef td = o as ThingDef;
                            if (td == null) continue;
                            IntVec2 s = td.size;
                            maxLen = Mathf.Max(maxLen, Mathf.Max(s.x, s.z));
                        }
                    }
                }
            }
            catch
            {
                // ignore; fall back below
            }
            if (maxLen <= 0) maxLen = 7;
            cachedRecalcRadius = Mathf.Clamp(maxLen / 2 + 2, 3, 16);
            return cachedRecalcRadius;
        }
    }

    public static class DrawbridgePatches
    {
        private const int HaloCost = 1;
        private static bool loggedCostError;
        private static bool loggedActive;

        /// <summary>
        /// VehiclePathGrid.CalculatedCostAt 的后置补丁：
        /// 原本不可通行（>= 10000）的水面格，如果位于“已放下吊桥桥面格”上、车辆中心落在桥面时车体矩形会覆盖到的位置，
        /// 且阻挡原因只是地形（没有墙/门等阻挡物），则对该车辆改为可通行的小代价。
        /// </summary>
        public static void CalculatedCostAtPostfix(object __instance, IntVec3 cell, ref int __result)
        {
            try
            {
                if (__result < 10000) return;

                Map map = DrawbridgeRefs.GetGridMap(__instance);
                if (map == null || !cell.InBounds(map)) return;

                TerrainDef terrain = map.terrainGrid.TerrainAt(cell);
                if (!IsWaterLike(terrain)) return;

                object vehicleDefObj = DrawbridgeRefs.GetVehicleDef(__instance);
                ThingDef vehicleDef = vehicleDefObj as ThingDef;
                if (vehicleDef == null) return;

                // 只有“纯地形阻挡”（水面）才放宽；被墙/门/栅栏等建筑阻挡的格子保持不变
                if (DrawbridgeRefs.TerrainCostAt(vehicleDefObj, terrain) < 10000) return;
                if (HasBlockingThing(map, cell)) return;

                IntVec2 size = vehicleDef.size;
                if (!IsCoveredByLoweredBridgeFootprint(map, cell, size)) return;

                __result = HaloCost;
                if (!loggedActive)
                {
                    loggedActive = true;
                    Log.Message("[IR-DrawbridgeFix] Lowered drawbridge footprint relaxation active at " + cell + " for " + vehicleDef.defName + " (size " + size.x + "x" + size.z + ").");
                }
            }
            catch (Exception ex)
            {
                if (!loggedCostError)
                {
                    loggedCostError = true;
                    Log.Error("[IR-DrawbridgeFix] CalculatedCostAt postfix error: " + ex);
                }
            }
        }

        /// <summary>
        /// TerrainGrid.DoTerrainChangedEffects 的后置补丁：
        /// 当某格地形在 sd_bridges_fake* 与真实地形之间切换（吊桥放下/收起）时，
        /// 重算该格周围足够大范围内的车辆通行代价，使桥面/探出格的通行状态立即同步。
        /// </summary>
        public static void DoTerrainChangedEffectsPostfix(TerrainGrid __instance, IntVec3 c, TerrainDef oldTerr, TerrainDef newTerr)
        {
            try
            {
                if (!DrawbridgeFixMod.IsBridgeDeckTerrain(oldTerr) && !DrawbridgeFixMod.IsBridgeDeckTerrain(newTerr)) return;
                if (Current.ProgramState != ProgramState.Playing) return;

                Map map = DrawbridgeRefs.GetTerrainGridMap(__instance);
                if (map == null || !c.InBounds(map)) return;

                RefreshAround(map, new CellRect(c.x, c.z, 1, 1));
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[IR-DrawbridgeFix] DoTerrainChangedEffects postfix error: " + ex, 0x1D0B1D7);
            }
        }

        /// <summary>吊桥建筑生成（放下）后刷新周围代价。</summary>
        public static void ThingSpawnedPostfix(Thing __instance)
        {
            try
            {
                if (!DrawbridgeFixMod.IsLoweredDrawbridge(__instance)) return;
                if (Current.ProgramState != ProgramState.Playing) return;
                Map map = __instance.Map;
                if (map == null) return;
                RefreshAround(map, GenAdj.OccupiedRect(__instance));
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[IR-DrawbridgeFix] ThingSpawned postfix error: " + ex, 0x1D0B1D8);
            }
        }

        /// <summary>吊桥建筑移除（收起/被毁）前刷新周围代价。</summary>
        public static void ThingDespawnPrefix(Thing __instance)
        {
            try
            {
                if (!DrawbridgeFixMod.IsLoweredDrawbridge(__instance)) return;
                if (Current.ProgramState != ProgramState.Playing) return;
                Map map = __instance.Map;
                if (map == null) return;
                RefreshAround(map, GenAdj.OccupiedRect(__instance));
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[IR-DrawbridgeFix] ThingDespawn prefix error: " + ex, 0x1D0B1D9);
            }
        }

        private static void RefreshAround(Map map, CellRect rect)
        {
            int radius = DrawbridgeRefs.GetRecalcRadius();
            CellRect area = rect.ExpandedBy(radius).ClipInsideMap(map);
            for (int x = area.minX; x <= area.maxX; x++)
            {
                for (int z = area.minZ; z <= area.maxZ; z++)
                {
                    DrawbridgeRefs.RecalculatePathCostAt(new IntVec3(x, 0, z), map);
                }
            }
        }

        private static bool IsWaterLike(TerrainDef terrain)
        {
            if (terrain == null) return false;
            if (terrain.IsWater) return true;
            if (terrain.tags != null && terrain.tags.Contains("Water")) return true;
            return terrain.defName != null && terrain.defName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// cell 是否落在“某辆车的中心位于已放下吊桥桥面格时，车体矩形（VehicleRect）覆盖到的范围”内。
        /// VehicleRect 在东西朝向时沿 x 占 size.z 格、沿 z 占 size.x 格；南北朝向时相反。
        /// </summary>
        private static bool IsCoveredByLoweredBridgeFootprint(Map map, IntVec3 cell, IntVec2 size)
        {
            int hx = Mathf.Max(0, size.x / 2);
            int hz = Mathf.Max(0, size.z / 2);

            // 东西朝向（VehicleRect(center, East, size)）
            for (int dx = -hz; dx <= hz; dx++)
            {
                for (int dz = -hx; dz <= hx; dz++)
                {
                    IntVec3 deck = new IntVec3(cell.x + dx, 0, cell.z + dz);
                    if (!deck.InBounds(map)) continue;
                    if (!IsLoweredBridgeDeckCell(map, deck)) continue;
                    if (GenAdj.OccupiedRect(deck, Rot4.East, size).Contains(cell)) return true;
                }
            }

            // 南北朝向（VehicleRect(center, North, size)）
            for (int dx = -hx; dx <= hx; dx++)
            {
                for (int dz = -hz; dz <= hz; dz++)
                {
                    IntVec3 deck = new IntVec3(cell.x + dx, 0, cell.z + dz);
                    if (!deck.InBounds(map)) continue;
                    if (!IsLoweredBridgeDeckCell(map, deck)) continue;
                    if (GenAdj.OccupiedRect(deck, Rot4.North, size).Contains(cell)) return true;
                }
            }
            return false;
        }

        /// <summary>该格是否为“放下的吊桥”的桥面格：假地形 + 其上有已放下的吊桥建筑。</summary>
        private static bool IsLoweredBridgeDeckCell(Map map, IntVec3 cell)
        {
            if (!DrawbridgeFixMod.IsBridgeDeckTerrain(map.terrainGrid.TerrainAt(cell))) return false;
            ThingGrid thingGrid = map.thingGrid;
            lock (thingGrid)
            {
                List<Thing> things = thingGrid.ThingsListAt(cell);
                for (int i = 0; i < things.Count; i++)
                {
                    if (DrawbridgeFixMod.IsLoweredDrawbridge(things[i])) return true;
                }
            }
            return false;
        }

        private static bool HasBlockingThing(Map map, IntVec3 cell)
        {
            ThingGrid thingGrid = map.thingGrid;
            lock (thingGrid)
            {
                List<Thing> things = thingGrid.ThingsListAt(cell);
                for (int i = 0; i < things.Count; i++)
                {
                    Thing t = things[i];
                    if (t == null || !t.Spawned || t.Destroyed) continue;
                    if (DrawbridgeRefs.IsVehiclePawn(t)) continue;
                    if (t.def.passability == Traversability.Impassable) return true;
                    if (t.def.IsFence) return true;
                    if (DrawbridgeRefs.ImpassableForVehicles(t.def)) return true;
                }
            }
            return false;
        }
    }
}
