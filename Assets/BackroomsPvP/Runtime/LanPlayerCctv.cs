using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private bool cctvActive;
        private int cctvCamera, savedCctvMask;
        private float savedCctvFov, savedCctvNear, savedCctvFar, savedCctvVolume;
        public bool CctvAllowed => CctvRules.Allowed(IsSpawned, IsOwner,
            RoomTestRun.Active != null && RoomTestRun.Active.PvpRunning,
            RoomTestRun.Active != null ? RoomTestRun.Active.AssignedRole(OwnerClientId) : VoiceRole.Unknown, Life.Condition);
        public int CctvCameraIndex => cctvCamera;
        public bool SelectCctvCamera(int index)
        {
            if (!CctvAllowed || RoomTestRun.Active == null || !RoomTestRun.Active.CctvReady || !CctvRules.TryPose(index, out _, out _)) return false;
            cctvCamera = index; return true;
        }
        private bool UpdateCctvView()
        {
            if (!CctvAllowed || LocalCamera == null) { RestoreCctvView(); return false; }
            if (!cctvActive)
            {
                cctvActive = true; cctvCamera = 0;
                savedCctvMask = LocalCamera.cullingMask; savedCctvFov = LocalCamera.fieldOfView;
                savedCctvNear = LocalCamera.nearClipPlane; savedCctvFar = LocalCamera.farClipPlane;
                savedCctvVolume = AudioListener.volume;
            }
            AudioListener.volume = 0;
            SetCursorLocked(false);
            if (!RoomTestRun.Active.CctvReady)
            { LocalCamera.cullingMask = 0; return true; } // Fail closed instead of exposing an unfiltered view.
            var keyboard = Keyboard.current;
            if (Application.isFocused && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectCctvCamera(0);
                if (keyboard.digit2Key.wasPressedThisFrame) SelectCctvCamera(1);
                if (keyboard.digit3Key.wasPressedThisFrame) SelectCctvCamera(2);
                if (keyboard.rKey.wasPressedThisFrame) TryTriggerCctvWarning();
            }
            CctvRules.TryPose(cctvCamera, out var position, out var rotation);
            LocalCamera.cullingMask = CctvRules.Mask(savedCctvMask);
            LocalCamera.fieldOfView = CctvRules.FieldOfView;
            LocalCamera.nearClipPlane = CctvRules.NearClip; LocalCamera.farClipPlane = CctvRules.FarClip;
            LocalCamera.transform.SetPositionAndRotation(position, rotation);
            return true;
        }
        private void RestoreCctvView()
        {
            if (!cctvActive) return;
            cctvActive = false; cctvCamera = 0;
            AudioListener.volume = savedCctvVolume;
            if (LocalCamera != null)
            {
                LocalCamera.cullingMask = savedCctvMask; LocalCamera.fieldOfView = savedCctvFov;
                LocalCamera.nearClipPlane = savedCctvNear; LocalCamera.farClipPlane = savedCctvFar;
            }
        }
        internal void DrawCctvControls()
        {
            GUILayout.Label(RoomTestRun.Active.CctvReady ? "CCTV | Doorway camera " + (cctvCamera + 1) : "CCTV unavailable: feed privacy not ready");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < CctvRules.CameraCount; i++) if (GUILayout.Button("Camera " + (i + 1))) SelectCctvCamera(i);
            GUILayout.EndHorizontal();
            GUILayout.Label("1–3: fixed views | Normal audio unavailable");
            bool previous = GUI.enabled;
            GUI.enabled = previous && RoomTestRun.Active.WarningReady;
            if (GUILayout.Button("R: Warn Room " + (cctvCamera + 1) + " (3 s)")) TryTriggerCctvWarning();
            GUI.enabled = previous;
            double remaining = RoomTestRun.Active.Warning.ReadyAt - NetworkManager.ServerTime.Time;
            GUILayout.Label(remaining > 0 ? "Team warning ready in " + Mathf.CeilToInt((float)remaining) + " s" : "Team warning ready | Shared 45 s cooldown");
        }
        public override void OnDestroy()
        {
            RestoreCctvView();
            base.OnDestroy();
        }
    }
}
