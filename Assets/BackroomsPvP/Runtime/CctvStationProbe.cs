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
        private bool cameraSawOn, cameraSawOff;
        private bool StepStationCommand()
        {
            if (!command.StartsWith("station-", StringComparison.Ordinal)) return false;
            var local = Local; if (local == null || Run == null) return true;
            local.SubmitTestInput(Vector2.zero, Run.CctvStationFacingYaw);
            if (!acted)
            {
                acted = true; stationBefore = Run.Station; warningBefore = Run.Warning;
                cameraSawOn = cameraSawOff = false;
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
                            Vector3 position = i == 1 ? Run.CctvStationUsePosition : i == 2 ? Run.CctvStationUsePosition + Vector3.forward * 0.7f :
                                i == 0 ? Run.CctvStationUsePosition+Vector3.right*2.5f+Vector3.forward*2.5f :
                                Run.CctvStationUsePosition+Vector3.right*3+Vector3.back;
                            if (i == 1 && command == "station-far") position = Run.CctvStationUsePosition + Run.CctvStationFront * 2;
                            Player(i).ResetForRunOnServer(position);
                        }
                        if (command == "station-wall")
                        {
                            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            blocker.name = "Station test sight blocker"; blocker.transform.SetParent(Run.transform, false);
                            blocker.transform.position = Run.CctvStationPosition + Run.CctvStationFront;
                            blocker.transform.localScale = new Vector3(0.2f, 2.5f, 1);
                            blocker.GetComponent<Renderer>().enabled = false;
                        }
                        Physics.SyncTransforms();
                    }
                }
                if (command == "station-enter1" || command == "station-enter2")
                {
                    stationOwner = command == "station-enter1" ? 1 : 2;
                    if (slot == stationOwner) Require(local.SendTestInteraction(Run.NetworkObject, Run.CctvStationFacingYaw), "station entry local request");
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
                    local.SendTestCameraSelection(9, Run.Stamp, local.Life.Epoch, Run.Station.Epoch);
                    if (!local.Life.IsFree || Run.AssignedRole(manager.LocalClientId) == VoiceRole.Monster)
                        local.SendTestStaleInteraction(Run.Stamp, Run.NetworkObject, Run.CctvStationFacingYaw);
                }
                if (command == "station-stale-self" && slot == stationOwner)
                {
                    Require(Run.WarningReady, "stale warning must be checked while ready");
                    local.SendTestStationLeave(Run.Stamp, local.Life.Epoch, releasedLease);
                    local.SendTestCctvWarning(0, Run.Stamp, local.Life.Epoch, releasedLease);
                    local.SendTestCameraSelection(9, Run.Stamp, local.Life.Epoch, releasedLease);
                }
                if (command == "station-blocked")
                {
                    if (slot == 2) Require(local.SendTestInteraction(Run.NetworkObject, Run.CctvStationFacingYaw), "contender request");
                    if (slot == 2) local.SendTestCameraSelection(9, Run.Stamp, local.Life.Epoch, Run.Station.Epoch);
                    if (slot == stationOwner) local.SendTestLifeInput(Run.Stamp, local.Life.Epoch, Vector2.one, 90, null, 0);
                }
                if(command.StartsWith("station-camera",StringComparison.Ordinal) && slot==0)
                {
                    int feed=int.Parse(command.Substring("station-camera".Length))-1;
                    // Representative standing spaces independent of the authored eye/lamp transforms.
                    var subjects=new Vector3[]{new(14,0.1f,0),new(-40,0.1f,20),new(-30,0.1f,40),new(-23,0.1f,50),
                        new(-30,0.1f,60),new(-20,0.1f,80),new(0,0.1f,79),new(0,0.1f,40),new(30,0.1f,60),new(40,0.1f,20)};
                    Player(3).ResetForRunOnServer(subjects[feed]);
                }
                if (command.StartsWith("station-camera", StringComparison.Ordinal) && slot == stationOwner)
                {
                    expectedCamera = int.Parse(command.Substring("station-camera".Length)) - 1;
                    Require(local.SelectCctvCamera(expectedCamera), "station camera selection");
                }
                if (command.StartsWith("station-warning", StringComparison.Ordinal))
                {
                    if (slot == stationOwner)
                    {
                        expectedCamera = int.Parse(command.Substring("station-warning".Length))-1;
                        Require(local.SelectCctvCamera(expectedCamera), "station warning selection request");
                    }
                }
                if (command == "station-shared-block" && slot == stationOwner)
                { Require(!local.TryTriggerCctvWarning(), "new operator bypassed shared cooldown"); local.SendTestCctvWarning(2, Run.Stamp, local.Life.Epoch); }
                if (command == "station-injury" || command == "station-capture")
                {
                    if (slot == 0) Player(0).ResetForRunOnServer(Player(1).transform.position +
                        (command == "station-injury" ? -Run.CctvStationFront : Run.CctvStationFront) * 1.5f);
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
                    Require(local.SendTestInteraction(Run.NetworkObject, Run.CctvStationFacingYaw), "range/sight local request");
                }
                if (Elapsed < 1.6) return true;
                Require(!Run.Station.Occupied, "distance/wall entry accepted"); Ack(); return true;
            }
            if (command == "station-place" || command == "station-place-peer2") { if (Elapsed > 0.8) Ack(); return true; }
            if (command == "station-enter1" || command == "station-enter2")
            {
                if (Run.Station.Operator != ids[stationOwner] || Elapsed < 0.7) return true;
                // A delayed lease can arrive just before this Update. Observe LateUpdate once before asserting presentation.
                if(!sampled){sampled=true;return true;}
                if (slot == stationOwner) expectedCamera = 0;
                View(slot == stationOwner); Ack(); return true;
            }
            if (command == "station-exit1" || command == "station-exit2")
            {
                if(Run.Station.Occupied || Elapsed<=0.7)return true;
                if(!sampled){sampled=true;return true;}
                View(false);Ack();return true;
            }
            if (command == "station-reset")
            {
                if (Elapsed < 0.5) return true;
                Require(!Run.Station.Occupied && Run.Warning.Equals(default) && Run.WarningReady, "station/new-round reset");
                View(false); Ack(); return true;
            }
            if (command == "station-wait-ready") { if (Run.WarningReady) Ack(); return true; }
            if (command.StartsWith("station-warning", StringComparison.Ordinal))
            {
                if (slot == stationOwner && !sampled && Elapsed > 0.5 && Run.Station.Camera == expectedCamera && local.CctvCameraIndex == expectedCamera)
                {
                    sampled = true; Require(local.TryTriggerCctvWarning(), "station warning after acknowledged selection");
                    for (int i = 0; i < 5; i++) local.SendTestCctvWarning(expectedCamera, Run.Stamp, local.Life.Epoch);
                }
                if (Run.Warning.Count != warningBefore.Count + 1 || Elapsed < 0.6) return true;
                double flash = (manager.ServerTime.Time - (Run.Warning.ActiveUntil - 3)) % 0.5;
                if (flash < 0.08 || flash > 0.17) return true;
                Require(Run.Warning.Camera == (int.Parse(command.Substring("station-warning".Length))-1), "warning destination");
                CheckWarningLamps(true); View(slot == stationOwner); Ack(); return true;
            }
            if (command == "station-injury" || command == "station-capture")
            {
                if (slot == 0)
                {
                    local.SubmitTestInput(Vector2.zero, command == "station-injury" ? 90 : Run.CctvStationFacingYaw);
                    if (!sampled && Elapsed > 0.8) { sampled = true; local.SendTestRawAttack(command == "station-injury" ? 90 : Run.CctvStationFacingYaw, 0, Run.Stamp); }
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
            if (command == "station-layout" && Elapsed > 0.9)
            {
                var stationRoot = GameObject.Find("Survivor CCTV station");
                var labels = new[] { GameObject.Find("Room 1 symbol clue text").GetComponent<TextMesh>(), Run.Terminal.TranslationLabel, Run.Terminal.Label };
                foreach (var label in labels)
                {
                    Vector3 origin = label.transform.position-label.transform.forward*2.2f;
                    var ray = new Ray(origin,label.transform.forward);
                    foreach (var collider in stationRoot.GetComponentsInChildren<Collider>())
                        Require(!collider.bounds.IntersectRay(ray, out float distance) || distance > 2.2f, "station blocks a clue reading line");
                }
                if (slot == 1)
                {
                    var camera = local.LocalCamera; var position = camera.transform.position; var rotation = camera.transform.rotation;
                    var clue=labels[0].transform;
                    try { camera.transform.SetPositionAndRotation(clue.position-clue.forward*2.2f,clue.rotation); RenderWarning("room1-symbol-clear.png"); }
                    finally { camera.transform.SetPositionAndRotation(position, rotation); }
                }
                View(false); Ack(); return true;
            }
            if (Elapsed < 0.9) return true;
            if (command.StartsWith("station-camera", StringComparison.Ordinal))
            {
                int wanted = int.Parse(command.Substring("station-camera".Length)) - 1;
                if (Run.Station.Camera != wanted) return true;
                if (slot == stationOwner && !sampled)
                {
                    sampled = true;
                    local.SendTestCameraSelection(-1, Run.Stamp, local.Life.Epoch, Run.Station.Epoch);
                    local.SendTestCameraSelection(10, Run.Stamp, local.Life.Epoch, Run.Station.Epoch);
                    local.SendTestCameraSelection((wanted+1)%10, Run.Stamp+2, local.Life.Epoch, Run.Station.Epoch);
                    local.SendTestCameraSelection((wanted+1)%10, Run.Stamp, local.Life.Epoch+1, Run.Station.Epoch);
                }
                double phase = manager.ServerTime.Time % 1;
                if (phase > 0.15 && phase < 0.35 || phase > 0.65 && phase < 0.85)
                {
                    bool lit = phase < 0.5;
                    for (int i=0;i<CctvRules.CameraCount;i++)
                    {
                        var led=Run.TestCameraLed(i);Require(led!=null && led.gameObject.activeInHierarchy,"physical camera LED missing");
                        var colors=new MaterialPropertyBlock();led.GetPropertyBlock(colors);
                        Require((colors.GetColor("_EmissionColor").maxColorComponent>0)==(i==wanted && lit),"replicated active camera blink");
                    }
                    if (Run.CctvHousingPrefab != null)
                    {
                        var led = Run.TestCameraLed(wanted);
                        var housing = led.transform.parent.Find($"Camera {wanted + 1:00}");
                        Require(housing != null && housing.gameObject.activeInHierarchy &&
                            housing.GetComponent<MeshRenderer>().sharedMaterial == Run.CctvHousingPrefab.GetComponent<MeshRenderer>().sharedMaterial &&
                            housing.GetComponent<Collider>() == null, "textured camera housing missing or has collision");
                    }
                    if(lit)cameraSawOn=true;else cameraSawOff=true;
                }
                if(!cameraSawOn || !cameraSawOff || Elapsed<2)return true;
                Debug.Log("[BPVP-CAMERA-ACTIVITY] PASS feed="+wanted+" peer="+slot+" on/off observed; active="+Run.Station.Camera);
            }
            if(!Run.Station.Occupied)
                for(int i=0;i<CctvRules.CameraCount;i++)
                {var colors=new MaterialPropertyBlock();Run.TestCameraLed(i).GetPropertyBlock(colors);Require(colors.GetColor("_EmissionColor").maxColorComponent==0,"idle camera still blinking");}
            if (command == "station-denied" || command == "station-stale-self" || command == "station-shared-block")
                Require(Run.Station.Equals(stationBefore) && Run.Warning.Equals(warningBefore), "denied request changed station/warning");
            if (command == "station-blocked")
            {
                Require(Run.Station.Equals(stationBefore), "contender stole station");
                if (slot == stationOwner) Require(Vector3.Distance(local.transform.position, stationBodyBefore) < 0.05f, "operator moved");
            }
            if (command.StartsWith("station-camera", StringComparison.Ordinal) && slot == stationOwner)
            {
                GetComponent<CctvSmokeProbe>().CaptureStationEvidence(local,expectedCamera,Path.Combine(folder,"CCTV"));
                GetComponent<CctvSmokeProbe>().CaptureTargetEvidence(local,Player(3),expectedCamera);
                GetComponent<CctvSmokeProbe>().CaptureClipEvidence(local, expectedCamera);
            }
            if (command.StartsWith("station-spectate", StringComparison.Ordinal) && slot == 1)
                RenderWarning(command + ".png");
            View(Run.Station.Occupied && Run.Station.Operator == ids[slot]); Ack(); return true;
        }
        private void CheckWarningLamps(bool on)
        {
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                var light = Run.TestWarningLight(i); var bulb = Run.TestWarningBulb(i);
                bool expected = on && i == Run.Warning.Camera;
                Require(light != null && bulb != null && light.enabled == expected && bulb.enabled &&
                    bulb.gameObject.activeInHierarchy && bulb.gameObject.layer != CctvRules.HiddenLayer, "warning lamp visibility");
                Require(Run.TryGetCctvSignal(i,out var position) && Vector3.Distance(bulb.transform.position, position) < 0.01f &&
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
