using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural gothic pixel-art sarcophagus (coffin) texture for the landing menu.
    /// Shared by both runtime OnGUI and the headless GIF recorder.
    /// </summary>
    public static class LandingSarcophagusArt
    {
        private static Texture2D _cachedTex;

        public static Texture2D GetSarcophagusTexture()
        {
            Texture2D art = LandingArtCatalog.CoffinPanel;
            if (art != null) return art;
            if (_cachedTex != null) return _cachedTex;

            const int w = 168;
            const int h = 256;
            Texture2D tex = PixelSpriteFactory.CreateBlankTex(w, h);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = CatalogColors.Hex("#09040e");
            Color stoneOuter = CatalogColors.Hex("#261c30");
            Color stoneHi = CatalogColors.Hex("#473558");
            Color stoneDark = CatalogColors.Hex("#16101d");
            Color goldTrim = CatalogColors.Hex("#c99b3b");
            Color goldHi = CatalogColors.Hex("#f2d079");
            Color goldDark = CatalogColors.Hex("#785518");
            Color innerVelvet = CatalogColors.Hex("#140818");
            Color innerVelvetShade = CatalogColors.Hex("#0c0410");
            Color crimsonAccent = CatalogColors.Hex("#8f112a");

            float cx = (w - 1) * 0.5f;

            // Classic gothic coffin/sarcophagus profile:
            // y=0 is bottom (narrow base), y=h-1 is top (narrow crown), widest shoulder at ~72% height (28% from top)
            float shoulderY = h * 0.72f;
            float topHalfW = w * 0.25f;
            float shoulderHalfW = w * 0.47f;
            float botHalfW = w * 0.22f;

            for (int y = 0; y < h; y++)
            {
                float halfW;
                if (y >= shoulderY)
                {
                    float t = (y - shoulderY) / (h - 1f - shoulderY);
                    halfW = Mathf.Lerp(shoulderHalfW, topHalfW, t);
                }
                else
                {
                    float t = y / shoulderY;
                    halfW = Mathf.Lerp(botHalfW, shoulderHalfW, t);
                }

                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float adx = Mathf.Abs(dx);

                    // Outside coffin silhouette
                    if (adx > halfW || y < 3 || y > h - 4)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    // Distance inward from silhouette edge (approximate perpendicular bevel)
                    float edgeDistX = halfW - adx;
                    float edgeDistY = Mathf.Min(y - 3, (h - 4) - y);
                    float edge = Mathf.Min(edgeDistX, edgeDistY);

                    if (edge < 2.2f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (edge < 4.5f)
                    {
                        // Outer carved stone bevel (top-left lit, bottom-right shaded)
                        bool lit = dx < 0f || y > shoulderY;
                        tex.SetPixel(x, y, lit ? stoneHi : stoneDark);
                    }
                    else if (edge < 10.5f)
                    {
                        // Main dark gothic stone sarcophagus rim with subtle masonry texture
                        int grain = ((x * 13 + y * 29) & 15);
                        Color c = stoneOuter;
                        if (grain == 0) c = stoneHi;
                        else if (grain == 1 || grain == 2) c = stoneDark;
                        tex.SetPixel(x, y, c);
                    }
                    else if (edge < 13.0f)
                    {
                        // Ornate gold inner molding
                        bool lit = dx < 0f || y > shoulderY;
                        tex.SetPixel(x, y, lit ? goldHi : goldTrim);
                    }
                    else if (edge < 15.0f)
                    {
                        tex.SetPixel(x, y, goldDark);
                    }
                    else if (edge < 17.5f)
                    {
                        // Crimson velvet inset rim
                        tex.SetPixel(x, y, crimsonAccent);
                    }
                    else
                    {
                        // Deep recessed sarcophagus interior with subtle vertical gothic paneling
                        bool rib = (Mathf.RoundToInt(adx) % 14 == 0);
                        Color bg = rib ? innerVelvetShade : innerVelvet;
                        // Subtle shadow under top & side bevels
                        if (edge < 23f) bg = Color.Lerp(bg, outline, 0.35f);
                        tex.SetPixel(x, y, bg);
                    }
                }
            }

            // Carved gothic cross / crest ornament near top crown of sarcophagus
            int crossCx = w / 2;
            int crossCy = h - 30;
            DrawCrossOrnament(tex, crossCx, crossCy, goldTrim, goldHi, crimsonAccent);

            // Small decorative diamond stud near bottom taper
            int botCy = 24;
            for (int dy = -6; dy <= 6; dy++)
            {
                int span = 6 - Mathf.Abs(dy);
                for (int dx = -span; dx <= span; dx++)
                {
                    Color c = (Mathf.Abs(dx) + Mathf.Abs(dy) >= 5) ? goldDark : (Mathf.Abs(dx) + Mathf.Abs(dy) <= 2 ? crimsonAccent : goldHi);
                    tex.SetPixel(crossCx + dx, botCy + dy, c);
                }
            }

            // Gold rivets at shoulder corners
            int shY = Mathf.RoundToInt(shoulderY);
            DrawRivet(tex, Mathf.RoundToInt(cx - shoulderHalfW + 7f), shY, goldHi, goldDark);
            DrawRivet(tex, Mathf.RoundToInt(cx + shoulderHalfW - 7f), shY, goldHi, goldDark);

            tex.Apply();
            _cachedTex = tex;
            return _cachedTex;
        }

        private static void DrawCrossOrnament(Texture2D tex, int cx, int cy, Color gold, Color hi, Color ruby)
        {
            // Vertical bar
            for (int dy = -12; dy <= 10; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    Color c = (dx == 0 && dy > -10 && dy < 8) ? hi : gold;
                    tex.SetPixel(cx + dx, cy + dy, c);
                }
            }
            // Horizontal bar
            for (int dy = 1; dy <= 5; dy++)
            {
                for (int dx = -10; dx <= 10; dx++)
                {
                    Color c = (dy == 3 && Mathf.Abs(dx) < 8) ? hi : gold;
                    tex.SetPixel(cx + dx, cy + dy, c);
                }
            }
            // Ruby center jewel
            for (int dy = 1; dy <= 5; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy - 3) <= 2)
                        tex.SetPixel(cx + dx, cy + dy, ruby);
                }
            }
        }

        private static void DrawRivet(Texture2D tex, int cx, int cy, Color hi, Color dark)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (dx * dx + dy * dy <= 4)
                        tex.SetPixel(cx + dx, cy + dy, (dx <= 0 && dy >= 0) ? hi : dark);
                }
            }
        }
    }
}
