using System;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    // Opt-in development fixture. File barriers coordinate four real processes even while disconnected.
    // Life transitions use owner attack/rescue input, never direct life-state assignment or microphones.
    public sealed partial class CctvLifecycleProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEBUG
        private NetworkManager manager;
        private LanSession session;
        private LanVoice voice;
        private string folder, command;
        private int slot, sequence = -1, targetSlot, monsterSlot, completed;
        private bool acted, acknowledged, done, selected, sampled;
        private double began, nextRead;
        private float volume, originalVolume, fov, near, far;
        private int mask;
        private int expectedCamera = 2;
        private ulong previousId;
        private readonly ulong[] ids = new ulong[4];
        private readonly Dictionary<string, (int layer, ShadowCastingMode shadows)> surfaces =
            new Dictionary<string, (int, ShadowCastingMode)>();
        private RoomTestRun Run => RoomTestRun.Active;
        private LanPlayer Local => manager.IsConnectedClient && manager.LocalClient?.PlayerObject != null
            ? manager.LocalClient.PlayerObject.GetComponent<LanPlayer>() : null;
        private double Elapsed => Time.realtimeSinceStartupAsDouble - began;
        public string TestCommand => command;
        public double PerformanceStart { get; private set; }

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-cctvLifecycleSlot"), path = Array.IndexOf(args, "-cctvLifecycleFolder");
            if (!Debug.isDebugBuild || index < 0 || index + 1 >= args.Length ||
                !int.TryParse(args[index + 1], out slot) || slot < 0 || slot > 3 || path < 0 || path + 1 >= args.Length)
            { enabled = false; return; }
            folder = args[path + 1];
            originalVolume = AudioListener.volume; volume = 0.37f + slot * 0.1f; AudioListener.volume = volume;
            ChaseSounds.Silent = true;
            manager = GetComponent<NetworkManager>(); session = GetComponent<LanSession>(); voice = GetComponent<LanVoice>();
            Application.targetFrameRate = 30;
            var run = FindAnyObjectByType<RoomTestRun>();
            if (!CctvPrivacy.Gather(run, out var found)) { Fail("initial privacy surfaces unavailable"); return; }
            foreach (var r in found) surfaces.Add(r.name, (r.gameObject.layer, r.shadowCastingMode));
        }

        private void Update()
        {
            if (done) return;
            slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
            try
            {
                if (Time.realtimeSinceStartupAsDouble >= nextRead)
                {
                    nextRead = Time.realtimeSinceStartupAsDouble + 0.1;
                    string file = Path.Combine(folder, "command.txt");
                    if (File.Exists(file))
                    {
                        string[] parts = File.ReadAllText(file).Trim().Split('|');
                        if (parts.Length == 2 && int.TryParse(parts[0], out int next) && next > sequence)
                        {
                            if (sequence >= 0 && !acknowledged) throw new InvalidOperationException("advanced before acknowledgment");
                            sequence = next; command = parts[1]; began = Time.realtimeSinceStartupAsDouble;
                            acted = acknowledged = selected = sampled = false; slowest = 0;
                        }
                    }
                }
                if (sequence < 0 || acknowledged) return;
                if (Elapsed > (command == "finale-wait-timeout" ? EscapeFinaleState.Duration+15 : 55)) throw new InvalidOperationException("command timeout");
                Step();
            }
            catch (IOException) { /* The coordinator atomically replaces a tiny control file. Retry a transient file lock. */ }
            catch (Exception exception) { Fail(exception.Message); }
        }

        private void Step()
        {
            // Every computer of a test deals the same stone puzzle and the same gate keys.
            RoomTestRun.TestStoneSeed = stoneSeed; RoomTestRun.TestKeySeed = keySeed; RoomTestRun.TestFindSeed = findSeed;
            var local = Local;
            if (StepChase()) return;
            if (StepFlashlightFirst()) return;
            if (StepFieldMap()) return;
            if (StepSecurityAccess()) return;
            if (StepNavigationTrial()) return;
            if (StepJourneyProgression()) return;
            if (StepLayoutChoice()) return;
            if (StepNewFloorGates()) return;
            if (StepNewFloorKeys()) return;
            if (StepNewFloorSpeed()) return;
            if (StepNewFloorFinds()) return;
            if (StepNewFloorCrouch()) return;
            if (StepNewFloorJump()) return;
            if (StepNewFloorClues()) return;
            if (StepNewFloorPipes()) return;
            if (StepNewFloorStones()) return;
            if (StepNewFloorRound()) return;
            if (StepSpectatorRejoin()) return;
            if (StepParticipantIdentity()) return;
            if (StepJourneyRoster()) return;
            if (StepFacilityLayout()) return;
            if (StepLevelLayout()) return;
            if (StepWallPresentation()) return;
            if (StepVoiceBounds()) return;
            if (StepSectorRadio()) return;
            if (StepPvpEntry()) return;
            if (StepFloorContent()) return;
            if (StepFloorProgress()) return;
            if (StepClueBinding()) return;
            if (StepCaptureBinding()) return;
            if (StepPartyVoice()) return;
            if (StepSpectatorPerformance()) return;
            if (StepInputOrdering()) return;
            if (StepExitBinding()) return;
            if (StepSpawnBinding()) return;
            if (StepRoundLifecycle()) return;
            if (StepVoiceContinuity()) return;
            if (StepDefensePresentation()) return;
            if (StepDefenseBinding()) return;
            if (StepVoicePanel()) return;
            if (StepCctvPoseBinding()) return;
            if (local != null) local.SubmitTestInput(Vector2.zero, command.Contains("rescue") && slot == 2 ? 0 : 90);
            if (StepEscapeFinale()) return;
            if (StepAutomaticWall()) return;
            if (StepShiftingWall()) return;
            if (StepStationCommand()) return;
            switch (command)
            {
                case "ready":
                    if (local == null || Run == null || !Run.IsSpawned || Run.Lobby.Count != 4 || Elapsed < 0.5) return;
                    File.WriteAllText(Path.Combine(folder, sequence + "-" + slot + ".id"), manager.LocalClientId.ToString());
                    for (int i = 0; i < 4; i++)
                    {
                        string peer = Path.Combine(folder, sequence + "-" + i + ".id");
                        if (!File.Exists(peer) || !ulong.TryParse(File.ReadAllText(peer), out ids[i])) return;
                    }
                    mask = local.LocalCamera.cullingMask; fov = local.LocalCamera.fieldOfView;
                    near = local.LocalCamera.nearClipPlane; far = local.LocalCamera.farClipPlane;
                    Require((mask & (1 << CctvRules.HiddenLayer)) != 0 && Run.CctvReady, "live view/privacy missing after join");
                    View(false); Ack(); break;
                case "start-client": case "start-host":
                    targetSlot = command == "start-client" ? 1 : 0; monsterSlot = targetSlot == 1 ? 0 : 1;
                    if (!acted && slot == 0)
                    {
                        acted = true; int index = -1;
                        for (int i = 0; i < 4; i++) if (Run.Lobby.PlayerAt(i) == ids[monsterSlot]) index = i;
                        Require(Run.StartTestPvpRound(index), "round start");
                    }
                    if (Run == null || !Run.PvpRunning || Elapsed < 0.5) return;
                    Require(local.Life.Captures == 0 && local.Life.IsFree && !local.RejoinedSpectator, "fresh round retained life or spectator mode");
                    View(false); Ack(); break;
                case "target-client3": targetSlot = 3; Ack(); break;
                case "end-round":
                    if (!acted && slot == 0) { acted = true; Require(Run.TryEndPvpRound(), "host end"); }
                    if (Run.PvpRunning || Elapsed < 0.5) return;
                    // A delayed lobby snapshot can arrive just before this Update, before camera/audio cleanup.
                    if (!sampled) { sampled = true; return; } // Observe one complete presentation frame first.
                    View(false); CheckWarningLamps(false); Ack(); break;
                case "place-attack": case "place-rescue":
                    if (!acted && slot == 0)
                    {
                        acted = true;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 pos = new Vector3(-9 + i, 0.1f, -3);
                            if (command == "place-attack")
                            {
                                if (i == monsterSlot) pos = new Vector3(-11, 0.1f, 0);
                                if (i == targetSlot) pos = new Vector3(-9.5f, 0.1f, 0);
                            }
                            else
                            {
                                if (i == targetSlot) pos = Run.HoldingPosition(ids[targetSlot]);
                                if (i == 2) pos = Run.HoldingPosition(ids[targetSlot]) + Vector3.back * 1.5f;
                            }
                            Player(i).ResetForRunOnServer(pos);
                        }
                    }
                    if (Elapsed > 0.8) Ack(); break;
                case "capture": case "eliminate":
                    if (!acted && slot == monsterSlot && Elapsed >= 0.7)
                    { acted = true; local.SendTestRawAttack(90, 0, Run.Stamp); }
                    var expected = command == "capture" ? SurvivorCondition.Imprisoned : SurvivorCondition.Eliminated;
                    if (Player(targetSlot).Life.Condition != expected || Elapsed < 1.2) return;
                    if (command == "eliminate" && slot == targetSlot && !selected)
                    {
                        selected = true;
                        Require(!local.SelectCctvCamera(2) && !local.TryTriggerCctvWarning(), "eliminated station control");
                        Require(local.SelectSpectatorTarget(ids[monsterSlot]), "monster spectating"); return;
                    }
                    View(false); Ack(); break;
                case "rescue":
                    if (slot == 2 && Elapsed >= 0.4) local.HoldTestRescue(Player(targetSlot));
                    if (!Player(targetSlot).Life.IsFree || Elapsed < 2.6) return;
                    Require(Player(targetSlot).Life.Captures == 1, "rescue capture count");
                    View(false); Ack(); break;
                case "protection-expired":
                    if (Elapsed >= 3.4 && !Player(targetSlot).IsProtected) Ack(); break;
                case "leave-client":
                    // Older lifecycle scenarios need a lobby departure. End explicitly when the leaving player is a survivor.
                    string leavePermit = Path.Combine(folder, sequence + "-leave-permit.txt");
                    if (slot == 0 && !acted)
                    {
                        bool monsterLeaving = Run.PvpRunning && Run.Lobby.Monster == ids[1];
                        if (!monsterLeaving && Run.PvpRunning) Require(Run.TryEndPvpRound(), "fixture host end before survivor leaves");
                        File.WriteAllText(leavePermit, monsterLeaving ? "monster" : "lobby");
                        acted = true;
                    }
                    if (slot == 1)
                    {
                        if (!acted && File.Exists(leavePermit))
                        { acted = true; previousId = manager.LocalClientId; manager.Shutdown(); }
                        if (Offline()) Ack();
                    }
                    else if (Run != null && !Run.PvpRunning && Run.Lobby.Count == 3 && Elapsed > 0.5)
                    {
                        // Observe LateUpdate cleanup after the lobby transition, as in end-round.
                        if(!sampled){sampled=true;return;}
                        var expectedReason = File.ReadAllText(leavePermit) == "monster" ? PvpStopReason.PlayerLeft : PvpStopReason.HostEnded;
                        Require(Run.Lobby.Reason == expectedReason, "unexpected fixture departure result"); View(false); Ack();
                    }
                    break;
                case "rejoin-client":
                    if (slot == 1 && !acted)
                    {
                        acted = true;
                        Require(session.StartTestSession(false), "client rejoin");
                        Debug.Log("[BPVP-CCTV-LIFECYCLE] rejoin requested; port=" +
                            session.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>().ConnectionData.Port);
                    }
                    if (local == null || Run == null || Run.Lobby.Count != 4 || Elapsed < 0.5) return;
                    if (slot == 1) Require(manager.LocalClientId != previousId, "rejoin retained old connection ID");
                    View(false); Ack(); break;
                case "stop-host":
                    if (slot == 0 && !acted) { acted = true; manager.Shutdown(); }
                    if (Offline()) Ack(); break;
                case "rehost":
                    if (slot == 0)
                    {
                        if (!acted) { acted = true; Require(session.StartTestSession(true), "host restart"); }
                        if (local == null || Run == null || Run.Lobby.Count != 1 || Elapsed < 0.5) return;
                        Require(Run.PvpEnabled && !Run.PvpRunning && Run.CctvReady, "rehost scene not restored");
                        View(false); Ack();
                    }
                    else if (Offline()) Ack();
                    break;
                case "join-all":
                    if (slot != 0 && !acted) { acted = true; Require(session.StartTestSession(false), "client join after host restart"); }
                    if (local != null && Run != null && Run.Lobby.Count == 4 && Elapsed > 0.5) { View(false); Ack(); }
                    break;
                case "await-host-loss":
                    if (slot == 0) { View(false); Ack(); } // Coordinator kills only its own host after this barrier.
                    else if (Offline()) Ack();
                    break;
                case "finish":
                    if (!Offline()) return;
                    Ack(); done = true;
                    Debug.Log("[BPVP-CCTV-LIFECYCLE] PASS slot=" + slot + " commands=" + completed);
                    Application.Quit(0); break;
                default: throw new InvalidOperationException("unknown command " + command);
            }
        }

        private LanPlayer Player(int index)
        {
            foreach (var p in FindObjectsByType<LanPlayer>()) if (p.IsSpawned && p.OwnerClientId == ids[index]) return p;
            throw new InvalidOperationException("missing player " + index);
        }
        private void View(bool cctv)
        {
            var local = Local;
            bool spectating = local != null && Run != null && Run.PvpRunning &&
                Run.AssignedRole(manager.LocalClientId) == VoiceRole.Survivor && local.Life.Condition == SurvivorCondition.Eliminated;
            Require(local != null && local.CctvAllowed == cctv && local.SpectatingAllowed == spectating &&
                voice.CctvUiRestricted == (cctv || spectating), "view permission");
            Require(Mathf.Abs(AudioListener.volume - (spectating ? 0 : volume)) < 0.001f, "audio volume not restored");
            var camera = local.LocalCamera;
            Require(camera.cullingMask == (cctv || spectating ? CctvRules.Mask(mask) : mask) &&
                camera.fieldOfView == (cctv ? CctvRules.FieldOfView : fov) &&
                camera.nearClipPlane == (cctv ? CctvRules.NearClip : near) &&
                camera.farClipPlane == (cctv ? CctvRules.FarClip : far), "camera settings not restored");
            if (cctv) Require(local.CctvCameraIndex == expectedCamera && local.Life.IsFree && Run.PvpRunning, "CCTV setup");
            if (spectating)
            {
                LanPlayer target = null;
                foreach (var p in FindObjectsByType<LanPlayer>()) if (p.OwnerClientId == local.SpectatorTargetId) target = p;
                Require(target != null && target != local && target.BodyRenderer.forceRenderingOff &&
                    Vector3.Distance(camera.transform.position, target.transform.position + Vector3.up * 1.65f) < 0.1f, "first-person spectator pose/body");
            }
            if (cctv) foreach (var listener in FindObjectsByType<AudioListener>()) if (listener.isActiveAndEnabled)
                Require(Vector3.Distance(listener.transform.position, local.transform.position + Vector3.up * 1.65f) < 0.01f,
                    "station listener followed the remote feed");
            OneView();
        }
        private bool Offline()
        {
            if (manager.IsListening || manager.ShutdownInProgress || manager.IsConnectedClient || Elapsed < 0.5) return false;
            Require(Local == null && Run == null && FindObjectsByType<LanPlayer>().Length == 0, "leftover player/run");
            Require(Mathf.Abs(AudioListener.volume - volume) < 0.001f && !voice.CctvUiRestricted &&
                voice.Profiles.Count == 0 && voice.SymbolHistoryCount == 0, "offline audio/voice state");
            Require(session.OverviewCamera.isActiveAndEnabled, "overview camera missing"); OneView();
            Require(GameObject.Find("CCTV warning lamps") == null, "warning objects survived shutdown");
            Require(GameObject.Find("Survivor CCTV station") == null, "station objects survived shutdown");
            Require(GameObject.Find("Shifting wall Room 1-2") == null, "shifting wall survived shutdown");
            Require(GameObject.Find("Escape warning lamps") == null, "escape lamps survived shutdown");
            var sceneRun = FindAnyObjectByType<RoomTestRun>();
            Require(sceneRun!=null && sceneRun.transform.Find("Prototype holding spots")==null,"holding visuals survived shutdown");
            Require(sceneRun != null && !sceneRun.CctvReady && !sceneRun.RemoteViewPrivacyReady && CctvPrivacy.Gather(sceneRun, out _), "scene unavailable for repeat");
            CctvPrivacy.Gather(sceneRun, out var found);
            Require(found.Count == surfaces.Count, "privacy surface count changed");
            foreach (var r in found)
                Require(surfaces.TryGetValue(r.name, out var expected) && r.gameObject.layer == expected.layer &&
                    r.shadowCastingMode == expected.shadows, "privacy surface not restored: " + r.name);
            return true;
        }
        private static void OneView()
        {
            int cameras = 0, listeners = 0;
            foreach (var c in FindObjectsByType<Camera>()) if (c.isActiveAndEnabled) cameras++;
            foreach (var l in FindObjectsByType<AudioListener>()) if (l.isActiveAndEnabled) listeners++;
            Require(cameras == 1 && listeners == 1, "camera/listener count");
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private void Ack()
        {
            Debug.Log("[BPVP-CCTV-LIFECYCLE] step=" + sequence + " slot=" + slot + " " + command + " volume=" + AudioListener.volume);
            File.WriteAllText(Path.Combine(folder, sequence + "-" + slot + ".ok"), command);
            acknowledged = true; completed++;
        }
        private float slowest;       // the longest frame of this step: a window that hung fails steps that count tenths of a second
        private void Fail(string reason)
        {
            done = true; Debug.LogError("[BPVP-CCTV-LIFECYCLE] FAIL step=" + sequence + " slot=" + slot + " " + command + ": " + reason + " (slowest frame " + (slowest * 1000).ToString("0") + " ms)");
            Application.Quit(2);
        }
        private void OnDestroy() { DetachContinuity(); DetachPartyVoice(); DetachVoiceBounds(); DetachSectorRadio();DetachPipes();DetachContentTrace();RestoreContent(); if (folder != null) AudioListener.volume = originalVolume; }
#endif
    }
}
