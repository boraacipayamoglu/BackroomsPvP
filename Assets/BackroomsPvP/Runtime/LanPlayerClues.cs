using System;
using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    // A survivor at the fire and with the glasses (Docs/NewFloorCluesBuildPlan.md): the hand that gets hot, the colours that only
    // some computers know, and whose eyes this computer shows.
    public sealed partial class LanPlayer
    {
        private HandHeat serverHeat;             // host

        // Until when this survivor's hand is hot, by the host's clock. Only the survivor's own computer knows.
        private readonly NetworkVariable<double> hotUntil = new NetworkVariable<double>(0,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);
        // The colours of the eight symbols, two bits each, or 0: this computer may not show them.
        private readonly NetworkVariable<ushort> stoneColours = new NetworkVariable<ushort>(0,
            NetworkVariableReadPermission.Owner, NetworkVariableWritePermission.Server);

        // Owner: the seconds the hand is still hot.
        internal double HotLeft => IsSpawned && IsOwner ? Math.Max(0, hotUntil.Value - NetworkManager.ServerTime.Time) : 0;

        internal bool HotOnServer(double now) => serverHeat.HotLeft(now) > 0;
        // Host: this survivor watches the others: eliminated, or back after leaving.
        internal bool WatchesOnServer => RejoinedSpectator || Life.Condition == SurvivorCondition.Eliminated;

        internal void HeatHandOnServer(double now)
        {
            serverHeat.Reach(now);
            double left = serverHeat.HotLeft(now);
            if (left > 0) hotUntil.Value = now + left;
        }

        internal void SetStoneColoursOnServer(ushort colours)
        {
            if (IsServer && IsSpawned && stoneColours.Value != colours) stoneColours.Value = colours;
        }

        private void ResetCluesOnServer()
        {
            serverHeat = default;
            if (hotUntil.Value != 0) hotUntil.Value = 0;
            SetStoneColoursOnServer(0);
        }

        // Owner: whose eyes this computer's picture shows. Nobody's on the Security screen and in the elevator.
        private LanPlayer EyesShown => !IsOwner || LocalCamera == null || !LocalCamera.enabled ? null :
            remoteViewMode == 0 ? this : remoteViewMode == 2 ? spectatedPlayer : null;

        internal StoneEyes StoneEyesShown()
        {
            var who = EyesShown;
            if (who == null) return new StoneEyes { Client = StoneBoard.Nobody };
            var eyes = new StoneEyes
            {
                Client = who.OwnerClientId, View = new Pose(LocalCamera.transform.position, LocalCamera.transform.rotation), Colours = stoneColours.Value,
                Busy = who.HandsAtFind,
            };
            if (who != this) return eyes;
            var hold = stoneHold.Value;
            if (hold.Act == StoneAct.PutPaper) eyes.Reach = Mathf.Clamp01((float)(NetworkManager.ServerTime.Time - hold.Began) / StoneRules.PaperSeconds);
            eyes.Hot = Mathf.Clamp01((float)(HotLeft / HandHeat.HotSeconds));
            eyes.Away = heldMap != null && heldMap.activeSelf;
            return eyes;
        }

        private void ShowStoneRooms()
        {
            var run = RoomTestRun.Active;
            if (LocalCamera != null && run != null && run.IsSpawned) run.ShowStoneRooms(this);
        }

        private bool ThroughGlasses
        {
            get
            {
                var run = RoomTestRun.Active; var who = EyesShown;
                return run != null && who != null && run.Carried(who.OwnerClientId) == StoneThing.Glasses;
            }
        }

        // The worn glasses tint the view a little.
        private void DrawGlassesTint()
        {
            if (Event.current.type != EventType.Repaint || !ThroughGlasses) return;
            var plain = GUI.color; GUI.color = new Color(0.7f, 0.4f, 0.85f, 0.09f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = plain;
        }

#if UNITY_EDITOR || DEBUG
        internal ushort TestStoneColours => stoneColours.Value;
        internal bool TestThroughGlasses => ThroughGlasses;
#endif
    }
}
