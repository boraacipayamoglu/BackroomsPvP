using System;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BackroomsPvP.Editor
{
    public static class TestRunAssets
    {
        public static void EnsureRun()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != RoomPrototypeBuilder.ScenePath)
                throw new InvalidOperationException("Open Room Greybox outside Play mode first.");
            if (UnityEngine.Object.FindAnyObjectByType<RoomTestRun>() != null) return;
            var terminal = UnityEngine.Object.FindAnyObjectByType<RoomCodeTerminal>();
            var door = UnityEngine.Object.FindAnyObjectByType<RoomExitDoor>();
            var panel = UnityEngine.Object.FindAnyObjectByType<RoomSwitch>();
            var session = UnityEngine.Object.FindAnyObjectByType<LanSession>();
            if (terminal == null || door == null || panel == null || session == null)
                throw new InvalidOperationException("Test run requires terminal, exit, panel and session.");
            var root = new GameObject("Room test completion");
            root.AddComponent<NetworkObject>();
            var run = root.AddComponent<RoomTestRun>();
            run.Terminal = terminal; run.Exit = door; run.Panel = panel; run.Session = session;
            foreach (var label in UnityEngine.Object.FindObjectsByType<TextMesh>())
                if (label.text == "EXIT TEST AREA\n\nNo match result yet")
                    label.text = "EXIT\n\nReach here to finish the test";
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[BPVP-RUN] Added shared test completion and host restart.");
        }

        public static void CheckRun()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            if (run == null || run.Terminal == null || run.Panel == null || run.Exit == null || run.Session == null ||
                run.GetComponent<NetworkObject>() == null || run.Exit.Terminal != run.Terminal || !run.Exit.HasValidLanding ||
                run.Session.Rooms == null || run.Session.Rooms != run.Session.GetComponent<RoomLayout>() ||
                !run.Session.Rooms.TryGetSpawnPosition(0,out _) || run.DefensePrefab==null ||
                !run.DefensePrefab.HasBindings || !run.DefensePrefab.HasFixedFrame)
                throw new InvalidOperationException("Test run wiring incomplete.");
            Debug.Log("[BPVP-RUN-CHECKS] PASS: scene completion, exit, terminal, panel and session wiring.");
        }
    }
}
