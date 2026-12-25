using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    // What a survivor's own computer knows of the hands at the stone puzzle: the act, when it began, and what the last
    // finished act brought.
    public struct StoneHoldState : INetworkSerializable, IEquatable<StoneHoldState>
    {
        public StoneAct Act; public byte A, B;
        public double Began;     // the host's clock
        public byte Done;        // counts the finished acts
        public StoneNews News;   // of the last finished act

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Act); serializer.SerializeValue(ref A); serializer.SerializeValue(ref B);
            serializer.SerializeValue(ref Began); serializer.SerializeValue(ref Done); serializer.SerializeValue(ref News);
        }

        public bool Equals(StoneHoldState o) => Act == o.Act && A == o.A && B == o.B && Began == o.Began && Done == o.Done && News == o.News;
    }

    // A survivor at the stone puzzle (Docs/StonePuzzlePlan.md). The survivor's computer says only what E is held on; the
    // host checks the rules, reach and aim every physics step (RoomStonePuzzle.cs) and counts the seconds. A thing is
    // taken with a press of E and put down with G.
    public sealed partial class LanPlayer
    {
        private const double StoneNoteSeconds = 2.5;

        // Owner.
        private StoneAim stoneAim;
        private bool stoneSpent;             // an act is done or a thing is taken on this press of E: E starts nothing until let go
        private bool stoneTaken, stoneLetGo; // the hands are at an act; E was let go since they went there
        private byte stoneDoneSeen;
        private string stoneNote; private double stoneNoteUntil;

        // Host.
        private ushort serverStoneInput;
        private bool stoneFinished;          // an act has finished; E must be let go before the next
        private StoneAct serverStoneAct; private int serverStoneA, serverStoneB;
        private float serverStoneHeld;
        private double serverCurseUntil;
        private int serverStoneMark = -1;
        private bool trailOn; private Vector3 trailFrom; private float trailWay;

        private readonly NetworkVariable<StoneHoldState> stoneHold = new NetworkVariable<StoneHoldState>(default,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);
        // Until when this survivor's hand is cursed, by the host's clock. Only the survivor's own computer knows.
        private readonly NetworkVariable<double> curseUntil = new NetworkVariable<double>(0,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);
        // The stone place that this survivor's paper map marks, or -1. Only the map's carrier knows.
        private readonly NetworkVariable<int> stoneMark = new NetworkVariable<int>(-1,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);

        // Free survivors use the puzzle, in a round.
        private bool StoneAllowed
        {
            get
            {
                var run = RoomTestRun.Active;
                return GameplayAllowed && Life.IsFree && !UsingCctvStation && run != null && run.PvpRunning &&
                    run.AssignedRole(OwnerClientId) == VoiceRole.Survivor;
            }
        }

        internal bool CursedOnServer => IsServer && IsSpawned && NetworkManager.ServerTime.Time < serverCurseUntil;
        // Owner: the seconds the hand is still cursed.
        internal double CurseLeft => IsSpawned && IsOwner ? Math.Max(0, curseUntil.Value - NetworkManager.ServerTime.Time) : 0;
        private bool Cursed => CurseLeft > 0;
        // Owner: the stone place on the paper map, or -1.
        internal int StoneMark => IsSpawned && IsOwner ? stoneMark.Value : -1;
        // Owner: the square that the frame on the sheet shows; not over the knife.
        internal StoneAim StoneAimShown => IsOwner && !Cursed && stoneHold.Value.Act != StoneAct.Cut ? stoneAim : default;
        // Host: the eye and the view as the host has them.
        internal Ray ServerView => new Ray(PhysicalEye, Quaternion.Euler(flashlightPitch.Value, serverYaw, 0) * Vector3.forward);

        private void SetStoneInput(ushort wish)
        {
            serverStoneInput = wish;
            if (wish == 0) stoneFinished = false;
        }

        // Host, every physics step: what this survivor holds E on at the puzzle, or 0. A cursed hand and a hand at a gate
        // hold nothing here.
        internal ushort StoneWishOnServer()
        {
            if (!IsServer || !IsSpawned || serverStoneInput == 0 || stoneFinished || !StoneAllowed || !controller.enabled || serverGate >= 0 || UsingFindOnServer ||
                Time.realtimeSinceStartupAsDouble - lastServerInput > InputTimeout) return 0;
            return CursedOnServer ? (ushort)0 : serverStoneInput;
        }

        // Host: the act in this survivor's hands in this step (None: nothing). The seconds it has been held without a break.
        internal float StepStoneHoldOnServer(StoneAct act, int a, int b, float dt, double now)
        {
            if (act == StoneAct.None)
            {
                if (serverStoneAct != StoneAct.None) PublishStoneHold(StoneAct.None, 0, 0, 0);
                return 0;
            }
            if (act != serverStoneAct || a != serverStoneA || b != serverStoneB) PublishStoneHold(act, a, b, now);
            serverStoneHeld += dt;
            return serverStoneHeld;
        }

        private void PublishStoneHold(StoneAct act, int a, int b, double began)
        {
            serverStoneAct = act; serverStoneA = a; serverStoneB = b; serverStoneHeld = 0;
            var hold = stoneHold.Value;
            hold.Act = act; hold.A = (byte)a; hold.B = (byte)b; hold.Began = began;
            stoneHold.Value = hold;
        }

        // Host: the act is done. The hands are free; E starts nothing until it has been let go.
        internal void EndStoneHoldOnServer(StoneNews news)
        {
            serverStoneAct = StoneAct.None; serverStoneHeld = 0; stoneFinished = true;
            stoneHold.Value = new StoneHoldState { Done = unchecked((byte)(stoneHold.Value.Done + 1)), News = news };
        }

        internal void CurseOnServer(double until)
        {
            if (!IsServer || !IsSpawned) return;
            serverCurseUntil = until; curseUntil.Value = until; trailOn = false;
        }

        internal void SetStoneMarkOnServer(int place)
        {
            if (!IsServer || !IsSpawned || place == serverStoneMark) return;
            serverStoneMark = place; stoneMark.Value = place;
        }

        // Host: a cursed, free survivor has walked another metre. A placement leaves no mark, and under a jump the mark lies on the ground.
        internal bool LeavesMarkOnServer(bool free, double now, out Vector3 at)
        {
            at = default;
            if (!free || now >= serverCurseUntil) { trailOn = false; return false; }
            var feet = transform.position;
            if (!trailOn) { trailOn = true; trailFrom = feet; trailWay = 0; return false; }
            float step = new Vector2(feet.x - trailFrom.x, feet.z - trailFrom.z).magnitude;
            trailFrom = feet;
            if (step > 2) return false;
            trailWay += step;
            if (trailWay < StoneRules.TrailMetres) return false;
            trailWay -= StoneRules.TrailMetres; at = GroundOnServer;
            return true;
        }

        // Host: this player is the monster and sees the mark of a cursed hand.
        internal void ShowTrailMarkOnServer(Vector3 at)
        {
            if (IsServer && IsSpawned) TrailMarkRpc(at, CurrentRunStamp);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void TrailMarkRpc(Vector3 at, uint stamp)
        {
            var run = RoomTestRun.Active;
            if (!IsOwner || run == null || !run.PvpRunning || !AcceptRunInput(stamp) || !CanAttack) return;
            run.ShowTrailMark(at);
        }

        // Host: a new place for this body. The hands leave the puzzle; a curse stays.
        private void ClearStoneHoldOnServer()
        {
            serverStoneInput = 0; stoneFinished = false; trailOn = false;
            SetAtPipeOnServer(PipeMouth.None);
            if (IsSpawned && serverStoneAct != StoneAct.None) PublishStoneHold(StoneAct.None, 0, 0, 0);
        }

        // Host: a new round or a new floor.
        internal void ResetStoneOnServer()
        {
            if (!IsServer || !IsSpawned) return;
            ClearStoneHoldOnServer();
            serverCurseUntil = 0; serverStoneMark = -1;
            if (curseUntil.Value != 0) curseUntil.Value = 0;
            if (stoneMark.Value != -1) stoneMark.Value = -1;
            if (!stoneHold.Value.Equals(default)) stoneHold.Value = default;
            ResetCluesOnServer();
        }

        // Host: this survivor may take something with this look, and not more often than any other interaction.
        private bool MayTakeOnServer(float yaw, float pitch, uint stamp, uint epoch, RpcParams rpcParams, out Ray view)
        {
            view = default;
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || !StoneAllowed || !AcceptPlayerInput(stamp, epoch) || serverGate >= 0 || UsingFindOnServer ||
                !IsFinite(yaw) || !IsFinite(pitch) || pitch < -85 || pitch > 85) return false;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextInteraction) return false;
            nextInteraction = now + InteractionInterval;
            view = new Ray(PhysicalEye, Quaternion.Euler(pitch, yaw, 0) * Vector3.forward);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void TakeStoneRpc(byte thing, byte paper, float yaw, float pitch, uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (thing < (byte)StoneThing.Sheet || thing > (byte)StoneThing.Paper || paper >= StonePuzzleDeal.Symbols ||
                !MayTakeOnServer(yaw, pitch, stamp, epoch, rpcParams, out var view)) return;
            // The press that takes a thing starts nothing else until E has been let go.
            if (RoomTestRun.Active != null && RoomTestRun.Active.TakeStoneThingOnServer(this, (StoneThing)thing, paper, view)) stoneFinished = true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void PutStoneDownRpc(uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || !StoneAllowed || HandsAtFindOnServer || !AcceptPlayerInput(stamp, epoch)) return;
            if (RoomTestRun.Active != null) RoomTestRun.Active.PutStoneThingDownOnServer(this);
        }

        // Owner, every frame: what E would do at the puzzle, when nothing else in view uses E; a press of E takes a
        // thing or knocks on a pipe, and G puts the carried thing down. The monster can only knock.
        private void UpdateStoneAim()
        {
            stoneAim = default; hurtFriend = null;
            bool pressed = false;
#if UNITY_EDITOR || DEBUG
            pressed = testPress; testPress = false;
#endif
            var run = RoomTestRun.Active;
            var set = run != null ? run.StoneSetShown : null;
            if (!IsOwner || set == null || !GateAllowed || CodeWindowOpen || LocalCamera == null || !LocalCamera.enabled) return;
            var keyboard = Keyboard.current;
            bool keys = keyboard != null && Application.isFocused && Cursor.lockState == CursorLockMode.Locked, survivor = StoneAllowed;
            var carrying = survivor ? run.Carried(OwnerClientId) : StoneThing.None;
            // G lays down what the hands carry, and with empty hands the find at the belt.
            if (keys && survivor && keyboard.gKey.wasPressedThisFrame)
            {
                if (carrying != StoneThing.None) PutStoneDownRpc(inputStamp, inputLifeEpoch);
                else if (run.FindOf(OwnerClientId) != FindKind.None) PutFindDownRpc(inputStamp, inputLifeEpoch);
            }
            // Hands at a gate or at a find take nothing and stay there.
            if (survivor) AimAtHurt(run);
            if (GateAtHand >= 0 || HandsAtFind || lookedAtSwitch != null || lookedAtTerminal != null || lookedAtStation != null || lookedAtDefense != null || securityPrompt != null ||
                lookedAtPrisoner != null && lookedAtPrisoner.Life.Condition == SurvivorCondition.Imprisoned) return;
            Vector3 eye = PhysicalEye, look = Quaternion.Euler(lookPitch, lookYaw, 0) * Vector3.forward;
            stoneAim = survivor ? set.Aim(run.Stones, carrying, stoneHold.Value.Act, new Ray(eye, look), transform.position, run.ExitLeaf, NetworkManager.ServerTime.Time, HotLeft) :
                set.PipeAim(run.Stones, new Ray(eye, look), transform.position, false);
            // Hands that work at the puzzle take no key and no find.
            if (survivor && stoneHold.Value.Act == StoneAct.None) { AimAtKeys(run, new Ray(eye, look)); AimAtFinds(run, new Ray(eye, look)); }
            pressed |= keys && keyboard.eKey.wasPressedThisFrame;
            if (!pressed || Cursed || stoneAim.Thing == StoneThing.None && stoneAim.Knock == PipeMouth.None && stoneAim.Key == 0 && stoneAim.Find == 0) return;
            // This press starts nothing else.
            stoneSpent = true;
            if (stoneAim.Knock != PipeMouth.None) KnockOn(stoneAim.Knock);
            else if (stoneAim.Key != 0) TakeKeyRpc((byte)(stoneAim.Key - 1), lookYaw, lookPitch, inputStamp, inputLifeEpoch);
            else if (stoneAim.Find != 0) TakeFindRpc((byte)(stoneAim.Find - 1), lookYaw, lookPitch, inputStamp, inputLifeEpoch);
            else TakeStoneRpc((byte)stoneAim.Thing, (byte)stoneAim.Paper, lookYaw, lookPitch, inputStamp, inputLifeEpoch);
        }

        // Owner: E is on the puzzle, and no gate may use it.
        private bool StoneUsesE => stoneAim.Act != StoneAct.None || stoneAim.Thing != StoneThing.None || stoneAim.Knock != PipeMouth.None || stoneAim.Key != 0 || stoneAim.Find != 0;

        private ushort ReadStoneInput(ulong rescue)
        {
            bool held = Application.isFocused && Cursor.lockState == CursorLockMode.Locked &&
                Keyboard.current != null && Keyboard.current.eKey.isPressed;
            ushort wish = held && rescue == ulong.MaxValue && !Cursed ? stoneAim.Wish : (ushort)0;
#if UNITY_EDITOR || DEBUG
            if (testStoneKey.Down) { held = true; wish = testStone; }
#endif
            // One press of E is one act: a finished cut must not start the hanging.
            // A press that began after the hands went to the act is a new press: it is not spent when the news of
            // the finished act comes late.
            if (!held) { stoneSpent = false; stoneLetGo = true; }
            var hold = stoneHold.Value;
            if (hold.Act != StoneAct.None) { if (!stoneTaken) { stoneTaken = true; stoneLetGo = !held; } }
            else stoneTaken = false;
            if (hold.Done != stoneDoneSeen)
            {
                stoneDoneSeen = hold.Done;
                if (held && !stoneLetGo) stoneSpent = true;
                stoneNote = hold.News == StoneNews.NothingHere ? "Nothing here." :
                    hold.News == StoneNews.PipeOut ? "The plaster falls off. A pipe comes out of the wall." :
                    hold.News == StoneNews.WrongStone ? "The stone does not move. Your hand is cursed." :
                    hold.News == StoneNews.RightStone ? "The stone comes out. A key lies behind it." : null;
                stoneNoteUntil = Time.timeAsDouble + StoneNoteSeconds;
            }
            // The press that latched or tugged a gate starts nothing here either.
            return StoneAllowed && !stoneSpent && !gateSpent ? wish : (ushort)0;
        }

        private void DrawStonePrompt()
        {
            var run = RoomTestRun.Active;
            if (run == null || run.StoneSetShown == null || !GateAllowed) return;
            var hold = stoneHold.Value;
            string text;
            if (stoneNote != null && Time.timeAsDouble < stoneNoteUntil) text = stoneNote;
            else if (hold.Act != StoneAct.None)
            {
                float seconds = StoneRules.Seconds(hold.Act), held = (float)(NetworkManager.ServerTime.Time - hold.Began);
                text = StoneSet.LineOf(hold.Act) + "\n" + Mathf.RoundToInt(Mathf.Clamp01(held / seconds) * 100) + "% | Keep holding E";
            }
            else if (stoneAim.Line == null || gateHold.Value.Gate != 0) return;      // hands at a gate have a line of their own
            else if (Cursed && StoneUsesE) text = "Your hand is cursed.";
            else if (StoneRules.AtSheet(stoneAim.Act) && run.Stones.Doer != StoneBoard.Nobody && run.Stones.Doer != OwnerClientId)
                text = "Somebody else has their hands on the sheet.";
            else text = stoneAim.Line;
            GUI.Box(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 28, 380, 50), text);
        }

        // Owner: what the survivor carries and how long the hand is cursed or hot, among the round's lines.
        internal void DrawStoneState()
        {
            if (!IsOwner || !StoneAllowed) return;
            var carrying = RoomTestRun.Active.Carried(OwnerClientId);
            if (carrying == StoneThing.Glasses) GUILayout.Label("Wearing the glasses. G puts them down.");
            else if (carrying != StoneThing.None) GUILayout.Label("Carrying " + StoneSet.NameOf(carrying) + ". G puts it down.");
            int keys = RoomTestRun.Active.GateKeysOf(OwnerClientId);
            if (keys > 0) GUILayout.Label("Gate keys at your belt: " + keys);
            DrawFindState();
            if (Cursed) GUILayout.Label("Your hand is cursed: " + Mathf.CeilToInt((float)CurseLeft) + " s");
            if (HotLeft > 0) GUILayout.Label("Your hand is hot: " + Mathf.CeilToInt((float)HotLeft) + " s");
        }

#if UNITY_EDITOR || DEBUG
        private ushort testStone;
        private TestKey testStoneKey;

        // Test driver calls this each frame, like a held E on that act; the host still checks the rules, reach and aim.
        public void HoldTestStone(StoneAct act, int a = 0, int b = 0)
        {
            if (!Debug.isDebugBuild || !IsOwner || !IsSpawned) return;
            testStone = StoneRules.Pack(act, a, b); testStoneKey.Hold();
        }

        // Test driver: a press of E on a thing, or of G.
        public void SendTestStoneTake(StoneThing thing, float yaw, float pitch, int paper = 0)
        {
            if (Debug.isDebugBuild && IsOwner && IsSpawned) TakeStoneRpc((byte)thing, (byte)paper, yaw, pitch, inputStamp, inputLifeEpoch);
        }

        public void SendTestStonePut()
        {
            if (Debug.isDebugBuild && IsOwner && IsSpawned) PutStoneDownRpc(inputStamp, inputLifeEpoch);
        }

        // Owner: what this player's own computer knows of the hands at the puzzle.
        internal StoneHoldState TestStoneHold => stoneHold.Value;
        internal string TestStoneLine => stoneAim.Line;
#endif
    }
}
