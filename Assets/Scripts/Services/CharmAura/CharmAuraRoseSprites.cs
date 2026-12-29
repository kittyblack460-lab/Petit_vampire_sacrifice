using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Roses de l'anneau, modelisees dans Blender : du bouton ferme a la fleur ouverte, puis un eclat.
    /// Une seule petite planche, recoloree sur place a chaque changement de palier.
    /// Ligne 0 = petite rose, ligne 1 = grande rose, ligne 2 = lueurs.
    /// </summary>
    internal static class CharmAuraRoseSprites
    {
        internal const int Cell = CharmAuraArt.RoseCell;
        internal const int Frames = CharmAuraArt.RoseFrames;
        internal const int Burst = Frames - 1;
        internal const int Rows = 3;
        internal const int Width = Cell * Frames;
        internal const int Height = Cell * Rows;

        internal static void Paint(Color32[] dst, CharmAuraPalette pal)
        {
            System.Array.Clear(dst, 0, dst.Length);
            byte[] tones = CharmAuraArt.Roses;
            for (int row = 0; row < 2; row++)
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        byte tone = tones[(row * Cell + Cell - 1 - y) * Width + x];
                        if (tone != CharmAuraArt.Empty) dst[(row * Cell + y) * Width + x] = pal.C[tone];
                    }
            for (int f = 0; f < 4; f++) Spark(dst, f, 2, pal);
        }

        // Lueur qui glisse le long des ronces : un point, une petite croix, une etoile
        private static void Spark(Color32[] dst, int frame, int row, CharmAuraPalette pal)
        {
            int arm = frame == 0 ? 0 : frame <= 2 ? frame : 3;
            int cx = frame * Cell + Cell / 2;
            int cy = row * Cell + Cell / 2;
            Color32 core = pal.C[CharmAuraPalette.Rose4];
            Color32 edge = pal.C[CharmAuraPalette.Tip];
            for (int i = arm; i >= 0; i--)
            {
                Color32 c = i <= 1 ? core : edge;
                c.a = (byte)(i <= 1 ? 255 : 150);
                dst[cy * Width + cx + i] = c;
                dst[cy * Width + cx - i] = c;
                dst[(cy + i) * Width + cx] = c;
                dst[(cy - i) * Width + cx] = c;
            }
        }
    }
}
