namespace BackroomsPvP
{
    // What E does at the stone puzzle (Docs/StonePuzzlePlan.md). Search: a is the wall. Cut and Pull: a is the column, b the row.
    // PutPaper: the carried paper goes into the fire.
    public enum StoneAct : byte { None, Search, LayDown, Cut, HangUp, TakeDown, Pull, OpenExit, PutPaper }

    // What a survivor carries, one at a time: a paper is one of the eight. Carrying the glasses means wearing them. The paper
    // map does not count.
    public enum StoneThing : byte { None, Sheet, ExitKey, Glasses, Paper }

    // The numbers of the stone puzzle, for the test floor and for the game. First numbers, all here.
    public static class StoneRules
    {
        // How long E is held, in seconds.
        public const float SearchSeconds = 3, LayDownSeconds = 1, CutSeconds = 3, HangUpSeconds = 3, TakeDownSeconds = 1.5f, PullSeconds = 1.5f, ExitSeconds = 1,
            PaperSeconds = 0.7f;
        // From how far, in metres, and the sheet's sizes.
        public const float Reach = 1.5f, SheetReach = 2.5f, SquareSize = 0.22f, StripSize = 0.24f, SheetSize = 2f;
        // A cursed hand lifts a gate this much slower and leaves a mark every metre that lasts this long and shrinks at the end.
        public const float CursedLift = 0.5f, TrailMetres = 1, TrailSeconds = 10, TrailFade = 3;
        public const int TrailSize = 60;         // 10 s of sprinting leave about 55 marks
        // The two pipes (decision 135). A survivor this near to an end, in metres, speaks into it, and goes on doing so a little
        // further away; everybody this near to the other end hears it. A fist needs these seconds for one knock.
        public const float PipeTalk = 1, PipeTalkStay = 1.25f, PipeHears = 8, KnockSeconds = 0.35f;
        public const int Spots = 15;             // the item places a survivor reaches without a key, where the glasses and the sheet can lie

        // The hand fetches the puzzle's thing for this act, whatever it held before (decision 138).
        public static bool Brings(StoneAct act) => act == StoneAct.LayDown || act == StoneAct.OpenExit || act == StoneAct.PutPaper;

        public static float Seconds(StoneAct act) =>
            act == StoneAct.Search ? SearchSeconds : act == StoneAct.LayDown ? LayDownSeconds : act == StoneAct.Cut ? CutSeconds :
            act == StoneAct.HangUp ? HangUpSeconds : act == StoneAct.TakeDown ? TakeDownSeconds : act == StoneAct.Pull ? PullSeconds :
            act == StoneAct.OpenExit ? ExitSeconds : act == StoneAct.PutPaper ? PaperSeconds : 0;

        // The acts with the hands on the sheet: one survivor at a time.
        public static bool AtSheet(StoneAct act) =>
            act == StoneAct.LayDown || act == StoneAct.Cut || act == StoneAct.HangUp || act == StoneAct.TakeDown || act == StoneAct.Pull;

        // A wish in the input packet: the act in the low four bits, then a and b with six bits each. 0: nothing.
        public static ushort Pack(StoneAct act, int a, int b)
        {
            int most = act == StoneAct.Search ? StonePuzzleDeal.Places : act == StoneAct.Cut || act == StoneAct.Pull ? StonePuzzleDeal.Symbols : 1;
            if (act == StoneAct.None || act > StoneAct.PutPaper || a < 0 || a >= most) return 0;
            if (b < 0 || b >= (act == StoneAct.Cut || act == StoneAct.Pull ? StonePuzzleDeal.Symbols : 1)) return 0;
            return (ushort)((int)act | a << 4 | b << 10);
        }

        public static void Unpack(ushort wish, out StoneAct act, out int a, out int b)
        {
            act = (StoneAct)(wish & 15); a = wish >> 4 & 63; b = wish >> 10 & 63;
            if (wish == 0 || Pack(act, a, b) != wish) { act = StoneAct.None; a = b = 0; }
        }
    }
}
