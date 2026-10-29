using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in two-process fixture. Movement and submissions use the ordinary owner RPC paths.
    public sealed class ExitSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private static readonly string[] Names = { "closed exit blocks both players", "wrong code keeps exit locked",
            "exit still blocks after wrong code", "correct client code opens exit", "both players walk onto landing",
            "landing end wall contains both players", "rejoined client receives open exit", "rejoined client crosses exit" };
        private NetworkManager manager;
        private RoomExitDoor door;
        private RoomCodeTerminal terminal;
        private bool host, acted, checkedPhase, done, stopped, restarted, restartPlaced;
        private int phase = -1, checks, originalPuzzleId = -1;
        private string answer, originalAnswer;
        private ulong firstClient;
        private double restartTime;

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-exitSmoke") < 0) { enabled = false; return; }
            manager = GetComponent<NetworkManager>();
            host = Array.IndexOf(args, "-lanHost") >= 0;
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 55) { Fail("timeout"); return; }
            if (checks == Names.Length) { FinishAndRehost(); return; }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            door = FindAnyObjectByType<RoomExitDoor>();
            terminal = FindAnyObjectByType<RoomCodeTerminal>();
            if (door == null || terminal == null || !terminal.IsSpawned) return;
            answer = CodeSmokeProbe.ReadClueAnswer(terminal);
            if (answer == null) { Fail("translation board is not a valid three-symbol key"); return; }
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            double elapsed = manager.ServerTime.Time - 8;
            if (elapsed < 0) { local.SubmitTestInput(Vector2.zero, 90); return; }
            int nextPhase = (int)(elapsed / 3);
            if (nextPhase >= Names.Length) { Fail("incomplete phases"); return; }
            if (phase != nextPhase)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = nextPhase; acted = checkedPhase = false;
                if (host) Configure();
                if (done) return;
            }
            double within = elapsed - phase * 3;
            bool walkingPhase = phase == 0 || phase == 2 || phase == 4 || phase == 5 || (!host && phase == 7);
            bool reachedLanding = (phase == 4 || phase == 7) && local.transform.position.x >= 17.2f;
            bool walk = walkingPhase && within >= 0.4 && within < 2.2 && !reachedLanding;
            local.SubmitTestInput(walk ? Vector2.up : Vector2.zero, phase == 1 || phase == 3 ? 180 : 90);
            if (!acted && within >= 0.6)
            {
                acted = true;
                if (!host && (phase == 1 || phase == 3))
                {
                    if (!local.SendTestCode(terminal.NetworkObject, phase == 1 ? "0000" : answer, 180))
                    { Fail("owner could not submit code"); return; }
                }
                if (!host && phase == 6) StartCoroutine(Rejoin());
            }
            if (!checkedPhase && within >= 2.7) CheckPhase(local);
        }

        private void Configure()
        {
            ulong id = ClientId();
            if (!manager.ConnectedClients.TryGetValue(id, out var client) || client.PlayerObject == null)
            { Fail("missing client at phase " + phase); return; }
            if (phase == 0) firstClient = id;
            if (phase == 6) return; // Keep the solved session intact while its client leaves and returns.
            Vector3 a = new Vector3(13.5f, 0.1f, -0.65f);
            Vector3 b = new Vector3(13.5f, 0.1f, 0.65f);
            if (phase == 1 || phase == 3)
            { a = new Vector3(12, 0.1f, 2); b = RoomTestRun.Active.Terminal.StandingFeet; }
            if (phase == 5) a.x = b.x = 17.2f;
            if (phase == 7) a.x = 17.2f;
            Place(manager.LocalClient.PlayerObject, a);
            Place(client.PlayerObject, b);
        }

        private void CheckPhase(LanPlayer local)
        {
            if (phase == 0) { originalPuzzleId = terminal.PuzzleId; originalAnswer = answer; }
            if (terminal.PuzzleId != originalPuzzleId || answer != originalAnswer)
            { Fail("puzzle changed before a new hosted run, including reconnect"); return; }
            if (!CheckDoor(phase >= 3)) return;
            if (!host && phase == 1 && local.LastCodeResult != CodeSubmitResult.Wrong)
            { Fail("wrong-code feedback missing"); return; }
            if (!host && phase == 3 && local.LastCodeResult != CodeSubmitResult.Accepted)
            { Fail("accepted-code feedback missing"); return; }
            if (host)
            {
                if (manager.ConnectedClients.Count != 2) { Fail("expected two connected players"); return; }
                if (phase == 6 && ClientId() == firstClient) { Fail("client did not get a new connection ID"); return; }
                foreach (var client in manager.ConnectedClients.Values)
                    if (!CheckPosition(client.PlayerObject.transform.position, client.ClientId)) return;
            }
            else if (!CheckPosition(local.transform.position, manager.LocalClientId)) return;
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-EXIT-SMOKE] phase=" + phase + " " + Names[phase] + " open=" + door.IsOpen +
                " localPosition=" + local.transform.position.ToString("F2") + " puzzleId=" + terminal.PuzzleId +
                " clueAnswer=" + answer);
        }

        private bool CheckDoor(bool open)
        {
            if (door.Terminal != terminal || door.IsOpen != open || terminal.IsSolved != open ||
                door.Label == null || !door.Label.text.Contains(open ? "OPEN" : "LOCKED") || door.DoorLeaf == null)
            { Fail("door/terminal/label state mismatch, expected open=" + open); return false; }
            var colliders = door.DoorLeaf.GetComponentsInChildren<Collider>(true);
            if (colliders.Length == 0) { Fail("door leaf has no collider"); return false; }
            foreach (var collider in colliders)
                if ((collider.enabled && collider.gameObject.activeInHierarchy) == open)
                { Fail("door collision state mismatch, expected open=" + open); return false; }
            // The centre ray avoids both players and ends before the landing end wall.
            Physics.SyncTransforms();
            bool obstructed = Physics.Raycast(new Vector3(14, 1, 0), Vector3.right, out var hit, 2.4f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (obstructed == open || (!open && !hit.transform.IsChildOf(door.DoorLeaf.transform)))
            { Fail("doorway ray does not match door state, expected open=" + open); return false; }
            return true;
        }

        private bool CheckPosition(Vector3 position, ulong id)
        {
            if ((phase == 0 || phase == 2) && (position.x < 14 || position.x > 14.9f))
            { Fail("closed door did not stop moving player " + id + " at " + position); return false; }
            if ((phase == 4 || phase == 7) && (position.x < 16.8f || position.x > 18.5f))
            { Fail("player did not reach landing " + id + " at " + position); return false; }
            if (phase == 5 && (position.x < 18.4f || position.x > 19.25f))
            { Fail("landing end wall did not contain player " + id + " at " + position); return false; }
            if ((phase == 0 || phase == 2 || phase == 4 || phase == 5 || phase == 7) &&
                (position.y < -0.15f || position.y > 0.3f || Mathf.Abs(position.z) > 1.2f))
            { Fail("player left floor/landing " + id + " at " + position); return false; }
            return true;
        }

        private void FinishAndRehost()
        {
            if (host && !stopped && manager.ServerTime.Time >= 33)
            { stopped = true; manager.Shutdown(); }
            if (!manager.IsListening && !manager.ShutdownInProgress)
            {
                if (!host) { Pass("client: locked collision, solve replication, traversal and reconnect"); return; }
                if (!restarted)
                {
                    restarted = true; restartTime = Time.realtimeSinceStartupAsDouble;
                    if (!manager.StartHost()) { Fail("rehost failed"); return; }
                }
            }
            if (!host || !restarted || !manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            door = FindAnyObjectByType<RoomExitDoor>();
            terminal = FindAnyObjectByType<RoomCodeTerminal>();
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            double afterRestart = Time.realtimeSinceStartupAsDouble - restartTime;
            if (!restartPlaced && afterRestart >= 1)
            {
                if (door == null || terminal == null || !terminal.IsSpawned || !CheckDoor(false))
                { if (!done) Fail("rehost did not recreate a locked exit"); return; }
                Place(local.NetworkObject, new Vector3(13.5f, 0.1f, -0.65f));
                restartPlaced = true;
            }
            local.SubmitTestInput(restartPlaced && afterRestart < 2.6 ? Vector2.up : Vector2.zero, 90);
            if (restartPlaced && afterRestart >= 3)
            {
                if (!CheckDoor(false)) return;
                if (local.transform.position.x < 14 || local.transform.position.x > 14.9f)
                { Fail("fresh-session door failed to block movement at " + local.transform.position); return; }
                Pass("host: authoritative collision, solve, landing, reconnect and locked rehost");
            }
        }

        private IEnumerator Rejoin()
        {
            manager.Shutdown();
            while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (!manager.StartClient()) Fail("client restart failed");
        }

        private ulong ClientId()
        { foreach (ulong id in manager.ConnectedClientsIds) if (id != 0) return id; return ulong.MaxValue; }

        private static void Place(NetworkObject player, Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false; player.transform.position = position;
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.Euler(0, 90, 0), player.transform.localScale);
            controller.enabled = true; Physics.SyncTransforms();
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-EXIT-SMOKE] FAIL " + reason); manager.Shutdown(); Application.Quit(2); }

        private void Pass(string result)
        { done = true; Debug.Log("[BPVP-EXIT-SMOKE] PASS phases=8; " + result); Application.Quit(0); }
#endif
    }
}
