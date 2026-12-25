using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // One of a round's gate keys (decision 136). It lies somewhere, it is a survivor's, or it is used up in a lock that fell off.
    public struct GateKey : INetworkSerializable, IEquatable<GateKey>
    {
        public ulong Carrier;    // whose it is, or StoneBoard.Nobody
        public byte Lock;        // the gate in whose lock it is, plus one; 0: in none, and with a carrier it hangs at the belt
        public Vector3 At;       // where it lies

        public readonly bool Lies => Carrier == StoneBoard.Nobody && Lock == 0;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Carrier); serializer.SerializeValue(ref Lock); serializer.SerializeValue(ref At);
        }

        public readonly bool Equals(GateKey o) => Carrier == o.Carrier && Lock == o.Lock && At.Equals(o.At);
    }

    // What every computer knows of the four keys. Fields and no array: a board is copied by value.
    public struct GateKeyBoard : INetworkSerializable, IEquatable<GateKeyBoard>
    {
        public bool Active;
        private GateKey k0, k1, k2, k3;

        public GateKey this[int key]
        {
            readonly get => key switch { 0 => k0, 1 => k1, 2 => k2, 3 => k3, _ => throw new ArgumentOutOfRangeException(nameof(key)) };
            set
            {
                switch (key)
                {
                    case 0: k0 = value; break;
                    case 1: k1 = value; break;
                    case 2: k2 = value; break;
                    case 3: k3 = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(key));
                }
            }
        }

        public readonly bool Lies(int key) => Active && key >= 0 && key < GateRules.Keys && this[key].Lies;

        // How many keys are this survivor's, at the belt and in a lock.
        public readonly int Of(ulong client)
        {
            int count = 0;
            if (Active && client != StoneBoard.Nobody) for (int key = 0; key < GateRules.Keys; key++) if (this[key].Carrier == client) count++;
            return count;
        }

        // The key that this survivor has in this gate's lock (`gate` plus one), or the first at the belt (0). -1: none.
        public readonly int Find(ulong client, int inLock)
        {
            if (Active && client != StoneBoard.Nobody)
                for (int key = 0; key < GateRules.Keys; key++) if (this[key].Carrier == client && this[key].Lock == inLock) return key;
            return -1;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Active);
            k0.NetworkSerialize(serializer); k1.NetworkSerialize(serializer); k2.NetworkSerialize(serializer); k3.NetworkSerialize(serializer);
        }

        public readonly bool Equals(GateKeyBoard o) => Active == o.Active && k0.Equals(o.k0) && k1.Equals(o.k1) && k2.Equals(o.k2) && k3.Equals(o.k3);
    }

    // The gate keys of a round on a floor with locked gates. The host deals them, gives one to the survivor who takes it and lays
    // them down where their carrier is caught or leaves. RoomGates.cs turns one in a lock.
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<GateKeyBoard> gateKeys = new NetworkVariable<GateKeyBoard>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private int[] keyPlaces;             // host: the item places where this round's keys lay at the start

        public GateKeyBoard GateKeys => gateKeys.Value;
        public int GateKeysOf(ulong client) => PvpRunning ? gateKeys.Value.Of(client) : 0;

        // 64 bits that only the host knows. Every computer sees where things lie: from 32 bits a changed client could try
        // every seed until those places fit, and so learn the rest.
        private static ulong SecretSeed()
        {
            var bytes = new byte[8];
            using (var dice = System.Security.Cryptography.RandomNumberGenerator.Create()) dice.GetBytes(bytes);
            return BitConverter.ToUInt64(bytes, 0);
        }

        // A new round or a new floor, after the stone puzzle's deal: the keys lie where neither the sheet nor the glasses do.
        private void ResetGateKeysOnServer()
        {
            if (!IsServer) return;
            var set = GateSet; var spots = StoneSetShown; var board = default(GateKeyBoard);
            keyPlaces = null;
            if (set != null && spots != null && stoneDeal != null && set.Keys.Length > 0)
            {
                ulong seed = SecretSeed();
#if UNITY_EDITOR || DEBUG
                if (Debug.isDebugBuild && TestKeySeed.HasValue) seed = TestKeySeed.Value;
#endif
                var places = keyPlaces = GateKeyDeal.Create(seed, set.KeySectors, stoneDeal.GlassesSpot, stoneDeal.SheetSpot);
                board.Active = true;
                for (int key = 0; key < places.Length; key++) board[key] = new GateKey { Carrier = StoneBoard.Nobody, At = spots.Spot(places[key]) };
            }
            if (!board.Equals(gateKeys.Value)) gateKeys.Value = board;
        }

        // A press of E on a key that lies there. It hangs at the belt, beside whatever the hands carry. A cursed hand takes none.
        internal bool TakeGateKeyOnServer(LanPlayer player, int key, Ray view)
        {
            var board = gateKeys.Value;
            if (!IsServer || !PvpRunning || !GameplayOpen || !StoneSurvivor(player) || player.CursedOnServer || !board.Lies(key) ||
                FloorGateSet.SeesKey(board[key].At, view, player.transform.position, StoneSet.Slack / 2) < 0) return false;
            board[key] = new GateKey { Carrier = player.OwnerClientId };
            gateKeys.Value = board;
            return true;
        }

        // Host: a key from this survivor's belt goes into a gate's lock, comes out of it again, or is used up in it.
        private void MoveKeyOnServer(ulong client, int from, GateKey to)
        {
            var board = gateKeys.Value; int key = board.Find(client, from);
            if (key < 0) return;
            board[key] = to;
            gateKeys.Value = board;
        }
        private void PutKeyInLockOnServer(ulong client, int gate) => MoveKeyOnServer(client, 0, new GateKey { Carrier = client, Lock = (byte)(gate + 1) });
        private void TakeKeyOutOnServer(ulong client, int gate) => MoveKeyOnServer(client, gate + 1, new GateKey { Carrier = client });
        private void UseKeyOnServer(ulong client, int gate) => MoveKeyOnServer(client, gate + 1, new GateKey { Carrier = StoneBoard.Nobody, Lock = (byte)(gate + 1) });

        // Wherever a survivor is caught, is eliminated or leaves, their gate keys lie on the spot, also the one in a lock. They
        // lie around the feet, so that a friend sees each one and none lies under what the hands carried.
        private bool DropGateKeysOnServer(ulong owner, Vector3 feet, ref int side)
        {
            var board = gateKeys.Value;
            if (!IsServer || board.Of(owner) == 0) return false;
            for (int key = 0; key < GateRules.Keys; key++)
                if (board[key].Carrier == owner) board[key] = new GateKey { Carrier = StoneBoard.Nobody, At = KeyBeside(feet, ref side) };
            gateKeys.Value = board;
            return true;
        }

        private static readonly float[] KeySides = { 180, 240, 120, 300, 60, 0 };
        private Vector3 KeyBeside(Vector3 feet, ref int side)
        {
            FloorUnder(feet, out var middle);
            // Six sides for four keys and two finds, and beside a wall the same sides farther out.
            while (side < KeySides.Length * 2)
            {
                var way = Quaternion.Euler(0, KeySides[side % KeySides.Length], 0) * Vector3.forward * (side < KeySides.Length ? 0.3f : 0.55f); side++;
                // Free to the wall on that side, and the same floor.
                if (!Blocked(middle + Vector3.up * 0.2f, way * 1.4f) && FloorUnder(middle + way, out var at) && Mathf.Abs(at.y - middle.y) < 0.1f && !SmallThingAt(at)) return at;
            }
            return middle;
        }

        // A gate key or a find lies at this place already.
        private bool SmallThingAt(Vector3 at)
        {
            var keys = gateKeys.Value; var things = finds.Value; bool there = false;
            for (int key = 0; key < GateRules.Keys; key++) there |= keys.Lies(key) && (keys[key].At - at).sqrMagnitude < 0.04f;
            for (int find = 0; find < FindRules.Total; find++) there |= things.Lies(find) && (things[find].At - at).sqrMagnitude < 0.04f;
            return there;
        }

        // Something that is no player stands on this way.
        internal static bool Blocked(Vector3 from, Vector3 way)
        {
            foreach (var hit in Physics.RaycastAll(from, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<LanPlayer>() == null) return true;
            return false;
        }

        // The floor or the top of something under a place. No player is a floor: what falls beside one does not lie on their head.
        internal static bool FloorUnder(Vector3 over, out Vector3 floor)
        {
            floor = over; bool found = false; float nearest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(over + Vector3.up * 0.5f, Vector3.down, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= nearest || hit.collider.GetComponentInParent<LanPlayer>() != null) continue;
                nearest = hit.distance; floor = hit.point; found = true;
            }
            return found;
        }

#if UNITY_EDITOR || DEBUG
        // Test driver: the seed of the next deal of the keys, on every computer, so each window knows what the host dealt.
        public static ulong? TestKeySeed;
#endif
    }
}
