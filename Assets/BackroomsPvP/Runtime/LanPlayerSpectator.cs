using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private LanPlayer spectatedPlayer;
        private bool savedTargetRenderingOff, spectatorPoseReady;
        private Vector3 lastSpectatorBody;
        private uint lastSpectatorLife;
        private double nextSpectatorRefresh;
        private string spectatorCaption = "Waiting for a target";
        private readonly List<LanPlayer> spectatorTargets = new List<LanPlayer>(4);
        private readonly SpectatorLookSmoothing spectatorLook = new SpectatorLookSmoothing();
        private struct Entry { public LanPlayer Player; public VoiceRole Role; public SurvivorCondition Life; public GUIContent Label; }
        private readonly Entry[] spectatorEntries = new Entry[4];
        public ulong SpectatorTargetId => spectatedPlayer != null ? spectatedPlayer.OwnerClientId : ulong.MaxValue;
        public bool SpectatorSmoothing { get; private set; } = true;
#if UNITY_EDITOR || DEBUG
        public long SpectatorLastAllocatedBytes { get; private set; }
        public double SpectatorLastMicroseconds { get; private set; }
        public void SetTestSpectatorSmoothing(bool value) { SpectatorSmoothing = value; spectatorPoseReady = false; }
#endif
        private bool ValidSpectatorTarget(LanPlayer player)
        {
            var run = RoomTestRun.Active;
            if (player == null || player == this || !player.IsSpawned || player.RejoinedSpectator || run == null) return false;
            var role = run.AssignedRole(player.OwnerClientId);
            return role == VoiceRole.Monster && !RejoinedSpectator ||
                role == VoiceRole.Survivor && player.Life.Condition != SurvivorCondition.Eliminated;
        }
        private void RefreshSpectatorTargets(bool force)
        {
            if (!SpectatingAllowed || !force && Time.unscaledTimeAsDouble < nextSpectatorRefresh) return;
            nextSpectatorRefresh = Time.unscaledTimeAsDouble + 0.2;
            spectatorTargets.Clear();
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjects.Values)
                if (obj.TryGetComponent<LanPlayer>(out var player) && ValidSpectatorTarget(player))
                {
                    int index = spectatorTargets.Count;
                    while (index > 0 && spectatorTargets[index - 1].OwnerClientId > player.OwnerClientId) index--;
                    spectatorTargets.Insert(index, player);
                }
            for (int i = 0; i < spectatorTargets.Count; i++)
            {
                var player = spectatorTargets[i]; var role = RoomTestRun.Active.AssignedRole(player.OwnerClientId);
                ref var entry = ref spectatorEntries[i];
                if (entry.Player != player || entry.Role != role || entry.Life != player.Life.Condition || entry.Label == null)
                {
                    entry.Player = player; entry.Role = role; entry.Life = player.Life.Condition;
                    if (entry.Label == null) entry.Label = new GUIContent();
                    entry.Label.text = "Player " + player.OwnerClientId + " | " + role + " | " + entry.Life;
                    if (spectatedPlayer == player) spectatorCaption = entry.Label.text;
                }
            }
        }
        public bool SelectSpectatorTarget(ulong owner)
        {
            if (!SpectatingAllowed) return false;
            RefreshSpectatorTargets(true);
            for (int i = 0; i < spectatorTargets.Count; i++)
                if (spectatorTargets[i].OwnerClientId == owner) { SetSpectatorTarget(spectatorTargets[i]); return true; }
            return false;
        }
        public bool CycleSpectatorTarget(int direction)
        {
            if (!SpectatingAllowed || direction == 0) return false;
            RefreshSpectatorTargets(true);
            if (spectatorTargets.Count == 0) { RestoreSpectatorTarget(); return false; }
            int current = spectatorTargets.IndexOf(spectatedPlayer);
            int next = current < 0 ? 0 : (current + (direction > 0 ? 1 : -1) + spectatorTargets.Count) % spectatorTargets.Count;
            SetSpectatorTarget(spectatorTargets[next]); return true;
        }
        private void SetSpectatorTarget(LanPlayer target)
        {
            if (spectatedPlayer == target) return;
            RestoreSpectatorTarget(); spectatedPlayer = target; spectatorPoseReady = false;
            int index = spectatorTargets.IndexOf(target);
            spectatorCaption = index >= 0 && spectatorEntries[index].Label != null ? spectatorEntries[index].Label.text : "Watching player";
            if (target.BodyRenderer != null)
            { savedTargetRenderingOff = target.BodyRenderer.forceRenderingOff; target.BodyRenderer.forceRenderingOff = true; }
        }
        private void RestoreSpectatorTarget()
        {
            if (spectatedPlayer != null && spectatedPlayer.BodyRenderer != null)
                spectatedPlayer.BodyRenderer.forceRenderingOff = savedTargetRenderingOff;
            spectatedPlayer = null; spectatorPoseReady = false; spectatorCaption = "Waiting for a target";
        }
        private static bool SpectatorClickOverUi(Vector2 position) =>
            position.x < 360 && (position.y > Screen.height - 240 || position.y < 85) ||
            LanVoice.IsOverPanel(position) || RoomTestRun.IsOverPvpPanel(position);
        private void UpdateSpectatorView()
        {
#if UNITY_EDITOR || DEBUG
            long before = GC.GetAllocatedBytesForCurrentThread();
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            UpdateSpectatorViewCore();
#if UNITY_EDITOR || DEBUG
            SpectatorLastAllocatedBytes = GC.GetAllocatedBytesForCurrentThread() - before;
            SpectatorLastMicroseconds = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000000.0 / System.Diagnostics.Stopwatch.Frequency;
#endif
        }
        private void UpdateSpectatorViewCore()
        {
            RefreshSpectatorTargets(false);
            if (!ValidSpectatorTarget(spectatedPlayer))
            {
                RefreshSpectatorTargets(true); RestoreSpectatorTarget();
                if (spectatorTargets.Count > 0) SetSpectatorTarget(spectatorTargets[0]);
            }
            var keyboard = Keyboard.current;
            if (Application.isFocused)
            {
                if (keyboard != null)
                {
                    if (keyboard.leftArrowKey.wasPressedThisFrame) CycleSpectatorTarget(-1);
                    if (keyboard.rightArrowKey.wasPressedThisFrame) CycleSpectatorTarget(1);
#if UNITY_EDITOR || DEBUG
                    if (keyboard.f9Key.wasPressedThisFrame) SetTestSpectatorSmoothing(!SpectatorSmoothing);
#endif
                }
                var mouse = Mouse.current;
                if (mouse != null && !SpectatorClickOverUi(mouse.position.ReadValue()))
                {
                    if (mouse.leftButton.wasPressedThisFrame) CycleSpectatorTarget(-1);
                    if (mouse.rightButton.wasPressedThisFrame) CycleSpectatorTarget(1);
                }
            }
            if (spectatedPlayer == null) { LocalCamera.cullingMask = 0; return; }
            Vector3 body = spectatedPlayer.transform.position;
            bool snap = !spectatorPoseReady || lastSpectatorLife != spectatedPlayer.Life.Epoch ||
                (lastSpectatorBody - body).sqrMagnitude > 4 || Time.unscaledDeltaTime > 0.25f;
            lastSpectatorBody = body; lastSpectatorLife = spectatedPlayer.Life.Epoch; spectatorPoseReady = true;
            Vector3 position = body;
            if (IsServer && SpectatorSmoothing)
                position = spectatedPlayer.hostView.Sample(body, (float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime));
            float yaw = spectatedPlayer.transform.eulerAngles.y, pitch = spectatedPlayer.flashlightPitch.Value;
            Quaternion rotation = SpectatorSmoothing ? spectatorLook.Sample(yaw, pitch, IsServer, Time.unscaledDeltaTime, snap) : Quaternion.Euler(pitch, yaw, 0);
            LocalCamera.fieldOfView = savedCctvFov; LocalCamera.nearClipPlane = savedCctvNear; LocalCamera.farClipPlane = savedCctvFar;
            LocalCamera.transform.SetPositionAndRotation(position + spectatedPlayer.transform.TransformVector(spectatedPlayer.ShownEyeOffset), rotation);
        }
        internal void DrawSpectatorControls()
        {
            RefreshSpectatorTargets(false);
            GUILayout.Label(RejoinedSpectator ? "REJOINED | WATCH YOUR TEAM" : "ELIMINATED | FIRST-PERSON SPECTATING");
            GUILayout.Label(spectatorCaption);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous")) CycleSpectatorTarget(-1);
            if (GUILayout.Button("Next")) CycleSpectatorTarget(1);
            GUILayout.EndHorizontal();
            GUILayout.Label("Left/right mouse or arrows | Select a player:");
            for (int i = 0; i < spectatorTargets.Count; i++)
            {
                bool old = GUI.enabled; GUI.enabled = old && ValidSpectatorTarget(spectatorTargets[i]);
                if (GUILayout.Toggle(spectatedPlayer == spectatorTargets[i], spectatorEntries[i].Label, GUI.skin.button))
                    SetSpectatorTarget(spectatorTargets[i]);
                GUI.enabled = old;
            }
            GUILayout.Label("Normal voice/audio off | No station controls");
#if UNITY_EDITOR || DEBUG
            GUILayout.Label(SpectatorSmoothing ? "F9 comparison: smoothing ON" : "F9 comparison: smoothing OFF");
#endif
        }
    }
}
