using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Angle sous lequel on voit la chauve-souris du Dash.</summary>
    internal enum BatDashView { Side, Front, Back }

    /// <summary>
    /// Chauve-souris du Dash au style Enhanced (37,5 pixels par unite) : vol de cote, de face et de dos, cape qui se ferme et s'ouvre,
    /// mini chauves-souris et brume. Planches dessinees avec Blender, cases recadrees au plus juste et gardees en memoire.
    /// </summary>
    internal static class BatDashSpriteService
    {
        internal const float Ppu = 37.5f;
        internal const int FlightFrames = 10; // 0 a 4 : descente ailes tendues ; 5 a 9 : remontee, poignets plies
        internal const int GlideFrame = 10;   // plane en fleche (10 et 11)
        internal const int BurstFrame = 12;   // jaillit de la cape, ailes levees
        internal const int FoldFrame = 13;    // replie ses ailes avant de redevenir vampire
        internal const int FormFrames = 14;
        internal const float BodyHeight = 35f / Ppu; // du sol au coeur de la chauve-souris
        internal const int CapeOpenFrames = 4; // 0 a 3 : cape grande ouverte puis qui retombe, a placer derriere le vampire
        internal const int CapeCloseFrame = 4; // cape refermee devant lui, a placer devant le vampire
        internal const int CapeCocoonFrame = 5;
        internal const int CapeFrames = 6;
        internal const int MistVariants = 3;
        internal const int MiniFlapFrames = 4;
        private const int MistFrames = 6;
        private const float GroundRow = 7f;   // rang du sol dans la planche de la cape (112 px)
        private const float FlightRow = 32f;  // rang des pieds du vampire dans les planches de vol (144 px)

        private static readonly string[] FormSheets =
        {
            "Characters/Designs/dash_bat_cote",
            "Characters/Designs/dash_bat_face",
            "Characters/Designs/dash_bat_dos"
        };

        // Bouts d'ailes en pixels depuis les pieds : gauche x, y puis droite x, y (calcules par _blender/bat/build.py, BOUTS=1)
        private static readonly sbyte[][] WingTips =
        {
            new sbyte[] { -32, 91, 28, 111, -33, 86, 40, 107, -45, 62, 52, 89, -51, 23, 58, 55, -46, -5, 52, 24, -26, -25, 32, -5, -5, -18, 16, -7,
                -6, -6, 16, 5, -36, 9, 26, 32, -46, 60, 28, 93, -64, 17, 40, 54, -64, 12, 40, 46, -28, 94, 23, 111, -15, 4, 19, 5 },
            new sbyte[] { -42, 88, 42, 88, -46, 86, 46, 86, -61, 69, 61, 69, -68, 41, 68, 41, -62, 18, 62, 18, -40, -2, 40, -2, -19, 0, 19, 0,
                -17, 8, 17, 8, -42, 22, 42, 22, -56, 66, 56, 66, -69, 34, 69, 34, -67, 30, 67, 30, -36, 89, 36, 89, -13, 16, 13, 16 },
            new sbyte[] { -42, 84, 42, 84, -46, 84, 46, 84, -61, 68, 61, 68, -68, 42, 68, 42, -62, 20, 62, 20, -40, 0, 40, 0, -19, 1, 19, 1,
                -18, 9, 18, 9, -42, 19, 42, 19, -56, 60, 56, 60, -69, 26, 69, 26, -67, 22, 67, 22, -36, 83, 36, 83, -12, 10, 12, 10 }
        };

        private static readonly Dictionary<int, Sprite> Cells = new Dictionary<int, Sprite>();
        private static readonly HashSet<string> Missing = new HashSet<string>();
        private static Sprite[] _miniFrames;
        private static Sprite[][] _mistFrames;
        private static Sprite _shadow;

        /// <summary>Vol de cote, tourne vers la droite (signature d'origine).</summary>
        public static Sprite GetBatDashSprite(int frame)
        {
            return GetBatDashSprite(BatDashView.Side, CharacterSpriteCommon.WrapIndex(frame, FlightFrames));
        }

        /// <param name="frame">0 a 9 = battement d'ailes, puis GlideFrame, BurstFrame et FoldFrame.</param>
        /// <param name="neutral">Version claire et sans couleur, a teinter avec SpriteRenderer.color.</param>
        public static Sprite GetBatDashSprite(BatDashView view, int frame, bool neutral = false)
        {
            int f = Mathf.Clamp(frame, 0, FormFrames - 1);
            int key = 1000 + (int)view * 100 + f + (neutral ? 5000 : 0);
            return GetReadableCell(key, FormSheets[(int)view], f, neutral, FlightRow);
        }

        /// <summary>Bout d'une aile dans le repere du joueur, en unites.</summary>
        public static Vector2 GetWingTip(BatDashView view, int frame, bool right)
        {
            sbyte[] tips = WingTips[(int)view];
            int i = Mathf.Clamp(frame, 0, FormFrames - 1) * 4 + (right ? 2 : 0);
            return new Vector2(tips[i] / Ppu, tips[i + 1] / Ppu);
        }

        public static Sprite GetCapeSprite(int frame, bool neutral = false)
        {
            int f = Mathf.Clamp(frame, 0, CapeFrames - 1);
            return GetReadableCell(2000 + f + (neutral ? 5000 : 0), "Characters/Designs/dash_cape", f, neutral, GroundRow);
        }

        /// <summary>Battement d'une mini chauve-souris (null si la planche manque).</summary>
        public static Sprite[] GetMiniBatFrames()
        {
            if (_miniFrames == null || _miniFrames[0] == null)
                _miniFrames = SliceRow("FX/Powers/dash_mini", MiniFlapFrames, 0, 1);
            return _miniFrames;
        }

        /// <summary>Volute de brume sombre qui gonfle puis s'effiloche.</summary>
        public static Sprite[] GetMistFrames(int variant)
        {
            if (_mistFrames == null) _mistFrames = new Sprite[MistVariants][];
            int v = CharacterSpriteCommon.WrapIndex(variant, MistVariants);
            if (_mistFrames[v] == null || _mistFrames[v][0] == null)
                _mistFrames[v] = SliceRow("FX/Powers/dash_brume", MistFrames, v, MistVariants);
            return _mistFrames[v];
        }

        /// <summary>Ombre au sol, separee pour rester a plat quand la chauve-souris s'incline.</summary>
        public static Sprite GetShadowSprite()
        {
            if (_shadow != null) return _shadow;
            Texture2D tex = PixelDraw.CreateBlank(44, 12);
            CharacterSpriteCommon.DrawGroundShadow(tex, 22f, 6f, 20f, 4.6f, 0.62f);
            _shadow = PixelDraw.ToSprite(tex, Ppu, new Vector2(0.5f, 0.5f));
            return _shadow;
        }

        // Texture a part et recadree : le contour du personnage la redessine, autant ne pas calculer du vide
        internal static Sprite GetReadableCell(int key, string path, int frame, bool neutral, float groundRow)
        {
            if (Cells.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Texture2D sheet = LoadSheet(path);
            if (sheet == null || !sheet.isReadable) return null;

            int cell = sheet.height;
            Color[] src = sheet.GetPixels(frame * cell, 0, cell, cell);
            int x0 = cell, y0 = cell, x1 = -1, y1 = -1;
            for (int i = 0; i < src.Length; i++)
            {
                if (src[i].a <= 0f) continue;
                int x = i % cell, y = i / cell;
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                if (y > y1) y1 = y;
                if (neutral) src[i] = ToNeutral(src[i]);
            }
            if (x1 < 0) return null;

            int w = x1 - x0 + 3, h = y1 - y0 + 3; // 1 px vide tout autour
            Texture2D tex = PixelDraw.CreateBlank(w, h);
            Color[] dst = new Color[w * h];
            for (int y = y0; y <= y1; y++)
                System.Array.Copy(src, y * cell + x0, dst, (y - y0 + 1) * w + 1, x1 - x0 + 1);
            tex.SetPixels(dst);
            Vector2 pivot = new Vector2((cell * 0.5f - x0 + 1f) / w, (groundRow - y0 + 1f) / h);
            Sprite sp = PixelDraw.ToSprite(tex, Ppu, pivot);
            Cells[key] = sp;
            return sp;
        }

        private static Color ToNeutral(Color c)
        {
            float v = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            v = Mathf.Clamp01(Mathf.Pow(v, 0.75f) * 1.08f);
            return new Color(v, v, v, c.a);
        }

        internal static Sprite[] SliceRow(string path, int count, int row, int rows)
        {
            Texture2D sheet = LoadSheet(path);
            if (sheet == null) return null;
            float w = sheet.width / (float)count;
            float h = sheet.height / (float)rows;
            Sprite[] frames = new Sprite[count];
            for (int i = 0; i < count; i++)
                frames[i] = Sprite.Create(sheet, new Rect(i * w, sheet.height - (row + 1) * h, w, h), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            return frames;
        }

        private static Texture2D LoadSheet(string path)
        {
            Texture2D sheet = PixelArtCache.LoadArtTex(path);
            if (sheet == null && Missing.Add(path)) Debug.LogError("[BatDash] Planche introuvable : " + path);
            return sheet;
        }
    }
}
