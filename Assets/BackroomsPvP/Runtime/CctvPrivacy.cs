using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    public sealed class CctvPrivacy
    {
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<int> layers = new List<int>();
        private readonly List<ShadowCastingMode> shadows = new List<ShadowCastingMode>();
        public IReadOnlyList<Renderer> Renderers => renderers;
        public static bool Gather(RoomTestRun run, out List<Renderer> result)
        {
            result = new List<Renderer>();
            var clues = run!=null?run.PrivateClues:null;
            if (run == null || run.Terminal == null || run.Terminal.Label == null || run.Terminal.TranslationLabel == null ||
                clues == null || !clues.gameObject.activeInHierarchy || clues.gameObject.scene!=run.gameObject.scene ||
                run.Terminal.gameObject.scene!=run.gameObject.scene || !run.Terminal.TranslationLabel.transform.IsChildOf(clues) ||
                clues.GetComponentsInChildren<TextMesh>(true).Length != 2) return false;
            result.AddRange(clues.GetComponentsInChildren<Renderer>(true));
            foreach (var renderer in run.Terminal.GetComponentsInChildren<Renderer>(true))
                if (!result.Contains(renderer)) result.Add(renderer);
            return result.Count >= 7;
        }
        public bool Prepare(RoomTestRun run)
        {
            Release();
            if (LayerMask.LayerToName(CctvRules.HiddenLayer) != CctvRules.LayerName || !Gather(run, out var found)) return false;
            foreach (var renderer in found)
            {
                renderers.Add(renderer); layers.Add(renderer.gameObject.layer); shadows.Add(renderer.shadowCastingMode);
                renderer.gameObject.layer = CctvRules.HiddenLayer;
                // Hidden text must not disclose its characters through shadows in a feed.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return true;
        }
        public void Release()
        {
            for (int i = 0; i < renderers.Count; i++) if (renderers[i] != null)
            { renderers[i].gameObject.layer = layers[i]; renderers[i].shadowCastingMode = shadows[i]; }
            renderers.Clear(); layers.Clear(); shadows.Clear();
        }
    }
}
