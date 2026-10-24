using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private CctvWarningState warningBefore;
        private bool StepWarningCommand()
        {
            if (!command.StartsWith("warning-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (local == null || Run == null) return true;
            if (!acted)
            {
                acted = true; warningBefore = Run.Warning;
                foreach (var p in FindObjectsByType<LanPlayer>())
                    if (!p.IsOwner) Require(!p.TryTriggerCctvWarning(), "remote object triggered warning");
                File.WriteAllText(Path.Combine(folder, sequence + "-" + slot + ".armed"), "ready");
            }
            if (!selected)
            {
                for (int i = 0; i < 4; i++)
                    if (!File.Exists(Path.Combine(folder, sequence + "-" + i + ".armed"))) return true;
                selected = true;
                if (command == "warning-denied" || command == "warning-shared-block")
                {
                    Require(!local.TryTriggerCctvWarning(), "unavailable player/cooldown passed local guard");
                    local.SendTestCctvWarning(0, Run.Stamp, local.Life.Epoch);
                }
                if (command == "warning-invalid")
                {
                    Require(Run.WarningReady, "invalid requests must be tested while ready");
                    foreach (int camera in new[] { -1, 3, int.MaxValue }) local.SendTestCctvWarning(camera, Run.Stamp, local.Life.Epoch);
                    local.SendTestCctvWarning(1, Run.Stamp - 2, local.Life.Epoch);
                    local.SendTestCctvWarning(1, Run.Stamp, local.Life.Epoch - 1);
                    if (!local.CctvAllowed) local.SendTestCctvWarning(1, Run.Stamp, local.Life.Epoch);
                }
                if (command == "warning-host-room1" || command == "warning-client-room3" || command == "warning-host-room2")
                {
                    int sender = command == "warning-client-room3" ? 3 : 0;
                    expectedCamera = command == "warning-host-room1" ? 0 : command == "warning-host-room2" ? 1 : 2;
                    if (slot == sender)
                    {
                        Require(local.SelectCctvCamera(expectedCamera) && local.TryTriggerCctvWarning(), "valid owner request");
                        for (int i = 0; i < 5; i++) local.SendTestCctvWarning(expectedCamera, Run.Stamp, local.Life.Epoch);
                    }
                    else expectedCamera = local.CctvCameraIndex;
                }
            }
            if (command == "warning-denied" || command == "warning-shared-block" || command == "warning-invalid")
            {
                if (Elapsed < 0.9) return true;
                Require(Run.Warning.Equals(warningBefore), "rejected request changed shared warning state");
                View(local.Life.Condition == SurvivorCondition.Eliminated && Run.PvpRunning); Ack(); return true;
            }
            if (command == "warning-reset")
            {
                if (Elapsed < 0.5) return true;
                Require(Run.Warning.Equals(default) && Run.WarningReady, "new round did not reset shared cooldown");
                CheckWarningLamps(false); View(false); Ack(); return true;
            }
            if (command == "warning-wait-ready")
            {
                if (!Run.WarningReady) return true;
                Require(Run.Warning.Count == warningBefore.Count && !Run.Warning.Active(manager.ServerTime.Time), "cooldown changed history/effect");
                CheckWarningLamps(false); Ack(); return true;
            }
            if (command == "warning-expire")
            {
                if (manager.ServerTime.Time < Run.Warning.ActiveUntil + 0.2) return true;
                Require(!Run.WarningReady && Run.Warning.Count == warningBefore.Count, "expiry cleared cooldown/history");
                CheckWarningLamps(false);
                if (local.CctvAllowed && local.CctvCameraIndex == Run.Warning.Camera)
                    RenderWarning("room-" + (Run.Warning.Camera + 1) + "-off.png");
                View(local.Life.Condition == SurvivorCondition.Eliminated); Ack(); return true;
            }
            int room = command == "warning-host-room1" ? 0 : command == "warning-host-room2" ? 1 : 2;
            if (Run.Warning.Count != warningBefore.Count + 1 || Elapsed < 0.6) return true;
            double now = manager.ServerTime.Time;
            double flash = (now - (Run.Warning.ActiveUntil - CctvWarningState.Duration)) % 0.5;
            if (flash < 0.08 || flash > 0.17) return true; // Avoid checking on a render frame at a blink boundary.
            Require(Run.Warning.Camera == room && Math.Abs(Run.Warning.ReadyAt - Run.Warning.ActiveUntil - 42) < 0.0000001 && !Run.WarningReady,
                "wrong room/shared timer or duplicate trigger: room=" + Run.Warning.Camera + " gap=" +
                (Run.Warning.ReadyAt - Run.Warning.ActiveUntil).ToString("R") + " count=" + Run.Warning.Count);
            CheckWarningLamps(true);
            if (slot == (command == "warning-client-room3" ? 3 : 0)) RenderWarning("room-" + (room + 1) + "-on.png");
            View(local.Life.Condition == SurvivorCondition.Eliminated); Ack(); return true;
        }
        private void CheckWarningLamps(bool on)
        {
            for (int i = 0; i < 3; i++)
            {
                var light = Run.TestWarningLight(i); var bulb = Run.TestWarningBulb(i);
                bool expected = on && i == Run.Warning.Camera;
                Require(light != null && bulb != null && light.enabled == expected && bulb.enabled &&
                    bulb.gameObject.activeInHierarchy && bulb.gameObject.layer != CctvRules.HiddenLayer, "warning lamp visibility");
                Require(Vector3.Distance(bulb.transform.position, CctvWarningState.LampPosition(i)) < 0.01f &&
                    !bulb.GetComponent<Collider>().enabled && bulb.GetComponentsInChildren<AudioSource>().Length == 0, "lamp position/collision/audio");
                var colors = new MaterialPropertyBlock(); bulb.GetPropertyBlock(colors);
                Require((colors.GetColor("_EmissionColor").maxColorComponent > 0) == expected, "warning emission");
            }
        }
        private void RenderWarning(string name)
        {
            var target = new RenderTexture(640, 400, 24);
            var texture = new Texture2D(640, 400, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                Require(RenderPipeline.SupportsRenderRequest(Local.LocalCamera, request), "warning render request unavailable");
                RenderPipeline.SubmitRenderRequest(Local.LocalCamera, request);
                RenderTexture.active = target; texture.ReadPixels(new Rect(0, 0, 640, 400), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, name), texture.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; target.Release(); Destroy(target); Destroy(texture); }
        }
#endif
    }
}
