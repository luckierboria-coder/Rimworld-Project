using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MVO.HatchSixSleepers
{
    [StaticConstructorOnStartup]
    public static class HatchSixSleepersMod
    {
        static HatchSixSleepersMod()
        {
            new Harmony("oels.mvo.hatchsixsleepers").PatchAll(Assembly.GetExecutingAssembly());
            Log.Message("[HatchSixSleepers] Patched Building_Bed for MVO_Hatch: 6 sleeping slots in a 3x3 footprint.");
        }
    }

    public static class HatchLayout
    {
        public const string HatchDefName = "MVO_Hatch";
        public const int SlotCount = 6;
        public const int Columns = 3;

        public static bool IsHatch(Building_Bed bed)
        {
            return bed != null && bed.def != null && bed.def.defName == HatchDefName;
        }

        // Slot indices 0..2 keep the vanilla head-row positions; 3..5 form a second row
        // one cell toward the foot end, so all six cells stay inside the 3x3 footprint.
        public static IntVec3 SlotPosition(Building_Bed bed, int index, bool footSlot)
        {
            CellRect rect = GenAdj.OccupiedRect(bed.Position, bed.Rotation, bed.def.size);
            if (index < 0) index = 0;
            if (index >= SlotCount) index = SlotCount - 1;
            int row = index / Columns;
            int col = index % Columns;
            IntVec3 result;
            switch (bed.Rotation.AsInt)
            {
                case 0: // North: head at minZ
                    result = new IntVec3(rect.maxX - col, bed.Position.y, rect.minZ + row);
                    if (footSlot) result.z = rect.maxZ - row;
                    break;
                case 2: // South: head at maxZ
                    result = new IntVec3(rect.minX + col, bed.Position.y, rect.maxZ - row);
                    if (footSlot) result.z = rect.minZ + row;
                    break;
                case 3: // West: head at maxX
                    result = new IntVec3(rect.maxX - row, bed.Position.y, rect.maxZ - col);
                    if (footSlot) result.x = rect.minX + row;
                    break;
                default: // East: head at minX
                    result = new IntVec3(rect.minX + row, bed.Position.y, rect.minZ + col);
                    if (footSlot) result.x = rect.maxX - row;
                    break;
            }
            return result;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), "get_SleepingSlotsCount")]
    internal static class Patch_get_SleepingSlotsCount
    {
        private static void Postfix(Building_Bed __instance, ref int __result)
        {
            if (HatchLayout.IsHatch(__instance)) __result = HatchLayout.SlotCount;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetSleepingSlotPos))]
    internal static class Patch_GetSleepingSlotPos
    {
        private static bool Prefix(Building_Bed __instance, int index, ref IntVec3 __result)
        {
            if (!HatchLayout.IsHatch(__instance)) return true;
            __result = HatchLayout.SlotPosition(__instance, index, false);
            return false;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetFootSlotPos))]
    internal static class Patch_GetFootSlotPos
    {
        private static bool Prefix(Building_Bed __instance, int index, ref IntVec3 __result)
        {
            if (!HatchLayout.IsHatch(__instance)) return true;
            __result = HatchLayout.SlotPosition(__instance, index, true);
            return false;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetCurOccupant))]
    internal static class Patch_GetCurOccupant
    {
        private static bool Prefix(Building_Bed __instance, int slotIndex, ref Pawn __result)
        {
            if (!HatchLayout.IsHatch(__instance)) return true;
            __result = null;
            if (!__instance.Spawned || slotIndex < 0 || slotIndex >= HatchLayout.SlotCount) return false;
            IntVec3 pos = HatchLayout.SlotPosition(__instance, slotIndex, false);
            List<Thing> things = __instance.Map.thingGrid.ThingsListAt(pos);
            for (int i = 0; i < things.Count; i++)
            {
                Pawn pawn = things[i] as Pawn;
                if (pawn != null && pawn.CurJob != null && pawn.GetPosture().InBed())
                {
                    __result = pawn;
                    return false;
                }
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetCurOccupantSlotIndex))]
    internal static class Patch_GetCurOccupantSlotIndex
    {
        private static bool Prefix(Building_Bed __instance, Pawn curOccupant, ref int __result)
        {
            if (!HatchLayout.IsHatch(__instance)) return true;
            for (int i = 0; i < HatchLayout.SlotCount; i++)
            {
                if (__instance.GetCurOccupant(i) == curOccupant)
                {
                    __result = i;
                    return false;
                }
            }
            Log.Error("Could not find pawn " + curOccupant + " on any of sleeping slots.");
            __result = 0;
            return false;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), nameof(Building_Bed.GetCurOccupantAt))]
    internal static class Patch_GetCurOccupantAt
    {
        private static bool Prefix(Building_Bed __instance, IntVec3 pos, ref Pawn __result)
        {
            if (!HatchLayout.IsHatch(__instance)) return true;
            for (int i = 0; i < HatchLayout.SlotCount; i++)
            {
                if (HatchLayout.SlotPosition(__instance, i, false) == pos)
                {
                    __result = __instance.GetCurOccupant(i);
                    return false;
                }
            }
            __result = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), "get_AnyUnoccupiedSleepingSlot")]
    internal static class Patch_get_AnyUnoccupiedSleepingSlot
    {
        private static bool Prefix(Building_Bed __instance, ref bool __result)
        {
            if (!HatchLayout.IsHatch(__instance)) return true;
            for (int i = 0; i < HatchLayout.SlotCount; i++)
            {
                if (__instance.GetCurOccupant(i) == null)
                {
                    __result = true;
                    return false;
                }
            }
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Building_Bed), "get_AnyOccupants")]
    internal static class Patch_get_AnyOccupants
    {
        private static bool Prefix(Building_Bed __instance, ref bool __result)
        {
            if (!HatchLayout.IsHatch(__instance)) return true;
            for (int i = 0; i < HatchLayout.SlotCount; i++)
            {
                if (__instance.GetCurOccupant(i) != null)
                {
                    __result = true;
                    return false;
                }
            }
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(RestUtility), nameof(RestUtility.GetBedSleepingSlotPosFor))]
    internal static class Patch_GetBedSleepingSlotPosFor
    {
        private static bool Prefix(Pawn pawn, Building_Bed bed, ref IntVec3 __result)
        {
            if (!HatchLayout.IsHatch(bed)) return true;
            int? assignedSlot;
            if (bed.IsOwner(pawn, out assignedSlot))
            {
                __result = HatchLayout.SlotPosition(bed, assignedSlot.Value, false);
                return false;
            }
            var owners = bed.OwnersForReading;
            for (int i = 0; i < HatchLayout.SlotCount; i++)
            {
                Pawn occupant = bed.GetCurOccupant(i);
                if ((i >= owners.Count || owners[i] == null) && occupant == pawn)
                {
                    __result = HatchLayout.SlotPosition(bed, i, false);
                    return false;
                }
            }
            for (int j = 0; j < HatchLayout.SlotCount; j++)
            {
                Pawn occupant = bed.GetCurOccupant(j);
                if ((j >= owners.Count || owners[j] == null) && occupant == null)
                {
                    __result = HatchLayout.SlotPosition(bed, j, false);
                    return false;
                }
            }
            Log.Error("Could not find good sleeping slot position for " + pawn + ". Perhaps AnyUnoccupiedSleepingSlot check is missing somewhere.");
            __result = HatchLayout.SlotPosition(bed, 0, false);
            return false;
        }
    }
}
