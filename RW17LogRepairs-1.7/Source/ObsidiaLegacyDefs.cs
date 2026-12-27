using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RW17LogRepairs;

/// <summary>
/// Obsidia Expansion - Liches Xenotype 1.7 renamed every 1.5 defName (OE_LichBody -> OE_Liches_Body,
/// OE_CursingSight -> OE_Liches_CursingSight, heads OE_*_LichHead_* -> OE_*_Lich_Head_*, ...).
/// Older saves still store the 1.5 names in genes, abilities, hediffs, furDef, headType, motes and effecters,
/// so loading them produced missing-reference errors, null genes, VEF Gene.ExposeData NREs and Ability_-1 duplicates.
/// XML ParentName aliases do not work for patched-in nodes here (RimWorld reports "Could not find parent node"
/// even though the 1.7 def exists in the document), so the aliases are cloned from the loaded 1.7 defs at startup.
/// </summary>
[StaticConstructorOnStartup]
public static class ObsidiaLegacyDefs
{
    private static readonly (string Legacy, string Modern)[] Genes =
    {
        ("OE_LichBody", "OE_Liches_Body"),
        ("OE_LichesHorns", "OE_Liches_Horns"),
        ("OE_CursingSight", "OE_Liches_CursingSight"),
        ("OE_MassCursingSight", "OE_Liches_MassCursingSight"),
        ("OE_SubmissiveTouch", "OE_Liches_SubmissiveTouch"),
        ("OE_VoiceLiches", "OE_Liches_Voice"),
    };

    private static readonly (string Legacy, string Modern)[] Abilities =
    {
        ("OE_CursingSight", "OE_Liches_CursingSight"),
        ("OE_MassCursingSight", "OE_Liches_MassCursingSight"),
        ("OE_SubmissiveTouch", "OE_Liches_SubmissiveTouch"),
    };

    private static readonly (string Legacy, string Modern)[] Hediffs =
    {
        ("OE_CursingSightEffect", "OE_Liches_CursingSightEffect"),
        ("OE_SubmissiveTouchEffect", "OE_Liches_SubmissiveTouchEffect"),
    };

    private static readonly (string Legacy, string Modern)[] Furs =
    {
        ("OE_LichBody", "OE_Liches_Body"),
    };

    private static readonly (string Legacy, string Modern)[] Things =
    {
        ("Mote_OE_CursingSight_Effect", "Mote_OE_Liches_CursingSight_Effect"),
    };

    private static readonly (string Legacy, string Modern)[] Effecters =
    {
        ("OE_CursingSight_Effect", "OE_Liches_CursingSight_Effect"),
    };

    private static readonly (string Legacy, string Modern)[] Heads =
    {
        ("OE_Female_LichHead_Average_A", "OE_Female_Lich_Head_Average_A"),
        ("OE_Female_LichHead_Average_B", "OE_Female_Lich_Head_Average_B"),
        ("OE_Female_LichHead_Narrow_A", "OE_Female_Lich_Head_Narrow_A"),
        ("OE_Female_LichHead_Narrow_B", "OE_Female_Lich_Head_Narrow_B"),
        ("OE_Male_LichHead_Average_A", "OE_Male_Lich_Head_Average_A"),
        ("OE_Male_LichHead_Average_B", "OE_Male_Lich_Head_Average_B"),
        ("OE_Male_LichHead_Narrow_A", "OE_Male_Lich_Head_Narrow_A"),
        ("OE_Male_LichHead_Narrow_B", "OE_Male_Lich_Head_Narrow_B"),
        ("OE_Male_LichHead_Ainz_A", "OE_Male_Lich_Head_Ainz_A"),
        ("OE_Male_LichHead_Ainz_B", "OE_Male_Lich_Head_Ainz_B"),
    };

    static ObsidiaLegacyDefs()
    {
        try
        {
            if (DefDatabase<GeneDef>.GetNamedSilentFail("OE_Liches_Body") == null)
            {
                Log.Warning("[RW17LogRepairs] Obsidia Liches 1.7 defs not loaded; legacy defName aliases skipped.");
                return;
            }

            var missing = new List<string>();
            int created = 0;
            created += CloneAll<GeneDef>(Genes, missing);
            created += CloneAll<AbilityDef>(Abilities, missing);
            created += CloneAll<HediffDef>(Hediffs, missing);
            created += CloneAll<FurDef>(Furs, missing);
            created += CloneAll<ThingDef>(Things, missing);
            created += CloneAll<EffecterDef>(Effecters, missing);
            created += CloneAll<HeadTypeDef>(Heads, missing);

            string message = "[RW17LogRepairs] Obsidia legacy defName aliases: " + created + " created";
            if (missing.Count > 0)
            {
                message += "; missing 1.7 parent defs: " + string.Join(", ", missing);
                Log.Warning(message);
            }
            else
            {
                Log.Message(message);
            }
        }
        catch (Exception ex)
        {
            Log.Error("[RW17LogRepairs] Obsidia legacy defName aliases failed: " + ex);
        }
    }

    private static int CloneAll<T>((string Legacy, string Modern)[] pairs, List<string> missing) where T : Def
    {
        int created = 0;
        foreach ((string legacy, string modern) in pairs)
        {
            if (DefDatabase<T>.GetNamedSilentFail(legacy) != null)
            {
                continue;
            }
            T source = DefDatabase<T>.GetNamedSilentFail(modern);
            if (source == null)
            {
                missing.Add(typeof(T).Name + ":" + modern);
                continue;
            }
            T clone = ShallowClone(source, legacy);
            AssignShortHash(clone, typeof(T));
            DefDatabase<T>.Add(clone);
            created++;
        }
        return created;
    }

    private static T ShallowClone<T>(T source, string newDefName) where T : Def
    {
        T clone = (T)Activator.CreateInstance(typeof(T));
        for (Type type = typeof(T); type != null && type != typeof(object); type = type.BaseType)
        {
            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            foreach (FieldInfo field in fields)
            {
                if (field.Name == "defName" || field.Name == "index" || field.Name == "shortHash")
                {
                    continue;
                }
                field.SetValue(clone, field.GetValue(source));
            }
        }
        clone.defName = newDefName;
        return clone;
    }

    private static readonly FieldInfo TakenHashesField = AccessTools.Field(typeof(ShortHashGiver), "takenHashesPerDeftype");
    private static readonly MethodInfo GiveShortHashMethod = AccessTools.Method(typeof(ShortHashGiver), "GiveShortHash");
    private static readonly FieldInfo ShortHashField = AccessTools.Field(typeof(Def), "shortHash");

    private static void AssignShortHash(Def def, Type defType)
    {
        try
        {
            if (TakenHashesField != null && GiveShortHashMethod != null)
            {
                if (TakenHashesField.GetValue(null) is Dictionary<Type, HashSet<ushort>> table)
                {
                    if (!table.TryGetValue(defType, out HashSet<ushort> taken))
                    {
                        taken = new HashSet<ushort>();
                        table[defType] = taken;
                    }
                    GiveShortHashMethod.Invoke(null, new object[] { def, defType, taken });
                    return;
                }
            }
            if (ShortHashField != null)
            {
                ShortHashField.SetValue(def, (ushort)(GenText.StableStringHash(def.defName) % 65535));
            }
        }
        catch (Exception ex)
        {
            Log.Warning("[RW17LogRepairs] shortHash for " + def.defName + " skipped: " + ex.Message);
        }
    }
}
