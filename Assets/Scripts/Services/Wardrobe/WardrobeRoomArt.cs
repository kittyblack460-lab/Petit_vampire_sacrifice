using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Images de la salle du vestiaire, modelisee en 3D dans Blender puis reduite en pixels (240 x 320).
    /// salle_lumieres.png : une image par source de lumiere (racine carree, 255 = 4), plus les masques vitres / miroir / fiole.
    /// rideauG, rideauD, lustre : memes lumieres pour les zones animees (images en colonnes, lumieres en lignes).
    /// palette.png : table 64 x 64 x 64 qui ramene chaque couleur a la palette commune.
    /// Dans les tableaux, la ligne 0 est en bas, comme dans les textures Unity.
    /// </summary>
    internal static class WardrobeRoomArt
    {
        public const int Width = 240;
        public const int Height = 320;
        public const int LightCount = 7;
        public const int SkyWidth = 96;
        public const int SkyHeight = 80;
        public const int One = 1024;            // valeur entiere d'une lumiere egale a 1

        internal sealed class Zone
        {
            public int X, Top, W, H, Frames;
            public ushort[][] Data;             // [image * LightCount + lumiere][pixel * 3]
        }

        internal sealed class Strip
        {
            public int CellW, CellH, Frames, SheetW;
            public Color32[] Px;
        }

        public static ushort[][] Lights { get; private set; }
        public static Color32[] Masks { get; private set; }
        public static Color32[] Palette { get; private set; }
        public static ushort[] Tone { get; private set; }
        public static int[] Sky { get; private set; }
        public static Zone CurtainLeft { get; private set; }
        public static Zone CurtainRight { get; private set; }
        public static Zone Chandelier { get; private set; }
        public static Strip TorchFlame { get; private set; }
        public static Strip CandleFlame { get; private set; }
        public static Strip Bat { get; private set; }
        public static Strip BatShadow { get; private set; }
        public static Strip Petal { get; private set; }
        public static Strip Clouds { get; private set; }
        public static Strip Mist { get; private set; }

        private static bool _tried;
        private static bool _ready;

        public static bool Load()
        {
            if (_tried) return _ready;
            _tried = true;
            Color32[] atlas = Read("salle_lumieres", 960, 640);
            Color32[] lut = Read("palette", 512, 512);
            Color32[] sky = Read("ciel", SkyWidth, SkyHeight);
            if (atlas == null || lut == null || sky == null) return false;

            ushort[] decode = new ushort[256];
            for (int i = 0; i < 256; i++) decode[i] = (ushort)Mathf.RoundToInt(i / 255f * (i / 255f) * 4f * One);

            Lights = new ushort[LightCount][];
            for (int l = 0; l < LightCount; l++)
                Lights[l] = Decode(atlas, 960, l % 4 * Width, (1 - l / 4) * Height, Width, Height, decode);
            Masks = new Color32[Width * Height];
            for (int y = 0; y < Height; y++) System.Array.Copy(atlas, y * 960 + 720, Masks, y * Width, Width);

            // palette.png est ecrite de haut en bas : on remet l'indice r * 4096 + v * 64 + b dans l'ordre
            Palette = new Color32[512 * 512];
            for (int y = 0; y < 512; y++) System.Array.Copy(lut, (511 - y) * 512, Palette, y * 512, 512);

            Tone = new ushort[16 * One];
            for (int i = 0; i < Tone.Length; i++)
            {
                float x = Mathf.Pow(i / (float)One, 1.12f);
                Tone[i] = (ushort)Mathf.RoundToInt(Mathf.Pow(Mathf.Clamp01(x * 1.9f / (x * 1.25f + 0.62f)), 1f / 2.05f) * 1023f);
            }

            Sky = new int[SkyWidth * SkyHeight * 3];
            for (int i = 0; i < sky.Length; i++)
            {
                Sky[i * 3] = ToLinear(sky[i].r);
                Sky[i * 3 + 1] = ToLinear(sky[i].g);
                Sky[i * 3 + 2] = ToLinear(sky[i].b);
            }

            CurtainLeft = ReadZone("rideauG", 48, 36, 38, 136, 8, decode);
            CurtainRight = ReadZone("rideauD", 154, 36, 38, 136, 8, decode);
            Chandelier = ReadZone("lustre", 86, 0, 68, 62, 12, decode);
            TorchFlame = ReadStrip("flamme_torche", 40, 40);
            CandleFlame = ReadStrip("flamme_bougie", 24, 24);
            Bat = ReadStrip("chauve_souris", 32, 32);
            BatShadow = ReadStrip("chauve_ombre", 32, 32);
            Petal = ReadStrip("petale", 16, 16);
            Clouds = ReadStrip("nuages", 160, 40);
            Mist = ReadStrip("brume", 256, 40);
            _ready = CurtainLeft != null && CurtainRight != null && Chandelier != null && TorchFlame != null && CandleFlame != null
                && Bat != null && BatShadow != null && Petal != null && Clouds != null && Mist != null;
            return _ready;
        }

        private static int ToLinear(byte b) => Mathf.RoundToInt(Mathf.GammaToLinearSpace(b / 255f) * One);

        private static Color32[] Read(string name, int w, int h)
        {
            Texture2D tex = Resources.Load<Texture2D>("GothicArt/World/Wardrobe/" + name);
            if (tex != null && tex.isReadable && (w == 0 || tex.width == w && tex.height == h))
            {
                Color32[] px = tex.GetPixels32();
                Resources.UnloadAsset(tex);
                return px;
            }
            Debug.LogError("[Wardrobe] Image de la salle introuvable ou illisible : " + name);
            return null;
        }

        private static ushort[] Decode(Color32[] src, int srcW, int x0, int y0, int w, int h, ushort[] decode)
        {
            ushort[] dst = new ushort[w * h * 3];
            for (int y = 0, d = 0; y < h; y++)
            {
                int s = (y0 + y) * srcW + x0;
                for (int x = 0; x < w; x++, s++)
                {
                    Color32 c = src[s];
                    dst[d++] = decode[c.r];
                    dst[d++] = decode[c.g];
                    dst[d++] = decode[c.b];
                }
            }
            return dst;
        }

        private static Zone ReadZone(string name, int x, int top, int w, int h, int frames, ushort[] decode)
        {
            Color32[] px = Read(name, w * frames, h * LightCount);
            if (px == null) return null;
            Zone z = new Zone { X = x, Top = top, W = w, H = h, Frames = frames, Data = new ushort[frames * LightCount][] };
            for (int f = 0; f < frames; f++)
                for (int l = 0; l < LightCount; l++)
                    z.Data[f * LightCount + l] = Decode(px, w * frames, f * w, (LightCount - 1 - l) * h, w, h, decode);
            return z;
        }

        private static Strip ReadStrip(string name, int cellW, int cellH)
        {
            Texture2D tex = Resources.Load<Texture2D>("GothicArt/World/Wardrobe/" + name);
            int sheetW = tex != null ? tex.width : 0;
            Color32[] px = Read(name, 0, 0);
            return px == null ? null : new Strip { CellW = cellW, CellH = cellH, SheetW = sheetW, Frames = Mathf.Max(1, sheetW / cellW), Px = px };
        }
    }
}
