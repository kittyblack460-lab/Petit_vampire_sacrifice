using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Draws drop-shadowed world-space labels.</summary>
    public static class HudWorldLabelPainter
    {
        public static void DrawShadowed(Rect r, string text, Color col, GUIStyle style)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.01f, 0.06f, col.a * 0.88f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
            GUI.color = col;
            GUI.Label(r, text, style);
            GUI.color = prev;
        }
    }
}
