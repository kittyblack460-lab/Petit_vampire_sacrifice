using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Procedural campus ground detail props (flowerbeds, petals, puddles).</summary>
    internal static class EnvGroundDetailPropSprites
    {
        internal static Sprite CreateFlowerbed()
        {
            Texture2D tex = PixelDraw.CreateBlank(40, 22);
            DrawSoftOvalShadow(tex, 20f, 3.2f, 18.5f, 3.0f, 0.36f);

            Color stoneDark = PixelDraw.Hex("#282038");
            Color stoneMid = PixelDraw.Hex("#473b5e");
            Color stoneLit = PixelDraw.Hex("#736591");
            Color soil = PixelDraw.Hex("#1e1216");
            Color leafDark = PixelDraw.Hex("#14452f");
            Color leafLit = PixelDraw.Hex("#227550");
            Color rose = PixelDraw.Hex("#e11d48");
            Color roseLit = PixelDraw.Hex("#fb7185");
            Color lily = PixelDraw.Hex("#e2e8f0");
            Color lilyCore = PixelDraw.Hex("#bae6fd");

            // Carved stone border box
            PixelDraw.FillRect(tex, 3, 3, 34, 12, stoneMid);
            PixelDraw.FillRect(tex, 3, 3, 34, 2, stoneDark);
            PixelDraw.FillRect(tex, 3, 13, 34, 2, stoneLit);
            for (int x = 9; x < 36; x += 8)
                PixelDraw.FillRect(tex, x, 3, 1, 12, stoneDark);

            // Rich dark soil bed
            PixelDraw.FillRect(tex, 5, 6, 30, 8, soil);

            // Lush leaf clusters rising out of flowerbed
            for (int x = 7; x <= 32; x += 4)
            {
                FillDitherEllipse(tex, x, 12.5f + ((x / 4) % 2), 3.6f, 3.5f, leafLit, leafDark, PixelDraw.Hex("#34996b"), x);
            }

            // Crimson roses & pale moon-lilies
            int[] roseXs = { 8, 15, 22, 29, 12, 26 };
            int[] roseYs = { 13, 15, 13, 15, 10, 11 };
            for (int i = 0; i < roseXs.Length; i++)
            {
                PixelDraw.FillRect(tex, roseXs[i], roseYs[i], 3, 3, rose);
                PixelDraw.SetPx(tex, roseXs[i] + 1, roseYs[i] + 2, roseLit);
            }
            int[] lilyXs = { 11, 19, 32, 24 };
            int[] lilyYs = { 15, 12, 12, 16 };
            for (int i = 0; i < lilyXs.Length; i++)
            {
                PixelDraw.FillRect(tex, lilyXs[i], lilyYs[i], 2, 2, lily);
                PixelDraw.SetPx(tex, lilyXs[i], lilyYs[i] + 1, lilyCore);
            }

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);
            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.12f));
        }


        internal static Sprite CreateGroundPetals()
        {
            Texture2D tex = PixelDraw.CreateBlank(32, 24);
            Color dark = PixelDraw.Hex("#9f1239");
            Color mid = PixelDraw.Hex("#e11d48");
            Color light = PixelDraw.Hex("#fda4af");
            Color pale = PixelDraw.Hex("#ffe4e6");

            // Delicate scattered sakura petal cluster (no harsh outline)
            for (int i = 0; i < 22; i++)
            {
                float a = PixelDraw.Hash01(i, 1, 911) * Mathf.PI * 2f;
                float r = Mathf.Sqrt(PixelDraw.Hash01(i, 2, 911)) * 12f;
                int px = Mathf.RoundToInt(16f + Mathf.Cos(a) * r);
                int py = Mathf.RoundToInt(12f + Mathf.Sin(a) * r * 0.72f);

                Color c1 = (i % 3 == 0) ? dark : mid;
                Color c2 = (i % 4 == 0) ? pale : light;
                PixelDraw.BlendPx(tex, px, py - 1, new Color(0.05f, 0.01f, 0.06f, 0.25f));
                PixelDraw.SetPx(tex, px, py, c1);
                PixelDraw.SetPx(tex, px + 1, py, c2);
                if (i % 2 == 0) PixelDraw.SetPx(tex, px, py + 1, c2);
            }

            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

        internal static Sprite CreateGroundPuddle()
        {
            Texture2D tex = PixelDraw.CreateBlank(36, 22);
            Color damp = new Color(0.06f, 0.08f, 0.16f, 0.35f);
            Color waterDeep = new Color(0.09f, 0.14f, 0.28f, 0.78f);
            Color waterMid = new Color(0.16f, 0.24f, 0.42f, 0.84f);
            Color reflect = new Color(0.60f, 0.76f, 0.96f, 0.55f);
            Color glint = new Color(0.95f, 0.98f, 1f, 0.85f);

            // Organic puddle silhouette (two overlapping ovals)
            PixelDraw.FillEllipse(tex, 17f, 11f, 15.5f, 7.8f, damp, true);
            PixelDraw.FillEllipse(tex, 24f, 10f, 9.5f, 5.8f, damp, true);

            PixelDraw.FillEllipse(tex, 16.5f, 11f, 13.5f, 6.4f, waterDeep, true);
            PixelDraw.FillEllipse(tex, 23.5f, 10f, 7.8f, 4.6f, waterDeep, true);

            PixelDraw.FillEllipse(tex, 15.5f, 11.5f, 10.5f, 4.5f, waterMid, true);

            // Subtle moonlit sky reflection streaks & starlight glint
            PixelDraw.FillRectBlend(tex, 9, 13, 8, 1, reflect);
            PixelDraw.FillRectBlend(tex, 11, 12, 10, 1, reflect);
            PixelDraw.FillRectBlend(tex, 20, 10, 6, 1, reflect);
            PixelDraw.SetPx(tex, 13, 13, glint);
            PixelDraw.SetPx(tex, 14, 13, glint);
            PixelDraw.SetPx(tex, 23, 11, glint);

            return PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.5f));
        }

    }
}
