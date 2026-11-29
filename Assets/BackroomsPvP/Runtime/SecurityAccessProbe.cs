using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private int cameraPackets;
        private long cameraDeniedBefore;
        private uint oldFeedRevision;
        private bool cameraVoiceWatching;
        private double nextCameraVoice;
        private readonly byte[] cameraPcm = new byte[VoiceAudioBuffer.FrameBytes];
        private Vector3 cardHome;
        private static readonly Vector3 DisconnectFeet = new Vector3(-11, 0.1f, 6);

        private bool StepSecurityAccess()
        {
            if (!command.StartsWith("security-", StringComparison.Ordinal)) return false;
            var local = Local;
            if (command == "security-disconnect" && slot == 1)
            {
                if (!acted && File.Exists(Path.Combine(folder, sequence + "-drop.ok")))
                {
                    acted = true;
                    if (manager.IsListening && !manager.ShutdownInProgress) manager.Shutdown();
                }
                if (Offline()) Ack();
                return true;
            }
            if (command == "security-ride" && Run != null && local != null && Run.BetweenFloors && !acted)
            {
                acted = true;
                local.ConfirmElevatorReady();
            }
            if (Run == null || local == null || !Run.PvpRunning) return true;
            var security = Run.Security;
            Require(security != null && security.HasBindings(Run), "missing security scene bindings");
            switch (command)
            {
                case "security-ride":
                    if (Run.Lobby.Floor != 2 || Elapsed < 0.6) return true;
                    break;
                case "security-carried": case "security-lost":
                    Require(Run.Lobby.Floor == 2 && !security.Card.enabled && !security.Card.GetComponent<Renderer>().enabled &&
                        security.Doors[0].enabled && security.Doors[1].enabled && security.Doors[2].enabled, "arrival card or door presentation");
                    for (int i = 0; i < ids.Length; i++)
                        Require(Run.HasSecurityCard(ids[i]) == (command == "security-carried" && i == 1), "arrival card ownership");
                    if (slot == 0 && command == "security-lost")
                    {
                        Run.TryUseSecurityAccessOnServer(Player(2), security.Card);
                        Require(!Run.HasSecurityCard(ids[2]), "lost card could be collected");
                    }
                    break;
                case "security-initial":
                    cardHome = security.Card.transform.position;
                    Require(security.Card.enabled && security.Doors[0].enabled && security.Doors[1].enabled && security.Doors[2].enabled,
                        "initial pickup/locks");
                    break;
                case "security-monster-light":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        Require(!local.TryToggleFlashlight(), "monster accepted local flashlight request");
                        local.SendTestStaleFlashlight(Run.Stamp);
                    }
                    if (Elapsed < 0.7) return true;
                    Require(!Player(0).FlashlightIsOn && !Player(0).TestFlashlight.enabled, "monster flashlight replicated");
                    break;
                case "security-pickup": case "security-deny-door": case "security-door1": case "security-door2": case "security-door3":
                    return ExerciseCardInteraction(security, local);
                case "security-voice-place":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        Player(0).ResetForRunOnServer(new Vector3(13.5f, 0.1f, -0.7f));
                        Player(2).ResetForRunOnServer(new Vector3(13.5f, 0.1f, 0.7f));
                        Player(3).ResetForRunOnServer(new Vector3(-12, 0.1f, 0));
                    }
                    if (Elapsed < 0.7) return true;
                    break;
                case "security-voice-denied": case "security-voice-live": case "security-voice-stale":
                    return ExerciseCameraVoice();
                case "security-aim":
                    if (slot == 1 && !acted)
                    {
                        acted = true;
                        local.AdjustTestCctvAim(new Vector2(120, -150));
                    }
                    if (Elapsed < 0.5) return true;
                    if (slot == 1) CheckCameraAim(local, true);
                    break;
                case "security-switch-feed":
                    if (!acted)
                    {
                        acted = true;
                        oldFeedRevision = Run.Station.FeedRevision;
                        if (slot == 1) Require(local.SelectCctvCamera(1), "select second feed");
                    }
                    if (Run.Station.Camera != 1 || Elapsed < 0.7) return true;
                    if (slot == 1)
                    {
                        if (!sampled) { sampled = true; return true; } // Let LateUpdate apply the received feed first.
                        CheckCameraAim(local, false);
                    }
                    break;
                case "security-capture-drop":
                    if (!security.Card.enabled) return true;
                    Require(!Run.HasSecurityCard(ids[1]) && !Run.Station.Occupied &&
                        Vector2.Distance(new Vector2(security.Card.transform.position.x, security.Card.transform.position.z), new Vector2(-9.5f, 0)) < 0.25f,
                        "capture did not drop the card at the hit position");
                    break;
                case "security-reset":
                    Require(security.Card.enabled && Vector3.Distance(security.Card.transform.position, cardHome) < 0.01f &&
                        security.Doors[0].enabled && security.Doors[1].enabled && security.Doors[2].enabled,
                        "new round retained old card or doors");
                    break;
                case "security-disconnect":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        Player(1).ResetForRunOnServer(DisconnectFeet);
                        manager.DisconnectClient(ids[1]);
                        File.WriteAllText(Path.Combine(folder, sequence + "-drop.ok"), "dropped");
                    }
                    if (Elapsed < 0.8 || RejoinPlayer(ids[1]) != null || !security.Card.enabled) return true;
                    Require(!Run.HasSecurityCard(ids[1]) &&
                        Vector2.Distance(new Vector2(security.Card.transform.position.x, security.Card.transform.position.z),
                            new Vector2(DisconnectFeet.x, DisconnectFeet.z)) < 0.25f, "disconnect did not drop the card at the departure position");
                    break;
                default: throw new InvalidOperationException("Unknown security command " + command);
            }
            Ack();
            return true;
        }

        private bool ExerciseCardInteraction(SecurityAccessLayout security, LanPlayer local)
        {
            bool pickup = command == "security-pickup", denied = command == "security-deny-door";
            int actor = denied ? 2 : 1;
            int index = pickup || denied ? 0 : command[command.Length - 1] - '1';
            var target = pickup ? security.Card : security.Doors[index];
            Vector3 point = target.transform.position;
            Vector3 feet = point + (pickup ? Vector3.back : target.transform.forward) * 1.55f;
            feet.y = 0.1f;
            string requested = Path.Combine(folder, sequence + "-interaction.ok");
            if (!acted && slot == 0)
            {
                acted = true;
                Player(actor).ResetForRunOnServer(feet);
            }
            if (!sampled && slot == actor && Elapsed > 0.4 && Vector3.Distance(local.transform.position, feet) < 0.2f)
            {
                sampled = true;
                Vector3 direction = point - local.PhysicalEye;
                var angles = Quaternion.LookRotation(direction).eulerAngles;
                Require(local.SendTestInteraction(Run.NetworkObject, angles.y, Mathf.DeltaAngle(0, angles.x)), "owner card or door request");
                File.WriteAllText(requested, "sent");
            }
            if (!File.Exists(requested)) return true;
            if (denied)
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(requested) < TimeSpan.FromSeconds(1.1)) return true;
                Require(target.enabled, "noncarrier unlocked a door");
            }
            else if (pickup ? !Run.HasSecurityCard(ids[1]) || security.Card.enabled : target.enabled) return true;
            Ack();
            return true;
        }

        private bool ExerciseCameraVoice()
        {
            if (!cameraVoiceWatching)
            {
                cameraVoiceWatching = true;
                voice.PacketReceived += (speaker, channel) => { if (speaker == ids[1] && channel == VoiceChannel.Camera) cameraPackets++; };
            }
            if (!acted)
            {
                acted = true;
                cameraPackets = 0;
                cameraDeniedBefore = voice.DroppedPackets;
                nextCameraVoice = Time.realtimeSinceStartupAsDouble + 0.55;
            }
            bool live = command == "security-voice-live";
            if (slot == 1 && Time.realtimeSinceStartupAsDouble >= nextCameraVoice)
            {
                nextCameraVoice += 0.035;
                if (command == "security-voice-stale") voice.SendTestOldCameraFrame(oldFeedRevision, cameraPcm);
                else voice.SendTestFrame(VoiceChannel.Camera, cameraPcm);
            }
            if (Elapsed < 2.0) return true;
            bool hear = live && (slot == 0 || slot == 2);
            Require(hear ? cameraPackets >= 8 : cameraPackets == 0, "camera broadcast recipient set");
            if (!live && slot == 0) Require(voice.DroppedPackets > cameraDeniedBefore, "server did not reject attempted camera voice");
            if (hear)
            {
                var speaker = GameObject.Find("Voice " + ids[1] + " Camera");
                Require(speaker != null && Run.TryGetCctvPose(0, out var eye, out _) &&
                    Vector3.Distance(speaker.transform.position, eye) < 0.01f && speaker.GetComponent<AudioSource>().spatialBlend == 1,
                    "camera audio did not play from the lens");
            }
            Ack();
            return true;
        }

        private void CheckCameraAim(LanPlayer local, bool adjusted)
        {
            Require(Run.TryGetCctvPose(Run.Station.Camera, out var eye, out var basis), "fixture camera pose");
            float angle = Quaternion.Angle(basis, local.LocalCamera.transform.rotation);
            Require(Vector3.Distance(eye, local.LocalCamera.transform.position) < 0.01f &&
                (adjusted ? angle > 4.9f && angle < 5.05f : angle < 0.05f), "bounded local aim or feed reset");
        }
#endif
    }
}
