using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private GameObject holdingMarkers;
        public static Vector3 HoldingSpot(int slot) => new Vector3(-13 + slot * 3, 0.1f, 3.7f);
        public Vector3 HoldingPosition(ulong id)
        {
            int survivor = 0;
            for (int i = 0; i < 4; i++)
            {
                ulong member = Lobby.PlayerAt(i);
                if (member == Lobby.Monster) continue;
                if (member == id) return HoldingSpot(survivor);
                survivor++;
            }
            return HoldingSpot(0);
        }

        internal void CheckPvpOutcome()
        {
            if (!IsServer || !PvpRunning || NetworkManager.ShutdownInProgress ||
                NetworkManager.ConnectedClients.Count != LanSession.PlayerLimit) return;
            int survivors = 0, free = 0, arrived = 0;
            // Require the complete original roster. A disconnect is an interruption, not an escape shortcut.
            for (int i = 0; i < 4; i++)
            {
                ulong id = Lobby.PlayerAt(i);
                if (!Session.IsPlayerReady(id) || !NetworkManager.ConnectedClients.TryGetValue(id, out var client) ||
                    client.PlayerObject == null || !client.PlayerObject.IsSpawned) return;
                if (AssignedRole(id) != VoiceRole.Survivor) continue;
                survivors++;
                var player = client.PlayerObject.GetComponent<LanPlayer>();
                if (player == null) return;
                if (!player.Life.IsFree) continue;
                free++;
                if (Exit != null && Exit.ContainsLanding(player.transform.position)) arrived++;
            }
            bool open = Terminal != null && Terminal.IsSpawned && Terminal.IsSolved && Exit != null && Exit.IsOpen;
            var outcome = Finale.Outcome(NetworkManager.ServerTime.Time, open, survivors, free, arrived);
            if (outcome != PvpStopReason.None) EndPvpRound(outcome, ulong.MaxValue);
        }

        private void CreateHoldingMarkers()
        {
            if (holdingMarkers != null || Panel == null || Panel.Indicator == null || Panel.Label == null) return;
            holdingMarkers = new GameObject("Prototype holding spots");
            holdingMarkers.transform.SetParent(transform, false);
            for (int i = 0; i < 3; i++)
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "Holding spot " + (i + 1); marker.transform.SetParent(holdingMarkers.transform, false);
                marker.transform.position = HoldingSpot(i) + Vector3.down * 0.085f;
                marker.transform.localScale = new Vector3(1.2f, 0.02f, 1.2f);
                marker.GetComponent<Collider>().enabled = false;
                var renderer = marker.GetComponent<Renderer>(); renderer.sharedMaterial = Panel.Indicator.sharedMaterial;
                var colors = new MaterialPropertyBlock(); colors.SetColor("_BaseColor", new Color(1, 0.55f, 0.05f));
                renderer.SetPropertyBlock(colors);
                var label = Instantiate(Panel.Label, holdingMarkers.transform);
                label.name = "Holding label " + (i + 1); label.text = "HOLD " + (i + 1);
                label.transform.SetPositionAndRotation(new Vector3(HoldingSpot(i).x, 1, 4.8f), Quaternion.identity);
            }
            holdingMarkers.SetActive(PvpEnabled);
        }
    }
}
