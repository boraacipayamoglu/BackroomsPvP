using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public enum FindState : byte { Gone, Floor, Belt, Gate }

    // One of a round's things to find (decision 137). Its number says what it is (FindRules.KindOf).
    public struct Find : INetworkSerializable, IEquatable<Find>
    {
        public FindState State;  // Gone: used up, or not in this round
        public ulong Carrier;    // whose belt it hangs at; only at a belt
        public Vector3 At;       // where it lies; only on the floor
        public byte Gate;        // a wedge: the gate that it holds, and whether it went in from the gate's front
        public bool Front;
        public byte Hits;        // a wedge: the monster's punches in it. They stay in it wherever it goes

        public readonly Find ToFloor(Vector3 at) => new Find { State = FindState.Floor, At = at, Hits = Hits };
        public readonly Find ToBelt(ulong carrier) => new Find { State = FindState.Belt, Carrier = carrier, Hits = Hits };
        public readonly Find ToGate(int gate, bool front) => new Find { State = FindState.Gate, Gate = (byte)gate, Front = front, Hits = Hits };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref State); serializer.SerializeValue(ref Carrier); serializer.SerializeValue(ref At);
            serializer.SerializeValue(ref Gate); serializer.SerializeValue(ref Front); serializer.SerializeValue(ref Hits);
        }

        public readonly bool Equals(Find o) => State == o.State && Carrier == o.Carrier && At.Equals(o.At) && Gate == o.Gate && Front == o.Front && Hits == o.Hits;
    }

    // What every computer knows of the finds. Fields and no array: a board is copied by value.
    public struct FindBoard : INetworkSerializable, IEquatable<FindBoard>
    {
        public bool Active;
        private Find f0, f1, f2, f3, f4, f5, f6, f7, f8, f9, f10, f11;

        public Find this[int find]
        {
            readonly get => find switch
            {
                0 => f0, 1 => f1, 2 => f2, 3 => f3, 4 => f4, 5 => f5, 6 => f6, 7 => f7, 8 => f8, 9 => f9, 10 => f10, 11 => f11,
                _ => throw new ArgumentOutOfRangeException(nameof(find)),
            };
            set
            {
                switch (find)
                {
                    case 0: f0 = value; break; case 1: f1 = value; break; case 2: f2 = value; break; case 3: f3 = value; break;
                    case 4: f4 = value; break; case 5: f5 = value; break; case 6: f6 = value; break; case 7: f7 = value; break;
                    case 8: f8 = value; break; case 9: f9 = value; break; case 10: f10 = value; break; case 11: f11 = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(find));
                }
            }
        }

        public readonly bool Lies(int find) => Active && find >= 0 && find < FindRules.MaxFinds && this[find].State == FindState.Floor;

        // The find at this survivor's belt, or -1.
        public readonly int Of(ulong client)
        {
            for (int find = 0; Active && find < FindRules.MaxFinds; find++) if (this[find].State == FindState.Belt && this[find].Carrier == client) return find;
            return -1;
        }

        // The wedge that holds this gate, or -1.
        public readonly int InGate(int gate)
        {
            for (int find = 0; Active && find < FindRules.MaxFinds; find++) if (this[find].State == FindState.Gate && this[find].Gate == gate) return find;
            return -1;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Active);
            f0.NetworkSerialize(serializer); f1.NetworkSerialize(serializer); f2.NetworkSerialize(serializer); f3.NetworkSerialize(serializer);
            f4.NetworkSerialize(serializer); f5.NetworkSerialize(serializer); f6.NetworkSerialize(serializer); f7.NetworkSerialize(serializer);
            f8.NetworkSerialize(serializer); f9.NetworkSerialize(serializer); f10.NetworkSerialize(serializer); f11.NetworkSerialize(serializer);
        }

        public readonly bool Equals(FindBoard o)
        {
            if (Active != o.Active) return false;
            for (int find = 0; find < FindRules.MaxFinds; find++) if (!this[find].Equals(o[find])) return false;
            return true;
        }
    }

    // The things to find in a round (decision 137). The host deals them, hangs one at the belt of the survivor who takes it, lays it
    // down where its carrier is caught or leaves, and uses it up. LanPlayerFinds.cs holds the hands.
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<FindBoard> finds = new NetworkVariable<FindBoard>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private FindSet findSet; private JourneyFloorLayout findSetLayout;
        private FindView findView; private FindSet findViewSet;

        public FindBoard Finds => finds.Value;
        // What hangs at this survivor's belt.
        public FindKind FindOf(ulong client) => PvpRunning ? FindRules.KindOf(finds.Value.Of(client)) : FindKind.None;

        // The finds' places and models on the floor that shows, or null: today's Floor 1 and Floor 2 have none.
        public FindSet FindSetShown
        {
            get
            {
                var shown = Session != null && Session.Rooms != null ? Session.Rooms.ShownLayout : null;
                if (shown != findSetLayout) { findSetLayout = shown; findSet = shown != null && shown.Finds != null && shown.Finds.IsValid ? shown.Finds : null; }
                return findSet;
            }
        }

        // A new round or a new floor, after the deals of the stone puzzle and the gate keys: a find lies where none of their things does.
        private void ResetFindsOnServer()
        {
            if (!IsServer) return;
            var set = FindSetShown; var board = default(FindBoard);
            if (set != null && stoneDeal != null && keyPlaces != null)
            {
                ulong seed = SecretSeed();
#if UNITY_EDITOR || DEBUG
                if (Debug.isDebugBuild && TestFindSeed.HasValue) seed = TestFindSeed.Value;
#endif
                var places = DealFinds(set, seed, stoneDeal, keyPlaces, out int gun);
                board.Active = true;
                for (int find = 0; find < places.Length; find++) board[find] = new Find { State = FindState.Floor, At = set.Place(places[find]) };
                if (gun >= 0) board[places.Length] = new Find { State = FindState.Floor, At = set.GunPlace(gun) };       // the last kind
            }
            if (!board.Equals(finds.Value)) finds.Value = board;
        }

        internal static int[] DealFinds(FindSet set, ulong seed, StonePuzzleDeal stones, int[] keys, out int gun)
        {
            var taken = new int[keys.Length + 2];
            keys.CopyTo(taken, 0); taken[keys.Length] = stones.GlassesSpot; taken[keys.Length + 1] = stones.SheetSpot;
            return FindDeal.Create(seed, FindSet.InPlaces, FindRules.Dealt(FindKind.Drink), set.Places.Length, set.Sure, taken, set.GunsShare, out gun);
        }

        // A press of E on a find that lies there. One at a time hangs at the belt: with another one the two change places, and two of a
        // kind stay where they are. A cursed hand takes none.
        internal bool TakeFindOnServer(LanPlayer player, int find, Ray view)
        {
            var board = finds.Value;
            if (!IsServer || !PvpRunning || !GameplayOpen || !StoneSurvivor(player) || player.CursedOnServer || !board.Lies(find) ||
                FindSet.Sees(board[find].At, view, player.transform.position, StoneSet.Slack / 2) < 0) return false;
            int held = board.Of(player.OwnerClientId);
            if (held >= 0 && FindRules.KindOf(held) == FindRules.KindOf(find)) return false;
            if (held >= 0) board[held] = board[held].ToFloor(board[find].At);
            board[find] = board[find].ToBelt(player.OwnerClientId);
            finds.Value = board;
            return true;
        }

        // G with empty hands: the find goes from the belt to the floor beside the feet.
        internal bool PutFindDownOnServer(LanPlayer player)
        {
            int side = 0;
            return IsServer && PvpRunning && GameplayOpen && StoneSurvivor(player) && DropFindOnServer(player.OwnerClientId, player.transform.position, ref side);
        }

        // Wherever its carrier is caught, is eliminated or leaves, the find lies on the spot, on a side of the feet that no gate key has.
        private bool DropFindOnServer(ulong owner, Vector3 feet, ref int side)
        {
            var board = finds.Value; int find = board.Of(owner);
            if (!IsServer || find < 0) return false;
            board[find] = board[find].ToFloor(KeyBeside(feet, ref side));
            finds.Value = board;
            return true;
        }

        // Host: the find at this survivor's belt is used up.
        internal void UseUpFindOnServer(ulong client)
        {
            var board = finds.Value; int find = board.Of(client);
            if (!IsServer || find < 0) return;
            board[find] = default;
            finds.Value = board;
        }

        // Host: the wedge from this survivor's belt is in the rail of the gate. Its punches come with it.
        private void WedgeGateOnServer(LanPlayer player, int gate, bool front)
        {
            var board = finds.Value; int find = board.Of(player.OwnerClientId);
            if (find < 0) return;
            board[find] = board[find].ToGate(gate, front); gateMotion[gate].WedgeHits = board[find].Hits;
            finds.Value = board;
        }

        // Host: the wedge is out: at the belt, or at the feet of one whose belt has another find or whose hand is cursed.
        private void UnwedgeGateOnServer(LanPlayer player, int gate)
        {
            var board = finds.Value; int find = board.InGate(gate), side = 0;
            if (find < 0) return;
            board[find] = board.Of(player.OwnerClientId) < 0 && !player.CursedOnServer ? board[find].ToBelt(player.OwnerClientId) : board[find].ToFloor(KeyBeside(player.transform.position, ref side));
            finds.Value = board;
        }

        // Host: the monster has hit the wedge in this gate, or broken it.
        private void HitWedgeOnServer(int gate, byte hits, bool broken)
        {
            var board = finds.Value; int find = board.InGate(gate);
            if (find < 0) return;
            var next = board[find]; next.Hits = hits;
            board[find] = broken ? default : next;
            finds.Value = board;
        }

        // The host, every physics step: what each survivor's hands do with the find at the belt.
        private void StepFindsOnServer(float dt)
        {
            if (!finds.Value.Active || NetworkManager.ShutdownInProgress) return;
            var clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
                if (clients[i].PlayerObject != null && clients[i].PlayerObject.TryGetComponent<LanPlayer>(out var player) && player.IsSpawned) player.StepFindOnServer(this, dt);
        }

        // Every computer: who winds a bandage around this survivor's arm; the survivor alone, a friend, or null.
        internal LanPlayer WinderOf(ulong client)
        {
            if (!PvpRunning || !finds.Value.Active) return null;
            foreach (var player in PlayersShown)
                if (player != null && player.IsSpawned && player.FindInUse is var use && use.Kind == FindKind.Bandage && use.For == client) return player;
            return null;
        }

        // Every computer: the pieces of the floor that shows.
        private void ShowFindSet(FindSet set)
        {
            if (set == findViewSet) return;
            if (findView != null) { findView.Dispose(); stunView.Dispose(); }
            findView = set != null && StoneSetShown != null ? new FindView(set, StoneSetShown, GateSet) : null; findViewSet = set;
            stunView = findView != null ? new StunView(set) : null;
        }

        private Func<ulong, FindInHands> findUseShown;
        private FindInHands FindUseShown(ulong client)
        {
            var player = PlayerShown(client);
            return player != null ? player.FindInUse : default;
        }

