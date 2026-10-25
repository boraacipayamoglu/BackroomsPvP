using UnityEngine;

namespace BackroomsPvP
{
    // Local preferences only. The prefab sensitivity remains the baseline for a 1x multiplier.
    public static class LocalLookSettings
    {
        public const float MinMultiplier = 0.25f, MaxMultiplier = 3f;
        private const string SensitivityKey = "BackroomsPvP.Controls.Sensitivity";
        private const string InvertKey = "BackroomsPvP.Controls.InvertY";
        private static bool loaded, invertY;
        private static float multiplier = 1;
        public static float Multiplier { get { Load(); return multiplier; } }
        public static bool InvertY { get { Load(); return invertY; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BeginPlay() { loaded = false; }

        private static float Bounded(float value) => float.IsNaN(value) || float.IsInfinity(value)
            ? 1 : Mathf.Clamp(value, MinMultiplier, MaxMultiplier);

        private static void Load()
        {
            if (loaded) return;
            multiplier = Bounded(PlayerPrefs.GetFloat(SensitivityKey, 1));
            invertY = PlayerPrefs.GetInt(InvertKey, 0) == 1;
            loaded = true;
        }

        public static void Apply(float sensitivityMultiplier, bool invertVertical)
        {
            multiplier = Bounded(sensitivityMultiplier); invertY = invertVertical; loaded = true;
            PlayerPrefs.SetFloat(SensitivityKey, multiplier);
            PlayerPrefs.SetInt(InvertKey, invertY ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static Vector2 ScaleDelta(Vector2 raw, float baseline)
        {
            Vector2 scaled = raw * (baseline * Multiplier);
            if (InvertY) scaled.y = -scaled.y;
            return scaled;
        }
    }

    internal sealed class LocalLookSettingsPanel
    {
        private bool expanded, draftInvert;
        private float draftMultiplier;

        public void Draw()
        {
            if (GUILayout.Button(expanded ? "Mouse controls (click to close)" : "Mouse controls"))
            {
                expanded = !expanded;
                draftMultiplier = LocalLookSettings.Multiplier; draftInvert = LocalLookSettings.InvertY;
            }
            if (!expanded) return;
            GUILayout.Label("Sensitivity: " + draftMultiplier.ToString("0.00") + "x");
            draftMultiplier = Mathf.Round(GUILayout.HorizontalSlider(draftMultiplier,
                LocalLookSettings.MinMultiplier, LocalLookSettings.MaxMultiplier) * 100) / 100;
            draftInvert = GUILayout.Toggle(draftInvert, "Invert vertical mouse look");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply mouse settings")) LocalLookSettings.Apply(draftMultiplier, draftInvert);
            if (GUILayout.Button("Reset mouse defaults"))
            {
                draftMultiplier = 1; draftInvert = false;
                LocalLookSettings.Apply(draftMultiplier, draftInvert);
            }
            GUILayout.EndHorizontal();
            bool saved = Mathf.Approximately(draftMultiplier, LocalLookSettings.Multiplier) && draftInvert == LocalLookSettings.InvertY;
            GUILayout.Label(saved ? "Saved on this PC. Applies to your own look only." : "Unsaved changes. Apply to use and save them.");
            GUILayout.Label("Esc releases the mouse. The multiplayer round keeps running.");
            GUILayout.Space(6);
        }
    }
}
