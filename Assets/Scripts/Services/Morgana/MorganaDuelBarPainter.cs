using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Barre de vie de Morgana, dans le cadre de pierre cloute commun a tout le HUD :
    /// medaillon portrait, velours violet, et une case par cristal regroupees en trois actes.
    /// La vie descend de droite a gauche ; le cristal qui vient de casser s'illumine puis se fissure.
    /// </summary>
    internal static class MorganaDuelBarPainter
    {
        internal const float Height = 60f;
        private const float Rim = 12f;        // epaisseur visible du cadre commun
        private const float Medal = 66f;
        private static Texture2D _stud;
        private static readonly Color Ink = new Color(0.045f, 0.015f, 0.080f, 1f);
        private static readonly Color Ivory = GameCatalog.Hex("#f6ebd4");
        private static readonly Color Gold = GameCatalog.Hex("#e6be5c");
        private static readonly Color GoldHi = GameCatalog.Hex("#fff0b8");
        private static readonly Color Violet = GameCatalog.Hex("#9333ea");
        private static readonly Color VioletHi = GameCatalog.Hex("#d8b4fe");

        internal static void Draw(
            Rect r, Texture2D white, GUIStyle frameStyle, Texture2D portrait, string title, string actLabel, int[] crystalsPerAct, int crystalsLeft,
            int crystalsBefore, float ghost01, int act, bool invulnerable, GUIStyle titleStyle, GUIStyle actStyle)
        {
            Color prev = GUI.color;
            float a = prev.a;
            float t = Time.unscaledTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
            float shake = ghost01 > 0.55f ? Mathf.Sin(t * 70f) * 2.5f * (ghost01 - 0.55f) : 0f;
            r.x += shake;

            DrawFrame(r, white, frameStyle, a);

            // Medaillon : meme cadre, un peu plus haut que la barre
            Rect m = new Rect(r.x - 2f, r.center.y - Medal * 0.5f, Medal, Medal);
            DrawFrame(m, white, frameStyle, a);
            Color aura = ghost01 > 0f ? Color.Lerp(Violet, Color.white, ghost01) : (act >= 3 ? GameCatalog.Hex("#e11d48") : Violet);
            GUI.color = WithA(aura, (0.75f + 0.20f * pulse) * a);
            GUI.DrawTexture(new Rect(m.x + 6f, m.y + 6f, m.width - 12f, m.height - 12f), MorganaGothicBarPainter.SoftGlow);
            if (portrait != null)
            {
                GUI.color = ghost01 > 0.6f ? new Color(1f, 0.7f, 0.8f, a) : new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(m.x + Rim - 1f, m.y + Rim - 1f, m.width - Rim * 2f + 2f, m.height - Rim * 2f + 2f), portrait, ScaleMode.ScaleToFit);
            }

            float x0 = m.xMax + 6f, x1 = r.xMax - Rim - 5f;
            float width = x1 - x0;
            Label(new Rect(x0, r.y + Rim - 1f, width * 0.45f, 18f), title, titleStyle, Ivory, a, TextAnchor.MiddleLeft);
            Label(new Rect(x0 + width * 0.28f, r.y + Rim - 1f, width * 0.72f, 18f), actLabel, actStyle, invulnerable ? VioletHi : Gold, a, TextAnchor.MiddleRight);

            int total = 0;
            for (int i = 0; i < crystalsPerAct.Length; i++) total += crystalsPerAct[i];
            const float actGap = 18f, cellGap = 3f, h = 17f;
            float x = x0, y = r.y + Rim + 18f;
            float usable = width - actGap * (crystalsPerAct.Length - 1) - cellGap * (total - crystalsPerAct.Length);
            float cell = Mathf.Max(4f, usable / Mathf.Max(1, total));
            int frame = Mathf.FloorToInt(t * 9f);

            int index = 0; // 0 = dernier cristal a tomber
            for (int actIdx = crystalsPerAct.Length; actIdx >= 1; actIdx--)
            {
                int n = crystalsPerAct[actIdx - 1];
                for (int k = 0; k < n; k++, index++)
                {
                    DrawCell(new Rect(x, y, cell, h), white, index < crystalsLeft, actIdx == act, index == crystalsLeft - 1,
                        index >= crystalsLeft && index < crystalsBefore ? ghost01 : 0f, frame + index * 3, pulse, a);
                    x += cell + (k < n - 1 ? cellGap : 0f);
                }
                if (actIdx > 1)
                {
                    DrawStud(x + actGap * 0.5f, y + h * 0.5f, a);
                    x += actGap;
                }
            }
            GUI.color = prev;
        }

        /// <summary>Cadre de pierre commun au HUD, garni du velours violet de Morgana.</summary>
        internal static void DrawFrame(Rect r, Texture2D white, GUIStyle frameStyle, float a)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.35f * a);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 4f, r.width, r.height), white);
            GUI.color = new Color(1f, 1f, 1f, a);
            if (frameStyle != null) GUI.Box(r, GUIContent.none, frameStyle);
            Rect inner = new Rect(r.x + Rim, r.y + Rim, r.width - Rim * 2f, r.height - Rim * 2f);
            GUI.color = new Color(0.82f, 0.78f, 0.90f, a);
            GUI.DrawTextureWithTexCoords(inner, MorganaGothicBarPainter.VelvetTile, new Rect(0f, 0f, inner.width / 48f, inner.height / 48f), true);
            GUI.color = new Color(0f, 0f, 0f, 0.55f * a);
            GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, 2f), white);
        }

        private static void DrawCell(Rect c, Texture2D white, bool full, bool currentAct, bool next, float ghost, int frame, float pulse, float a)
        {
            // Logement creuse : ombre en haut, lumiere en bas
            Fill(new Rect(c.x - 1f, c.y - 1f, c.width + 2f, c.height + 2f), white, new Color(0.02f, 0.005f, 0.04f, a));
            Fill(new Rect(c.x - 1f, c.yMax, c.width + 2f, 1f), white, new Color(0.45f, 0.38f, 0.55f, 0.8f * a));
            Rect i = new Rect(c.x + 1f, c.y + 1f, c.width - 2f, c.height - 2f);

            if (!full)
            {
                Fill(i, white, new Color(0.085f, 0.040f, 0.130f, a));
                GUI.color = new Color(1f, 1f, 1f, 0.9f * a);
                GUI.DrawTexture(i, MorganaGothicBarPainter.CrackTex, ScaleMode.StretchToFill);
                if (ghost > 0f)
                {
                    float g = ghost * 4f;
                    Fill(new Rect(c.x - g, c.y - g, c.width + g * 2f, c.height + g * 2f), white, new Color(1f, 0.96f, 0.80f, ghost * a));
                }
                return;
            }

            // Energie animee, teintee ; l'acte en cours est plus vif, le prochain cristal a briser palpite
            Color tint = currentAct ? Color.Lerp(GameCatalog.Hex("#a63df5"), VioletHi, next ? 0.15f + 0.30f * pulse : 0.12f) : GameCatalog.Hex("#5b2496");
            GUI.color = WithA(tint, a);
            GUI.DrawTextureWithTexCoords(i, MorganaGothicBarPainter.EclipseFrame(frame), new Rect(0f, 0f, Mathf.Max(0.15f, i.width / 120f), 1f), true);
            // Facettes : reflet en haut, ombre en bas, aretes claires sur les cotes
            Fill(new Rect(i.x, i.y, i.width, 2f), white, WithA(Color.Lerp(VioletHi, Color.white, 0.4f), (currentAct ? 0.95f : 0.45f) * a));
            Fill(new Rect(i.x, i.yMax - 4f, i.width, 4f), white, new Color(Ink.r, Ink.g, Ink.b, 0.34f * a));
            Fill(new Rect(i.x, i.y, 1.5f, i.height), white, WithA(VioletHi, (currentAct ? 0.7f : 0.3f) * a));
            Fill(new Rect(i.xMax - 1.5f, i.y, 1.5f, i.height), white, new Color(Ink.r, Ink.g, Ink.b, 0.5f * a));
            if (next)
            {
                GUI.color = WithA(Gold, (0.45f + 0.45f * pulse) * a);
                Frame(new Rect(c.x - 1f, c.y - 1f, c.width + 2f, c.height + 2f), 1.5f, white);
            }
        }

        // Clou dore en losange entre deux actes
        private static void DrawStud(float cx, float cy, float a)
        {
            if (_stud == null) _stud = BuildStud();
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(cx - 8f, cy - 8f, 16f, 16f), _stud);
        }

        private static Texture2D BuildStud()
        {
            const int n = 11;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int d = Mathf.Abs(x - 5) + Mathf.Abs(y - 5);
                    Color c = d > 5 ? Color.clear
                        : d == 5 ? new Color(0.02f, 0.005f, 0.04f, 1f)
                        : d == 4 ? GameCatalog.Hex("#9c6f22")
                        : (y > 5 && x <= 5 ? GoldHi : Gold);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            return tex;
        }

        private static Color WithA(Color c, float a) => new Color(c.r, c.g, c.b, a);

        private static void Fill(Rect r, Texture2D white, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, white);
        }

        private static void Frame(Rect r, float t, Texture2D white)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), white);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), white);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), white);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), white);
        }

        private static void Label(Rect r, string text, GUIStyle style, Color col, float a, TextAnchor anchor)
        {
            if (style == null || string.IsNullOrEmpty(text)) return;
            TextAnchor prevAnchor = style.alignment;
            Color prevCol = style.normal.textColor;
            style.alignment = anchor;
            style.normal.textColor = Color.white;
            GUI.color = new Color(0f, 0f, 0f, 0.9f * a);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
            GUI.color = WithA(col, a);
            GUI.Label(r, text, style);
            style.alignment = prevAnchor;
            style.normal.textColor = prevCol;
        }
    }
}
