using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool _sarcChromeLoaded;
        private Texture2D _sarcVelvetTex;
        private Texture2D _sarcTopCrestTex;
        private Texture2D _sarcCrossTex;
        private Texture2D _sarcCornerSkullTex;
        private Texture2D _sarcBotGemTex;

        private void EnsureSarcophagusChromeLoaded()
        {
            if (_sarcChromeLoaded) return;
            _sarcChromeLoaded = true;

            _sarcVelvetTex = PixelSpriteFactory.GetUiTexture("sarc_velvet_tile");
            if (_sarcVelvetTex != null)
            {
                _sarcVelvetTex.wrapMode = TextureWrapMode.Repeat;
                _sarcVelvetTex.filterMode = FilterMode.Point;
            }

            _sarcTopCrestTex = PixelSpriteFactory.GetUiTexture("sarc_top_crest");
            _sarcCrossTex = PixelSpriteFactory.GetUiTexture("sarc_cross");
            _sarcCornerSkullTex = PixelSpriteFactory.GetUiTexture("sarc_corner_skull");
            _sarcBotGemTex = PixelSpriteFactory.GetUiTexture("sarc_bot_gem");
        }

        private void DrawSarcophagusPanel(
            Rect r,
            bool showTopCrest = true,
            bool showCornerSkulls = true,
            bool showBotGem = true,
            bool showCross = false,
            float velvetDarkenAlpha = 0.34f)
        {
            EnsureSarcophagusChromeLoaded();

            Color baseColor = GUI.color;
            float baseAlpha = baseColor.a;

            // 1. Carved 9-slice gothic coffin iron/wood outer frame
            if (_panelStyle != null)
                GUI.Box(r, GUIContent.none, _panelStyle);

            // 2. Recessed diamond-tufted crimson velvet interior
            const float inset = 10f;
            float innerW = Mathf.Max(4f, r.width - inset * 2f);
            float innerH = Mathf.Max(4f, r.height - inset * 2f);
            Rect inner = new Rect(r.x + inset, r.y + inset, innerW, innerH);

            if (_sarcVelvetTex != null && innerW > 4f && innerH > 4f)
            {
                GUI.color = baseColor;
                Rect uv = new Rect(0f, 0f, inner.width / 48f, inner.height / 48f);
                GUI.DrawTextureWithTexCoords(inner, _sarcVelvetTex, uv);
            }

            if (_whiteTex != null && innerW > 4f && innerH > 4f)
            {
                // Subtle dark readability wash so labels, stats, and sliders stay crisp
                if (velvetDarkenAlpha > 0f)
                {
                    GUI.color = new Color(0.04f, 0.01f, 0.02f, Mathf.Clamp01(velvetDarkenAlpha) * baseAlpha);
                    GUI.DrawTexture(inner, _whiteTex);
                }

                // 1px inner iron bevel framing the recessed velvet
                GUI.color = new Color(0.45f, 0.42f, 0.48f, 0.32f * baseAlpha);
                GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(inner.x, inner.yMax - 1f, inner.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(inner.x, inner.y, 1f, inner.height), _whiteTex);
                GUI.DrawTexture(new Rect(inner.xMax - 1f, inner.y, 1f, inner.height), _whiteTex);
            }

            // 3. Carved corner skull rivets (mirrored horizontally on right side)
            if (showCornerSkulls && _sarcCornerSkullTex != null && r.width >= 180f && r.height >= 120f)
            {
                const float sw = 20f;
                const float sh = 19f;
                Rect mirrorUv = new Rect(1f, 0f, -1f, 1f);

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(r.x + 5f, r.y + 5f, sw, sh), _sarcCornerSkullTex, ScaleMode.StretchToFill);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - 5f - sw, r.y + 5f, sw, sh), _sarcCornerSkullTex, mirrorUv);
                GUI.DrawTexture(new Rect(r.x + 5f, r.yMax - 5f - sh, sw, sh), _sarcCornerSkullTex, ScaleMode.StretchToFill);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - 5f - sw, r.yMax - 5f - sh, sw, sh), _sarcCornerSkullTex, mirrorUv);
            }

            // 4. Winged skull crown perched across the top border
            if (showTopCrest && _sarcTopCrestTex != null && r.width >= 140f && r.height >= 90f)
            {
                float cw = Mathf.Min(96f, r.width * 0.42f);
                float ch = cw * (28f / 96f);
                float cx = r.x + (r.width - cw) * 0.5f;
                float cy = Mathf.Max(0f, r.y - ch * 0.46f);

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(cx, cy, cw, ch), _sarcTopCrestTex, ScaleMode.StretchToFill);
            }

            // 5. Bottom crimson diamond stud centered on bottom border
            if (showBotGem && _sarcBotGemTex != null && r.width >= 100f && r.height >= 80f)
            {
                const float gw = 30f;
                const float gh = 20f;
                float gx = r.x + (r.width - gw) * 0.5f;
                float gy = Mathf.Min(UiH - gh, r.yMax - gh * 0.52f);

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(gx, gy, gw, gh), _sarcBotGemTex, ScaleMode.ScaleToFit);
            }

            // 6. Optional ornate gothic iron-and-ruby cross near the top
            if (showCross && _sarcCrossTex != null && r.width >= 120f && r.height >= 100f)
            {
                const float xw = 26f;
                const float xh = 28f;
                float xx = r.x + (r.width - xw) * 0.5f;
                float xy = r.y + 12f;

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(xx, xy, xw, xh), _sarcCrossTex, ScaleMode.ScaleToFit);
            }

            GUI.color = baseColor;
        }

        private void DrawSarcophagusDivider(Rect r, bool withRubyDiamond = true)
        {
            if (_whiteTex == null || r.width <= 2f) return;

            Color prev = GUI.color;
            float a = prev.a;
            float midY = Mathf.Round(r.center.y);

            Color hi = GameCatalog.Hex("#76787f");
            hi.a = 0.85f * a;
            GUI.color = hi;
            GUI.DrawTexture(new Rect(r.x, midY - 1f, r.width, 1f), _whiteTex);

            Color lo = GameCatalog.Hex("#2c2a34");
            lo.a = 0.92f * a;
            GUI.color = lo;
            GUI.DrawTexture(new Rect(r.x, midY, r.width, 1f), _whiteTex);

            if (withRubyDiamond && r.width >= 60f)
            {
                float cx = Mathf.Round(r.center.x);
                float cy = midY;

                // Dark outline around centered pixel-crisp diamond
                Color outline = GameCatalog.Hex("#1a070f");
                outline.a = 0.96f * a;
                GUI.color = outline;
                GUI.DrawTexture(new Rect(cx - 1f, cy - 4f, 2f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 2f, cy - 3f, 4f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 3f, cy - 2f, 6f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 4f, cy - 1f, 8f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 3f, cy + 1f, 6f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 2f, cy + 2f, 4f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f, cy + 3f, 2f, 1f), _whiteTex);

                // Stepped 6x6 ruby core
                Color ruby = GameCatalog.Hex("#b8102d");
                ruby.a = a;
                GUI.color = ruby;
                GUI.DrawTexture(new Rect(cx - 1f, cy - 3f, 2f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 3f, cy - 1f, 6f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 2f, cy + 1f, 4f, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f, cy + 2f, 2f, 1f), _whiteTex);

                // 2x2 gold-ivory center glint
                Color glint = GameCatalog.Hex("#f2cc72");
                glint.a = a;
                GUI.color = glint;
                GUI.DrawTexture(new Rect(cx - 1f, cy - 1f, 2f, 2f), _whiteTex);
            }

            GUI.color = prev;
        }

        private void DrawLandingStyleFocusGlow(Rect r, Color glowColor, float intensity = 1f)
        {
            if (_whiteTex == null || r.width <= 6f || r.height <= 6f || intensity <= 0.001f) return;

            Color prev = GUI.color;
            float baseAlpha = prev.a;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.4f);
            float a = Mathf.Clamp01((0.18f + 0.14f * pulse) * intensity) * baseAlpha;

            // Subtle outer 1px crisp rim
            GUI.color = new Color(glowColor.r, glowColor.g, glowColor.b, a * 0.55f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y + 1f, 1f, r.height - 2f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 1f, r.y + 1f, 1f, r.height - 2f), _whiteTex);

            // Pulsing beveled inner frame inset by 2.5px
            const float pad = 2.5f;
            const float t = 1.75f;
            float innerW = r.width - pad * 2f;
            float innerH = r.height - pad * 2f;
            if (innerW > t * 2f && innerH > t * 2f)
            {
                GUI.color = new Color(glowColor.r, glowColor.g, glowColor.b, a);
                GUI.DrawTexture(new Rect(r.x + pad, r.y + pad, innerW, t), _whiteTex);
                GUI.DrawTexture(new Rect(r.x + pad, r.yMax - pad - t, innerW, t), _whiteTex);
                GUI.DrawTexture(new Rect(r.x + pad, r.y + pad + t, t, innerH - t * 2f), _whiteTex);
                GUI.DrawTexture(new Rect(r.xMax - pad - t, r.y + pad + t, t, innerH - t * 2f), _whiteTex);
            }

            GUI.color = prev;
        }

        private void DrawShadowedLabel(Rect r, string text, GUIStyle style, Color textCol, float shadowAlpha = 0.85f)
        {
            if (string.IsNullOrEmpty(text) || style == null) return;

            Color prevGui = GUI.color;
            Color prevStyleCol = style.normal.textColor;
            style.normal.textColor = Color.white;
            try
            {
                float sa = Mathf.Clamp01(shadowAlpha) * prevGui.a;
                if (sa > 0.005f)
                {
                    GUI.color = new Color(0.035f, 0.015f, 0.055f, sa);
                    GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
                }

                GUI.color = new Color(textCol.r, textCol.g, textCol.b, textCol.a * prevGui.a);
                GUI.Label(r, text, style);
            }
            finally
            {
                style.normal.textColor = prevStyleCol;
                GUI.color = prevGui;
            }
        }

        private void DrawSarcophagusDrawerFrame(Rect r)
        {
            EnsureSarcophagusChromeLoaded();

            Color baseColor = GUI.color;
            float baseAlpha = baseColor.a;

            // 1. Carved 9-slice gothic stone/iron outer frame
            if (_panelStyle != null)
                GUI.Box(r, GUIContent.none, _panelStyle);

            // 2. Recessed diamond-tufted crimson velvet interior (richer crimson visibility)
            const float inset = 10f;
            float innerW = Mathf.Max(4f, r.width - inset * 2f);
            float innerH = Mathf.Max(4f, r.height - inset * 2f);
            Rect inner = new Rect(r.x + inset, r.y + inset, innerW, innerH);

            if (_sarcVelvetTex != null && innerW > 4f && innerH > 4f)
            {
                GUI.color = baseColor;
                Rect uv = new Rect(0f, 0f, inner.width / 48f, inner.height / 48f);
                GUI.DrawTextureWithTexCoords(inner, _sarcVelvetTex, uv);
            }

            if (_whiteTex != null && innerW > 4f && innerH > 4f)
            {
                // Lighter dark wash (0.24) keeps the diamond-tufted crimson velvet vivid
                GUI.color = new Color(0.04f, 0.01f, 0.02f, 0.24f * baseAlpha);
                GUI.DrawTexture(inner, _whiteTex);

                // Subtle 2-step top and bottom vignette washes
                float outerBand = Mathf.Min(28f, inner.height * 0.10f);
                float innerBand = Mathf.Min(12f, inner.height * 0.045f);
                GUI.color = new Color(0.03f, 0.008f, 0.02f, 0.14f * baseAlpha);
                GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, outerBand), _whiteTex);
                GUI.DrawTexture(new Rect(inner.x, inner.yMax - outerBand, inner.width, outerBand), _whiteTex);
                GUI.color = new Color(0.02f, 0.005f, 0.015f, 0.18f * baseAlpha);
                GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, innerBand), _whiteTex);
                GUI.DrawTexture(new Rect(inner.x, inner.yMax - innerBand, inner.width, innerBand), _whiteTex);

                // 1px inner silver-iron bevel
                Color bevelHi = GameCatalog.Hex("#80828b");
                bevelHi.a = 0.42f * baseAlpha;
                GUI.color = bevelHi;
                GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(inner.x, inner.y, 1f, inner.height), _whiteTex);

                Color bevelLo = GameCatalog.Hex("#2a2832");
                bevelLo.a = 0.55f * baseAlpha;
                GUI.color = bevelLo;
                GUI.DrawTexture(new Rect(inner.x, inner.yMax - 1f, inner.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(inner.xMax - 1f, inner.y, 1f, inner.height), _whiteTex);
            }

            // 3. Compact corner skull rivets seated cleanly inside the stone outer molding
            if (_sarcCornerSkullTex != null && r.width >= 160f && r.height >= 120f)
            {
                const float sw = 15f;
                const float sh = 14f;
                Rect mirrorUv = new Rect(1f, 0f, -1f, 1f);

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, sw, sh), _sarcCornerSkullTex, ScaleMode.StretchToFill);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - 2f - sw, r.y + 2f, sw, sh), _sarcCornerSkullTex, mirrorUv);
                GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 2f - sh, sw, sh), _sarcCornerSkullTex, ScaleMode.StretchToFill);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax - 2f - sw, r.yMax - 2f - sh, sw, sh), _sarcCornerSkullTex, mirrorUv);
            }

            // 4. Winged skull crest centered across the top border
            if (_sarcTopCrestTex != null && r.width >= 140f && r.height >= 90f)
            {
                float cw = Mathf.Min(92f, r.width * 0.38f);
                float ch = cw * (28f / 96f);
                float cx = r.x + (r.width - cw) * 0.5f;
                float cy = Mathf.Max(0f, r.y - ch * 0.46f);

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(cx, cy, cw, ch), _sarcTopCrestTex, ScaleMode.StretchToFill);
            }

            // 5. Small ornate ruby cross centered right below the crest in the top header molding
            if (_sarcCrossTex != null && r.width >= 120f && r.height >= 100f)
            {
                const float xw = 16f;
                const float xh = 17f;
                float xx = r.x + (r.width - xw) * 0.5f;
                float xy = r.y + 5f;

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(xx, xy, xw, xh), _sarcCrossTex, ScaleMode.ScaleToFit);
            }

            // 6. Bottom crimson diamond stud centered on bottom border
            if (_sarcBotGemTex != null && r.width >= 100f && r.height >= 80f)
            {
                const float gw = 30f;
                const float gh = 20f;
                float gx = r.x + (r.width - gw) * 0.5f;
                float gy = Mathf.Min(UiH - gh, r.yMax - gh * 0.52f);

                GUI.color = baseColor;
                GUI.DrawTexture(new Rect(gx, gy, gw, gh), _sarcBotGemTex, ScaleMode.ScaleToFit);
            }

            GUI.color = baseColor;
        }
    }
}
