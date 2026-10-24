using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private LanPlayer spectatedPlayer;
        private bool savedTargetRenderingOff;
        public ulong SpectatorTargetId => spectatedPlayer != null ? spectatedPlayer.OwnerClientId : ulong.MaxValue;
        private List<LanPlayer> SpectatorTargets()
        {
            var result = new List<LanPlayer>(); var run = RoomTestRun.Active;
            if (!SpectatingAllowed || run == null) return result;
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
            {
                if (!obj.TryGetComponent<LanPlayer>(out var player) || player == this || !player.IsSpawned) continue;
                var role = run.AssignedRole(player.OwnerClientId);
                if (role == VoiceRole.Monster || role == VoiceRole.Survivor && player.Life.Condition != SurvivorCondition.Eliminated)
                    result.Add(player);
            }
            result.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId)); return result;
        }
        public bool SelectSpectatorTarget(ulong owner)
        {
            foreach (var player in SpectatorTargets()) if (player.OwnerClientId == owner) { SetSpectatorTarget(player); return true; }
            return false;
        }
        private void CycleSpectatorTarget(int direction)
        {
            var targets = SpectatorTargets(); if (targets.Count == 0) { RestoreSpectatorTarget(); return; }
            int current = targets.IndexOf(spectatedPlayer);
            int next = current < 0 ? 0 : (current + direction + targets.Count) % targets.Count;
            SetSpectatorTarget(targets[next]);
        }
        private void SetSpectatorTarget(LanPlayer target)
        {
            if (spectatedPlayer == target) return;
            RestoreSpectatorTarget(); spectatedPlayer = target;
            if (target.BodyRenderer != null)
            { savedTargetRenderingOff = target.BodyRenderer.forceRenderingOff; target.BodyRenderer.forceRenderingOff = true; }
        }
        private void RestoreSpectatorTarget()
        {
            if (spectatedPlayer != null && spectatedPlayer.BodyRenderer != null)
                spectatedPlayer.BodyRenderer.forceRenderingOff = savedTargetRenderingOff;
            spectatedPlayer = null;
        }
        private void UpdateSpectatorView()
        {
            var targets = SpectatorTargets();
            if (!targets.Contains(spectatedPlayer)) { RestoreSpectatorTarget(); if (targets.Count > 0) SetSpectatorTarget(targets[0]); }
            var keyboard = Keyboard.current;
            if (Application.isFocused && keyboard != null)
            {
                if (keyboard.leftArrowKey.wasPressedThisFrame) CycleSpectatorTarget(-1);
                if (keyboard.rightArrowKey.wasPressedThisFrame) CycleSpectatorTarget(1);
            }
            if (spectatedPlayer == null) { LocalCamera.cullingMask = 0; return; }
            LocalCamera.fieldOfView = savedCctvFov; LocalCamera.nearClipPlane = savedCctvNear; LocalCamera.farClipPlane = savedCctvFar;
            LocalCamera.transform.SetPositionAndRotation(spectatedPlayer.transform.TransformPoint(spectatedPlayer.cameraOffset),
                Quaternion.Euler(spectatedPlayer.flashlightPitch.Value, spectatedPlayer.transform.eulerAngles.y, 0));
        }
        internal void DrawSpectatorControls()
        {
            GUILayout.Label("ELIMINATED | FIRST-PERSON SPECTATING");
            GUILayout.Label(spectatedPlayer == null ? "Waiting for a target" : "Watching Player " + SpectatorTargetId + " | " +
                RoomTestRun.Active.AssignedRole(SpectatorTargetId));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous (Left)")) CycleSpectatorTarget(-1);
            if (GUILayout.Button("Next (Right)")) CycleSpectatorTarget(1);
            GUILayout.EndHorizontal();
            GUILayout.Label("Normal voice/audio off | No station controls");
        }
    }
}
