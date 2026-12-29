using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Choix de test "Vampire" : 0 = celui du design, 1 a 3 = variations de l'Ameliore, 4 a 6 = elances, 7 = cousin au parapluie.
    /// Planches design_vN_course (8 cases), design_vN_attente (1 ou 4 cases) et design_v7_seduction (8 cases), vues de droite.
    /// </summary>
    internal static class VampireLookArt
    {
        internal const int LookCount = 8;
        internal const int Cousin = 7;
        private const int DefaultLook = 3; // Ameliore 3, plus de details
        private const string PrefKey = "cc_vampire_look";
        private const float IdleFps = 2.5f;
        private const float SeductionFps = 6f;
        private static readonly float[] Ppu = { 25f, 25f, 25f, 37.5f, 62f, 62f, 62f, 62f };

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> MissingSheets = new HashSet<string>();
        private static int _look = -1;

        internal static int Look
        {
            get
            {
                if (_look < 0) _look = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, DefaultLook), 0, LookCount - 1);
                return _look;
            }
        }

        internal static void Set(int look, bool persist = true)
        {
            _look = ((look % LookCount) + LookCount) % LookCount;
            if (!persist) return;
            PlayerPrefs.SetInt(PrefKey, _look);
            PlayerPrefs.Save();
        }

        internal static string GetLabel(int look)
        {
            switch (look)
            {
                case 1: return CrimsonLoc.Pick6("AMELIORE 1 - PEU DE DETAILS", "ENHANCED 1 - LOW DETAIL", "MEJORADO 1 - POCO DETALLE", "VERBESSERT 1 - WENIG DETAILS", "MIGLIORATO 1 - POCHI DETTAGLI", "MELHORADO 1 - POUCO DETALHE");
                case 2: return CrimsonLoc.Pick6("AMELIORE 2 - MEME DETAIL", "ENHANCED 2 - SAME DETAIL", "MEJORADO 2 - MISMO DETALLE", "VERBESSERT 2 - GLEICHE DETAILS", "MIGLIORATO 2 - STESSO DETTAGLIO", "MELHORADO 2 - MESMO DETALHE");
                case 3: return CrimsonLoc.Pick6("AMELIORE 3 - PLUS DE DETAILS", "ENHANCED 3 - MORE DETAIL", "MEJORADO 3 - MAS DETALLE", "VERBESSERT 3 - MEHR DETAILS", "MIGLIORATO 3 - PIU DETTAGLI", "MELHORADO 3 - MAIS DETALHE");
                case 4: return CrimsonLoc.Pick6("ELANCE 1 - PEU DE DETAILS", "SLENDER 1 - LOW DETAIL", "ESBELTO 1 - POCO DETALLE", "SCHLANK 1 - WENIG DETAILS", "SLANCIATO 1 - POCHI DETTAGLI", "ESGUIO 1 - POUCO DETALHE");
                case 5: return CrimsonLoc.Pick6("ELANCE 2 - MEME DETAIL", "SLENDER 2 - SAME DETAIL", "ESBELTO 2 - MISMO DETALLE", "SCHLANK 2 - GLEICHE DETAILS", "SLANCIATO 2 - STESSO DETTAGLIO", "ESGUIO 2 - MESMO DETALHE");
                case 6: return CrimsonLoc.Pick6("ELANCE 3 - PLUS DE DETAILS", "SLENDER 3 - MORE DETAIL", "ESBELTO 3 - MAS DETALLE", "SCHLANK 3 - MEHR DETAILS", "SLANCIATO 3 - PIU DETTAGLI", "ESGUIO 3 - MAIS DETALHE");
                case Cousin: return CrimsonLoc.Pick6("COUSIN AU PARAPLUIE", "UMBRELLA COUSIN", "PRIMO DEL PARAGUAS", "VETTER MIT SCHIRM", "CUGINO CON L'OMBRELLO", "PRIMO DO GUARDA-CHUVA");
                default: return CrimsonLoc.Pick6("CELUI DU DESIGN", "FROM THE DESIGN", "EL DEL DISENO", "VOM DESIGN", "QUELLO DEL DESIGN", "O DO DESIGN");
            }
        }

        /// <summary>Renvoie null quand le vampire du design doit rester affiche.</summary>
        internal static Sprite Get(int look, bool left, int runFrame, bool idle, bool charming, float time)
        {
            if (look <= 0 || look >= LookCount) return null;
            if (!idle) return GetCell(look, "course", runFrame, left);
            if (charming && look == Cousin) return GetCell(look, "seduction", Mathf.FloorToInt(time * SeductionFps), left);
            return GetCell(look, "attente", Mathf.FloorToInt(time * IdleFps), left);
        }

        internal const int KissLook = 3;
        internal const int KissFrames = 4;

        /// <summary>Pose du Baiser de Charme (main aux levres, puis bras tendu), dessinee pour l'Ameliore 3.</summary>
        internal static Sprite GetKiss(int frame, bool left)
        {
            Sprite dressed = VampireDressArt.GetWorn(VampireDressArt.Kiss, frame, left);
            return dressed != null ? dressed : GetCell(KissLook, "baiser", frame, left);
        }

        private static Sprite GetCell(int look, string anim, int frame, bool left)
        {
            string path = "Characters/Designs/design_v" + look + "_" + anim;
            Texture2D sheet = PixelArtCache.LoadArtTex(path);
            if (sheet == null || !sheet.isReadable)
            {
                if (MissingSheets.Add(path)) Debug.LogError("[CharacterDesign] Planche introuvable ou illisible : " + path);
                return null;
            }

            int cell = sheet.height; // cases carrees sur une seule ligne
            int count = Mathf.Max(1, sheet.width / cell);
            frame = ((frame % count) + count) % count;
            string key = path + "_" + frame + (left ? "_L" : "_R");
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Color[] src = sheet.GetPixels(frame * cell, 0, cell, cell);
            if (left)
            {
                for (int line = 0; line < cell; line++)
                    System.Array.Reverse(src, line * cell, cell);
            }
            Texture2D tex = PixelDraw.CreateBlank(cell, cell, FilterMode.Point);
            tex.SetPixels(src);
            tex.Apply();
            float feet = cell >= 84 ? 6f : 4f; // marge sous les pieds dans la planche
            Sprite sp = PixelDraw.ToSprite(tex, Ppu[look], new Vector2(0.5f, feet / cell));
            Cache[key] = sp;
            return sp;
        }
    }
}
