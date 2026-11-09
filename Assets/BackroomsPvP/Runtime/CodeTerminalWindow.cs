using UnityEngine;

namespace BackroomsPvP
{
    internal sealed class CodeTerminalWindow
    {
        internal const int None = -1, Close = -2, Verify = -3, Clear = -4, Delete = -5;
        private const int Width = 478, Height = 542, Margin = 26;
        private static readonly Color Ink = new Color32(225, 234, 234, 255);
        private static readonly Color Muted = new Color32(157, 175, 179, 255);
        private static readonly Color Amber = new Color32(255, 201, 91, 255);
        private static readonly Color Green = new Color32(130, 238, 178, 255);
        private static readonly Color Red = new Color32(255, 152, 130, 255);
        private static readonly Color Seam = new Color32(61, 80, 85, 255);
        private static readonly Color Steel = new Color32(32, 46, 50, 255);
        private static readonly Color Dark = new Color32(13, 22, 25, 255);
        private static readonly string[] Keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "DEL" };
        private GUIStyle label, hitTarget;

        internal int Draw(Material surface, string digits, bool solved, bool pending, CodeSubmitResult feedback)
        {
            label ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), clipping = TextClipping.Clip };
            hitTarget ??= new GUIStyle();
            var previousMatrix = GUI.matrix;
            float scale = Mathf.Min(1.15f, (Screen.width - 24f) / Width, (Screen.height - 24f) / Height);
            var panel = new Rect((Screen.width - Width * scale) / 2, (Screen.height - Height * scale) / 2, Width * scale, Height * scale);
            int action = None;
            try
            {
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.04f, 0.05f, 0.70f));
                if (Event.current.type == EventType.Repaint)
                {
                    if (surface != null && surface.shader.isSupported)
                        Graphics.DrawTexture(panel, Texture2D.whiteTexture, surface);
                    else Fill(panel, Dark);
                }
                GUI.matrix = Matrix4x4.TRS(panel.position, Quaternion.identity, new Vector3(scale, scale, 1));

                Text(new Rect(Margin, 21, 350, 19), "FACILITY SYSTEMS    /    ACCESS", Amber, 12, true);
                Text(new Rect(Margin, 44, 368, 38), "Enter access code", Ink, 29, true);
                Text(new Rect(Margin, 88, 420, 22), "Type four digits or use the keypad.", Muted, 15);
                if (Button(new Rect(414, 21, 38, 33), "X", true)) action = Close;

                for (int i = 0; i < 4; i++)
                {
                    var cell = new Rect(Margin + i * 108, 122, 102, 61);
                    bool filled = i < digits.Length;
                    Fill(cell, !solved && i == digits.Length ? Amber : Seam);
                    Fill(new Rect(cell.x + 1, cell.y + 1, cell.width - 2, cell.height - 2), Dark);
                    Text(cell, filled ? digits[i].ToString() : "—", filled ? Ink : Muted, 28, true, true);
                }
                var (message, color) = Status(solved, pending, feedback);
                Fill(new Rect(Margin, 202, 6, 6), color);
                Text(new Rect(Margin + 16, 193, 405, 23), message, color, 13, true);

                bool editable = !solved && !pending;
                for (int i = 0; i < Keys.Length; i++)
                {
                    var cell = new Rect(Margin + (i % 3) * 144, 229 + (i / 3) * 54, 138, 47);
                    if (Button(cell, Keys[i], editable, size: i == 9 || i == 11 ? 14 : 20))
                        action = i switch { 9 => Clear, 10 => 0, 11 => Delete, _ => i + 1 };
                }
                if (Button(new Rect(Margin, 456, 426, 44), "VERIFY CODE", editable && digits.Length == 4, true, 15))
                    action = Verify;
                Text(new Rect(Margin, 506, 426, 19), "ENTER  Verify     /     BACKSPACE  Delete     /     ESC  Close", Muted, 11, false, true);
            }
            finally { GUI.matrix = previousMatrix; }
            return action;
        }

        private static (string, Color) Status(bool solved, bool pending, CodeSubmitResult feedback)
        {
            if (solved) return ("ACCESS GRANTED", Green);
            if (pending) return ("CHECKING CODE…", Amber);
            return feedback switch
            {
                CodeSubmitResult.Wrong => ("INCORRECT CODE  /  TRY AGAIN", Red),
                CodeSubmitResult.Rejected => ("TERMINAL OUT OF REACH  /  TRY AGAIN", Red),
                CodeSubmitResult.RateLimited => ("WAIT A MOMENT  /  TRY AGAIN", Amber),
                CodeSubmitResult.Accepted or CodeSubmitResult.AlreadySolved => ("ACCESS GRANTED", Green),
                _ => ("AWAITING INPUT", Amber)
            };
        }

        private bool Button(Rect rect, string text, bool enabled, bool primary = false, int size = 15)
        {
            bool hovered = enabled && rect.Contains(Event.current.mousePosition);
            Fill(rect, hovered || primary && enabled ? Amber : Seam);
            var fill = primary && enabled ? Amber : hovered ? new Color32(52, 72, 75, 255) : Steel;
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill);
            Text(rect, text, primary && enabled ? Dark : enabled ? Ink : Muted, size, true, true);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && enabled;
            bool clicked = GUI.Button(rect, GUIContent.none, hitTarget);
            GUI.enabled = wasEnabled;
            return clicked;
        }

        private void Text(Rect rect, string text, Color color, int size, bool bold = false, bool center = false)
        {
            label.normal.textColor = color;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            GUI.Label(rect, text, label);
        }

        private static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
