using UnityEngine;

namespace BackroomsPvP
{
    // The bar at the bottom of a survivor's screen (decision 138): the places for finds, a gap, and the place for the puzzle's thing.
    // Beside it hang two small signs, for the gate keys and for the paper map, and a line stands above it for a moment.
    public static class ItemBar
    {
        public struct Places { public Rect[] Items; public Rect Keys, Map, Line, All; }

        private const float Left = 355, LifeBox = 395, Edge = 5, Below = 10, LineWide = 510;

        public static Places Lay(int width, int height, int loops)
        {
            float size = Mathf.Max(48, Mathf.Floor(height / 15f)), gap = Mathf.Round(size / 8), loose = Mathf.Round(size * 0.45f);
            float wide = size * (loops + 1) + gap * (loops - 1) + loose, top = height - Below - size;
            float left = Mathf.Max(top < height - 90 ? LifeBox : Left, Mathf.Round(width / 2f - wide / 2));
            var bar = new Places { Items = new Rect[loops + 1] };
            for (int i = 0; i < loops; i++) bar.Items[i] = new Rect(left + i * (size + gap), top, size, size);
            bar.Items[loops] = new Rect(left + wide - size, top, size, size);
            float sign = Mathf.Floor(size / 2) - 1, beside = left + wide + gap;
            bar.Keys = new Rect(beside, top, sign * 2, sign); bar.Map = new Rect(beside, top + size - sign, sign * 2, sign);
            // The line gets two rows where the window is too narrow for one. It stands beside the life box, never on it.
            float line = Mathf.Min(LineWide, width - Edge - LifeBox), rows = line < LineWide ? 38 : 24;
            bar.Line = new Rect(Mathf.Clamp(Mathf.Round(left + wide / 2 - line / 2), LifeBox, width - Edge - line), top - 6 - rows, line, rows);
            bar.All = Rect.MinMaxRect(Mathf.Min(left, bar.Line.xMin), bar.Line.yMin, Mathf.Max(bar.Map.xMax, bar.Line.xMax), top + size);
            return bar;
        }

        private static GUIStyle text;
        private static readonly Color Frame = new Color(1, 1, 1, 0.28f), Dark = new Color(0.03f, 0.035f, 0.035f, 0.55f), Letters = new Color(0.93f, 0.93f, 0.88f),
            Bright = new Color(1, 0.86f, 0.45f, 0.95f), Violet = new Color(0.2f, 0.05f, 0.3f, 0.75f), Veil = new Color(0.3f, 0.06f, 0.45f, 0.62f);

        public static void Draw(in BarState bar, ItemPictures pictures, FloorMapSheet map)
        {
            var at = Lay(Screen.width, Screen.height, HandRules.Loops); var ground = bar.Curse > 0 ? Violet : Dark;
            for (int i = 0; i < at.Items.Length; i++)
            {
                byte find = i == HandRules.Loops ? HandRules.Empty : i == 0 ? bar.First : bar.Second;
                int picture = i == HandRules.Loops ? bar.Puzzle == StoneThing.None ? -1 : ItemPictures.Of(bar.Puzzle, bar.Paper) :
                    find == HandRules.Empty ? -1 : ItemPictures.Of(FindRules.KindOf(HandRules.FindIn(find)));
                bool chosen = bar.Chosen >= 0 && i == (bar.Chosen == 2 ? HandRules.Loops : bar.Chosen);
                Fill(at.Items[i], ground); Border(at.Items[i], chosen ? 3 : 1, chosen ? Bright : Frame);
                if (picture >= 0) Thing(Inside(at.Items[i], 3), picture, pictures, bar.Curse > 0);
            }
            if (bar.Keys > 0)
            {
                Fill(at.Keys, ground); Border(at.Keys, 1, Frame);
                Thing(Inside(Half(at.Keys, 0), 2), ItemPictures.GateKey, pictures, false); Write(Half(at.Keys, 1), bar.Keys.ToString());
            }
            if (bar.Line != null) { Fill(at.Line, ground); Write(at.Line, bar.Line); }
            if (bar.Map)
            {
                Fill(at.Map, ground); Border(at.Map, 1, Frame);
                if (map != null && map.Picture != null) GUI.DrawTexture(Inside(Half(at.Map, 0), 2), map.Picture, ScaleMode.StretchToFill, false);
                Write(Half(at.Map, 1), "M");
            }
        }

        private static Rect Inside(Rect at, float by) => new Rect(at.x + by, at.y + by, at.width - 2 * by, at.height - 2 * by);
        private static Rect Half(Rect at, int side) => new Rect(at.x + side * at.width / 2, at.y, at.width / 2, at.height);

        // A cursed hand cannot use it: violet lies over the picture.
        private static void Thing(Rect at, int picture, ItemPictures pictures, bool cursed)
        {
            if (pictures != null && pictures.Picture != null) GUI.DrawTextureWithTexCoords(at, pictures.Picture, ItemPictures.PartOf(picture), false);
            else Write(at, ItemPictures.NameOf(picture));
            if (cursed) Fill(at, Veil);
        }

        private static void Write(Rect at, string words)
        {
            text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, padding = new RectOffset(), fontStyle = FontStyle.Bold };
            var before = GUI.color; GUI.color = Letters; GUI.Label(at, words, text); GUI.color = before;
        }

        private static void Fill(Rect at, Color colour)
        {
            var before = GUI.color; GUI.color = colour; GUI.DrawTexture(at, Texture2D.whiteTexture); GUI.color = before;
        }

        private static void Border(Rect at, float wide, Color colour)
        {
            Fill(new Rect(at.x, at.y, at.width, wide), colour); Fill(new Rect(at.x, at.yMax - wide, at.width, wide), colour);
            Fill(new Rect(at.x, at.y + wide, wide, at.height - 2 * wide), colour); Fill(new Rect(at.xMax - wide, at.y + wide, wide, at.height - 2 * wide), colour);
        }

        // Where a thing in the right hand shows: right of the middle, in the lower half.
        public static Rect HandArea(int width, int height) => Rect.MinMaxRect(width / 2f + height * 0.12f, height * 0.55f, width / 2f + height * 0.46f, height);
    }
}
