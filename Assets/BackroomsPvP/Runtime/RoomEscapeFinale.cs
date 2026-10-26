using Unity.Netcode;
using UnityEngine;

namespace BackroomsPvP
{
    public sealed partial class RoomTestRun
    {
        private readonly NetworkVariable<EscapeFinaleState> escapeFinale = new NetworkVariable<EscapeFinaleState>(default,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public EscapeFinaleState Finale => escapeFinale.Value;
        private GameObject escapeLightsRoot;
        private Material escapeMaterial;
        private MaterialPropertyBlock escapeColors;
        private readonly Renderer[] escapeBulbs = new Renderer[2];
        private readonly Light[] escapeLights = new Light[2];
        private void CreateEscapeFinale()
        {
            if (IsServer) escapeFinale.Value = Finale.Reset();
            if (Terminal != null) Terminal.SolvedStateChanged += EscapeSolved;
            if (Panel == null || Panel.Indicator == null || Exit == null) return;
            escapeLightsRoot = new GameObject("Escape warning lamps"); escapeLightsRoot.transform.SetParent(Exit.transform, false);
            escapeMaterial = new Material(Panel.Indicator.sharedMaterial); escapeMaterial.EnableKeyword("_EMISSION");
            escapeColors = new MaterialPropertyBlock();
            for (int i = 0; i < 2; i++)
            {
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bulb.name = "Exit escape beacon " + i; bulb.transform.SetParent(escapeLightsRoot.transform, false);
                bulb.transform.localPosition = new Vector3(14.6f, 2.15f, i == 0 ? -1.8f : 1.8f);
                bulb.transform.localScale = Vector3.one * 0.25f; bulb.GetComponent<Collider>().enabled = false;
                escapeBulbs[i] = bulb.GetComponent<Renderer>(); escapeBulbs[i].sharedMaterial = escapeMaterial;
                var lightObject = new GameObject("Escape red glow"); lightObject.transform.SetParent(bulb.transform, false);
                var light = lightObject.AddComponent<Light>(); escapeLights[i] = light;
                light.type = LightType.Point; light.color = new Color(1, 0.08f, 0.03f); light.intensity = 2;
                light.range = 3; light.shadows = LightShadows.None; light.enabled = false;
            }
            UpdateEscapeFinale();
        }
        private void EscapeSolved(bool solved) { if (solved) EnsureEscapeStarted(); }
        private void EnsureEscapeStarted()
        {
            if (IsServer && PvpRunning && Terminal != null && Terminal.IsSpawned && Terminal.IsSolved &&
                Finale.TryStart(NetworkManager.ServerTime.Time, out var started)) escapeFinale.Value = started;
        }
        private void UpdateEscapeFinale()
        {
            EnsureEscapeStarted();
            if (escapeLightsRoot == null) return;
            bool lit = PvpRunning && Finale.Lit(NetworkManager.ServerTime.Time);
            for (int i = 0; i < 2; i++)
            {
                escapeLights[i].enabled = lit;
                escapeColors.SetColor("_BaseColor", lit ? new Color(1, 0.1f, 0.03f) : new Color(0.15f, 0.03f, 0.02f));
                escapeColors.SetColor("_EmissionColor", lit ? new Color(2, 0.1f, 0.02f) : Color.black);
                escapeBulbs[i].SetPropertyBlock(escapeColors);
            }
        }
        internal void DrawEscapeCountdown()
        {
            if (IsSpawned && PvpRunning && Finale.Started)
                GUILayout.Label("ESCAPE: " + Mathf.CeilToInt((float)Finale.Remaining(NetworkManager.ServerTime.Time)) + " s | Reach the landing!");
        }
        private void DestroyEscapeFinale()
        {
            if (Terminal != null) Terminal.SolvedStateChanged -= EscapeSolved;
            if (escapeLightsRoot != null) { escapeLightsRoot.SetActive(false); Destroy(escapeLightsRoot); }
            if (escapeMaterial != null) Destroy(escapeMaterial);
        }
    }
}
