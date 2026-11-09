using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BackroomsPvP.Editor
{
    public static class CctvFinishAssets
    {
        private const string Folder = "Assets/BackroomsPvP/Materials/IndustrialLabyrinth";
        private const string FinishName = "CctvHousing";
        private const string PrefabPath = "Assets/BackroomsPvP/Prefabs/CctvHousing.prefab";
        private const float Padding = 1f / 32f;
        private const int Lens = 0, Sides = 1, TopAndBottom = 2, Rear = 3;

        [MenuItem("BackroomsPvP/Layout Trial/Apply CCTV Finish")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before editing CCTV materials.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(RoomPrototypeBuilder.ScenePath);
            var run = UnityEngine.Object.FindAnyObjectByType<RoomTestRun>();
            var mounts = run.Session.Rooms.Level.Facility.transform.Find(LevelPresentationAssets.RootName);
            var bracketMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Slate Steel.mat");
            if (mounts == null || bracketMaterial == null)
                throw new InvalidOperationException("Apply the industrial labyrinth finish before texturing its cameras.");

            IndustrialSurfaceTextures.AuthorPair(Folder, FinishName, Sample, 2.5f, TextureWrapMode.Clamp);
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/CCTV Housing.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, Folder + "/CCTV Housing.mat");
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + FinishName + "Color.png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + FinishName + "Normal.png"));
            material.SetFloat("_BumpScale", 0.65f);
            material.SetFloat("_Metallic", 0.24f);
            material.SetFloat("_Smoothness", 0.39f);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);

            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject prefab;
            try
            {
                housing.name = "CCTV housing";
                UnityEngine.Object.DestroyImmediate(housing.GetComponent<Collider>());
                var filter = housing.GetComponent<MeshFilter>();
                var source = filter.sharedMesh;
                string meshPath = Folder + "/CCTV Housing Mesh.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null)
                {
                    mesh = UnityEngine.Object.Instantiate(source);
                    mesh.name = "CCTV housing atlas cube";
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }
                var vertices = source.vertices;
                var normals = source.normals;
                var uv = new Vector2[vertices.Length];
                for (int i = 0; i < uv.Length; i++)
                {
                    var p = vertices[i] + Vector3.one * 0.5f;
                    var n = normals[i];
                    if (n.z > 0.5f) uv[i] = AtlasUv(Lens, p.x, p.y);
                    else if (n.z < -0.5f) uv[i] = AtlasUv(Rear, 1 - p.x, p.y);
                    else if (Mathf.Abs(n.x) > 0.5f) uv[i] = AtlasUv(Sides, p.z, p.y);
                    else uv[i] = AtlasUv(TopAndBottom, p.x, p.z);
                }
                mesh.uv = uv;
                mesh.RecalculateTangents();
                EditorUtility.SetDirty(mesh);
                filter.sharedMesh = mesh;
                housing.GetComponent<MeshRenderer>().sharedMaterial = material;
                prefab = PrefabUtility.SaveAsPrefabAsset(housing, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(housing); }

            var serialized = new SerializedObject(run);
            serialized.FindProperty("cctvHousingPrefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                if (!run.TryGetCctvPose(i, out var eye, out var rotation))
                    throw new InvalidOperationException($"Camera {i + 1:00} needs an authored lens pose.");
                var bracket = Bracket(mounts, i);
                var mount = bracket.transform.parent;
                Vector3 wall = mount.position - Vector3.up * 0.08f - mount.forward * 0.015f;
                Vector3 rear = eye + rotation * new Vector3(0, 0.025f, -0.19f);
                Vector3 arm = rear - wall;
                bracket.transform.SetPositionAndRotation((wall + rear) / 2, Quaternion.LookRotation(arm));
                bracket.transform.localScale = new Vector3(0.095f, 0.11f, arm.magnitude);
                bracket.sharedMaterial = bracketMaterial;
            }

            CheckWiring(run);
            LevelPresentationChecks.Run();
            CctvCameraAssets.CheckWiring();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
        }

        private static MeshRenderer Bracket(Transform mounts, int index) =>
            mounts.Find($"Camera {index + 1:00} mount/Compact ceiling bracket").GetComponent<MeshRenderer>();

        internal static void CheckWiring(RoomTestRun run)
        {
            var prefab = run.CctvHousingPrefab;
            if (prefab == null) return; // Earlier layouts retain their original primitive housing.
            var material = prefab.GetComponent<MeshRenderer>().sharedMaterial;
            if (prefab.GetComponentsInChildren<Collider>(true).Length != 0 ||
                prefab.GetComponent<MeshFilter>().sharedMesh.bounds != new Bounds(Vector3.zero, Vector3.one) ||
                material.GetTexture("_BaseMap") == null || material.GetTexture("_BumpMap") == null || !material.IsKeywordEnabled("_NORMALMAP"))
                throw new InvalidOperationException("CCTV housing must fit its existing pose and use both texture maps without adding collision.");
            var mounts = run.Session.Rooms.Level.Facility.transform.Find(LevelPresentationAssets.RootName);
            for (int i = 0; i < CctvRules.CameraCount; i++)
            {
                var bracket = Bracket(mounts, i);
                if (bracket.sharedMaterial.GetTexture("_BaseMap") == null || bracket.sharedMaterial.GetTexture("_BumpMap") == null)
                    throw new InvalidOperationException($"Camera {i + 1:00} bracket is missing its steel finish.");
                if (!run.TryGetCctvPose(i, out var eye, out var rotation))
                    throw new InvalidOperationException($"Camera {i + 1:00} needs an authored lens pose.");
                Vector3 forward = rotation * Vector3.forward;
                var arm = bracket.transform;
                Vector3 size = arm.localScale;
                float depth = Vector3.Dot(arm.position - eye, forward) + 0.5f *
                    (Mathf.Abs(Vector3.Dot(arm.right, forward)) * size.x +
                     Mathf.Abs(Vector3.Dot(arm.up, forward)) * size.y +
                     Mathf.Abs(Vector3.Dot(arm.forward, forward)) * size.z);
                if (depth >= CctvRules.HousingSize.z / 2 - CctvRules.HousingBackOffset)
                    throw new InvalidOperationException($"Camera {i + 1:00} bracket crosses the front of the housing.");
            }
            Debug.Log("[BPVP-CCTV-FINISH] PASS shared color/normal atlas, original housing bounds, ten textured brackets clear of the camera faces, and no housing collision.");
        }

        private static Vector2 AtlasUv(int face, float u, float v) => new Vector2(
            ((face % 2) + Mathf.Lerp(Padding, 1 - Padding, u)) * 0.5f,
            ((face / 2) + Mathf.Lerp(Padding, 1 - Padding, v)) * 0.5f);

        private static (Color color, float height) Sample(float atlasU, float atlasV)
        {
            int column = (int)(atlasU * 2), row = (int)(atlasV * 2);
            int face = row * 2 + column;
            float u = Mathf.InverseLerp(Padding, 1 - Padding, atlasU * 2 - column);
            float v = Mathf.InverseLerp(Padding, 1 - Padding, atlasV * 2 - row);
            var steel = IndustrialSurfaceTextures.Steel(u, v);
            float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
            float rub = (1 - Smooth(0.008f, 0.042f, edge)) * Mathf.InverseLerp(0.67f, 0.81f, steel.color.r);
            var paint = new Color(0.39f, 0.43f, 0.45f);
            float yellow = face == Sides || face == TopAndBottom ? Band(u, 0.74f, 0.88f) : Band(v, 0.83f, 0.90f);
            paint = Color.Lerp(paint, new Color(0.96f, 0.72f, 0.16f), yellow * Smooth(0.018f, 0.035f, edge));
            Color color = Color.Lerp(paint * (0.70f + steel.color.r * 0.42f), new Color(0.68f, 0.67f, 0.61f), rub);
            float height = steel.height * 0.48f + Smooth(0.008f, 0.029f, edge) * 0.16f;

            if (face == Lens)
            {
                var lens = new Vector2((u - 0.41f) * CctvRules.HousingSize.x / CctvRules.HousingSize.y, v - 0.48f);
                float radius = lens.magnitude;
                float bezel = 1 - Smooth(0.275f, 0.287f, radius);
                float glass = 1 - Smooth(0.178f, 0.195f, radius);
                var ring = Color.Lerp(new Color(0.11f, 0.13f, 0.14f), new Color(0.42f, 0.47f, 0.48f),
                    Band(radius, 0.235f, 0.254f));
                float reflection = 1 - Smooth(0.015f, 0.15f, (lens - new Vector2(-0.055f, 0.05f)).magnitude);
                var optic = Color.Lerp(new Color(0.028f, 0.055f, 0.069f), new Color(0.16f, 0.31f, 0.35f), reflection);
                color = Color.Lerp(color, Color.Lerp(ring, optic, glass), bezel);
                height += bezel * 0.29f - glass * 0.12f;
            }
            else if (face == Sides || face == Rear)
            {
                float vents = 0;
                for (int i = 0; i < 4; i++)
                    vents = Mathf.Max(vents, Band(v, 0.28f + i * 0.10f, 0.31f + i * 0.10f));
                vents *= Band(u, 0.17f, 0.62f);
                color *= 1 - vents * 0.65f;
                height -= vents * 0.12f;
            }
            return (color, height);
        }

        private static float Smooth(float from, float to, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        private static float Band(float value, float start, float end) =>
            Smooth(start, start + 0.008f, value) * (1 - Smooth(end - 0.008f, end, value));
    }
}
