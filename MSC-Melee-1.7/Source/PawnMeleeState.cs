using Verse;

namespace MSC.Melee
{
    public sealed class PawnMeleeState : IExposable
    {
        public Pawn pawn;
        public MeleeStance stance;
        public float fatigue;
        public int permanentUnlockMask;

        public bool HasPersistentData =>
            stance != MeleeStance.None ||
            fatigue > 0.0001f ||
            permanentUnlockMask != 0;

        public PawnMeleeState()
        {
        }

        public PawnMeleeState(Pawn owner)
        {
            pawn = owner;
            stance = MeleeStance.None;
            fatigue = 0f;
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

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref stance, "stance", MeleeStance.None);
            Scribe_Values.Look(ref fatigue, "fatigue", 0f);
            Scribe_Values.Look(ref permanentUnlockMask, "permanentUnlockMask", 0);
        }
    }
}
