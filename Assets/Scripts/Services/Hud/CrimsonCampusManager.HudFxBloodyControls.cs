using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Rendu du hoover sanglant : halo arteriel, cadre ensanglante 9-slice, reflet glissant, bords pulsants
        private void DrawBloodyHoverOverlay(Rect r, float hoverT, bool intense = false)
        {
            if (hoverT <= 0.01f) return;

            float e = EaseOutCubic(hoverT);
            float pulse = 0.80f + 0.20f * Mathf.Sin(Time.unscaledTime * 8f);
            Color prev = GUI.color;

            // 1. Halo externe rouge sang
            float glowPad = intense ? 5f : 3.5f;
            GUI.color = new Color(0.85f, 0.04f, 0.14f, (intense ? 0.34f : 0.24f) * e * pulse);
            GUI.DrawTexture(new Rect(r.x - glowPad, r.y - glowPad, r.width + glowPad * 2f, r.height + glowPad * 2f), _whiteTex);

            // 2. Cadre 9-slice ensanglante avec coulees
            if (_hoverBloodStyle != null)
            {
                GUI.color = new Color(1f, 0.92f, 0.94f, (intense ? 0.96f : 0.86f) * e);
                GUI.Box(r, GUIContent.none, _hoverBloodStyle);
            }
            else
            {
                GUI.color = new Color(0.94f, 0.11f, 0.26f, 0.85f * e);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), _whiteTex);
                GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), _whiteTex);
            }

            // 3. Reflet liquide cramoisi qui balaye le bouton
            float sweep = Mathf.Repeat(Time.unscaledTime * 1.35f, 1.8f);
            if (sweep < 1f && r.width > 20f)
            {
                float sw = Mathf.Clamp(r.width * 0.28f, 10f, 36f);
                float sx = Mathf.Lerp(r.x - sw, r.xMax, sweep);
                float clipX0 = Mathf.Max(r.x + 2f, sx);
                float clipX1 = Mathf.Min(r.xMax - 2f, sx + sw);
                if (clipX1 > clipX0)
                {
                    GUI.color = new Color(1f, 0.45f, 0.55f, 0.16f * e * Mathf.Sin(sweep * Mathf.PI));
                    GUI.DrawTexture(new Rect(clipX0, r.y + 2f, clipX1 - clipX0, r.height - 4f), _whiteTex);
                }
            }

            // 4. Trait lumineux rouge vif sur la bordure superieure
            GUI.color = new Color(1f, 0.30f, 0.42f, 0.72f * e * pulse);
            GUI.DrawTexture(new Rect(r.x + 3f, r.y + 1f, r.width - 6f, 1.5f), _whiteTex);

            GUI.color = prev;
        }

        private bool DrawBloodyButton(string id, Rect r, string label, GUIStyle style, bool enabled = true)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = prevEn && enabled;

            float hov = TrackHudHover(id, r, prevEn && enabled);
            Rect animR = ApplyHoverTransform(r, hov, 1.5f, 1.5f);

            bool clicked = GUI.Button(animR, label, style);
            DrawBloodyHoverOverlay(animR, hov, false);

            if (clicked)
                SpawnHudBloodBurst(animR, 6);

            GUI.enabled = prevEn;
            return clicked;
        }

        private bool DrawBloodyLayoutButton(string id, string label, GUIStyle style, bool enabled, params GUILayoutOption[] options)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = prevEn && enabled;

            bool clicked = GUILayout.Button(label, style, options);
            Rect lastR = GUILayoutUtility.GetLastRect();
            float hov = TrackHudHover(id, lastR, prevEn && enabled);
            DrawBloodyHoverOverlay(lastR, hov, false);

            if (clicked && Event.current != null)
            {
                Vector2 uiPos = GuiLocalToUiPoint(new Vector2(lastR.x, lastR.y));
                SpawnHudBloodBurst(new Rect(uiPos.x, uiPos.y, lastR.width, lastR.height), 7);
            }

            GUI.enabled = prevEn;
            return clicked;
        }

        // Survol propre sans gouttes ni cadre sanglant (pour onglets, cartes et boutons dores / neutres)
        private void DrawCleanHoverOverlay(Rect r, float hoverT, Color accent)
        {
            if (hoverT <= 0.01f || r.width <= 4f || r.height <= 4f) return;

            float e = EaseOutCubic(hoverT);
            float pulse = 0.84f + 0.16f * Mathf.Sin(Time.unscaledTime * 6.5f);
            Color prev = GUI.color;

            // Halo externe doux
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.18f * e * pulse);
            GUI.DrawTexture(new Rect(r.x - 2.5f, r.y - 2.5f, r.width + 5f, r.height + 5f), _whiteTex);

            // Lavis interieur discret
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.09f * e);
            GUI.DrawTexture(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), _whiteTex);

            // Bordure nette
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.84f * e * pulse);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, 1.5f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), _whiteTex);

            // Fin reflet lumineux sur le bord superieur
            GUI.color = Color.Lerp(accent, Color.white, 0.45f) * new Color(1f, 1f, 1f, 0.58f * e);
            GUI.DrawTexture(new Rect(r.x + 3f, r.y + 1f, Mathf.Max(1f, r.width - 6f), 1f), _whiteTex);

            GUI.color = prev;
        }

        private bool DrawCleanButton(string id, Rect r, string label, GUIStyle style, Color hoverAccent, bool enabled = true)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = prevEn && enabled;

            float hov = TrackHudHover(id, r, prevEn && enabled, false);
            Rect animR = ApplyHoverTransform(r, hov, 1f, 1f);

            bool clicked = GUI.Button(animR, label, style);
            DrawCleanHoverOverlay(animR, hov, hoverAccent);

            GUI.enabled = prevEn;
            return clicked;
        }

        private bool DrawCleanLayoutButton(string id, string label, GUIStyle style, Color hoverAccent, bool enabled, params GUILayoutOption[] options)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = prevEn && enabled;

            bool clicked = GUILayout.Button(label, style, options);
            Rect lastR = GUILayoutUtility.GetLastRect();
            float hov = TrackHudHover(id, lastR, prevEn && enabled, false);
            DrawCleanHoverOverlay(lastR, hov, hoverAccent);

            GUI.enabled = prevEn;
            return clicked;
        }
    }
}
