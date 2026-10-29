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
        private byte levelWallBefore;

        private bool StepLevelLayout()
        {
            if (!command.StartsWith("level-", StringComparison.Ordinal)) return false;
            if (Local == null || Run == null || !Run.IsSpawned) return true;
            var layout = session.Rooms.Level;
            Require(layout != null && layout.HasBindings, "authored level missing");
            var selectedRoute=command.StartsWith("level-service",StringComparison.Ordinal)?layout.ServiceRoute:
                command.StartsWith("level-archive",StringComparison.Ordinal)?layout.ArchiveRoute:
                command.StartsWith("level-utility",StringComparison.Ordinal)?layout.UtilityRoute:
                command.StartsWith("level-generator",StringComparison.Ordinal)?layout.GeneratorRoute:
                command.StartsWith("level-north",StringComparison.Ordinal)?layout.NorthRoute:layout.MainRoute;
            bool rear=selectedRoute==layout.ServiceRoute || selectedRoute==layout.ArchiveRoute ||
                selectedRoute==layout.UtilityRoute || selectedRoute==layout.GeneratorRoute;
            Local.SubmitTestInput(Vector2.zero, 90);
            if (!acted)
            {
                acted = true; levelWaypoint = 0; levelNextTrace = 0;levelWallBefore=Run.Wall.Layout;
                if (slot == 0 && (command == "level-place" || command.EndsWith("-place",StringComparison.Ordinal)))
                {
                    Player(0).ResetForRunOnServer(new Vector3(-13, 0.1f, 0));
                    Player(2).ResetForRunOnServer(new Vector3(-10, 0.1f, 3.7f));
                    Player(3).ResetForRunOnServer(new Vector3(-7, 0.1f, 3.7f));
                    Player(1).ResetForRunOnServer(command == "level-code-place" ? Run.Terminal.StandingFeet : command=="level-exit-place"?new Vector3(14,0.1f,0):
                        selectedRoute[0].position);
                }
            }
            if (command == "level-main" || command == "level-north" || command == "level-exit" ||
                command=="level-service" || command=="level-archive" || command=="level-utility" || command=="level-generator")
            {
                if (slot != 1) { if (Elapsed > 0.5) Ack(); return true; }
                var route = selectedRoute;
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
                    if(rear)
                    {
                        // Let the authoritative profile settle too; a missing/wrong footprint cannot pass a walk.
                        if(!session.Rooms.TryGetVoiceProfile(Local.transform.position,out int room,out int area) ||
                            !voice.Profiles.TryGetValue(manager.LocalClientId,out var profile) || profile.Room!=room || profile.Area!=area)return true;
                        Require(room>=1 && room<=3 && area==room,"rear path lost its communication zone");
                    }
                    if (++levelWaypoint == length)
                    {
                        if(rear)Require(Run.Wall.Layout==levelWallBefore && !Run.Wall.Pending,"rear bypass triggered the front-door wall");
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
                        var positions=new[]{new Vector3(-13.7f,1.65f,6.5f),new Vector3(-3.7f,1.65f,19.7f),new Vector3(6.5f,1.65f,23.5f)};
                        var targets=new[]{new Vector3(-9,1.65f,17),new Vector3(2,1.65f,20),new Vector3(12,1.65f,10)};
                        for(int i=0;i<positions.Length;i++)
                        {
                            Local.LocalCamera.transform.position=positions[i];Local.LocalCamera.transform.LookAt(targets[i]);
                            LevelCapture(Local.LocalCamera,new[]{"archives","maintenance","generators"}[i]);
                        }
                        var facilityViews=new[]{
                            ("facility-records",new Vector3(-32,1.65f,58),new Vector3(-30,1.65f,55.25f)),
                            ("facility-security",new Vector3(-30,1.65f,39),new Vector3(-34.7f,1.45f,37)),
                            ("facility-holding",new Vector3(-33,1.65f,48),new Vector3(-30,0.5f,53.7f)),
                            ("facility-relay",new Vector3(0,1.65f,78),new Vector3(0,1.55f,84.75f)),
                            ("facility-corridor",new Vector3(-20,1.65f,67),new Vector3(-20,1.65f,75)),
                            ("facility-control",new Vector3(32,1.65f,58),new Vector3(30,1.55f,55.25f))};
                        foreach(var shot in facilityViews)
                        {Local.LocalCamera.transform.position=shot.Item2;Local.LocalCamera.transform.LookAt(shot.Item3);LevelCapture(Local.LocalCamera,shot.Item1);}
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
