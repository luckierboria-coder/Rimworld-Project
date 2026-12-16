using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MSC.Melee
{
    public sealed class PawnMeleeState : IExposable
    {
        public Pawn pawn;
        public MeleeStance stance;
        public int permanentUnlockMask;
        public int permanentRangeUnlockMask;
        private List<MeleeWeaponMasteryRecord> masteryRecords;
        internal int armorMassTick = -1;
        internal float armorMassCached;
        internal int armorProtectionTick = -1;
        internal float armorProtectionCached;
        internal bool aiHasSnapshot;
        internal int aiSnapshot;

        public bool HasMasteryData => masteryRecords != null && masteryRecords.Count > 0;

        public bool HasPersistentData =>
            stance != MeleeStance.None ||
            permanentUnlockMask != 0 || permanentRangeUnlockMask != 0 ||
            HasMasteryData;

        public PawnMeleeState()
        {
        }

        public PawnMeleeState(Pawn owner)
        {
            pawn = owner;
            stance = MeleeStance.None;
            permanentUnlockMask = 0;
        }

        public bool IsPermanentlyUnlocked(MeleeStance value)
        {
            if (value == MeleeStance.None)
                return false;

            return (permanentUnlockMask & (1 << (int)value)) != 0;
        }

        public void GrantPermanentUnlock(MeleeStance value)
        {
            if (value != MeleeStance.None)
                permanentUnlockMask |= 1 << (int)value;
        }

        public int GetMasteryLevel(MeleeWeaponCategory category)
        {
            MeleeWeaponMasteryRecord record = GetMasteryRecord(category, false);
            return record == null ? 1 : Mathf.Clamp(record.level, 1, 10);
        }

        public float GetMasteryExperience(MeleeWeaponCategory category)
        {
            MeleeWeaponMasteryRecord record = GetMasteryRecord(category, false);
            return record == null ? 0f : Mathf.Max(0f, record.experience);
        }

        public void SetMasteryLevel(MeleeWeaponCategory category, int level)
        {
            MeleeWeaponMasteryRecord record = GetMasteryRecord(category, true);
            int maximum = Mathf.Clamp(Mathf.RoundToInt(Setting("Mastery.MaximumLevel", 10f)), 1, 10);
            record.level = Mathf.Clamp(level, 1, maximum);
            record.experience = 0f;
        }

        public void AddMasteryExperience(MeleeWeaponCategory category, float amount)
        {
            if (amount <= 0f)
                return;

            MeleeWeaponMasteryRecord record = GetMasteryRecord(category, true);
            int maximum = Mathf.Clamp(Mathf.RoundToInt(Setting("Mastery.MaximumLevel", 10f)), 1, 10);
            record.level = Mathf.Clamp(record.level, 1, maximum);

            if (record.level >= maximum)
            {
                record.experience = 0f;
                return;
            }

            record.experience += amount;
            while (record.level < maximum)
            {
                float baseXp = Mathf.Max(1f, Setting("Mastery.XP.BaseNextLevel", 100f));
                float growth = Mathf.Max(1f, Setting("Mastery.XP.GrowthFactor", 1.5f));
                float required = baseXp * Mathf.Pow(growth, record.level - 1);
                if (record.experience < required)
                    break;

                record.experience -= required;
                record.level++;
            }

            if (record.level >= maximum)
                record.experience = 0f;
        }

        private MeleeWeaponMasteryRecord GetMasteryRecord(MeleeWeaponCategory category, bool create)
        {
            if (masteryRecords == null)
                masteryRecords = new List<MeleeWeaponMasteryRecord>();

            for (int i = 0; i < masteryRecords.Count; i++)
            {
                if (masteryRecords[i] != null && masteryRecords[i].category == category)
                    return masteryRecords[i];
            }

            if (!create)
                return null;

            MeleeWeaponMasteryRecord record = new MeleeWeaponMasteryRecord(category);
            masteryRecords.Add(record);
            return record;
        }

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref stance, "stance", MeleeStance.None);
            Scribe_Values.Look(ref permanentUnlockMask, "permanentUnlockMask", 0);
            Scribe_Values.Look(ref permanentRangeUnlockMask, "permanentRangeUnlockMask", 0);
            Scribe_Collections.Look(ref masteryRecords, "weaponMasteryRecords", LookMode.Deep);

        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
