#if UNITY_EDITOR || DEBUG
using Unity.Netcode;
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
        private int hostKey = -1, hostLock = -1;      // K: the last gate key, and the last side of a locked gate (two for each gate)
        private int hostFind = -1;           // J: the last find
        private PipeMouth hostPipe;
        private bool hostAtPipes;            // L was the last of the jump keys
        private Vector3 hostPipeBody;
        private string hostJumpNote = "";
        private bool hostStoneAnswer;        // P

        // The answer takes the place of the key list, and so do the lines of L: a low window has no room for both.
        internal string HostJumpHelp
        {
            get
            {
                string answer = HostStoneAnswer, note = hostJumpNote.Length > 0 && (answer == null || !hostAtPipes) ? "\n" + hostJumpNote : "";
                return (answer ?? (hostAtPipes ? "Test keys: L the next end of a pipe, the others as before" :
                    "Test keys: 1 seat, 2 switch, 3 slow zone, 4 fuse,\n5 Holding, 6 map, 7 exit, 8 next camera, 0 start" +
                    (StoneSetShown != null ? "\n9 stone puzzle, P answer, L pipes, K gate keys, J finds" : ""))) + note;
            }
        }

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
            if (keyboard.pKey.wasPressedThisFrame) SwitchHostAnswer();
            if (keyboard.lKey.wasPressedThisFrame) TryHostPipe();
            if (keyboard.kKey.wasPressedThisFrame) TryHostKey();
            if (keyboard.jKey.wasPressedThisFrame) TryHostFind();
        }

        public void SwitchHostAnswer() => hostStoneAnswer = !hostStoneAnswer;

        public bool TryHostJump(HostJump to)
        {
            hostAtPipes = false;
            if (!HostJumpReady(out var player)) return false;
            if (!HostJumpPlace(to, player, out var feet, out var look, out string name))
            { hostJumpNote = "No free place at " + name + "."; return false; }
            player.ResetForRunOnServer(feet); HostJumpFace(player, feet, look);
            hostJumpNote = "Jumped to " + name + ".";
            return true;
        }

        private bool HostJumpReady(out LanPlayer player)
        {
            player = null;
            if (!Debug.isDebugBuild || !IsSpawned || !IsHost || !PvpRunning) return false;
            var body = NetworkManager.LocalClient != null ? NetworkManager.LocalClient.PlayerObject : null;
            player = body != null ? body.GetComponent<LanPlayer>() : null;
            if (player != null && HostJumpFreeToMove(player) && !player.CodeWindowOpen) return true;
            hostJumpNote = "No jump: you are not free to move."; return false;
        }

        private static bool HostJumpFreeToMove(LanPlayer player) => player.IsSpawned && !player.RejoinedSpectator && player.Life.IsFree && !player.UsingCctvStation;

        // The player's own computer turns the view to that point.
        private static void HostJumpFace(LanPlayer player, Vector3 feet, Vector3 look)
        {
            var flat = look - feet; flat.y = 0;
            if (flat.magnitude > 0.5f)
                player.FaceForTest(Quaternion.LookRotation(flat).eulerAngles.y,
                    -Mathf.Atan2(look.y - (feet.y + HostJumpEye), flat.magnitude) * Mathf.Rad2Deg);
        }

        // L, for one person with four windows (decision 135): the host and the first free friend stand at the two ends of a pipe and
        // look at them. The host goes on to the next end with each press; the others stay where they are.
        private static readonly string[] HostPipeNames = { "", "the fire", "the symbols, left pipe", "the symbols, right pipe", "the stone wall" };

        public bool TryHostPipe()
        {
            if (!HostJumpReady(out var player)) return false;
            var set = StoneSetShown; var board = stones.Value;
            if (set == null || stoneDeal == null || !board.Active) { hostJumpNote = "No jump: this floor has no pipes."; return false; }
            LanPlayer friend = null;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (friend == null && client.PlayerObject != null && client.PlayerObject.TryGetComponent<LanPlayer>(out var other) && other != player &&
                    HostJumpFreeToMove(other) && AssignedRole(other.OwnerClientId) == VoiceRole.Survivor) friend = other;
            if (friend == null) { hostJumpNote = "No jump: no other survivor is free to move."; return false; }
            hostPipe = hostPipe == PipeMouth.Stone ? PipeMouth.Fire : hostPipe + 1; hostAtPipes = true; hostStoneAnswer = false;
            // The host knows where the second pipe will come out.
            bool blocked = board.Pipe == 0 && hostPipe >= PipeMouth.Out; board.Pipe = (byte)(stoneDeal.Place + 1);
            var far = StoneSet.OtherEnd(hostPipe);
            if (!HostPipePlace(set, board, hostPipe, out var feet, out var mouth) || !HostPipePlace(set, board, far, out var friendFeet, out _))
            { hostJumpNote = "No free place at the two ends of a pipe."; return false; }
            player.ResetForRunOnServer(feet); HostJumpFace(player, feet, mouth); friend.ResetForRunOnServer(friendFeet);
            hostJumpNote = "You: " + HostPipeNames[(int)hostPipe] + ". Player " + friend.OwnerClientId + ": " + HostPipeNames[(int)far] + "." +
                (blocked ? "\nThis pipe is still in the wall. A survivor must search there first: hold E for " + StoneRules.SearchSeconds + " seconds." : "");
            return true;
        }

        // K (decision 136): a survivor without a gate key goes to the next one that lies somewhere. With a key, or as the monster, the
        // host goes to the next locked gate: first to one side of it, then to the other. With a wedge in the hand (decision 137) it goes to
        // the next gate that takes the wedge, and as the monster also to a wedged one.
        public bool TryHostKey()
        {
            hostAtPipes = false;
            if (!HostJumpReady(out var player)) return false;
            var set = GateSet; var keys = gateKeys.Value; Vector3 feet;
            if (set == null || !keys.Active) { hostJumpNote = "No jump: this floor has no gate keys."; return false; }
            bool monster = IsMonster(player), wedges = !monster && FindRules.KindOf(HandRules.FindIn(player.ThingInHand)) == FindKind.Wedge;
            for (int next = 1; !monster && !wedges && keys.Of(player.OwnerClientId) == 0 && next <= GateRules.Keys; next++)
            {
                int key = (hostKey + next + GateRules.Keys) % GateRules.Keys;
                if (!keys.Lies(key)) continue;
                hostKey = key;
                return HostJumpBeside(player, keys[key].At, "a gate key");
            }
            int sides = set.Count * 2;
            for (int next = 1; next <= sides; next++)
            {
                int side = (hostLock + next + sides) % sides, gate = side / 2;
                bool locked = gates.Value.Locked(gate), wedged = finds.Value.InGate(gate) >= 0;
                if (wedges ? locked || wedged || gates.Value.Broken(gate) || GateLift(gate) > 0 : !locked && !(monster && wedged)) continue;
                hostLock = side;
                var root = set.Gates[gate].Bars.parent;
                Vector3 at = locked ? set.LockAt(gate) : set.WedgeAt(gate), way = root.forward * (side % 2 == 0 ? 1 : -1);
                feet = at + way * 0.9f - (locked ? Vector3.zero : root.right * 0.35f);
                if (!HostJumpFree(ref feet)) continue;
                player.ResetForRunOnServer(feet); HostJumpFace(player, feet, at);
                hostJumpNote = "Jumped to the " + (locked ? "locked " : wedged ? "wedged " : "") + "gate " + set.Gates[gate].Name + (side % 2 == 0 ? ". K again: its other side." : ", the other side.");
                return true;
            }
            hostJumpNote = wedges ? "No jump: no gate takes the wedge." : "No jump: no gate is locked any more.";
            return false;
        }

        // J (decision 137): the next find that lies somewhere, looked at, so that E takes it. With the stun gun in the hand: 3 m before the monster.
        public bool TryHostFind()
        {
            hostAtPipes = false;
            if (!HostJumpReady(out var player)) return false;
            var board = finds.Value;
            if (FindRules.KindOf(HandRules.FindIn(player.ThingInHand)) == FindKind.StunGun && PlayerShown(Lobby.Monster) is LanPlayer monster && HostJumpFreeToMove(monster) &&
                HostJumpBeside(player, monster.transform.position, "the monster", 3, 1.3f)) return true;
            for (int next = 1; next <= FindRules.Total; next++)
            {
                int find = (hostFind + next + FindRules.Total) % FindRules.Total;
                if (!board.Lies(find)) continue;
                hostFind = find;
                return HostJumpBeside(player, board[find].At, FindSet.NameOf(FindRules.KindOf(find)));
            }
            hostJumpNote = "No jump: nothing to find lies on this floor.";
            return false;
        }

        // Beside a thing on the floor, with a free look at it.
        private bool HostJumpBeside(LanPlayer player, Vector3 thing, string name, float away = 0.9f, float high = 0.1f)
        {
            for (int turn = 0; turn < 8; turn++)
            {
                var feet = thing + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * away;
                Vector3 eye = feet + Vector3.up * HostJumpEye;
                // A body is in the way of a look at its middle: the line ends before it.
                if (!HostJumpFree(ref feet) || !StoneSet.Clear(eye, Vector3.MoveTowards(thing + Vector3.up * high, eye, away > 1 ? 0.5f : 0))) continue;
                player.ResetForRunOnServer(feet); HostJumpFace(player, feet, thing + Vector3.up * (high > 1 ? high : 0));
                hostJumpNote = "Jumped to " + name + ".";
                return true;
            }
            hostJumpNote = "No free place at " + name + ".";
            return false;
        }

        // Near enough to talk into the pipe and to knock on it.
        private static bool HostPipePlace(StoneSet set, in StoneBoard board, PipeMouth end, out Vector3 feet, out Vector3 mouth)
        {
            feet = default;
            if (!set.MouthAt(board, end, out mouth)) return false;
            feet = mouth - set.PipeOf(board, end).forward * 0.7f;
            return HostJumpFree(ref feet);
        }

        // Every computer, every frame: the own player that L has put before the end of a pipe looks at it. The host cannot turn a
        // friend's view, and a test key has no message of its own.
        internal void HostPipeView(LanPlayer own)
        {
            Vector3 at = own.transform.position, from = hostPipeBody; hostPipeBody = at;
            var set = StoneSetShown;
            float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
            if (!Debug.isDebugBuild || !IsSpawned || !PvpRunning || set == null || Flat(at, from) < 1.5f) return;
            for (var end = PipeMouth.Fire; end <= PipeMouth.Stone; end++)
                if (HostPipePlace(set, stones.Value, end, out var feet, out var mouth) && Flat(at, feet) < 0.1f) HostJumpFace(own, at, mouth);
        }

        // Four windows on one computer ring together, so after L the host's window says who heard the last knock. Never without L:
        // in a real round the host may be the monster.
        private void NoteHostKnock(PipeMouth end)
        {
            if (!hostAtPipes) return;
            string Heard(PipeMouth mouth)
            {
                string names = "";
                if (TryGetPipeMouth(mouth, out var at) && NetworkManager.TryGetComponent<LanVoice>(out var voice))
                    foreach (ulong id in NetworkManager.ConnectedClientsIds)
                        if (voice.HearsAtPipe(id, at)) names += (names.Length > 0 ? ", " : "") + (id == NetworkManager.LocalClientId ? "you" : "Player " + id);
                return HostPipeNames[(int)mouth] + ": " + (names.Length > 0 ? names : "nobody");
            }
            hostJumpNote = "Last knock heard at " + Heard(end) + "; at " + Heard(StoneSet.OtherEnd(end));
        }

        // A new round or floor: the keys begin again, and nothing tells of the round before.
        private void ForgetHostJumps()
        {
            hostJumpCamera = hostJumpStone = hostKey = hostLock = hostFind = -1;
            hostPipe = PipeMouth.None; hostAtPipes = hostStoneAnswer = false; hostJumpNote = "";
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
