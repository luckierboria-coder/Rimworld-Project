using System.Collections.Generic;
using CombatExtended;
using RimWorld;
using Verse;

namespace Bioferrite4Pounder
{
    // Run after CE's startup conversion, and again after a save or new game loads.
    public sealed class ShellRegistration : GameComponent
    {
        public ShellRegistration(Game game) { }
        public override void FinalizeInit()
        {
            base.FinalizeInit();
            Restore();
        }

        internal static void Restore()
        {
            const string id = "Ammo_4lbsCannonBall_Bioferrite";
            var ammo = DefDatabase<ThingDef>.GetNamedSilentFail(id) as AmmoDef;
            var projectile = DefDatabase<ThingDef>.GetNamedSilentFail("Bullet_4lbsCannonBall_Bioferrite");
            var recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("Make" + id);
            var set = DefDatabase<AmmoSetDef>.GetNamedSilentFail("AmmoSet_4lbsCannon");
            if (ammo == null || projectile == null || recipe == null || set?.ammoTypes == null)
            {
                Log.Warning($"[BF4P] Missing definition: ammo={ammo}, projectile={projectile}, recipe={recipe}, set={set}");
                return;
            }
            if (!Controller.settings.EnableAmmoSystem) return;
            bool generic = Controller.settings.GenericAmmo;
            bool hidden = ammo.menuHidden || ammo.IsMenuHidden();
            int before = recipe.recipeUsers?.Count ?? 0;
            if (generic)
            {
                // Restore only our projectile link. Do not edit similarTo or other calibers.
                int index = set.ammoTypes.FindIndex(l => l.projectile == projectile || l.ammo == ammo);
                if (index < 0) set.ammoTypes.Add(new AmmoLink { ammo = ammo, projectile = projectile });
                else if (set.ammoTypes[index].ammo != ammo || set.ammoTypes[index].projectile != projectile)
                    set.ammoTypes[index] = new AmmoLink { ammo = ammo, projectile = projectile };
                ammo.menuHidden = false;
                ammo.SetMenuHidden(false);
                ammo.destroyOnDrop = false;
                projectile.label = ammo.label;
            }
            recipe.recipeUsers ??= new List<ThingDef>();
            var stations = new List<string>();
            foreach (string name in new[] { "FueledSmithy", "ElectricSmithy", "DankPyon_Anvil", "DankPyon_Workbench" })
            {
                var bench = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (bench == null) continue;
                if (!recipe.recipeUsers.Contains(bench)) recipe.recipeUsers.Add(bench);
                var recipes = bench.AllRecipes;
                if (!recipes.Contains(recipe)) recipes.Add(recipe);
                stations.Add(name);
            }
            string locked = "";
            if (recipe.researchPrerequisites != null)
                foreach (var research in recipe.researchPrerequisites)
                    if (research != null && Current.Game != null && !research.IsFinished) locked += research.defName + " ";
            Log.Message($"[BF4P] generic={generic} hiddenBefore={hidden} hiddenAfter={ammo.IsMenuHidden() || ammo.menuHidden} usersBefore={before} benches={string.Join(",", stations)} tech={ammo.techLevel} pending={locked}");
        }
    }
}
