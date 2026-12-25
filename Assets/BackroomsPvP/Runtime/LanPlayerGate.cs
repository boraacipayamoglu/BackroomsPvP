using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    // What a player's own computer knows of the gate in the hands: which gate, what the hands do there, and when it began.
    public struct GateHoldState : INetworkSerializable, IEquatable<GateHoldState>
    {
        public byte Gate;        // the gate's number plus one; 0: none
        public GateAction Action;
        public double Began;     // server time at which the action would have begun from nothing
        public bool Slow;        // a cursed hand: the seconds count at StoneRules.CursedLift

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Gate);
            serializer.SerializeValue(ref Action);
            serializer.SerializeValue(ref Began);
            serializer.SerializeValue(ref Slow);
        }

        public bool Equals(GateHoldState other) => Gate == other.Gate && Action == other.Action && Began == other.Began && Slow == other.Slow;
    }

    // A player at an iron-bar gate (GateRules, decisions 131 and 136). The player's computer says only which gate E is held on.
    // The host checks reach and aim every physics step, moves the gate (RoomGates.cs) and tells the player what the hands do.
    public sealed partial class LanPlayer
    {
        private int aimedGate = -1;          // owner: the gate that E would take
        private bool gateTaken, gateLetGo, gateSpent;   // owner: the host took a gate on this press of E; E was let go since; the host ended it with E still down
        private float gateDip;               // owner: how far the eye is down at the lower bar; 0 standing
        private byte serverGateInput;        // host: the gate in the latest input, plus one
        private bool serverGateUse;          // host: it is the left mouse button that is held there, with a wedge, and not E
        private bool gateFinished;           // host: a lift or tug has finished; E must be let go before the next
        private int serverGate = -1;         // host: the gate in the hands
        private GateAction serverGateAction;
        private bool serverGateSlow;
        private readonly NetworkVariable<GateHoldState> gateHold = new NetworkVariable<GateHoldState>(default,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);

        // Host only: the gate this player has the hands at, or -1.
        internal int HoldingGate => serverGate;
        // Host: hands that pull, turn a key or punch: no sprint, and only slow steps.
        private bool WorkingAtGateOnServer => serverGateAction == GateAction.Lift || serverGateAction == GateAction.Unlock || serverGateAction == GateAction.Break ||
            serverGateAction == GateAction.WedgeIn || serverGateAction == GateAction.WedgeOut || serverGateAction == GateAction.WedgeBreak;
        internal bool WedgesOnServer => serverGateUse;

        // Free survivors and the monster use gates, in a round.
        private bool GateAllowed
        {
            get
            {
                var run = RoomTestRun.Active;
                return GameplayAllowed && Life.IsFree && !UsingCctvStation && run != null && run.PvpRunning &&
                    run.AssignedRole(OwnerClientId) != VoiceRole.Unknown;
            }
        }

        private void SetGateInput(byte gate, bool use)
        {
            // Another button is another press.
            if (gate == 0 || use != serverGateUse) gateFinished = false;
            serverGateInput = gate; serverGateUse = use && gate != 0;
        }

        // Host, every physics step: the gate this player holds E on and can hold, or -1. Position, eye and view are the
        // host's own.
        internal int GateWishOnServer(FloorGateSet set)
        {
            if (!IsServer || !IsSpawned || set == null || serverGateInput == 0 || gateFinished || !GateAllowed || !controller.enabled ||
                Time.realtimeSinceStartupAsDouble - lastServerInput > InputTimeout || MonsterStopped || lunge.Busy || UsingFindOnServer) return -1;
            int gate = serverGateInput - 1;
            Vector3 eye = PhysicalEye, look = Quaternion.Euler(flashlightPitch.Value, serverYaw, 0) * Vector3.forward;
            float distance = set.HoldDistance(gate, transform.position, eye, look);
            return distance >= 0 && set.Clear(gate, eye, look, distance, gate == serverGate && serverGateAction != GateAction.Fall) ? gate : -1;
        }

        // Host: the gate is in this player's hands (or no longer: gate -1).
        // slow: a cursed hand lifts or turns a key; the player's own computer counts the seconds as slowly as the host does.
        internal void SetGateHoldOnServer(int gate, GateAction action, float holdTime, bool slow = false)
        {
            if (!IsServer || !IsSpawned) return;
            if (gate < 0 || action == GateAction.None) { gate = -1; action = GateAction.None; slow = false; }
            if (gate == serverGate && action == serverGateAction && slow == serverGateSlow) return;
            serverGate = gate; serverGateAction = action; serverGateSlow = slow;
            gateHold.Value = gate < 0 ? default : new GateHoldState
            { Gate = (byte)(gate + 1), Action = action, Slow = slow, Began = NetworkManager.ServerTime.Time - holdTime / (slow ? StoneRules.CursedLift : 1) };
            // Everyone sees the wedge go in.
            bool wedges = action == GateAction.WedgeIn;
            if (wedges != (findUse.Value.Kind == FindKind.Wedge)) findUse.Value = wedges ? new FindUse { Kind = FindKind.Wedge, Began = NetworkManager.ServerTime.Time - holdTime, For = (ulong)gate, Find = (byte)Mathf.Max(0, HandFindOnServer(RoomTestRun.Active)) } : default;
        }

        // Host: the lift or the tug is done. The hands are free; E starts nothing until it has been let go.
        internal void EndGateHoldOnServer()
        {
            SetGateHoldOnServer(-1, GateAction.None, 0);
            gateFinished = true;
        }

        // Host: the gate this monster let go is down, stopped or taken.
        internal void EndGateFallOnServer(int gate)
        {
            if (serverGate == gate && serverGateAction == GateAction.Fall) SetGateHoldOnServer(-1, GateAction.None, 0);
        }

        // Host: a new round, a new floor or a new place.
        private void ClearGateOnServer()
        {
            serverGateInput = 0; gateFinished = serverGateUse = false;
            SetGateHoldOnServer(-1, GateAction.None, 0);
        }

        // Owner: the gate that this player's hands work at, or -1. A gate that falls with the monster's hand on it is free.
        private int GateAtHand => gateHold.Value.Action == GateAction.None || gateHold.Value.Action == GateAction.Fall ? -1 : gateHold.Value.Gate - 1;

        // Owner: the gate that E would take, when nothing else in view uses E. Hands at a gate stay at that one.
        private void UpdateGateAim()
        {
            aimedGate = -1;
            var run = RoomTestRun.Active;
            var set = run != null ? run.GateSet : null;
            if (!IsOwner || set == null || !GateAllowed || CodeWindowOpen || LocalCamera == null || !LocalCamera.enabled || HandsAtFind && findUse.Value.Kind != FindKind.Wedge) return;
            int gate = GateAtHand; bool held = gate >= 0;
            if (!held && (lookedAtSwitch != null || lookedAtTerminal != null || lookedAtStation != null || lookedAtDefense != null || securityPrompt != null ||
                lookedAtPrisoner != null && lookedAtPrisoner.Life.Condition == SurvivorCondition.Imprisoned || stoneAim.Line != null)) return;
            Vector3 eye = PhysicalEye, look = Quaternion.Euler(lookPitch, lookYaw, 0) * Vector3.forward;
            if (!held) gate = set.Aimed(transform.position, eye, look);
            float distance = gate >= 0 ? set.HoldDistance(gate, transform.position, eye, look) : -1;
            if (distance >= 0 && set.Clear(gate, eye, look, distance, held)) aimedGate = gate;
        }

        private byte ReadGateInput(ulong rescue)
        {
            bool held = Application.isFocused && Cursor.lockState == CursorLockMode.Locked &&
                Keyboard.current != null && Keyboard.current.eKey.isPressed;
#if UNITY_EDITOR || DEBUG
            bool test = testGateKey.Down;
            held |= test;
#endif
            int gate = held && rescue == ulong.MaxValue && !StoneUsesE ? aimedGate : -1;
#if UNITY_EDITOR || DEBUG
            if (test && testGate != TestGateInView) gate = testGate;
#endif
            // One press of E is one lift or one tug. When the host has ended it with E still down, E starts nothing until it
            // has been let go: a look away and back must not pull down the gate that was just latched.
            if (!held) { gateSpent = false; gateLetGo = true; }
            if (gateHold.Value.Gate != 0) { if (!gateTaken) { gateTaken = true; gateLetGo = !held; } }
            else if (gateTaken) { gateTaken = false; gateSpent = held && (gateSpent || !gateLetGo); }
            // An E that goes down while the wedge goes in must not pull it out again at once.
            if (held && gateHold.Value.Action == GateAction.WedgeIn) gateSpent = true;
            // The press that finished an act at the stone puzzle or took a thing lifts no gate either.
            if (gateSpent || stoneSpent) gate = -1;
            return GateAllowed && gate >= 0 && gate < GateRules.MaxGates ? (byte)(gate + 1) : (byte)0;
        }

        // Owner: how long the hands have been at the gate, by the host's clock.
        private float GateHoldSeconds => gateHold.Value.Gate == 0 ? 0 :
            Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - gateHold.Value.Began)) * (gateHold.Value.Slow ? StoneRules.CursedLift : 1);

        // Owner: the gate that this player turns a key at or punches, or -1, and for how long (GateView.cs shows the hands).
        internal (int Gate, GateAction Action, float Seconds) GateHands => (gateHold.Value.Gate - 1, gateHold.Value.Action, GateHoldSeconds);

        // Owner, every frame: the eye goes down to the lower bar with a lift and comes up with the legs. Only the picture:
        // the body and the host's eye stay as they are.
        private float StepGateDip()
        {
            var shape = GateRules.For(CanAttack);
            float target = gateHold.Value.Action == GateAction.Lift ? GateRules.EyeAt(shape, GateHoldSeconds) - GateRules.StandEye : 0;
            gateDip = Mathf.MoveTowards(gateDip, target, GateRules.EyeSpeed(shape) * Time.deltaTime);
            return gateDip;
        }

        private void DrawGatePrompt()
        {
            string line = GateLine();
            if (line != null) GUI.Box(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f + 28, 380, 50), line);
        }

        // Owner: what the hands do at a gate, or what E would do at the one in view; null: nothing.
        private string GateLine()
        {
            var run = RoomTestRun.Active;
            if (run == null || run.GateSet == null || !GateAllowed) return null;
            var hold = gateHold.Value;
            bool monster = CanAttack;
            if (hold.Action == GateAction.Lift)
            {
                var shape = GateRules.For(monster);
                float t = GateHoldSeconds;
                return (t < shape.Grab ? "Grabbing the lower bar" : monster ? "Lifting it with one hand" : "Pulling the gate up") + "\n" +
                    Mathf.RoundToInt(Mathf.Clamp01(t / shape.Latch) * 100) + "% | Keep holding E; let go and it falls";
            }
            if (hold.Action == GateAction.Low) return "Holding it low: duck under.\nLet go of crouch and you pull it on to the latch";
            if (hold.Action == GateAction.Tug) return "Tugging the latch free";
            if (hold.Action == GateAction.Fall) return "The gate falls with your hand on it.\nNo attack or lunge until it is down";
            if (hold.Action == GateAction.Unlock)
                return "Turning the key in the lock\n" + Mathf.RoundToInt(Mathf.Clamp01(GateHoldSeconds / GateRules.UnlockSeconds) * 100) + "% | Keep holding E";
            if (hold.Action == GateAction.Break)
            {
                int punch = 1; float t = GateHoldSeconds;
                while (punch < GateRules.Punches && t >= GateRules.PunchAt(punch)) punch++;
                return (t >= GateRules.PunchAt(GateRules.Punches) ? "The bars give way" : "Punch " + punch + " of " + GateRules.Punches) +
                    " | Keep holding E\nEveryone within " + GateRules.BreakHeardMetres + " m hears it";
            }
            if (hold.Action == GateAction.WedgeIn) return null;       // FindLine says it
            if (hold.Action == GateAction.WedgeOut)
                return "Pulling the wedge out\n" + Mathf.RoundToInt(Mathf.Clamp01(GateHoldSeconds / GateRules.WedgeOutSeconds) * 100) + "% | Keep holding E";
            if (hold.Action == GateAction.WedgeBreak)
            {
                float t = GateHoldSeconds; int punch = 1;
                while (punch < GateRules.Punches && t >= GateRules.PunchAt(punch)) punch++;
                return (t >= GateRules.PunchAt(GateRules.Punches) ? "The wedge gives way" : "Punch " + punch + " of " + GateRules.Punches) +
                    " | Keep holding E\nEveryone within " + GateRules.BreakHeardMetres + " m hears it";
            }
            if (aimedGate < 0) return null;
            if (run.Gates.Broken(aimedGate)) return "A broken gate. It stays open.";
            if (run.Finds.InGate(aimedGate) >= 0)
                return "A wedge holds this gate.\n" + (monster ? "Hold E: punch it out" : run.GateSet.WedgeInReach(aimedGate, transform.position) ? "Hold E: pull it out" : "It is out of your reach");
            if (run.Gates.Locked(aimedGate))
                return "A locked gate.\n" + (monster ? "Hold E: punch it open" : run.GateKeysOf(OwnerClientId) == 0 ? "It needs a gate key" :
                    run.GateSet.LockInReach(aimedGate, transform.position) ? "Hold E: turn a gate key in the lock" : "Its lock box is out of your reach");
            if (run.GateOpen(aimedGate))
                return monster ? "An open gate. The monster cannot pull it down." : "An open gate, latched.\nHold E: tug the latch free; it falls by its weight";
            if (!monster && !Cursed && run.HasFind(OwnerClientId, FindKind.Wedge) && run.GateLift(aimedGate) <= 0)
                return "A heavy gate. Hold E: pull it up.\n" + (ChosenKind != FindKind.Wedge ? "Wheel or Q: take the wedge into your hand" :
                    run.GateSet.WedgeInReach(aimedGate, transform.position) ? "Hold the left mouse button: wedge it" : "The place for the wedge is out of your reach");
            return monster ? "A gate.\nHold E: lift it with one hand" :
                "A heavy gate. Hold E: grab it and pull it up.\nCrouched, you hold it low to duck under";
        }

#if UNITY_EDITOR || DEBUG
        private int testGate = -1;
        private TestKey testGateKey;
        public const int TestGateInView = -2;
        // Test driver calls this each frame, like a held E on that gate (-1: E held with no gate in view; TestGateInView: on the one
        // that this computer's own aim finds); the host still checks reach and aim.
        public void HoldTestGate(int gate)
        {
            if (!Debug.isDebugBuild || !IsOwner || !IsSpawned) return;
            testGate = gate; testGateKey.Hold();
        }
        // Owner: what this player's own computer knows of the gate in the hands, and where its eye is.
        internal (int Gate, GateAction Action, float Seconds, float Dip) TestGateHold =>
            (gateHold.Value.Gate - 1, gateHold.Value.Action, GateHoldSeconds, gateDip);
        internal int TestAimedGate => aimedGate;
        // Owner: the line on the screen at a gate, or null.
        internal string TestGateLine => GateLine();
#endif
    }
}