#if UNITY_EDITOR || DEBUG
        // Test driver: the seed of the next deal of the finds, on every computer, so each window knows what the host dealt.
        public static ulong? TestFindSeed;
        internal FindView TestFindView => findView;
        // Test driver: the host hangs this find at a survivor's belt, also one that was used up. What hung there goes away.
        internal void GiveTestFind(ulong client, int find, byte hits = 0)
        {
            var board = finds.Value; int held = board.Of(client);
            if (!Debug.isDebugBuild || !IsServer || !board.Active) return;
            if (held >= 0) board[held] = default;
            if (board[find].State == FindState.Gate) gateMotion[board[find].Gate].Wedged = false;
            board[find] = new Find { State = FindState.Belt, Carrier = client, Hits = hits };
            finds.Value = board;
        }
        // Test driver: the host gives this survivor the glasses, these gate keys and the paper map.
        internal void GiveTestThings(ulong client, bool glasses, bool map, params int[] keys)
        {
            if (!Debug.isDebugBuild || !IsServer || !PvpRunning) return;
            var board = stones.Value; var belt = gateKeys.Value;
            if (glasses) { board.GlassesCarrier = client; stones.Value = board; }
            foreach (int key in keys) belt[key] = new GateKey { Carrier = client };
            gateKeys.Value = belt;
            if (map) floorMap.Value = new MapLocation(client, floorMap.Value.Position);
        }
        // Test driver: the host puts this wedge into a gate that is down, with punches in it.
        internal void SetTestWedge(int gate, int find, bool front, byte hits = 0)
        {
            var board = finds.Value; int old = board.InGate(gate);
            if (!Debug.isDebugBuild || !IsServer || !board.Active) return;
            if (old >= 0) board[old] = default;
            if (board[find].State == FindState.Gate) gateMotion[board[find].Gate].Wedged = false;
            board[find] = new Find { State = FindState.Gate, Gate = (byte)gate, Front = front, Hits = hits };
            gateMotion[gate].Wedged = true; gateMotion[gate].WedgeHits = hits;
            finds.Value = board;
        }
#endif
    }
}
