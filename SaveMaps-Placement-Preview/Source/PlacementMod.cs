using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace SaveMapsPlacement;

/// <summary>
/// 模组入口：在 RimWorld 启动时找到 Save Maps (Continued) 的程序集，
/// 用 Harmony 给它的两个静态方法打前缀补丁。
/// 找不到 Save Maps 时只记录警告，不影响游戏启动。
/// </summary>
[StaticConstructorOnStartup]
public static class PlacementMod
{
    public const string HarmonyId = "deliyami.savemaps.placement";

    public static bool SaveMapsFound { get; private set; }

    /// <summary>Save Maps 的 SettlementGeneration.DoSettlementGeneration，确认落点后通过反射回调。</summary>
    public static MethodInfo DoSettlementGenerationMethod { get; private set; }

    static PlacementMod()
    {
        try
        {
            Type settlementGeneration = null;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    settlementGeneration = asm.GetType("LocationGeneration.SettlementGeneration", false);
                }
                catch
                {
                    settlementGeneration = null;
                }

                if (settlementGeneration != null)
                {
                    break;
                }
            }

            if (settlementGeneration == null)
            {
                Log.Warning("[SaveMaps Placement] 未找到 Save Maps (Continued)（LocationGeneration.SettlementGeneration），落点选择补丁未启用。");
                return;
            }

            MethodInfo doGen = settlementGeneration.GetMethod(
                "DoSettlementGeneration", BindingFlags.Public | BindingFlags.Static);
            MethodInfo getOffset = settlementGeneration.GetMethod(
                "getOffsetPosition", BindingFlags.NonPublic | BindingFlags.Static);

            if (doGen == null || getOffset == null)
            {
                Log.Warning("[SaveMaps Placement] Save Maps 的方法签名与预期不符，落点选择补丁未启用。");
                return;
            }

            Harmony harmony = new Harmony(HarmonyId);
            harmony.Patch(doGen, prefix: new HarmonyMethod(FindPatch(nameof(PlacementPatches.DoSettlementGenerationPrefix))));
            harmony.Patch(getOffset, prefix: new HarmonyMethod(FindPatch(nameof(PlacementPatches.GetOffsetPositionPrefix))));

            DoSettlementGenerationMethod = doGen;
            SaveMapsFound = true;
            Log.Message("[SaveMaps Placement] 已启用：通过开发者菜单导入蓝图时可选择落点并预览。");
        }
        catch (Exception e)
        {
            Log.Error("[SaveMaps Placement] 初始化失败: " + e);
        }
    }

    private static MethodInfo FindPatch(string name)
    {
        return typeof(PlacementPatches).GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    }
}

/// <summary>
/// Harmony 补丁。
/// 参数名必须与 Save Maps 1.7 编译产物中的参数名一致（已对照 LocationGeneration.dll 校验）：
///   DoSettlementGeneration(Map map, string path, LocationDef locationDef, Faction faction,
///                          bool disableFog, bool destroyEverything, bool excludeColonists)
///   getOffsetPosition(LocationDef locationDef, IntVec3 cell, IntVec3 offset)
/// locationDef 用 object 接收，避免编译期依赖 LocationGeneration.dll。
/// </summary>
public static class PlacementPatches
{
    public static bool DoSettlementGenerationPrefix(
        Map map, string path, object locationDef, Faction faction,
        bool disableFog, bool destroyEverything, bool excludeColonists)
    {
        try
        {
            if (PlacementSession.Bypass)
            {
                return true;
            }

            // 只拦截开发者菜单的蓝图加载：locationDef 为 null，且路径位于 SavedMapPresets 目录下。
            // NPC 定居点 / “拜访定居点”功能传入的是非 null 的 LocationDef，不受影响。
            if (locationDef != null)
            {
                return true;
            }

            if (string.IsNullOrEmpty(path) || !PlacementSession.IsBlueprintPath(path))
            {
                return true;
            }

            if (PlacementSession.Active != null)
            {
                return true;
            }

            if (map == null || map != Find.CurrentMap)
            {
                return true;
            }

            if (!System.IO.File.Exists(path))
            {
                return true;
            }

            PlacementSession session = new PlacementSession(map, path, faction, disableFog, destroyEverything, excludeColonists);
            PlacementSession.Active = session;
            Find.WindowStack.Add(new Dialog_BlueprintPlacement(session));
            return false; // 跳过原方法，等玩家在窗口里确认落点后再调用
        }
        catch (Exception e)
        {
            Log.Error("[SaveMaps Placement] 拦截蓝图导入时出错，回退为原版行为: " + e);
            PlacementSession.Active = null;
            return true;
        }
    }

    public static bool GetOffsetPositionPrefix(object locationDef, IntVec3 cell, IntVec3 offset, ref IntVec3 __result)
    {
        // 原方法在 locationDef == null 时返回 cell + offset（开发者菜单加载时 offset 恒为 Zero）。
        // 这里把玩家选择的落点偏移叠加上去；其他调用路径（locationDef 非 null）完全走原逻辑。
        if (locationDef == null && PlacementSession.CustomOffsetActive)
        {
            __result = cell + offset + PlacementSession.CustomOffset;
            return false;
        }

        return true;
    }
}
