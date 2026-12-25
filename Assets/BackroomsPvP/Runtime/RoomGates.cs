using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // What every computer knows of the gates: how high each one stands (a locked one: how far its key is turned), in 255
    // steps, which are latched open, locked or broken, how far the monster's punches have bent their bars, and on which side
    // the bars bow and the last key went in.
    public struct GateBoard : INetworkSerializable, IEquatable<GateBoard>
    {
        private ulong first, second, third, fourth;   // eight gates each
        private ulong bends;                          // two bits a gate
        private uint open, locked, broken, keyBehind, bowsBehind;

        public float Lift(int gate) => Locked(gate) ? 0 : Step(gate) / 255f;
        public float Turned(int gate) => Locked(gate) ? Step(gate) / 255f : 0;
        public bool Open(int gate) => Has(open, gate);
        public bool Locked(int gate) => Has(locked, gate);
        public bool Broken(int gate) => Has(broken, gate);
        public int Bend(int gate) => IsGate(gate) ? (int)(bends >> gate * 2 & 3) : 0;
        public bool BowsToFront(int gate) => !Has(bowsBehind, gate);
        public bool KeyInFront(int gate) => !Has(keyBehind, gate);

        private static bool IsGate(int gate) => gate >= 0 && gate < GateRules.MaxGates;
        private static bool Has(uint bits, int gate) => IsGate(gate) && (bits & 1u << gate) != 0;
        private static uint Mark(uint bits, int gate, bool on) => on ? bits | 1u << gate : bits & ~(1u << gate);

        private byte Step(int gate)
        {
            if (!IsGate(gate)) return 0;
            ulong word = gate < 8 ? first : gate < 16 ? second : gate < 24 ? third : fourth;
            return (byte)(word >> (gate % 8 * 8));
        }

        // turned: how far the key in the lock is turned, from 0 to 1. A gate that is not down never reads as down, and only a
        // gate at the top reads as at the top.
        public GateBoard With(int gate, in GateMotion motion, float turned = 0)
        {
            var next = this;
            if (!IsGate(gate)) return next;
            float high = motion.Locked ? turned : motion.Lift;
            ulong step = (ulong)Mathf.RoundToInt(Mathf.Clamp01(high) * 255);
            if (high > 0 && step == 0) step = 1;
            if (high < 1 - 0.0001f && step == 255) step = 254;
            int shift = gate % 8 * 8;
            ulong mask = ~(0xFFul << shift);
            if (gate < 8) next.first = first & mask | step << shift;
            else if (gate < 16) next.second = second & mask | step << shift;
            else if (gate < 24) next.third = third & mask | step << shift;
            else next.fourth = fourth & mask | step << shift;
            next.bends = bends & ~(3ul << gate * 2) | (ulong)Math.Min(motion.Punches, (byte)3) << gate * 2;
            next.open = Mark(open, gate, motion.Open);
            next.locked = Mark(locked, gate, motion.Locked);
            next.broken = Mark(broken, gate, motion.Broken);
            return next;
        }

        // The side on which the key goes into the lock, and the side to which the bars bow.
        public GateBoard WithKey(int gate, bool front) { var next = this; if (IsGate(gate)) next.keyBehind = Mark(keyBehind, gate, !front); return next; }
        public GateBoard WithBow(int gate, bool front) { var next = this; if (IsGate(gate)) next.bowsBehind = Mark(bowsBehind, gate, !front); return next; }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref first); serializer.SerializeValue(ref second); serializer.SerializeValue(ref third); serializer.SerializeValue(ref fourth);
            serializer.SerializeValue(ref bends); serializer.SerializeValue(ref open); serializer.SerializeValue(ref locked); serializer.SerializeValue(ref broken);
            serializer.SerializeValue(ref keyBehind); serializer.SerializeValue(ref bowsBehind);
        }

        public bool Equals(GateBoard o) => first == o.first && second == o.second && third == o.third && fourth == o.fourth && bends == o.bends &&
            open == o.open && locked == o.locked && broken == o.broken && keyBehind == o.keyBehind && bowsBehind == o.bowsBehind;
    }

    // The iron-bar gates of the shown floor in a round (GateRules, decisions 131 and 136). The host moves every gate in its
    // physics step and publishes one board; each computer moves its own bars from that board. RoomGateKeys.cs holds the keys
    // and RoomGateSounds.cs what one hears; GateView.cs draws the locks, the keys and the hands at them.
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
        private readonly int[] gateLook = new int[GateRules.MaxGates];         // how its bars are bent, and to which side
        private readonly byte[] gateWedgeLook = new byte[GateRules.MaxGates];  // the punches in the wedge that holds it
        private readonly float[] gateShake = new float[GateRules.MaxGates];    // the seconds that a punch still shakes its bars
        private FloorGateSet shownGates;
        private GateView gateView;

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
        public GateBoard Gates => gates.Value;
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
            ShowGateSet(null);
        }

        private void ShowGateSet(FloorGateSet set)
        {
            shownGates = set;
            if (gateView != null) gateView.Dispose();
            gateView = set != null && set.Keys.Length > 0 && StoneSetShown != null ? new GateView(set, StoneSetShown) : null;
        }

        private static void CloseBars(FloorGateSet set)
        {
            for (int i = 0; i < set.Count; i++) { set.Apply(i, 0); set.Show(i, 0); }
            Physics.SyncTransforms();
        }

        // A new round or a new floor: every gate is closed, the locked ones are locked, and nobody holds one.
        private void ResetGatesOnServer()
        {
            if (!IsServer) return;
            for (int i = 0; i < GateRules.MaxGates; i++)
            {
                gateMotion[i] = default; gateAction[i] = GateAction.None; gateHolder[i] = gateDropper[i] = NoHolder; gateHoldTime[i] = 0;
            }
            gatesUsed = gatesMoving = false;
            ClearGateHandsOnServer();
            var set = GateSet; var board = default(GateBoard);
            for (int g = 0; set != null && g < set.Count; g++) { gateMotion[g].Locked = set.Gates[g].Locked; board = board.With(g, gateMotion[g]); }
            gates.Value = board;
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

        // One physics step of the host. A holder keeps its gate only while it still wishes it, and a key in the lock only while
        // the hand reaches it; a free gate that a player wishes begins; a held gate steps; every other gate falls if it was let
        // go, never onto a body in its opening.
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
                // Of two players who wish a free gate in the same step the monster gets it, so that survivors who take turns do not keep it out
                // (decision 137); then the lowest client ID.
                int at = gatePlayers.Count; bool monster = IsMonster(player);
                while (at > 0 && !IsMonster(gatePlayers[at - 1]) && (monster || gatePlayers[at - 1].OwnerClientId > player.OwnerClientId)) at--;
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
            var board = gates.Value;
            for (int g = 0; g < count; g++)
            {
                if (gateAction[g] == GateAction.None) continue;
                int holder = GatePlayer(gateHolder[g]);
                bool turns = gateAction[g] == GateAction.Unlock;
                if (holder >= 0 && gateWishes[holder] == g && WedgeWorkGoesOn(set, g, gatePlayers[holder]) &&
                    (!turns || gateKeys.Value.Find(gateHolder[g], g + 1) >= 0 && set.LockInReach(g, gatePlayers[holder].transform.position))) continue;
                if (turns) TakeKeyOutOnServer(gateHolder[g], g);
                bool lifted = gateAction[g] == GateAction.Lift, wedges = gateAction[g] == GateAction.WedgeIn;
                gateMotion[g].LetGo(gateAction[g]);
                gateAction[g] = GateAction.None; gateHolder[g] = NoHolder;
                if (holder < 0) continue;
                // The monster's one hand goes down with a gate that falls.
                bool drop = lifted && gateMotion[g].Falling && IsMonster(gatePlayers[holder]);
                if (drop) gateDropper[g] = gatePlayers[holder].OwnerClientId;
                gatePlayers[holder].SetGateHoldOnServer(drop ? g : -1, drop ? GateAction.Fall : GateAction.None, 0);
                // A press that stopped knocking a wedge in is over until the button is up, like every use of a find.
                if (wedges && gatePlayers[holder].WedgesOnServer) gatePlayers[holder].EndGateHoldOnServer();
            }
            for (int p = 0; p < gatePlayers.Count; p++)
            {
                int g = gateWishes[p];
                if (g < 0) continue;
                ulong client = gatePlayers[p].OwnerClientId; var feet = gatePlayers[p].transform.position; bool monster = IsMonster(gatePlayers[p]);
                // The monster's hand takes over a gate that a crouched survivor holds low (decision 136): one who sits behind such a
                // gate would otherwise be out of its reach for good.
                if (monster && !gatePlayers[p].WedgesOnServer && gateAction[g] == GateAction.Low)
                {
                    gatePlayers[GatePlayer(gateHolder[g])].EndGateHoldOnServer();
                    gateAction[g] = GateAction.None; gateHolder[g] = NoHolder;
                }
                if (gateAction[g] != GateAction.None) continue;
                float holdTime = 0; GateAction action;
                if (gatePlayers[p].WedgesOnServer) action = !monster && MayWedge(set, g, gatePlayers[p]) ? gateMotion[g].BeginWedge() : GateAction.None;
                else if (gateMotion[g].Wedged && !monster && !set.WedgeInReach(g, feet)) action = GateAction.None;
                else action = gateMotion[g].Begin(monster, !monster && gateKeys.Value.Find(client, 0) >= 0 && set.LockInReach(g, feet), out holdTime, gatePlayers[p].Crouched);
                if (action == GateAction.None) continue;
                FreeGateDropperOnServer(g, p);
                gateAction[g] = action; gateHolder[g] = client; gateHoldTime[g] = holdTime; gatesUsed = true;
                if (action != GateAction.Unlock) continue;
                PutKeyInLockOnServer(client, g);
                board = board.WithKey(g, set.InFront(g, feet));
            }
            bool moved = false, bodiesRead = false;
            gatesMoving = false;
            for (int g = 0; g < count; g++)
            {
                if (gateAction[g] != GateAction.None)
                {
                    var holder = gatePlayers[GatePlayer(gateHolder[g])];
                    var action = gateAction[g]; bool monster = IsMonster(holder); int punches = gateMotion[g].Punches, blows = gateMotion[g].WedgeBlows, hits = gateMotion[g].WedgeHits;
                    // A cursed hand lifts and turns a key at half speed (Docs/StonePuzzlePlan.md, the curse). It holds a gate low like any
                    // other, and it is a slow hand all the time, so that the pull goes on slowly from there.
                    bool slow = (action == GateAction.Lift || action == GateAction.Low || action == GateAction.Unlock || action == GateAction.WedgeOut) && holder.CursedOnServer;
                    bool done = gateMotion[g].Hold(ref gateAction[g], monster, ref gateHoldTime[g], slow ? dt * StoneRules.CursedLift : dt, holder.Crouched);
                    if (gateMotion[g].Punches > punches)
                    {
                        // The bars bow away from the first punch; the next ones bend them on.
                        if (punches == 0) board = board.WithBow(g, !set.InFront(g, holder.transform.position));
                        SoundGateOnServer(set, g, GateSound.Punch);
                    }
                    if (action == GateAction.WedgeIn && gateMotion[g].WedgeBlows > blows) SoundGateOnServer(set, g, GateSound.Blow);
                    if (action == GateAction.WedgeBreak && gateMotion[g].WedgeHits > hits) { HitWedgeOnServer(g, gateMotion[g].WedgeHits, false); SoundGateOnServer(set, g, GateSound.Punch); }
                    if (done && action == GateAction.WedgeIn) WedgeGateOnServer(holder, g, set.InFront(g, holder.transform.position));
                    if (done && action == GateAction.WedgeOut) UnwedgeGateOnServer(holder, g);
                    if (done && action == GateAction.WedgeBreak)
                    {
                        // The wedge is in splinters, and the same hold of E goes on into the lift, as after a lock.
                        HitWedgeOnServer(g, 0, true);
                        SoundGateOnServer(set, g, GateSound.Splinter);
                        gateAction[g] = gateMotion[g].Begin(true, false, out gateHoldTime[g]);
                        done = false;
                    }
                    if (done && action == GateAction.Unlock)
                    {
                        // The lock box falls off with the key in it, and the same hold of E goes on into the lift. There is no free
                        // step in between: nobody else gets the gate now.
                        UseKeyOnServer(gateHolder[g], g);
                        SoundGateOnServer(set, g, GateSound.Lock);
                        gateAction[g] = gateMotion[g].Begin(false, false, out gateHoldTime[g]);
                        done = false;
                    }
                    holder.SetGateHoldOnServer(g, gateAction[g], gateHoldTime[g], slow);
                    if (done)
                    {
                        // Survivors are loud at a gate, and the monster's one-handed lift is quiet (decision 136).
                        if (action == GateAction.Lift && !monster) SoundGateOnServer(set, g, GateSound.Latch);
                        if (action == GateAction.Break) { set.Apply(g, 0, true); moved = true; SoundGateOnServer(set, g, GateSound.Break); }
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
                    if (gateMotion[g].Banged) SoundGateOnServer(set, g, GateSound.Shut);
                }
                gatesMoving |= gateAction[g] != GateAction.None || gateMotion[g].Falling;
                float lift = gateMotion[g].Lift;
                if (Mathf.Abs(set.StopsLift(g) - GateRules.ClampLift(lift)) > 0.00001f) { set.Apply(g, lift, gateMotion[g].Broken); moved = true; }
                board = board.With(g, gateMotion[g], gateAction[g] == GateAction.Unlock ? gateHoldTime[g] / GateRules.UnlockSeconds : 0);
            }
            if (moved) Physics.SyncTransforms();
            if (!board.Equals(gates.Value)) gates.Value = board;
        }

        // Host: a survivor with a wedge in the hand, whose hand is not cursed and reaches the rail.
        private bool MayWedge(FloorGateSet set, int gate, LanPlayer player) =>
            FindRules.KindOf(player.HandFindOnServer(this)) == FindKind.Wedge && !player.CursedOnServer && set.WedgeInReach(gate, player.transform.position);

        // Host: each work at a gate goes on only with its own button: the left mouse button knocks the wedge in, E does everything else.
        private bool WedgeWorkGoesOn(FloorGateSet set, int gate, LanPlayer player)
        {
            var action = gateAction[gate];
            if (player.WedgesOnServer != (action == GateAction.WedgeIn)) return false;
            return action == GateAction.WedgeIn ? MayWedge(set, gate, player) : action != GateAction.WedgeOut || set.WedgeInReach(gate, player.transform.position);
        }

#if UNITY_EDITOR || DEBUG
        internal GateView TestGateView => gateView;
        // Test driver: the host has this gate stand open, or down.
        internal void SetTestGateOpen(int gate, bool open)
        {
            if (!Debug.isDebugBuild || !IsServer || GateSet == null) return;
            gateMotion[gate] = new GateMotion { Lift = open ? 1 : 0, Open = open };
            GateSet.Apply(gate, gateMotion[gate].Lift, false); Physics.SyncTransforms(); gatesUsed = true;
            gates.Value = gates.Value.With(gate, gateMotion[gate]);
        }
#endif

        private int GatePlayer(ulong client)
        {
            for (int p = 0; p < gatePlayers.Count; p++) if (gatePlayers[p].OwnerClientId == client) return p;
            return -1;
        }

        private bool IsMonster(LanPlayer player) => AssignedRole(player.OwnerClientId) == VoiceRole.Monster;

        // Every computer, every frame: the bars glide to where the host has the gate, bend at a punch and tremble from it. A
        // client also moves its own stops, so that its own view line meets the bars where they are. A floor that has just come
        // into view shows every gate at once, as the board has it.
        private void UpdateGateViews()
        {
            var set = IsSpawned ? GateSet : null;
            if (set == null) { if (shownGates != null || gateView != null) ShowGateSet(null); return; }
            bool fresh = set != shownGates;
            if (fresh) ShowGateSet(set);
            var board = gates.Value;
            float glide = 1 - Mathf.Exp(-40 * Time.deltaTime);
            bool moved = false;
            for (int g = 0; g < set.Count; g++)
            {
                float to = IsServer ? Mathf.Min(gateMotion[g].Lift, 1) : board.Lift(g);
                float now = fresh || Mathf.Abs(gateShown[g] - to) < 0.0005f ? to : Mathf.Lerp(gateShown[g], to, glide);
                gateShown[g] = now;
                int bend = board.Bend(g), look = bend | (board.Broken(g) ? 4 : 0) | (board.BowsToFront(g) ? 8 : 0);
                bool changed = fresh || look != gateLook[g];
                int wedge = finds.Value.InGate(g); byte hits = wedge >= 0 ? finds.Value[wedge].Hits : (byte)0;
                if (fresh) gateShake[g] = 0; else if (bend > (gateLook[g] & 3) || hits > gateWedgeLook[g]) gateShake[g] = GateRules.ShakeSeconds;
                gateWedgeLook[g] = hits;
                gateLook[g] = look;
                bool shakes = gateShake[g] > 0;
                if (shakes) gateShake[g] = Mathf.Max(0, gateShake[g] - Time.deltaTime);
                if (changed || shakes || Mathf.Abs(set.BarsLift(g) - now) > 0.00001f)
                    set.Show(g, now, bend, board.Broken(g), board.BowsToFront(g), GateTremble(gateShake[g]));
                if (!IsServer && (changed || Mathf.Abs(set.StopsLift(g) - now) > 0.00001f)) { set.Apply(g, now, board.Broken(g)); moved = true; }
            }
            if (moved) Physics.SyncTransforms();
        }

        // The bars tremble from a punch, less and less. left: the seconds until they are still.
        private static Vector3 GateTremble(float left)
        {
            float far = GateRules.ShakeMetres * left / GateRules.ShakeSeconds;
            return new Vector3(Mathf.Sin(97 * left) * far, Mathf.Sin(131 * left + 1) * far / 2, Mathf.Sin(61 * left + 2) * far / 2);
        }
    }
}
