using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Dessins du Temps Ralenti (GothicArt/FX/Powers/ralenti_*.png), a la finesse du vampire :
    /// 37,5 pixels par unite, bords nets. Chaque case est decoupee une seule fois.
    /// </summary>
    internal static class SlowMoArt
    {
        internal const float Ppu = 37.5f;

        internal const int HandStepDeg = 3;
        private const int HandCells = 360 / HandStepDeg; // les 120 positions sont rendues : la lune eclaire toujours du meme cote
        internal const int GearFrames = 20;              // boucle parfaite : 4 dents d'avance
        internal const int FlashFrames = 8;
        internal const int WatchFrames = 24;
        internal const int WaveFrames = 12;
        internal const int DashStages = 4;

        // Centre de chaque chiffre romain par rapport au centre du cadran, en pixels (XII, I, II...)
        private static readonly Vector2[] NumeralOffsets =
        {
            new Vector2(0f, 102f), new Vector2(51f, 88f), new Vector2(88f, 51f),
            new Vector2(102f, 0f), new Vector2(88f, -51f), new Vector2(51f, -88f),
            new Vector2(0f, -102f), new Vector2(-51f, -88f), new Vector2(-88f, -51f),
            new Vector2(-102f, 0f), new Vector2(-88f, 51f), new Vector2(-51f, 88f)
        };

        private static readonly Sprite[] Dial = new Sprite[1];
        private static readonly Sprite[] Gears = new Sprite[GearFrames];
        private static readonly Sprite[] Flashes = new Sprite[FlashFrames];
        private static readonly Sprite[] Hands = new Sprite[HandCells];
        private static readonly Sprite[] Numerals = new Sprite[12];
        private static readonly Sprite[] Watches = new Sprite[WatchFrames];
        private static readonly Sprite[] Waves = new Sprite[WaveFrames];
        private static readonly Sprite[] Dashes = new Sprite[DashStages];
        private static readonly Sprite[] Sparks = new Sprite[2];

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        internal static Sprite GetDial() => Cell(Dial, 0, "cadran", 276, 276, 1, Middle);

        /// <summary>Les trois roues de la rosace, toujours engrenees.</summary>
        internal static Sprite GetGears(float phase) =>
            Cell(Gears, Mathf.FloorToInt(Mathf.Repeat(phase, GearFrames)) % GearFrames, "engrenages", 96, 96, GearFrames, Middle);

        internal static Sprite GetFlash(int frame) => Cell(Flashes, Mathf.Clamp(frame, 0, FlashFrames - 1), "eclat", 160, 160, FlashFrames, Middle);

        /// <summary>Aiguille pour un angle horaire (0 = midi). Le pivot change de coin a chaque quart de tour.</summary>
        internal static Sprite GetHand(float clockwiseDeg)
        {
            int step = Mathf.RoundToInt(clockwiseDeg / HandStepDeg) % HandCells;
            if (step < 0) step += HandCells;
            int quarter = step / (HandCells / 4);
            const float near = 30f / 126f, far = 96f / 126f;
            return Cell(Hands, step, "aiguille", 126, 126, 16, new Vector2(quarter < 2 ? near : far, quarter == 0 || quarter == 3 ? near : far));
        }

        internal static Sprite GetLitNumeral(int hour, out Vector2 offset)
        {
            hour = ((hour % 12) + 12) % 12;
            offset = NumeralOffsets[hour] / Ppu;
            return Cell(Numerals, hour, "chiffres", 40, 24, 12, Middle);
        }

        internal static Sprite GetWatch(float clockwiseDeg)
        {
            int f = Mathf.RoundToInt(clockwiseDeg / (360f / WatchFrames)) % WatchFrames;
            if (f < 0) f += WatchFrames;
            return Cell(Watches, f, "montre", 25, 30, WatchFrames, Middle);
        }

        /// <summary>Un quart de l'onde : a afficher quatre fois, tourne de 90 degres.</summary>
        internal static Sprite GetWaveQuarter(int frame) =>
            Cell(Waves, Mathf.Clamp(frame, 0, WaveFrames - 1), "onde", 256, 256, 8, Vector2.zero);

        internal static Sprite GetTimeDash(int stage) =>
            Cell(Dashes, Mathf.Clamp(stage, 0, DashStages - 1), "traits", 20, 10, DashStages, Middle);

        internal static Sprite GetSpark(bool small)
        {
            Sprite sp = Cell(Sparks, small ? 1 : 0, "eclats", 12, 12, 2, new Vector2(5.5f / 12f, 6.5f / 12f));
            return sp != null ? sp : VfxSpriteAtlas.GetChronoSparkSprite();
        }

        internal static Material LoadMaterial(string shader, string sheet)
        {
            Shader sh = Resources.Load<Shader>("GothicArt/Shaders/" + shader);
            if (sh == null || !sh.isSupported) return null;
            Material m = new Material(sh) { name = shader, hideFlags = HideFlags.HideAndDontSave };
            if (sheet != null) m.mainTexture = PixelArtCache.LoadArtTex("FX/Powers/ralenti_" + sheet);
            return m;
        }

        internal static Material LoadSandMaterial()
        {
            Shader sh = Shader.Find("Sprites/Default");
            Texture2D tex = PixelArtCache.LoadArtTex("FX/Powers/ralenti_sable");
            return sh == null || tex == null ? null : new Material(sh) { name = "SlowMoSand", mainTexture = tex, hideFlags = HideFlags.HideAndDontSave };
        }

        private static Sprite Cell(Sprite[] cache, int index, string sheet, int w, int h, int columns, Vector2 pivot)
        {
            if (cache[index] != null) return cache[index];
            Texture2D tex = PixelArtCache.LoadArtTex("FX/Powers/ralenti_" + sheet);
            if (tex == null) return null;
            int x = (index % columns) * w;
            int y = tex.height - (index / columns + 1) * h;
            cache[index] = Sprite.Create(tex, new Rect(x, y, w, h), pivot, Ppu, 0, SpriteMeshType.FullRect);
            return cache[index];
        }
    }
}
