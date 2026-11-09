using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    // Periodic noise keeps the material tiles seamless at every wall length.
    internal static class IndustrialSurfaceTextures
    {
        private const int Size = 512;

        internal static void Author(string folder)
        {
            AuthorPair(folder, "Concrete", Concrete, 2.6f);
            AuthorPair(folder, "BrushedSteel", Steel, 1.4f);
            AuthorPair(folder, "CeilingPanel", CeilingPanel, 0.95f);
        }

        private static (Color color, float height) Concrete(float u, float v)
        {
            float cloud = Noise(u, v, 5, 5, 31);
            float patch = Noise(u, v, 12, 15, 37);
            float aggregate = Noise(u, v, 53, 51, 47);
            float grain = Noise(u, v, 176, 176, 59);
            float pores = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.71f, 0.95f, grain));
            float stain = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.52f, 0.83f, cloud * 0.75f + patch * 0.25f));
            float cast = 0.64f + cloud * 0.09f + aggregate * 0.065f + grain * 0.045f - stain * 0.15f - pores * 0.13f;
            return (new Color(cast, cast * 0.986f, cast * 0.953f), aggregate * 0.26f + grain * 0.09f - pores * 0.12f);
        }

        internal static (Color color, float height) Steel(float u, float v)
        {
            float finish = Noise(u, v, 10, 7, 73);
            float brushed = Noise(u, v, 128, 4, 79);
            float flecks = Noise(u, v, 132, 120, 89);
            float wear = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.65f, 0.88f, finish * 0.48f + flecks * 0.52f));
            float value = 0.72f + finish * 0.11f + brushed * 0.065f + flecks * 0.038f - wear * 0.16f;
            return (new Color(value, value, value), brushed * 0.07f + flecks * 0.05f - wear * 0.07f);
        }

        private static (Color color, float height) CeilingPanel(float u, float v)
        {
            var panel = Steel(u, v);
            float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
            float joint = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.002f, 0.009f, edge));
            return (panel.color * (1 - joint * 0.29f), panel.height - joint * 0.07f);
        }

        internal static void AuthorPair(string folder, string name, Func<float, float, (Color color, float height)> sample,
            float relief, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var colors = new Color32[Size * Size];
            var normals = new Color32[colors.Length];
            var heights = new float[colors.Length];
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
            {
                var value = sample((float)x / Size, (float)y / Size);
                colors[y * Size + x] = value.color;
                heights[y * Size + x] = value.height;
            }
            float At(int x, int y) => heights[((y + Size) % Size) * Size + (x + Size) % Size];
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
            {
                var normal = new Vector3((At(x - 1, y) - At(x + 1, y)) * relief,
                    (At(x, y - 1) - At(x, y + 1)) * relief, 1).normalized;
                normals[y * Size + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f);
            }
            Write(folder + "/" + name + "Color.png", colors, false, wrap);
            Write(folder + "/" + name + "Normal.png", normals, true, wrap);
        }

        private static void Write(string path, Color32[] pixels, bool normal, TextureWrapMode wrap)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false, normal);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.wrapMode = wrap;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = Size;
            importer.SaveAndReimport();
        }

        private static float Noise(float u, float v, int width, int height, int salt)
        {
            float x = u * width, y = v * height;
            int left = Mathf.FloorToInt(x), bottom = Mathf.FloorToInt(y);
            float sx = x - left, sy = y - bottom;
            sx = sx * sx * (3 - 2 * sx);
            sy = sy * sy * (3 - 2 * sy);
            float a = Mathf.Lerp(Hash(left, bottom), Hash(left + 1, bottom), sx);
            float b = Mathf.Lerp(Hash(left, bottom + 1), Hash(left + 1, bottom + 1), sx);
            return Mathf.Lerp(a, b, sy);

            float Hash(int column, int row)
            {
                uint value = unchecked((uint)((column % width) * 73856093 ^ (row % height) * 19349663 ^ salt * 83492791));
                value ^= value >> 16;
                value = unchecked(value * 0x7feb352d);
                value ^= value >> 15;
                return (value & 0x00ffffff) / 16777215f;
            }
        }
    }
}
