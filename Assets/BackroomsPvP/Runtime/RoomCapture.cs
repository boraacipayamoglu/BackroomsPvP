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

        internal void CheckSurvivorDefeat()
        {
            if (!IsServer || !PvpRunning) return;
            int survivors = 0;
            foreach (var client in NetworkManager.ConnectedClients.Values)
            {
                if (AssignedRole(client.ClientId) != VoiceRole.Survivor) continue;
                survivors++;
                if (client.PlayerObject == null || client.PlayerObject.GetComponent<LanPlayer>().Life.IsFree) return;
            }
            if (survivors == 3) EndPvpRound(PvpStopReason.MonsterWon, ulong.MaxValue);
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
