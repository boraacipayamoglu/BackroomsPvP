using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // What every computer knows of the gates: how high each one stands, in 255 steps, and which are latched open.
    public struct GateBoard : INetworkSerializable, IEquatable<GateBoard>
    {
        private ulong first, second, third;   // eight lifts each
        private uint open;

        public float Lift(int gate) => Step(gate) / 255f;
        public bool Open(int gate) => gate >= 0 && gate < GateRules.MaxGates && (open & (1u << gate)) != 0;

        private byte Step(int gate)
        {
            if (gate < 0 || gate >= GateRules.MaxGates) return 0;
            ulong word = gate < 8 ? first : gate < 16 ? second : third;
            return (byte)(word >> (gate % 8 * 8));
        }

        // A gate that is not down never reads as down, and only a gate at the top reads as at the top.
        public GateBoard With(int gate, float lift, bool latched)
        {
            var next = this;
            if (gate < 0 || gate >= GateRules.MaxGates) return next;
            ulong step = (ulong)Mathf.RoundToInt(Mathf.Clamp01(lift) * 255);
            if (lift > 0 && step == 0) step = 1;
            if (lift < 1 - 0.0001f && step == 255) step = 254;
            int shift = gate % 8 * 8;
            ulong mask = ~(0xFFul << shift);
            if (gate < 8) next.first = first & mask | step << shift;
            else if (gate < 16) next.second = second & mask | step << shift;
            else next.third = third & mask | step << shift;
            next.open = latched ? open | 1u << gate : open & ~(1u << gate);
            return next;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref first);
            serializer.SerializeValue(ref second);
            serializer.SerializeValue(ref third);
            serializer.SerializeValue(ref open);
        }

        public bool Equals(GateBoard other) => first == other.first && second == other.second && third == other.third && open == other.open;
    }

    // The iron-bar gates of the shown floor in a round (GateRules, decision 131). The host moves every gate in its physics
    // step and publishes one board; each computer moves its own bars from that board.
    public sealed partial class RoomTestRun
    {
        private const ulong NoHolder = ulong.MaxValue;
        private readonly NetworkVariable<GateBoard> gates = new NetworkVariable<GateBoard>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // Host only.
        private readonly GateMotion[] gateMotion = new GateMotion[GateRules.MaxGates];
        private readonly GateAction[] gateAction = new GateAction[GateRules.MaxGates];
        private readonly ulong[] gateHolder = new ulong[GateRules.MaxGates];
        // The monster that let this gate go before the latch. Its hand stays on the gate until the gate is down or stops
        // over a body, or someone takes the gate: until then it cannot attack or lunge (decision 132).
        private readonly ulong[] gateDropper = new ulong[GateRules.MaxGates];
        private readonly float[] gateHoldTime = new float[GateRules.MaxGates];
        private bool gatesUsed, gatesMoving;
        private readonly List<LanPlayer> gatePlayers = new List<LanPlayer>(4);
        private readonly List<int> gateWishes = new List<int>(4);
        private readonly List<CharacterController> gateBodies = new List<CharacterController>(4);
        // Every computer: where the bars it shows stand, and the set they were last shown on.
        private readonly float[] gateShown = new float[GateRules.MaxGates];
        private FloorGateSet shownGates;

        // The gates of the floor that shows, or null: today's Floor 1 and Floor 2 have none.
        // The set is looked over once for each layout that shows, not at every use.
        public FloorGateSet GateSet
        {
            get
            {
                var shown = Session != null && Session.Rooms != null ? Session.Rooms.ShownLayout : null;
                if (shown != gateSetLayout)
                {
                    gateSetLayout = shown;
                    gateSet = shown != null && shown.Gates != null && shown.Gates.IsValid ? shown.Gates : null;
                }
                return gateSet;
            }
        }
        private JourneyFloorLayout gateSetLayout;
        private FloorGateSet gateSet;
        public float GateLift(int gate) => gates.Value.Lift(gate);
        public bool GateOpen(int gate) => gates.Value.Open(gate);

        private void CreateGates()
        {
            shownGates = null;
            if (IsServer) ResetGatesOnServer();
        }

        private void DestroyGates()
        {
            if (shownGates != null) CloseBars(shownGates);
            shownGates = null;
        }

        private static void CloseBars(FloorGateSet set)
        {
            for (int i = 0; i < set.Count; i++) { set.Apply(i, 0); set.Show(i, 0); }
            Physics.SyncTransforms();
        }

        // A new round or a new floor: every gate is closed and nobody holds one.
        private void ResetGatesOnServer()
        {
            if (!IsServer) return;
            for (int i = 0; i < GateRules.MaxGates; i++)
            {
                gateMotion[i] = default; gateAction[i] = GateAction.None; gateHolder[i] = gateDropper[i] = NoHolder; gateHoldTime[i] = 0;
            }
            gatesUsed = gatesMoving = false;
            ClearGateHandsOnServer();
            gates.Value = default;
            var set = GateSet;
            if (set != null) CloseBars(set);
            shownGates = null;   // The next frame shows the bars at the board's places at once.
        }

        // The gate is down, stopped or taken: the monster that let it go has its hand back, unless it is the one that takes it.
        private void FreeGateDropperOnServer(int gate, int taker)
        {
            if (gateDropper[gate] == NoHolder) return;
            int dropper = GatePlayer(gateDropper[gate]);
            gateDropper[gate] = NoHolder;
            if (dropper >= 0 && dropper != taker) gatePlayers[dropper].EndGateFallOnServer(gate);
        }

        private void ClearGateHandsOnServer()
        {
            if (NetworkManager == null) return;
            foreach (var client in NetworkManager.ConnectedClients.Values)
                if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<LanPlayer>(out var player))
                    player.SetGateHoldOnServer(-1, GateAction.None, 0);
        }

        // One physics step of the host. A holder keeps its gate only while it still wishes it; a free gate that a player
        // wishes begins; a held gate steps; every other gate falls if it was let go, never onto a body in its opening.
        private void StepGatesOnServer(float dt)
        {
            var set = GateSet;
            if (set == null || !PvpRunning || !GameplayOpen || NetworkManager.ShutdownInProgress)
            {
                // The round is over: nobody holds a gate, and the next floor that shows gates shows them closed.
                if (gatesUsed && !NetworkManager.ShutdownInProgress) ResetGatesOnServer();
                return;
            }
            int count = set.Count;
            gatePlayers.Clear(); gateWishes.Clear();
            var clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
            {
                var player = clients[i].PlayerObject != null ? clients[i].PlayerObject.GetComponent<LanPlayer>() : null;
                if (player == null || !player.IsSpawned) continue;
                // The lowest client ID comes first, so it wins a gate that two players wish in the same step.
                int at = gatePlayers.Count;
                while (at > 0 && gatePlayers[at - 1].OwnerClientId > player.OwnerClientId) at--;
                gatePlayers.Insert(at, player);
            }
            bool busy = gatesMoving;
            for (int p = 0; p < gatePlayers.Count; p++)
            {
                int wish = gatePlayers[p].GateWishOnServer(set);
                if (wish < 0 || wish >= count) wish = -1;
                gateWishes.Add(wish);
                busy |= wish >= 0;
            }
            if (!busy) return;   // Nobody is at a gate and none moves: nothing to do in this step.
            for (int g = 0; g < count; g++)
            {
                if (gateAction[g] == GateAction.None) continue;
                int holder = GatePlayer(gateHolder[g]);
                if (holder >= 0 && gateWishes[holder] == g) continue;
                bool lifted = gateAction[g] == GateAction.Lift;
                gateMotion[g].LetGo(gateAction[g]);
                gateAction[g] = GateAction.None; gateHolder[g] = NoHolder;
                if (holder < 0) continue;
                // The monster's one hand goes down with a gate that falls.
                bool drop = lifted && gateMotion[g].Falling && IsMonster(gatePlayers[holder]);
                if (drop) gateDropper[g] = gatePlayers[holder].OwnerClientId;
                gatePlayers[holder].SetGateHoldOnServer(drop ? g : -1, drop ? GateAction.Fall : GateAction.None, 0);
            }
            for (int p = 0; p < gatePlayers.Count; p++)
            {
                int g = gateWishes[p];
                if (g < 0 || gateAction[g] != GateAction.None) continue;
                var action = gateMotion[g].Begin(IsMonster(gatePlayers[p]), out float holdTime);
                if (action == GateAction.None) continue;
                FreeGateDropperOnServer(g, p);
                gateAction[g] = action; gateHolder[g] = gatePlayers[p].OwnerClientId; gateHoldTime[g] = holdTime; gatesUsed = true;
            }
            bool moved = false, bodiesRead = false;
            gatesMoving = false;
            var board = gates.Value;
            for (int g = 0; g < count; g++)
            {
                if (gateAction[g] != GateAction.None)
                {
                    var holder = gatePlayers[GatePlayer(gateHolder[g])];
                    // A cursed hand lifts at half speed (Docs/StonePuzzlePlan.md, the curse).
                    bool slow = gateAction[g] == GateAction.Lift && holder.CursedOnServer;
                    bool done = gateMotion[g].Hold(gateAction[g], IsMonster(holder), ref gateHoldTime[g], slow ? dt * StoneRules.CursedLift : dt);
                    holder.SetGateHoldOnServer(g, gateAction[g], gateHoldTime[g], slow);
                    if (done)
                    {
                        holder.EndGateHoldOnServer();
                        gateAction[g] = GateAction.None; gateHolder[g] = NoHolder;
                    }
                }
                else if (gateMotion[g].Falling)
                {
                    if (!bodiesRead)
                    {
                        bodiesRead = true; gateBodies.Clear();
                        for (int p = 0; p < gatePlayers.Count; p++)
                            if (gatePlayers[p].TryGetComponent<CharacterController>(out var body) && body.enabled) gateBodies.Add(body);
                    }
                    gateMotion[g].Tick(set.RestOnBody(g, gateBodies), dt);
                    // Down, or stopped over a body: the hand that let it go is free.
                    if (!gateMotion[g].Falling || gateMotion[g].Speed == 0) FreeGateDropperOnServer(g, -1);
                }
                gatesMoving |= gateAction[g] != GateAction.None || gateMotion[g].Falling;
                float lift = gateMotion[g].Lift;
                if (Mathf.Abs(set.StopsLift(g) - GateRules.ClampLift(lift)) > 0.00001f) { set.Apply(g, lift); moved = true; }
                board = board.With(g, lift, gateMotion[g].Open);
            }
            if (moved) Physics.SyncTransforms();
            if (!board.Equals(gates.Value)) gates.Value = board;
        }

        private int GatePlayer(ulong client)
        {
            for (int p = 0; p < gatePlayers.Count; p++) if (gatePlayers[p].OwnerClientId == client) return p;
            return -1;
        }

        private bool IsMonster(LanPlayer player) => AssignedRole(player.OwnerClientId) == VoiceRole.Monster;

        // Every computer, every frame: the bars glide to where the host has the gate. A client also moves its own stops, so
        // that its own view line meets the bars where they are. A floor that has just come into view shows them at once.
        private void UpdateGateViews()
        {
            var set = IsSpawned ? GateSet : null;
            if (set == null) { shownGates = null; return; }
            bool fresh = set != shownGates;
            shownGates = set;
            float glide = 1 - Mathf.Exp(-40 * Time.deltaTime);
            bool moved = false;
            for (int g = 0; g < set.Count; g++)
            {
                float to = IsServer ? Mathf.Min(gateMotion[g].Lift, 1) : gates.Value.Lift(g);
                float now = fresh || Mathf.Abs(gateShown[g] - to) < 0.0005f ? to : Mathf.Lerp(gateShown[g], to, glide);
                gateShown[g] = now;
                if (Mathf.Abs(set.BarsLift(g) - now) > 0.00001f) set.Show(g, now);
                if (!IsServer && Mathf.Abs(set.StopsLift(g) - now) > 0.00001f) { set.Apply(g, now); moved = true; }
            }
            if (moved) Physics.SyncTransforms();
        }
    }
}
