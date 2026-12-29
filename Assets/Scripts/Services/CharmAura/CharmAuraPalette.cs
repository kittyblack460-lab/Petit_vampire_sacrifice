using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Couleurs de l'anneau de ronces : cinq paliers (lune, violet, rose, cramoisi, cramoisi et or)
    /// ramenes a la palette du vampire Enhanced, plus une version argent pour les teintes de l'armoire.
    /// </summary>
    internal struct CharmAuraPalette
    {
        internal const int StemD = 0, StemM = 1, StemL = 2;
        internal const int VineD = 3, VineM = 4, VineL = 5;
        internal const int LeafD = 6, LeafM = 7, LeafL = 8;
        internal const int Tip = 9;
        internal const int Rose1 = 10, Rose2 = 11, Rose3 = 12, Rose4 = 13, RoseHeart = 14;
        internal const int Veil = 15;
        internal const int InkTone = 16;
        internal const int Count = 17;

        internal static readonly Color32 Ink = new Color32(0x0D, 0x05, 0x14, 205);
        internal static readonly Color32 InkSolid = new Color32(0x0D, 0x05, 0x14, 255);

        private static readonly float[] Stops = { 0f, 0.25f, 0.50f, 0.78f, 1f };

        //                                        tige                       seconde ronce              feuilles                   pointe   rose                                        voile
        private static readonly int[][] Tones =
        {
            new[] { 0x3A4690, 0x6C82DC, 0xB4CBFF, 0x34407F, 0x5468B8, 0x8FA9F0, 0x2C3873, 0x4C63B4, 0x86A2EC, 0xDCE7FF, 0x2B3A86, 0x4F6FD6, 0x86A8FF, 0xDDE9FF, 0xFFFFFF, 0x5B78E8, 0x0D0514 },
            new[] { 0x4A2F86, 0x8E6BD8, 0xCDB6FF, 0x43305C, 0x6C52A8, 0xA48BE0, 0x3A2A6A, 0x6450A8, 0x9C88E4, 0xE9DCFF, 0x4B2A8E, 0x7C52D0, 0xB08AFA, 0xEADDFF, 0xFFFFFF, 0x8A63E6, 0x0D0514 },
            new[] { 0x6A1F5E, 0xC0509C, 0xFF9FD0, 0x5E2A62, 0x94488C, 0xD67CBC, 0x43305C, 0x765296, 0xAE88CC, 0xFFD3E6, 0x7A1650, 0xC93A86, 0xF772B0, 0xFFD3E6, 0xFFF0F4, 0xE0569E, 0x0D0514 },
            new[] { 0x6E1236, 0xD22847, 0xFF7C90, 0x5C1838, 0x9C3450, 0xDE7486, 0x3E1030, 0x7E1C45, 0xB84A70, 0xFFC0B8, 0x881337, 0xB8183B, 0xE62950, 0xFF9CAA, 0xFFD873, 0xE62950, 0x0D0514 },
            new[] { 0x7A1030, 0xDC2A4C, 0xFF8496, 0x5C1430, 0xA03248, 0xEDB45A, 0x500D2A, 0x881337, 0xC44062, 0xFFD873, 0x881337, 0xB8183B, 0xE62950, 0xFFA6AE, 0xFFD873, 0xE62950, 0x0D0514 },
        };

        private static readonly int[] Silver =
            { 0x6E6684, 0xB9B0CE, 0xFFFFFF, 0x5E5674, 0x9A90B2, 0xDCD5EA, 0x574F6C, 0x8D84A6, 0xCBC3DC, 0xFFFFFF, 0x6A6280, 0xA59CBC, 0xDAD3E8, 0xFFFFFF, 0xFFFFFF, 0xE8E2F2, 0x0D0514 };

        internal Color32[] C;

        internal static CharmAuraPalette Sample(float power01, bool silver)
        {
            CharmAuraPalette p;
            p.C = new Color32[Count];
            float t = Mathf.Clamp01(power01);
            int i = 0;
            while (i < Stops.Length - 2 && t > Stops[i + 1]) i++;
            float k = Mathf.Clamp01((t - Stops[i]) / (Stops[i + 1] - Stops[i]));
            for (int c = 0; c < Count; c++)
                p.C[c] = silver ? Rgb(Silver[c]) : Color32.Lerp(Rgb(Tones[i][c]), Rgb(Tones[i + 1][c]), k);
            return p;
        }

        private static Color32 Rgb(int hex)
        {
            return new Color32((byte)(hex >> 16), (byte)((hex >> 8) & 255), (byte)(hex & 255), 255);
        }
    }
}
