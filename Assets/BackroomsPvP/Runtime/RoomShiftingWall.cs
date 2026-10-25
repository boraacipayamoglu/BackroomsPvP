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
        private GameObject wallRoot;
        private BoxCollider wallCollider;
        private readonly Dictionary<ulong, WallCrossingTracker> wallCrossings = new Dictionary<ulong, WallCrossingTracker>();
        private readonly List<ulong> staleWallCrossings = new List<ulong>(4);
        private void CreateShiftingWall()
        {
            shiftingWall.OnValueChanged += WallChanged;
            ResetWallCrossings();
            if (IsServer) shiftingWall.Value = Wall.Reset();
            wallRoot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wallRoot.name = "Shifting wall Room 1-2";
            wallRoot.transform.SetParent(transform, false);
            wallRoot.transform.localScale = ShiftingWallState.Size;
            wallCollider = wallRoot.GetComponent<BoxCollider>();
            if (Panel != null && Panel.Indicator != null)
                wallRoot.GetComponent<Renderer>().sharedMaterial = Panel.Indicator.sharedMaterial;
            var color = new MaterialPropertyBlock(); color.SetColor("_BaseColor", new Color(0.85f, 0.43f, 0.12f));
            wallRoot.GetComponent<Renderer>().SetPropertyBlock(color);
            ApplyWallPose();
        }
        private void WallChanged(ShiftingWallState before, ShiftingWallState after) => ApplyWallPose();
        private void ApplyWallPose()
        {
            if (wallRoot == null) return;
            wallRoot.transform.position = ShiftingWallState.Position(Wall.Layout);
            Physics.SyncTransforms();
        }
        public bool TryShiftWall()
        {
            if (!IsSpawned || !IsHost || !GameplayOpen || NetworkManager.ShutdownInProgress ||
                wallCollider == null || !Wall.TryQueue(out var queued)) return false;
            shiftingWall.Value = queued; return true;
        }
        private void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            if (!GameplayOpen || NetworkManager.ShutdownInProgress)
            {
                ResetWallCrossings();
                if (Wall.Pending) shiftingWall.Value = Wall.Cancel();
                return;
            }
            ObserveWallCrossings();
            if (!Wall.Pending) return;
            // Evaluate authoritative, enabled bodies immediately before changing solid geometry.
            Physics.SyncTransforms();
            bool occupied = false;
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                if (client.PlayerObject == null || !client.PlayerObject.IsSpawned ||
                    !client.PlayerObject.TryGetComponent<LanPlayer>(out var player) ||
                    player.Life.Condition == SurvivorCondition.Eliminated) continue;
                var body = player.GetComponent<CharacterController>();
                if (body == null || !body.enabled || ShiftingWallState.SweptBounds.Intersects(body.bounds))
                { occupied = true; break; }
            }
            if (Wall.TryApply(occupied, NetworkManager.ServerTime.Time, out var applied)) shiftingWall.Value = applied;
        }
        private void ResetWallCrossings() { wallCrossings.Clear(); staleWallCrossings.Clear(); }
        private void ObserveWallCrossings()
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
                bool crossed = tracker.Observe(player.transform.position, player.RepositionEpoch, player.Life.Epoch);
                wallCrossings[client.ClientId] = tracker; // Consume crossings even when waiting/cooling down.
                if (crossed && wallCollider != null && Wall.TryQueueAutomatic(NetworkManager.ServerTime.Time, out var queued))
                {
                    shiftingWall.Value = queued;
                    Debug.Log("[BPVP-AUTO-WALL] Queued crossing player=" + client.ClientId + " epoch=" + queued.Epoch);
                }
            }
        }
        internal void DrawShiftingWallControls()
        {
            if (!IsSpawned) return;
            GUILayout.BeginHorizontal();
            double remaining = Wall.AutoReadyAt - NetworkManager.ServerTime.Time;
            GUILayout.Label("Wall " + (Wall.Layout == 0 ? "A: north gap" : "B: south gap") +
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
            if (wallRoot != null) { wallRoot.SetActive(false); Destroy(wallRoot); }
            wallCollider = null;
        }
    }
}
