using System;
using UnityEngine;

namespace BackroomsPvP
{
    // One printed floor map. HandheldMapAssets (Editor) draws the picture from the floor's fixed walls and saves the
    // frame it used here, so the carrier's dot is placed with the same scale as the printed walls.
    public sealed class FloorMapSheet : ScriptableObject
    {
        [Serializable]
        public struct Print
        {
            public string Text;
            public Vector2 Position; // paper metres from the sheet centre
            public float Height;
            public TextAnchor Anchor;
        }

        // A walkable check point, with the places on the paper where the generator drew it, open floor beside it
        // and the nearest wall line.
        [Serializable]
        public struct Reference
        {
            public string Name;
            public Vector2 World, Paper, OpenPaper, WallPaper;
            public bool Junction;
        }

        public const float DotDiameter = 0.0048f;
        public static readonly Color32 PaperColor = new Color32(224, 214, 176, 255), InkColor = new Color32(33, 41, 38, 255),
            GroundColor = new Color32(196, 186, 150, 255), SymbolColor = new Color32(26, 77, 166, 255),
            DotColor = new Color32(199, 31, 15, 255);

        public int Floor;
        public Texture2D Picture;
        public Vector2 PaperSize;    // metres, as held at the reading distance
        public Rect World;           // world x/z shown in the map window
        public Rect Window;          // the same rectangle on the paper, metres from the sheet centre
        public Vector2 ShiftingWall; // world x/z of the shifting-wall symbol
        public Print[] Prints;
        public Reference[] References;
        public string WallFingerprint;

        public float Scale => Window.width / World.width; // paper metres per world metre

        public Vector2 OnPaper(Vector3 world) => new Vector2(Window.xMin + (world.x - World.xMin) * Scale,
            Window.yMin + (world.z - World.yMin) * Scale);

        // The walls a sheet prints are the fixed walls players collide with: full-height thin boxes.
        // Doors, boards, devices and the shifting wall are not printed.
        // With tall (the new Floor 1, whose rooms are 3.6 m and higher) a sheet also prints every box that stands on the
        // floor and reaches 3.5 m: its walls, pillars, cages and the blocks up to the ceiling, at any thickness.
        public static bool IsFixedWall(BoxCollider box, Transform exitDoor, bool tall = false)
        {
            if (box == null || !box.enabled || box.isTrigger || !box.gameObject.activeInHierarchy) return false;
            var b = box.bounds;
            return Mathf.Abs(b.min.y) < 0.002f &&
                (Mathf.Abs(b.max.y - 3f) < 0.002f && Mathf.Min(b.size.x, b.size.z) < 0.8f || tall && b.max.y >= 3.5f) &&
                (exitDoor == null || !box.transform.IsChildOf(exitDoor));
        }

        public bool IsFor(int floor)
        {
            if (Floor != floor || Picture == null || Prints == null || Prints.Length == 0 || References == null ||
                WallFingerprint == null || WallFingerprint.Length != 64 ||
                !(PaperSize.x > 0.05f && PaperSize.x < 1 && PaperSize.y > 0.05f && PaperSize.y < 1) ||
                !float.IsFinite(World.x) || !float.IsFinite(World.y) || !float.IsFinite(Window.x) || !float.IsFinite(Window.y) ||
                !(World.width > 1 && World.height > 1 && Window.width > 0.01f && Window.height > 0.01f)) return false;
            // One scale on both axes, and the window lies on the paper.
            if (!(Mathf.Abs(Window.height / World.height - Scale) <= Scale * 1e-4f) ||
                Window.xMin < -PaperSize.x / 2 || Window.xMax > PaperSize.x / 2 ||
                Window.yMin < -PaperSize.y / 2 || Window.yMax > PaperSize.y / 2) return false;
            foreach (var print in Prints)
                if (string.IsNullOrEmpty(print.Text) || !(print.Height > 0.001f) ||
                    !float.IsFinite(print.Position.x) || !float.IsFinite(print.Position.y)) return false;
            return true;
        }
    }
}
