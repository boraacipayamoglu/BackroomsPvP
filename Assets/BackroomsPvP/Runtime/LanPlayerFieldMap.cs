using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace BackroomsPvP
{
    public sealed partial class LanPlayer
    {
        // The sheet is laid out as it looks 0.28 m from the eye. It is held closer and scaled to match, so its
        // corners stay inside the player's own collision radius when the carrier stands against a wall.
        private const float MapDesignDistance = 0.28f, MapHoldDistance = 0.24f;
        private GameObject heldMap;
        private Material paperMaterial, inkMaterial;
        private Mesh sheetMesh, dotMesh;
        private Transform mapDot;
        private Transform mapMark;           // the stone place, on a floor with the stone puzzle
        private FloorMapSheet heldSheet;
        private float mapLift;
#if UNITY_EDITOR || DEBUG
        internal bool TestReadMap;
        internal bool TestMapVisible => heldMap != null && heldMap.activeSelf;
        internal Vector3 TestMarker => mapDot.localPosition;
        internal FloorMapSheet TestSheet => heldSheet;
        internal Transform TestMap => heldMap.transform;
        internal Transform TestDot => mapDot;
        internal Transform TestMark => mapMark;
#endif
        private static readonly Color StoneMarkColor = new Color(0.1f, 0.35f, 0.95f);

        private void UpdateHeldMap()
        {
            var run = RoomTestRun.Active;
            if (run == null || !run.HasFloorMap(OwnerClientId) || !Life.IsFree || CodeWindowOpen ||
                remoteViewMode != 0 || !LocalCamera.enabled || !PuzzleInteractionAllowed || Cursed ||
                heldMap != null && heldSheet != run.MapSheet)
            {
                if (heldMap != null) ClearHeldMap();
                return;
            }
            bool pressed = Application.isFocused && Cursor.lockState == CursorLockMode.Locked &&
                Keyboard.current != null && Keyboard.current.mKey.isPressed;
#if UNITY_EDITOR || DEBUG
            pressed |= Debug.isDebugBuild && TestReadMap;
#endif
            // Hands that use a find or work hold no map, and a press of the left mouse button puts it down first.
            pressed &= !HandsAtFind && !(HandsAtWork && RoomTestRun.Active.FindSetShown != null) && stoneHold.Value.Act == StoneAct.None && press.Thing == HandRules.Empty;
            if (pressed && heldMap == null) CreateHeldMap(run);
            if (heldMap == null) return;
            mapLift = Mathf.MoveTowards(mapLift, pressed ? 1 : 0, Time.unscaledDeltaTime * (press.Waits ? 9 : 4.5f));
            heldMap.SetActive(mapLift > 0);
            if (mapLift <= 0) return;
            float t = Mathf.SmoothStep(0, 1, mapLift);
            heldMap.transform.localPosition = Vector3.Lerp(new Vector3(0, -0.40f, MapDesignDistance),
                new Vector3(0, -0.04f, MapDesignDistance), t) * (MapHoldDistance / MapDesignDistance);
            heldMap.transform.localRotation = Quaternion.Euler(Mathf.Lerp(58, 12, t), 0, 0);
            // The dot uses the frame the walls were drawn in. Outside that frame it waits at the edge.
            // It lies almost flat on the paper, so it does not seem to shift against the walls near the sheet's edges.
            var point = heldSheet.OnPaper(transform.position);
            var window = heldSheet.Window;
            mapDot.localPosition = new Vector3(Mathf.Clamp(point.x, window.xMin, window.xMax),
                Mathf.Clamp(point.y, window.yMin, window.yMax), -0.0003f);
            // The map marks the stone place for the survivor who carries it. The monster never sees the mark.
            var stones = run.StoneSetShown; int place = StoneMark;
            bool marked = stones != null && place >= 0 && place < stones.Places.Length;
            mapMark.gameObject.SetActive(marked);
            if (marked)
            {
                var at = heldSheet.OnPaper(stones.Places[place].position);
                mapMark.localPosition = new Vector3(at.x, at.y, -0.0002f);
            }
        }

        private void CreateHeldMap(RoomTestRun run)
        {
            var sheet = run.MapSheet;
            if (sheet == null || !sheet.IsFor(RoomTestRun.SheetOf(run.Lobby.Layout))) return;
            heldSheet = sheet;
            heldMap = new GameObject("Handheld sector map");
            heldMap.transform.SetParent(LocalCamera.transform, false);
            heldMap.transform.localScale = Vector3.one * (MapHoldDistance / MapDesignDistance);
            Color ink = FloorMapSheet.InkColor;
            var cuff = new Color(0.20f, 0.22f, 0.21f);
            var unlit = run.Session.Rooms.Level.Facility.SecurityMap.Face.sharedMaterial;
            paperMaterial = new Material(unlit);
            paperMaterial.SetTexture("_BaseMap", sheet.Picture);
            paperMaterial.SetTextureScale("_BaseMap", Vector2.one);
            paperMaterial.SetTextureOffset("_BaseMap", Vector2.zero);
            inkMaterial = new Material(unlit);
            inkMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            sheetMesh = SheetMesh();
            dotMesh = DiscMesh();

            Flat("Paper", sheetMesh, paperMaterial, heldMap.transform, Vector3.zero,
                new Vector3(sheet.PaperSize.x, sheet.PaperSize.y, 1), Color.white);
            foreach (var print in sheet.Prints) Print(print);
            mapDot = new GameObject("Your position").transform;
            mapDot.gameObject.layer = CctvRules.HiddenLayer;
            mapDot.SetParent(heldMap.transform, false);
            Flat("Dot edge", dotMesh, inkMaterial, mapDot, new Vector3(0, 0, 0.00015f),
                Vector3.one * (FloorMapSheet.DotDiameter + 0.0011f), ink);
            Flat("Dot", dotMesh, inkMaterial, mapDot, Vector3.zero, Vector3.one * FloorMapSheet.DotDiameter, FloorMapSheet.DotColor);
            mapMark = Flat("Stone place", dotMesh, inkMaterial, heldMap.transform, Vector3.zero, Vector3.one * FloorMapSheet.DotDiameter * 1.6f, StoneMarkColor);
            mapMark.gameObject.SetActive(false);
            // The hands hold the side margins, clear of the drawn floor.
            float halfWidth = sheet.PaperSize.x / 2, halfHeight = sheet.PaperSize.y / 2;
            for (int side = -1; side <= 1; side += 2)
            {
                var grip = Block("Gloved hand", new Vector3(side * (halfWidth + 0.014f), -halfHeight + 0.040f, -0.005f),
                    new Vector3(0.039f, 0.055f, 0.02f), cuff);
                grip.localRotation = Quaternion.Euler(0, 0, -side * 14);
                Block("Thumb", new Vector3(side * (halfWidth - 0.003f), -halfHeight + 0.050f, -0.017f),
                    new Vector3(0.018f, 0.029f, 0.013f), ink);
            }

            Transform Flat(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Vector3 size, Color color)
            {
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.layer = CctvRules.HiddenLayer;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position; go.transform.localScale = size;
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                Paint(go.GetComponent<MeshRenderer>(), material, color);
                return go.transform;
            }
            Transform Block(string name, Vector3 position, Vector3 size, Color color)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var collider = go.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
                go.name = name; go.layer = CctvRules.HiddenLayer;
                go.transform.SetParent(heldMap.transform, false);
                go.transform.localPosition = position; go.transform.localScale = size;
                Paint(go.GetComponent<Renderer>(), inkMaterial, color);
                return go.transform;
            }
            void Paint(Renderer renderer, Material material, Color color)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                var props = new MaterialPropertyBlock(); props.SetColor("_BaseColor", color); renderer.SetPropertyBlock(props);
            }
            void Print(FloorMapSheet.Print print)
            {
                var go = new GameObject(print.Text); go.layer = CctvRules.HiddenLayer;
                go.transform.SetParent(heldMap.transform, false);
                go.transform.localPosition = new Vector3(print.Position.x, print.Position.y, -0.0002f);
                var text = go.AddComponent<TextMesh>();
                // Bold strokes stay dark at this size; thin strokes fade against the paper.
                text.font = run.Panel.Label.font; text.fontSize = 64; text.fontStyle = FontStyle.Bold;
                text.text = print.Text; text.anchor = print.Anchor;
                // The text shader takes this colour as it is, so linear rendering needs the linear value to match the ink.
                text.color = QualitySettings.activeColorSpace == ColorSpace.Linear ? ink.linear : ink;
                text.characterSize = 1;
                var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = text.font.material;
                go.transform.localScale = Vector3.one * (print.Height / Mathf.Max(0.001f, renderer.localBounds.size.y));
            }
        }

        // Both meshes face the reader, who looks along +Z.
        private static Mesh SheetMesh() => new Mesh
        {
            name = "Map sheet",
            vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) },
            uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
            normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };

        private static Mesh DiscMesh()
        {
            const int sides = 32;
            var vertices = new Vector3[sides + 1];
            var normals = new Vector3[sides + 1];
            var triangles = new int[sides * 3];
            normals[0] = Vector3.back;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2 * Mathf.PI / sides;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.5f;
                normals[i + 1] = Vector3.back;
                triangles[i * 3] = 0; triangles[i * 3 + 1] = 1 + (i + 1) % sides; triangles[i * 3 + 2] = 1 + i;
            }
            return new Mesh { name = "Map dot", vertices = vertices, uv = new Vector2[sides + 1], normals = normals, triangles = triangles };
        }

        private void ClearHeldMap()
        {
            if (heldMap != null) { heldMap.SetActive(false); Destroy(heldMap); }
            if (paperMaterial != null) Destroy(paperMaterial);
            if (inkMaterial != null) Destroy(inkMaterial);
            if (sheetMesh != null) Destroy(sheetMesh);
            if (dotMesh != null) Destroy(dotMesh);
            heldMap = null; mapDot = null; mapMark = null; paperMaterial = null; inkMaterial = null; sheetMesh = null; dotMesh = null;
            heldSheet = null; mapLift = 0;
        }
    }
}
