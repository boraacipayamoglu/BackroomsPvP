using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BackroomsPvP
{
    // Opt-in two-process fixture. Calls the normal owner/server RPC path; no keyboard or microphones.
    public sealed class CodeSmokeProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private Vector3 Near => terminal.StandingFeet;
        private Vector3 Away => Near+Vector3.forward*5;
        private static readonly string[] Names = { "join starts unsolved", "wrong code stays unsolved",
            "short code rejected", "letter code rejected", "distance rejected", "south wall blocks request",
            "looking away rejected", "non-owner and wrong target rejected", "non-finite aim rejected",
            "burst limits second request", "client solves", "wrong code cannot clear solved",
            "new client object receives solved", "host gets private already-solved reply" };

        private NetworkManager manager;
        private RoomCodeTerminal terminal;
        private GameObject outsideSupport;
        private bool host, acted, actedAgain, checkedPhase, done, stopped, restarted, restartSubmitted;
        private int phase = -1, checks, replyBaseline, originalPuzzleId = -1;
        private string answer, originalAnswer;
        private ulong firstClient;
        private double restartTime;

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (!Debug.isDebugBuild || Array.IndexOf(args, "-codeSmoke") < 0) { enabled = false; return; }
            manager = GetComponent<NetworkManager>();
            host = Array.IndexOf(args, "-lanHost") >= 0;
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            if (done) return;
            if (Time.realtimeSinceStartupAsDouble > 65) { Fail("timeout"); return; }
            if (checks == Names.Length) { FinishAndRehost(); return; }
            if (!manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            terminal = FindAnyObjectByType<RoomCodeTerminal>();
            if (terminal == null || !terminal.IsSpawned) return;
            answer = ReadClueAnswer(terminal);
            if (answer == null) { Fail("translation board is not a valid three-symbol key"); return; }
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            local.SubmitTestInput(Vector2.zero, phase == 5 ? 0 : 180);
            double elapsed = manager.ServerTime.Time - 8;
            if (elapsed < 0) return;
            int nextPhase = (int)(elapsed / 3);
            if (nextPhase >= Names.Length) { Fail("incomplete phases"); return; }
            if (phase != nextPhase)
            {
                if (phase >= 0 && !checkedPhase) { Fail("missed phase " + phase); return; }
                phase = nextPhase; acted = actedAgain = checkedPhase = false;
                replyBaseline = local.CodeReplyCount;
                if (host) Configure();
            }
            double within = elapsed - phase * 3;
            if (!acted && within >= 0.6)
            {
                acted = true;
                if (!host) SubmitPhase(local);
                else if (phase == 13) Send(local, terminal.NetworkObject, answer, 180);
            }
            if (!host && phase == 8 && !actedAgain && within >= 1.3)
            {
                actedAgain = true;
                Send(local, terminal.NetworkObject, answer, 180, float.PositiveInfinity);
            }
            if (!checkedPhase && within >= 2.7) CheckPhase(local);
        }

        private void SubmitPhase(LanPlayer local)
        {
            switch (phase)
            {
                case 1: Send(local, terminal.NetworkObject, "0000", 180); break;
                case 2: Send(local, terminal.NetworkObject, "742", 180); break;
                case 3: Send(local, terminal.NetworkObject, "74A7", 180); break;
                case 4: Send(local, terminal.NetworkObject, answer, 180); break;
                case 5: Send(local, terminal.NetworkObject, answer, 0); break;
                case 6: Send(local, terminal.NetworkObject, answer, 0); break;
                case 7:
                    foreach (var other in FindObjectsByType<LanPlayer>())
                        if (!other.IsOwner && other.SendTestCode(terminal.NetworkObject, answer, 180))
                        { Fail("non-owner local request guard failed"); return; }
                    Send(local, local.NetworkObject, answer, 180);
                    break;
                case 8: Send(local, terminal.NetworkObject, answer, float.NaN); break;
                case 9:
                    Send(local, terminal.NetworkObject, "0000", 180);
                    Send(local, terminal.NetworkObject, answer, 180);
                    break;
                case 10: Send(local, terminal.NetworkObject, answer, 180); break;
                case 11: Send(local, terminal.NetworkObject, "0000", 180); break;
                case 12: StartCoroutine(Rejoin()); break;
            }
        }

        private void CheckPhase(LanPlayer local)
        {
            if (phase == 0) { originalPuzzleId = terminal.PuzzleId; originalAnswer = answer; }
            if (terminal.PuzzleId != originalPuzzleId || answer != originalAnswer)
            { Fail("puzzle mapping changed inside the hosted session, including reconnect"); return; }
            bool expectedSolved = phase >= 10;
            if (terminal.IsSolved != expectedSolved || terminal.Label == null ||
                !terminal.Label.text.Contains(expectedSolved ? "SOLVED" : "AWAITING CODE"))
            { Fail("state/label phase=" + phase + " solved=" + terminal.IsSolved); return; }
            int expectedReplies;
            CodeSubmitResult expectedResult;
            if (host)
            {
                expectedReplies = phase == 13 ? 1 : 0;
                expectedResult = phase == 13 ? CodeSubmitResult.AlreadySolved : CodeSubmitResult.None;
                if (manager.ConnectedClients.Count != 2) { Fail("expected two connected players"); return; }
                if (phase == 0) firstClient = ClientId();
                if (phase == 12 && ClientId() == firstClient) { Fail("client did not rejoin with a new ID"); return; }
            }
            else
            {
                expectedReplies = phase == 0 || phase >= 12 ? 0 : phase == 8 || phase == 9 ? 2 : 1;
                expectedResult = phase == 0 || phase >= 12 ? CodeSubmitResult.None :
                    phase == 1 ? CodeSubmitResult.Wrong : phase == 9 ? CodeSubmitResult.RateLimited :
                    phase == 10 ? CodeSubmitResult.Accepted : phase == 11 ? CodeSubmitResult.AlreadySolved :
                    CodeSubmitResult.Rejected;
            }
            int actualReplies = !host && phase == 12 ? local.CodeReplyCount : local.CodeReplyCount - replyBaseline;
            if (actualReplies != expectedReplies || local.LastCodeResult != expectedResult)
            {
                Fail("reply phase=" + phase + " expected=" + expectedResult + "/" + expectedReplies +
                    " actual=" + local.LastCodeResult + "/" + actualReplies);
                return;
            }
            checkedPhase = true; checks++;
            Debug.Log("[BPVP-CODE-SMOKE] phase=" + phase + " " + Names[phase] + " solved=" + terminal.IsSolved +
                " replies=" + actualReplies + " result=" + local.LastCodeResult + " puzzleId=" + terminal.PuzzleId +
                " clueAnswer=" + answer);
        }

        private void Configure()
        {
            if (!manager.ConnectedClients.TryGetValue(ClientId(), out var client) || client.PlayerObject == null)
            { Fail("missing client"); return; }
            if (outsideSupport != null) { Destroy(outsideSupport); outsideSupport = null; }
            if (phase == 5)
            {
                // Ground outside the map only for this fixture: keep the ray at eye height behind the real south wall.
                outsideSupport = new GameObject("Code smoke outside support");
                outsideSupport.transform.position = new Vector3(terminal.transform.position.x,-0.15f,terminal.transform.position.z-1.25f);
                outsideSupport.AddComponent<BoxCollider>().size = new Vector3(3, 0.3f, 2);
            }
            Place(manager.LocalClient.PlayerObject, phase == 13 ? Near : Away);
            Place(client.PlayerObject, phase == 13 ? Away : phase == 4 ? Near+Vector3.forward*3 :
                phase == 5 ? new Vector3(terminal.transform.position.x,0.1f,terminal.transform.position.z-1.05f) : Near);
        }

        private void FinishAndRehost()
        {
            if (host && !stopped && manager.ServerTime.Time >= 51)
            { stopped = true; manager.Shutdown(); }
            if (!manager.IsListening && !manager.ShutdownInProgress)
            {
                if (!host) { Pass("client: validation, private replies, solved replication and reconnect"); return; }
                if (!restarted)
                {
                    restarted = true; restartTime = Time.realtimeSinceStartupAsDouble;
                    if (!manager.StartHost()) { Fail("rehost failed"); return; }
                }
            }
            if (!host || !restarted || !manager.IsConnectedClient || manager.LocalClient.PlayerObject == null) return;
            terminal = FindAnyObjectByType<RoomCodeTerminal>();
            var local = manager.LocalClient.PlayerObject.GetComponent<LanPlayer>();
            local.SubmitTestInput(Vector2.zero, 180);
            double afterRestart = Time.realtimeSinceStartupAsDouble - restartTime;
            if (!restartSubmitted && afterRestart >= 1)
            {
                if (terminal == null || !terminal.IsSpawned || terminal.IsSolved || local.CodeReplyCount != 0)
                { Fail("rehost did not reset terminal and local replies"); return; }
                answer = ReadClueAnswer(terminal);
                if (answer == null || terminal.PuzzleId == originalPuzzleId || answer == originalAnswer)
                { Fail("normal rehost did not generate a different valid mapping"); return; }
                Place(local.NetworkObject, Near);
                restartSubmitted = true;
                Send(local, terminal.NetworkObject, answer, 180);
            }
            if (restartSubmitted && afterRestart >= 2)
            {
                if (!terminal.IsSolved || local.LastCodeResult != CodeSubmitResult.Accepted || local.CodeReplyCount != 1)
                { Fail("new host could not solve using normal RPC and feedback path"); return; }
                Debug.Log("[BPVP-CODE-SMOKE] rehost puzzleId=" + terminal.PuzzleId + " clueAnswer=" + answer);
                Pass("host: validation, private replies, fresh-session mapping/reset and host solve");
            }
        }

        private void Send(LanPlayer local, NetworkObject target, string code, float yaw, float pitch = 0)
        { if (!local.SendTestCode(target, code, yaw, pitch)) Fail("owner request was not sent, phase=" + phase); }

        // Read the displayed clue independently of PuzzleMapping.Answer so a mismatched board cannot pass.
        internal static string ReadClueAnswer(RoomCodeTerminal source)
        {
            if (source == null || source.TranslationLabel == null) return null;
            char plus = '\0', cross = '\0', equals = '\0';
            foreach (string raw in source.TranslationLabel.text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length != 9 || line.Substring(1, 7) != " means " || line[8] < '0' || line[8] > '9') continue;
                switch (line[0])
                {
                    case '+': if (plus != '\0') return null; plus = line[8]; break;
                    case 'X': if (cross != '\0') return null; cross = line[8]; break;
                    case '=': if (equals != '\0') return null; equals = line[8]; break;
                }
            }
            if (plus == '\0' || cross == '\0' || equals == '\0' || plus == cross || plus == equals || cross == equals)
                return null;
            return new string(new[] { plus, cross, equals, plus });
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
            player.GetComponent<NetworkTransform>().Teleport(position, Quaternion.Euler(0, 180, 0), player.transform.localScale);
            controller.enabled = true; Physics.SyncTransforms();
        }

        private void Fail(string reason)
        { done = true; Debug.LogError("[BPVP-CODE-SMOKE] FAIL " + reason); manager.Shutdown(); Application.Quit(2); }

        private void Pass(string result)
        { done = true; Debug.Log("[BPVP-CODE-SMOKE] PASS phases=14; " + result); Application.Quit(0); }
#endif
    }
}
