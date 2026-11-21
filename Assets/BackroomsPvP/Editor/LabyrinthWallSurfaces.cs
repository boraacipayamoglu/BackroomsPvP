using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    internal static class LabyrinthWallSurfaces
    {
        internal const string SurfaceName = "Joined wall surfaces";
        private const string AssetFolder = "Assets/BackroomsPvP/Materials/IndustrialLabyrinth/";
        private const float MetresPerTile = 3.2f;

        internal static BoxCollider[] Walls(Transform group) => group.GetComponentsInChildren<BoxCollider>()
            .Where(box => box.enabled && !box.isTrigger && box.TryGetComponent<MeshRenderer>(out _) &&
                Mathf.Abs(box.bounds.min.y) < 0.002f && Mathf.Abs(box.bounds.max.y - 3f) < 0.002f &&
                Mathf.Min(box.bounds.size.x, box.bounds.size.z) < 0.8f).ToArray();

        internal static void Bake(Transform group, BoxCollider[] walls, string meshName)
        {
            if (walls.Length == 0) throw new InvalidOperationException("No walls to join in " + group.name);
            var materials = walls.Select(wall => wall.GetComponent<MeshRenderer>().sharedMaterial).Distinct().ToArray();
            var bounds = walls.Select(wall => wall.bounds).ToArray();
            var xEdges = bounds.SelectMany(b => new[] { Millimetres(b.min.x), Millimetres(b.max.x) }).Distinct().OrderBy(x => x).ToArray();
            var zEdges = bounds.SelectMany(b => new[] { Millimetres(b.min.z), Millimetres(b.max.z) }).Distinct().OrderBy(z => z).ToArray();
            var cells = new int[xEdges.Length - 1, zEdges.Length - 1];
            int joinedCells = 0;
            for (int i = 0; i < walls.Length; i++)
            {
                var b = bounds[i];
                int firstX = Array.BinarySearch(xEdges, Millimetres(b.min.x));
                int lastX = Array.BinarySearch(xEdges, Millimetres(b.max.x));
                int firstZ = Array.BinarySearch(zEdges, Millimetres(b.min.z));
                int lastZ = Array.BinarySearch(zEdges, Millimetres(b.max.z));
                int material = Array.IndexOf(materials, walls[i].GetComponent<MeshRenderer>().sharedMaterial);
                for (int x = firstX; x < lastX; x++)
                for (int z = firstZ; z < lastZ; z++)
                {
                    if (cells[x, z] == 0) cells[x, z] = material + 1;
                    else joinedCells++;
                }
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uv = new List<Vector2>();
            var indices = materials.Select(_ => new List<int>()).ToArray();
            int width = cells.GetLength(0), depth = cells.GetLength(1);
            var capped = new bool[width, depth];
            var height = Vector3.up * 3f;
            Vector3 Point(int x, int z) => new Vector3(xEdges[x] / 1000f, 0, zEdges[z] / 1000f);
            int Cell(int x, int z) => x < 0 || z < 0 || x >= width || z >= depth ? 0 : cells[x, z];
            for (int x = 0; x < width; x++)
            for (int z = 0; z < depth; z++)
            {
                int cell = cells[x, z];
                if (cell == 0) continue;
                int material = cell - 1;
                if (!capped[x, z])
                {
                    int w = x + 1, d = z + 1;
                    while (w < width && cells[w, z] == cell && !capped[w, z]) w++;
                    while (d < depth && CanCapRow(d)) d++;
                    for (int i = x; i < w; i++)
                    for (int j = z; j < d; j++) capped[i, j] = true;
                    Face(material, Point(x, z) + height, Point(x, d) + height, Point(w, d) + height, Point(w, z) + height);
                    Face(material, Point(x, z), Point(w, z), Point(w, d), Point(x, d));

                    bool CanCapRow(int next)
                    {
                        for (int i = x; i < w; i++)
                            if (cells[i, next] != cell || capped[i, next]) return false;
                        return true;
                    }
                }
                if (OpenX(z, -1) && !OpenX(z - 1, -1)) Side(Point(x, z), Point(x, EndZ(-1)));
                if (OpenX(z, 1) && !OpenX(z - 1, 1)) Side(Point(x + 1, EndZ(1)), Point(x + 1, z));
                if (OpenZ(x, -1) && !OpenZ(x - 1, -1)) Side(Point(EndX(-1), z), Point(x, z));
                if (OpenZ(x, 1) && !OpenZ(x - 1, 1)) Side(Point(x, z + 1), Point(EndX(1), z + 1));

                // Only faces on the perimeter of the union are visible.
                bool OpenX(int j, int side) => Cell(x, j) == cell && Cell(x + side, j) == 0;
                bool OpenZ(int i, int side) => Cell(i, z) == cell && Cell(i, z + side) == 0;
                int EndZ(int side)
                {
                    int end = z + 1;
                    while (OpenX(end, side)) end++;
                    return end;
                }
                int EndX(int side)
                {
                    int end = x + 1;
                    while (OpenZ(end, side)) end++;
                    return end;
                }
                void Side(Vector3 start, Vector3 end) => Face(material, start, end, end + height, start + height);
            }

            var mesh = new Mesh { name = meshName, indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = materials.Length;
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i, false);
            mesh.RecalculateBounds();
            string path = AssetFolder + meshName + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                saved = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, saved);
                EditorUtility.SetDirty(saved);
                Object.DestroyImmediate(mesh);
            }

            var surface = group.Find(SurfaceName)?.gameObject;
            if (surface == null)
            {
                surface = new GameObject(SurfaceName, typeof(MeshFilter), typeof(MeshRenderer));
                surface.transform.SetParent(group, false);
            }
            surface.GetComponent<MeshFilter>().sharedMesh = saved;
            surface.GetComponent<MeshRenderer>().sharedMaterials = materials;
            foreach (var wall in walls) wall.GetComponent<MeshRenderer>().enabled = false;
            Debug.Log($"[BPVP-FLOOR-FIT] {meshName}: {walls.Length} wall boxes, {joinedCells} overlapping cells joined, {vertices.Count / 4} quads.");

            void Face(int material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = vertices.Count;
                var tangent = (b - a).normalized;
                var normal = Vector3.Cross(tangent, d - a).normalized;
                var bitangent = Vector3.Cross(normal, tangent);
                Add(a); Add(b); Add(c); Add(d);
                indices[material].Add(first);
                indices[material].Add(first + 1);
                indices[material].Add(first + 2);
                indices[material].Add(first);
                indices[material].Add(first + 2);
                indices[material].Add(first + 3);

                void Add(Vector3 point)
                {
                    vertices.Add(group.InverseTransformPoint(point));
                    normals.Add(group.InverseTransformDirection(normal));
                    var localTangent = group.InverseTransformDirection(tangent);
                    tangents.Add(new Vector4(localTangent.x, localTangent.y, localTangent.z, 1f));
                    uv.Add(new Vector2(Vector3.Dot(point, tangent), Vector3.Dot(point, bitangent)) / MetresPerTile);
                }
            }
        }

        private static int Millimetres(float metres) => Mathf.RoundToInt(metres * 1000f);
    }
}
