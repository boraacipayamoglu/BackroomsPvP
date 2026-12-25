using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    // What a survivor's hands do with the find from the belt. Everyone sees it.
    public struct FindUse : INetworkSerializable, IEquatable<FindUse>
    {
        public FindKind Kind;    // None: nothing
        public double Began;     // the host's clock
        public ulong For;        // whose arm the bandage goes around, or which gate gets the wedge

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Kind); serializer.SerializeValue(ref Began); serializer.SerializeValue(ref For);
        }

        public bool Equals(FindUse o) => Kind == o.Kind && Began == o.Began && For == o.For;
    }

    public struct FindInHands { public FindKind Kind; public float Seconds; public ulong For; }

    // A survivor's find (decision 137). A press of E takes one that lies there, and it hangs at the belt beside the gate keys and the
    // one thing in the hands. The left mouse button uses it: the survivor's computer says only that the button is held, and the
    // host checks the rules every physics step and counts the seconds. G lays it down when the hands are empty.
    public sealed partial class LanPlayer
    {
        private const byte UseKey = 0x40;    // in the gate's byte of the input: the find is used, a wedge at the gate of that number (GateRules.MaxGates is below it)
        private const double FindNoteSeconds = 2.5;

        // Owner.
        private UsePress usePress; private bool usePressed;     // the left button is down, and it went down with the mouse captured
        private bool useAsked, useTaken, useLetGo, useSpent;    // one press of the button is one use, also when it was refused
        private string findNote; private double findNoteUntil;
        private int useGate = -1; private double useBegan;                // the gate that this press wedges
        private LanPlayer hurtFriend, useFriend; private uint useFriendEpoch;    // the friend in view who needs the bandage, and the one that this press is for

        // Host.
        private bool serverUseInput, useFinished;
        private FindKind serverUse; private float serverUseHeld; private uint serverUseEpoch;
        private ulong serverFriend = ulong.MaxValue; private uint serverFriendEpoch;      // whom the owner's computer names
        private LanPlayer serverPatient; private uint serverPatientEpoch; private Vector3 serverUseAt, serverPatientAt;

        private readonly NetworkVariable<FindUse> findUse = new NetworkVariable<FindUse>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Every computer: what the hands use, and for how long, by the host's clock.
        // The own hand with the stun gun is as quick as the button: this computer does not wait for the host's answer.
        internal FindInHands FindInUse => IsOwner && (GunShown || IsSpawned && findUse.Value.Kind == FindKind.StunGun) ?
            GunShown ? new FindInHands { Kind = FindKind.StunGun, For = OwnerClientId, Seconds = gun.Up ? gun.Seconds(Time.timeAsDouble) : FindRules.RaiseSeconds } : default :
            !IsSpawned || findUse.Value.Kind == FindKind.None ? default :
            new FindInHands { Kind = findUse.Value.Kind, For = findUse.Value.For, Seconds = Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - findUse.Value.Began)) };
        // Host: the hands are at the find, and at nothing else.
        private bool UsingFindOnServer => serverUse != FindKind.None;
        // Host: the same, and the hands that knock a wedge in, which the gate counts.
        private bool HandsAtFindOnServer => UsingFindOnServer || serverGateAction == GateAction.WedgeIn;
        // Host: no sprint and no jump with busy hands.
        private bool HandsBusyOnServer => WorkingAtGateOnServer || UsingFindOnServer;
        private bool WindsOwnArmOnServer => serverUse == FindKind.Bandage && serverPatient == this;

        private void SetUseInput(bool use, ulong friend, uint friendEpoch)
        {
            serverUseInput = use; serverFriend = friend; serverFriendEpoch = friendEpoch;
            if (!use) useFinished = false;
        }

        // Host: hands at a gate, at the puzzle, at a prisoner or at the fuse use nothing, and a cursed hand does not either. A full bar
        // needs no drink: the can stays shut, and it stays full when the bar fills up on the way.
        private bool MayUseFindOnServer(FindKind kind) => (kind == FindKind.Drink || kind == FindKind.Bandage || kind == FindKind.StunGun) && StoneAllowed && controller.enabled &&
            Time.realtimeSinceStartupAsDouble - lastServerInput <= InputTimeout && !CursedOnServer && serverGate < 0 && serverStoneAct == StoneAct.None && rescueBegan.Value < 0 &&
            (kind != FindKind.Drink || !StaminaFullOnServer) && (kind != FindKind.Bandage || !UsingFindOnServer || MayWindOnServer(serverPatient));

        // Host: whose arm the bandage may go around: the friend whom the owner's computer names, or the own one. Nobody winds at an arm that
        // another one has in the hands, and nobody winds while the own arm is held.
        private LanPlayer PatientOnServer()
        {
            var patient = this;
            if (serverFriend != ulong.MaxValue && (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(serverFriend, out var body) || !body.TryGetComponent(out patient) ||
                patient == this || patient.Life.Epoch != serverFriendEpoch)) return null;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<LanPlayer>(out var other) && other != this && other.serverUse == FindKind.Bandage &&
                    (other.serverPatient == patient || other.serverPatient == this || other == patient)) return null;
            return MayWindOnServer(patient) ? patient : null;
        }

        private bool MayWindOnServer(LanPlayer patient) => patient != null && patient.IsSpawned && patient.Life.Condition == SurvivorCondition.Injured &&
            (patient == this || !patient.UsingCctvStation && RoomTestRun.Active.AssignedRole(patient.OwnerClientId) == VoiceRole.Survivor && InFront(patient, serverYaw, 0.2f));

        // A friend before the hands: near enough, in front of the body, and no wall and no closed gate between the two.
        private bool InFront(LanPlayer friend, float yaw, float slack)
        {
            Vector3 way = friend.transform.position - transform.position; way.y = 0;
            return way.magnitude <= FindRules.FriendMetres + slack && AttackGeometry.InsideView(way, Quaternion.Euler(0, yaw, 0) * Vector3.forward, FindRules.FriendView) &&
                !RoomTestRun.Blocked(PhysicalEye, friend.PhysicalEye - PhysicalEye);
        }
        private static bool Stepped(Vector3 from, Vector3 to) => new Vector2(to.x - from.x, to.z - from.z).sqrMagnitude > FindRules.StepMetres * FindRules.StepMetres;

        // Host, every physics step. A press that is refused or stopped is over until the button is up. A hit is a new life epoch: it stops
        // the hands.
        internal void StepFindOnServer(RoomTestRun run, float dt)
        {
            if (!serverUseInput || useFinished) { PublishFindUse(FindKind.None); return; }
            var kind = run.FindOf(OwnerClientId);
            bool may = MayUseFindOnServer(kind);
            LanPlayer patient = null;
            if (may && !UsingFindOnServer && kind == FindKind.Bandage) may = (patient = PatientOnServer()) != null;
            // The person whom the bandage is for stays the same until the end. A step of either of the two ends it.
            if (may && UsingFindOnServer)
                may = kind == serverUse && Life.Epoch == serverUseEpoch && (kind != FindKind.Bandage || serverPatient.Life.Epoch == serverPatientEpoch &&
                    (serverPatient == this || !Stepped(serverUseAt, transform.position) && !Stepped(serverPatientAt, serverPatient.transform.position)));
            if (!may)
            {
                PublishFindUse(FindKind.None); useFinished = true;
                return;
            }
            PublishFindUse(kind, patient);
            float before = serverUseHeld;
            serverUseHeld += dt;
            if (kind == FindKind.StunGun) return;        // it is up for as long as the button is held; the shot has a message of its own
            if (kind == FindKind.Bandage)
            {
                if (FindRules.Turns(serverUseHeld) > FindRules.Turns(before)) run.SoundFindOnServer(FindSound.Wind, serverPatient.MouthOnServer + Vector3.down * 0.35f);
                if (serverUseHeld < FindRules.WindFor(serverPatient != this) - 0.0001f) return;
                serverPatient.HealOnServer();
            }
            else
            {
                foreach (var (at, sound) in FindRules.DrinkSounds)
                    if (before < at && serverUseHeld >= at) run.SoundFindOnServer((FindSound)sound, MouthOnServer);
                if (serverUseHeld < FindRules.DrinkSeconds - 0.0001f) return;
                RefillStaminaOnServer();
            }
            run.UseUpFindOnServer(OwnerClientId);
            PublishFindUse(FindKind.None);
            useFinished = true;
        }
        private Vector3 MouthOnServer => PhysicalEye + Vector3.down * 0.15f;

        private void PublishFindUse(FindKind kind, LanPlayer patient = null)
        {
            if (kind == serverUse) return;
            serverUse = kind; serverUseHeld = 0; serverUseEpoch = Life.Epoch;
            serverPatient = patient; serverUseAt = transform.position;
            if (patient != null) { serverPatientEpoch = patient.Life.Epoch; serverPatientAt = patient.transform.position; }
            findUse.Value = kind == FindKind.None ? default : new FindUse { Kind = kind, Began = NetworkManager.ServerTime.Time, For = patient != null ? patient.OwnerClientId : OwnerClientId };
        }

        // Host: a new round, a new floor or a new place. A button that is still down uses nothing there.
        private void ClearFindUseOnServer()
        {
            serverUseInput = false; useFinished = true;
            if (IsServer && IsSpawned) PublishFindUse(FindKind.None);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void TakeFindRpc(byte find, float yaw, float pitch, uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (find >= FindRules.MaxFinds || !MayTakeOnServer(yaw, pitch, stamp, epoch, rpcParams, out var view)) return;
            // The press that takes a find starts nothing else until E has been let go.
            if (RoomTestRun.Active != null && RoomTestRun.Active.TakeFindOnServer(this, find, view)) stoneFinished = true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void PutFindDownRpc(uint stamp, uint epoch, RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || !StoneAllowed || HandsAtFindOnServer || !AcceptPlayerInput(stamp, epoch)) return;
            if (RoomTestRun.Active != null) RoomTestRun.Active.PutFindDownOnServer(this);
        }

        // Host: this player hears a find.
        internal void HearFindOnServer(FindSound sound, Vector3 at)
        {
            if (IsServer && IsSpawned) FindSoundRpc((byte)sound, at, CurrentRunStamp);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void FindSoundRpc(byte sound, Vector3 at, uint stamp)
        {
            if (IsOwner && AcceptRunInput(stamp)) RoomTestRun.Active.PlayFind((FindSound)sound, at);
        }

        // Owner: a find under the look, when the look passes nearer to its middle than to a thing of the puzzle and to a gate key.
        private void AimAtFinds(RoomTestRun run, Ray view)
        {
            var board = run.Finds; int found = -1;
            float nearest = stoneAim.Key != 0 ? StoneSet.Off(view, run.GateKeys[stoneAim.Key - 1].At + Vector3.up * FloorGateSet.KeyLift) :
                stoneAim.Thing != StoneThing.None ? StoneSet.Off(run.Stones, stoneAim.Thing, stoneAim.Paper, view) : float.MaxValue;
            for (int find = 0; find < FindRules.Total; find++)
            {
                float distance = board.Lies(find) ? FindSet.Sees(board[find].At, view, transform.position, 0) : -1;
                if (distance < 0 || stoneAim.Knock != PipeMouth.None && distance >= stoneAim.Distance) continue;
                float off = StoneSet.Off(view, board[find].At + Vector3.up * FindSet.Lift);
                if (off < nearest) { nearest = off; found = find; }
            }
            if (found < 0) return;
            var kind = FindRules.KindOf(found); var held = run.FindOf(OwnerClientId);
            stoneAim = new StoneAim
            {
                Find = found + 1,
                Line = kind == held ? "You have one like this at your belt." : "Press E to take " + FindSet.NameOf(kind) +
                    (held == FindKind.None ? "" : ".\n" + char.ToUpperInvariant(FindSet.NameOf(held)[0]) + FindSet.NameOf(held).Substring(1) + " stays here"),
            };
        }

        // Owner, every frame: with a bandage at the belt, the injured friend who is nearest to the middle of the view.
        private void AimAtHurt(RoomTestRun run)
        {
            hurtFriend = null;
            if (!StoneAllowed || run.FindOf(OwnerClientId) != FindKind.Bandage) return;
            float nearest = float.MaxValue;
            foreach (var friend in run.PlayersShown)
            {
                if (friend == null || friend == this || !friend.IsSpawned || friend.UsingCctvStation || friend.Life.Condition != SurvivorCondition.Injured || run.AssignedRole(friend.OwnerClientId) != VoiceRole.Survivor ||
                    run.WinderOf(friend.OwnerClientId) != null || friend.FindInUse.Kind == FindKind.Bandage || !InFront(friend, lookYaw, 0)) continue;
                float off = Vector3.Angle(Quaternion.Euler(0, lookYaw, 0) * Vector3.forward, Vector3.Scale(friend.transform.position - transform.position, new Vector3(1, 0, 1)));
                if (off < nearest) { nearest = off; hurtFriend = friend; }
            }
        }

        // Owner, every frame.
        private void StepUsePress()
        {
            var mouse = Mouse.current;
            usePressed = usePress.Step(Application.isFocused && Cursor.lockState == CursorLockMode.Locked && !CodeWindowOpen && !CctvAllowed,
                mouse != null && mouse.leftButton.wasPressedThisFrame, mouse != null && mouse.leftButton.isPressed);
        }

        // Owner: with the button held the hands use the find, when they do nothing else at the start. While they do, E does nothing.
        private void ReadUseInput(ref ulong rescue, ref uint rescueEpoch, ref byte gate, ref ushort stone)
        {
            bool held = usePressed, uses = findUse.Value.Kind != FindKind.None;
#if UNITY_EDITOR || DEBUG
            held |= testUseKey.Down;
#endif
            bool begins = held && !useAsked;
            useAsked = held;
            if (!held) { useSpent = false; useLetGo = true; }
            if (uses) { if (!useTaken) { useTaken = true; useLetGo = !held; } }
            else if (useTaken) { useTaken = false; useSpent = held && !useLetGo; }
            var kind = StoneAllowed ? RoomTestRun.Active.FindOf(OwnerClientId) : FindKind.None;
            if (begins && !uses && kind != FindKind.StunGun)
            {
                bool busy = rescue != ulong.MaxValue || gate != 0 || stone != 0 || gateHold.Value.Gate != 0 || stoneHold.Value.Act != StoneAct.None;
                bool full = kind == FindKind.Drink && StaminaFraction >= 1;
                useFriend = kind == FindKind.Bandage ? hurtFriend : null; useFriendEpoch = useFriend != null ? useFriend.Life.Epoch : 0;
                bool heldArm = kind == FindKind.Bandage && RoomTestRun.Active.WinderOf(OwnerClientId) != null, whole = kind == FindKind.Bandage && useFriend == null && Life.Condition != SurvivorCondition.Injured;
                string noGate = kind == FindKind.Wedge ? WedgeRefused(out useGate) : null; useBegan = Time.timeAsDouble;
                useSpent = kind == FindKind.None || Cursed || busy || full || heldArm || whole || noGate != null;
                findNote = kind == FindKind.None ? null : Cursed ? "Your hand is cursed." : busy ? null : full ? "You are not out of breath.\nThe can stays shut" :
                    heldArm ? "A friend winds a bandage around your arm" : whole ? "You are not hurt, and no hurt friend is in front of you.\nThe bandage stays rolled up" : noGate;
                findNoteUntil = Time.timeAsDouble + FindNoteSeconds;
            }
#if UNITY_EDITOR || DEBUG
            if (testRawKey.Down)      // a changed client asks for everything
            {
                useSpent = true;
                rescue = testRawFriend != null ? testRawFriend.NetworkObjectId : ulong.MaxValue; rescueEpoch = testRawFriend != null ? testRawFriend.Life.Epoch : 0; stone = 0; gate = (byte)(UseKey | testRawGate + 1);
                return;
            }
#endif
            if (kind == FindKind.StunGun)
            {
                // StepGun has the button. The packets say that the gun is up, and after a shot they go on until the host has answered.
                useSpent = held;
                if (GunShown) { rescue = ulong.MaxValue; rescueEpoch = 0; stone = 0; gate = UseKey; }
                return;
            }
            if (!held || useSpent || kind == FindKind.None) return;
            if (kind == FindKind.Wedge)
            {
                // The hands wait while somebody else has the gate in theirs. When it takes no wedge any more, or is out of reach, this press is over.
                string over = uses || Time.timeAsDouble < useBegan + 0.5 || RoomTestRun.Active.GateLift(useGate) > 0 && !RoomTestRun.Active.GateOpen(useGate) ? null : WedgeRefused(useGate);
                if (over != null) { useSpent = true; findNote = over; findNoteUntil = Time.timeAsDouble + FindNoteSeconds; return; }
                rescue = ulong.MaxValue; rescueEpoch = 0; stone = 0; gate = (byte)(UseKey | useGate + 1);
                return;
            }
            // The packet names the friend whom the bandage is for.
            rescue = useFriend != null && useFriend.IsSpawned ? useFriend.NetworkObjectId : ulong.MaxValue; rescueEpoch = useFriendEpoch; stone = 0; gate = UseKey;
        }

        // Owner: the gate in view that takes the wedge, or why it does not.
        private string WedgeRefused(out int gate) => WedgeRefused(gate = aimedGate);
        private string WedgeRefused(int gate)
        {
            var run = RoomTestRun.Active;
            if (gate < 0) return "The wedge jams a closed gate.\nNo gate is before you";
            if (run.Gates.Locked(gate)) return "This gate is locked already";
            if (run.Gates.Broken(gate)) return "A broken gate holds no wedge";
            if (run.Finds.InGate(gate) >= 0) return "A wedge holds this gate already";
            if (run.GateLift(gate) > 0) return "The gate must be down for the wedge";
            return run.GateSet.WedgeInReach(gate, transform.position) ? null : "The place for the wedge is out of your reach";
        }

        // Owner: what the hands do with the find, or why they do not; null: nothing to say.
        private string FindLine()
        {
            var use = FindInUse;
            if (use.Kind == FindKind.Wedge)
            {
                int blow = 1;
                while (blow < GateRules.Blows && use.Seconds >= GateRules.BlowAt(blow)) blow++;
                return (use.Seconds < GateRules.BlowAt(1) - 0.2f ? "Pushing the wedge into the rail" : "Knocking it in: blow " + blow + " of " + GateRules.Blows) +
                    " | Keep holding\nEveryone within " + GateRules.HeardMetres + " m hears it";
            }
            if (useAsked && !useSpent && useGate >= 0 && RoomTestRun.Active.FindOf(OwnerClientId) == FindKind.Wedge && Time.timeAsDouble > useBegan + 0.5) return "Somebody has their hands on this gate.\nThe wedge has to wait";
            if (use.Kind == FindKind.StunGun) return gun.Up ? "Let go of the button: one shot, " + FindRules.ShotMetres + " m far\nE lowers the stun gun" : null;
            if (use.Kind == FindKind.Bandage && use.For != OwnerClientId)
                return "Winding the bandage around the arm of Player " + use.For + "\n" + Percent(use) + " | Stand still, both of you";
            if (use.Kind != FindKind.None) return (use.Kind == FindKind.Bandage ? "Winding the bandage around your arm" : "Drinking") + "\n" + Percent(use) + " | Keep holding the left mouse button";
            return null;
        }

        // Owner: news about the find for a moment, or with a bandage at the belt the hurt friend in view. It has a row of its own under the line for
        // E, so that neither hides the other.
        private string NoteLine() => FindNews ?? HurtLine();
        private string FindNews => findNote != null && Time.timeAsDouble < findNoteUntil && StoneAllowed ? findNote : null;
        private static Rect NoteRow(bool body) => new Rect(Screen.width * 0.5f - 190, body ? BodyPrompt.yMax + 4 : BodyPrompt.y, 380, 40);
        // Where the next line under those begins.
        internal float NextRow => NoteLine() != null ? NoteRow(NoRoomToStand).yMax + 4 : NoRoomToStand ? BodyPrompt.yMax + 4 : BodyPrompt.y;

        private string Percent(in FindInHands use) => Mathf.RoundToInt(Mathf.Clamp01(use.Seconds /
            (use.Kind == FindKind.Bandage ? FindRules.WindFor(use.For != OwnerClientId) : FindRules.DrinkSeconds)) * 100) + "%";

        // Owner: a friend winds a bandage around this survivor's arm; null: nobody does.
        private string TreatedLine()
        {
            var winder = RoomTestRun.Active.WinderOf(OwnerClientId);
            return winder == null || winder == this ? null : "\nPlayer " + winder.OwnerClientId + " winds a bandage around your arm.\nStand still: " +
                Mathf.RoundToInt(Mathf.Clamp01(winder.FindInUse.Seconds / FindRules.FriendBandageSeconds) * 100) + "%";
        }

        // Owner: with a bandage at the belt the look at an injured friend says so, when the hands are free.
        private string HurtLine() => hurtFriend == null || !hurtFriend.IsSpawned || Cursed || gateHold.Value.Gate != 0 || stoneHold.Value.Act != StoneAct.None || rescueBegan.Value >= 0 || HandsAtFind ? null :
            "Player " + hurtFriend.OwnerClientId + " is hurt.\nHold the left mouse button: wind the bandage around their arm";

        private bool DrawFindPrompt()
        {
            string line = FindLine();
            if (line != null) GUI.Box(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 28, 380, 50), line);
            return line != null;
        }
        private void DrawFindNote() { string line = NoteLine(); if (line != null) GUI.Box(NoteRow(NoRoomToStand), line); }

        // Owner: what hangs at the belt, among the round's lines.
        private void DrawFindState()
        {
            var kind = RoomTestRun.Active.FindOf(OwnerClientId);
            if (kind == FindKind.None) return;
            GUILayout.Label(BeltLine(kind, Life.Condition == SurvivorCondition.Injured, RoomTestRun.Active.Carried(OwnerClientId) == StoneThing.None));
        }
        // One row of the panel, which has little room in a small window.
        public static string BeltLine(FindKind kind, bool hurt, bool handsFree) => "Belt: " + FindSet.NameOf(kind).Substring(4) + " | " + (kind == FindKind.Drink ? "Left mouse: drink" :
            kind == FindKind.Wedge ? "Left mouse: jam a gate" : kind == FindKind.StunGun ? "Left mouse: aim, fire" : hurt ? "Left mouse: your arm" : "Heals an injury") + (handsFree ? " | G: drop" : "");

#if UNITY_EDITOR || DEBUG
        private TestKey testUseKey;
        // Test driver calls this each frame, like a held left mouse button.
        internal void HoldTestUse() { if (Debug.isDebugBuild && IsOwner && IsSpawned) testUseKey.Hold(); }
        internal void ReleaseTestUse() => testUseKey.Release();
        // Test driver: the held button of a changed client, whose own computer refuses nothing; for this friend, for the own arm, or with a wedge
        // at this gate.
        internal void HoldTestRawUse(LanPlayer friend = null, int gate = -1) { if (Debug.isDebugBuild && IsOwner && IsSpawned) { testRawFriend = friend; testRawGate = gate; testRawKey.Hold(); } }
        private TestKey testRawKey; private LanPlayer testRawFriend; private int testRawGate = -1;
        // Test driver: a press of E on a find that a changed client sends, and a press of G.
        internal void SendTestFindTake(int find, float yaw, float pitch)
        {
            if (Debug.isDebugBuild && IsOwner && IsSpawned) TakeFindRpc((byte)find, yaw, pitch, inputStamp, inputLifeEpoch);
        }
        internal void SendTestFindPut() { if (Debug.isDebugBuild && IsOwner && IsSpawned) PutFindDownRpc(inputStamp, inputLifeEpoch); }
        internal string TestFindLine => FindLine() ?? FindNews;
        internal string TestHurtLine => HurtLine();
        internal string TestTreatedLine => TreatedLine();
#endif
    }
}
