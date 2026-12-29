using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Dessins du Gel Glacial, modelises et animes dans Blender (planches GothicArt/FX/Powers/gel_*.png, 37,5 px par unite),
    /// decoupes une seule fois. Les images se lisent de gauche a droite puis de haut en bas.
    /// </summary>
    internal static class FreezeArt
    {
        internal const float Ppu = 37.5f;
        internal const int Narrow = 0; // humains
        internal const int Wide = 1;   // chiens, loups
        internal const int Giant = 2;  // loup alpha, boss

        // Prison : 0-3 naissance, 4 repos, 5-7 reflet qui passe, 8-10 fissures, 11-14 eclatement
        internal const int PrisonRest = 4;
        internal const int PrisonBurst = 11;
        internal const int PrisonBurstCount = 4;
        private const int PrisonFrames = 15;
        private const float PrisonBirthFrameSec = 0.045f;
        private const float PrisonGlintFrameSec = 0.07f;
        private const float PrisonGlintPeriod = 2.3f;
        private const float PrisonGroundPx = 16f;

        internal const int CrestKinds = 3;       // grands bouquets de l'onde
        internal const int SproutKinds = 2;      // petites pousses du sol
        internal const int CrestFrames = 8;      // jaillit, depasse, tient (3-4), se brise et rentre
        internal const int ShardKinds = 3;       // gros eclats
        internal const int ChipKinds = 3;        // petits eclats
        internal const int TumbleFrames = 8;     // un tour complet
        internal const int PuffFrames = 6;
        internal const int GroundGrow = 14;
        internal const int GroundMelt = 10;

        private static readonly string[] PrisonNames = { "prison_etroite", "prison_large", "prison_geante" };
        // Demi-largeur et hauteur de la glace, en unites (depart des eclats)
        private static readonly Vector2[] PrisonExtents = { new Vector2(0.95f, 2.2f), new Vector2(1.55f, 2.2f), new Vector2(1.80f, 2.7f) };

        private static readonly Sprite[][] Backs = new Sprite[3][];
        private static readonly Sprite[][] Fronts = new Sprite[3][];
        private static Sprite[] _crest, _tumble, _puff, _casing, _flakes, _ground;
        private static Sprite _preview;

        internal static Sprite PrisonBack(int size, int frame) => Prison(Backs, "_arriere", size)[Mathf.Clamp(frame, 0, PrisonFrames - 1)];
        internal static Sprite PrisonFront(int size, int frame) => Prison(Fronts, "_avant", size)[Mathf.Clamp(frame, 0, PrisonFrames - 1)];
        internal static Vector2 PrisonExtent(int size) => PrisonExtents[size];

        /// <summary>Image de la prison selon l'age de la glace, l'etape de fissure et un decalage propre a chaque ennemi.</summary>
        internal static int PrisonFrame(float age, int crackStage, float offset)
        {
            int birth = Mathf.FloorToInt(age / PrisonBirthFrameSec);
            if (birth < PrisonRest) return Mathf.Max(0, birth);
            if (crackStage > 0) return PrisonRest + 3 + Mathf.Min(crackStage, 3);
            float glint = Mathf.Repeat(age + offset, PrisonGlintPeriod);
            return glint < PrisonGlintFrameSec * 3f ? PrisonRest + 1 + Mathf.FloorToInt(glint / PrisonGlintFrameSec) : PrisonRest;
        }

        internal static Sprite Crest(int kind, int frame) => Get(ref _crest, "crete", 8, 5, 8f)[Wrap(kind, 5) * CrestFrames + Mathf.Clamp(frame, 0, CrestFrames - 1)];
        internal static Sprite Tumble(int kind, int frame) => Get(ref _tumble, "eclats", 8, 6, -1f)[Wrap(kind, 6) * TumbleFrames + Wrap(frame, TumbleFrames)];
        internal static Sprite Shard(int i) => Tumble(Wrap(i, ShardKinds), i * 3);
        internal static Sprite Chip(int i) => Tumble(ShardKinds + Wrap(i, ChipKinds), i * 3);
        internal static Sprite Puff(int kind, int frame) => Get(ref _puff, "poudrin", 7, 2, 6f)[Wrap(kind, 2) * 7 + Mathf.Clamp(frame, 0, PuffFrames - 1)];
        internal static Sprite Flake(int i) => Get(ref _flakes, "flocons", 2, 1, -1f)[Wrap(i, 2)];
        internal static Sprite Ground(int frame) => Get(ref _ground, "sol", 4, 6, -1f)[Mathf.Clamp(frame, 0, GroundGrow + GroundMelt - 1)];

        /// <summary>Gangue d'un carreau : 0-1 naissance, 2 repos, 3 reflet, 4 fissure.</summary>
        internal static Sprite Casing(float age, bool cracked, float offset)
        {
            Sprite[] set = Get(ref _casing, "gangue", 5, 1, -1f);
            int birth = Mathf.FloorToInt(age / 0.05f);
            if (birth < 2) return set[Mathf.Max(0, birth)];
            if (cracked) return set[4];
            return set[Mathf.Repeat(age + offset, PrisonGlintPeriod) < 0.10f ? 3 : 2];
        }

        /// <summary>Prison au repos recadree au plus pres, pour l'apercu du menu.</summary>
        internal static Sprite PrisonPreview()
        {
            if (_preview != null) return _preview;
            Sprite rest = PrisonFront(Narrow, PrisonRest);
            if (rest == null) return null;
            Rect r = rest.rect;
            _preview = Sprite.Create(rest.texture, new Rect(r.x + 14f, r.y + 6f, r.width - 28f, 88f), new Vector2(0.5f, 0.12f), Ppu, 0, SpriteMeshType.FullRect);
            return _preview;
        }

        private static int Wrap(int i, int n) => ((i % n) + n) % n;

        private static Sprite[] Prison(Sprite[][] sets, string layer, int size)
        {
            if (sets[size] == null) sets[size] = Slice(PrisonNames[size] + layer, 8, 2, PrisonGroundPx);
            return sets[size];
        }

        private static Sprite[] Get(ref Sprite[] set, string name, int cols, int rows, float footPx)
        {
            if (set == null) set = Slice(name, cols, rows, footPx);
            return set;
        }

        // footPx < 0 : pivot au centre, sinon au sol. Lignes numerotees de haut en bas.
        private static Sprite[] Slice(string name, int cols, int rows, float footPx)
        {
            Sprite[] set = new Sprite[cols * rows];
            Texture2D tex = PixelArtCache.LoadArtTex("FX/Powers/gel_" + name);
            if (tex == null)
            {
                Debug.LogError("[FreezeArt] Planche introuvable : gel_" + name);
                return set;
            }
            float w = tex.width / (float)cols, h = tex.height / (float)rows;
            Vector2 pivot = new Vector2(0.5f, footPx < 0f ? 0.5f : footPx / h);
            for (int i = 0; i < set.Length; i++)
            {
                Rect r = new Rect((i % cols) * w, tex.height - (i / cols + 1) * h, w, h);
                set[i] = Sprite.Create(tex, r, pivot, Ppu, 0, SpriteMeshType.FullRect);
            }
            return set;
        }
    }
}
