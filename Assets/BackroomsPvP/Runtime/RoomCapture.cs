using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private GameObject holdingMarkers;
        private Transform[] holdingTiles,holdingLabels;
        private Vector3[] holdingFeet;
        public bool HasCapturePositions=>Session!=null && Session.Rooms!=null && Session.Rooms.TryGetHoldingPosition(0,out _);
        public bool TryGetHoldingPosition(ulong id,out Vector3 position)
        {
            position=default;
            return PvpRunning && Session!=null && Session.Rooms!=null && CaptureAssignment.TryIndex(Lobby,id,out int index) &&
                Session.Rooms.TryGetHoldingPosition(index,out position);
        }
#if UNITY_EDITOR || DEBUG
        // Existing opt-in owner-input fixtures require an actual assigned survivor, never a fallback point.
        public Vector3 HoldingPosition(ulong id)
        {
            if(TryGetHoldingPosition(id,out var position))return position;
            throw new System.InvalidOperationException("No valid assigned capture position for player "+id);
        }
#endif

        internal void CheckPvpOutcome(bool continueJourney = false)
        {
            if (!IsServer || !JourneyInProgress || transitionInProgress || NetworkManager.ShutdownInProgress ||
                acceptedJourneyRoster == null || !acceptedJourneyRoster.IsOpen) return;
            int free = 0, arrived = 0;
            bool monsterPresent = false;
            for (int i = 0; i < JourneyRoster.Capacity; i++)
            {
                var member = acceptedJourneyRoster.MemberAt(i);
                if (member.Mode != JourneyConnectionMode.RoundPlayer) continue;
                ulong id = member.ConnectionId;
                // Let the disconnect callback remove an original player before evaluating the reduced roster.
                if (!Session.IsPlayerReady(id) || !NetworkManager.ConnectedClients.TryGetValue(id, out var client) ||
                    client.PlayerObject == null || !client.PlayerObject.IsSpawned ||
                    !client.PlayerObject.TryGetComponent<LanPlayer>(out var player)) return;
                if (member.OriginalRole == JourneyRosterRole.Monster) { monsterPresent = true; continue; }
                if (!player.Life.IsFree) continue;
                free++;
                if (PvpRunning && Exit != null && Exit.ContainsLanding(player.transform.position)) arrived++;
            }
            if (!monsterPresent) return;
            if (BetweenFloors)
            {
                if (free == 0) EndPvpRound(PvpStopReason.MonsterWon, ulong.MaxValue);
                else if (continueJourney) AdvanceJourney();
                return;
            }
            bool open = FloorExitReady && Exit != null && Exit.IsOpen;
            var outcome = Finale.Outcome(NetworkManager.ServerTime.Time, open, JourneyRoster.Capacity - 1, free, arrived);
            if (outcome == PvpStopReason.SurvivorsWon && Lobby.Floor == 1) BeginFloorIntermission();
            else if (outcome != PvpStopReason.None) EndPvpRound(outcome, ulong.MaxValue);
        }

        private void CreateHoldingMarkers()
        {
            if (!IsSpawned || holdingMarkers != null || !HasCapturePositions || Panel == null || Panel.Indicator == null || Panel.Label == null) return;
            holdingMarkers = new GameObject("Prototype holding spots");
            holdingMarkers.transform.SetParent(transform, false);
            holdingTiles=new Transform[3];holdingLabels=new Transform[3];holdingFeet=new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "Holding spot " + (i + 1); marker.transform.SetParent(holdingMarkers.transform, false);
                holdingTiles[i]=marker.transform;
                marker.transform.localScale = new Vector3(1.2f, 0.02f, 1.2f);
                marker.GetComponent<Collider>().enabled = false;
                var renderer = marker.GetComponent<Renderer>(); renderer.sharedMaterial = Panel.Indicator.sharedMaterial;
                var colors = new MaterialPropertyBlock(); colors.SetColor("_BaseColor", new Color(1, 0.55f, 0.05f));
                renderer.SetPropertyBlock(colors);
                var label = Instantiate(Panel.Label, holdingMarkers.transform);
                label.name = "Holding label " + (i + 1); label.text = "HOLD " + (i + 1);
                holdingLabels[i]=label.transform;
            }
        }

        private void UpdateHoldingMarkers()
        {
            if(!IsSpawned)return;
            if(holdingMarkers==null)CreateHoldingMarkers();
            if(holdingMarkers==null)return;
            bool visible=PvpEnabled && HasCapturePositions;
            holdingMarkers.SetActive(visible);
            if(!visible)return;
            for(int i=0;i<3;i++)
            {
                if(!Session.Rooms.TryGetHoldingPosition(i,out var feet))return;
                if(holdingFeet[i].Equals(feet) && holdingTiles[i].position.Equals(feet+RoomCaptureSet.MarkerOffset) &&
                    holdingLabels[i].position.Equals(feet+RoomCaptureSet.LabelOffset))continue;
                holdingFeet[i]=feet;
                holdingTiles[i].SetPositionAndRotation(feet+RoomCaptureSet.MarkerOffset,Quaternion.identity);
                holdingLabels[i].SetPositionAndRotation(feet+RoomCaptureSet.LabelOffset,Quaternion.identity);
            }
        }
        private void DestroyHoldingMarkers()
        {
            if(holdingMarkers!=null){holdingMarkers.SetActive(false);Destroy(holdingMarkers);}
            holdingMarkers=null;holdingTiles=null;holdingLabels=null;holdingFeet=null;
        }
    }
}
