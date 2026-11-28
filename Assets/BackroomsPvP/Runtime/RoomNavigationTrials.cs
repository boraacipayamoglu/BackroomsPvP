#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private bool showTrialOptions, trialFans, holdingSharedTurn, fanStartNorth;
        private int trialMonsterIndex;
        private string trialMessage;

        private void DrawNavigationTrialOptions()
        {
            trialFans = GUILayout.Toolbar(trialFans ? 1 : 0, new[] { "Holding rescue", "Fan junction chase" }) == 1;
            if (trialFans)
                fanStartNorth = GUILayout.Toolbar(fanStartNorth ? 1 : 0, new[] { "Start south", "Start north" }) == 1;
            else
                holdingSharedTurn = GUILayout.Toolbar(holdingSharedTurn ? 1 : 0, new[] { "West guard", "Shared turn guard" }) == 1;

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && Lobby.Count == 4;
            if (GUILayout.Button(Lobby.Count == 4 ? $"Monster: Player {Lobby.PlayerAt(trialMonsterIndex)} (change)" : "Waiting for four players"))
                trialMonsterIndex = (trialMonsterIndex + 1) % 4;
            if (GUILayout.Button("Start trial"))
                trialMessage = StartNavigationTrial(trialFans, trialFans ? fanStartNorth : holdingSharedTurn, trialMonsterIndex)
                    ? "" : "Could not prepare the trial. Check that the shared layout is loaded.";
            GUI.enabled = enabled;
            if (!string.IsNullOrEmpty(trialMessage)) GUILayout.Label(trialMessage);
            if (GUILayout.Button("Back to lobby options")) showTrialOptions = false;
        }

        internal bool StartNavigationTrial(bool fans, bool alternate, int monsterIndex)
        {
            if (!IsHost || !Debug.isDebugBuild || monsterIndex < 0 || monsterIndex >= 4 ||
                !StartPvpRound(monsterIndex, twoFloors: true)) return false;
            if (fans)
            {
                AdvanceJourney();
                if (!PvpRunning || Lobby.Floor != 2) return false;
            }

            for (int i = 0; i < 4; i++)
            {
                ulong id = Lobby.PlayerAt(i);
                var player = NetworkManager.ConnectedClients[id].PlayerObject.GetComponent<LanPlayer>();
                if (id == Lobby.Monster)
                {
                    player.ResetForRunOnServer(fans ? Feet(0, 44) : alternate ? Feet(-28, 50) : Feet(-35, 50));
                    continue;
                }
                CaptureAssignment.TryIndex(Lobby, id, out int survivor);
                if (!fans && survivor == 1)
                {
                    if (player.ReceiveHitOnServer(seen: false)) continue;
                    TryEndPvpRound();
                    return false;
                }
                // The two extra fan participants wait at the far end, clear of the runner's finish.
                Vector3 position;
                if (fans && survivor == 0) position = alternate ? Feet(-1.5f, 60) : Feet(-12, 18);
                else if (fans) position = alternate ? Feet(-12 - survivor * 2, 18) : Feet(-1.5f - survivor * 2, 60);
                else position = Feet(-30 + survivor, 40);
                player.ResetForRunOnServer(position);
            }
            return true;
        }

        private static Vector3 Feet(float x, float z) => new Vector3(x, 0.1f, z);
    }
}
#endif
