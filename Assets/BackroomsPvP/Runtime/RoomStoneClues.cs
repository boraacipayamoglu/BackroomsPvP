using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // The fire room, the glasses and everything that survivors carry, in a round (Docs/NewFloorCluesBuildPlan.md). The host
    // burns the papers and moves the things; each computer draws them from the board (StoneRoomsView.cs). A symbol's colour is
    // not on the board: it goes only to the computers that may show it (decision 134).
    public sealed partial class RoomTestRun
    {
        // Host only.
        private FireRules stoneFire;

        // Every computer.
        private StoneRoomsView stoneRooms;
        private readonly List<LanPlayer> stoneBodies = new List<LanPlayer>(4);
        private double stoneBodiesRead = double.NegativeInfinity;
        private Func<ulong, Transform> stoneCarrierShown;

        // Host, every physics step: a paper whose seconds in the fire are over has burned, or it survived.
        private void StepFireOnServer(ref StoneBoard board, double now)
        {
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                var paper = board.Papers[i];
                if (paper.Place != PaperPlace.Fire) continue;
                var state = stoneFire.State(i, now);
                if (state == PaperState.Burning) continue;
                paper.Place = state == PaperState.Survived ? PaperPlace.Survived : PaperPlace.Burned;
                board.Papers[i] = paper;
            }
        }

        // Host: the paper in this survivor's hand goes into the fire. The hand gets warm, or hot when it was there just now.
        private void PutPaperOnServer(ref StoneBoard board, LanPlayer player, double now)
        {
            int paper = board.CarriedPaper(player.OwnerClientId);
            if (paper < 0 || !stoneFire.Put(paper, now)) return;
            board.Papers[paper] = new StonePaper { Place = PaperPlace.Fire, Since = now };
            player.HeatHandOnServer(now);
        }

        // Host: what the glasses show, two bits a symbol: for their wearer, and for who watches the round while somebody wears
        // them. For everyone else 0.
        private ushort StoneColoursFor(in StoneBoard board, LanPlayer player)
        {
            if (board.GlassesCarrier == StoneBoard.Nobody || board.GlassesCarrier != player.OwnerClientId && !player.WatchesOnServer) return 0;
            int colours = 0;
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++) colours |= (int)stoneDeal.Colour(i) << i * 2;
            return (ushort)colours;
        }

        // A press of E on a thing that lies there or on a paper on its wall. One thing at a time: with full hands the two change
        // places. A cursed hand takes nothing.
        internal bool TakeStoneThingOnServer(LanPlayer player, StoneThing thing, int paper, Ray view)
        {
            var set = StoneSetShown;
            var board = stones.Value;
            if (!IsServer || set == null || stoneWall == null || !PvpRunning || !GameplayOpen || !StoneSurvivor(player) || player.CursedOnServer ||
                set.Sees(board, thing, view, player.transform.position, StoneSet.Slack / 2, paper) < 0) return false;
            ulong client = player.OwnerClientId;
            int held = board.CarriedPaper(client);
            if (held >= 0 && thing == StoneThing.Paper && board.Papers[paper].Place == PaperPlace.Wall) board.Papers[held] = default;   // back to its own place
            else if (board.Carried(client) != StoneThing.None) LayStoneThing(ref board, client, set.ChangePlace(board, thing, paper), player.transform.eulerAngles.y);
            switch (thing)
            {
                case StoneThing.Sheet: board.SheetCarrier = client; break;
                case StoneThing.ExitKey: board.KeyCarrier = client; board.KeyInWall = false; break;
                case StoneThing.Glasses: board.GlassesCarrier = client; break;
                case StoneThing.Paper: board.Papers[paper] = new StonePaper { Place = PaperPlace.Hand, Carrier = client }; break;
            }
            stones.Value = board;
            return true;
        }

        // G: the carried thing goes to the floor under the feet.
        internal bool PutStoneThingDownOnServer(LanPlayer player) =>
            IsServer && PvpRunning && GameplayOpen && StoneSurvivor(player) && DropStoneThingOnServer(player.OwnerClientId, player.transform.position, player.transform.eulerAngles.y);

        // Wherever its carrier is caught, is eliminated or leaves, the thing lies on the spot (decision 133).
        private bool DropStoneThingOnServer(ulong owner, Vector3 feet, float turn = 0)
        {
            var board = stones.Value;
            if (!IsServer || board.Carried(owner) == StoneThing.None) return false;
            LayStoneThing(ref board, owner, feet, turn);
            stones.Value = board;
            return true;
        }

        // What this survivor carries lies on the floor under that place.
        private static void LayStoneThing(ref StoneBoard board, ulong client, Vector3 over, float turn)
        {
            FloorUnder(over, out var floor);
            switch (board.Carried(client))
            {
                case StoneThing.Sheet: board.SheetCarrier = StoneBoard.Nobody; board.SheetAt = floor; break;
                case StoneThing.ExitKey: board.KeyCarrier = StoneBoard.Nobody; board.KeyAt = floor + Vector3.up * StoneSet.KeyLift; break;
                case StoneThing.Glasses: board.GlassesCarrier = StoneBoard.Nobody; board.GlassesAt = floor; break;
                case StoneThing.Paper:
                    board.Papers[board.CarriedPaper(client)] = new StonePaper { Place = PaperPlace.Floor, At = floor + Vector3.up * StoneSet.PaperLift, Turn = turn };
                    break;
            }
        }

        // ---- Every computer ----

        // The players on this computer. Only the host may ask Netcode for another client's player object, so every computer
        // looks among the objects it knows, at most five times a second.
        private LanPlayer PlayerShown(ulong client)
        {
            if (client == StoneBoard.Nobody) return null;
            foreach (var player in stoneBodies) if (player != null && player.IsSpawned && player.OwnerClientId == client) return player;
            if (Time.unscaledTimeAsDouble < stoneBodiesRead + 0.2 || NetworkManager == null || NetworkManager.SpawnManager == null) return null;
            stoneBodiesRead = Time.unscaledTimeAsDouble; stoneBodies.Clear();
            LanPlayer found = null;
            foreach (var body in NetworkManager.SpawnManager.SpawnedObjects.Values)
                if (body.TryGetComponent<LanPlayer>(out var player)) { stoneBodies.Add(player); if (player.OwnerClientId == client) found = player; }
            return found;
        }
        // All of them; a new one is there after a fifth of a second.
        internal List<LanPlayer> PlayersShown { get { PlayerShown(ulong.MaxValue - 1); return stoneBodies; } }

        // The body that a carried thing shows at. This computer's own body is not on the Security screen, and what it carries
        // is not either.
        private Transform StoneCarrierShown(ulong client)
        {
            var player = client != NetworkManager.LocalClientId ? PlayerShown(client) : null;
            return player != null ? player.BodyFrame : null;
        }

        // Every computer: the thing in this player's right hand. What the player's own byte names counts only when the boards say that
        // they carry it. The glasses are on the face, and the hand is empty.
        internal byte HandOf(ulong client)
        {
            var player = PvpRunning ? PlayerShown(client) : null;
            if (player == null) return HandRules.Empty;
            byte thing = player.ThingInHand; int find = HandRules.FindIn(thing); var carried = Carried(client);
            return find >= 0 ? finds.Value.Hangs(find, client) ? thing : HandRules.Empty :
                thing == HandRules.Puzzle && carried != StoneThing.None && carried != StoneThing.Glasses ? thing : HandRules.Empty;
        }

        private HandPicture handPicture; private Func<ulong, byte> handShown;

        // The fire room, the colour room, the carried things, the pipes and the gates' locks and keys, after the local player's
        // camera has its place: whose eyes this picture is decides what is in the hand before them and who sees a colour.
        internal void ShowStoneRooms(LanPlayer local)
        {
            if (stoneRooms == null) return;
            stoneCarrierShown ??= StoneCarrierShown; handShown ??= HandOf;
            var board = PvpRunning ? stones.Value : default; var eyes = local.StoneEyesShown();
            bool own = eyes.Client == local.OwnerClientId && !eyes.Away; var hands = own ? local.GateHands : (-1, GateAction.None, 0);
            var boards = new HandPicture.Boards { Stones = board, Gates = gates.Value, Keys = PvpRunning ? gateKeys.Value : default, Finds = PvpRunning ? finds.Value : default };
            handPicture.Show(gateView, findView, boards, NetworkManager.ServerTime.Time, Time.deltaTime, eyes, own, HandOf(eyes.Client), hands, findUseShown ??= FindUseShown, stoneCarrierShown, handShown);
            stoneView.RollInHand(stoneRooms.HoldsRoll);
            stonePipes.Show(board, Time.deltaTime, eyes.View, own, local.CanAttack);
            ShowStun(Time.deltaTime, eyes.Client);
        }

#if UNITY_EDITOR || DEBUG
        internal StoneRoomsView TestStoneRooms => stoneRooms;
        // The right hand before the eyes, and how many right hands the picture has.
        internal HandMotion TestPictureHand => handPicture != null ? handPicture.Hand : default;
        internal int TestHandsShown => (stoneRooms != null && stoneRooms.HandShown ? 1 : 0) + (findView != null && findView.HandShown ? 1 : 0) + (gateView != null && gateView.HandShown ? 1 : 0);
#endif
    }
}
