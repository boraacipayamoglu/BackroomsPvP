using System;
using System.IO;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class CctvLifecycleProbe
    {
#if UNITY_EDITOR || DEBUG
        private readonly uint[] orderBases = new uint[4];
        private readonly double[] orderAcceptedAt = new double[4];
        private readonly Vector3[] orderPositions = new Vector3[4];
        private double nextOrderSend, releaseAcceptedAt;
        private uint lastHeldSequence, releaseSequence;

        private bool StepInputOrdering()
        {
            if (command == null || !command.StartsWith("input-", StringComparison.Ordinal)) return false;
            var local = Local;
            Require(local != null && Run != null && Run.PvpRunning, "input fixture requires a running round");
            bool send = Time.realtimeSinceStartupAsDouble >= nextOrderSend;
            if (send) nextOrderSend = Time.realtimeSinceStartupAsDouble + 0.08;
            switch (command)
            {
                case "input-prepare":
                    if (!acted)
                    {
                        acted = true; local.SuspendTestInputSending = true;
                        orderBases[slot] = local.ReserveTestInputSequences(32);
                        File.WriteAllText(Path.Combine(folder, sequence + "-" + slot + ".input"), orderBases[slot].ToString());
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        string path = Path.Combine(folder, sequence + "-" + i + ".input");
                        if (!File.Exists(path) || !uint.TryParse(File.ReadAllText(path), out orderBases[i])) return true;
                    }
                    if (send) SendOrdered(local, orderBases[slot], Vector2.zero, 90, 0);
                    if (Elapsed < 0.8 || slot == 0 && !AllSequences(0)) return true;
                    Ack(); break;
                case "input-newer-stop":
                    if (send) SendOrdered(local, unchecked(orderBases[slot] + 2), Vector2.zero, 100, 10);
                    if (Elapsed < 0.8 || slot == 0 && !AllSequences(2)) return true;
                    if (slot == 0) for (int i = 0; i < 4; i++)
                    {
                        var state = Player(i).TestReceivedInput;
                        orderAcceptedAt[i] = state.AcceptedAt; orderPositions[i] = Player(i).transform.position;
                        Require(state.Yaw == 100 && state.Pitch == 10, "new stop aim");
                    }
                    Ack(); break;
                case "input-replay":
                    if (send)
                    {
                        SendOrdered(local, unchecked(orderBases[slot] + 1), Vector2.up, 270, -20);
                        SendOrdered(local, unchecked(orderBases[slot] + 2), Vector2.right, 180, -30,
                            Run.NetworkObjectId, Run.Defense.Epoch);
                    }
                    if (Elapsed < 1.1) return true;
                    if (slot == 0) for (int i = 0; i < 4; i++)
                    {
                        var state = Player(i).TestReceivedInput;
                        Require(state.Sequence == unchecked(orderBases[i] + 2) && state.Axes == Vector2.zero &&
                            state.Yaw == 100 && state.Pitch == 10 && state.AcceptedAt == orderAcceptedAt[i] &&
                            state.HeldTarget == ulong.MaxValue && Horizontal(Player(i).transform.position, orderPositions[i]) < 0.05f,
                            "old/duplicate input changed stop, aim, hold or freshness; player=" + i);
                    }
                    Ack(); break;
                case "input-invalid":
                    if (send)
                    {
                        SendOrdered(local, unchecked(orderBases[slot] + 20), new Vector2(float.NaN, 0), 110, 15);
                        local.SendTestSequencedInput(unchecked(orderBases[slot] + 21), Vector2.up, 270, 0,
                            Run.Stamp, unchecked(local.Life.Epoch + 1));
                        local.SendTestSequencedInput(unchecked(orderBases[slot] + 22), Vector2.up, 270, 0,
                            unchecked(Run.Stamp - 2), local.Life.Epoch);
                        SendOrdered(local, unchecked(orderBases[slot] + 3), Vector2.zero, 110, 15);
                    }
                    if (Elapsed < 0.8 || slot == 0 && !AllSequences(3)) return true;
                    if (slot == 0) for (int i = 0; i < 4; i++)
                    {
                        var state = Player(i).TestReceivedInput;
                        Require(state.Yaw == 110 && state.Pitch == 15 && state.Axes == Vector2.zero, "invalid packet poisoned stream");
                        orderPositions[i] = Player(i).transform.position;
                    }
                    Ack(); break;
                case "input-resume":
                    local.SuspendTestInputSending = false;
                    local.SubmitTestInput(Elapsed < 1.2 ? Vector2.up : Vector2.zero, 0);
                    if (Elapsed < 2.0) return true;
                    if (slot == 0) for (int i = 0; i < 4; i++)
                    {
                        var player = Player(i);
                        Require(unchecked((int)(player.TestReceivedInput.Sequence - (orderBases[i] + 3))) > 0 &&
                            Horizontal(player.transform.position, orderPositions[i]) > 1, "normal input did not resume; player=" + i);
                    }
                    Ack(); break;
                case "input-hold-begin":
                    local.SuspendTestInputSending = true;
                    if (slot == 2 && send)
                    {
                        lastHeldSequence = local.ReserveTestInputSequences();
                        SendOrdered(local, lastHeldSequence, Vector2.zero, 0, 0,
                            Player(targetSlot).NetworkObjectId, Player(targetSlot).Life.Epoch);
                    }
                    if (Elapsed < 0.8) return true;
                    if (slot == 0)
                    {
                        var hold = Player(2).TestReceivedInput;
                        if (hold.HeldTarget != Player(targetSlot).NetworkObjectId || hold.HoldBegan < 0) return true;
                        Require(Player(targetSlot).Life.Condition == SurvivorCondition.Imprisoned, "hold completed before release test");
                    }
                    Ack(); break;
                case "input-hold-release":
                    string releasePath = Path.Combine(folder, sequence + ".release");
                    if (slot == 2 && !acted)
                    {
                        acted = true; releaseSequence = local.ReserveTestInputSequences();
                        File.WriteAllText(releasePath, releaseSequence.ToString());
                    }
                    if (!File.Exists(releasePath) || !uint.TryParse(File.ReadAllText(releasePath), out releaseSequence)) return true;
                    if (slot == 2 && send) SendOrdered(local, releaseSequence, Vector2.zero, 0, 0);
                    if (Elapsed < 0.8) return true;
                    if (slot == 0)
                    {
                        var hold = Player(2).TestReceivedInput;
                        if (hold.Sequence != releaseSequence || hold.HeldTarget != ulong.MaxValue || hold.HoldBegan >= 0) return true;
                        releaseAcceptedAt = hold.AcceptedAt;
                        Require(Player(targetSlot).Life.Condition == SurvivorCondition.Imprisoned, "release failed to cancel rescue");
                    }
                    Ack(); break;
                case "input-held-replay":
                    if (slot == 2 && send) SendOrdered(local, lastHeldSequence, Vector2.zero, 0, 0,
                        Player(targetSlot).NetworkObjectId, Player(targetSlot).Life.Epoch);
                    if (Elapsed < 3.0) return true;
                    if (slot == 0)
                    {
                        var hold = Player(2).TestReceivedInput;
                        Require(hold.Sequence == releaseSequence && hold.HeldTarget == ulong.MaxValue && hold.HoldBegan < 0 &&
                            hold.AcceptedAt == releaseAcceptedAt && Player(targetSlot).Life.Condition == SurvivorCondition.Imprisoned,
                            "old held rescue restarted after newer release");
                    }
                    Ack(); break;
                case "input-resume-hold":
                    local.SuspendTestInputSending = false;
                    local.SubmitTestInput(Vector2.zero, slot == 2 ? 0 : 90);
                    if (Elapsed >= 0.5) Ack(); break;
                default: throw new InvalidOperationException("unknown input command " + command);
            }
            return true;
        }

        private bool AllSequences(uint offset)
        {
            for (int i = 0; i < 4; i++)
                if (Player(i).TestReceivedInput.Sequence != unchecked(orderBases[i] + offset)) return false;
            return true;
        }
        private void SendOrdered(LanPlayer player, uint value, Vector2 axes, float yaw, float pitch,
            ulong target = ulong.MaxValue, uint targetEpoch = 0) =>
            player.SendTestSequencedInput(value, axes, yaw, pitch, Run.Stamp, player.Life.Epoch, target, targetEpoch);
        private static float Horizontal(Vector3 a, Vector3 b)
        { a.y = b.y = 0; return Vector3.Distance(a, b); }
#endif
    }
}
