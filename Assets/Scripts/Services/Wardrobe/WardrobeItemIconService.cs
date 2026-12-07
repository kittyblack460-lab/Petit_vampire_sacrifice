using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural pixel-art thumbnails for the 3 visual Wardrobe grids:
    /// - Standalone Outfit coats on a golden hanger (no text clutter!)
    /// - Standalone Accessory icons (Bat Necklace, Gothic Glasses, Top Hat, Witch Hat, Plumed Hat, Crown)
    /// - Standalone Hairstyle portraits tinted in the currently selected hair color
    /// - Circular Hair Color swatches with selection halo and lock mark
    /// </summary>
    internal static class WardrobeItemIconService
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        private static readonly Color OutlineCol = PixelDraw.Hex("#0a0410");

        public static Texture2D GetOutfitThumbnail(string outfitId)
        {
            string id = string.IsNullOrEmpty(outfitId) ? WardrobeCatalog.DefaultOutfitId : outfitId;
            string key = "wd_outfit_" + id;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            WardrobeOutfitDef def = WardrobeCatalog.FindOutfit(id);
            bool isGolden = id == "golden_gothic";
            bool hasCape = def != null && def.ForcesCape;
            VampireSpritePalette p = new VampireSpritePalette(true, hasCape, hasCape, isGolden, id, "midnight");

            Texture2D tex = PixelDraw.CreateBlank(36, 36);

            // Golden hanger hook at top
            PixelDraw.FillRect(tex, 17, 32, 2, 3, p.GoldMid);
            PixelDraw.SetPx(tex, 18, 34, p.GoldHi);
            PixelDraw.SetPx(tex, 19, 33, p.GoldMid);
            PixelDraw.DrawLine(tex, 11, 29, 17, 32, p.GoldDark);
            PixelDraw.DrawLine(tex, 24, 29, 18, 32, p.GoldDark);

            // Optional cape silhouette draping behind the coat
            bool monochromeBowSuit = id == "cloister_sovereign" || id == "black_rose_lord";
            if (hasCape)
            {
                PixelDraw.FillRect(tex, 6, 6, 24, 21, p.CapeOuterMid);
                PixelDraw.FillRect(tex, 6, 6, 2, 21, p.CapeOuterDark);
                PixelDraw.FillRect(tex, 28, 6, 2, 21, p.CapeOuterDark);
                PixelDraw.FillRect(tex, 8, 6, 20, 2, p.CapeInMid);
                PixelDraw.FillRect(tex, 8, 5, 20, 1, isGolden ? p.GoldHi : (monochromeBowSuit ? p.CapeOuterDark : p.Silver));
                // High dramatic collar
                PixelDraw.FillRect(tex, 8, 25, 4, 5, p.CapeOuterMid);
                PixelDraw.FillRect(tex, 9, 26, 3, 4, p.CapeInMid);
                PixelDraw.FillRect(tex, 24, 25, 4, 5, p.CapeOuterMid);
                PixelDraw.FillRect(tex, 24, 26, 3, 4, p.CapeInMid);
            }

            // Tailored gothic coat torso (drawn at bob = 6 so y aligns neatly into 36x36)
            const int bob = 6;
            // Sleeves
            PixelDraw.FillRect(tex, 6, 11 + bob, 4, 11, p.CoatMid);
            PixelDraw.FillRect(tex, 6, 11 + bob, 1, 11, p.CoatDark);
            PixelDraw.FillRect(tex, 9, 12 + bob, 1, 9, p.CoatHi);
            PixelDraw.FillRect(tex, 6, 10 + bob, 4, 2, monochromeBowSuit ? p.CoatHi : p.CravatLight);

            PixelDraw.FillRect(tex, 26, 11 + bob, 4, 11, p.CoatMid);
            PixelDraw.FillRect(tex, 29, 11 + bob, 1, 11, p.CoatDark);
            PixelDraw.FillRect(tex, 26, 12 + bob, 1, 9, p.CoatHi);
            PixelDraw.FillRect(tex, 26, 10 + bob, 4, 2, monochromeBowSuit ? p.CoatHi : p.CravatLight);

            // Coat torso & flared tails
            PixelDraw.FillRect(tex, 10, 10 + bob, 16, 14, p.CoatMid);
            PixelDraw.FillRect(tex, 9, 6 + bob, 18, 6, p.CoatMid);
            PixelDraw.FillRect(tex, 17, 6 + bob, 2, 3, hasCape ? p.CapeInDark : p.CoatDark);
            PixelDraw.FillRect(tex, 10, 10 + bob, 2, 13, p.CoatDark);
            PixelDraw.FillRect(tex, 24, 10 + bob, 2, 13, p.CoatDark);
            PixelDraw.FillRect(tex, 11, 21 + bob, 14, 2, p.CoatHi);
            PixelDraw.FillRect(tex, 9, 6 + bob, 18, 1, p.CoatDark);

            // Waist sash & buckle
            PixelDraw.FillRect(tex, 10, 13 + bob, 16, 2, monochromeBowSuit ? p.CoatDark : (hasCape ? p.RubyDark : p.CoatDark));
            PixelDraw.FillRect(tex, 16, 13 + bob, 4, 2, monochromeBowSuit ? p.CoatHi : p.GoldMid);
            if (!monochromeBowSuit) PixelDraw.SetPx(tex, 17, 14 + bob, p.GoldHi);

            // Cravat, lapels & tie
            PixelDraw.FillRect(tex, 15, 17 + bob, 6, 7, p.CravatLight);
            PixelDraw.FillRect(tex, 16, 16 + bob, 4, 2, p.CravatShade);
            PixelDraw.DrawLine(tex, 13, 23 + bob, 15, 17 + bob, p.CoatHi);
            PixelDraw.DrawLine(tex, 22, 23 + bob, 20, 17 + bob, p.CoatHi);
            if (!monochromeBowSuit)
            {
                PixelDraw.FillRect(tex, 17, 17 + bob, 2, 6, p.RubyMid);
                PixelDraw.SetPx(tex, 17, 22 + bob, p.RubyHi);
            }

            // Buttons
            Color btnCol = monochromeBowSuit ? p.CoatHi : (hasCape ? p.GoldMid : p.Silver);
            PixelDraw.SetPx(tex, 13, 19 + bob, btnCol);
            PixelDraw.SetPx(tex, 13, 17 + bob, btnCol);
            PixelDraw.SetPx(tex, 22, 19 + bob, btnCol);
            PixelDraw.SetPx(tex, 22, 17 + bob, btnCol);

            // Specific outfit details (reuse exact accents shifted to match!)
            if (isGolden)
            {
                VampireSpriteCrown.DrawGoldenGothicAccentsFrontBack(tex, bob - 2, false, in p);
            }
            else
            {
                VampireSpriteOutfitAccents.DrawFrontBack(tex, bob - 2, false, id, in p);
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 2);
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D GetAccessoryThumbnail(string accessoryId)
        {
            string id = string.IsNullOrEmpty(accessoryId) ? WardrobeCatalog.DefaultAccessoryId : accessoryId;
            string key = "wd_acc_" + id;
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            Texture2D tex = PixelDraw.CreateBlank(32, 32);
            Color goldDark = PixelDraw.Hex("#b45309");
            Color goldMid = PixelDraw.Hex("#f59e0b");
            Color goldHi = PixelDraw.Hex("#fef08a");
            Color rubyDark = PixelDraw.Hex("#881337");
            Color rubyMid = PixelDraw.Hex("#e11d48");
            Color rubyHi = PixelDraw.Hex("#ff4d7d");
            Color silver = PixelDraw.Hex("#e2e8f0");

            switch (id)
            {
                case "none":
                {
                    Color ring = PixelDraw.Hex("#78628c");
                    PixelDraw.FillCircle(tex, 15.5f, 15.5f, 10.2f, ring);
                    PixelDraw.FillCircle(tex, 15.5f, 15.5f, 7.6f, Color.clear);
                    PixelDraw.DrawLine(tex, 9, 9, 22, 22, PixelDraw.Hex("#e11d48"), 2);
                    break;
                }
                case "bat_necklace":
                {
                    // Choker chain loop + large ornate winged bat pendant
                    Color dark = PixelDraw.Hex("#11081b");
                    Color mid = PixelDraw.Hex("#2c1845");
                    PixelDraw.DrawLine(tex, 7, 25, 13, 18, silver);
                    PixelDraw.DrawLine(tex, 25, 25, 19, 18, silver);
                    PixelDraw.FillRect(tex, 8, 25, 16, 2, dark);
                    PixelDraw.FillRect(tex, 10, 26, 12, 1, silver);
                    // Large bat wings
                    PixelDraw.FillRect(tex, 14, 10, 4, 8, dark);
                    PixelDraw.SetPx(tex, 14, 18, dark);
                    PixelDraw.SetPx(tex, 17, 18, dark);
                    PixelDraw.FillRect(tex, 4, 12, 10, 5, dark);
                    PixelDraw.FillRect(tex, 3, 14, 6, 4, dark);
                    PixelDraw.FillRect(tex, 6, 14, 6, 2, mid);
                    PixelDraw.SetPx(tex, 5, 11, dark);
                    PixelDraw.SetPx(tex, 9, 11, dark);
                    PixelDraw.FillRect(tex, 18, 12, 10, 5, dark);
                    PixelDraw.FillRect(tex, 23, 14, 6, 4, dark);
                    PixelDraw.FillRect(tex, 20, 14, 6, 2, mid);
                    PixelDraw.SetPx(tex, 26, 11, dark);
                    PixelDraw.SetPx(tex, 22, 11, dark);
                    // Glowing ruby heart & eyes
                    PixelDraw.FillRect(tex, 15, 12, 2, 3, rubyMid);
                    PixelDraw.SetPx(tex, 15, 14, rubyHi);
                    PixelDraw.SetPx(tex, 15, 16, rubyHi);
                    PixelDraw.SetPx(tex, 16, 16, rubyHi);
                    break;
                }
                case "gothic_glasses":
                {
                    // Iconic round gold-rimmed ruby spectacles
                    Color lens = PixelDraw.Hex("#be123c");
                    Color lensDark = PixelDraw.Hex("#6b0722");
                    // Left lens
                    PixelDraw.FillEllipse(tex, 9.5f, 15.5f, 6.2f, 6.2f, goldMid);
                    PixelDraw.FillEllipse(tex, 9.5f, 15.5f, 4.6f, 4.6f, lensDark);
                    PixelDraw.FillEllipse(tex, 9.5f, 16.0f, 3.8f, 3.6f, lens);
                    PixelDraw.FillRect(tex, 7, 18, 2, 2, Color.white);
                    PixelDraw.SetPx(tex, 9, 21, goldHi);
                    // Right lens
                    PixelDraw.FillEllipse(tex, 22.5f, 15.5f, 6.2f, 6.2f, goldMid);
                    PixelDraw.FillEllipse(tex, 22.5f, 15.5f, 4.6f, 4.6f, lensDark);
                    PixelDraw.FillEllipse(tex, 22.5f, 16.0f, 3.8f, 3.6f, lens);
                    PixelDraw.FillRect(tex, 20, 18, 2, 2, Color.white);
                    PixelDraw.SetPx(tex, 22, 21, goldHi);
                    // Bridge & arms
                    PixelDraw.FillRect(tex, 14, 16, 4, 2, goldHi);
                    PixelDraw.FillRect(tex, 2, 16, 2, 2, goldDark);
                    PixelDraw.FillRect(tex, 28, 16, 2, 2, goldDark);
                    break;
                }
                case "top_hat":
                {
                    Color dark = PixelDraw.Hex("#0d0814");
                    Color mid = PixelDraw.Hex("#201730");
                    Color hi = PixelDraw.Hex("#42335c");
                    // Wide brim
                    PixelDraw.FillRect(tex, 3, 7, 26, 3, dark);
                    PixelDraw.FillRect(tex, 5, 9, 22, 2, mid);
                    // Tall Victorian top hat cylinder
                    PixelDraw.FillRect(tex, 8, 10, 16, 16, mid);
                    PixelDraw.FillRect(tex, 7, 21, 18, 5, mid);
                    PixelDraw.FillRect(tex, 8, 10, 3, 16, dark);
                    PixelDraw.FillRect(tex, 21, 10, 3, 16, dark);
                    PixelDraw.FillRect(tex, 11, 14, 3, 10, hi);
                    PixelDraw.FillRect(tex, 7, 25, 18, 2, hi);
                    // Crimson band + gold buckle
                    PixelDraw.FillRect(tex, 8, 10, 16, 4, rubyMid);
                    PixelDraw.FillRect(tex, 8, 10, 16, 1, rubyDark);
                    PixelDraw.FillRect(tex, 13, 10, 6, 4, goldMid);
                    PixelDraw.FillRect(tex, 14, 11, 4, 2, rubyHi);
                    PixelDraw.SetPx(tex, 14, 13, goldHi);
                    break;
                }
                case "witch_hat":
                {
                    Color dark = PixelDraw.Hex("#11071f");
                    Color mid = PixelDraw.Hex("#2b154a");
                    Color hi = PixelDraw.Hex("#55308a");
                    // Wide swooping brim
                    PixelDraw.FillRect(tex, 2, 7, 28, 3, dark);
                    PixelDraw.FillRect(tex, 5, 9, 22, 2, mid);
                    // Pointed curved gothic cone
                    PixelDraw.FillRect(tex, 8, 10, 16, 4, mid);
                    PixelDraw.FillRect(tex, 10, 14, 13, 4, mid);
                    PixelDraw.FillRect(tex, 12, 18, 10, 4, mid);
                    PixelDraw.FillRect(tex, 15, 22, 8, 3, mid);
                    PixelDraw.FillRect(tex, 19, 25, 6, 2, dark);
                    PixelDraw.FillRect(tex, 23, 24, 3, 2, dark);
                    PixelDraw.FillRect(tex, 13, 15, 3, 6, hi);
                    PixelDraw.FillRect(tex, 8, 10, 3, 6, dark);
                    // Crimson ribbon & silver buckle
                    PixelDraw.FillRect(tex, 8, 10, 16, 3, rubyMid);
                    PixelDraw.FillRect(tex, 13, 10, 6, 3, silver);
                    PixelDraw.FillRect(tex, 14, 11, 4, 1, rubyHi);
                    break;
                }
                case "plumed_hat":
                {
                    Color dark = PixelDraw.Hex("#14091a");
                    Color mid = PixelDraw.Hex("#301838");
                    Color hi = PixelDraw.Hex("#582f66");
                    // Upturned cavalier brim
                    PixelDraw.FillRect(tex, 3, 8, 24, 3, dark);
                    PixelDraw.FillRect(tex, 4, 10, 22, 3, mid);
                    PixelDraw.FillRect(tex, 3, 12, 4, 3, hi);
                    PixelDraw.FillRect(tex, 23, 12, 4, 3, hi);
                    // Rounded aristocrat crown
                    PixelDraw.FillRect(tex, 8, 12, 14, 8, mid);
                    PixelDraw.FillRect(tex, 10, 19, 10, 2, hi);
                    PixelDraw.FillRect(tex, 8, 12, 14, 2, goldMid);
                    // Dramatic crimson feather plume
                    PixelDraw.FillRect(tex, 18, 15, 7, 4, rubyMid);
                    PixelDraw.FillRect(tex, 21, 18, 8, 5, rubyHi);
                    PixelDraw.FillRect(tex, 25, 16, 5, 5, rubyMid);
                    PixelDraw.FillRect(tex, 22, 21, 3, 2, Color.white);
                    break;
                }
                case "royal_crown":
                {
                    PixelDraw.FillRect(tex, 5, 8, 22, 6, goldMid);
                    PixelDraw.FillRect(tex, 5, 8, 22, 2, goldDark);
                    PixelDraw.FillRect(tex, 6, 13, 20, 1, goldHi);
                    // 3 tall gothic spires
                    PixelDraw.FillRect(tex, 6, 14, 5, 7, goldMid);
                    PixelDraw.FillRect(tex, 7, 21, 3, 2, goldHi);
                    PixelDraw.FillRect(tex, 13, 14, 6, 10, goldMid);
                    PixelDraw.FillRect(tex, 14, 24, 4, 2, goldHi);
                    PixelDraw.FillRect(tex, 21, 14, 5, 7, goldMid);
                    PixelDraw.FillRect(tex, 22, 21, 3, 2, goldHi);
                    // Rubies
                    PixelDraw.FillRect(tex, 15, 16, 2, 4, rubyMid);
                    PixelDraw.SetPx(tex, 15, 19, rubyHi);
                    PixelDraw.FillRect(tex, 8, 15, 2, 2, rubyMid);
                    PixelDraw.FillRect(tex, 22, 15, 2, 2, rubyMid);
                    break;
                }
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 2);
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D GetHairStyleThumbnail(string hairStyleId, string hairColorId)
        {
            string hs = string.IsNullOrEmpty(hairStyleId) ? WardrobeCatalog.DefaultHairStyleId : hairStyleId;
            string hc = string.IsNullOrEmpty(hairColorId) ? WardrobeCatalog.DefaultHairColorId : hairColorId;
            string key = $"wd_hair_{hs}_{hc}";
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            WardrobeHairColorDef col = WardrobeCatalog.FindHairColor(hc);
            Color dark = PixelDraw.Hex(col.DarkHex);
            Color mid = PixelDraw.Hex(col.MidHex);
            Color hi = PixelDraw.Hex(col.HiHex);
            Color spec = PixelDraw.Hex(col.SpecHex);

            Texture2D tex = PixelDraw.CreateBlank(36, 36);
            // Soft gothic mannequin bust so the haircut shape & length stand out clearly
            Color manMid = PixelDraw.Hex("#3a2b4a");
            Color manShade = PixelDraw.Hex("#251a33");
            Color manHi = PixelDraw.Hex("#523f66");

            const int bob = -9; // shifts head y=25..36 down to y=16..27 inside 36x36!
            // Shoulders & neck silhouette
            PixelDraw.FillRect(tex, 11, 6, 14, 8, manShade);
            PixelDraw.FillRect(tex, 16, 14, 4, 3, manShade);
            // Rounded head silhouette
            PixelDraw.FillRect(tex, 11, 16, 14, 11, manMid);
            PixelDraw.FillRect(tex, 11, 16, 2, 10, manShade);
            PixelDraw.FillRect(tex, 23, 16, 2, 10, manShade);
            PixelDraw.FillRect(tex, 14, 24, 8, 2, manHi);

            // Render exact vampire front hairstyle!
            VampireSpriteHair.DrawVampireHairFront(tex, bob, true, dark, mid, hi, spec, hs);

            // For low_ponytail, also draw a subtle red ribbon accent on the shoulder so it reads immediately
            if (hs == "low_ponytail")
            {
                PixelDraw.FillRect(tex, 6, 10, 4, 7, mid);
                PixelDraw.FillRect(tex, 6, 9, 3, 2, dark);
                PixelDraw.FillRect(tex, 7, 15, 3, 2, PixelDraw.Hex("#e11d48"));
                PixelDraw.SetPx(tex, 8, 16, PixelDraw.Hex("#ff4d7d"));
            }

            PixelDraw.AddPixelOutline(tex, OutlineCol, 2);
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D GetColorCircleTexture(string colorId, bool selected, bool locked)
        {
            string hc = string.IsNullOrEmpty(colorId) ? WardrobeCatalog.DefaultHairColorId : colorId;
            string key = $"wd_circle_{hc}_{selected}_{locked}";
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            WardrobeHairColorDef col = WardrobeCatalog.FindHairColor(hc);
            Color dark = PixelDraw.Hex(col.DarkHex);
            Color mid = PixelDraw.Hex(col.MidHex);
            Color hi = PixelDraw.Hex(col.HiHex);
            Color spec = PixelDraw.Hex(col.SpecHex);
            if (locked)
            {
                dark = Color.Lerp(dark, new Color(0.18f, 0.14f, 0.22f, 1f), 0.45f);
                mid = Color.Lerp(mid, new Color(0.24f, 0.20f, 0.28f, 1f), 0.45f);
                hi = Color.Lerp(hi, new Color(0.32f, 0.28f, 0.36f, 1f), 0.45f);
            }

            const int sz = 32;
            Texture2D tex = PixelDraw.CreateBlank(sz, sz);
            float c = 15.5f;

            // Selection golden halo ring
            if (selected)
            {
                PixelDraw.FillEllipse(tex, c, c, 15.2f, 15.2f, PixelDraw.Hex("#f59e0b"));
                PixelDraw.FillEllipse(tex, c, c, 13.6f, 13.6f, PixelDraw.Hex("#fef08a"));
                PixelDraw.FillEllipse(tex, c, c, 12.2f, 12.2f, OutlineCol);
            }
            else
            {
                PixelDraw.FillEllipse(tex, c, c, 13.0f, 13.0f, OutlineCol);
            }

            // Shaded color sphere
            PixelDraw.FillEllipse(tex, c, c, 11.2f, 11.2f, dark);
            PixelDraw.FillEllipse(tex, c - 0.5f, c + 0.8f, 9.6f, 9.4f, mid);
            PixelDraw.FillEllipse(tex, c - 1.5f, c + 2.5f, 6.2f, 5.2f, hi);
            PixelDraw.FillRect(tex, 11, 20, 3, 2, spec);
            PixelDraw.SetPx(tex, 10, 19, spec);

            // Tiny crisp lock emblem in lower-right corner when locked
            if (locked)
            {
                Color lkGold = PixelDraw.Hex("#d4b483");
                Color lkDark = PixelDraw.Hex("#1a1024");
                PixelDraw.FillRect(tex, 19, 3, 9, 8, lkDark);
                PixelDraw.FillRect(tex, 20, 4, 7, 6, lkGold);
                PixelDraw.FillRect(tex, 21, 10, 5, 4, lkDark);
                PixelDraw.FillRect(tex, 22, 10, 3, 3, lkGold);
                PixelDraw.FillRect(tex, 23, 10, 1, 2, lkDark);
                PixelDraw.FillRect(tex, 23, 5, 1, 3, lkDark);
            }

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }
    }
}
