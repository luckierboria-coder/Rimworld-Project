using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Allen.PEDeskTwoStudents
{
    [StaticConstructorOnStartup]
    public static class Boot
    {
        static Boot()
        {
            try
            {
                Logic.Install();
            }
            catch (Exception ex)
            {
                Log.Error("[PE-DeskTwoStudents] Failed to install: " + ex);
            }
        }
    }

    public static class Logic
    {
        private const string HarmonyId = "allen.pe.desktwostudents";
        private const int MaxPerDesk = 2;

        private static bool loggedError;
        private static FieldInfo allowUsingField;
        private static Type compSchoolDeskType;
        private static MethodInfo deskSpotMethod;
        private static FieldInfo studyGroupField;
        private static FieldInfo classroomField;
        private static MethodInfo getLearningBoardMethod;
        private static FieldInfo pawnField;

        private static void LogOnce(string msg)
        {
            if (!loggedError)
            {
                loggedError = true;
                Log.Error("[PE-DeskTwoStudents] " + msg);
            }
        }

        private static List<IntVec3> GetCells(Thing desk)
        {
            List<IntVec3> list = new List<IntVec3>();
            if (desk == null || desk.InteractionCells == null) return list;
            IEnumerable en = desk.InteractionCells as IEnumerable;
            if (en != null)
            {
                foreach (object o in en)
                {
                    if (o is IntVec3) list.Add((IntVec3)o);
                }
            }
            return list;
        }

        private static IntVec3 DefaultSpot(Thing desk)
        {
            if (desk == null) return IntVec3.Invalid;
            List<IntVec3> cells = GetCells(desk);
            bool hasMulti = desk.def != null && desk.def.multipleInteractionCellOffsets != null && desk.def.multipleInteractionCellOffsets.Count > 0;
            if (hasMulti && cells.Count > 0) return cells[0];
            if (desk.def != null && desk.def.hasInteractionCell) return desk.InteractionCell;
            return desk.Position;
        }

        // Pawn-specific replacement for DeskSpotForStudent(Thing desk).
        // Called from transpilers with (Thing desk, Pawn pawn) on the stack.
        public static IntVec3 SpotForPawn(Thing desk, Pawn pawn)
        {
            if (desk == null) return IntVec3.Invalid;
            List<IntVec3> cells = GetCells(desk);
            if (cells.Count <= 1 || pawn == null || !pawn.Spawned || pawn.Map == null || desk.Map != pawn.Map)
                return DefaultSpot(desk);

            IntVec3 found;
            if (TryFindFreeSpot(desk, pawn, out found)) return found;
            return DefaultSpot(desk);
        }

        private static bool TryFindFreeSpot(Thing desk, Pawn pawn, out IntVec3 spot)
        {
            spot = IntVec3.Invalid;
            if (desk == null || pawn == null || pawn.Map == null || desk.Map != pawn.Map) return false;
            List<IntVec3> cells = GetCells(desk);
            if (cells.Count == 0) return false;

            object prevAllow = allowUsingField != null ? allowUsingField.GetValue(null) : null;
            bool changedAllow = false;
            try
            {
                if (allowUsingField != null)
                {
                    allowUsingField.SetValue(null, true);
                    changedAllow = true;
                }
                for (int i = 0; i < cells.Count; i++)
                {
                    IntVec3 c = cells[i];
                    if (c == IntVec3.Invalid) continue;
                    if (ReservationUtility.CanReserveSittableOrSpot(pawn, c, desk, false))
                    {
                        spot = c;
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                LogOnce("TryFindFreeSpot error: " + ex);
                return false;
            }
            finally
            {
                if (changedAllow) allowUsingField.SetValue(null, prevAllow);
            }
        }

        private static bool CanUseDeskForPawn(Thing desk, Pawn pawn)
        {
            if (desk == null || pawn == null || !pawn.Spawned || desk.Map != pawn.Map || desk.Destroyed) return false;
            int cellCount = GetCells(desk).Count;
            int maxPawns = cellCount > 1 ? MaxPerDesk : 1;
            if (!ReservationUtility.CanReserve(pawn, new LocalTargetInfo(desk), maxPawns, -1, null, false))
                return false;

            IntVec3 spot;
            if (cellCount > 1)
                return TryFindFreeSpot(desk, pawn, out spot);
            return ReservationUtility.CanReserveSittableOrSpot(pawn, DefaultSpot(desk), desk, false);
        }

        // Replacement for private JobGiver_AttendClass.FindUnoccupiedThing(List<Thing>, Pawn, Predicate<Thing>)
        public static bool FindUnoccupiedThingPrefix(List<Thing> things, Pawn pawn, Predicate<Thing> thingValidator, ref Thing __result)
        {
            __result = null;
            if (things == null || pawn == null) return false;
            try
            {
                for (int i = 0; i < things.Count; i++)
                {
                    Thing t = things[i];
                    if (t == null || t.Destroyed || !t.Spawned) continue;
                    if (thingValidator != null && !thingValidator(t)) continue;
                    if (CanUseDeskForPawn(t, pawn))
                    {
                        __result = t;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                LogOnce("FindUnoccupiedThingPrefix error: " + ex);
            }
            return false;
        }

        // Postfix on ClassSubjectLogic.get_BenchCount: school desks with >=2 interaction cells count as 2 workspaces
        public static void BenchCountPostfix(object __instance, ref int __result)
        {
            try
            {
                if (__instance == null || studyGroupField == null || classroomField == null || getLearningBoardMethod == null) return;
                object sg = studyGroupField.GetValue(__instance);
                if (sg == null) return;
                object classroom = classroomField.GetValue(sg);
                if (classroom == null) return;
                ThingComp boardComp = getLearningBoardMethod.Invoke(classroom, null) as ThingComp;
                Thing boardThing = boardComp != null ? boardComp.parent : null;
                if (boardThing == null) return;
                CompFacility fac = boardThing.TryGetComp<CompFacility>();
                if (fac == null || fac.LinkedBuildings == null) return;

                MethodInfo getBenches = AccessTools.Method(__instance.GetType(), "GetValidLearningBenches");
                if (getBenches == null) return;
                IEnumerable benchesObj = getBenches.Invoke(__instance, null) as IEnumerable;
                if (benchesObj == null) return;
                HashSet<ThingDef> validDefs = new HashSet<ThingDef>();
                foreach (object o in benchesObj)
                {
                    if (o is ThingDef) validDefs.Add((ThingDef)o);
                }

                int extra = 0;
                foreach (Thing t in fac.LinkedBuildings)
                {
                    if (t == null || t.def == null || t.Destroyed) continue;
                    if (!validDefs.Contains(t.def)) continue;
                    bool isSchoolDesk = compSchoolDeskType != null ? t.def.HasComp(compSchoolDeskType) : true;
                    if (!isSchoolDesk) continue;
                    if (GetCells(t).Count >= 2) extra++;
                }
                __result += extra;
            }
            catch (Exception ex)
            {
                LogOnce("BenchCountPostfix error: " + ex);
            }
        }

        private static MethodInfo SpotMethod()
        {
            return AccessTools.Method(typeof(Logic), nameof(SpotForPawn), new Type[] { typeof(Thing), typeof(Pawn) });
        }

        // Transpiler for JobDriver_AttendClass.TryMakePreToilReservations:
        // - maxPawns for desk Reserve: 1 -> 2 (the ldc.i4.1 right before ldc.i4.m1 stackCount)
        // - DeskSpotForStudent(desk) -> SpotForPawn(desk, this.pawn)
        public static IEnumerable<CodeInstruction> TryMakePreToilTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new List<CodeInstruction>(instructions);
            int stackCountIdx = codes.FindIndex(c => c.opcode == OpCodes.Ldc_I4_M1);
            if (stackCountIdx > 0 && codes[stackCountIdx - 1].opcode == OpCodes.Ldc_I4_1)
            {
                codes[stackCountIdx - 1] = new CodeInstruction(OpCodes.Ldc_I4_2);
            }

            List<CodeInstruction> result = new List<CodeInstruction>();
            for (int i = 0; i < codes.Count; i++)
            {
                CodeInstruction ci = codes[i];
                if (ci.Calls(deskSpotMethod))
                {
                    result.Add(new CodeInstruction(OpCodes.Ldarg_0));
                    result.Add(new CodeInstruction(OpCodes.Ldfld, pawnField));
                    result.Add(new CodeInstruction(OpCodes.Call, SpotMethod()));
                }
                else
                {
                    result.Add(ci);
                }
            }
            return result;
        }

        // Transpiler for iterator MoveNext of JobDriver_AttendClass.MakeNewToils
        public static IEnumerable<CodeInstruction> MakeNewToilsMoveNextTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            FieldInfo outerThis = __originalMethod != null && __originalMethod.DeclaringType != null
                ? __originalMethod.DeclaringType.GetField("<>4__this", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                : null;
            MethodInfo sm = SpotMethod();
            List<CodeInstruction> result = new List<CodeInstruction>();
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.Calls(deskSpotMethod) && outerThis != null)
                {
                    result.Add(new CodeInstruction(OpCodes.Ldarg_0));
                    result.Add(new CodeInstruction(OpCodes.Ldfld, outerThis));
                    result.Add(new CodeInstruction(OpCodes.Ldfld, pawnField));
                    result.Add(new CodeInstruction(OpCodes.Call, sm));
                }
                else
                {
                    result.Add(ci);
                }
            }
            return result;
        }

        // Transpiler for StudyGroup.IsStudentPresentAndAttending(Pawn student)
        public static IEnumerable<CodeInstruction> IsStudentPresentTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo sm = SpotMethod();
            List<CodeInstruction> result = new List<CodeInstruction>();
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.Calls(deskSpotMethod))
                {
                    result.Add(new CodeInstruction(OpCodes.Ldarg_1));
                    result.Add(new CodeInstruction(OpCodes.Call, sm));
                }
                else
                {
                    result.Add(ci);
                }
            }
            return result;
        }

        public static void Install()
        {
            Type tDriver = AccessTools.TypeByName("ProgressionEducation.JobDriver_AttendClass");
            Type tJG = AccessTools.TypeByName("ProgressionEducation.JobGiver_AttendClass");
            Type tSG = AccessTools.TypeByName("ProgressionEducation.StudyGroup");
            Type tSubject = AccessTools.TypeByName("ProgressionEducation.ClassSubjectLogic");
            Type tTimeUtil = AccessTools.TypeByName("ProgressionEducation.TimeAssignmentUtility");
            compSchoolDeskType = AccessTools.TypeByName("ProgressionEducation.CompSchoolDesk");

            if (tDriver == null || tJG == null || tSG == null || tSubject == null)
            {
                Log.Warning("[PE-DeskTwoStudents] ProgressionEducation types not found; patch disabled.");
                return;
            }

            deskSpotMethod = AccessTools.Method(tDriver, "DeskSpotForStudent", new Type[] { typeof(Thing) });
            pawnField = typeof(JobDriver).GetField("pawn");
            allowUsingField = tTimeUtil != null ? AccessTools.Field(tTimeUtil, "allowUsing") : null;
            studyGroupField = AccessTools.Field(tSubject, "studyGroup");
            if (studyGroupField != null)
            {
                classroomField = AccessTools.Field(studyGroupField.FieldType, "classroom");
                if (classroomField != null)
                    getLearningBoardMethod = AccessTools.Method(classroomField.FieldType, "get_LearningBoard");
            }

            Harmony h = new Harmony(HarmonyId);
            int patched = 0;

            if (deskSpotMethod != null)
            {
                MethodInfo mPre = AccessTools.Method(tDriver, "TryMakePreToilReservations");
                if (mPre != null)
                {
                    h.Patch(mPre, null, null, new HarmonyMethod(AccessTools.Method(typeof(Logic), nameof(TryMakePreToilTranspiler))));
                    patched++;
                }

                foreach (Type nt in tDriver.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (nt.Name.Contains("MakeNewToils"))
                    {
                        MethodInfo moveNext = nt.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (moveNext != null && moveNext.GetMethodBody() != null)
                        {
                            // Only patch the iterator that actually calls DeskSpotForStudent
                            bool hasCall = false;
                            try
                            {
                                byte[] il = moveNext.GetMethodBody().GetILAsByteArray();
                                byte[] tok = BitConverter.GetBytes(deskSpotMethod.MetadataToken);
                                for (int i = 0; i + 5 <= il.Length; i++)
                                {
                                    if (il[i] == 0x28 && il[i + 1] == tok[0] && il[i + 2] == tok[1] && il[i + 3] == tok[2] && il[i + 4] == tok[3])
                                    { hasCall = true; break; }
                                }
                            }
                            catch { }
                            if (hasCall)
                            {
                                h.Patch(moveNext, null, null, new HarmonyMethod(AccessTools.Method(typeof(Logic), nameof(MakeNewToilsMoveNextTranspiler))));
                                patched++;
                            }
                        }
                    }
                }

                MethodInfo mPresent = AccessTools.Method(tSG, "IsStudentPresentAndAttending");
                if (mPresent != null)
                {
                    h.Patch(mPresent, null, null, new HarmonyMethod(AccessTools.Method(typeof(Logic), nameof(IsStudentPresentTranspiler))));
                    patched++;
                }
            }

            MethodInfo mFind = AccessTools.Method(tJG, "FindUnoccupiedThing", new Type[] { typeof(List<Thing>), typeof(Pawn), typeof(Predicate<Thing>) });
            if (mFind != null)
            {
                h.Patch(mFind, new HarmonyMethod(AccessTools.Method(typeof(Logic), nameof(FindUnoccupiedThingPrefix))), null, null);
                patched++;
            }

            MethodInfo mBench = AccessTools.PropertyGetter(tSubject, "BenchCount");
            if (mBench != null)
            {
                h.Patch(mBench, null, new HarmonyMethod(AccessTools.Method(typeof(Logic), nameof(BenchCountPostfix))), null);
                patched++;
            }

            Log.Message("[PE-DeskTwoStudents] Patched " + patched + " methods (school desk seats per desk = " + MaxPerDesk + ").");
        }
    }
}
