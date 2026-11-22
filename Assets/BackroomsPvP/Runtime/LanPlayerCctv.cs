using UnityEngine;
using UnityEngine.InputSystem;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        private int remoteViewMode, cctvCamera, savedCctvMask;
        private Vector2 cctvAim;
        private float savedCctvFov, savedCctvNear, savedCctvFar, savedCctvVolume;
        private AudioListener stationListener;
        public bool CctvAllowed => IsOwner && UsingCctvStation;
        public bool SpectatingAllowed
        {
            get
            {
                var run = RoomTestRun.Active;
                return IsSpawned && IsOwner && run != null && run.PvpRunning &&
                    (RejoinedSpectator || CctvRules.SpectatorAllowed(true, true, true, run.AssignedRole(OwnerClientId), Life.Condition));
            }
        }
        public int CctvCameraIndex => cctvCamera;
        public bool SelectCctvCamera(int index)
        {
            if (!CctvAllowed || !RoomTestRun.Active.CctvReady || !RoomTestRun.Active.TryGetCctvPose(index, out _, out _)) return false;
            var run = RoomTestRun.Active;
            SelectCctvCameraRpc(index, run.Stamp, Life.Epoch, run.Station.Epoch); return true;
        }
        private bool UpdateCctvView()
        {
            var run = RoomTestRun.Active;
            bool waitingForRound = RejoinedSpectator && (run == null || !run.IsSpawned);
            int desired = run != null && run.BetweenFloors ? 3 : CctvAllowed ? 1 : SpectatingAllowed || waitingForRound ? 2 : 0;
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
            if (remoteViewMode == 3)
            {
                run.Elevator.SetRideView(LocalCamera);
                return true;
            }
            if (remoteViewMode == 2) AudioListener.volume = 0;
            else UpdateStationListener();
            if (run == null || !run.RemoteViewPrivacyReady || (remoteViewMode == 1 && !run.CctvReady))
            { LocalCamera.cullingMask = 0; return true; }
            LocalCamera.cullingMask = CctvRules.Mask(savedCctvMask);
            if (remoteViewMode == 2) { UpdateSpectatorView(); return true; }
            if (cctvCamera != run.Station.Camera) cctvAim = Vector2.zero;
            cctvCamera = run.Station.Camera;
            var keyboard = Keyboard.current;
            if (Application.isFocused && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectCctvCamera(0);
                if (keyboard.digit2Key.wasPressedThisFrame) SelectCctvCamera(1);
                if (keyboard.digit3Key.wasPressedThisFrame) SelectCctvCamera(2);
                if (keyboard.digit4Key.wasPressedThisFrame) SelectCctvCamera(3);
                if (keyboard.digit5Key.wasPressedThisFrame) SelectCctvCamera(4);
                if (keyboard.digit6Key.wasPressedThisFrame) SelectCctvCamera(5);
                if (keyboard.digit7Key.wasPressedThisFrame) SelectCctvCamera(6);
                if (keyboard.digit8Key.wasPressedThisFrame) SelectCctvCamera(7);
                if (keyboard.digit9Key.wasPressedThisFrame) SelectCctvCamera(8);
                if (keyboard.digit0Key.wasPressedThisFrame) SelectCctvCamera(9);
                if (keyboard.rKey.wasPressedThisFrame) TryTriggerCctvWarning();
            }
            var mouse = Mouse.current;
            if (Application.isFocused && mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                AdjustCctvAim(new Vector2(delta.x, -delta.y) * 0.07f);
            }
            if (!run.TryGetCctvPose(cctvCamera, out var position, out var rotation))
            { LocalCamera.cullingMask=0; return true; }
            LocalCamera.fieldOfView = CctvRules.FieldOfView;
            LocalCamera.nearClipPlane = CctvRules.NearClip; LocalCamera.farClipPlane = CctvRules.FarClip;
            LocalCamera.transform.SetPositionAndRotation(position, rotation * Quaternion.Euler(cctvAim.y, cctvAim.x, 0));
            return true;
        }
        private void AdjustCctvAim(Vector2 delta) => cctvAim = CctvRules.LimitAim(cctvAim + delta);
#if UNITY_EDITOR || DEBUG
        public void AdjustTestCctvAim(Vector2 delta)
        {
            if (Debug.isDebugBuild && CctvAllowed) AdjustCctvAim(delta);
        }
#endif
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
            remoteViewMode = 0; cctvCamera = 0; cctvAim = Vector2.zero;
            if (LocalCamera != null)
            {
                LocalCamera.cullingMask = savedCctvMask; LocalCamera.fieldOfView = savedCctvFov;
                LocalCamera.nearClipPlane = savedCctvNear; LocalCamera.farClipPlane = savedCctvFar;
            }
        }
        internal void DrawCctvControls()
        {
            var run=RoomTestRun.Active;
            GUILayout.Label("CCTV " + (cctvCamera+1) + " | " + run.CctvFeedName(cctvCamera));
            for(int row=0;row<CctvRules.CameraCount/2;row++)
            {
                GUILayout.BeginHorizontal();
                for(int column=0;column<2;column++)
                {
                    int i=row*2+column;
                    bool enabled=GUI.enabled;GUI.enabled=enabled && i!=cctvCamera;
                    if(GUILayout.Button((i+1)+" "+run.CctvFeedName(i),GUILayout.Width(158)))SelectCctvCamera(i);
                    GUI.enabled=enabled;
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("1-9 / 0: feeds | Right-drag: aim a little");
            if (run.HasSecurityCard(OwnerClientId)) GUILayout.Label("T: speak through this camera");
            bool previous = GUI.enabled;
            GUI.enabled = previous && RoomTestRun.Active.WarningReady;
            if (GUILayout.Button("R: Flash this feed's warning (3 s)")) TryTriggerCctvWarning();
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
