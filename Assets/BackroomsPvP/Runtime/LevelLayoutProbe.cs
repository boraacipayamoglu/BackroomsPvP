using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private int levelWaypoint;
        private double levelNextTrace;

        private bool StepLevelLayout()
        {
            if (!command.StartsWith("level-", StringComparison.Ordinal)) return false;
            if (Local == null || Run == null || !Run.IsSpawned) return true;
            var layout = session.Rooms.Level;
            Require(layout != null && layout.HasBindings, "authored level missing");
            Local.SubmitTestInput(Vector2.zero, 90);
            if (!acted)
            {
                acted = true; levelWaypoint = 0; levelNextTrace = 0;
                if (slot == 0 && (command == "level-place" || command == "level-north-place" || command == "level-code-place"))
                {
                    Player(0).ResetForRunOnServer(new Vector3(-13, 0.1f, 0));
                    Player(2).ResetForRunOnServer(new Vector3(-10, 0.1f, 3.7f));
                    Player(3).ResetForRunOnServer(new Vector3(-7, 0.1f, 3.7f));
                    Player(1).ResetForRunOnServer(command == "level-code-place" ? new Vector3(10, 0.1f, -3) :
                        (command == "level-place" ? layout.MainRoute[0] : layout.NorthRoute[0]).position);
                }
            }
            if (command == "level-main" || command == "level-north" || command == "level-exit")
            {
                if (slot != 1) { if (Elapsed > 0.5) Ack(); return true; }
                var route = command == "level-main" ? layout.MainRoute : layout.NorthRoute;
                int length = command == "level-exit" ? 1 : route.Length;
                Vector3 goal = command == "level-exit" ? new Vector3(18, 0.1f, 0) : route[levelWaypoint].position;
                Vector3 delta = goal - Local.transform.position; delta.y = 0;
                if (Elapsed >= levelNextTrace)
                {
                    levelNextTrace = Elapsed + 2;
                    Debug.Log("[BPVP-LEVEL-WALK] trace route=" + command + " waypoint=" + levelWaypoint +
                        " feet=" + Local.transform.position.ToString("F3") + " goal=" + goal.ToString("F3") + " wall=" + Run.Wall.Layout);
                }
                if (delta.magnitude < 0.22f)
                {
                    if (++levelWaypoint == length)
                    {
                        Debug.Log("[BPVP-LEVEL-WALK] PASS route=" + command + " waypoints=" + length +
                            " role=" + Run.AssignedRole(manager.LocalClientId) + " seconds=" + Elapsed.ToString("F2"));
                        Ack(); return true;
                    }
                    return true;
                }
                // Position is a delayed replica. Slow proportionally near each goal so feedback
                // remains stable with the diagnostic latency preset; keep the same 0.22 m goal.
                Local.SubmitTestInput(Vector2.up * Mathf.Min(delta.magnitude * 0.45f, 0.65f),
                    Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
                return true;
            }
            if (command == "level-solve")
            {
                Require(Run.AssignedRole(ids[1]) == VoiceRole.Survivor, "code actor must be a survivor");
                if (slot == 1 && !sampled && Elapsed > 0.5)
                {
                    sampled = true;
                    Local.SendTestStaleCode(Run.Stamp, Run.Terminal.NetworkObject, PuzzleMapping.Answer(Run.Terminal.PuzzleId), 180);
                }
                if (!Run.Finale.Started) return true;
            }
            if (Elapsed < 1) return true;
            if (command == "level-audit")
            {
                Require(Run.HasDefensePresentation && Run.HasWallPresentation && Run.CctvReady, "integrated runtime presentation missing");
                Require(Run.GetComponentsInChildren<DefensePresentation>().Length == 1 &&
                    Run.GetComponentsInChildren<ShiftingWallPresentation>().Length == 1, "duplicate or missing runtime devices");
                if (slot == 0)
                {
                    var camera = session.OverviewCamera;
                    LevelCapture(camera, "overview");
                    var position = Local.LocalCamera.transform.position; var rotation = Local.LocalCamera.transform.rotation;
                    try
                    {
                        foreach (int room in new[] { 0, 1, 2 })
                        {
                            Local.LocalCamera.transform.SetPositionAndRotation(new Vector3(-13.5f + room * 10, 1.65f, -3.5f), Quaternion.Euler(0, 55, 0));
                            LevelCapture(Local.LocalCamera, "player-room" + (room + 1));
                        }
                    }
                    finally { Local.LocalCamera.transform.SetPositionAndRotation(position, rotation); }
                }
            }
            Ack(); return true;
        }

        private void LevelCapture(Camera camera, string name)
        {
            var target = new RenderTexture(1280, 720, 24);
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var previous = RenderTexture.active; var savedTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, "level-" + name + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = savedTarget; RenderTexture.active = previous;
                target.Release(); Destroy(target); Destroy(texture);
            }
        }
#endif
    }
}
