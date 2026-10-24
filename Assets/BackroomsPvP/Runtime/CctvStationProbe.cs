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
        private CctvStationState stationBefore;
        private CctvWarningState warningBefore;
        private Vector3 stationBodyBefore;
        private uint releasedLease;
        private long stationVoiceBefore;
        private double stationNextVoice;
        private int stationOwner;
        private bool StepStationCommand()
        {
            if (!command.StartsWith("station-", StringComparison.Ordinal)) return false;
            var local = Local; if (local == null || Run == null) return true;
            local.SubmitTestInput(Vector2.zero, 180);
            if (!acted)
            {
                acted = true; stationBefore = Run.Station; warningBefore = Run.Warning;
                stationBodyBefore = local.transform.position; stationVoiceBefore = voice.ReceivedPackets;
                File.WriteAllText(Path.Combine(folder, sequence + "-" + slot + ".armed"), "ready");
            }
            if (!selected)
            {
                for (int i = 0; i < 4; i++) if (!File.Exists(Path.Combine(folder, sequence + "-" + i + ".armed"))) return true;
                selected = true;
                if (command == "station-place" || command == "station-place-peer2" || command == "station-far" || command == "station-wall")
                {
                    if (slot == 0)
                    {
                        var previousBlocker = GameObject.Find("Station test sight blocker");
                        if (previousBlocker != null) Destroy(previousBlocker);
                        foreach (int i in new[] { 0, 1, 2, 3 })
                        {
                            if (!Player(i).Life.IsFree) continue;
                            Vector3 position = i == 1 ? new Vector3(-10, 0.1f, -2.5f) : i == 2 ? new Vector3(-10.7f, 0.1f, -2.5f) :
                                i == 0 ? new Vector3(-12, 0.1f, -1) : new Vector3(-8, 0.1f, -2);
                            if (i == 1 && command == "station-far") position = new Vector3(-10, 0.1f, -1);
                            Player(i).ResetForRunOnServer(position);
                        }
                        if (command == "station-wall")
                        {
                            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            blocker.name = "Station test sight blocker"; blocker.transform.SetParent(Run.transform, false);
                            blocker.transform.position = new Vector3(-10, 1.4f, -3.7f);
                            blocker.transform.localScale = new Vector3(1, 2.5f, 0.2f);
                            blocker.GetComponent<Renderer>().enabled = false;
                        }
                        Physics.SyncTransforms();
                    }
                }
                if (command == "station-enter1" || command == "station-enter2")
                {
                    stationOwner = command == "station-enter1" ? 1 : 2;
                    if (slot == stationOwner) Require(local.SendTestInteraction(Run.NetworkObject, 180), "station entry local request");
                }
                if (command == "station-exit1" || command == "station-exit2")
                {
                    int owner = command == "station-exit1" ? 1 : 2;
                    releasedLease = Run.Station.Epoch;
                    if (slot == owner) Require(local.TryLeaveCctvStation(), "station exit local request");
                }
                if (command == "station-denied")
                {
                    Require(!local.SelectCctvCamera(0) && !local.TryTriggerCctvWarning(), "station-free control escaped");
                    local.SendTestCctvWarning(0, Run.Stamp, local.Life.Epoch);
                    if (!local.Life.IsFree || Run.AssignedRole(manager.LocalClientId) == VoiceRole.Monster)
                        local.SendTestStaleInteraction(Run.Stamp, Run.NetworkObject, 180);
                }
                if (command == "station-stale-self" && slot == stationOwner)
                {
                    Require(Run.WarningReady, "stale warning must be checked while ready");
                    local.SendTestStationLeave(Run.Stamp, local.Life.Epoch, releasedLease);
                    local.SendTestCctvWarning(0, Run.Stamp, local.Life.Epoch, releasedLease);
                }
                if (command == "station-blocked")
                {
                    if (slot == 2) Require(local.SendTestInteraction(Run.NetworkObject, 180), "contender request");
                    if (slot == stationOwner) local.SendTestLifeInput(Run.Stamp, local.Life.Epoch, Vector2.one, 90, null, 0);
                }
                if (command.StartsWith("station-camera", StringComparison.Ordinal) && slot == stationOwner)
                {
                    expectedCamera = int.Parse(command.Substring(command.Length - 1)) - 1;
                    Require(local.SelectCctvCamera(expectedCamera), "station camera selection");
                }
                if (command == "station-warning1" || command == "station-warning2")
                {
                    if (slot == stationOwner)
                    {
                        expectedCamera = command == "station-warning1" ? 0 : 1;
                        Require(local.SelectCctvCamera(expectedCamera) && local.TryTriggerCctvWarning(), "station warning request");
                        for (int i = 0; i < 5; i++) local.SendTestCctvWarning(expectedCamera, Run.Stamp, local.Life.Epoch);
                    }
                }
                if (command == "station-shared-block" && slot == stationOwner)
                { Require(!local.TryTriggerCctvWarning(), "new operator bypassed shared cooldown"); local.SendTestCctvWarning(2, Run.Stamp, local.Life.Epoch); }
                if (command == "station-injury" || command == "station-capture")
                {
                    if (slot == 0) Player(0).ResetForRunOnServer(Player(1).transform.position +
                        (command == "station-injury" ? Vector3.back : Vector3.forward) * 1.5f);
                }
                if (command.StartsWith("station-spectate", StringComparison.Ordinal) && slot == 1)
                {
                    int target = command == "station-spectate-monster" ? 0 : 2;
                    Require(local.SelectSpectatorTarget(ids[target]), "first-person spectator target selection");
                    Require(!local.SelectSpectatorTarget(ids[1]) && !local.SelectCctvCamera(0) && !local.TryTriggerCctvWarning(), "spectator obtained station control");
                    local.SendTestCctvWarning(0, Run.Stamp, local.Life.Epoch);
                }
            }
            if (command == "station-far" || command == "station-wall")
            {
                if (!sampled && Elapsed >= 0.8 && slot == 1)
                {
                    sampled = true;
                    Require(local.SendTestInteraction(Run.NetworkObject, 180), "range/sight local request");
                }
                if (Elapsed < 1.6) return true;
                Require(!Run.Station.Occupied, "distance/wall entry accepted"); Ack(); return true;
            }
            if (command == "station-place" || command == "station-place-peer2") { if (Elapsed > 0.8) Ack(); return true; }
            if (command == "station-enter1" || command == "station-enter2")
            {
                if (Run.Station.Operator != ids[stationOwner] || Elapsed < 0.7) return true;
                if (slot == stationOwner) expectedCamera = 0;
                View(slot == stationOwner); Ack(); return true;
            }
            if (command == "station-exit1" || command == "station-exit2")
            { if (!Run.Station.Occupied && Elapsed > 0.7) { View(false); Ack(); } return true; }
            if (command == "station-reset")
            {
                if (Elapsed < 0.5) return true;
                Require(!Run.Station.Occupied && Run.Warning.Equals(default) && Run.WarningReady, "station/new-round reset");
                View(false); Ack(); return true;
            }
            if (command == "station-wait-ready") { if (Run.WarningReady) Ack(); return true; }
            if (command == "station-warning1" || command == "station-warning2")
            {
                if (Run.Warning.Count != warningBefore.Count + 1 || Elapsed < 0.6) return true;
                double flash = (manager.ServerTime.Time - (Run.Warning.ActiveUntil - 3)) % 0.5;
                if (flash < 0.08 || flash > 0.17) return true;
                Require(Run.Warning.Camera == (command == "station-warning1" ? 0 : 1), "warning destination");
                CheckWarningLamps(true); View(slot == stationOwner); Ack(); return true;
            }
            if (command == "station-injury" || command == "station-capture")
            {
                if (slot == 0)
                {
                    local.SubmitTestInput(Vector2.zero, command == "station-injury" ? 0 : 180);
                    if (!sampled && Elapsed > 0.8) { sampled = true; local.SendTestRawAttack(command == "station-injury" ? 0 : 180, 0, Run.Stamp); }
                }
                var expected = command == "station-injury" ? SurvivorCondition.Injured : SurvivorCondition.Imprisoned;
                if (Player(1).Life.Condition != expected || Elapsed < 1.4) return true;
                Require(!Run.Station.Occupied, "hit did not release station"); View(false); Ack(); return true;
            }
            if (command == "station-chat")
            {
                if (slot == stationOwner && Elapsed > 0.4 && Elapsed < 1.4 && Time.realtimeSinceStartupAsDouble >= stationNextVoice)
                { stationNextVoice = Time.realtimeSinceStartupAsDouble + 0.1; voice.SendTestFrame(VoiceChannel.Proximity, new byte[VoiceAudioBuffer.FrameBytes]); }
                if (Elapsed < 1.7) return true;
                if (slot == 0 || slot == 3) Require(voice.ReceivedPackets > stationVoiceBefore, "station voice not delivered at physical position");
                if (slot == 1) Require(voice.ReceivedPackets == stationVoiceBefore, "spectator received normal voice");
                View(slot == stationOwner); Ack(); return true;
            }
            if (Elapsed < 0.9) return true;
            if (command == "station-denied" || command == "station-stale-self" || command == "station-shared-block")
                Require(Run.Station.Equals(stationBefore) && Run.Warning.Equals(warningBefore), "denied request changed station/warning");
            if (command == "station-blocked")
            {
                Require(Run.Station.Equals(stationBefore), "contender stole station");
                if (slot == stationOwner) Require(Vector3.Distance(local.transform.position, stationBodyBefore) < 0.05f, "operator moved");
            }
            if (command.StartsWith("station-camera", StringComparison.Ordinal) && slot == stationOwner)
                GetComponent<CctvSmokeProbe>().CaptureStationEvidence(local, expectedCamera, Path.Combine(folder, "CCTV"));
            if (command.StartsWith("station-spectate", StringComparison.Ordinal) && slot == 1)
                RenderWarning(command + ".png");
            View(Run.Station.Occupied && Run.Station.Operator == ids[slot]); Ack(); return true;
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
