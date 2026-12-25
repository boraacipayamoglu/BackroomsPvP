using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    // What a survivor's bar says (decision 138; ItemBar.cs draws it).
    public struct BarState
    {
        public bool Shown;
        public byte First, Second;       // the finds at the belt, as numbers of a thing (HandRules)
        public StoneThing Puzzle; public int Paper;
        public int Keys; public bool Map;
        public int Chosen;               // the place in the bright frame: 0 and 1 the finds, 2 the puzzle's, -1 none
        public string Line;              // above the bar for a moment, or null
        public float Curse;              // for how many seconds the own hand is still cursed
    }

    // A survivor's bar and the thing in their right hand (decision 138, Docs/InventoryBuildPlan.md). The survivor's own computer chooses the
    // thing, and every input packet names it. The host checks that the survivor carries it, lets the change take its time and uses only
    // what is up in the hand. One replicated byte shows it to everybody.
    public sealed partial class LanPlayer
    {
        private const byte HandsFull = 0x80;             // beside the thing's number. In the input: the hands hold the paper map. For everybody: the hands work, and the thing hangs at the belt
        private const double HandLineSeconds = 2.5;

        // Owner.
        private HandPick pick; private WheelTurn wheel; private HandMotion ownHand; private HandPress press;
        private byte ownThing;                           // what the right hand holds, or is on its way to
        private double handLineUntil;
        private int findLast = -1;                       // the find that was in the bright frame last
        private bool wishesE;                            // the last packet asked for something that E does

        // Host.
        private byte serverHandInput; private HandMotion serverHand;

        private readonly NetworkVariable<byte> handHeld = new NetworkVariable<byte>(HandRules.Empty,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Every computer: the thing in this player's right hand. The boards have to agree (RoomTestRun.HandOf).
        internal byte ThingInHand => !IsSpawned ? HandRules.Empty : IsOwner ? ownThing : (handHeld.Value & HandsFull) != 0 ? HandRules.Empty : handHeld.Value;
        // Every computer: the thing that this player has chosen, also while the hands work.
        private byte ThingChosen => !IsSpawned ? HandRules.Empty : IsOwner ? pick.Thing : (byte)(handHeld.Value & ~HandsFull);

        private static bool WorksAtGate(GateAction action) => action == GateAction.Lift || action == GateAction.Low || action == GateAction.Unlock || action == GateAction.WedgeOut;

        // Owner: the right hand is at something that needs it empty.
        private bool HandsAtWork => UsingCctvStation || rescueBegan.Value >= 0 || WorksAtGate(gateHold.Value.Action) || stoneHold.Value.Act != StoneAct.None && !StoneRules.Brings(stoneHold.Value.Act);
        private bool MapUp => heldMap != null && heldMap.activeSelf;
        private bool HandsWork => Cursed || MapUp || HandsAtWork;

        // ---- Owner, every frame ----

        // The wheel moves the frame at any time, except with the map up, at the Security seat and with a free mouse. The hand follows when it is free.
        private void StepHand()
        {
            var run = RoomTestRun.Active; ulong me = OwnerClientId; double now = Time.timeAsDouble;
            bool round = run != null && run.PvpRunning && run.FindSetShown != null && run.AssignedRole(me) == VoiceRole.Survivor;
            var finds = round ? run.Finds : default; var thing = round ? run.Carried(me) : StoneThing.None;
            int puzzle = thing == StoneThing.None ? 0 : thing == StoneThing.Paper ? 16 + run.Stones.CarriedPaper(me) : (int)thing;
            bool changed = pick.Follow(HandRules.Of(finds.At(me, 0)), HandRules.Of(finds.At(me, 1)), puzzle, thing == StoneThing.Glasses), captured = Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
            int turn = ReadWheel(now, captured);
            changed |= round && StoneAllowed && !MapUp && !CodeWindowOpen && pick.Turn(turn);
            if (HandRules.FindIn(pick.Thing) >= 0) findLast = HandRules.FindIn(pick.Thing);
            if (changed) handLineUntil = pick.Thing == HandRules.Empty ? 0 : now + HandLineSeconds;

            // A use keeps its own thing, whatever the wheel has chosen since.
            if (press.Thing != HandRules.Empty && (!StoneAllowed || !finds.Hangs(HandRules.FindIn(press.Thing), me))) press.End();
            byte chosen = pick.Thing;
            ownThing = StoneRules.Brings(stoneHold.Value.Act) ? HandRules.Puzzle : HandsWork ? HandRules.Empty : press.Runs ? press.Thing : chosen == HandRules.Puzzle && thing == StoneThing.Glasses ? HandRules.Empty : chosen;
            ownHand.Step(ownThing, Time.deltaTime);

            // With E on some work the button does nothing. E and a free mouse also end a press that still waits.
            var keyboard = Keyboard.current;
            bool freed = useByMouse && (!captured || keyboard != null && keyboard.escapeKey.wasPressedThisFrame), taken = captured && keyboard != null && keyboard.eKey.wasPressedThisFrame;
#if UNITY_EDITOR || DEBUG
            taken |= testLower;
#endif
            bool lost = Cursed || !StoneAllowed || HoldsE && (HandsAtWork || gateHold.Value.Gate != 0 || stoneHold.Value.Act != StoneAct.None || wishesE);
            if (press.Waits && (lost || freed || taken)) press.End();
            if (useStarts && !press.Runs) NoteOnPress(chosen, thing, lost, finds, me);
            var kind = FindRules.KindOf(HandRules.FindIn(chosen)); var running = FindRules.KindOf(HandRules.FindIn(press.Thing));
            bool begins = press.Step(useStarts, useHeld, chosen, !HandsWork && ownHand.Holds(chosen), lost, kind == FindKind.StunGun);
            if (press.Early) Note("Keep holding the left mouse button");
            gunStarts = begins && kind == FindKind.StunGun;
            if (begins && !gunStarts) BeginUse(kind);

            // The host's answer: one press is one use. When the host ends it with the button still down, this press is over. A press after that one goes on.
            if (!press.Runs) useLetGo = true;
            if (findUse.Value.Kind != FindKind.None) { if (!useTaken) { useTaken = true; useLetGo = !press.Runs; } }
            else if (useTaken) { useTaken = false; if (!useLetGo && running != FindKind.StunGun) press.End(); }
        }

        // One turn of the wheel, or Q for one turn down: 1 to the right, -1 to the left.
        private int ReadWheel(double now, bool captured)
        {
            var mouse = Mouse.current; var keyboard = Keyboard.current;
            var moved = mouse != null && Application.isFocused ? mouse.scroll.ReadValue() : Vector2.zero;
            int turn = wheel.Step(now, moved.x, moved.y);
#if UNITY_EDITOR || DEBUG
            // What a wheel or a trackpad really sends, for the numbers in WheelTurn.
            if (moved != Vector2.zero && HasBar && wheelLines < 400) { wheelLines++; Debug.Log("[BPVP-WHEEL] " + now.ToString("0.000") + " x " + moved.x.ToString("0.###") + " y " + moved.y.ToString("0.###") + " turn " + turn); }
#endif
            if (!captured) turn = 0;
            else if (keyboard != null && keyboard.qKey.wasPressedThisFrame) turn = 1;
#if UNITY_EDITOR || DEBUG
            if (testTurn != 0) { turn = testTurn; testTurn = 0; }
#endif
            return turn;
        }

        // E is down.
        private bool HoldsE
        {
            get
            {
                bool held = Application.isFocused && Cursor.lockState == CursorLockMode.Locked && Keyboard.current != null && Keyboard.current.eKey.isPressed;
#if UNITY_EDITOR || DEBUG
                held |= testGateKey.Down || testStoneKey.Down || testRescueKey.Down;
#endif
                return held;
            }
        }

        // The button went down with a cursed hand, or with nothing in it that the button uses. The wheel does nothing with the map up.
        private void NoteOnPress(byte chosen, StoneThing thing, bool lost, in FindBoard finds, ulong me)
        {
            bool any = false;
            for (int loop = 0; loop < HandRules.Loops; loop++) any |= finds.At(me, loop) >= 0;
            if (Cursed) { if (any) Note("Your hand is cursed."); }
            else if (!lost && !HandsAtWork && HandRules.FindIn(chosen) < 0 && pick.Next(1) != HandRules.Empty)
                Note((chosen == HandRules.Empty || thing == StoneThing.Glasses ? "Your hand is empty." : "The left mouse button does nothing with the " + StoneNames[(int)thing] + ".") + (MapUp ? "\nPut the map away, then wheel or Q: " : "\nWheel or Q: ") + NameOf(pick.Next(1)));
        }

        // G: what is chosen goes to the floor. Hands that work or use a find lay nothing down. A cursed hand does, for a friend.
        private void LayDown(RoomTestRun run)
        {
            if (HandsAtFind || press.Runs || MapUp || HandsAtWork || stoneHold.Value.Act != StoneAct.None) return;
            int find = HandRules.FindIn(pick.Thing);
            if (find >= 0) PutFindDownRpc((byte)find, inputStamp, inputLifeEpoch);
            else if (pick.Thing == HandRules.Puzzle) PutStoneDownRpc(inputStamp, inputLifeEpoch);
        }

        // What the input packets say of the hand: during a use its own thing.
        private byte HandByte
        {
            get
            {
#if UNITY_EDITOR || DEBUG
                if (testRawKey.Down && testRawHand >= 0) return (byte)testRawHand;
#endif
                return (byte)((press.Runs ? press.Thing : pick.Thing) | (MapUp ? HandsFull : 0));
            }
        }

        // ---- Host ----

        // Every physics step, before the gates, the puzzle and the finds: the hand goes on to what the packets name, when the survivor carries it.
        internal void StepHandOnServer(RoomTestRun run, float dt)
        {
            if (!IsServer || !IsSpawned) return;
            bool survivor = run.PvpRunning && run.AssignedRole(OwnerClientId) == VoiceRole.Survivor; var carried = run.Carried(OwnerClientId);
            byte thing = (byte)(serverHandInput & ~HandsFull); int find = HandRules.FindIn(thing);
            if (!survivor || (find >= 0 ? !run.Finds.Hangs(find, OwnerClientId) : thing != HandRules.Puzzle || carried == StoneThing.None)) thing = HandRules.Empty;
            bool brings = survivor && StoneRules.Brings(serverStoneAct), works = survivor && !brings && ((serverHandInput & HandsFull) != 0 || CursedOnServer || UsingCctvStation || rescueBegan.Value >= 0 || WorksAtGate(serverGateAction) || serverStoneAct != StoneAct.None);
            serverHand.Step(brings ? HandRules.Puzzle : works || thing == HandRules.Puzzle && carried == StoneThing.Glasses ? HandRules.Empty : thing, dt);
            byte held = brings ? HandRules.Puzzle : (byte)(thing | (works ? HandsFull : 0));
            if (handHeld.Value != held) handHeld.Value = held;
        }

        // The find that is up in this survivor's hand, or -1.
        internal int HandFindOnServer(RoomTestRun run)
        {
            int find = HandRules.FindIn(serverHand.Thing);
            return find >= 0 && serverHand.Way >= 1 && run.Finds.Hangs(find, OwnerClientId) ? find : -1;
        }

        // The packets name a find that the survivor carries, and it is on its way up.
        private bool HandComesOnServer(RoomTestRun run) => !CursedOnServer && run.Finds.Hangs(HandRules.FindIn((byte)(serverHandInput & ~HandsFull)), OwnerClientId);

        // ---- The bar ----

        // Owner: the survivor whose bar this screen has: the one whose eyes the picture shows. There is none for the monster, at the Security
        // seat and on a floor without these things.
        private LanPlayer BarOwner
        {
            get
            {
                var run = RoomTestRun.Active; var who = IsSpawned ? EyesShown : null;
                if (who == null || run == null || !run.PvpRunning || run.FindSetShown == null || run.AssignedRole(who.OwnerClientId) != VoiceRole.Survivor) return null;
                return who == this && (RejoinedSpectator || Life.Condition == SurvivorCondition.Eliminated) ? null : who;
            }
        }
        internal bool HasBar => BarOwner != null;

        // What it says now. It is away while the hands hold the paper map.
        internal BarState Bar
        {
            get
            {
                var run = RoomTestRun.Active; var who = BarOwner;
                if (who == null || who == this && MapUp) return default;
                ulong client = who.OwnerClientId; var finds = run.Finds; byte chosen = who.ThingChosen; int find = HandRules.FindIn(chosen);
                var bar = new BarState { Shown = true, First = HandRules.Of(finds.At(client, 0)), Second = HandRules.Of(finds.At(client, 1)), Puzzle = run.Carried(client), Keys = run.GateKeysOf(client), Map = run.HasFloorMap(client), Chosen = -1 };
                if (bar.Puzzle == StoneThing.Paper) bar.Paper = run.Stones.CarriedPaper(client);
                if (finds.Hangs(find, client)) bar.Chosen = finds[find].Loop; else if (chosen == HandRules.Puzzle && bar.Puzzle != StoneThing.None) bar.Chosen = 2;
                if (who != this) return bar;
                bar.Curse = (float)CurseLeft;
                if (Cursed) bar.Line = "Your hand is cursed for " + Mathf.CeilToInt(bar.Curse) + " s. It holds nothing";
                else if (bar.Chosen >= 0 && Time.timeAsDouble < handLineUntil) bar.Line = BarLine(FindRules.KindOf(find), bar.Puzzle, pick.Next(1) != HandRules.Empty);
                return bar;
            }
        }

        private static readonly string[] StoneNames = { "nothing", "rolled sheet", "exit key", "glasses", "paper" };
        private string NameOf(byte thing) => HandRules.FindIn(thing) is int find && find >= 0 ? FindSet.NameOf(FindRules.KindOf(find)) : "the " + StoneNames[(int)RoomTestRun.Active.Carried(OwnerClientId)];

        // What the thing is, and what does something with it.
        public static string BarLine(FindKind kind, StoneThing thing, bool more) => LineOf(kind, thing) + " | G: lay down" + (more ? " | Wheel or Q: next" : "");
        private static string LineOf(FindKind kind, StoneThing thing) => kind switch
        {
            FindKind.Drink => "Energy drink | Left mouse, held: drink", FindKind.Bandage => "Bandage | Left mouse, held: wind it",
            FindKind.Wedge => "Wedge | Left mouse, held: at a closed gate", FindKind.StunGun => "Stun gun | Left mouse: aim, fire",
            _ => thing switch
            {
                StoneThing.Sheet => "Rolled sheet | E at the pipe in the stone wall", StoneThing.ExitKey => "Exit key | E at the exit door",
                StoneThing.Glasses => "Glasses, on your face", _ => "Paper | E at the fire",
            },
        };

        // A click on the voice panel captures no mouse.
        private bool OverVoicePanel(Vector2 position) => NetworkManager.TryGetComponent<LanVoice>(out var voice) && voice.IsOverPanel(position);

        private void DrawBar()
        {
            if (Event.current.type != EventType.Repaint) return;
            var bar = Bar;
            if (bar.Shown) ItemBar.Draw(bar, RoomTestRun.Active.ItemPictures, RoomTestRun.Active.MapSheet);
        }

#if UNITY_EDITOR || DEBUG
        private int testTurn, wheelLines; private bool testLay;
        // Test driver: a turn of the wheel, and a press of G.
        internal void TurnTestWheel(int step) { if (Debug.isDebugBuild && IsOwner && IsSpawned) testTurn = step; }
        internal void PressTestLay() { if (Debug.isDebugBuild && IsOwner && IsSpawned) testLay = true; }
        internal bool TestHandUp(byte thing) => ownHand.Holds(thing);
        internal HandPress TestPress => press;
#endif
    }
}
