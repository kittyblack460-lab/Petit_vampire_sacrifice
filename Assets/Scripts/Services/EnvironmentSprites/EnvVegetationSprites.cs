using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;
using static CrimsonCampus.EnvTreeCanopyRenderer;

namespace CrimsonCampus
{
    /// <summary>Trees and bushes.</summary>
    internal static class EnvVegetationSprites
    {
        // =====================================================================
        // 8. SIX DISTINCT TREE VARIETIES (48x58, ppu=18, pivot 0.5, 0.12)
        // =====================================================================
        public static Sprite GetTreeSprite(int treeStyle)
        {
            int style = Mod(treeStyle, 6);
            string key = "env_tree_" + style;
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(48, 58);

            // Soft oval ground shadow (kept cleanly below minY=7 for outline)
            DrawSoftOvalShadow(tex, 24f, 5.5f, style == 2 ? 12f : 18f, 4.2f, 0.42f);

            Color barkDark = PixelDraw.Hex("#241114");
            Color barkMid = PixelDraw.Hex("#3d1f24");
            Color barkLit = PixelDraw.Hex("#5c3438");

            switch (style)
            {
                case 0: // Grand Crimson Sakura
                    DrawTreeTrunk(tex, 24, 7, 19, 8, barkDark, barkMid, barkLit, true);
                    EnvTreeCanopyRenderer.DrawSakuraCanopy(tex, false);
                    break;
                case 1: // Weeping Crimson Sakura
                    DrawTreeTrunk(tex, 24, 7, 21, 7, barkDark, barkMid, barkLit, true);
                    EnvTreeCanopyRenderer.DrawSakuraCanopy(tex, true);
                    break;
                case 2: // Tall Gothic Cypress
                    DrawTreeTrunk(tex, 24, 7, 11, 5, barkDark, barkMid, barkLit, false);
                    EnvTreeCanopyRenderer.DrawCypressCanopy(tex);
                    break;
                case 3: // Ancient Nocturnal Pine
                    DrawTreeTrunk(tex, 24, 7, 14, 7, barkDark, barkMid, barkLit, true);
                    EnvTreeCanopyRenderer.DrawNocturnalPineCanopy(tex);
                    break;
                case 4: // Blood-Autumn Maple
                    DrawTreeTrunk(tex, 24, 7, 18, 7, PixelDraw.Hex("#26120f"), PixelDraw.Hex("#47241a"), PixelDraw.Hex("#6b3c2c"), true);
                    EnvTreeCanopyRenderer.DrawBloodMapleCanopy(tex);
                    break;
                case 5: // Twisted Moonlit Willow
                    EnvTreeCanopyRenderer.DrawTwistedWillow(tex);
                    break;
            }

            PixelDraw.AddPixelOutline(tex, OutlineDark, 7);

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.12f));
            SpriteCache[key] = sp;
            return sp;
        }


        public static Sprite GetBushSprite(int style)
        {
            int s = Mod(style, 3);
            string key = "env_bush_" + s;
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(28, 24);
            DrawSoftOvalShadow(tex, 14f, 3.8f, 10.5f, 3.0f, 0.38f);

            Color deep = PixelDraw.Hex("#0d261e");
            Color mid = PixelDraw.Hex("#174233");
            Color lit = PixelDraw.Hex("#256b50");
            Color moon = PixelDraw.Hex("#479c78");

            if (s == 0)
            {
                // Wild dark nocturnal bush
                FillDitherEllipse(tex, 9f, 10f, 6.5f, 5.5f, mid, deep, lit, 61);
                FillDitherEllipse(tex, 19f, 10f, 6.5f, 5.5f, mid, deep, lit, 62);
                FillDitherEllipse(tex, 14f, 13f, 8.5f, 7.0f, lit, mid, moon, 63);
            }
            else if (s == 1)
            {
                // Crimson rose bush speckled with ruby rosebuds
                FillDitherEllipse(tex, 9f, 10f, 6.5f, 5.5f, mid, deep, lit, 64);
                FillDitherEllipse(tex, 19f, 10f, 6.5f, 5.5f, mid, deep, lit, 65);
                FillDitherEllipse(tex, 14f, 13f, 8.5f, 7.0f, mid, deep, lit, 66);

                int[,] roses = { { 8, 11 }, { 13, 16 }, { 18, 12 }, { 11, 9 }, { 16, 15 }, { 20, 9 }, { 14, 12 } };
                for (int i = 0; i < roses.GetLength(0); i++)
                {
                    int rx = roses[i, 0];
                    int ry = roses[i, 1];
                    PixelDraw.FillRect(tex, rx, ry, 3, 2, PixelDraw.Hex("#be123c"));
                    PixelDraw.SetPx(tex, rx + 1, ry + 1, PixelDraw.Hex("#fb7185"));
                    if (i % 2 == 0) PixelDraw.SetPx(tex, rx, ry + 1, PixelDraw.Hex("#ffe4e6"));
                }
            }
            else
            {
                // Trimmed ornamental boxwood/topiary in carved stone planter
                Color stoneDark = PixelDraw.Hex("#2c233d");
                Color stoneMid = PixelDraw.Hex("#473b5e");
                Color stoneLit = PixelDraw.Hex("#73648f");

                PixelDraw.FillRect(tex, 8, 4, 12, 5, stoneMid);
                PixelDraw.FillRect(tex, 7, 8, 14, 2, stoneLit);
                PixelDraw.FillRect(tex, 8, 4, 12, 1, stoneDark);
                // Sculpted circular boxwood topiary globe
                FillDitherEllipse(tex, 14f, 15f, 7.8f, 7.2f, lit, mid, moon, 69);
                PixelDraw.FillCircle(tex, 11.5f, 17.5f, 2.2f, moon);
            }

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);

            Sprite sp = PixelDraw.ToSprite(tex, 16f, new Vector2(0.5f, 0.15f));
            SpriteCache[key] = sp;
            return sp;
        }

    }
}
