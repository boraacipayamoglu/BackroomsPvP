using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private RoomCodeTerminal lookedAtTerminal;
        private string codeDraft = "";
        private double codeFeedbackUntil;
        public CodeSubmitResult LastCodeResult { get; private set; }
        public int CodeReplyCount { get; private set; }
        private static readonly Key[] DigitKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private static readonly Key[] NumpadKeys = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        private void UpdateCodeInput(RoomCodeTerminal terminal)
        {
            if (terminal != lookedAtTerminal) codeDraft = "";
            lookedAtTerminal = terminal;
            if (terminal == null || !terminal.IsSpawned || terminal.IsSolved)
            { codeDraft = ""; return; }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.backspaceKey.wasPressedThisFrame && codeDraft.Length > 0)
                codeDraft = codeDraft.Substring(0, codeDraft.Length - 1);
            for (int digit = 0; digit < 10 && codeDraft.Length < 4; digit++)
                if (keyboard[DigitKeys[digit]].wasPressedThisFrame || keyboard[NumpadKeys[digit]].wasPressedThisFrame)
                    codeDraft += (char)('0' + digit);
            if (keyboard.eKey.wasPressedThisFrame && codeDraft.Length == 4)
            {
                RequestCode(terminal.NetworkObject, new FixedString32Bytes(codeDraft), lookYaw, lookPitch);
                codeDraft = "";
            }
        }

        private bool RequestCode(NetworkObject target, FixedString32Bytes code, float yaw, float pitch)
        {
            if (!IsSpawned || !IsOwner || !PuzzleInteractionAllowed || target == null || !target.IsSpawned) return false;
            SubmitCodeRpc(new NetworkObjectReference(target), code, yaw, pitch, inputStamp, inputLifeEpoch);
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SubmitCodeRpc(NetworkObjectReference target, FixedString32Bytes code, float yaw, float pitch, uint stamp, uint epoch,
            RpcParams rpcParams = default)
        {
            if (!IsServer || !IsSpawned || rpcParams.Receive.SenderClientId != OwnerClientId || !PuzzleInteractionAllowed || !AcceptPlayerInput(stamp, epoch)) return;
            var result = CodeSubmitResult.Rejected;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextInteraction) result = CodeSubmitResult.RateLimited;
            else
            {
                nextInteraction = now + InteractionInterval;
                if (CanReachInteraction(target, yaw, pitch, out var hitObject, out _) &&
                    hitObject.TryGetComponent<RoomCodeTerminal>(out var terminal))
                    result = terminal.SubmitOnServer(code);
            }
            CodeResultRpc(result, stamp, epoch);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void CodeResultRpc(CodeSubmitResult result, uint stamp, uint epoch)
        {
            if (!IsOwner || !AcceptPlayerInput(stamp, epoch) || !PuzzleInteractionAllowed) return;
            LastCodeResult = result;
            CodeReplyCount++;
            codeFeedbackUntil = Time.realtimeSinceStartupAsDouble + 3;
        }

        private void DrawCodePrompt()
        {
            if (lookedAtTerminal == null || !lookedAtTerminal.IsSpawned) return;
            string text = lookedAtTerminal.IsSolved ? "Code accepted. Terminal solved." :
                "Code: " + codeDraft.PadRight(4, '_') + "\n0-9: type | Backspace: erase | E: submit";
            if (Time.realtimeSinceStartupAsDouble < codeFeedbackUntil)
            {
                switch (LastCodeResult)
                {
                    case CodeSubmitResult.Wrong: text += "\nIncorrect code. Try again."; break;
                    case CodeSubmitResult.Rejected: text += "\nNot accepted. Move closer and aim at the terminal."; break;
                    case CodeSubmitResult.RateLimited: text += "\nWait a moment before submitting again."; break;
                }
            }
            GUI.Box(new Rect(Screen.width * 0.5f - 210, Screen.height * 0.5f + 28, 420, 75), text);
        }

#if UNITY_EDITOR || DEBUG
        public bool SendTestCode(NetworkObject target, string code, float yaw, float pitch = 0)
        {
            return Debug.isDebugBuild && RequestCode(target, new FixedString32Bytes(code), yaw, pitch);
        }
#endif
    }
}
