using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<ShiftingWallState> shiftingWall = new NetworkVariable<ShiftingWallState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public ShiftingWallState Wall => shiftingWall.Value;
        public ShiftingWallPresentation WallPrefab;
        public Transform WallFrame;
        public bool HasWallFrame => WallFrame != null && WallFrame.parent == transform && WallFrame.gameObject.activeInHierarchy &&
            Vector3.Distance(WallFrame.lossyScale, Vector3.one) < 0.0001f && Vector3.Dot(WallFrame.up, Vector3.up) > 0.999999f &&
            FiniteWallPoint(WallFrame.position);

        private static bool FiniteWallPoint(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
        private ShiftingWallPresentation wallView;
        public bool HasWallPresentation => WallPrefab!=null && WallPrefab.HasBindings && wallView!=null && wallView.IsBoundTo(this);
        private BoxCollider wallCollider;
        // A layout without a shifting wall (decision 129) hides it and switches it off while it shows.
        private bool WallHidden
        {
            get
            {
                var shown = Session != null && Session.Rooms != null ? Session.Rooms.ShownLayout : null;
                return shown != null && shown.HidesShiftingWall;
            }
        }
        private void ShowWall() { if (wallView != null) wallView.gameObject.SetActive(!WallHidden); }
#if UNITY_EDITOR || DEBUG
        public bool TestWallShown => wallView != null && wallView.gameObject.activeInHierarchy;
#endif
        private readonly Dictionary<ulong, WallCrossingTracker> wallCrossings = new Dictionary<ulong, WallCrossingTracker>();
        private readonly List<ulong> staleWallCrossings = new List<ulong>(4);
        private void CreateShiftingWall()
        {
            shiftingWall.OnValueChanged += WallChanged;
            ResetWallCrossings();
            if (IsServer) shiftingWall.Value = Wall.Reset();
            if(WallPrefab==null || !WallPrefab.HasBindings || !HasWallFrame)
            { Debug.LogError("[BPVP-WALL-VIEW] Missing/invalid wall prefab or doorway anchor; round start is blocked.");return; }
            wallView=Instantiate(WallPrefab,transform,false);
            if(!wallView.Bind(this,Panel!=null && Panel.Indicator!=null?Panel.Indicator.sharedMaterial:null))
            {
                wallView.Release();Destroy(wallView.gameObject);wallView=null;
                Debug.LogError("[BPVP-WALL-VIEW] Wall prefab could not bind to this run; round start is blocked.");return;
            }
            wallView.name = "Shifting wall Room 1-2";
            wallCollider = wallView.Solid;
            ShowWall(); // A late join can find a layout without the wall already showing.
            ApplyWallPose();
        }
        private void WallChanged(ShiftingWallState before, ShiftingWallState after) => ApplyWallPose();
        private void ApplyWallPose()
        {
            if (wallView == null || !wallView.Apply(Wall.Layout)) return;
            Physics.SyncTransforms();
        }
        public bool TryShiftWall()
        {
            if (!IsSpawned || !IsHost || !GameplayOpen || NetworkManager.ShutdownInProgress || WallHidden ||
                !HasWallPresentation || wallCollider == null || !Wall.TryQueue(out var queued)) return false;
            shiftingWall.Value = queued; return true;
        }
        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            StepHandsOnServer(Time.fixedDeltaTime);
            StepGatesOnServer(Time.fixedDeltaTime);
            StepStonesOnServer(Time.fixedDeltaTime);
            StepFindsOnServer(Time.fixedDeltaTime);
            if (!GameplayOpen || NetworkManager.ShutdownInProgress)
            {
                ResetWallCrossings();
                if (Wall.Pending) shiftingWall.Value = Wall.Cancel();
                return;
            }
            if(!HasWallPresentation || WallHidden){ResetWallCrossings();return;}
            Vector3 origin = WallFrame.position;
            Quaternion worldToWall = Quaternion.Inverse(WallFrame.rotation);
            ObserveWallCrossings(origin, worldToWall);
            if (!Wall.Pending) return;
            // Evaluate authoritative, enabled bodies immediately before changing solid geometry.
            Physics.SyncTransforms();
            bool occupied = false;
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                if (client.PlayerObject == null || !client.PlayerObject.IsSpawned ||
                    !client.PlayerObject.TryGetComponent<LanPlayer>(out var player) ||
                    player.RejoinedSpectator || player.Life.Condition == SurvivorCondition.Eliminated) continue;
                var body = player.GetComponent<CharacterController>();
                if (body == null || !body.enabled || ShiftingWallState.OccupiesSweep(body.bounds, origin, worldToWall))
                { occupied = true; break; }
            }
            if (Wall.TryApply(occupied, NetworkManager.ServerTime.Time, out var applied)) shiftingWall.Value = applied;
        }
        private void ResetWallCrossings() { wallCrossings.Clear(); staleWallCrossings.Clear(); }
        private void ObserveWallCrossings(Vector3 origin, Quaternion worldToWall)
        {
            staleWallCrossings.Clear();
            foreach (var entry in wallCrossings)
                if (!NetworkManager.ConnectedClients.ContainsKey(entry.Key)) staleWallCrossings.Add(entry.Key);
            foreach (ulong id in staleWallCrossings) wallCrossings.Remove(id);
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                var player = client.PlayerObject != null ? client.PlayerObject.GetComponent<LanPlayer>() : null;
                if (player == null || !player.IsSpawned || !player.Life.IsFree || player.UsingCctvStation ||
                    (PvpEnabled && AssignedRole(client.ClientId) != VoiceRole.Survivor))
                { wallCrossings.Remove(client.ClientId); continue; }
                wallCrossings.TryGetValue(client.ClientId, out var tracker);
                bool crossed = tracker.Observe(worldToWall * (player.transform.position - origin), player.RepositionEpoch, player.Life.Epoch);
                wallCrossings[client.ClientId] = tracker; // Consume crossings even when waiting/cooling down.
                if (crossed && HasWallPresentation && wallCollider != null && Wall.TryQueueAutomatic(NetworkManager.ServerTime.Time, out var queued))
                {
                    shiftingWall.Value = queued;
                    Debug.Log("[BPVP-AUTO-WALL] Queued crossing player=" + client.ClientId + " epoch=" + queued.Epoch);
                }
            }
        }
        internal void DrawShiftingWallControls()
        {
            if (!IsSpawned || WallHidden) return;
            GUILayout.BeginHorizontal();
            double remaining = Wall.AutoReadyAt - NetworkManager.ServerTime.Time;
            GUILayout.Label("Wall " + (Wall.Layout == 0 ? "A" : "B") +
                (Wall.Pending ? " | WAIT" : GameplayOpen && remaining > 0 ? " | " +
                    Mathf.CeilToInt(Mathf.Min((float)ShiftingWallState.AutoCooldownSeconds, (float)remaining)) + "s" : ""));
            bool previous = GUI.enabled;
            GUI.enabled = previous && IsHost && GameplayOpen && !Wall.Pending;
            if (GUILayout.Button(new GUIContent("Shift wall", "Host diagnostic override; bypasses the automatic cooldown."))) TryShiftWall();
            GUI.enabled = previous; GUILayout.EndHorizontal();
        }
        private void DestroyShiftingWall()
        {
            shiftingWall.OnValueChanged -= WallChanged;
            ResetWallCrossings();
            if (wallView != null) { wallView.Release(); Destroy(wallView.gameObject); }
            wallView=null;wallCollider = null;
        }
    }
}
