using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in fixture: real owner RPCs, server movement and completion detection; no keyboard or microphone.
    public sealed class RunSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private static readonly Vector3 PanelPosition = new Vector3(-6.9f, 0.1f, 3);
        private static readonly Vector3 TerminalPosition = new Vector3(10, 0.1f, -3);
        private static readonly string[] Names = { "locked landing cannot finish", "client solves terminal",
            "first client crossing finishes everyone", "completed gameplay frozen and client restart rejected",
            "host restart preserves connections and changes puzzle", "stale requests and previous answer cannot solve restarted run",
            "fresh movement and panel requests work", "client solves the second run",
            "first host crossing finishes everyone", "rejoined client receives completed state",
            "second restart preserves rejoined players", "fresh movement and no restart while running" };
        private NetworkManager manager;
        private RoomTestRun run;
        private RoomCodeTerminal terminal;
        private RoomExitDoor door;
        private RoomSwitch panel;
        private bool host, acted, actedAgain, checkedPhase, done, sampled;
        private int phase = -1, checks, repliesBefore;
        private readonly int[] puzzleIds = { -1, -1, -1 };
        private readonly string[] answers = new string[3];
        private string answer;
        private ulong originalClient, originalObject, originalHostObject;
        private ulong rejoinedClient, rejoinedObject, localClient, localObject;
        private Vector3 phasePosition;

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-runSmoke") < 0) { enabled = false; return; }
            manager = GetComponent<NetworkManager>();
            host = Array.IndexOf(args, "-lanHost") >= 0;
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 50) { Fail("timeout"); return; }
            if (checks == Names.Length)
            {
                if (manager.ServerTime.Time >= (host ? 45.5 : 44.5))
                    Pass(host ? "server completion, freeze, two resets and stable ownership" :
                        "replication, stale request rejection, reconnect and continued ownership");
                return;
            }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            run = RoomTestRun.Active;
            terminal = FindAnyObjectByType<RoomCodeTerminal>();
            door = FindAnyObjectByType<RoomExitDoor>();
            panel = FindAnyObjectByType<RoomSwitch>();
            if (run == null || !run.IsSpawned || terminal == null || !terminal.IsSpawned ||
                door == null || panel == null || !panel.IsSpawned) return;
            answer = CodeSmokeProbe.ReadClueAnswer(terminal);
            if (answer == null) { Fail("translation board is not a valid three-symbol key"); return; }
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            double elapsed = manager.ServerTime.Time - 8;
            if (elapsed < 0) { local.SubmitTestInput(Vector2.zero, 90); return; }
            int next = (int)(elapsed / 3);
            if (next >= Names.Length) { Fail("incomplete phases"); return; }
            if (phase != next)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = next; acted = actedAgain = sampled = checkedPhase = false;
                if (host) Configure();
                if (done) return;
            }
            double within = elapsed - phase * 3;
            bool crossing = (!host && phase == 2) || (host && phase == 8);
            bool freshMovement = (!host && phase == 6) || (phase == 11);
            bool walking = within >= 0.5 && within < (crossing ? 2.3 : 1.4) && (crossing || freshMovement);
            float yaw = !host && (phase == 1 || phase == 3 || phase == 5 || phase == 7) ? 180 : 90;
            local.SubmitTestInput(walking ? Vector2.up : Vector2.zero, yaw);
            if (!sampled && within >= 0.35)
            {
                sampled = true; phasePosition = local.transform.position; repliesBefore = local.CodeReplyCount;
            }
            if ((phase == 3 || phase == 5) && within >= 0.7 && within < 2.3)
                local.SendTestStaleMovement(phase == 3 ? run.Stamp : 2u, Vector2.up, 270);
            if (!acted && within >= 0.6)
            {
                acted = true;
                Act(local);
                if (done) return;
            }
            if (!host && phase == 5 && !actedAgain && within >= 1.5)
            {
                actedAgain = true;
                // Check stale traffic before deliberately requesting fresh feedback with the previous answer.
                if (local.CodeReplyCount != repliesBefore || local.LastCodeResult != CodeSubmitResult.None || terminal.IsSolved)
                { Fail("stale correct-code request or feedback affected the new run"); return; }
                if (!local.SendTestCode(terminal.NetworkObject, answers[0], 180))
                { Fail("previous-answer request with current stamp was not sent"); return; }
            }
            if (!checkedPhase && within >= 2.7) Check(local);
        }

        private void Configure()
        {
            if (!manager.ConnectedClients.TryGetValue(ClientId(), out var client) || client.PlayerObject == null)
            { Fail("missing client in phase " + phase); return; }
            var player = manager.LocalClient.PlayerObject;
            if (phase == 0)
            {
                originalClient = client.ClientId; originalObject = client.PlayerObject.NetworkObjectId;
                originalHostObject = player.NetworkObjectId;
                Place(player, PanelPosition, 90);
                Place(client.PlayerObject, new Vector3(17, 0.1f, 0), 90);
            }
            else if (phase == 1 || phase == 7)
            {
                Place(player, PanelPosition, 90);
                Place(client.PlayerObject, TerminalPosition, 180);
            }
            else if (phase == 2)
                Place(client.PlayerObject, new Vector3(13.5f, 0.1f, 0.65f), 90);
            else if (phase == 3 || phase == 5)
            {
                // Both requests are in reach, so rejection cannot be explained only by distance.
                Place(player, PanelPosition, 90);
                Place(client.PlayerObject, TerminalPosition, 180);
            }
            else if (phase == 6)
            {
                Place(player, PanelPosition, 90);
                Place(client.PlayerObject, LegacySpawnExpected(1), 90);
            }
            else if (phase == 8)
            {
                Place(player, new Vector3(13.5f, 0.1f, -0.65f), 90);
                Place(client.PlayerObject, LegacySpawnExpected(1), 90);
            }
        }

        private void Act(LanPlayer local)
        {
            if (phase == 0)
            {
                localClient = manager.LocalClientId; localObject = local.NetworkObjectId;
                if (host && !local.SendTestInteraction(panel.NetworkObject, 90)) Fail("initial panel request failed");
                if (!host && !local.TryToggleFlashlight()) Fail("initial flashlight request failed");
            }
            else if (!host && (phase == 1 || phase == 7))
            {
                if (!local.SendTestCode(terminal.NetworkObject, answer, 180)) Fail("fresh code request failed");
            }
            else if (phase == 3 || phase == 5)
            {
                uint stamp = phase == 3 ? run.Stamp : 2u;
                if (host) local.SendTestStaleInteraction(stamp, panel.NetworkObject, 90);
                // The current correct answer would solve if the stale-stamp guard were broken.
                else local.SendTestStaleCode(phase == 3 ? stamp : 3u, terminal.NetworkObject, answer, 180);
                local.SendTestStaleFlashlight(stamp);
                if (host && phase == 5)
                    foreach (var connected in manager.ConnectedClients.Values)
                        connected.PlayerObject.GetComponent<LanPlayer>().SendTestStaleCodeFeedback(3u);
                if (!host && run.TryRestart()) Fail("client restarted run");
            }
            else if (host && (phase == 4 || phase == 10))
            {
                if (!run.TryRestart()) Fail("host restart rejected");
            }
            else if (host && phase == 6)
            {
                if (!local.SendTestInteraction(panel.NetworkObject, 90)) Fail("fresh panel request failed");
            }
            else if (!host && phase == 9) StartCoroutine(Rejoin());
            else if (phase == 11 && run.TryRestart()) Fail("running test allowed a restart");
        }

        private void Check(LanPlayer local)
        {
            if (run.Finale.Started) { Fail("neutral technical test started PvP escape timer"); return; }
            int puzzleRun = phase < 4 ? 0 : phase < 10 ? 1 : 2;
            if (phase == 0 || phase == 4 || phase == 10)
            {
                puzzleIds[puzzleRun] = terminal.PuzzleId; answers[puzzleRun] = answer;
                if (puzzleRun == 0 && (terminal.PuzzleId != 0 || answer != "0120"))
                { Fail("initial explicit puzzle ID 0 did not reproduce the leading-zero clue on this peer"); return; }
                if (puzzleRun > 0 && (puzzleIds[puzzleRun] == puzzleIds[puzzleRun - 1] || answers[puzzleRun] == answers[puzzleRun - 1]))
                { Fail("restart did not change the puzzle mapping and answer"); return; }
            }
            if (terminal.PuzzleId != puzzleIds[puzzleRun] || answer != answers[puzzleRun])
            { Fail("puzzle changed during a run, including reconnect"); return; }
            uint expectedStamp = phase < 2 ? 2u : phase < 4 ? 3u : phase < 8 ? 4u : phase < 10 ? 5u : 6u;
            bool complete = phase == 2 || phase == 3 || phase == 8 || phase == 9;
            bool solved = phase == 1 || complete || phase == 7;
            bool panelOn = phase < 4 || (phase >= 6 && phase < 10);
            if (run.Stamp != expectedStamp || run.IsComplete != complete || local.InputStamp != expectedStamp)
            { Fail("run stamp/complete/owner input mismatch expected=" + expectedStamp + " actual=" + run.Stamp + "/" + local.InputStamp); return; }
            if (terminal.IsSolved != solved || door.IsOpen != solved || panel.IsOn != panelOn ||
                door.DoorLeaf == null || door.DoorLeaf.activeSelf == solved)
            { Fail("puzzle, exit or panel reset mismatch"); return; }
            bool lightOn = !host && phase < 9;
            if (local.FlashlightIsOn != lightOn) { Fail("flashlight choice changed unexpectedly"); return; }
            if (phase == 3 || phase == 5)
            {
                int expectedReplies = repliesBefore + (!host && phase == 5 ? 1 : 0);
                if (FlatDistance(local.transform.position, phasePosition) > 0.035f || local.CodeReplyCount != expectedReplies)
                { Fail("blocked movement or code feedback leaked across state boundary"); return; }
                if (!host && phase == 5 && local.LastCodeResult != CodeSubmitResult.Wrong)
                { Fail("previous answer was not rejected with current-run Wrong feedback"); return; }
            }
            if (phase == 0 && !host && local.transform.position.x < 16.5f)
            { Fail("locked landing precondition was not exercised"); return; }
            if ((phase == 2 && !host) || (phase == 8 && host))
            {
                if (local.transform.position.x < 16.5f || local.transform.position.x > 17)
                { Fail("completion did not stop the first crossing player"); return; }
            }
            if ((phase == 6 && !host) || phase == 11)
            {
                if (FlatDistance(local.transform.position, phasePosition) < 2)
                { Fail("fresh movement did not work after restart"); return; }
            }
            if (phase == 4 || phase == 10)
            {
                int slot = host ? 0 : 1;
                if (FlatDistance(local.transform.position, LegacySpawnExpected(slot)) > 0.03f ||
                    local.LastCodeResult != CodeSubmitResult.None)
                { Fail("restart did not restore spawn slot or clear feedback"); return; }
            }
            if (host)
            {
                if (manager.ConnectedClients.Count != 2 || local.NetworkObjectId != originalHostObject)
                { Fail("host connection/object changed during restart"); return; }
                ulong id = ClientId();
                if (!manager.ConnectedClients.TryGetValue(id, out var remote) || remote.PlayerObject == null)
                { Fail("missing remote player"); return; }
                if (phase < 9 && (id != originalClient || remote.PlayerObject.NetworkObjectId != originalObject))
                { Fail("restart recreated the remote connection/player"); return; }
                if (phase == 9)
                {
                    if (id == originalClient || remote.PlayerObject.NetworkObjectId == originalObject)
                    { Fail("client did not reconnect with a new connection/player"); return; }
                    rejoinedClient = id; rejoinedObject = remote.PlayerObject.NetworkObjectId;
                }
                if (phase > 9 && (id != rejoinedClient || remote.PlayerObject.NetworkObjectId != rejoinedObject))
                { Fail("second restart recreated the rejoined player"); return; }
                foreach (var connected in manager.ConnectedClients.Values)
                {
                    if (connected.PlayerObject.OwnerClientId != connected.ClientId)
                    { Fail("player ownership changed"); return; }
                    if (phase == 4 || phase == 10)
                    {
                        int slot = connected.ClientId == NetworkManager.ServerClientId ? 0 : 1;
                        if (FlatDistance(connected.PlayerObject.transform.position, LegacySpawnExpected(slot)) > 0.03f)
                        { Fail("server spawn-slot reset mismatch"); return; }
                    }
                }
            }
            else if (phase < 9 && (manager.LocalClientId != localClient || local.NetworkObjectId != localObject))
            { Fail("local identity changed before deliberate reconnect"); return; }
            else if (phase == 9)
            {
                if (manager.LocalClientId == localClient || local.NetworkObjectId == localObject ||
                    FlatDistance(local.transform.position, LegacySpawnExpected(1)) > 0.03f)
                { Fail("completed-state rejoin failed"); return; }
                localClient = manager.LocalClientId; localObject = local.NetworkObjectId;
            }
            else if (phase > 9 && (manager.LocalClientId != localClient || local.NetworkObjectId != localObject))
            { Fail("second restart changed local identity"); return; }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-RUN-SMOKE] phase=" + phase + " " + Names[phase] + " stamp=" + run.Stamp +
                " complete=" + run.IsComplete + " local=" + manager.LocalClientId + " object=" + local.NetworkObjectId +
                " position=" + local.transform.position.ToString("F2") + " puzzleId=" + terminal.PuzzleId + " clueAnswer=" + answer);
        }

        private IEnumerator Rejoin()
        {
            manager.Shutdown();
            while (manager.IsListening || manager.ShutdownInProgress) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (!manager.StartClient()) Fail("rejoin failed");
        }

        private ulong ClientId()
        { foreach (ulong id in manager.ConnectedClientsIds) if (id != NetworkManager.ServerClientId) return id; return ulong.MaxValue; }

        private static float FlatDistance(Vector3 a, Vector3 b)
        { a.y = b.y = 0; return Vector3.Distance(a, b); }

        private static void Place(NetworkObject player, Vector3 position, float yaw)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.Euler(0, yaw, 0), player.transform.localScale);
            controller.enabled = true; Physics.SyncTransforms();
        }

        // Independent expected positions for the unchanged original greybox fixture.
        private static Vector3 LegacySpawnExpected(int slot) =>
            new Vector3(slot % 2 == 0 ? -12 : -9, 0.1f, slot < 2 ? -2 : 2);

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-RUN-SMOKE] FAIL phase=" + phase + " " + reason); manager.Shutdown(); Application.Quit(2); }

        private void Pass(string result)
        { done = true; Debug.Log("[BPVP-RUN-SMOKE] PASS phases=12; " + result); Application.Quit(0); }
#endif
    }
}
