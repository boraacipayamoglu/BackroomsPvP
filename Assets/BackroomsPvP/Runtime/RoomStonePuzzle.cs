using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // What every computer knows of the stone puzzle: only what stands in the world. The seed, the stone place before its
    // pipe is out and the right square before it is pulled stay on the host.
    public struct StoneBoard : INetworkSerializable, IEquatable<StoneBoard>
    {
        public const ulong Nobody = ulong.MaxValue;

        public bool Active, RedIsColumns, CutThisTime, Solved, ExitOpen, KeyInWall, KeyOut;
        public byte Pipe;                    // the place whose pipe is out, plus one; 0: none yet
        public SheetState Sheet;
        public byte Column, Row;             // the stone that came out, when Solved
        public uint Columns, Rows;           // the symbols along the top and the left side, three bits each
        public ulong Holes;                  // the squares cut out: bit row * 8 + column
        public double StuckUntil;            // the host's clock
        public ulong SheetCarrier, KeyCarrier;
        public Vector3 SheetAt, KeyAt;       // where the rolled sheet and the key lie
        // The hands at the sheet, for every computer's picture.
        public StoneAct Act; public byte A, B; public ulong Doer; public double Began;

        public int ColumnSymbol(int column) => (int)(Columns >> column * 3 & 7);
        public int RowSymbol(int row) => (int)(Rows >> row * 3 & 7);
        private static bool OnSheet(int column, int row) => column >= 0 && column < StonePuzzleDeal.Symbols && row >= 0 && row < StonePuzzleDeal.Symbols;
        public bool IsCut(int column, int row) => OnSheet(column, row) && (Holes & 1ul << row * 8 + column) != 0;
        public bool CanCut(int column, int row) => Sheet == SheetState.OnFloor && !CutThisTime && OnSheet(column, row) && !IsCut(column, row);
        public StoneThing Carried(ulong client) => !Active || client == Nobody ? StoneThing.None :
            SheetCarrier == client ? StoneThing.Sheet : KeyCarrier == client ? StoneThing.ExitKey : StoneThing.None;
        // The thing lies somewhere and nobody carries it.
        public bool Lies(StoneThing thing) => Active && (thing == StoneThing.Sheet ? Sheet == SheetState.Away && SheetCarrier == Nobody :
            thing == StoneThing.ExitKey && KeyOut && KeyCarrier == Nobody);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Active); serializer.SerializeValue(ref RedIsColumns); serializer.SerializeValue(ref CutThisTime);
            serializer.SerializeValue(ref Solved); serializer.SerializeValue(ref ExitOpen); serializer.SerializeValue(ref KeyInWall);
            serializer.SerializeValue(ref KeyOut); serializer.SerializeValue(ref Pipe); serializer.SerializeValue(ref Sheet);
            serializer.SerializeValue(ref Column); serializer.SerializeValue(ref Row); serializer.SerializeValue(ref Columns);
            serializer.SerializeValue(ref Rows); serializer.SerializeValue(ref Holes); serializer.SerializeValue(ref StuckUntil);
            serializer.SerializeValue(ref SheetCarrier); serializer.SerializeValue(ref KeyCarrier); serializer.SerializeValue(ref SheetAt);
            serializer.SerializeValue(ref KeyAt); serializer.SerializeValue(ref Act); serializer.SerializeValue(ref A);
            serializer.SerializeValue(ref B); serializer.SerializeValue(ref Doer); serializer.SerializeValue(ref Began);
        }

        public bool Equals(StoneBoard o) => Active == o.Active && RedIsColumns == o.RedIsColumns && CutThisTime == o.CutThisTime && Solved == o.Solved &&
            ExitOpen == o.ExitOpen && KeyInWall == o.KeyInWall && KeyOut == o.KeyOut && Pipe == o.Pipe && Sheet == o.Sheet && Column == o.Column &&
            Row == o.Row && Columns == o.Columns && Rows == o.Rows && Holes == o.Holes && StuckUntil == o.StuckUntil && SheetCarrier == o.SheetCarrier &&
            KeyCarrier == o.KeyCarrier && SheetAt.Equals(o.SheetAt) && KeyAt.Equals(o.KeyAt) && Act == o.Act && A == o.A && B == o.B && Doer == o.Doer &&
            Began == o.Began;
    }

    // What the host tells a survivor's own computer when a held E is done.
    public enum StoneNews : byte { None, NothingHere, PipeOut, WrongStone, RightStone }

    // The stone puzzle of the shown floor in a round (Docs/StonePuzzlePlan.md, decision 133). The host deals, checks every
    // held E in its physics step and publishes one board; each computer draws the pieces from that board (StoneView.cs).
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<StoneBoard> stones = new NetworkVariable<StoneBoard>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Host only: the deal and the wall's rules.
        private StonePuzzleDeal stoneDeal;
        private StoneWallRules stoneWall;
        private readonly List<LanPlayer> stonePlayers = new List<LanPlayer>(4);
        private readonly List<ushort> stoneWishes = new List<ushort>(4);

        // Every computer.
        private JourneyFloorLayout stoneSetLayout;
        private StoneSet stoneSet, stoneViewSet;
        private StoneView stoneView;
        private AudioSource stoneAlarm;
        private double stoneAlarmShownUntil;

        public StoneBoard Stones => stones.Value;
        public StoneThing Carried(ulong client) => PvpRunning ? stones.Value.Carried(client) : StoneThing.None;
        // How often this computer heard the alarm of the stone that came out.
        public int StoneAlarms { get; private set; }
        // How many marks of a cursed hand this computer shows.
        public int TrailMarks => stoneView != null ? stoneView.Marks(Time.timeAsDouble) : 0;
        internal Transform ExitLeaf => Exit != null && Exit.DoorLeaf != null ? Exit.DoorLeaf.transform : null;

        // The stone puzzle's pieces on the floor that shows, or null: today's Floor 1 and Floor 2 have none.
        public StoneSet StoneSetShown
        {
            get
            {
                var shown = Session != null && Session.Rooms != null ? Session.Rooms.ShownLayout : null;
                if (shown != stoneSetLayout)
                {
                    stoneSetLayout = shown;
                    stoneSet = shown != null && shown.Stones != null && shown.Stones.IsValid ? shown.Stones : null;
                }
                return stoneSet;
            }
        }

        // On a floor with the stone puzzle the exit key opens the exit (decision 130); elsewhere the code does.
        private bool StonesOpenExit => IsSpawned && stones.Value.Active && stones.Value.ExitOpen;

        private void CreateStones()
        {
            stones.OnValueChanged += StonesChanged;
            if (IsServer) ResetStonesOnServer();
        }

        private void DestroyStones()
        {
            stones.OnValueChanged -= StonesChanged;
            if (stoneView != null) stoneView.Dispose();
            stoneView = null; stoneViewSet = null;
        }

        // The right stone came out: everyone hears the alarm, the monster too. It does not say where (decision 133).
        private void StonesChanged(StoneBoard before, StoneBoard after)
        {
            // A new deal: the last round's alarm is over.
            if (before.Solved && !after.Solved)
            {
                stoneAlarmShownUntil = 0;
                if (stoneAlarm != null) stoneAlarm.Stop();
            }
            if (!before.Active || before.Solved || !after.Solved || !PvpRunning) return;
            StoneAlarms++;
            stoneAlarmShownUntil = Time.timeAsDouble + 6;
            if (ChaseSounds.Silent) return;
            if (stoneAlarm == null)
            {
                stoneAlarm = gameObject.AddComponent<AudioSource>();
                stoneAlarm.playOnAwake = false; stoneAlarm.spatialBlend = 0;
            }
            stoneAlarm.PlayOneShot(ChaseSounds.Alarm, 0.6f);
        }

        // A new round or a new floor: a new deal on a floor with the puzzle, and nothing elsewhere.
        private void ResetStonesOnServer()
        {
            if (!IsServer) return;
            var clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
                if (clients[i].PlayerObject != null && clients[i].PlayerObject.TryGetComponent<LanPlayer>(out var player)) player.ResetStoneOnServer();
            var set = StoneSetShown;
            if (set == null)
            {
                stoneDeal = null; stoneWall = null;
                if (stones.Value.Active) stones.Value = default;
                return;
            }
            // 64 bits that only the host knows: the board shows everyone the strips and the sheet's place, and from 32
            // bits a changed client could try every seed until those fit.
            var bytes = new byte[8];
            using (var dice = System.Security.Cryptography.RandomNumberGenerator.Create()) dice.GetBytes(bytes);
            ulong seed = BitConverter.ToUInt64(bytes, 0);
#if UNITY_EDITOR || DEBUG
            if (Debug.isDebugBuild && TestStoneSeed.HasValue) seed = unchecked((ulong)TestStoneSeed.Value);
#endif
            stoneDeal = StonePuzzleDeal.Create(seed, StoneRules.Spots);
            stoneWall = new StoneWallRules(stoneDeal);
            var board = new StoneBoard
            {
                Active = true, RedIsColumns = stoneDeal.RedIsColumns, SheetCarrier = StoneBoard.Nobody, KeyCarrier = StoneBoard.Nobody,
                Doer = StoneBoard.Nobody, SheetAt = set.Spot(stoneDeal.SheetSpot),
            };
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                board.Columns |= (uint)stoneDeal.ColumnSymbol(i) << i * 3;
                board.Rows |= (uint)stoneDeal.RowSymbol(i) << i * 3;
            }
            stones.Value = board;
        }

        private bool StoneSurvivor(LanPlayer player) => player != null && player.IsSpawned && player.Life.IsFree &&
            AssignedRole(player.OwnerClientId) == VoiceRole.Survivor;

        // What the rules allow this survivor now; reach and aim come after.
        private bool StoneAllowedOnServer(in StoneBoard board, ulong client, StoneAct act, int a, int b, double now)
        {
            switch (act)
            {
                case StoneAct.Search: return board.Pipe == 0;
                case StoneAct.LayDown: return board.Pipe != 0 && board.Sheet == SheetState.Away && board.SheetCarrier == client;
                case StoneAct.Cut: return stoneWall.CanCut(a, b);
                case StoneAct.HangUp: return board.Sheet == SheetState.OnFloor && stoneWall.AnyHole;
                case StoneAct.TakeDown: return board.Sheet == SheetState.Hanging && !board.Solved;
                case StoneAct.Pull: return board.Sheet == SheetState.Hanging && !board.Solved && stoneWall.IsCut(a, b) && stoneWall.StuckLeft(now) <= 1e-9;
                case StoneAct.OpenExit: return board.KeyCarrier == client && !board.ExitOpen && ExitLeaf != null;
                default: return false;
            }
        }

        // The host, every physics step: each survivor's held E at the puzzle, the trail of a cursed hand and the map's mark.
        private void StepStonesOnServer(float dt)
        {
            var set = StoneSetShown;
            if (set == null || stoneWall == null || !stones.Value.Active || !PvpRunning || !GameplayOpen || NetworkManager.ShutdownInProgress) return;
            double now = NetworkManager.ServerTime.Time;
            var board = stones.Value;
            stonePlayers.Clear(); stoneWishes.Clear();
            LanPlayer monster = null;
            var clients = NetworkManager.ConnectedClientsList;
            for (int i = 0; i < clients.Count; i++)
            {
                var player = clients[i].PlayerObject != null ? clients[i].PlayerObject.GetComponent<LanPlayer>() : null;
                if (player == null || !player.IsSpawned) continue;
                if (AssignedRole(player.OwnerClientId) == VoiceRole.Monster) monster = player;
                ushort wish = StoneSurvivor(player) ? player.StoneWishOnServer() : (ushort)0;
                StoneRules.Unpack(wish, out var act, out int a, out int b);
                bool reaches = act != StoneAct.None && set.Reaches(board, act, a, b, player.ServerView, player.transform.position, ExitLeaf);
                if (act != StoneAct.None && !(StoneAllowedOnServer(board, player.OwnerClientId, act, a, b, now) && reaches)) wish = 0;
                stonePlayers.Add(player); stoneWishes.Add(wish);
            }
            // One pair of hands at the sheet: whoever has them there keeps them; otherwise the first who asks.
            int keeper = -1;
            for (int p = 0; p < stonePlayers.Count; p++)
            {
                StoneRules.Unpack(stoneWishes[p], out var act, out _, out _);
                if (!StoneRules.AtSheet(act)) continue;
                if (keeper < 0 || stonePlayers[p].OwnerClientId == board.Doer) keeper = p;
            }
            board.Act = StoneAct.None; board.A = board.B = 0; board.Doer = StoneBoard.Nobody; board.Began = 0;
            for (int p = 0; p < stonePlayers.Count; p++)
            {
                var player = stonePlayers[p];
                StoneRules.Unpack(stoneWishes[p], out var act, out int a, out int b);
                if (StoneRules.AtSheet(act) && p != keeper) act = StoneAct.None;
                float held = player.StepStoneHoldOnServer(act, a, b, dt, now);
                if (act == StoneAct.None) continue;
                if (held >= StoneRules.Seconds(act) - 0.0001f)
                {
                    // Another survivor's act in this same step may have changed what the rules allow: then this one does nothing.
                    player.EndStoneHoldOnServer(StoneAllowedOnServer(board, player.OwnerClientId, act, a, b, now) ?
                        DoStoneOnServer(set, ref board, player, act, a, b, now) : StoneNews.None);
                    continue;
                }
                if (!StoneRules.AtSheet(act)) continue;
                board.Act = act; board.A = (byte)a; board.B = (byte)b; board.Doer = player.OwnerClientId;
                // The same hands at the same work keep their start: the board goes out when something changes, not every step.
                var was = stones.Value;
                board.Began = was.Act == act && was.A == a && was.B == b && was.Doer == board.Doer ? was.Began : now - held;
            }
            for (int p = 0; p < stonePlayers.Count; p++)
            {
                var player = stonePlayers[p];
                bool survivor = StoneSurvivor(player);
                player.SetStoneMarkOnServer(survivor && HasFloorMap(player.OwnerClientId) && !player.CursedOnServer ? stoneDeal.Place : -1);
                // A cursed hand leaves a mark every metre. Only the monster's computer gets it.
                if (player.LeavesMarkOnServer(survivor, now, out var mark) && monster != null) monster.ShowTrailMarkOnServer(mark);
            }
            if (!board.Equals(stones.Value)) stones.Value = board;
        }

        private StoneNews DoStoneOnServer(StoneSet set, ref StoneBoard board, LanPlayer player, StoneAct act, int a, int b, double now)
        {
            switch (act)
            {
                case StoneAct.Search:
                    if (!stoneWall.Search(a)) return StoneNews.NothingHere;
                    board.Pipe = (byte)(a + 1);
                    return StoneNews.PipeOut;
                case StoneAct.LayDown:
                    if (stoneWall.LayDown()) { board.Sheet = SheetState.OnFloor; board.SheetCarrier = StoneBoard.Nobody; }
                    break;
                case StoneAct.Cut:
                    if (stoneWall.Cut(a, b)) { board.Holes |= 1ul << b * 8 + a; board.CutThisTime = true; }
                    break;
                case StoneAct.HangUp:
                    if (stoneWall.HangUp()) board.Sheet = SheetState.Hanging;
                    break;
                case StoneAct.TakeDown:
                    if (stoneWall.TakeDown()) { board.Sheet = SheetState.OnFloor; board.CutThisTime = false; }
                    break;
                case StoneAct.Pull:
                    var result = stoneWall.Pull(a, b, now);
                    if (result == PullResult.Wrong)
                    {
                        // The stone does not move. The hand is cursed and all stones are stuck, for everyone.
                        board.StuckUntil = now + StoneWallRules.StuckSeconds;
                        player.CurseOnServer(now + HandCurse.Seconds);
                        return StoneNews.WrongStone;
                    }
                    if (result != PullResult.Right) break;
                    board.Solved = board.KeyOut = board.KeyInWall = true; board.Column = (byte)a; board.Row = (byte)b;
                    board.KeyAt = set.KeyInWall(set.Places[board.Pipe - 1], a, b);
                    return StoneNews.RightStone;
                case StoneAct.OpenExit:
                    // The key stays in the lock. The open exit starts the 120 seconds (decision 133).
                    board.ExitOpen = true; board.KeyCarrier = StoneBoard.Nobody; board.KeyOut = false;
                    break;
            }
            return StoneNews.None;
        }

        // A press of E on a thing that lies there. One thing at a time; a cursed hand takes nothing.
        internal bool TakeStoneThingOnServer(LanPlayer player, StoneThing thing, Ray view)
        {
            var set = StoneSetShown;
            var board = stones.Value;
            if (!IsServer || set == null || stoneWall == null || !PvpRunning || !GameplayOpen || !StoneSurvivor(player) || player.CursedOnServer ||
                board.Carried(player.OwnerClientId) != StoneThing.None || set.Sees(board, thing, view, player.transform.position, StoneSet.Slack / 2) < 0) return false;
            if (thing == StoneThing.Sheet) board.SheetCarrier = player.OwnerClientId;
            else { board.KeyCarrier = player.OwnerClientId; board.KeyInWall = false; }
            stones.Value = board;
            return true;
        }

        // G: the carried thing goes to the floor under the feet.
        internal bool PutStoneThingDownOnServer(LanPlayer player) =>
            IsServer && PvpRunning && GameplayOpen && StoneSurvivor(player) && DropStoneThingOnServer(player.OwnerClientId, player.transform.position);

        // Wherever its carrier is caught, is eliminated or leaves, the thing lies on the spot (decision 133).
        private bool DropStoneThingOnServer(ulong owner, Vector3 feet)
        {
            var board = stones.Value;
            var thing = board.Carried(owner);
            if (!IsServer || thing == StoneThing.None) return false;
            var floor = Physics.Raycast(feet + Vector3.up * 0.5f, Vector3.down, out var hit, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point : feet;
            if (thing == StoneThing.Sheet) { board.SheetCarrier = StoneBoard.Nobody; board.SheetAt = floor; }
            else { board.KeyCarrier = StoneBoard.Nobody; board.KeyAt = floor + Vector3.up * 0.03f; }
            stones.Value = board;
            return true;
        }

        // Every computer, every frame: the pieces stand as the board says.
        private void UpdateStoneView()
        {
            var set = StoneSetShown;
            if (set != stoneViewSet)
            {
                if (stoneView != null) stoneView.Dispose();
                stoneView = set != null ? new StoneView(set) : null; stoneViewSet = set;
            }
            if (stoneView == null) return;
            var board = PvpRunning ? stones.Value : default;
            LanPlayer doer = null, local = null;
            var manager = NetworkManager;
            if (manager != null && manager.SpawnManager != null)
            {
                if (board.Active && board.Doer != StoneBoard.Nobody) doer = StoneDoerShown(manager, board.Doer);
                var own = manager.SpawnManager.GetLocalPlayerObject();
                if (own != null) local = own.GetComponent<LanPlayer>();
            }
            stoneView.Show(board, manager.ServerTime.Time, Time.deltaTime, doer != null ? doer.transform.position : (Vector3?)null,
                local != null ? local.StoneAimShown : default);
        }

        // The player whose hands are at the sheet, on this computer. Only the host may ask Netcode for another
        // client's player object, so every computer looks among the objects it knows, and only when the hands change.
        private LanPlayer stoneDoerShown; private ulong stoneDoerId = StoneBoard.Nobody; private double stoneDoerSearched;
        private LanPlayer StoneDoerShown(NetworkManager manager, ulong client)
        {
            if (stoneDoerShown != null && stoneDoerShown.IsSpawned && stoneDoerId == client) return stoneDoerShown;
            if (stoneDoerId == client && Time.unscaledTimeAsDouble < stoneDoerSearched + 0.2) return null;
            stoneDoerShown = null; stoneDoerId = client; stoneDoerSearched = Time.unscaledTimeAsDouble;
            foreach (var body in manager.SpawnManager.SpawnedObjects.Values)
                if (body.OwnerClientId == client && body.TryGetComponent<LanPlayer>(out var player)) { stoneDoerShown = player; break; }
            return stoneDoerShown;
        }

        internal void ShowTrailMark(Vector3 at)
        {
            if (stoneView != null) stoneView.Mark(at, Time.timeAsDouble);
        }

        // The lines everyone reads: the alarm, and what the round asks for on a floor with the stone puzzle.
        internal bool DrawStoneHud(LanPlayer local)
        {
            if (StoneSetShown == null || !stones.Value.Active) return false;
            if (Time.timeAsDouble < stoneAlarmShownUntil) GUILayout.Label("An alarm sounds. A stone is out of a wall.");
            if (local != null) local.DrawStoneState();
            return true;
        }

#if UNITY_EDITOR || DEBUG
        // Test driver: the seed of the next deal, on every computer, so each window knows what the host dealt.
        public static int? TestStoneSeed;
        // Host only: the answer, for the host's test key and the test driver.
        internal StonePuzzleDeal TestStoneDeal => IsServer ? stoneDeal : null;
        internal StoneView TestStoneView => stoneView;
#endif
    }
}
