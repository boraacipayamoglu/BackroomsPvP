namespace BackroomsPvP
{
    // The things to find on the new Floor 1 (decisions 099 and 137). A survivor carries one at the belt.
    public enum FindKind : byte { None, Drink, Bandage, Wedge, StunGun }

    // First numbers, all here. The numbers of a wedge in a gate are in GateRules.
    public static class FindRules
    {
        public const int MaxFinds = 12;                  // as many as the game's board of finds holds
        public const float DrinkSeconds = 1.5f;          // the hand brings the can to the mouth and tips it
        // When the can opens (1) and when one hears a gulp (2), from the press on; FindSound has the same numbers.
        public static readonly (float At, byte Sound)[] DrinkSounds = { (0.3f, 1), (0.75f, 2), (1.05f, 2), (1.35f, 2) };
        public const float QuietMetres = BodyRules.CrouchStepsHeard;    // who hears the can or the bandage: like a crouched step

        // A bandage around the own arm needs both a hand and the teeth; a friend's two hands are twice as fast.
        public const float BandageSeconds = 5, FriendBandageSeconds = 2.5f, WindSeconds = 0.625f;     // one turn of the roll
        public const float BandageMoveSpeed = 1.5f;      // the most a survivor walks who winds it around the own arm
        public const float FriendMetres = 2.5f, FriendView = 100, StepMetres = 0.3f;    // a friend in front of the hands; from here on a body has taken a step
        public static float WindFor(bool friend) => friend ? FriendBandageSeconds : BandageSeconds;
        // How many turns began between two moments: one hears each.
        public static int Turns(float seconds) => seconds < 0.1f ? 0 : (int)((seconds - 0.1f) / WindSeconds) + 1;

        // The stun gun: one shot. It reaches as far as this to the monster's body, and it forgives an aim that passes this far beside the
        // body. What the shooter saw counts, when it was not longer ago than PastSeconds.
        public const float RaiseSeconds = 0.25f, ShotMetres = 4, ShotSlack = 0.35f, StunSeconds = 3, ShotHeardMetres = GateRules.BreakHeardMetres;
        public const double PastSeconds = 0.6;

        // How many of a kind lie on the floor in a round.
        public static int Dealt(FindKind kind) => kind == FindKind.Drink || kind == FindKind.Bandage ? 4 : kind == FindKind.Wedge ? 3 : kind == FindKind.StunGun ? 1 : 0;

        public static int Total => Dealt(FindKind.Drink) + Dealt(FindKind.Bandage) + Dealt(FindKind.Wedge) + Dealt(FindKind.StunGun);

        // The finds have numbers, and those of a kind follow each other.
        public static FindKind KindOf(int find)
        {
            if (find < 0) return FindKind.None;
            for (var kind = FindKind.Drink; kind <= FindKind.StunGun; kind++)
            {
                if (find < Dealt(kind)) return kind;
                find -= Dealt(kind);
            }
            return FindKind.None;
        }
    }
}
