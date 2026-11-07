using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private PvpLobbyState originalRejoinLobby;
        private RoundResult priorRejoinResult;
        private EscapeFinaleState savedRejoinFinale;
        private uint rejoinStamp;
        private int rejoinPuzzle, rejoinDenials;
        private readonly ulong[] rejoinParticipants = new ulong[4];
        private readonly byte[] rejoinPcm = new byte[VoiceAudioBuffer.FrameBytes];
        private long rejoinReceived, rejoinSent;
        private Vector3 rejoinFeet;

        private bool StepSpectatorRejoin()
        {
            if (!command.StartsWith("return-", StringComparison.Ordinal)) return false;
            switch (command)
            {
                case "return-snapshot":
                    if (Local == null || !Run.PvpRunning || !Run.Station.Occupied) return true;
                    Require(Run.Station.Operator == ids[1] && Run.Terminal.IsSolved && Run.Finale.Started, "test puzzle/station setup");
                    originalRejoinLobby = Run.Lobby;
                    priorRejoinResult = Run.LastResult;
                    savedRejoinFinale = Run.Finale;
                    rejoinStamp = Run.Stamp;
                    rejoinPuzzle = Run.Terminal.PuzzleId;
                    if (slot == 0)
                        for (int i = 0; i < ids.Length; i++)
                            Require(session.TryGetParticipantId(ids[i], out rejoinParticipants[i]), "original participant mapping");
                    break;
                case "return-leave1": case "return-leave2": case "return-leave3":
                    return ObserveRejoinDeparture(command[command.Length - 1] - '0');
                case "return-deny-new": case "return-deny-active":
                    return ObserveRejoinDenial(command == "return-deny-new" ? 0 : 2);
                case "return-join1": case "return-join2": case "return-join3":
                    return ObserveRejoin(command[command.Length - 1] - '0');
                case "return-blocked": case "return-listen":
                    return ExerciseSpectatorPermissions(command == "return-listen");
                default:
                    throw new InvalidOperationException("Unknown spectator rejoin command");
            }
            Ack(); return true;
        }

        private bool ObserveRejoinDeparture(int leaving)
        {
            // Slot 1 exercises a client shutdown twice, which can take the full transport
            // timeout to reach the simulated host. Use server disconnects for the later outcome cases.
            string permit = Path.Combine(folder, sequence + "-server-disconnect.ok");
            if (slot == 0 && leaving != 1 && !acted)
            {
                manager.DisconnectClient(ids[leaving]);
                File.WriteAllText(permit, "disconnected");
                acted = true;
            }
            if (slot == leaving)
            {
                if (!acted && (leaving == 1 || File.Exists(permit)))
                {
                    acted = true;
                    if (manager.IsListening && !manager.ShutdownInProgress) manager.Shutdown();
                }
                if (Offline()) Ack();
                return true;
            }
            if (Local == null || Run == null || RejoinPlayer(ids[leaving]) != null ||
                voice.Profiles.ContainsKey(ids[leaving]) || Elapsed < 0.8) return true;
            if (leaving == 3)
            {
                if (Run.PvpRunning || !Run.LastResult.HasResult) return true;
                if (!sampled) { sampled = true; return true; }
                Require(Run.LastResult.Reason == PvpStopReason.MonsterWon && Run.LastResult.Count == 4 &&
                    Run.LastResult.Monster == originalRejoinLobby.Monster && Run.Stamp == unchecked(rejoinStamp + 2),
                    "last free survivor departure should award the monster one result");
                Require(!Local.SpectatingAllowed && Mathf.Abs(AudioListener.volume - volume) < 0.001f,
                    "results did not restore local view/audio");
            }
            else
            {
                Require(!Run.Station.Occupied, "departed station lease retained");
                AssertContinuingRound();
                if (leaving == 2 && slot == 1)
                {
                    if (!sampled) { sampled = true; return true; }
                    Require(Local.SpectatorTargetId == ids[3], "spectator did not follow remaining teammate");
                }
            }
            Ack(); return true;
        }

        private bool ObserveRejoinDenial(int profile)
        {
            if (slot == 1)
            {
                if (!acted)
                {
                    acted = true;
                    Require(session.SelectLanProfile(profile) && session.StartTestSession(false), "attempt running-round admission");
                }
                Require(Local == null, "ineligible profile admitted");
                if (!Offline() || !File.Exists(Path.Combine(folder, sequence + "-denial.ok"))) return true;
                Require(session.SelectLanProfile(1), "restore original local profile");
            }
            else if (slot == 0)
            {
                using var stream = new FileStream(Path.Combine(folder, "peer-0.log"), FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                int rejected = 0;
                for (string line = reader.ReadLine(); line != null; line = reader.ReadLine())
                    if (line.Contains(" event=approval-rejected ") && line.Contains(" detail=running ")) rejected++;
                if (rejected <= rejoinDenials) return true;
                rejoinDenials = rejected;
                Require(IdentityRegistry.ActiveCount == 3 && IdentityRegistry.RememberedCount == 4,
                    "denied connection used an identity or seat");
                File.WriteAllText(Path.Combine(folder, sequence + "-denial.ok"), "rejected");
            }
            Ack(); return true;
        }

        private bool ObserveRejoin(int returning)
        {
            string binding = Path.Combine(folder, sequence + "-returning.id");
            if (slot == returning)
            {
                if (!acted) { acted = true; Require(session.StartTestSession(false), "return using saved LAN profile"); }
                if (Local == null || Elapsed < 0.8) return true;
                File.WriteAllText(binding, manager.LocalClientId.ToString());
            }
            if (Local == null || Run == null || !File.Exists(binding) || !ulong.TryParse(File.ReadAllText(binding), out ulong connection)) return true;
            var player = RejoinPlayer(connection);
            if (player == null || !voice.Profiles.ContainsKey(connection) || Elapsed < 0.8) return true;
            Require(connection != ids[returning], "return reused the departing connection ID");
            if (returning == 3)
            {
                Require(!Run.PvpRunning && !player.RejoinedSpectator && player.BodyRenderer.enabled,
                    "new lobby arrival inherited the ended round's spectator mode");
            }
            else
            {
                AssertContinuingRound();
                Require(player.RejoinedSpectator && player.Life.Condition == SurvivorCondition.Healthy &&
                    !player.BodyRenderer.enabled && !player.GetComponent<CharacterController>().enabled &&
                    !player.GetComponent<CapsuleCollider>().enabled && Run.AssignedRole(connection) == VoiceRole.Unknown,
                    "returning spectator acquired a gameplay role, visible body, collision or changed life");
                if (slot == 0)
                {
                    Require(session.TryGetParticipantId(connection, out ulong participant) && participant == rejoinParticipants[returning] &&
                        ReadJourneyRoster(Run).TryGetConnection(connection, out var member) &&
                        member.Mode == JourneyConnectionMode.RejoinedSpectator, "return did not bind the original identity in spectator mode");
                }
                if (slot == returning)
                {
                    if (!sampled) { sampled = true; return true; }
                    ulong target = returning == 1 ? ids[2] : ids[3];
                    Require(player.SpectatingAllowed && player.SpectatorTargetId == target &&
                        !player.SelectSpectatorTarget(ids[0]) && player.LocalCamera.cullingMask == CctvRules.Mask(mask) &&
                        AudioListener.volume == 0, "return did not immediately follow a surviving teammate privately");
                }
            }
            ids[returning] = connection;
            Ack(); return true;
        }

        private bool ExerciseSpectatorPermissions(bool listening)
        {
            if (Local == null || Elapsed < 0.4) return true;
            AssertContinuingRound();
            if (!acted)
            {
                acted = true;
                if (slot == 0)
                {
                    Vector3 feet = Run.Terminal.StandingFeet;
                    Player(1).ResetForRunOnServer(feet);
                    Player(2).ResetForRunOnServer(feet + Vector3.right);
                    Player(3).ResetForRunOnServer(feet + Vector3.forward);
                }
            }
            if (!sampled && Elapsed >= 1)
            {
                sampled = true; rejoinReceived = voice.ReceivedPackets; rejoinSent = voice.SentPackets;
                rejoinFeet = Player(1).transform.position;
                if (slot == 1)
                {
                    Require(!Local.CanAttack && !Local.TryToggleFlashlight() && !Local.CctvAllowed && !voice.TestCanSetupMicrophone(),
                        "spectator local action or microphone allowed");
                    Local.SendTestStaleFlashlight(Run.Stamp);
                    Local.SendTestStaleCode(Run.Stamp, Run.Terminal.NetworkObject, PuzzleMapping.Answer(Run.Terminal.PuzzleId), 180);
                    Local.SendTestRawAttack(180, 0, Run.Stamp);
                }
            }
            if (sampled && Elapsed >= 1.2 && Elapsed < 2)
            {
                if (slot == 1 && !listening)
                    Local.SendTestLifeInput(Run.Stamp, Local.Life.Epoch, Vector2.one, 90, null, 0);
                if (slot == (listening ? 2 : 1)) voice.SendTestFrame(VoiceChannel.Radio, rejoinPcm);
            }
            if (Elapsed < 2.6) return true;
            if (slot == 0)
                Require(Vector3.Distance(Player(1).transform.position, rejoinFeet) < 0.05f &&
                    !Player(1).FlashlightIsOn && !Run.Station.Occupied, "spectator action changed server state");
            if (slot == 1) Require(Local.CodeReplyCount == 0 && voice.ReceivedPackets == rejoinReceived,
                "spectator code or voice playback escaped its guard");
            if (!listening) Require(voice.ReceivedPackets == rejoinReceived, "spectator radio reached a peer");
            if (slot == (listening ? 2 : 1)) Require(voice.SentPackets > rejoinSent, "raw radio probe did not send");
            if (listening && slot == 3) Require(voice.ReceivedPackets > rejoinReceived, "teammate radio positive control did not deliver");
            Ack(); return true;
        }

        private void AssertContinuingRound() =>
            Require(Run.PvpRunning && Run.Lobby.Equals(originalRejoinLobby) && Run.Stamp == rejoinStamp &&
                Run.LastResult.Equals(priorRejoinResult) && Run.Terminal.IsSolved &&
                Run.Terminal.PuzzleId == rejoinPuzzle && Run.Finale.Equals(savedRejoinFinale), "departure or rejoin reset the live round");

        private LanPlayer RejoinPlayer(ulong owner)
        {
            foreach (var obj in manager.SpawnManager.SpawnedObjects.Values)
                if (obj.IsSpawned && obj.OwnerClientId == owner && obj.TryGetComponent<LanPlayer>(out var player)) return player;
            return null;
        }
#endif
    }
}
