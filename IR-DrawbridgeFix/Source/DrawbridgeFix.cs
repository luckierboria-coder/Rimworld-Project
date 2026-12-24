using System;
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
    /// 让宽体车辆可以通过 [sd] Bridges 放下的吊桥。
    ///
    /// 根因：
    ///   Vehicle Framework 的寻路要求车辆整个占地矩形（VehicleRect）内的每个格子都可通行：
    ///   1) VehiclePathFinder 对每个候选中心格遍历 VehicleRect 逐格调用 Drivable；
    ///   2) RegionSourceNormal / VehicleRegionTypeUtility 用 FullRectWalkable 校验车体空间。
    ///   RX97 动物车占地 (3,7)，而放下的吊桥只有 1~2 格宽，吊桥两侧是水面；
    ///   动物车的 customTerrainCosts 又用 DisallowTerrainWithTag="Water" 禁掉了所有带 Water 标签的地形，
    ///   于是车体矩形必然压到两侧水面，寻路判定无路可走。
    ///
    /// 修复思路：
    ///   sd_bridges 放下吊桥时会把桥面格子的地形替换为 sd_bridges_fake* 假地形（无 Water 标签、pathCost 0）。
    ///   本补丁在车辆寻路网格计算单格代价时，把“紧邻吊桥桥面的水面格”对宽度 >= 2 的车辆改为可通行（小代价），
    ///   相当于允许车体在桥面两侧各探出 1 格。因为车辆中心仍必须落在桥面/相邻格上（再往外一格的水面仍不可通行），
    ///   宽车只能沿桥面中心线通过，不会真正开到水面上。
    ///   吊桥收起（假地形恢复为真实水面）时立即重算相邻格代价，恢复原状。
    /// </summary>
    [StaticConstructorOnStartup]
    public static class DrawbridgeFixMod
    {
        public const string HarmonyId = "allen.irdrawbridgefix";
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

                MethodInfo calcMethod = AccessTools.Method(
                    DrawbridgeRefs.VehiclePathGridType,
                    "CalculatedCostAt",
                    new[] { typeof(IntVec3), typeof(StringBuilder) });
                if (calcMethod != null)
                {
                    harmony.Patch(
                        calcMethod,
                        postfix: new HarmonyMethod(AccessTools.Method(typeof(DrawbridgePatches), nameof(DrawbridgePatches.CalculatedCostAtPostfix))));
                }
                else
                {
                    Log.Warning("[IR-DrawbridgeFix] Vehicles.VehiclePathGrid.CalculatedCostAt not found; bridge halo patch skipped.");
                }

                MethodInfo terrainChangedMethod = AccessTools.Method(typeof(TerrainGrid), "DoTerrainChangedEffects");
                if (terrainChangedMethod != null)
                {
                    harmony.Patch(
                        terrainChangedMethod,
                        postfix: new HarmonyMethod(AccessTools.Method(typeof(DrawbridgePatches), nameof(DrawbridgePatches.DoTerrainChangedEffectsPostfix))));
                }
                else
                {
                    Log.Warning("[IR-DrawbridgeFix] TerrainGrid.DoTerrainChangedEffects not found; bridge refresh patch skipped.");
                }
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
                PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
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
    }

    public static class DrawbridgePatches
    {
        private const int HaloCost = 1;
        private static bool loggedCostError;

        /// <summary>
        /// VehiclePathGrid.CalculatedCostAt 的后置补丁：
        /// 原本不可通行（>= 10000）的水面格，如果紧邻放下的吊桥桥面（sd_bridges_fake* 地形），
        /// 且阻挡原因只是地形（没有墙/门等阻挡物），则对宽度 >= 2 的车辆改为可通行的小代价。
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
                if (!IsAdjacentToBridgeDeck(map, cell)) return;

                object vehicleDefObj = DrawbridgeRefs.GetVehicleDef(__instance);
                ThingDef vehicleDef = vehicleDefObj as ThingDef;
                if (vehicleDef == null) return;

                IntVec2 size = vehicleDef.size;
                if (Mathf.Min(size.x, size.z) < 2) return;

                // 只有“纯地形阻挡”才放宽；被墙/门/栅栏等建筑阻挡的格子保持不变
                if (DrawbridgeRefs.TerrainCostAt(vehicleDefObj, terrain) < 10000) return;
                if (HasBlockingThing(map, cell)) return;

                __result = HaloCost;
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
        /// 重算该格周围 8 格的车辆通行代价，使桥面两侧“探出格”的通行状态立即同步。
        /// </summary>
        public static void DoTerrainChangedEffectsPostfix(TerrainGrid __instance, IntVec3 c, TerrainDef oldTerr, TerrainDef newTerr)
        {
            try
            {
                if (!DrawbridgeFixMod.IsBridgeDeckTerrain(oldTerr) && !DrawbridgeFixMod.IsBridgeDeckTerrain(newTerr)) return;

                Map map = DrawbridgeRefs.GetTerrainGridMap(__instance);
                if (map == null || !c.InBounds(map)) return;

                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        IntVec3 neighbor = new IntVec3(c.x + dx, 0, c.z + dz);
                        if (neighbor.InBounds(map))
                        {
                            DrawbridgeRefs.RecalculatePathCostAt(neighbor, map);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[IR-DrawbridgeFix] DoTerrainChangedEffects postfix error: " + ex, 0x1D0B1D7);
            }
        }

        private static bool IsWaterLike(TerrainDef terrain)
        {
            if (terrain == null) return false;
            if (terrain.IsWater) return true;
            if (terrain.tags != null && terrain.tags.Contains("Water")) return true;
            return terrain.defName != null && terrain.defName.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsAdjacentToBridgeDeck(Map map, IntVec3 cell)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    IntVec3 neighbor = new IntVec3(cell.x + dx, 0, cell.z + dz);
                    if (!neighbor.InBounds(map)) continue;
                    if (DrawbridgeFixMod.IsBridgeDeckTerrain(map.terrainGrid.TerrainAt(neighbor))) return true;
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
