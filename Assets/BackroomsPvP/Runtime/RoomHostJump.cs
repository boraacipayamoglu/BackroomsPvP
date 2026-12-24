#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    // Test keys for the host: jump to the places a round uses, so that nobody has to walk there every time (Bora, 2026-12-22).
    // Not part of the game. The host is the server, so nothing is sent, and the host keeps what they carry.
    public sealed partial class RoomTestRun
    {
        // In the order of the keys 1 to 8 and 0.
        public enum HostJump { Seat, Switch, Zone, Fuse, Holding, PaperMap, Exit, Camera, Start, Stones }
        public static readonly string[] HostJumpNames =
            { "the Security seat", "the switch", "the slow zone", "the fuse", "Holding", "the paper map", "the exit", "a camera", "the start", "the stone puzzle" };
        private static readonly Key[] HostJumpKeyList =
            { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit0, Key.Digit9 };
        private const float HostJumpEye = 1.6f;
        private int hostJumpCamera = -1, hostJumpStone = -1;
        private StonePuzzleDeal hostJumpDeal;
        private string hostJumpNote = "";
        private bool hostStoneAnswer;        // P

        // The answer takes the place of the key list: a low window has no room for both.
        internal string HostJumpHelp => (HostStoneAnswer ?? "Test keys: 1 seat, 2 switch, 3 slow zone, 4 fuse,\n5 Holding, 6 map, 7 exit, 8 next camera, 0 start" +
            (StoneSetShown != null ? "\n9 fire, glasses, symbols, sheet, stone wall; P the answer" : "")) + (hostJumpNote.Length > 0 ? "\n" + hostJumpNote : "");

        // For a try of the puzzle without its clues, and without a search for the two things in the 15 item places.
        private string HostStoneAnswer
        {
            get
            {
                var set = StoneSetShown; var board = stones.Value;
                if (!hostStoneAnswer || set == null || stoneDeal == null || !board.Active) return null;
                string Lies(string what, StoneThing thing, Vector3 at, int spot) => board.Lies(thing) && (at - set.Spot(spot)).sqrMagnitude < 0.01f ? what + set.SpotNames[spot] + ". " : "";
                string things = Lies("Glasses: ", StoneThing.Glasses, board.GlassesAt, stoneDeal.GlassesSpot) + Lies("Rolled sheet: ", StoneThing.Sheet, board.SheetAt, stoneDeal.SheetSpot);
                return "Answer: " + set.PlaceNames[stoneDeal.Place] + ", column " + (stoneDeal.Column + 1) + ", row " + (stoneDeal.Row + 1) + " (from the top left)" +
                    (things.Length > 0 ? "\n" + things : "") + "\n9 the next place, P the test keys again";
            }
        }

        internal void HostJumpKeys(Keyboard keyboard)
        {
            if (!Debug.isDebugBuild || !IsSpawned || !IsHost || !PvpRunning) return;
            for (int i = 0; i < HostJumpKeyList.Length; i++)
                if (keyboard[HostJumpKeyList[i]].wasPressedThisFrame) TryHostJump((HostJump)i);
            if (keyboard.pKey.wasPressedThisFrame) hostStoneAnswer = !hostStoneAnswer;
        }

        public bool TryHostJump(HostJump to)
        {
            if (!Debug.isDebugBuild || !IsSpawned || !IsHost || !PvpRunning) return false;
            var body = NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            var player = body != null ? body.GetComponent<LanPlayer>() : null;
            if (player == null || !player.IsSpawned || player.RejoinedSpectator || !player.Life.IsFree || player.UsingCctvStation || player.CodeWindowOpen)
            { hostJumpNote = "No jump: you are not free to move."; return false; }
            if (!HostJumpPlace(to, player, out var feet, out var look, out string name))
            { hostJumpNote = "No free place at " + name + "."; return false; }
            player.ResetForRunOnServer(feet);
            var flat = look - feet; flat.y = 0;
            if (flat.magnitude > 0.5f)
                player.FaceForTest(Quaternion.LookRotation(flat).eulerAngles.y,
                    -Mathf.Atan2(look.y - (feet.y + HostJumpEye), flat.magnitude) * Mathf.Rad2Deg);
            hostJumpNote = "Jumped to " + name + ".";
            return true;
        }

        // The place to stand for a jump and the thing to face there. A place with no thing to face keeps the view's direction.
        private bool HostJumpPlace(HostJump to, LanPlayer player, out Vector3 feet, out Vector3 look, out string name)
        {
            name = HostJumpNames[(int)to]; feet = look = player.transform.position;
            var rooms = Session.Rooms; var floor = rooms.ShownLayout;
            bool faces = true;
            switch (to)
            {
                case HostJump.Seat: feet = CctvStationUsePosition; look = Devices.CctvPose.position; break;
                case HostJump.Switch:
                    if (defenseView == null) return false;
                    feet = Devices.DefenseSwitch.position + Devices.DefenseSwitch.forward * 1.65f; look = defenseView.SwitchTarget.transform.position; break;
                case HostJump.Fuse:
                    if (defenseView == null) return false;
                    feet = Devices.DefenseFuse.position + Devices.DefenseFuse.forward * 1.65f; look = defenseView.FuseTarget.transform.position; break;
                case HostJump.Zone:
                    if (defenseView == null) return false;
                    feet = defenseView.Zone.transform.position; faces = false; break;
                case HostJump.Holding:
                    if (!rooms.TryGetHoldingPosition(0, out var hold)) return false;
                    feet = hold + Vector3.back * 1.5f; look = hold + Vector3.up; break;
                case HostJump.PaperMap:
                {
                    var home = MapHome(Lobby.Layout);
                    feet = home.position + home.rotation * Vector3.forward * 1.1f; look = home.position; break;
                }
                case HostJump.Exit:
                    feet = Exit.transform.TransformPoint(new Vector3(13.15f, 0.1f, 0)); look = Exit.transform.TransformPoint(new Vector3(17.3f, 1.3f, 0));
                    // On a floor with the stone puzzle the key opens the door by hand, so the jump lands within reach of it.
                    if (StoneSetShown != null && ExitLeaf != null && ExitLeaf.GetComponentInChildren<Collider>(true) is Collider leaf)
                    {
                        Vector3 door = Exit.transform.InverseTransformPoint(leaf.bounds.center);
                        feet = Exit.transform.TransformPoint(new Vector3(door.x - 1, 0, door.z)); feet.y = Exit.transform.TransformPoint(new Vector3(13.15f, 0.1f, 0)).y;
                        look = Exit.transform.TransformPoint(new Vector3(door.x, 0, door.z)); look.y = feet.y + 1.2f;
                    }
                    break;
                case HostJump.Camera:
                {
                    // Each press goes to the next camera: the place it looks at, facing the camera.
                    var cameras = rooms.CctvCameras;
                    if (cameras == null || !cameras.IsValid || !CctvReady) { name = "a camera (this floor shows none)"; return false; }
                    hostJumpCamera = (hostJumpCamera + 1) % cameras.Feeds.Length;
                    var eye = cameras.Anchor(hostJumpCamera);
                    name = "camera " + (hostJumpCamera + 1) + " " + cameras.FeedName(hostJumpCamera);
                    feet = eye.position + eye.forward * ((eye.position.y - 1) / -eye.forward.y); look = eye.position; break;
                }
                case HostJump.Stones:
                {
                    // Each press goes to the puzzle's next place, in the order of the work: the fire, the glasses, the symbols,
                    // the rolled sheet, the stone wall. A thing that somebody carries or has used is left out.
                    var set = StoneSetShown; var board = stones.Value;
                    if (set == null || stoneDeal == null || !board.Active) { name = "the stone puzzle (this floor has none)"; return false; }
                    if (hostJumpDeal != stoneDeal) { hostJumpDeal = stoneDeal; hostJumpStone = -1; }
                    hostJumpStone = (hostJumpStone + 1) % 5;
                    if (hostJumpStone == 1 && !board.Lies(StoneThing.Glasses) || hostJumpStone == 3 && !board.Lies(StoneThing.Sheet)) hostJumpStone++;
                    if (hostJumpStone == 1 || hostJumpStone == 3)
                    {
                        // Beside it, on the first of eight sides with room for a body.
                        var thing = hostJumpStone == 1 ? StoneThing.Glasses : StoneThing.Sheet; var at = hostJumpStone == 1 ? board.GlassesAt : board.SheetAt;
                        name = StoneSet.NameOf(thing); look = at + Vector3.up * (hostJumpStone == 1 ? 0.2f : 0.4f);
                        for (int turn = 0; turn < 8; turn++)
                        {
                            feet = at + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * 0.9f;
                            if (HostJumpFree(ref feet)) return true;
                        }
                        return false;
                    }
                    var wall = hostJumpStone == 0 ? set.Fire : hostJumpStone == 2 ? set.Colours : set.Places[stoneDeal.Place];
                    name = hostJumpStone == 0 ? "the fire" : hostJumpStone == 2 ? "the symbols" : "the stone wall";
                    feet = wall.TransformPoint(0, 0.1f, -1.2f); look = wall.TransformPoint(0, hostJumpStone == 2 ? 1.5f : 1.2f, 0);
                    break;
                }
                default:
                    if (!(floor != null ? floor.TryGetEntry(Lobby, player.OwnerClientId, out feet) : rooms.PvpEntries.TryGetPosition(Lobby, player.OwnerClientId, out feet)))
                        return false;
                    faces = false; break;
            }
            var wanted = feet;
            bool landed = HostJumpFree(ref feet);
            foreach (float away in new[] { 0.6f, 1f, 1.5f })
                for (int i = 0; i < 8 && !landed; i++)
                {
                    var beside = wanted + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * away;
                    var from = new Vector3(wanted.x, 1, wanted.z);
                    if (Physics.Linecast(from, new Vector3(beside.x, 1, beside.z), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    if (HostJumpFree(ref beside)) { feet = beside; landed = true; }
                }
            if (!faces) look = feet;
            return landed;
        }

        // Floor under the place and room for a body there. Other players do not count: a jump may land beside them.
        private static bool HostJumpFree(ref Vector3 feet)
        {
            float floor = float.NaN;
            foreach (var hit in Physics.RaycastAll(new Vector3(feet.x, 1.4f, feet.z), Vector3.down, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<LanPlayer>() == null && (float.IsNaN(floor) || hit.point.y > floor)) floor = hit.point.y;
            if (float.IsNaN(floor) || floor > 0.3f) return false;
            var at = new Vector3(feet.x, floor + 0.1f, feet.z);
            foreach (var hit in Physics.OverlapCapsule(at + Vector3.up * 0.35f, at + Vector3.up * 1.6f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.GetComponentInParent<LanPlayer>() == null) return false;
            feet = at;
            return true;
        }
    }
}
#endif
