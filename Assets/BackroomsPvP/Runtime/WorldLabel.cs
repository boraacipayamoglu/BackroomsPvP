using UnityEngine;

namespace BackroomsPvP
{
    // TextMesh's default font material draws through geometry. Keep world labels depth-tested.
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public sealed class WorldLabel : MonoBehaviour
    {
        public Shader DepthShader;
        private TextMesh text;
        private Material material;

        private void Awake()
        {
            text = GetComponent<TextMesh>();
            var renderer = GetComponent<MeshRenderer>();
            if (DepthShader == null) return;
            material = new Material(renderer.sharedMaterial) { shader = DepthShader };
            renderer.sharedMaterial = material;
            Font.textureRebuilt += FontRebuilt;
            FontRebuilt(text.font);
        }

        private void FontRebuilt(Font font)
        {
            if (material != null && font != null && font == text.font)
                material.mainTexture = font.material.mainTexture;
        }

        private void OnDestroy()
        {
            Font.textureRebuilt -= FontRebuilt;
            if (material != null) Destroy(material);
        }
    }
}
