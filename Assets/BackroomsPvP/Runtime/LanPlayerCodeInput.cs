using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private RoomCodeTerminal lookedAtTerminal;
        private RoomCodeTerminal openCodeTerminal;
        private string codeDraft = "";
        private int codeWindowPuzzle;
        private bool codePending;
        private double codeFeedbackUntil;
        private double codeSuccessUntil;
        private readonly CodeTerminalWindow codeWindow = new CodeTerminalWindow();
        public bool CodeWindowOpen => openCodeTerminal != null;
        public CodeSubmitResult LastCodeResult { get; private set; }
        public int CodeReplyCount { get; private set; }
        private static readonly Key[] DigitKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private static readonly Key[] NumpadKeys = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        private void OpenCodeWindow(RoomCodeTerminal terminal)
        {
            openCodeTerminal = terminal;
            codeWindowPuzzle = terminal.PuzzleId;
            codeDraft = "";
            codeFeedbackUntil = 0;
            codeSuccessUntil = 0;
            SetCursorLocked(false);
            StopForCodeEntry(Time.realtimeSinceStartupAsDouble);
        }

        private bool CanUseCodeWindow()
        {
            if (!CodeWindowOpen || !openCodeTerminal.IsSpawned || openCodeTerminal.PuzzleId != codeWindowPuzzle ||
                !PuzzleInteractionAllowed || !Application.isFocused || LocalCamera == null || !LocalCamera.enabled) return false;
            return TryLookAtInteraction(out var hit) && hit.collider.GetComponentInParent<RoomCodeTerminal>() == openCodeTerminal;
        }

        private void UpdateCodeWindow(Keyboard keyboard)
        {
            if (!CanUseCodeWindow()) { CloseCodeWindow(false); return; }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { CloseCodeWindow(true); return; }
            double now = Time.realtimeSinceStartupAsDouble;
            if (now >= nextInputSend) StopForCodeEntry(now);

            if (openCodeTerminal.IsSolved)
            {
                if (codeSuccessUntil == 0) codeSuccessUntil = now + 1.1;
                if (now >= codeSuccessUntil) CloseCodeWindow(true);
                return;
            }

            if (keyboard == null || codePending) return;
            if (keyboard.backspaceKey.wasPressedThisFrame) EditCode(CodeTerminalWindow.Delete);
            for (int digit = 0; digit < 10 && codeDraft.Length < 4; digit++)
                if (keyboard[DigitKeys[digit]].wasPressedThisFrame || keyboard[NumpadKeys[digit]].wasPressedThisFrame) EditCode(digit);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) SubmitCodeWindow();
        }

        private void StopForCodeEntry(double now)
        {
            nextInputSend = now + InputInterval;
            SubmitInput(Vector2.zero, lookYaw, lookPitch, inputStamp, inputLifeEpoch);
        }

        private void CloseCodeWindow(bool lockMouse)
        {
            openCodeTerminal = null;
            lookedAtTerminal = null;
            codeDraft = "";
            codeSuccessUntil = 0;
            if (lockMouse && Application.isFocused && PuzzleInteractionAllowed) SetCursorLocked(true);
        }

        private void ResetCodeEntry()
        {
            CloseCodeWindow(false);
            codePending = false;
            codeFeedbackUntil = 0;
            LastCodeResult = CodeSubmitResult.None;
        }

        private void EditCode(int key)
        {
            if (codePending || !CodeWindowOpen || openCodeTerminal.IsSolved) return;
            if (key == CodeTerminalWindow.Clear) codeDraft = "";
            else if (key == CodeTerminalWindow.Delete && codeDraft.Length > 0) codeDraft = codeDraft[..^1];
            else if (key >= 0 && codeDraft.Length < 4) codeDraft += (char)('0' + key);
            codeFeedbackUntil = 0;
        }

        private void SubmitCodeWindow()
        {
            if (codePending || codeDraft.Length != 4 || !CanUseCodeWindow() || openCodeTerminal.IsSolved) return;
            codePending = true; // A host may receive its reply during the request.
            codeFeedbackUntil = 0;
            if (RequestCode(openCodeTerminal.NetworkObject, new FixedString32Bytes(codeDraft), lookYaw, lookPitch))
                codeDraft = "";
            else codePending = false;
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
            if (codePending) codeFeedbackUntil = Time.realtimeSinceStartupAsDouble + 3;
            codePending = false;
        }

        private void DrawCodePrompt()
        {
            if (lookedAtTerminal == null || !lookedAtTerminal.IsSpawned) return;
            GUI.Box(new Rect(Screen.width * 0.5f - 155, Screen.height * 0.5f + 28, 310, 30),
                lookedAtTerminal.IsSolved ? "Code accepted. Terminal solved." : "E  Open code terminal");
        }

        private void DrawCodeWindow()
        {
            bool solved = openCodeTerminal.IsSolved;
            var feedback = Time.realtimeSinceStartupAsDouble < codeFeedbackUntil ? LastCodeResult : CodeSubmitResult.None;
            int action = codeWindow.Draw(openCodeTerminal.WindowSurface, codeDraft, solved, codePending, feedback);
            switch (action)
            {
                case CodeTerminalWindow.None: break;
                case CodeTerminalWindow.Close: CloseCodeWindow(true); break;
                case CodeTerminalWindow.Verify: SubmitCodeWindow(); break;
                default: EditCode(action); break;
            }
        }

#if UNITY_EDITOR || DEBUG
        public bool SendTestCode(NetworkObject target, string code, float yaw, float pitch = 0)
        {
            return Debug.isDebugBuild && RequestCode(target, new FixedString32Bytes(code), yaw, pitch);
        }
#endif
    }
}
