using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private int remoteViewMode, cctvCamera, savedCctvMask;
        private float savedCctvFov, savedCctvNear, savedCctvFar, savedCctvVolume;
        private AudioListener stationListener;
        public bool CctvAllowed => IsOwner && UsingCctvStation;
        public bool SpectatingAllowed => CctvRules.SpectatorAllowed(IsSpawned, IsOwner,
            RoomTestRun.Active != null && RoomTestRun.Active.PvpRunning,
            RoomTestRun.Active != null ? RoomTestRun.Active.AssignedRole(OwnerClientId) : VoiceRole.Unknown, Life.Condition);
        public int CctvCameraIndex => cctvCamera;
        public bool SelectCctvCamera(int index)
        {
            if (!CctvAllowed || !RoomTestRun.Active.CctvReady || !RoomTestRun.Active.TryGetCctvPose(index, out _, out _)) return false;
            cctvCamera = index; return true;
        }
        private bool UpdateCctvView()
        {
            int desired = CctvAllowed ? 1 : SpectatingAllowed ? 2 : 0;
            if (desired != remoteViewMode)
            {
                RestoreCctvView();
                if (desired != 0 && LocalCamera != null)
                {
                    remoteViewMode = desired; cctvCamera = 0;
                    savedCctvMask = LocalCamera.cullingMask; savedCctvFov = LocalCamera.fieldOfView;
                    savedCctvNear = LocalCamera.nearClipPlane; savedCctvFar = LocalCamera.farClipPlane;
                    savedCctvVolume = AudioListener.volume;
                }
            }
            if (remoteViewMode == 0 || LocalCamera == null) return false;
            SetCursorLocked(false);
            if (remoteViewMode == 2) AudioListener.volume = 0;
            else UpdateStationListener();
            if (!RoomTestRun.Active.RemoteViewPrivacyReady || (remoteViewMode==1 && !RoomTestRun.Active.CctvReady))
            { LocalCamera.cullingMask = 0; return true; }
            LocalCamera.cullingMask = CctvRules.Mask(savedCctvMask);
            if (remoteViewMode == 2) { UpdateSpectatorView(); return true; }
            var keyboard = Keyboard.current;
            if (Application.isFocused && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectCctvCamera(0);
                if (keyboard.digit2Key.wasPressedThisFrame) SelectCctvCamera(1);
                if (keyboard.digit3Key.wasPressedThisFrame) SelectCctvCamera(2);
                if (keyboard.rKey.wasPressedThisFrame) TryTriggerCctvWarning();
            }
            if (!RoomTestRun.Active.TryGetCctvPose(cctvCamera, out var position, out var rotation))
            { LocalCamera.cullingMask=0; return true; }
            LocalCamera.fieldOfView = CctvRules.FieldOfView;
            LocalCamera.nearClipPlane = CctvRules.NearClip; LocalCamera.farClipPlane = CctvRules.FarClip;
            LocalCamera.transform.SetPositionAndRotation(position, rotation);
            return true;
        }
        private void UpdateStationListener()
        {
            if (localListener != null) localListener.enabled = false;
            if (stationListener == null)
            {
                var anchor = new GameObject("Station operator hearing"); anchor.transform.SetParent(transform, false);
                stationListener = anchor.AddComponent<AudioListener>(); stationListener.enabled = false;
            }
            stationListener.transform.SetPositionAndRotation(transform.TransformPoint(cameraOffset), Quaternion.Euler(lookPitch, lookYaw, 0));
            stationListener.enabled = true;
        }
        private void RestoreCctvView()
        {
            RestoreSpectatorTarget();
            if (stationListener != null) stationListener.enabled = false;
            if (localListener != null) localListener.enabled = localViewActive;
            if (remoteViewMode == 0) return;
            if (remoteViewMode == 2) AudioListener.volume = savedCctvVolume;
            remoteViewMode = 0; cctvCamera = 0;
            if (LocalCamera != null)
            {
                LocalCamera.cullingMask = savedCctvMask; LocalCamera.fieldOfView = savedCctvFov;
                LocalCamera.nearClipPlane = savedCctvNear; LocalCamera.farClipPlane = savedCctvFar;
            }
        }
        internal void DrawCctvControls()
        {
            GUILayout.Label("CCTV STATION | " + Life.Condition + " | Camera " + (cctvCamera + 1));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < CctvRules.CameraCount; i++) if (GUILayout.Button("Camera " + (i + 1))) SelectCctvCamera(i);
            GUILayout.EndHorizontal();
            GUILayout.Label("1-3: cameras | V/B: voice at your station");
            bool previous = GUI.enabled;
            GUI.enabled = previous && RoomTestRun.Active.WarningReady;
            if (GUILayout.Button("R: Warn Room " + (cctvCamera + 1) + " (3 s)")) TryTriggerCctvWarning();
            GUI.enabled = previous;
            double remaining = RoomTestRun.Active.Warning.ReadyAt - NetworkManager.ServerTime.Time;
            GUILayout.Label(remaining > 0 ? "Team warning ready in " + Mathf.CeilToInt((float)remaining) + " s" : "Team warning ready | Shared 45 s cooldown");
            if (GUILayout.Button("Leave station (E / Esc)")) TryLeaveCctvStation();
        }
        public override void OnDestroy()
        {
            RestoreCctvView(); base.OnDestroy();
        }
    }
}
