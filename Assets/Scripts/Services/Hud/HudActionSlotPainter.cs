using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Draws a gothic action slot (dock). Hover helpers are injected by the manager.</summary>
    public sealed class HudActionSlotPainter
    {
        private readonly Func<string, Rect, bool, float> _trackHover;
        private readonly Func<Rect, float, float, float, Rect> _applyHover;
        private readonly Action<Rect, float, bool> _hoverOverlay;

        public HudActionSlotPainter(Func<string, Rect, bool, float> trackHover, Func<Rect, float, float, float, Rect> applyHover, Action<Rect, float, bool> hoverOverlay)
        {
            _trackHover = trackHover;
            _applyHover = applyHover;
            _hoverOverlay = hoverOverlay;
        }

        public bool Draw(string id, Rect baseR, string iconKey, string keyHint, bool ready, float cdLeft, float cdMax, string topBadge, Color tint, float recoilT, float readyFlashT,
            GUIStyle btnStyle, GUIStyle keyStyle, GUIStyle centerBoldStyle, Texture2D slotTex, Texture2D whiteTex)
        {
            bool prevEn = GUI.enabled;
            GUI.enabled = prevEn && ready;

            float hov = _trackHover(id, baseR, prevEn && ready);
            float recoilY = Mathf.Sin(Mathf.Clamp01(recoilT) * Mathf.PI) * 5f;
            Rect r = _applyHover(baseR, hov, 3.5f, 2.5f);
            r.y += recoilY;

            bool clicked = GUI.Button(r, GUIContent.none, btnStyle);

            GUI.color = ready ? tint : new Color(0.45f, 0.38f, 0.45f, 0.85f);
            if (slotTex != null) GUI.DrawTexture(r, slotTex);
            float iconGrow = hov * 4f + Mathf.Sin(Mathf.Clamp01(readyFlashT) * Mathf.PI) * 3f;
            GUI.DrawTexture(new Rect(r.x + 12f - iconGrow * 0.5f, r.y + 8f - iconGrow * 0.5f, 32f + iconGrow, 32f + iconGrow), PixelSpriteFactory.GetUiIcon(iconKey));
            GUI.color = Color.white;

            if (readyFlashT > 0.02f)
            {
                float fp = Mathf.Clamp01(readyFlashT);
                float pad = (1f - fp) * 7f;
                GUI.color = new Color(1f, 0.25f, 0.38f, fp * 0.55f);
                GUI.DrawTexture(new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f), whiteTex);
                GUI.color = Color.white;
            }

            _hoverOverlay(r, hov, true);

            if (cdLeft > 0.01f && cdMax > 0.01f)
            {
                float ratio = Mathf.Clamp01(cdLeft / cdMax);
                float h = (r.height - 8f) * ratio;
                GUI.color = new Color(0.04f, 0.01f, 0.05f, 0.72f);
                GUI.DrawTexture(new Rect(r.x + 4f, r.yMax - 4f - h, r.width - 8f, h), whiteTex);
                GUI.color = GameCatalog.Hex("#ff8095");
                GUI.Label(new Rect(r.x, r.y + 14f, r.width, 22f), cdLeft.ToString("0.0"), centerBoldStyle);
                GUI.color = Color.white;
            }

            GUI.color = hov > 0.1f ? GameCatalog.Hex("#ff8095") : Color.white;
            GUI.Label(new Rect(r.x, r.yMax - 16f, r.width, 15f), keyHint, keyStyle);
            GUI.color = Color.white;

            if (!string.IsNullOrEmpty(topBadge))
            {
                float floatY = Mathf.Sin(Time.unscaledTime * 5f) * 1.6f - hov * 3f;
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(r.x - 14f, r.y - 17f + floatY, r.width + 28f, 15f), topBadge, keyStyle);
                GUI.color = Color.white;
            }

            GUI.enabled = prevEn;
            return clicked;
        }
    }
}
