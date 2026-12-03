using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Street lamp, props and ground decals.</summary>
    internal static class EnvPropSprites
    {
        // =====================================================================
        // 10. ORNATE VICTORIAN GOTHIC STREET LAMP (24x46, ppu=18, pivot 0.5, 0.08)
        // =====================================================================
        public static Sprite GetLampSprite()
        {
            const string key = "env_lamp_victorian";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Texture2D tex = PixelDraw.CreateBlank(24, 46);
            DrawSoftOvalShadow(tex, 12f, 3.2f, 7.0f, 2.5f, 0.42f);

            Color ironDark = PixelDraw.Hex("#140c21");
            Color ironMid = PixelDraw.Hex("#281e3b");
            Color ironLit = PixelDraw.Hex("#594d73");
            Color goldGlow = PixelDraw.Hex("#fbbf24");
            Color goldBright = PixelDraw.Hex("#fef08a");
            Color flameCore = PixelDraw.Hex("#fffbeb");

            // Flared fluted cast-iron base
            PixelDraw.FillRect(tex, 8, 3, 8, 3, ironDark);
            PixelDraw.FillRect(tex, 9, 4, 3, 2, ironMid);
            PixelDraw.FillRect(tex, 9, 6, 6, 3, ironMid);
            PixelDraw.SetPx(tex, 9, 7, ironLit);

            // Slender post with decorative mid-collar
            PixelDraw.FillRect(tex, 11, 9, 2, 22, ironDark);
            PixelDraw.FillRect(tex, 11, 9, 1, 22, ironMid);
            PixelDraw.FillRect(tex, 10, 17, 4, 2, ironLit);

            // Ornate curved scrollwork cross-bracket under lantern
            PixelDraw.FillRect(tex, 6, 29, 12, 2, ironDark);
            PixelDraw.FillRect(tex, 7, 30, 10, 1, ironLit);
            PixelDraw.SetPx(tex, 6, 28, ironMid);
            PixelDraw.SetPx(tex, 17, 28, ironMid);
            PixelDraw.DrawLine(tex, 8, 29, 11, 25, ironMid);
            PixelDraw.DrawLine(tex, 15, 29, 12, 25, ironDark);

            // Hexagonal Victorian lantern housing & glowing golden glass
            PixelDraw.FillRect(tex, 8, 31, 8, 9, ironDark);
            PixelDraw.FillRect(tex, 9, 32, 6, 7, goldGlow);
            PixelDraw.FillRect(tex, 10, 33, 4, 5, goldBright);
            PixelDraw.FillRect(tex, 11, 34, 2, 3, flameCore);
            // Lantern vertical iron ribs
            PixelDraw.FillRect(tex, 8, 32, 1, 7, ironDark);
            PixelDraw.FillRect(tex, 15, 32, 1, 7, ironDark);

            // Stepped Gothic lantern roof cap & finial spear
            PixelDraw.FillRect(tex, 7, 40, 10, 2, ironDark);
            PixelDraw.FillRect(tex, 8, 41, 8, 1, ironLit);
            PixelDraw.FillRect(tex, 9, 42, 6, 1, ironMid);
            PixelDraw.FillRect(tex, 11, 43, 2, 2, ironLit);
            PixelDraw.SetPx(tex, 11, 45, goldBright);

            PixelDraw.AddPixelOutline(tex, OutlineDark, 4);

            // Warm golden lantern halo after outline
            PixelDraw.AddRadialGlow(tex, 12f, 35.5f, 10.5f, new Color(1f, 0.80f, 0.35f, 0.36f), 2.0f);

            Sprite sp = PixelDraw.ToSprite(tex, 18f, new Vector2(0.5f, 0.08f));
            SpriteCache[key] = sp;
            return sp;
        }

        // =====================================================================
        // 11. CAMPUS PROPS & GROUND DECALS (ppu=16)
        // =====================================================================
        public static Sprite GetPropSprite(string propKind, int animFrame = 0)
        {
            if (string.IsNullOrEmpty(propKind)) propKind = "bench_h";

            // Convenient aliases for bushes, pillars, and gates
            if (propKind == "bush_0") return EnvVegetationSprites.GetBushSprite(0);
            if (propKind == "bush_1") return EnvVegetationSprites.GetBushSprite(1);
            if (propKind == "bush_2") return EnvVegetationSprites.GetBushSprite(2);
            if (propKind == "fence_pillar") return EnvFenceSprites.GetFencePillarSprite();
            if (propKind == "campus_gate") return EnvFenceSprites.GetCampusGateSprite();

            Sprite variantProp = EnvMapVariantProps.TryGetVariantPropSprite(propKind, animFrame);
            if (variantProp != null) return variantProp;

            int frame = (propKind == "fountain" || propKind == "brazier") ? Mod(animFrame, 3) : 0;
            string key = $"env_prop_{propKind}_{frame}";
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            Sprite sp;
            switch (propKind)
            {
                case "bench_h":
                    sp = EnvFurniturePropSprites.CreateBenchHorizontal();
                    break;
                case "bench_v":
                    sp = EnvFurniturePropSprites.CreateBenchVertical();
                    break;
                case "fountain":
                    sp = EnvLandmarkPropSprites.CreateFountain(frame);
                    break;
                case "statue":
                    sp = EnvLandmarkPropSprites.CreateStatue();
                    break;
                case "brazier":
                    sp = EnvLandmarkPropSprites.CreateBrazier(frame);
                    break;
                case "flowerbed":
                    sp = EnvGroundDetailPropSprites.CreateFlowerbed();
                    break;
                case "cafe_table":
                    sp = EnvFurniturePropSprites.CreateCafeTable();
                    break;
                case "notice_board":
                    sp = EnvFurniturePropSprites.CreateNoticeBoard();
                    break;
                case "ground_petals":
                    sp = EnvGroundDetailPropSprites.CreateGroundPetals();
                    break;
                case "ground_puddle":
                    sp = EnvGroundDetailPropSprites.CreateGroundPuddle();
                    break;
                default:
                    sp = EnvFurniturePropSprites.CreateBenchHorizontal();
                    break;
            }

            SpriteCache[key] = sp;
            return sp;
        }

    }
}
