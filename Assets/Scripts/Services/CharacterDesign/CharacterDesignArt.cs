using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Selecteur de design des personnages (test) : 0 = original, 1 = actuel, 2 = ameliore, 3 = seduisant.
    /// Planches PNG dans GothicArt/Characters/Designs : 8 cases carrees par ligne, vue de droite, pieds a 4 px du bas.
    /// Chaque image devient une petite texture a part, car plusieurs ecrans affichent sprite.texture en entier.
    /// </summary>
    internal static class CharacterDesignArt
    {
        internal const int ModeCount = 4;
        internal const int FrameCount = 8;
        private const int DefaultMode = 2; // Ameliore
        private const string PrefKey = "cc_character_design";
        private static readonly string[] FilePrefix = { "", "design_a_", "design_b_", "design_c_" };
        private static readonly float[] Ppu = { 25f, 25f, 25f, 40f };
        private static readonly float[] MorganaPpu = { 21f, 21f, 21f, 34f };
        private static readonly float[] CirclePpu = { 12f, 12f, 12f, 14f };
        // Image ou les pieds sont le plus rapproches : pose quand le personnage s'arrete
        private static readonly int[] VampireIdle = { 0, 0, 2, 1 };
        private const int GirlIdle = 2;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> MissingSheets = new HashSet<string>();
        private static int _mode = -1;

        internal static int Mode
        {
            get
            {
                if (_mode < 0) _mode = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, DefaultMode), 0, ModeCount - 1);
                return _mode;
            }
        }

        internal static bool Active => Mode > 0;

        internal static void SetMode(int mode, bool persist = true)
        {
            _mode = Mathf.Clamp(mode, 0, ModeCount - 1);
            if (!persist) return;
            PlayerPrefs.SetInt(PrefKey, _mode);
            PlayerPrefs.Save();
        }

        internal static string GetLabel(int mode)
        {
            switch (mode)
            {
                case 1: return CrimsonLoc.Pick6("ACTUEL", "CURRENT", "ACTUAL", "AKTUELL", "ATTUALE", "ATUAL");
                case 2: return CrimsonLoc.Pick6("AMELIORE", "ENHANCED", "MEJORADO", "VERBESSERT", "MIGLIORATO", "MELHORADO");
                case 3: return CrimsonLoc.Pick6("SEDUISANT", "CHARMING", "SEDUCTOR", "CHARMANT", "SEDUCENTE", "SEDUTOR");
                default: return CrimsonLoc.Pick6("ORIGINAL", "ORIGINAL", "ORIGINAL", "ORIGINAL", "ORIGINALE", "ORIGINAL");
            }
        }

        // Le design "actuel" garde le vampire du jeu, avec toutes ses tenues : renvoie null
        internal static Sprite GetVampire(int mode, bool left, int frame, bool idle)
        {
            return mode < 2 ? null : Get(mode, "vampire", 0, idle ? VampireIdle[mode] : frame, left, Ppu[mode]);
        }

        internal static Sprite GetGirl(int mode, int archetype, bool inLove, bool left, int frame, bool idle)
        {
            return Get(mode, inLove ? "fille_amoureuse" : "fille", archetype, idle ? GirlIdle : frame, left, Ppu[mode]);
        }

        internal static Sprite GetWerewolf(int mode, bool alpha, int frame)
        {
            return Get(mode, alpha ? "loupalpha" : "loupgarou", 0, frame, false, Ppu[mode]);
        }

        internal static Sprite GetPriest(int mode, int frame) => Get(mode, "pretre", 0, frame, false, Ppu[mode]);

        internal static Sprite GetMorgana(int mode, int frame) => Get(mode, "morgana", 0, frame, false, MorganaPpu[mode]);

        internal static bool HasMorganaBoss => Mode == 2;

        private const float MorganaBossPpu = 21f;
        private const int MorganaDefeatRow = 4; // se disperse en particules : pas de lisere
        private static readonly Color32 MorganaRim = new Color32(233, 213, 255, 255);
        private static readonly Dictionary<int, Sprite> MorganaBossCache = new Dictionary<int, Sprite>();

        // Poses de boss, avec un lisere clair d'un pixel pour la detacher du sol violet
        internal static Sprite GetMorganaBoss(int row, int frame)
        {
            int key = row * FrameCount + (((frame % FrameCount) + FrameCount) % FrameCount);
            if (MorganaBossCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
            Sprite sp = Get(2, "morgana_boss", row, frame, false, MorganaBossPpu);
            if (sp == null) return null;
            if (row != MorganaDefeatRow) AddRim(sp.texture, MorganaRim);
            MorganaBossCache[key] = sp;
            return sp;
        }

        private static void AddRim(Texture2D tex, Color32 rim)
        {
            int w = tex.width, h = tex.height;
            Color32[] src = tex.GetPixels32();
            Color32[] dst = (Color32[])src.Clone();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a > 200) continue; // l'ombre au sol est translucide
                    if ((x > 0 && src[y * w + x - 1].a > 200) || (x < w - 1 && src[y * w + x + 1].a > 200)
                        || (y > 0 && src[(y - 1) * w + x].a > 200) || (y < h - 1 && src[(y + 1) * w + x].a > 200))
                        dst[y * w + x] = rim;
                }
            }
            tex.SetPixels32(dst);
            tex.Apply();
        }

        internal static Sprite GetCircle(int mode, int frame) => Get(mode, "cercle", 0, frame, false, CirclePpu[mode], true);

        private static Sprite Get(int mode, string subject, int row, int frame, bool left, float ppu, bool centered = false)
        {
            if (mode <= 0 || mode >= ModeCount) return null;
            frame = ((frame % FrameCount) + FrameCount) % FrameCount;
            string sheetPath = "Characters/Designs/" + FilePrefix[mode] + subject;
            string key = sheetPath + "_" + row + "_" + frame + (left ? "_L" : "_R");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Texture2D sheet = PixelArtCache.LoadArtTex(sheetPath);
            if (sheet == null || !sheet.isReadable)
            {
                if (MissingSheets.Add(sheetPath)) Debug.LogError("[CharacterDesign] Planche introuvable ou illisible : " + sheetPath);
                return null;
            }

            int cell = sheet.width / FrameCount;
            int rows = Mathf.Max(1, sheet.height / cell);
            int y = sheet.height - (Mathf.Clamp(row, 0, rows - 1) + 1) * cell;
            Color[] src = sheet.GetPixels(frame * cell, y, cell, cell);
            if (left)
            {
                for (int line = 0; line < cell; line++)
                    System.Array.Reverse(src, line * cell, cell);
            }

            Texture2D tex = PixelDraw.CreateBlank(cell, cell, FilterMode.Point);
            tex.SetPixels(src);
            tex.Apply();
            Sprite sp = PixelDraw.ToSprite(tex, ppu, new Vector2(0.5f, centered ? 0.5f : 4f / cell));
            Cache[key] = sp;
            return sp;
        }
    }
}
