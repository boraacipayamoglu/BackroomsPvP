#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BackroomsPvP
{
    // How the big sheet moves while E is held (Bora 2026-12-20): it unrolls, the knife goes around a square, and the sheet is pulled up
    // the wall and pinned. Only looks: the rules change when the hold is complete, and letting go brings the old look back.
    public sealed partial class FloorDraftPuzzle
    {
        public const int Scraps = 4;
        private const float HalfSheet = SheetSize / 2, HalfSquare = SquareSize / 2;
        private const float PullPart = 0.8f, Pulls = 3;                          // the hanging: three pulls, then two pins
        private const float CutPart = 0.85f, LiftDegrees = 65;                   // the cutting: around the square, then it lifts out
        private const float SlideSeconds = 0.8f, TossSeconds = 0.4f, BendMin = 0.125f, BendMore = 0.17f;

        // A piece of the sheet: x, and from how far to how far below the sheet's top edge it goes. A sign keeps its size.
        private sealed class Piece { public Transform T; public float X, Top, Height, Z; public bool Sign; public int Column = -1, Row; }
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly Transform[] cuts = new Transform[4], pins = new Transform[2], scraps = new Transform[Scraps];
        private Transform knife, unroll;
        private float up;                        // 0 on the floor, 1 hanging
        private Piece tossed; private int tossedTo, scrapCount; private float tossTime;

        private bool Sliding => Wall.Sheet != SheetState.Away && Mathf.Abs(up - (Wall.Sheet == SheetState.Hanging ? 1 : 0)) > 0.001f;
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        private void FindPieces()
        {
            pieces.Clear();
            void Add(string name, float x, float y, float height, float z = 0, bool sign = false, int column = -1, int row = 0) =>
                pieces.Add(new Piece { T = flat.Find(name), X = x, Top = HalfSheet - y - height / 2, Height = height, Z = z, Sign = sign, Column = column, Row = row });
            float strip = HalfSheet - StripSize / 2;
            Add("Strip top", 0, strip, StripSize);
            for (int i = 0; i < StonePuzzleDeal.Symbols; i++)
            {
                Add("Strip " + i, -strip, SquareMiddle(0, i).y, SquareSize);
                Add("Column symbol " + i, SquareMiddle(i, 0).x, strip, StripSize, -0.003f, true);
                Add("Row symbol " + i, -strip, SquareMiddle(0, i).y, SquareSize, -0.003f, true);
                for (int r = 0; r < StonePuzzleDeal.Symbols; r++) Add("Square " + i + " " + r, SquareMiddle(i, r).x, SquareMiddle(i, r).y, SquareSize, 0, false, i, r);
            }
            knife = flat.Find("Knife"); unroll = flat.Find("Unroll");
            for (int i = 0; i < cuts.Length; i++) cuts[i] = flat.Find("Cut " + i);
            for (int i = 0; i < pins.Length; i++) pins[i] = flat.Find("Pin " + i);
            for (int i = 0; i < scraps.Length; i++) scraps[i] = flat.parent.Find("Scraps/Scrap " + i);
        }

        private void HideSheet()
        {
            up = 0; scrapCount = 0; tossed = null;
            foreach (var scrap in scraps) scrap.gameObject.SetActive(false);
            flat.gameObject.SetActive(false);
        }

        // Where the sheet is at this distance above the bend at the wall's foot (below 0: on the floor, away from the wall).
        private static Vector2 Along(float way, float bend)
        {
            if (way < 0) return new Vector2(LyingY, HangingZ - bend + way);
            float arc = bend * Mathf.PI / 2;
            if (way > arc) return new Vector2(LyingY + bend + way - arc, HangingZ);
            float angle = way / bend;
            return new Vector2(LyingY + bend * (1 - Mathf.Cos(angle)), HangingZ - bend + bend * Mathf.Sin(angle));
        }

        private void Animate(float dt)
        {
            var act = heldFor > 0 ? held.Act : Act.None; float p = Progress;
            if (Wall.Sheet == SheetState.Away)
            {
                if (act == Act.LayDown && !flat.gameObject.activeSelf) { flat.gameObject.SetActive(true); Lay(); Light(place.TransformPoint(0, 0, -1)); }
                if (act == Act.LayDown) Pose(SheetSize * Smooth(p), p, act); else if (flat.gameObject.activeSelf) flat.gameObject.SetActive(false);
                return;
            }
            float rest = Wall.Sheet == SheetState.Hanging ? 1 : 0;
            if (act == Act.HangUp) { float pull = Mathf.Min(p / PullPart, 1) * Pulls, whole = Mathf.Min(Mathf.Floor(pull), Pulls - 1); up = (whole + Smooth(pull - whole)) / Pulls; }
            else if (act == Act.TakeDown) up = 1 - Smooth((p - 0.2f) / 0.8f);
            else up = Mathf.MoveTowards(up, rest, dt / SlideSeconds);
            Pose(SheetSize, p, act);
            Toss(dt);
        }

        // shown: how much of the sheet is unrolled, from its top edge.
        private void Pose(float shown, float p, Act act)
        {
            float bend = BendMin + BendMore * Mathf.Sin(Mathf.PI * up);
            // The way the top edge has gone: from its place on the floor up to the top of the hanging sheet.
            float top = Mathf.Lerp(0, bend * Mathf.PI / 2 + SheetMiddle + HalfSheet - LyingY - bend, up);
            foreach (var piece in pieces)
            {
                float end = Mathf.Min(piece.Top + piece.Height, shown);
                bool show = piece.Sign ? piece.Top + piece.Height <= shown + 0.001f : end > piece.Top + 0.002f;
                if (piece.Column >= 0 && Wall.IsCut(piece.Column, piece.Row)) show = false;
                if (piece.T.gameObject.activeSelf != show) piece.T.gameObject.SetActive(show);
                if (!show) continue;
                Vector2 a = Along(top - piece.Top, bend), b = Along(top - end, bend);
                var rise = new Vector3(0, a.x - b.x, a.y - b.y);
                var turn = Quaternion.LookRotation(Vector3.Cross(Vector3.right, rise), rise);
                var at = new Vector3(piece.X, (a.x + b.x) / 2, (a.y + b.y) / 2) + turn * Vector3.forward * piece.Z;
                piece.T.SetPositionAndRotation(place.TransformPoint(at), place.rotation * turn);
                piece.T.localScale = piece.Sign ? Vector3.one : new Vector3(1, rise.magnitude / piece.Height, 1);
            }
            bool rolling = act == Act.LayDown;
            unroll.gameObject.SetActive(rolling);
            if (rolling)
            {
                float thick = Mathf.Lerp(1, 0.35f, shown / SheetSize);
                unroll.localScale = new Vector3(1, thick, thick);
                unroll.localPosition = new Vector3(0, HalfSheet - shown, -0.07f * thick);
            }
            for (int i = 0; i < pins.Length; i++)
            {
                // Going up: 0 to 1 while the pin is pushed in. Coming down, they go one after the other.
                float from = PullPart + 0.1f * i, into = act == Act.HangUp ? (p - from) / 0.1f : act == Act.TakeDown ? (p < 0.1f * (i + 1) ? 1 : 0) : up >= 0.999f ? 1 : 0;
                pins[i].gameObject.SetActive(into > 0);
                pins[i].SetPositionAndRotation(place.TransformPoint((i == 0 ? -1 : 1) * 0.94f, SheetMiddle + 0.94f, HangingZ - 0.25f * (1 - Smooth(into))), place.rotation);
            }
            Knife(act == Act.Cut ? p : -1);
        }

        // Around the square, one side after the other, with a short stop at each corner; then the square lifts out.
        private void Knife(float p)
        {
            bool cutting = p >= 0;
            float way = Mathf.Clamp(p / CutPart, 0, 1) * 4;
            for (int i = 0; i < cuts.Length; i++)
            {
                float length = Smooth(way - i) * SquareSize;
                bool show = cutting && length > 0.001f;
                cuts[i].gameObject.SetActive(show);
                if (!show) continue;
                Corner(i, out var from, out var along);
                cuts[i].localPosition = from + Vector3.back * 0.004f;
                cuts[i].localRotation = Quaternion.FromToRotation(Vector3.right, along);
                cuts[i].localScale = new Vector3(length, 1, 1);
            }
            knife.gameObject.SetActive(cutting && p < CutPart);
            if (!cutting) return;
            int side = Mathf.Min((int)way, 3);
            Corner(side, out var start, out var direction);
            float saw = Mathf.Sin(p * 110) * 0.008f;
            knife.localPosition = start + direction * (Smooth(way - side) * SquareSize + saw) + Vector3.back * (0.004f + Mathf.Abs(saw));
            // The grip leans towards the survivor, wherever they stand.
            Vector3 hand = flat.InverseTransformPoint(Walker.transform.position) - knife.localPosition; hand.z = 0;
            knife.localRotation = Quaternion.FromToRotation(Vector3.up, hand.normalized * 0.8f + Vector3.back * 0.6f);
            float lift = Smooth((p - CutPart) / (1 - CutPart)) * LiftDegrees;
            if (lift <= 0) return;
            var square = pieces.Find(x => x.Column == held.A && x.Row == held.B).T;
            square.localRotation = Quaternion.Euler(lift, 0, 0);
            square.localPosition = SquareMiddle(held.A, held.B) + Vector3.up * HalfSquare + square.localRotation * Vector3.down * HalfSquare;
        }

        private void Corner(int side, out Vector3 from, out Vector3 along)
        {
            along = side == 0 ? Vector3.right : side == 1 ? Vector3.down : side == 2 ? Vector3.left : Vector3.up;
            var across = side == 0 ? Vector3.up : side == 1 ? Vector3.right : side == 2 ? Vector3.down : Vector3.left;
            from = SquareMiddle(held.A, held.B) + (across - along) * HalfSquare;
        }

        // The cut square lands beside the sheet. More than four cuts use the oldest piece again.
        private void TossSquare(int column, int row)
        {
            tossed = pieces.Find(x => x.Column == column && x.Row == row); tossedTo = scrapCount++ % Scraps; tossTime = 0;
            scraps[tossedTo].gameObject.SetActive(true);
        }

        private void Toss(float dt)
        {
            if (tossed == null) return;
            tossTime += dt;
            float t = Smooth(tossTime / TossSeconds);
            Vector3 from = new Vector3(tossed.X, LyingY, -LyingGap - tossed.Top), to = new Vector3(1.2f, LyingY, -0.6f - 0.35f * tossedTo);
            scraps[tossedTo].SetPositionAndRotation(place.TransformPoint(Vector3.Lerp(from, to, t) + Vector3.up * (0.35f * Mathf.Sin(Mathf.PI * t))),
                place.rotation * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(Mathf.Lerp(LiftDegrees, 0, t), 0, (20 + 25 * tossedTo) * t));
            if (t >= 1) tossed = null;
        }

        // While the sheet moves, the eyes may follow it: they stay on the floor in front of the stones or on their wall.
        private bool Following(Ray ray, Vector3 body)
        {
            if (heldFor > 0 && held.Act == Act.PutPaper) return AtWall(fire, FireHalf, WallTop, ray, body);
            if (heldFor <= 0 || (held.Act != Act.LayDown && held.Act != Act.HangUp && held.Act != Act.TakeDown)) return false;
            var b = place.InverseTransformPoint(body);
            if (b.z >= 0 || b.z < -SheetReach - LyingGap || Mathf.Abs(b.x) > WallHalf + Reach) return false;
            Vector3 from = place.InverseTransformPoint(ray.origin), to = place.InverseTransformDirection(ray.direction);
            if (to.y < -1e-4f)
            {
                var floor = from - to * (from.y / to.y);
                if (Mathf.Abs(floor.x) <= WallHalf && floor.z <= 0 && floor.z >= -SheetSize - 2 * LyingGap) return Clear(ray.origin, place.TransformPoint(floor));
            }
            return Hit(place, ray, out var wall) && Mathf.Abs(wall.x) <= WallHalf && wall.y >= 0 && wall.y <= WallTop + 0.2f && Clear(ray.origin, place.TransformPoint(wall));
        }
    }
}
#endif
