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
    }
}
