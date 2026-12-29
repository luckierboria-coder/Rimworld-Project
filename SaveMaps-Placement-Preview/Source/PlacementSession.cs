using System;
using System.Reflection;
using RimWorld;
using Verse;

namespace SaveMapsPlacement;

/// <summary>
/// 一次落点选择会话：保存被拦截的导入参数、当前偏移与预览数据。
/// 确认后设置静态偏移标志并回调 Save Maps 的原始方法。
/// </summary>
public sealed class PlacementSession
{
    // ---- 供 Harmony 补丁读取的静态状态 ----
    public static PlacementSession Active;
    public static bool Bypass;
    public static bool CustomOffsetActive;
    public static IntVec3 CustomOffset;

    public readonly Map Map;
    public readonly string Path;
    public readonly Faction Faction;
    public readonly bool DisableFog;
    public readonly bool DestroyEverything;
    public readonly bool ExcludeColonists;
    public readonly BlueprintPreview Preview;

    /// <summary>当前选择的偏移：实际落点 = 蓝图原坐标 + Offset。</summary>
    public IntVec3 Offset;

    public bool Confirmed;

    public PlacementSession(Map map, string path, Faction faction, bool disableFog, bool destroyEverything, bool excludeColonists)
    {
        Map = map;
        Path = path;
        Faction = faction;
        DisableFog = disableFog;
        DestroyEverything = destroyEverything;
        ExcludeColonists = excludeColonists;
        Preview = BlueprintPreview.Load(path);
        Offset = IntVec3.Zero;
    }

    /// <summary>开发者菜单加载的蓝图都位于 Config/SavedMapPresets 目录下。</summary>
    public static bool IsBlueprintPath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        string normalized = path.Replace('\\', '/');
        return normalized.IndexOf("/SavedMapPresets/", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>确认落点：带着偏移重新调用 Save Maps 的 DoSettlementGeneration。</summary>
    public void Confirm()
    {
        if (Confirmed)
        {
            return;
        }

        Confirmed = true;

        MethodInfo doGen = PlacementMod.DoSettlementGenerationMethod;
        if (doGen == null)
        {
            Log.Error("[SaveMaps Placement] 找不到 DoSettlementGeneration，无法导入。");
            Active = null;
            return;
        }

        Bypass = true;
        CustomOffsetActive = true;
        CustomOffset = Offset;
        try
        {
            doGen.Invoke(null, new object[]
            {
                Map, Path, null, Faction, DisableFog, DestroyEverything, ExcludeColonists
            });
        }
        catch (Exception e)
        {
            Exception inner = e is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : e;
            Log.Error("[SaveMaps Placement] 导入蓝图失败: " + inner);
        }
        finally
        {
            Bypass = false;
            CustomOffsetActive = false;
            CustomOffset = IntVec3.Zero;
            Active = null;
        }
    }

    /// <summary>取消：不改动地图，什么都不做。</summary>
    public void Cancel()
    {
        if (!Confirmed)
        {
            Active = null;
        }
    }
}
