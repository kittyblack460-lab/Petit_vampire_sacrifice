using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Dessins de l'Invisibilite : brume rendue dans Blender (_blender/brume, _blender/volutes), eclats et point d'interrogation,
    /// tous a 37,5 pixels par unite, et choix du shader. La carte de verre du corps est dans InvisGlassMap.
    /// </summary>
    internal static class InvisVeilArt
    {
        internal const float Ppu = 37.5f;
        internal const int VoluteFrames = 8;
        internal const int VoluteKinds = 3;
        internal const int ShroudFrames = 10;
        internal const int AirSize = 48;
        private const int VoluteSize = 48;
        private const int ShroudW = 128;
        private const int ShroudH = 112;
        private const float FootRow = 12f; // rang des pieds dans les planches de brume

        private static Sprite[] _volutes;
        private static Sprite[] _shroud;
        private static readonly Sprite[] Motes = new Sprite[3];
        private static Sprite _question;
        private static Sprite _airCell;
        private static Material _bodyMat;
        private static Material _glassMat;
        private static Material _glassLiteMat;
        private static Material _airMat;
        private static bool _materialsTried;

        /// <summary>Part du corps qui a encore sa couleur (metamorphose).</summary>
        internal static Material BodyMaterial { get { EnsureMaterials(); return _bodyMat; } }

        /// <summary>Verre : avec refraction si possible, sinon version legere. Null si aucun des deux.</summary>
        internal static Material GlassMaterial
        {
            get
            {
                EnsureMaterials();
                return CanRefract ? _glassMat : _glassLiteMat;
            }
        }

        /// <summary>Null quand la refraction est coupee : pas d'ondulation de l'air.</summary>
        internal static Material AirMaterial { get { EnsureMaterials(); return CanRefract ? _airMat : null; } }

        // La capture d'ecran est evitee sur le web et avec les effets Reduit ou Desactive
        private static bool CanRefract => _glassMat != null
            && Application.platform != RuntimePlatform.WebGLPlayer
            && CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow;

        private static void EnsureMaterials()
        {
            if (_materialsTried) return;
            _materialsTried = true;
            _bodyMat = LoadMaterial("CrimsonInvisVeil");
            _glassMat = LoadMaterial("CrimsonInvisGlass");
            _glassLiteMat = LoadMaterial("CrimsonInvisGlassLite");
            _airMat = LoadMaterial("CrimsonInvisGlass");
            if (_airMat == null) return;
            _airMat.SetFloat("_Air", 1f);
            _airMat.SetVector("_Glass", new Vector4(0f, Ppu, 1f, 0f));
        }

        private static Material LoadMaterial(string shader)
        {
            Shader sh = Resources.Load<Shader>("GothicArt/Shaders/" + shader);
            if (sh == null || !sh.isSupported) return null;
            return new Material(sh) { name = shader, hideFlags = HideFlags.HideAndDontSave };
        }

        private static bool[] ReadBody(Sprite src, out int w, out int h)
        {
            Color32[] px = InvisGlassMap.ReadPixels(src, out w, out h);
            if (px == null) return null;
            bool[] body = new bool[px.Length];
            for (int i = 0; i < px.Length; i++) body[i] = px[i].a >= PainterMath.BodyAlpha;
            return body;
        }

        /// <summary>
        /// Point juste a cote du sommet de la tete, par rapport au pivot, en unites. Si la tete n'est pas au milieu
        /// (loup), le cote est celui de la tete ; sinon celui demande.
        /// </summary>
        internal static Vector2 GetHeadSide(Sprite src, ref float side)
        {
            bool[] body = ReadBody(src, out int w, out int h);
            Bounds b = src.bounds;
            if (body == null) return new Vector2(b.center.x + b.extents.x * 0.5f * side, b.max.y - b.size.y * 0.12f);

            int top = -1, bottom = h, left = w, right = 0;
            for (int i = 0; i < body.Length; i++)
            {
                if (!body[i]) continue;
                top = i / w;
                if (bottom == h) bottom = i / w;
                left = Mathf.Min(left, i % w);
                right = Mathf.Max(right, i % w);
            }
            if (top < 0) return new Vector2(0.3f * side, 1.5f);

            int from = top - Mathf.Max(1, (top - bottom) / 5); // la tete : le cinquieme du haut
            int headLeft = w, headRight = 0;
            for (int i = from * w; i < (top + 1) * w; i++)
            {
                if (!body[i]) continue;
                headLeft = Mathf.Min(headLeft, i % w);
                headRight = Mathf.Max(headRight, i % w);
            }
            float shift = (headLeft + headRight - left - right) * 0.5f;
            if (Mathf.Abs(shift) > (right - left) * 0.12f) side = Mathf.Sign(shift);
            float edge = side > 0f ? headRight + 1f : headLeft;
            return new Vector2(edge - src.pivot.x, top - src.pivot.y) / src.pixelsPerUnit;
        }

        internal static Sprite GetVolute(int kind, int frame)
        {
            if (_volutes == null) _volutes = Slice("FX/Powers/invis_volutes", VoluteFrames, VoluteKinds, VoluteSize, VoluteSize, 5f);
            return _volutes[Mathf.Clamp(kind, 0, VoluteKinds - 1) * VoluteFrames + Mathf.Clamp(frame, 0, VoluteFrames - 1)];
        }

        /// <summary>Brume qui enveloppe le corps ; la moitie qui passe derriere lui et celle qui passe devant.</summary>
        internal static Sprite GetShroud(bool front, int frame)
        {
            if (_shroud == null) _shroud = Slice("FX/Powers/invis_brume", ShroudFrames, 2, ShroudW, ShroudH, FootRow);
            return _shroud[(front ? ShroudFrames : 0) + Mathf.Clamp(frame, 0, ShroudFrames - 1)];
        }

        private static Sprite[] Slice(string path, int cols, int rows, int w, int h, float foot)
        {
            Sprite[] list = new Sprite[cols * rows];
            Texture2D sheet = PixelArtCache.LoadArtTex(path);
            if (sheet == null) return list;
            for (int i = 0; i < list.Length; i++)
            {
                Rect r = new Rect(i % cols * w, sheet.height - (i / cols + 1) * h, w, h);
                list[i] = Sprite.Create(sheet, r, new Vector2(0.5f, foot / h), Ppu, 0, SpriteMeshType.FullRect);
            }
            return list;
        }

        /// <summary>Surface vide sur laquelle le shader dessine l'ondulation de l'air.</summary>
        internal static Sprite GetAirCell()
        {
            if (_airCell != null) return _airCell;
            Texture2D tex = PixelDraw.CreateBlank(AirSize, AirSize, FilterMode.Point);
            tex.Apply(false);
            _airCell = Sprite.Create(tex, new Rect(0, 0, AirSize, AirSize), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            return _airCell;
        }

        /// <summary>Eclat de brume : petit losange de 3, 2 puis 1 pixel.</summary>
        internal static Sprite GetMote(int step)
        {
            step = Mathf.Clamp(step, 0, 2);
            if (Motes[step] != null) return Motes[step];
            Texture2D tex = PixelDraw.CreateBlank(4, 4, FilterMode.Point);
            Color core = new Color(0.925f, 1f, 0.98f, 1f);
            Color rim = new Color(0.60f, 0.965f, 0.894f, 1f);
            if (step == 0)
            {
                tex.SetPixel(1, 0, rim); tex.SetPixel(0, 1, rim); tex.SetPixel(2, 1, core); tex.SetPixel(1, 2, core);
                tex.SetPixel(1, 1, core);
            }
            else
            {
                tex.SetPixel(1, 1, step == 1 ? core : rim);
                if (step == 1) { tex.SetPixel(1, 0, rim); tex.SetPixel(0, 1, rim); tex.SetPixel(0, 0, rim); }
            }
            Motes[step] = PixelDraw.ToSprite(tex, Ppu, new Vector2(0.375f, 0.375f));
            return Motes[step];
        }

        private static readonly string[] QuestionRows =
        {
            "...ooooo...",
            "..oPPPPTo..",
            ".oPPPTTTTo.",
            "oPPTo.oTTTo",
            "oPTo...oTTo",
            ".oo...oTTTo",
            ".....oTTTo.",
            "....oTTTo..",
            "...oTTDo...",
            "...oTTo....",
            "...oTDo....",
            "....oo.....",
            "...ooo.....",
            "..oPTTo....",
            "..oTDDo....",
            "...ooo.....",
        };

        internal static Sprite GetQuestion()
        {
            if (_question != null) return _question;
            int h = QuestionRows.Length, w = QuestionRows[0].Length;
            Texture2D tex = PixelDraw.CreateBlank(w, h, FilterMode.Point);
            Color ink = new Color(0.055f, 0.13f, 0.19f, 1f);
            Color pearl = new Color(0.925f, 1f, 0.98f, 1f);
            Color teal = new Color(0.60f, 0.965f, 0.894f, 1f);
            Color deep = new Color(0.31f, 0.75f, 0.72f, 1f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    char c = QuestionRows[h - 1 - y][x];
                    if (c == '.') continue;
                    tex.SetPixel(x, y, c == 'o' ? ink : (c == 'P' ? pearl : (c == 'T' ? teal : deep)));
                }
            }
            _question = PixelDraw.ToSprite(tex, Ppu, new Vector2(0.5f, 0f));
            return _question;
        }
    }
}
