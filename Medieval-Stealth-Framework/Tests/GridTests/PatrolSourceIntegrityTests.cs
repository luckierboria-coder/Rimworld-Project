using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

internal static class PatrolSourceIntegrityTests
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current != null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "Medieval-Stealth-Framework")))
                return current.FullName;
            current = current.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate the repository root.");
    }

    private static string Read(string root, string relativePath)
    {
        string path = Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Require(File.Exists(path), "Required patrol source file is missing: " + relativePath);
        // Source assertions use LF regardless of checkout platform.
        return File.ReadAllText(path).Replace("\r\n", "\n").Replace("\r", "\n");
    }

    internal static void Run()
    {
        string root = FindRepositoryRoot();
        string modRoot = Path.Combine(root, "Medieval-Stealth-Framework");
        string defsRoot = Path.Combine(modRoot, "1.7", "Defs");
        string languagesRoot = Path.Combine(modRoot, "1.7", "Languages");

        Require(!File.Exists(Path.Combine(defsRoot, "ThingDefs_Buildings", "MFSF_PatrolMarker.xml")),
            "Obsolete physical PatrolMarker Def must stay deleted.");

        string workGiver = Read(root, "Medieval-Stealth-Framework/Source/Work/WorkGiver_Patrol.cs");
        string jobDriver = Read(root, "Medieval-Stealth-Framework/Source/Work/JobDriver_Patrol.cs");
        string mapComponent = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFPatrolMapComponent.cs");
        string route = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFPatrolRoute.cs");
        string defOf = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFDefOf.cs");
        string assignment = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFPatrolAssignment.cs");
        string designator = Read(root, "Medieval-Stealth-Framework/Source/Work/Designator_MSFPatrolNode.cs");
        string editor = Read(root, "Medieval-Stealth-Framework/Source/Work/Dialog_MSFPatrolRouteEditor.cs");
        string gizmos = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_Pawn_GetGizmos.cs");
        string settings = Read(root, "Medieval-Stealth-Framework/Source/Mod/MedievalStealthSettings.cs");
        string targetPatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_AttackTargetFinder_BestAttackTarget.cs");
        string manualTargetPatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_TargetingParameters_CanTarget.cs");
        string sightLifecyclePatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_SightLifecycle.cs");

        Require(workGiver.Contains("class WorkGiver_Patrol : WorkGiver"),
            "Patrol WorkGiver must use the non-scanning WorkGiver base.");
        Require(workGiver.Contains("NonScanJob") &&
            !workGiver.Contains("WorkGiver_Scanner") &&
            !workGiver.Contains("ThingRequest.ForDef") &&
            !workGiver.Contains("PotentialWorkThingsGlobal"),
            "Patrol WorkGiver must not scan map Things.");
        Require(jobDriver.Contains("GotoCell") && !jobDriver.Contains("GotoThing"),
            "Patrol JobDriver must use cell targets and vanilla cell pathing.");
        Require(route.Contains("List<IntVec3>") && !route.Contains("Building_PatrolWaypoint"),
            "Patrol route nodes must be pure map coordinates.");
        Require(mapComponent.Contains("Scribe_Collections.Look") &&
            mapComponent.Contains("PatrolRouteSelectionPolicy") &&
            mapComponent.Contains("TryPrepareNextNode"),
            "Coordinate routes, assignments and traversal state must be map-saved and executable.");
        Require(!defOf.Contains("MFSF_PatrolMarker"),
            "DefOf must not retain the obsolete physical marker.");
        Require(assignment.Contains("List<int> routeIds") &&
            assignment.Contains("draftedMode") && assignment.Contains("Scribe_Collections.Look"),
            "Per-Pawn multi-route assignment and drafted mode must be persisted.");
        Require(designator.Contains("InsertNode") && designator.Contains("DrawPreviewLine"),
            "Coordinate Designator must support insertion and cursor preview.");
        Require(editor.Contains("SplitRouteAt") && editor.Contains("SetNodeDwell") &&
            editor.Contains("SetRoutePriority"),
            "Route editor must expose split, per-node dwell and priority controls.");
        Require(mapComponent.Contains("for (int priority = 4; priority >= 0; priority--)"),
            "Route selection must evaluate high-priority tiers first.");
        Require(mapComponent.Contains("RouteNodesEdited") &&
            mapComponent.Contains("originalNodesByRoute") &&
            mapComponent.Contains("PatrolRouteCursorPolicy.TryRemapLastVisited"),
            "Route edits and load cleanup must preserve or safely remap the current traversal cursor.");
        Require(Read(root, "Medieval-Stealth-Framework/Source/Core/PatrolRouteSelectionPolicy.cs")
            .Contains("internal static class PatrolRouteCursorPolicy"),
            "Pure patrol cursor remapping policy is missing.");

        Require(gizmos.Contains("StartDraftedPatrol") &&
            gizmos.Contains("StopDraftedPatrol"),
            "Drafted patrol must be exposed through the Pawn command UI.");
        Require(gizmos.Contains("SetSelectedSneak(pawn, true)") &&
            gizmos.Contains("SetSelectedSneak(pawn, false)") &&
            gizmos.IndexOf("if (MSFGameComponent.CanSetPlayerSneak(pawn))", StringComparison.Ordinal) <
            gizmos.IndexOf("if (!MedievalStealthMod.Config.WorkPatrolEnabled) yield break;", StringComparison.Ordinal),
            "Player sneak commands must be explicit and independent of patrol settings.");
        Require(settings.Contains("ExperimentalSneak = false") && settings.Contains("experimentalSneak"),
            "Sneak preview must default off and be persisted.");
        string sneakState = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFGameComponent.cs");
        Require(sneakState.Contains("pawn.Drafted") && sneakState.Contains("!pawn.InMentalState") &&
            sneakState.Contains("CanSetPlayerSneak(pawn)") && sneakState.Contains("?.Ready == true"),
            "Player sneak must be inactive outside drafted, eligible, in-scope Pawns.");
        string npcController = Read(root, "Medieval-Stealth-Framework/Source/Core/NpcSneakController.cs");
        string sightComponent = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFSightMapComponent.cs");
        Require(npcController.Contains("Scribe_Collections.Look(ref groupChoices") &&
            npcController.Contains("LordJob_AssaultColony") &&
            npcController.Contains("LordToil_AssaultColony") &&
            !npcController.Contains("StartJob(") && !npcController.Contains("StartPath(") &&
            sightComponent.Contains("npcSneak.UpdatePawn(pawn, config") &&
            sightComponent.Contains("observer.HostileTo(target) && IsContactConfirmed(observer, target)") &&
            sneakState.Contains("IsNpcSneaking(pawn)"),
            "NPC sneak must reuse sight budget, persist group choices, share effective state and use confirmed contacts.");
        string noiseController = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFNoiseController.cs");
        Require(noiseController.Contains("QueryBounded") && noiseController.Contains("NoiseHintBook") &&
            !noiseController.Contains("ForceConfirm") && !noiseController.Contains("StartJob(") &&
            sightComponent.Contains("noise.ApplyExposure(target") && sightComponent.Contains("noise.SamplePawn(pawn"),
            "Sound must remain local, bounded and separate from visual confirmation and jobs.");
        string environmentPatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_EnvironmentalNoise.cs");
        string attackNoisePatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_AttackNoise.cs");
        Require(environmentPatch.Contains("StartExplosion") && environmentPatch.Contains("DoorOpen") &&
            environmentPatch.Contains("__state && __instance.Open") &&
            environmentPatch.Contains("__result.totalDamageDealt <= 0f") &&
            environmentPatch.Contains("__instance != scope.Victim") &&
            attackNoisePatch.Contains("CurrentMelee = __state") &&
            sightComponent.Contains("MeleeContactExpiry") &&
            sightComponent.Contains("GenSight.LineOfSight(observer.Position, target.Position, map)"),
            "Environmental events and actual melee contacts must retain scoped and bounded behavior.");
        string searchPatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_LostContactSearch.cs");
        string searchDriver = Read(root, "Medieval-Stealth-Framework/Source/Work/JobDriver_LostContactSearch.cs");
        Require(searchPatch.Contains("__result != null") && searchPatch.Contains("JobGiver_AIFightEnemy") &&
            searchDriver.Contains("GotoCell") && searchDriver.Contains("IsLostContactSearchActive") &&
            !searchDriver.Contains("GotoThing") && sightComponent.Contains("state.Search.TryClaim") &&
            sightComponent.Contains("!config.ExperimentalCombatTargeting") &&
            sightComponent.Contains("i < 4 && !second.IsValid"),
            "Search must be a bounded cell-only fallback that does not replace successful vanilla jobs.");
        string raidPatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_DelayedRaidNotice.cs");
        string raidController = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFRaidNoticeController.cs");
        Require(raidPatch.Contains("__instance is IncidentWorker_RaidEnemy") &&
            raidPatch.Contains("__0.def != LetterDefOf.ThreatBig") &&
            raidPatch.Contains("return !component.TryQueueRaidNotice") &&
            raidController.Contains("Scribe_Collections.Look(ref pending") &&
            raidController.Contains("new TargetInfo(cell, map)") &&
            sightComponent.Contains("!sharedWitness || !IsContactConfirmed(observer, target)"),
            "Raid notices must be scoped, save-backed, confirmed by an authorized witness and use historical cell targets.");
        string sightRegistry = Read(root, "Medieval-Stealth-Framework/Source/Core/MapSightRegistry.cs");
        Require(sightRegistry.Contains("penetrateWalls ? hardOpaque : opaque") &&
            sightRegistry.Contains("SetHardOpaque") && sightComponent.Contains("roof.isThickRoof") &&
            sightComponent.Contains("isNaturalRock") && sightComponent.Contains("RegisterSensingFacility") &&
            sightComponent.Contains("DetectionRate(target, origin, config, now, state.Efficiency)") &&
            !sightComponent.Contains("1f - distance") && !sightComponent.Contains("forceCloseDetection") &&
            sightComponent.Contains("FacilitySees(facility, target)") &&
            sightComponent.Contains("Mathf.Clamp(config.FacilityCandidatesPerCheck, 1, 1024)"),
            "Facilities must use hard opacity, shared detection rates, bounded local candidates and live contact checks.");
        string lookout = Read(root, "Medieval-Stealth-Framework/Source/Facilities/CompLookout.cs");
        string lookoutJob = Read(root, "Medieval-Stealth-Framework/Source/Work/JobDriver_ManLookout.cs");
        Require(lookout.Contains("JobDefOf.Goto") && lookout.Contains("RegisterSensingFacility") &&
            lookout.Contains("WithdrawFacility") && lookout.Contains("Scribe_References.Look(ref guard") &&
            lookoutJob.Contains("pawn.Reserve(") && lookoutJob.Contains("Toils_Goto.GotoCell") &&
            !lookout.Contains("TryStartCastOn") && !lookout.Contains("TryCastShot") &&
            !lookout.Contains("GenSight.LineOfSight"),
            "Lookout staffing must use vanilla order, reservation and shared sight; no weapon LOS bypass.");
        string crow = Read(root, "Medieval-Stealth-Framework/Source/Facilities/CompWatchcrow.cs");
        string crowWork = Read(root, "Medieval-Stealth-Framework/Source/Work/WorkGiver_RefillWatchcrow.cs");
        string crowJob = Read(root, "Medieval-Stealth-Framework/Source/Work/JobDriver_RefillWatchcrow.cs");
        Require(crow.Contains("GetStatValue(StatDefOf.Nutrition)") && crow.Contains("CrowNutritionPolicy.Consume") &&
            crow.Contains("RegisterSensingFacility") && crow.Contains("WithdrawFacility") &&
            crow.Contains("Scribe_Values.Look(ref stored") && !crow.Contains("PawnGenerator") &&
            crowWork.Contains("GenClosest.ClosestThingReachable") &&
            crowJob.Contains("pawn.Reserve(") && crowJob.Contains("Toils_Haul.StartCarryThing"),
            "Crow tower must consume actual nutrition, use shared sight and vanilla hauling, not generate animal pawns.");
        Require(crow.Contains("IStoreSettingsParent") && crow.Contains("StorageSettings") &&
            crow.Contains("Scribe_Deep.Look(ref settings") && crow.Contains("settings.AllowedToAccept(def)") &&
            crow.Contains("SetDisallowAll") && crow.Contains("ThingFilter") &&
            crow.Contains("PostPostMake") && crow.Contains("PostSpawnSetup") &&
            !crow.Contains("Dialog_MSFCrowFoodSettings") && !crow.Contains("CrowFoodPolicy") &&
            !File.Exists(Path.Combine(modRoot, "Source", "Work", "Dialog_MSFCrowFoodSettings.cs")) &&
            !File.Exists(Path.Combine(modRoot, "Source", "Core", "CrowFoodPolicy.cs")),
            "Watchcrow food selection must use vanilla IStoreSettingsParent/StorageSettings/ThingFilter with the vanilla Storage tab.");
        Require(sightComponent.Contains("confirmed && !wasConfirmed") &&
            sightComponent.Contains("FacilityAlarmPolicy.GroupKey(target.Faction.loadID, lord)") &&
            sightComponent.Contains("Scribe_Collections.Look(ref facilityAlarmGroups") &&
            lookout.Contains("PostDeSpawn(Map map") && crow.Contains("PostDeSpawn(Map map") &&
            lookout.Contains("MSFSightMapComponent.Get(map)?.WithdrawFacility(parent)") &&
            crow.Contains("MSFSightMapComponent.Get(map)?.WithdrawFacility(parent)"),
            "Facility alarms must use confirmed transitions, group deduplication, saved cooldowns and despawn cleanup.");
        string lookoutWork = Read(root, "Medieval-Stealth-Framework/Source/Work/WorkGiver_ManLookout.cs");
        Require(lookoutWork.Contains("CanAutoAssign(pawn)") && !lookoutWork.Contains("TryClaimWork") &&
            !lookoutWork.Contains("TryTakeOrderedJob") && lookoutJob.Contains("TryClaimWork(pawn, automatic)") &&
            lookoutJob.Contains("pawn.Reserve(") && lookout.Contains("Scribe_Values.Look(ref autoStaff") &&
            lookout.Contains("Scribe_Values.Look(ref restUntil") &&
            lookout.Contains("guard.CurJob.count == 1"),
            "Automatic watch must opt in, claim only in actual job after reservation, persist rest and preserve manual staffing.");
        var lookoutDef = XDocument.Load(Path.Combine(defsRoot, "ThingDefs_Buildings", "MFSF_Lookout.xml")).Root.Element("ThingDef");
        var crowDef = XDocument.Load(Path.Combine(defsRoot, "ThingDefs_Buildings", "MFSF_Watchcrow.xml")).Root.Element("ThingDef");
        Require((string)lookoutDef.Element("size") == "(3,3)" &&
            (string)lookoutDef.Element("graphicData").Element("drawSize") == "(3, 6)" &&
            (string)lookoutDef.Element("graphicData").Element("drawOffset") == "(0, 0, 1.5)" &&
            (string)lookoutDef.Element("graphicData").Element("drawRotated") == "false" &&
            (string)lookoutDef.Element("graphicData").Element("graphicClass") == "Graphic_Single" &&
            (string)lookoutDef.Element("altitudeLayer") == "BuildingOnTop" &&
            (string)lookoutDef.Element("rotatable") == "false" &&
            (string)lookoutDef.Element("defaultPlacingRot") == "South" &&
            (string)lookoutDef.Element("passability") == "Standable" &&
            (string)crowDef.Element("size") == "(1,1)" &&
            (string)crowDef.Element("graphicData").Element("drawSize") == "(1, 3)" &&
            (string)crowDef.Element("graphicData").Element("drawOffset") == "(0, 0, 1)" &&
            (string)crowDef.Element("graphicData").Element("drawRotated") == "false" &&
            crowDef.Element("inspectorTabs") != null &&
            crowDef.Element("inspectorTabs").Elements("li").Select(x => (string)x).SequenceEqual(new[] { "ITab_Storage" }) &&
            lookout.Contains("guard.Position == parent.Position") &&
            lookout.Contains("pawn.CanReach(parent.Position, PathEndMode.OnCell, Danger.Some)") &&
            lookoutWork.Contains("pawn.CanReach(t.Position, PathEndMode.OnCell, Danger.Some)"),
            "3x3 lookout must use the center cell, with unchanged 1x1 crow tower.");
        Require((string)lookoutDef.Element("costStuffCount") == "90" &&
            lookoutDef.Element("costList") == null &&
            lookoutDef.Element("stuffCategories").Elements("li").Select(x => (string)x).SequenceEqual(new[] { "Stony" }) &&
            (string)crowDef.Element("costList").Element("WoodLog") == "150" &&
            settings.Contains("public int LookoutMaterialCount = 90;") &&
            settings.Contains("public int WatchcrowMaterialCount = 150;") &&
            settings.Contains(@"Scribe_Values.Look(ref LookoutMaterialCount, ""lookoutMaterialCount"", 90);") &&
            settings.Contains(@"Scribe_Values.Look(ref WatchcrowMaterialCount, ""watchcrowMaterialCount"", 150);"),
            "Lookout is stone-only with Stuff cost 90; watchcrow fixed cost must match settings and deserialization defaults.");
        string lookoutTexturePath = (string)lookoutDef.Element("graphicData").Element("texPath");
        Require(lookoutTexturePath == "Things/Building/MFSF/LookoutPost" &&
            (string)lookoutDef.Element("uiIconPath") == "Things/Building/MFSF/LookoutPost" &&
            File.Exists(Path.Combine(modRoot, "1.7", "Textures", "Things", "Building", "MFSF", "LookoutPost.png")),
            "Lookout must draw its own static tower sprite and use it as the UI icon.");
        string crowTexturePath = (string)crowDef.Element("graphicData").Element("texPath");
        Require(crowTexturePath.StartsWith("Things/Building/MFSF/") &&
            File.Exists(Path.Combine(modRoot, "1.7", "Textures", crowTexturePath.Replace('/', Path.DirectorySeparatorChar) + ".png")),
            "Watchcrow must reference its own shipped PNG.");
        string lookoutRenderer = Read(root, "Medieval-Stealth-Framework/Source/Facilities/Building_MSFLookout.cs");
        string lookoutPawnPresentation = Read(root, "Medieval-Stealth-Framework/Source/Facilities/LookoutPawnPresentation.cs");
        Require(lookoutRenderer.Contains("class Building_MSFLookout : Building") &&
            !lookoutRenderer.Contains("Graphics.DrawMesh") &&
            !lookoutRenderer.Contains("TowerDrawing") &&
            lookoutPawnPresentation.Contains("Pawn.DynamicDrawPhaseAt") &&
            lookoutPawnPresentation.Contains("PawnProjection = 2.99f") &&
            lookoutPawnPresentation.Contains("PawnOffsetX = -0.05f") &&
            lookoutPawnPresentation.Contains("HasElevatedGuard") &&
            lookout.Contains("internal bool HasElevatedGuard(Pawn pawn)") &&
            lookoutRenderer.Contains("SpawnSetup") &&
            lookoutRenderer.Contains("Rotation.IsHorizontal") &&
            lookoutRenderer.Contains("Rotation = Rot4.South"),
            "Lookout must use the static stuff-tinted sprite and raise only the stationed Pawn's draw position onto the top platform.");
        var hediffDef = XDocument.Load(Path.Combine(defsRoot, "HediffDefs", "MFSF_Hediffs.xml")).Root.Element("HediffDef");
        string gameComponent = Read(root, "Medieval-Stealth-Framework/Source/Core/MSFGameComponent.cs");
        string draftPatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_Pawn_DraftController.cs");
        string hediffEnglish = Read(root, "Medieval-Stealth-Framework/1.7/Languages/English/DefInjected/HediffDef/MFSF_Hediffs.xml");
        string hediffChinese = Read(root, "Medieval-Stealth-Framework/1.7/Languages/ChineseSimplified/DefInjected/HediffDef/MFSF_Hediffs.xml");
        Require((string)hediffDef.Element("defName") == "MFSF_Sneaking" &&
            (string)hediffDef.Element("hediffClass") == "Hediff" &&
            (string)hediffDef.Element("isBad") == "false" &&
            (string)hediffDef.Element("makesAlert") == "false" &&
            (string)hediffDef.Element("everCurableByItem") == "false" &&
            (string)hediffDef.Element("tendable") == "false" &&
            (string)hediffDef.Element("priceImpact") == "false" &&
            (string)hediffDef.Element("initialSeverity") == "1" &&
            (string)hediffDef.Element("maxSeverity") == "1" &&
            hediffDef.Element("stages") == null && hediffDef.Element("comps") == null,
            "Sneak indicator must be a cosmetic, non-bad, non-tendable HediffDef without stages or comps.");
        Require(defOf.Contains("public static HediffDef MFSF_Sneaking;") &&
            gameComponent.Contains("SyncSneakHediff") &&
            gameComponent.Contains("MSFDefOf.MFSF_Sneaking") &&
            gameComponent.Contains("health.AddHediff(def)") &&
            gameComponent.Contains("health.RemoveHediff(hediff)") &&
            gameComponent.Contains("GetFirstHediffOfDef(def)") &&
            gameComponent.Contains("ReconcileSneakHediffs") &&
            gameComponent.Contains("SneakHediffReconcileInterval") &&
            gameComponent.Contains("SyncSneakHediff(pawn, false)") &&
            gameComponent.Contains("ClearForRemoval") &&
            draftPatch.Contains("SetSneaking(__instance.pawn, false)") &&
            hediffEnglish.Contains("<MFSF_Sneaking.label>sneaking</MFSF_Sneaking.label>") &&
            hediffChinese.Contains("<MFSF_Sneaking.label>潜行</MFSF_Sneaking.label>") &&
            hediffEnglish.Contains("<MFSF_Sneaking.description>") &&
            hediffChinese.Contains("<MFSF_Sneaking.description>"),
            "Player sneak must add/remove the MFSF_Sneaking health-tab hediff and clean it up on exit, invalidation and safe removal.");
        string settingsUi = Read(root, "Medieval-Stealth-Framework/Source/Mod/MedievalStealthMod.cs");
        string settingsView = Read(root, "Medieval-Stealth-Framework/Source/Mod/MSFSettingsView.cs");
        string facilityCosts = Read(root, "Medieval-Stealth-Framework/Source/Mod/FacilityConstructionSettings.cs");
        Require(settings.Contains("public void ResetDefaults()") &&
            settings.Contains("public void Normalize()") &&
            settings.Contains("SamePerceptionAs") && settingsView.Contains("settings.ResetDefaults()") &&
            settingsUi.Contains("override void WriteSettings()") &&
            settingsUi.Contains("LongEventHandler.ExecuteWhenFinished(() => FacilityConstructionSettings.ApplyAtStartup(Settings))") &&
            facilityCosts.Contains("GetNamedSilentFail") &&
            sightComponent.Contains("appliedPerceptionRevision != MedievalStealthMod.PerceptionRevision"),
            "Settings must reset and normalize, refresh perception only on commit and apply construction overrides at startup.");
        string scrollPane = Read(root, "Medieval-Stealth-Framework/Source/Mod/MSFScrollPane.cs");
        string routeEditor = Read(root, "Medieval-Stealth-Framework/Source/Work/Dialog_MSFPatrolRouteEditor.cs");
        Require(settingsUi.Contains("settingsView.Draw(this, inRect)") &&
            !settingsUi.Contains("Listing_Standard") && !settingsUi.Contains("BeginScrollView") &&
            !settingsView.Contains("Listing_Standard") && !settingsView.Contains("BeginScrollView") &&
            !settingsView.Contains("BeginGroup") &&
            settingsView.Contains("scrollPane.HandleInput(viewport)") &&
            settingsView.Contains("scrollPane.DrawScrollbar(viewport)") &&
            settingsView.Contains("Widgets.CheckboxLabeled") &&
            settingsView.Contains("Widgets.HorizontalSlider") &&
            settingsView.Contains("Widgets.TextField") &&
            settingsView.Contains("s.ExperimentalFogOverlay") &&
            settingsView.Contains("s.ExperimentalPawnConcealment") &&
            settingsView.Contains("s.ExperimentalLookout") &&
            settingsView.Contains("s.ExperimentalWatchcrow") &&
            settingsView.Contains("s.ExperimentalCombatTargeting") &&
            settingsView.Contains("s.ExperimentalDelayedRaidNotice") &&
            settingsView.Contains("s.WorkPatrolEnabled") &&
            settingsView.Contains("s.PerformanceDiagnosticsEnabled") &&
            settingsView.Contains("MSFRuntimeAudit.WriteReport()") &&
            settingsView.Contains("MSFSafeRemoval.Open()") &&
            settingsView.Contains("ScrollPage(-1)") && settingsView.Contains("ScrollPage(1)") &&
            routeEditor.Contains("scrollPane.SetContent(contentHeight, outRect.height)") &&
            routeEditor.Contains("scrollPane.HandleInput(outRect)") &&
            routeEditor.Contains("scrollPane.DrawScrollbar(outRect)") &&
            !routeEditor.Contains("BeginScrollView") &&
            scrollPane.Contains("EventType.ScrollWheel") &&
            scrollPane.Contains("EventType.MouseDown") &&
            scrollPane.Contains("EventType.MouseDrag") &&
            scrollPane.Contains("Widgets.DrawBoxSolid") &&
            !scrollPane.Contains("Widgets.BeginScrollView") &&
            !scrollPane.Contains("Widgets.EndScrollView") &&
            !scrollPane.Contains("Widgets.BeginGroup"),
            "Settings and route lists must draw only visible rows at absolute rects with MSFScrollPane input/scrollbar; the 1.7 engine scroll view draws no scrollbar and nested GUI groups blank the panel.");
        string removal = Read(root, "Medieval-Stealth-Framework/Source/Mod/MSFSafeRemoval.cs");
        Require(removal.Contains("CreateConfirmation") && removal.Contains("if (plan.Blockers.Count != 0)") &&
            removal.Contains("Config.Enabled = false") && removal.Contains("if (OwnedJob(pawn.CurJob))") &&
            removal.Contains("DestroyMode.Cancel : DestroyMode.Deconstruct") &&
            removal.Contains("var after = Scan()") && !removal.Contains("ClearQueuedJobs") &&
            !removal.Contains("GenSpawn.Spawn") && !removal.Contains("SaveGame"),
            "Removal must preflight and confirm, disable new work, use exact owned defs and vanilla refunds, rescan and never overwrite saves.");
        string damageText = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_HiddenDamageText.cs");
        Require(settings.Contains("ExperimentalHiddenDamageText = false") &&
            damageText.Contains("current = default;") &&
            damageText.Contains("PawnPresentationPolicy.Allows(pawn)") &&
            damageText.Contains("DamageTextScope.Restore(__state)") &&
            damageText.Contains("method.ReturnType != typeof(void)") &&
            damageText.Contains("method.Name != \"ThrowText\"") &&
            damageText.Contains("private static void Prefix(Thing __instance") &&
            damageText.Contains("return __exception;") &&
            !damageText.Contains("ref DamageInfo") && !damageText.Contains("ref DamageWorker.DamageResult"),
            "Hidden damage text must be opt-in, nested and exception-safe, preserving damage calculation.");
        Require(sightComponent.Contains("new WitnessHintCache(2048)") &&
            sightComponent.Contains("sharingFactions[f] != hintFaction") &&
            sightComponent.Contains("indexed.Contains(hintId)") &&
            sightComponent.Contains("LiveWitnessConfirms(hintFaction, hintId, target, now, age)") &&
            sightComponent.Contains("foreach (int id in witnesses)") &&
            sightComponent.Contains("LiveWitnessConfirms(sourceFactionId, id, target, now, age)") &&
            sightComponent.Contains("witnessHints.Clear()") &&
            sightComponent.Contains("FacilitySees(facility, target)") &&
            sightComponent.Contains("IsContactConfirmed(observer, target)"),
            "Witness hints must revalidate current sharing/index/live geometry and retain exhaustive fallback.");
        Require(sightRegistry.Contains("ordinaryInvalidation") && sightRegistry.Contains("hardInvalidation") &&
            sightRegistry.Contains("IndexBounds(sourceId, old, false)") &&
            sightRegistry.Contains("IndexBounds(sourceId, old, true)") &&
            sightRegistry.Contains("IndexBounds(sourceId, source, false)") &&
            sightRegistry.Contains("foreach (int id in candidates)") &&
            sightRegistry.Contains("Math.Abs(dx) <= source.Radius") &&
            !sightRegistry.Contains("foreach (var pair in sources)"),
            "Opacity invalidation must query local class-specific bounds and preserve exact square membership.");
        Require(sightComponent.Contains("dirtyMaskWork.Reset(maskLimit)") &&
            sightComponent.Contains("pawnMaskWork.Reset(maskLimit)") &&
            sightComponent.Contains("facilityMaskWork.Reset(maskLimit)") &&
            sightComponent.Contains("pawnCursor--;") && sightComponent.Contains("facilityCursor--;") &&
            sightComponent.Contains("registry.HasCurrentMask") &&
            sightComponent.Contains("registry.TryUpsert") &&
            !sightComponent.Contains("registry.Upsert(") &&
            !sightComponent.Contains("return UpsertFacility(source, radius, penetrateWalls);") &&
            sightRegistry.Contains("else if (!TryUpsert") && sightRegistry.Contains("budget.TrySpend(cost)"),
            "All runtime mask builds must use independent bounded lanes and preserve deferred cursors.");
        Require(sightComponent.Contains("PendingOpacity.Enqueue(index)") &&
            sightComponent.Contains("pendingCells?.Clear()") &&
            sightComponent.Contains("HasPendingOpacity(observer.Position, radius)") &&
            sightComponent.Contains("HasPendingOpacity(source.Position, state.Radius)") &&
            sightComponent.Contains("!HasPendingOpacity(origin, state.Radius)") &&
            sightComponent.Contains("!HasPendingOpacity(origin, maskRadius)") &&
            !sightComponent.Contains("pendingCells.Count == 0") &&
            !sightComponent.Contains("queuedCells"),
            "Pending opacity must be coalesced, local and defer samples without turning uncertain geometry into contact loss.");
        Require(sightComponent.Contains("fogRenderer.Update(playerTerrain") &&
            sightComponent.Contains("playerTerrain.ImportVisible(") &&
            sightComponent.Contains("playerTerrain.SetAllies(alliedTerrainGrids)") &&
            sightComponent.Contains("MaskBuilt = RememberAlliedMask") &&
            sightComponent.Contains("receiver.RelationKindWith(source) == FactionRelationKind.Ally") &&
            sightComponent.Contains("!CanShareFrom(faction, hintFaction, config)") &&
            sightComponent.Contains("!CanShareFrom(faction, sourceFactionId, config)") &&
            sightComponent.Contains("playerTerrain = null;") &&
            sightRegistry.Contains("MaskBuilt?.Invoke(factionId, grid, scratch)"),
            "Allied terrain must use a live-revalidated union and preserve owner exploration without duplicating coverage.");
        string localIndex = Read(root, "Medieval-Stealth-Framework/Source/Core/LocalPawnIndex.cs");
        Require(localIndex.Contains("QueryRotating") && localIndex.Contains("examined < maxExamined") &&
            localIndex.Contains("visitedBuckets < limit") && localIndex.Contains("output.Count < maxResults") &&
            sightComponent.Contains("ref state.CandidateCursor, nearby") &&
            sightComponent.Contains("ref state.CandidateCursor, facilityNearby") &&
            sightComponent.Contains("Mathf.Clamp(config.PawnCandidatesPerCheck, 1, 1024)") &&
            !sightComponent.Contains("pawnIndex.Query(origin.x, origin.z, radius, nearby)") &&
            !sightComponent.Contains("state.NextCandidate"),
            "Persistent contact samples must bound index traversal and resume without discarded candidates.");
        string markers = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_HiddenTargetMarkers.cs");
        Require(settings.Contains("ExperimentalHiddenTargetMarkers = false") &&
            markers.Contains("pawn.Map != Find.CurrentMap") &&
            markers.Contains("PawnPresentationPolicy.Allows(pawn)") &&
            markers.Contains("type.Assembly != typeof(Pawn).Assembly") &&
            markers.Contains("method.ReturnType != typeof(void)") &&
            markers.Contains("args[0].ParameterType != firstArgument") &&
            markers.Contains("Candidates(typeof(LocalTargetInfo))") &&
            markers.Contains("Candidates(typeof(GlobalTargetInfo))") &&
            markers.Contains("Candidates(typeof(Thing))") &&
            !markers.Contains("JumpTo") && !markers.Contains("ReceiveLetter") &&
            !markers.Contains("LookTargets") && !markers.Contains("ThingGrid"),
            "Marker filters must only bind explicit native presentation APIs, preserve navigation and avoid simulation changes.");
        string presentationQueries = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_PresentationQueries.cs");
        string presentationBoundary = Read(root, "Medieval-Stealth-Framework/Source/Core/PawnPresentationPolicy.cs");
        Require(presentationQueries.Contains("MouseoverReadoutOnGUI") &&
            presentationQueries.Contains("TargeterOnGUI") &&
            presentationQueries.Contains("PresentationQueryScope.Active") &&
            presentationQueries.Contains("PresentationQueryScope.Restore(__state)") &&
            presentationQueries.Contains("new List<Thing>(PresentationQueryScope.VisibleThings(__result))") &&
            !presentationQueries.Contains("ThingGrid") && !presentationQueries.Contains("WorkGiver") &&
            presentationBoundary.Contains("!component.InFogScope(MedievalStealthMod.Config)") &&
            presentationBoundary.Contains("PresentationBoundaryPolicy.Allows"),
            "GUI-only queries must be scoped and non-mutating; in-scope rebuilds cannot expose hidden Pawns.");
        Require(sightComponent.Contains("CheckExistingAttack(pawn, config, Find.TickManager.TicksGame)") &&
            sightComponent.Contains("!config.ExperimentalCombatTargeting || !config.ExperimentalExistingAttackGuard") &&
            sightComponent.Contains("CombatContactLease.IsAttackJob(job.def?.defName)") &&
            sightComponent.Contains("job.playerForced") && sightComponent.Contains("lease.ShouldCheck(targetId, now)") &&
            sightComponent.Contains("bool confirmed = IsFactionContactConfirmed(pawn.Faction, target)") &&
            sightComponent.Contains("if (pawn.CurJob == job)") &&
            sightComponent.Contains("pawn.jobs.EndCurrentJob(JobCondition.Incompletable)"),
            "Existing attack checks must be opt-in, use the existing pawn budget and shared confirmation, and end only the same supported NPC job.");
        string perf = Read(root, "Medieval-Stealth-Framework/Source/Core/PerformanceDiagnostics.cs");
        Require(settings.Contains("PerformanceDiagnosticsEnabled = false") &&
            perf.Contains("Enabled\n            ? new Scope(this, phase, Stopwatch.GetTimestamp()) : default") &&
            perf.Contains("long[] bins") && sightRegistry.Contains("Diagnostics?.Measure(PerfPhase.MaskBuild)") &&
            sightComponent.Contains("diagnostics.Measure(PerfPhase.MapTick)") &&
            sightComponent.Contains("diagnostics.Add(PerfCounter.AttackJobsEnded)") &&
            settingsView.Contains("MFSF_PerfReport") && !perf.Contains("List<double>"),
            "Performance capture must be optional, bounded, instrument actual rebuilds and report explicitly.");
        string movementPatch = Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_Pawn_TicksPerMove.cs");
        Require(movementPatch.Contains("typeof(bool)") && movementPatch.Contains("typeof(float)") &&
            movementPatch.Contains("SneakMovementPolicy.Apply") && !movementPatch.Contains("Prepare() => false"),
            "Movement patch must bind the float bool overload and apply the shared policy.");
        Require(Read(root, "Medieval-Stealth-Framework/Source/Patches/Patch_Pawn_DraftController.cs")
            .Contains("SetSneaking(__instance.pawn, false)"), "Undrafting must clear manual sneak intent.");
        Require(settings.Contains("ExperimentalCombatTargeting = false") &&
            settings.Contains("experimentalCombatTargeting"),
            "Combat targeting must remain opt-in and save-backed.");
        Require(targetPatch.Contains("validator = thing =>") &&
            targetPatch.Contains("previous(thing)") &&
            targetPatch.Contains("IsFactionContactConfirmed") &&
            !targetPatch.Contains("__result = null"),
            "Combat concealment must filter candidates before vanilla scoring and preserve other validators.");
        Require(manualTargetPatch.Contains("FloatMenuMakerMap.makingFor") &&
            manualTargetPatch.Contains("IsHostileAttackQuery") &&
            manualTargetPatch.Contains("ITargetingSource targetingSource") &&
            manualTargetPatch.Contains("targetingSource.Caster") &&
            manualTargetPatch.Contains("!IsHostileAttackQuery(__instance)") &&
            !manualTargetPatch.Contains("FieldRefAccess<Targeter, Verb>") &&
            manualTargetPatch.Contains("IsFactionContactConfirmed"),
            "Manual drafted attack target queries must be filtered without changing rescue/arrest targeting.");

        string[] forbidden = {
            "MFSF_PatrolMarker",
            "ThingRequest.ForDef",
            "PotentialWorkThingsGlobal",
            "GotoThing"
        };
        foreach (string file in Directory.GetFiles(Path.Combine(modRoot, "Source"), "*.cs", SearchOption.AllDirectories))
        {
            string source = File.ReadAllText(file);
            foreach (string token in forbidden)
            {
                // Patrol-only implementation restrictions must not prohibit
                // real facility reservations, hauling and building listers.
                string name = Path.GetFileName(file);
                if (token != "MFSF_PatrolMarker" &&
                    (name == "WorkGiver_RefillWatchcrow.cs" || name == "JobDriver_RefillWatchcrow.cs" ||
                    name == "WorkGiver_ManLookout.cs")) continue;
                Require(!source.Contains(token), "Legacy patrol token '" + token + "' remains in " + file);
            }
        }
        foreach (string file in Directory.GetFiles(defsRoot, "*.xml", SearchOption.AllDirectories))
        {
            string xml = File.ReadAllText(file);
            foreach (string token in forbidden)
                Require(!xml.Contains(token), "Legacy patrol token '" + token + "' remains in " + file);
            XDocument.Load(file);
        }
        foreach (string file in Directory.GetFiles(languagesRoot, "*.xml", SearchOption.AllDirectories))
            XDocument.Load(file);

        string workGiverXml = Read(root, "Medieval-Stealth-Framework/1.7/Defs/WorkGivers/MFSF_WorkGivers.xml");
        string jobXml = Read(root, "Medieval-Stealth-Framework/1.7/Defs/Jobs/MFSF_Jobs.xml");
        string workTypeXml = Read(root, "Medieval-Stealth-Framework/1.7/Defs/WorkTypes/MFSF_WorkTypes.xml");
        Require(workGiverXml.Contains("MedievalStealth.WorkGiver_Patrol") &&
            workGiverXml.Contains("MFSF_PatrolWorkType"), "WorkGiverDef wiring is incomplete.");
        Require(workGiverXml.Contains("<verb>patrol</verb>") &&
            workGiverXml.Contains("<gerund>patrolling</gerund>"),
            "WorkGiver_MFSFPatrol must declare verb and gerund for RimWorld DefDatabase config checks.");
        Require(sightLifecyclePatch.Contains("CheckClearReachabilityCacheBecauseOpenedOrClosed") &&
            !sightLifecyclePatch.Contains("\"ClearReachabilityCache\""),
            "Door sight hook must bind Building_Door.CheckClearReachabilityCacheBecauseOpenedOrClosed (1.7.5028 state-change hook).");
        Require(jobXml.Contains("MFSF_Patrol") &&
            jobXml.Contains("MedievalStealth.JobDriver_Patrol"), "JobDef wiring is incomplete.");
        Require(workTypeXml.Contains("MFSF_PatrolWorkType") &&
            workTypeXml.Contains("MFSF_LookoutWorkType") &&
            workTypeXml.Contains("WorkGiver_MFSFPatrol") &&
            workTypeXml.Contains("<labelShort>Patrol</labelShort>") &&
            workTypeXml.Contains("<labelShort>Watch</labelShort>") &&
            workTypeXml.Contains("<pawnLabel>Patroller</pawnLabel>") &&
            workTypeXml.Contains("<pawnLabel>Watchman</pawnLabel>") &&
            workTypeXml.Contains("<verb>Patrol</verb>") &&
            workTypeXml.Contains("<verb>Watch</verb>"),
            "WorkTypeDef wiring is incomplete; the 1.7 work tab header reads labelShort, so every work type needs labelShort, pawnLabel and verb.");
        string sightDirection = Read(root, "Medieval-Stealth-Framework/Source/Core/SightDirectionPolicy.cs");
        Require(sightComponent.Contains("SightDirectionPolicy.SectorFromOffset") &&
            sightComponent.Contains("SightDirectionPolicy.SectorFromAngle") &&
            sightComponent.Contains("pawn.pather.MovingNow") &&
            sightComponent.Contains("Stance_Busy") &&
            sightDirection.Contains("Directions = 8") &&
            sightDirection.Contains("DegreesPerDirection = 360f / Directions") &&
            !sightComponent.Contains("pawn.Rotation.AsAngle / 22.5f"),
            "Pawn view direction must use eight 45-degree directions from actual aim/movement instead of four vanilla body rotations.");

        string english = Read(root, "Medieval-Stealth-Framework/1.7/Languages/English/Keyed/MSF.xml");
        string chinese = Read(root, "Medieval-Stealth-Framework/1.7/Languages/ChineseSimplified/Keyed/MSF.xml");
        string[] requiredKeys = {
            "MFSF_RouteDefaultName", "MFSF_PatrolManage", "MFSF_PatrolRouteAddNode",
            "MFSF_PatrolSplitAfter", "MFSF_DraftedPatrol", "MFSF_PatrolRouteNeedTwoNodes", "MFSF_PatrolNeedSecondNode", "MFSF_CombatTargeting", "MFSF_CombatTargetingDesc"
        };
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_SneakEnter", "MFSF_SneakExit", "MFSF_SneakEnterDesc", "MFSF_SneakExitDesc", "MFSF_SneakEnabled", "MFSF_SneakEnabledDesc", "MFSF_MaxDetectionSeconds", "MFSF_VisibilityNormalMoving", "MFSF_VisibilityNormalStationary", "MFSF_VisibilitySneakMoving", "MFSF_VisibilitySneakStationary", "MFSF_VisibilityDarkness", "MFSF_VisibilityPlants", "MFSF_VisibilityCover", "MFSF_VisibilityMinimum", "MFSF_VisibilityBodyMin", "MFSF_VisibilityBodyMax" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_NpcSneakEnabled", "MFSF_NpcSneakEnabledDesc", "MFSF_NpcSneakRaidProbability", "MFSF_NpcSneakDecisionTicks" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ExperimentalAttackExposure", "MFSF_ExperimentalHearing", "MFSF_ExperimentalHearingDesc", "MFSF_AttackExposureMultiplier", "MFSF_AttackExposureTicks", "MFSF_NoiseMeleeRadius", "MFSF_NoiseBowRadius", "MFSF_NoiseCrossbowRadius", "MFSF_NoiseFirearmRadius", "MFSF_NoiseUnknownRangedRadius", "MFSF_NoiseFootstepRadius", "MFSF_NoiseSneakFootstepRadius", "MFSF_NoiseFootstepInterval", "MFSF_NoiseMemoryTicks", "MFSF_NoiseUncertaintyCells", "MFSF_NoiseQueueCapacity", "MFSF_NoiseEventsPerTick", "MFSF_NoiseListenersPerEvent", "MFSF_NoiseBowOverrides", "MFSF_NoiseCrossbowOverrides", "MFSF_NoiseFirearmOverrides" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ExperimentalMeleeContact", "MFSF_ExperimentalMeleeContactDesc", "MFSF_MeleeContactRadius", "MFSF_MeleeContactTicks", "MFSF_NoiseExplosionRadius", "MFSF_NoiseDoorRadius" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ExperimentalLostContactSearch", "MFSF_ExperimentalLostContactSearchDesc", "MFSF_LostContactSearchTicks", "MFSF_LostContactCooldownTicks", "MFSF_LostContactSearchRadius", "MFSF_LostContactDwellTicks", "MFSF_LostContactSearchReport" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ExperimentalDelayedRaidNotice", "MFSF_ExperimentalDelayedRaidNoticeDesc", "MFSF_RaidNoticePause", "MFSF_RaidNoticeShowFaction", "MFSF_RaidNoticeOriginalText", "MFSF_RaidNoticeOriginalTextDesc", "MFSF_RaidNoticeIntervalTicks", "MFSF_RaidNoticeRetentionTicks", "MFSF_RaidDiscoveredLabel", "MFSF_RaidDiscoveredText", "MFSF_RaidDiscoveredFaction" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ExperimentalLookout", "MFSF_ExperimentalLookoutDesc", "MFSF_LookoutRadius", "MFSF_LookoutEfficiency", "MFSF_LookoutPenetrateWalls", "MFSF_LookoutShiftTicks", "MFSF_ManLookout", "MFSF_ManLookoutDesc", "MFSF_LookoutAssignFailed", "MFSF_ReleaseLookout", "MFSF_ReleaseLookoutDesc", "MFSF_LookoutNoGuard", "MFSF_LookoutDisabled", "MFSF_LookoutActive", "MFSF_LookoutPending" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ExperimentalWatchcrow", "MFSF_ExperimentalWatchcrowDesc", "MFSF_WatchcrowRadius", "MFSF_WatchcrowEfficiency", "MFSF_WatchcrowPenetrateWalls", "MFSF_WatchcrowCapacity", "MFSF_WatchcrowDailyNutrition", "MFSF_WatchcrowRefillThreshold", "MFSF_WatchcrowAllowPlants", "MFSF_WatchcrowAllowMeat", "MFSF_WatchcrowAllowMeals", "MFSF_CrowDisabled", "MFSF_CrowActive", "MFSF_CrowEmpty", "MFSF_CrowNutritionStatus" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_LookoutAlarmEnabled", "MFSF_LookoutAlarmCooldownTicks", "MFSF_WatchcrowAlarmEnabled", "MFSF_WatchcrowAlarmCooldownTicks", "MFSF_FacilityAlarmIntervalTicks", "MFSF_FacilityHostileAlarm" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_LookoutAutoStaffing", "MFSF_LookoutAutoStaffingDesc", "MFSF_LookoutRestTicks", "MFSF_LookoutAutoStaff", "MFSF_LookoutAutoStaffDesc", "MFSF_LookoutAwaitingShift" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ScrollUp", "MFSF_ScrollDown", "MFSF_ScrollTop", "MFSF_ScrollPosition" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ResetDefaults", "MFSF_SettingsRestartHint", "MFSF_GroupGeneral", "MFSF_GroupStealth", "MFSF_GroupNoise", "MFSF_GroupPerception", "MFSF_GroupFog", "MFSF_GroupAI", "MFSF_GroupRaid", "MFSF_GroupLookout", "MFSF_GroupWatchcrow", "MFSF_GroupConstruction", "MFSF_GroupScope", "MFSF_GroupPatrol", "MFSF_GroupPerformance", "MFSF_BaseDetectionRate", "MFSF_DetectionDecay", "MFSF_ViewHalfAngle", "MFSF_UpdateInterval", "MFSF_KnowledgeMemory", "MFSF_ContactMaxGap", "MFSF_PreserveVanillaExploration", "MFSF_OverrideFacilityCosts", "MFSF_CostRestart", "MFSF_LookoutMaterial", "MFSF_LookoutMaterialCount", "MFSF_WatchcrowMaterial", "MFSF_WatchcrowMaterialCount", "MFSF_OpacityInitBudget", "MFSF_OpacityChangeBudget", "MFSF_OpacityAuditBudget", "MFSF_OpacityRefreshBudget", "MFSF_SightPawnBudget", "MFSF_SightCleanupBudget", "MFSF_ContactCandidates", "MFSF_MaxContacts", "MFSF_FogDirtyBudget", "MFSF_FogChunkBudget", "MFSF_FacilityChecks", "MFSF_FacilityCandidates" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_SafeRemoval", "MFSF_RemovalHint", "MFSF_RemovalConfirm", "MFSF_RemovalQueuedJob", "MFSF_RemovalUnknownQueue", "MFSF_RemovalPackedFacility", "MFSF_RemovalBlocked", "MFSF_RemovalScanFailed", "MFSF_RemovalRestoredRaid", "MFSF_RemovalIncomplete", "MFSF_RemovalFailed", "MFSF_RemovalReady" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_ExistingAttackGuard", "MFSF_ExistingAttackGuardDesc", "MFSF_ExistingAttackGrace", "MFSF_ExistingAttackCheck" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_PerfEnabled", "MFSF_PerfEnabledDesc", "MFSF_PerfReset", "MFSF_PerfReport" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_RuntimeAudit", "MFSF_RuntimeAuditDesc" }).ToArray();
        foreach (string lang in new[] { "English", "ChineseSimplified" })
        {
            string prefix = "Medieval-Stealth-Framework/1.7/Languages/" + lang + "/DefInjected/";
            Require(Read(root, prefix + "JobDef/MFSF_PatrolAndSearch.xml").Contains("<MFSF_Patrol.reportString>") &&
                Read(root, prefix + "JobDef/MFSF_PatrolAndSearch.xml").Contains("<MFSF_LostContactSearch.reportString>") &&
                Read(root, prefix + "WorkTypeDef/MFSF_Patrol.xml").Contains("<MFSF_PatrolWorkType.label>") &&
                Read(root, prefix + "WorkTypeDef/MFSF_Patrol.xml").Contains("<MFSF_PatrolWorkType.labelShort>") &&
                Read(root, prefix + "WorkTypeDef/MFSF_Patrol.xml").Contains("<MFSF_PatrolWorkType.pawnLabel>") &&
                Read(root, prefix + "WorkTypeDef/MFSF_Patrol.xml").Contains("<MFSF_PatrolWorkType.verb>") &&
                Read(root, prefix + "WorkTypeDef/MFSF_Lookout.xml").Contains("<MFSF_LookoutWorkType.labelShort>") &&
                Read(root, prefix + "WorkTypeDef/MFSF_Lookout.xml").Contains("<MFSF_LookoutWorkType.pawnLabel>") &&
                Read(root, prefix + "WorkTypeDef/MFSF_Lookout.xml").Contains("<MFSF_LookoutWorkType.verb>") &&
                Read(root, prefix + "WorkGiverDef/MFSF_Patrol.xml").Contains("<WorkGiver_MFSFPatrol.label>") &&
                Read(root, prefix + "WorkGiverDef/MFSF_Patrol.xml").Contains("<WorkGiver_MFSFPatrol.verb>") &&
                Read(root, prefix + "WorkGiverDef/MFSF_Patrol.xml").Contains("<WorkGiver_MFSFPatrol.gerund>"),
                "Patrol/search DefInjected translations must exist in both languages.");
        }
        Require(!workTypeXml.Contains("<label>MFSF_WorkPatrol</label>") &&
            !jobXml.Contains("<reportString>MFSF_PatrolReport</reportString>") &&
            !jobXml.Contains("<reportString>MFSF_LostContactSearchReport</reportString>"),
            "Def labels and reports must not expose raw Keyed translation names.");
        string runtimeAudit = Read(root, "Medieval-Stealth-Framework/Source/Mod/MSFRuntimeAudit.cs");
        Require(runtimeAudit.Contains("Harmony.GetAllPatchedMethods()") &&
            runtimeAudit.Contains("patch.owner != MedievalStealthMod.HarmonyId") &&
            runtimeAudit.Contains("GetNamedSilentFail") &&
            !runtimeAudit.Contains("Unpatch") && !runtimeAudit.Contains("PatchAll()") &&
            settingsView.Contains("MSFRuntimeAudit.WriteReport()"),
            "Manual runtime diagnostics must observe owned bindings/Defs without modifying patches.");
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_HiddenDamageText", "MFSF_HiddenDamageTextDesc" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_HiddenTargetMarkers", "MFSF_HiddenTargetMarkersDesc" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_PawnIndexCandidates" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_MaskWorkBudget", "MFSF_MaskWorkBudgetDesc" }).ToArray();
        requiredKeys = requiredKeys.Concat(new[] { "MFSF_SettingsWarnings", "MFSF_SettingsWarningsDesc", "MFSF_SettingsWarningsNone", "MFSF_WarnFogRequired", "MFSF_WarnConcealmentRequired", "MFSF_WarnSneakRequired", "MFSF_WarnCombatRequired", "MFSF_WarnNoMapScope", "MFSF_WarnSampleGap", "MFSF_WarnZeroDetection", "MFSF_WarnCrowFood", "MFSF_WarnCrowConsumption" }).ToArray();
        foreach (string key in requiredKeys)
        {
            Require(english.Contains("<" + key + ">"), "Missing English localization: " + key);
            Require(chinese.Contains("<" + key + ">"), "Missing Simplified Chinese localization: " + key);
        }
        Require(english.Contains("vanilla drafted right-click attack menu") &&
            chinese.Contains("原版征召右键攻击菜单"),
            "Combat targeting description must accurately list the opt-in manual targeting coverage.");
        string contactBook = Read(root, "Medieval-Stealth-Framework/Source/Core/ContactBook.cs");
        Require(settings.Contains("public float MaxDetectionSeconds = 3f;") &&
            settings.Contains(@"Scribe_Values.Look(ref MaxDetectionSeconds, ""maxDetectionSeconds"", 3f);") &&
            settingsView.Contains("MFSF_MaxDetectionSeconds") &&
            sightComponent.Contains("MaxDetectionExposureTicks(config, target.Position)") &&
            sightComponent.Contains("DetectionLatencyPolicy.LightFactor") &&
            sightComponent.Contains("DetectionLatencyPolicy.MaxExposureTicks") &&
            sightComponent.Contains("maxExposureTicks") &&
            contactBook.Contains("int maxExposureTicks = 0") &&
            contactBook.Contains("PositiveTicks") &&
            contactBook.Contains("c.PositiveTicks >= maxExposureTicks") &&
            english.Contains("<MFSF_MaxDetectionSeconds>") &&
            chinese.Contains("<MFSF_MaxDetectionSeconds>"),
            "Continuously visible targets must be confirmed within the configurable maximum detection time (default 3 s).");

        Console.WriteLine("MFSF patrol source integrity: coordinate-only nodes, non-scan WorkGiver, cell-target JobDriver, no legacy marker references, Def wiring and bilingual XML passed.");
    }
}
