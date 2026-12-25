using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // The new Floor 1 for the game (Docs/NewFloorPlan.md, step 1a): the game shell of the test floor's builder, saved as a
    // prefab with its meshes and materials, so the game does not build it at run time. CheckSaved fails the room build when
    // the drawing or the builder changed and nobody saved the floor again.
    public static partial class NewFloorOneAssets
    {
        internal const string PrefabPath = "Assets/BackroomsPvP/Prefabs/NewFloorOne.prefab";
        internal const string PartsFolder = "Assets/BackroomsPvP/Materials/NewFloorOne";
        internal const string PartsPath = PartsFolder + "/NewFloorOneParts.asset";
        private const float Metre = 0.001f, Amount = 0.001f;

        [MenuItem("BackroomsPvP/Level/Save New Floor 1")]
        public static void Save()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode before saving the new Floor 1.");
            var map = GameMap();
            Apart(() =>
            {
                var root = BuildShell(map);
                if (!AssetDatabase.IsValidFolder(PartsFolder)) AssetDatabase.CreateFolder("Assets/BackroomsPvP/Materials", "NewFloorOne");
                AssetDatabase.DeleteAsset(PartsPath);
                // Every mesh and material the builder made in memory goes into one asset; the prefab points at them.
                var made = new List<Object>();
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh != null && !AssetDatabase.Contains(filter.sharedMesh) && !made.Contains(filter.sharedMesh)) made.Add(filter.sharedMesh);
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (material != null && !AssetDatabase.Contains(material) && !made.Contains(material)) made.Add(material);
                // The stone puzzle's symbols and their colours, and the looks of a paper in the fire, are on no piece until a
                // round needs them.
                foreach (var stones in root.GetComponentsInChildren<StoneSet>(true))
                    foreach (var part in stones.Symbols.Concat(stones.WallSymbols).Cast<Object>().Concat(StoneLooks(stones)))
                        if (part != null && !AssetDatabase.Contains(part) && !made.Contains(part)) made.Add(part);
                if (made.Count == 0 || !(made[0] is Mesh)) throw new InvalidOperationException("The new Floor 1 shell made no mesh.");
                // A player build finishes every material it loads the way its shader's inspector does (URP copies the base
                // colour into the hidden _Color and sets the render tags) and saves it, after the build has taken the clients'
                // fingerprint. Finished here, the saved file does not change in the build and the first clients are fresh.
                foreach (var material in made.OfType<Material>())
                {
                    var inspector = (MaterialEditor)UnityEditor.Editor.CreateEditor(material);
                    try { if (inspector.customShaderGUI != null) inspector.customShaderGUI.ValidateMaterial(material); }
                    finally { Object.DestroyImmediate(inspector); }
                }
                AssetDatabase.CreateAsset(made[0], PartsPath);
                foreach (var part in made.Skip(1)) AssetDatabase.AddObjectToAsset(part, PartsPath);
                AssetDatabase.SaveAssets();
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Could not save " + PrefabPath);
                Debug.Log("[BPVP-NEW-FLOOR] Saved " + PrefabPath + " with " + made.Count + " meshes and materials in " + PartsPath);
            });
        }

        // Builds the game shell in memory and compares it with the saved prefab. Writes nothing.
        public static void CheckSaved()
        {
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (saved == null) throw new InvalidOperationException("[BPVP-NEW-FLOOR-SAVED] FAIL: " + PrefabPath + " is missing. Run BackroomsPvP > Level > Save New Floor 1.");
            string difference = null; int parts = 0;
            var map = GameMap();
            Apart(() =>
            {
                var root = BuildShell(map);
                if (Same(root, saved.transform, out difference)) parts = root.GetComponentsInChildren<Transform>(true).Length;
            });
            if (difference != null)
                throw new InvalidOperationException("[BPVP-NEW-FLOOR-SAVED] FAIL: the saved new Floor 1 is out of date: " + difference +
                    ". Run BackroomsPvP > Level > Save New Floor 1.");
            Debug.Log("[BPVP-NEW-FLOOR-SAVED] PASS parts=" + parts + "; colliders, lights and renderers match the drawing.");
        }

        // The comparison itself notices a change: one block moved 0.5 m east, a glow colour changed, a mesh's texture
        // coordinates changed inside the same bounds. Two builds of the same drawing match, and the builds leave no mesh
        // or material behind in memory.
        public static void CheckSavedDetectsChange()
        {
            var drawing = GameMap(); var moved = GameMap();
            var block = moved.solids[0]; block.r[0] += 0.5f; block.r[2] += 0.5f;
            var failures = new List<string>();
            string difference = null, twice = null, glow = null, texture = null;
            int before = MadeInMemory();
            Apart(() =>
            {
                var first = BuildShell(drawing);
                var second = BuildShell(GameMap());
                if (!Same(first, second, out twice)) failures.Add("two builds of the same drawing differ: " + twice);
                var renderer = second.GetComponentsInChildren<Renderer>(true).First(r => r.sharedMaterials.Length > 0 && r.sharedMaterials[0] != null);
                var looks = renderer.sharedMaterials;
                var brighter = new Material(looks[0]) { name = looks[0].name };
                brighter.SetColor("_EmissionColor", looks[0].GetColor("_EmissionColor") + new Color(0.05f, 0.05f, 0.05f, 0));
                renderer.sharedMaterials = new[] { brighter }.Concat(looks.Skip(1)).ToArray();
                if (Same(first, second, out glow)) failures.Add("a changed glow colour went unnoticed");
                renderer.sharedMaterials = looks;
                var filter = second.GetComponentsInChildren<MeshFilter>(true).First(f => f.sharedMesh != null && f.sharedMesh.uv.Length > 0);
                var shape = filter.sharedMesh;
                var shifted = Object.Instantiate(shape); shifted.name = shape.name;
                var uv = shifted.uv; uv[0] += new Vector2(0.05f, 0); shifted.uv = uv;
                filter.sharedMesh = shifted;
                if (Same(first, second, out texture)) failures.Add("changed texture coordinates went unnoticed");
                filter.sharedMesh = shape;
                if (Same(BuildShell(drawing), BuildShell(moved), out difference) || difference == null) failures.Add("a block moved 0.5 m went unnoticed");
            });
            int after = MadeInMemory();
            if (after > before) failures.Add("the builds left " + (after - before) + " meshes and materials in memory");
            if (failures.Count > 0) throw new InvalidOperationException("[BPVP-NEW-FLOOR-SAVED-CHECK] FAIL: " + string.Join("; ", failures));
            Debug.Log("[BPVP-NEW-FLOOR-SAVED-CHECK] PASS two builds of the drawing match; found: " + difference + "; " + glow + "; " + texture +
                "; nothing left in memory");
        }

        // Meshes and materials made in memory (not saved in an asset), as the builder makes them.
        private static int MadeInMemory() => InMemory().Count();

        private static IEnumerable<Object> InMemory() =>
            Resources.FindObjectsOfTypeAll<Mesh>().Cast<Object>().Concat(Resources.FindObjectsOfTypeAll<Material>())
                .Where(o => o.hideFlags == HideFlags.None && !EditorUtility.IsPersistent(o)).ToList();

        private static Transform BuildShell(FloorOneMap map) => FloorOneDraft.BuildShell(map, FloorOneDraft.Shell.Game);

        // Runs the action with its own additive scene active and closes that scene again, so what it builds never stays in the
        // open scene. Unity makes no second untitled scene: with an untitled scene open, the action builds there and its new
        // objects are removed afterwards.
        // The meshes and materials the action made in memory are removed afterwards (saved ones stay).
        private static void Apart(Action action)
        {
            var kept = new HashSet<Object>(InMemory());
            try { InScene(action); }
            finally
            {
                foreach (var made in InMemory()) if (!kept.Contains(made)) Object.DestroyImmediate(made);
                FloorOneDraft.Forget();
            }
        }

        private static void InScene(Action action)
        {
            var previous = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(previous.path))
            {
                var before = new HashSet<GameObject>(previous.GetRootGameObjects());
                try { action(); }
                finally { foreach (var made in previous.GetRootGameObjects()) if (!before.Contains(made)) Object.DestroyImmediate(made); }
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try { SceneManager.SetActiveScene(scene); action(); }
            finally { SceneManager.SetActiveScene(previous); EditorSceneManager.CloseScene(scene, true); }
        }

        // Every transform, collider, light and renderer of the two in the same order, placed relative to each root.
        internal static bool Same(Transform built, Transform saved, out string difference)
        {
            difference = null;
            sameMeshes.Clear(); sameMaterials.Clear();
            var a = built.GetComponentsInChildren<Transform>(true); var b = saved.GetComponentsInChildren<Transform>(true);
            if (a.Length != b.Length) { difference = "it has " + a.Length + " parts, the saved one " + b.Length; return false; }
            for (int i = 0; i < a.Length; i++)
            {
                string where = Path(built, a[i]);
                if (where != Path(saved, b[i])) { difference = "part " + i + " is " + where + ", the saved one " + Path(saved, b[i]); return false; }
                if (a[i].gameObject.activeSelf != b[i].gameObject.activeSelf || a[i].gameObject.layer != b[i].gameObject.layer)
                { difference = where + " is shown or layered differently"; return false; }
                if (!Near(built.worldToLocalMatrix * a[i].localToWorldMatrix, saved.worldToLocalMatrix * b[i].localToWorldMatrix))
                { difference = where + " stands elsewhere"; return false; }
                if (!SameColliders(a[i], b[i], out difference) || !SameLight(a[i], b[i], out difference) || !SameLook(a[i], b[i], out difference) ||
                    !SameGates(built, a[i], saved, b[i], out difference) || !SameStones(built, a[i], saved, b[i], out difference) ||
                    !SameFinds(built, a[i], saved, b[i], out difference))
                { difference = where + ": " + difference; return false; }
            }
            return true;
        }

        private static bool SameColliders(Transform a, Transform b, out string difference)
        {
            difference = null;
            var ca = a.GetComponents<Collider>(); var cb = b.GetComponents<Collider>();
            if (ca.Length != cb.Length) { difference = ca.Length + " colliders, the saved one " + cb.Length; return false; }
            for (int i = 0; i < ca.Length; i++)
            {
                if (ca[i].GetType() != cb[i].GetType() || ca[i].isTrigger != cb[i].isTrigger || ca[i].enabled != cb[i].enabled)
                { difference = "collider " + i + " differs in type, trigger or enabled"; return false; }
                if (ca[i] is BoxCollider x && cb[i] is BoxCollider y && (!Near(x.center, y.center) || !Near(x.size, y.size)))
                { difference = "box " + i + " is " + x.center + " " + x.size + ", the saved one " + y.center + " " + y.size; return false; }
            }
            return true;
        }

        // The gates that players lift, as the floor's gate set lists them.
        private static bool SameGates(Transform built, Transform a, Transform saved, Transform b, out string difference)
        {
            difference = null;
            var ga = a.GetComponent<FloorGateSet>(); var gb = b.GetComponent<FloorGateSet>();
            if (ga == null && gb == null) return true;
            if (ga == null || gb == null || ga.Count != gb.Count) { difference = "its gate set differs in the number of gates"; return false; }
            for (int i = 0; i < ga.Count; i++)
            {
                var x = ga.Gates[i]; var y = gb.Gates[i];
                if (x.Name != y.Name || x.Bars == null || y.Bars == null || x.Stops == null || y.Stops == null ||
                    Path(built, x.Bars) != Path(saved, y.Bars) || Path(built, x.Stops) != Path(saved, y.Stops) || !Near(x.Centre, y.Centre) || !Near(x.Size, y.Size) ||
                    x.Locked != y.Locked || !SamePaths(LockParts(x), LockParts(y)))
                { difference = "gate " + i + " (" + x.Name + ") is listed differently"; return false; }
            }
            if (!SamePaths(ga.Keys, gb.Keys)) { difference = "its gate keys are listed differently"; return false; }
            if (!ga.KeySectors.SequenceEqual(gb.KeySectors)) { difference = "the places of its gate keys differ"; return false; }
            return true;
            // A set from a floor without locks has no list for them.
            Transform[] LockParts(FloorGateSet.Gate g) => new[] { g.Locks, g.Bent }.Concat(g.Bends ?? new Transform[0]).ToArray();
            bool SamePaths(Transform[] x, Transform[] y) =>
                x.Select(t => t == null ? "" : Path(built, t)).SequenceEqual(y.Select(t => t == null ? "" : Path(saved, t)));
        }

        private static Material[] StoneLooks(StoneSet s) =>
            new[] { s.Red, s.Blue, s.WallWhite, s.WallRed, s.WallBlue, s.PaperWaiting, s.PaperBurning, s.PaperGlowing };
        private static Transform[] StoneParts(StoneSet s) => new[] { s.Sheet, s.Trail, s.Fire, s.Colours, s.Glasses, s.Hand, s.Fist };

        // The stone puzzle's pieces, as the floor's stone set lists them.
        private static bool SameStones(Transform built, Transform a, Transform saved, Transform b, out string difference)
        {
            difference = null;
            var sa = a.GetComponent<StoneSet>(); var sb = b.GetComponent<StoneSet>();
            if (sa == null && sb == null) return true;
            if (sa == null || sb == null || !sa.IsValid || !sb.IsValid) { difference = "its stone set is missing or not valid"; return false; }
            if (!StoneParts(sa).Select(t => Path(built, t)).SequenceEqual(StoneParts(sb).Select(t => Path(saved, t))) || sa.DarkRooms.Length != sb.DarkRooms.Length ||
                !StoneLooks(sa).Zip(StoneLooks(sb), (x, y) => SameMaterial(x, y, out _)).All(same => same))
            { difference = "its stone set lists the sheet, the trail, the fire, the colours, the glasses, the hand, the fist, the dark rooms or a look differently"; return false; }
            for (int i = 0; i < sa.Places.Length; i++)
                if (Path(built, sa.Places[i]) != Path(saved, sb.Places[i]) || sa.PlaceNames[i] != sb.PlaceNames[i])
                { difference = "stone place " + i + " is listed differently"; return false; }
            for (int i = 0; i < sa.Spots.Length; i++)
                if (!Near(sa.Spots[i], sb.Spots[i]) || sa.SpotNames[i] != sb.SpotNames[i]) { difference = "item place " + i + " lies elsewhere"; return false; }
            for (int i = 0; i < sa.DarkRooms.Length; i++)
                if (sa.DarkRooms[i] != sb.DarkRooms[i]) { difference = "dark room " + i + " differs"; return false; }
            for (int i = 0; i < sa.Symbols.Length; i++)
                if (!SameMesh(sa.Symbols[i], sb.Symbols[i], out _) || !SameMesh(sa.WallSymbols[i], sb.WallSymbols[i], out _))
                { difference = "symbol " + i + " is drawn differently"; return false; }
            return true;
        }

        // The things to find and their places, as the floor's find set lists them.
        private static bool SameFinds(Transform built, Transform a, Transform saved, Transform b, out string difference)
        {
            difference = null;
            var fa = a.GetComponent<FindSet>(); var fb = b.GetComponent<FindSet>();
            if (fa == null && fb == null) return true;
            if (fa == null || fb == null || !fa.IsValid || !fb.IsValid) { difference = "its find set is missing or not valid"; return false; }
            if (!fa.Pieces.Select(t => Path(built, t)).SequenceEqual(fb.Pieces.Select(t => Path(saved, t)))) { difference = "its find set lists the models differently"; return false; }
            bool SamePlaces(Vector3[] x, Vector3[] y, string[] xNames, string[] yNames) => x.Length == y.Length && x.Zip(y, (p, q) => Near(p, q)).All(near => near) && xNames.SequenceEqual(yNames);
            if (!SamePlaces(fa.Places, fb.Places, fa.PlaceNames, fb.PlaceNames) || !fa.Sure.SequenceEqual(fb.Sure)) { difference = "the places of its finds differ"; return false; }
            if (!SamePlaces(fa.GunPlaces, fb.GunPlaces, fa.GunPlaceNames, fb.GunPlaceNames)) { difference = "the places of its stun gun differ"; return false; }
            return true;
        }

        private static bool SameLight(Transform a, Transform b, out string difference)
        {
            difference = null;
            var la = a.GetComponent<Light>(); var lb = b.GetComponent<Light>();
            if (la == null && lb == null) return true;
            if (la == null || lb == null || la.type != lb.type || !Near((Vector4)la.color, (Vector4)lb.color) ||
                Mathf.Abs(la.intensity - lb.intensity) > Amount || Mathf.Abs(la.range - lb.range) > Metre || la.enabled != lb.enabled)
            { difference = "its light differs"; return false; }
            return true;
        }

        private static bool SameLook(Transform a, Transform b, out string difference)
        {
            difference = null;
            var ra = a.GetComponent<Renderer>(); var rb = b.GetComponent<Renderer>();
            if (ra == null && rb == null) return true;
            if (ra == null || rb == null || ra.enabled != rb.enabled) { difference = "one has a renderer, the other none"; return false; }
            var ma = a.GetComponent<MeshFilter>()?.sharedMesh; var mb = b.GetComponent<MeshFilter>()?.sharedMesh;
            if (ma == null || mb == null) { difference = "a mesh is missing"; return false; }
            if (ma.vertexCount != mb.vertexCount || Indices(ma) != Indices(mb) || !Near(ma.bounds.center, mb.bounds.center) || !Near(ma.bounds.size, mb.bounds.size))
            { difference = "its mesh has " + ma.vertexCount + " corners in " + ma.bounds + ", the saved one " + mb.vertexCount + " in " + mb.bounds; return false; }
            if (!SameMesh(ma, mb, out difference)) return false;
            var la = ra.sharedMaterials; var lb = rb.sharedMaterials;
            if (la.Length != lb.Length) { difference = la.Length + " materials, the saved one " + lb.Length; return false; }
            for (int i = 0; i < la.Length; i++) if (!SameMaterial(la[i], lb[i], out difference)) return false;
            return true;
        }

        // Pairs already found equal in this comparison (meshes and materials are shared by many parts).
        private static readonly HashSet<(Object, Object)> sameMeshes = new HashSet<(Object, Object)>(), sameMaterials = new HashSet<(Object, Object)>();

        // Corners, texture coordinates, normals and triangles, not only their number and bounds.
        private static bool SameMesh(Mesh a, Mesh b, out string difference)
        {
            difference = null;
            if (a == b || sameMeshes.Contains((a, b))) return true;
            var va = a.vertices; var vb = b.vertices;
            for (int i = 0; i < va.Length; i++) if (!Near(va[i], vb[i])) { difference = "mesh " + a.name + " corner " + i + " moved"; return false; }
            var ua = a.uv; var ub = b.uv;
            if (ua.Length != ub.Length) { difference = "mesh " + a.name + " has other texture coordinates"; return false; }
            for (int i = 0; i < ua.Length; i++) if (!Near((Vector4)ua[i], (Vector4)ub[i])) { difference = "mesh " + a.name + " texture coordinate " + i + " changed"; return false; }
            var na = a.normals; var nb = b.normals;
            if (na.Length != nb.Length) { difference = "mesh " + a.name + " has other normals"; return false; }
            for (int i = 0; i < na.Length; i++) if (!Near((Vector4)na[i], (Vector4)nb[i])) { difference = "mesh " + a.name + " normal " + i + " changed"; return false; }
            if (a.subMeshCount != b.subMeshCount) { difference = "mesh " + a.name + " has other parts"; return false; }
            for (int s = 0; s < a.subMeshCount; s++)
                if (!a.GetIndices(s).SequenceEqual(b.GetIndices(s))) { difference = "mesh " + a.name + " has other triangles"; return false; }
            sameMeshes.Add((a, b));
            return true;
        }

        // Name, shader, keywords, queue, light flags and every shader property: colours (glow), numbers and textures.
        private static bool SameMaterial(Material a, Material b, out string difference)
        {
            difference = null;
            if (a == b) return true;
            if (a == null || b == null) { difference = "a material is missing"; return false; }
            if (sameMaterials.Contains((a, b))) return true;
            if (a.name != b.name || a.shader != b.shader)
            { difference = "material " + a.name + " (saved " + b.name + ") differs in name or shader"; return false; }
            var shader = a.shader;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                string property = shader.GetPropertyName(i);
                // URP copies _BaseColor and _BaseMap into these obsolete hidden ones when it saves a material; rendering
                // does not use them (CLAUDE.md, material colours).
                if (Obsolete.Contains(property)) continue;
                bool same = shader.GetPropertyType(i) switch
                {
                    UnityEngine.Rendering.ShaderPropertyType.Color => Near((Vector4)a.GetColor(property), (Vector4)b.GetColor(property)),
                    UnityEngine.Rendering.ShaderPropertyType.Vector => Near(a.GetVector(property), b.GetVector(property)),
                    UnityEngine.Rendering.ShaderPropertyType.Float or UnityEngine.Rendering.ShaderPropertyType.Range =>
                        Mathf.Abs(a.GetFloat(property) - b.GetFloat(property)) <= Amount,
                    UnityEngine.Rendering.ShaderPropertyType.Int => a.GetInteger(property) == b.GetInteger(property),
                    UnityEngine.Rendering.ShaderPropertyType.Texture => TextureOf(a.GetTexture(property)) == TextureOf(b.GetTexture(property)) &&
                        Near((Vector4)a.GetTextureScale(property), (Vector4)b.GetTextureScale(property)) &&
                        Near((Vector4)a.GetTextureOffset(property), (Vector4)b.GetTextureOffset(property)),
                    _ => true
                };
                if (!same) { difference = "material " + a.name + " differs in " + property; return false; }
            }
            // After a property was read: URP checks a loaded material then and sets its keywords again (its glow keyword
            // only with an emissive light flag), so the saved one shows here what the game will show.
            if (b.HasProperty("_EmissionColor") && b.GetColor("_EmissionColor").maxColorComponent > 0 && !b.IsKeywordEnabled("_EMISSION"))
            { difference = "material " + b.name + " lost its glow when Unity loaded it (light flags " + b.globalIlluminationFlags + ")"; return false; }
            if (a.renderQueue != b.renderQueue || a.globalIlluminationFlags != b.globalIlluminationFlags ||
                !a.shaderKeywords.OrderBy(k => k).SequenceEqual(b.shaderKeywords.OrderBy(k => k)))
            { difference = "material " + a.name + " differs in keywords, queue or light flags"; return false; }
            sameMaterials.Add((a, b));
            return true;
        }

        private static readonly HashSet<string> Obsolete = new HashSet<string> { "_Color", "_MainTex", "_Glossiness", "_GlossMapScale", "_GlossyReflections" };

        private static string TextureOf(Texture texture) => texture == null ? "none" : AssetDatabase.GetAssetPath(texture) + ":" + texture.name;

        private static long Indices(Mesh mesh) { long n = 0; for (int i = 0; i < mesh.subMeshCount; i++) n += mesh.GetIndexCount(i); return n; }
        private static string Path(Transform root, Transform t) => t == root ? "" : (t.parent == root ? t.name : Path(root, t.parent) + "/" + t.name);
        private static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude <= Metre * Metre;
        private static bool Near(Vector4 a, Vector4 b) => (a - b).sqrMagnitude <= Amount * Amount;
        private static bool Near(Matrix4x4 a, Matrix4x4 b)
        {
            // Positions in metres and rotation-scale parts alike to 0.001.
            for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > Amount) return false;
            return true;
        }
    }
}
