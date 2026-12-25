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
        public byte Loop;        // in which of the belt's loops
        public Vector3 At;       // where it lies; only on the floor
        public byte Gate;        // a wedge: the gate that it holds, and whether it went in from the gate's front
        public bool Front;
        public byte Hits;        // a wedge: the monster's punches in it. They stay in it wherever it goes

        public readonly Find ToFloor(Vector3 at) => new Find { State = FindState.Floor, At = at, Hits = Hits };
        public readonly Find ToBelt(ulong carrier, int loop) => new Find { State = FindState.Belt, Carrier = carrier, Loop = (byte)loop, Hits = Hits };
        public readonly Find ToGate(int gate, bool front) => new Find { State = FindState.Gate, Gate = (byte)gate, Front = front, Hits = Hits };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref State); serializer.SerializeValue(ref Carrier); serializer.SerializeValue(ref Loop); serializer.SerializeValue(ref At);
            serializer.SerializeValue(ref Gate); serializer.SerializeValue(ref Front); serializer.SerializeValue(ref Hits);
        }

        public readonly bool Equals(Find o) => State == o.State && Carrier == o.Carrier && Loop == o.Loop && At.Equals(o.At) && Gate == o.Gate && Front == o.Front && Hits == o.Hits;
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

        // This find hangs at this survivor's belt.
        public readonly bool Hangs(int find, ulong client) => Active && find >= 0 && find < FindRules.MaxFinds && this[find].State == FindState.Belt && this[find].Carrier == client;

        // The find in this loop of a survivor's belt, or -1.
        public readonly int At(ulong client, int loop)
        {
            for (int find = 0; Active && find < FindRules.MaxFinds; find++) if (Hangs(find, client) && this[find].Loop == loop) return find;
            return -1;
        }

        // The first loop of this survivor's belt without a find, or -1.
        public readonly int FreeLoop(ulong client)
        {
            for (int loop = 0; loop < HandRules.Loops; loop++) if (At(client, loop) < 0) return loop;
            return -1;
        }

        // A find of this kind at this survivor's belt, or -1.
        public readonly int Of(ulong client, FindKind kind)
        {
            for (int find = 0; Active && find < FindRules.Total; find++) if (FindRules.KindOf(find) == kind && Hangs(find, client)) return find;
            return -1;
        }

        // Nobody can tell these two from each other: the same kind, and as many punches in it.
        public readonly bool Alike(int one, int other) => FindRules.KindOf(one) == FindRules.KindOf(other) && this[one].Hits == this[other].Hits;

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

    // The things to find in a round (decision 137). The host deals them, hangs them at the belt of the survivor who takes them, lays them
    // down where their carrier is caught or leaves, and uses them up. LanPlayerFinds.cs and LanPlayerHand.cs hold the hands.
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<FindBoard> finds = new NetworkVariable<FindBoard>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private FindSet findSet; private JourneyFloorLayout findSetLayout;
        private FindView findView; private FindSet findViewSet;

        public FindBoard Finds => finds.Value;
        // A find of this kind hangs at this survivor's belt.
        public bool HasFind(ulong client, FindKind kind) => PvpRunning && finds.Value.Of(client, kind) >= 0;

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

        // A press of E on a find that lies there. It goes into a free loop of the belt. With both loops full it changes places with the one that the
        // survivor's computer names, and two that are alike stay where they are. A cursed hand takes none.
        internal bool TakeFindOnServer(LanPlayer player, int find, int put, Ray view)
        {
            var board = finds.Value;
            if (!IsServer || !PvpRunning || !GameplayOpen || !StoneSurvivor(player) || player.CursedOnServer || !board.Lies(find) ||
                FindSet.Sees(board[find].At, view, player.transform.position, StoneSet.Slack / 2) < 0) return false;
            int loop = board.FreeLoop(player.OwnerClientId);
            if (loop < 0)
            {
                if (!board.Hangs(put, player.OwnerClientId) || board.Alike(put, find)) return false;
                loop = board[put].Loop;
                board[put] = board[put].ToFloor(board[find].At);
            }
            board[find] = board[find].ToBelt(player.OwnerClientId, loop);
            finds.Value = board;
            return true;
        }

        // Every physics step, before the gates, the puzzle and the finds: each survivor's hand goes on to the chosen thing.
        private void StepHandsOnServer(float dt)
        {
            if (NetworkManager.ShutdownInProgress) return;
            var clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
                if (clients[i].PlayerObject != null && clients[i].PlayerObject.TryGetComponent<LanPlayer>(out var player)) player.StepHandOnServer(this, dt);
        }

        // G: this find goes to the floor beside the feet.
        internal bool PutFindDownOnServer(LanPlayer player, int find)
        {
            int side = 0; var board = finds.Value;
            if (!IsServer || !PvpRunning || !GameplayOpen || !StoneSurvivor(player) || !board.Hangs(find, player.OwnerClientId)) return false;
            board[find] = board[find].ToFloor(KeyBeside(player.transform.position, ref side));
            finds.Value = board;
            return true;
        }

        // Wherever their carrier is caught, is eliminated or leaves, the finds lie on the spot, each on a side of the feet that no gate key has.
        private bool DropFindsOnServer(ulong owner, Vector3 feet, ref int side)
        {
            if (!IsServer) return false;
            bool fell = false;
            for (int loop = 0; loop < HandRules.Loops; loop++)
            {
                var board = finds.Value; int find = board.At(owner, loop);
                if (find < 0) continue;
                board[find] = board[find].ToFloor(KeyBeside(feet, ref side));
                finds.Value = board; fell = true;
            }
            return fell;
        }

        // Host: this find at the survivor's belt is used up.
        internal void UseUpFindOnServer(ulong client, int find)
        {
            var board = finds.Value;
            if (!IsServer || !board.Hangs(find, client)) return;
            board[find] = default;
            finds.Value = board;
        }

        // Host: the wedge from this survivor's hand is in the rail of the gate. Its punches come with it.
        private void WedgeGateOnServer(LanPlayer player, int gate, bool front)
        {
            var board = finds.Value; int find = player.HandFindOnServer(this);
            if (FindRules.KindOf(find) != FindKind.Wedge) return;
            board[find] = board[find].ToGate(gate, front); gateMotion[gate].WedgeHits = board[find].Hits;
            finds.Value = board;
        }

        // Host: the wedge is out: in a free loop of the belt, or at the feet of one who has none or whose hand is cursed.
        private void UnwedgeGateOnServer(LanPlayer player, int gate)
        {
            var board = finds.Value; int find = board.InGate(gate), side = 0, loop = player.CursedOnServer ? -1 : board.FreeLoop(player.OwnerClientId);
            if (find < 0) return;
            board[find] = loop >= 0 ? board[find].ToBelt(player.OwnerClientId, loop) : board[find].ToFloor(KeyBeside(player.transform.position, ref side));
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
            if (findView != null) { findView.Dispose(); stunView.Dispose(); ItemPictures.Dispose(); }
            findView = set != null && StoneSetShown != null ? new FindView(set, StoneSetShown, GateSet) : null; findViewSet = set;
            stunView = findView != null ? new StunView(set) : null;
            ItemPictures = findView != null ? new ItemPictures(set, StoneSetShown, GateSet) : null;
        }
        internal ItemPictures ItemPictures { get; private set; }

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
        // Test driver: the host hangs this find into the first loop of a survivor's belt, also one that was used up. What hung there goes away.
        internal void GiveTestFind(ulong client, int find, byte hits = 0)
        {
            var board = finds.Value; int held = board.At(client, 0);
            if (!Debug.isDebugBuild || !IsServer || !board.Active) return;
            if (held >= 0) board[held] = default;
            if (board[find].State == FindState.Gate) gateMotion[board[find].Gate].Wedged = false;
            board[find] = new Find { State = FindState.Belt, Carrier = client, Hits = hits };
            finds.Value = board;
        }
        // Test driver: the host hangs this find into a free loop, empties a belt, lays a find onto the floor, and puts a paper into the hand.
        internal void AddTestFind(ulong client, int find, byte hits = 0)
        {
            var board = finds.Value; int loop = board.FreeLoop(client);
            if (!Debug.isDebugBuild || !IsServer || !board.Active || loop < 0) return;
            board[find] = new Find { State = FindState.Belt, Carrier = client, Loop = (byte)loop, Hits = hits };
            finds.Value = board;
        }
        internal void EmptyTestBelt(ulong client)
        {
            var board = finds.Value;
            if (!Debug.isDebugBuild || !IsServer || !board.Active) return;
            for (int find = 0; find < FindRules.Total; find++) if (board.Hangs(find, client)) board[find] = default;
            finds.Value = board;
        }
        internal void LayTestFind(int find, Vector3 at, byte hits = 0)
        {
            var board = finds.Value;
            if (!Debug.isDebugBuild || !IsServer || !board.Active) return;
            FloorUnder(at, out var floor);
            board[find] = new Find { State = FindState.Floor, At = floor, Hits = hits };
            finds.Value = board;
        }
        internal void GiveTestPaper(ulong client, int paper)
        {
            var board = stones.Value;
            if (!Debug.isDebugBuild || !IsServer || !PvpRunning || board.Carried(client) != StoneThing.None) return;
            board.Papers[paper] = new StonePaper { Place = PaperPlace.Hand, Carrier = client };
            stones.Value = board;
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
