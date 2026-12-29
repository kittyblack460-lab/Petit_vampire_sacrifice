using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Enroule la bande de ronces rendue dans Blender autour du cercle, en vrais pixels (37,5 px par unite).
    /// L'eclairage est choisi selon l'angle : la lune reste en haut a droite tout autour de l'anneau.
    /// Seules les cases traversees par l'anneau existent en memoire : l'interieur du cercle ne coute rien.
    /// </summary>
    internal sealed class CharmAuraPainter
    {
        internal const float Ppu = 37.5f;
        internal const int Tile = 30;                        // pixels utiles d'une case
        internal const int Stride = Tile + 2;                // avec un bord recopie des cases voisines
        internal const int AtlasCols = 16;
        internal const int AtlasSize = Stride * AtlasCols;   // 512 px de large
        internal const int MaxTiles = AtlasCols * AtlasCols * 2; // 512 x 1024 au plus

        internal struct RoseSlot
        {
            public int X, Y;        // centre, en pixels depuis le vampire
            public float Angle;
            public bool Large;
            public int OpenFrame;   // floraison maximale (0 bouton, 5 fleur ouverte)
        }

        internal readonly List<Vector2Int> Tiles = new List<Vector2Int>(256);  // coin bas gauche, en cases
        internal readonly List<RoseSlot> Roses = new List<RoseSlot>(48);
        internal Color32[] Pixels = new Color32[AtlasSize * AtlasSize];
        internal int AtlasHeight = AtlasSize;
        internal float RadiusPx;

        private int[] _map = new int[0];
        private int _mapHalf;
        private int _mapDim;
        private readonly List<int> _layerPos = new List<int>(8192);
        private readonly List<Color32> _layerCol = new List<Color32>(8192);
        private CharmAuraPalette _pal;

        private const int Off = 4096;
        private const float HaloWidth = 12f;

        internal void Paint(float radiusWorld, float power01, CharmAuraPalette pal)
        {
            _pal = pal;
            RadiusPx = Mathf.Max(24f, radiusWorld * Ppu);
            Begin(RadiusPx);

            float p = Mathf.Clamp01(power01);
            int tier = p < 0.12f ? 0 : p < 0.40f ? 1 : p < 0.70f ? 2 : 3;

            // Un motif = une rose et la ronce qui l'entoure, soit une longueur de bande (etiree de quelques % au plus).
            int motifs = Mathf.Max(4, Mathf.RoundToInt(Mathf.PI * 2f * RadiusPx / CharmAuraArt.StripLength));

            PaintHalo();
            PaintBrambles(motifs, tier);

            for (int i = 0; i < motifs; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / motifs;
                RoseSlot r;
                r.X = Mathf.RoundToInt(Mathf.Cos(a) * (RadiusPx + 1f));
                r.Y = Mathf.RoundToInt(Mathf.Sin(a) * (RadiusPx + 1f));
                r.Angle = a;
                r.Large = tier >= 2 && (i & 1) == 0;
                r.OpenFrame = tier == 0 ? 1 : tier == 1 ? 3 : 5;
                Roses.Add(r);
            }
            FillBorders();
        }

        // Recopie autour de chaque case un pixel de ses voisines : aucune couture si l'image est lissee.
        private void FillBorders()
        {
            for (int i = 0; i < Tiles.Count; i++)
            {
                int bx = (i % AtlasCols) * Stride, by = (i / AtlasCols) * Stride;
                int gx = (Tiles[i].x + _mapHalf) * Tile - 1, gy = (Tiles[i].y + _mapHalf) * Tile - 1;
                for (int k = 0; k < Stride; k++)
                {
                    Pixels[by * AtlasSize + bx + k] = Read(gx + k, gy);
                    Pixels[(by + Stride - 1) * AtlasSize + bx + k] = Read(gx + k, gy + Stride - 1);
                    Pixels[(by + k) * AtlasSize + bx] = Read(gx, gy + k);
                    Pixels[(by + k) * AtlasSize + bx + Stride - 1] = Read(gx + Stride - 1, gy + k);
                }
            }
        }

        private Color32 Read(int gx, int gy)
        {
            if (gx < 0 || gy < 0) return default(Color32);
            int tx = gx / Tile, ty = gy / Tile;
            if (tx >= _mapDim || ty >= _mapDim) return default(Color32);
            int id = _map[ty * _mapDim + tx] - 1;
            if (id < 0) return default(Color32);
            return Pixels[((id / AtlasCols) * Stride + 1 + gy - ty * Tile) * AtlasSize + (id % AtlasCols) * Stride + 1 + gx - tx * Tile];
        }

        // ---------------------------------------------------------------- elements

        // Lueur en trois bandes nettes, tres legere, qui detache les ronces du sol.
        private void PaintHalo()
        {
            Color32 c = _pal.C[CharmAuraPalette.Veil];
            float r0 = RadiusPx - HaloWidth, r1 = RadiusPx + HaloWidth;
            int top = Mathf.CeilToInt(r1);
            for (int y = -top; y < top; y++)
            {
                float dy = y + 0.5f;
                float outer = r1 * r1 - dy * dy;
                if (outer <= 0f) continue;
                float inner = r0 * r0 - dy * dy;
                int x1 = Mathf.CeilToInt(Mathf.Sqrt(outer));
                int x0 = inner > 0f ? Mathf.FloorToInt(Mathf.Sqrt(inner)) : 0;
                for (int x = x0; x < x1; x++)
                {
                    float dx = x + 0.5f;
                    float off = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - RadiusPx);
                    if (off > HaloWidth) continue;
                    c.a = off < 6f ? (byte)52 : off < 9f ? (byte)28 : (byte)12;
                    Write((y + Off) * (Off * 2) + x + Off, c);
                    Write((y + Off) * (Off * 2) - x - 1 + Off, c);
                }
            }
        }

        private void PaintBrambles(int motifs, int tier)
        {
            byte[] strips = CharmAuraArt.Strips;
            const int len = CharmAuraArt.StripLength;
            const int high = CharmAuraArt.StripHeight;
            const int pitch = len * CharmAuraArt.StripTiers;
            const float turn = Mathf.PI * 2f;
            const float half = high * 0.5f;
            float r1 = RadiusPx + half, r0 = RadiusPx - half;
            int top = Mathf.CeilToInt(r1);
            for (int y = -top; y < top; y++)
            {
                float dy = y + 0.5f;
                float outer = r1 * r1 - dy * dy;
                if (outer <= 0f) continue;
                float inner = r0 > 0f ? r0 * r0 - dy * dy : 0f;
                int x1 = Mathf.CeilToInt(Mathf.Sqrt(outer));
                int x0 = inner > 0f ? Mathf.FloorToInt(Mathf.Sqrt(inner)) : 0;
                for (int k = x0; k < x1; k++)
                {
                    for (int side = 0; side < 2; side++)
                    {
                        int x = side == 0 ? k : -k - 1;
                        float dx = x + 0.5f;
                        int row = Mathf.FloorToInt(half - (Mathf.Sqrt(dx * dx + dy * dy) - RadiusPx));
                        if (row < 0 || row >= high) continue;
                        float a = Mathf.Atan2(dy, dx);
                        float ph = (Mathf.PI * 0.5f - a) / turn * motifs + 0.5f;
                        int u = Mathf.Min(len - 1, (int)((ph - Mathf.Floor(ph)) * len));
                        int light = (Mathf.RoundToInt(a / turn * CharmAuraArt.StripLights) + CharmAuraArt.StripLights) % CharmAuraArt.StripLights;
                        byte tone = strips[(light * high + row) * pitch + tier * len + u];
                        if (tone != CharmAuraArt.Empty) Put(x, y, _pal.C[tone]);
                    }
                }
            }
            Commit(true);
        }

        // ---------------------------------------------------------------- pixels

        private void Begin(float radius)
        {
            _mapHalf = Mathf.CeilToInt((radius + 34f) / Tile);
            _mapDim = _mapHalf * 2;
            int need = _mapDim * _mapDim;
            if (_map.Length < need) _map = new int[need];
            System.Array.Clear(_map, 0, _map.Length);
            Tiles.Clear();
            Roses.Clear();
            System.Array.Clear(Pixels, 0, Pixels.Length);
            AtlasHeight = Pixels.Length / AtlasSize;
        }

        private void Put(int x, int y, Color32 c)
        {
            _layerPos.Add((y + Off) * (Off * 2) + x + Off);
            _layerCol.Add(c);
        }

        // Pose la couche : d'abord son contour sombre, puis ses pixels.
        private void Commit(bool outline)
        {
            const int w = Off * 2;
            if (outline)
            {
                Color32 ink = CharmAuraPalette.Ink;
                for (int i = 0; i < _layerPos.Count; i++)
                {
                    int pos = _layerPos[i];
                    Write(pos - 1, ink); Write(pos + 1, ink); Write(pos - w, ink); Write(pos + w, ink);
                }
            }
            for (int i = 0; i < _layerPos.Count; i++) Write(_layerPos[i], _layerCol[i]);
            _layerPos.Clear();
            _layerCol.Clear();
        }

        private void Write(int pos, Color32 c)
        {
            const int w = Off * 2;
            int gx = pos % w - Off + _mapHalf * Tile;
            int gy = pos / w - Off + _mapHalf * Tile;
            int tx = gx / Tile, ty = gy / Tile;
            if (gx < 0 || gy < 0 || tx >= _mapDim || ty >= _mapDim) return;
            int cell = ty * _mapDim + tx;
            int id = _map[cell];
            if (id == 0)
            {
                if (Tiles.Count >= MaxTiles) return;
                if (Tiles.Count >= AtlasCols * (AtlasHeight / Stride))
                {
                    System.Array.Resize(ref Pixels, AtlasSize * AtlasSize * 2);
                    AtlasHeight = AtlasSize * 2;
                }
                Tiles.Add(new Vector2Int(tx - _mapHalf, ty - _mapHalf));
                id = _map[cell] = Tiles.Count;
            }
            id--;
            int ax = (id % AtlasCols) * Stride + 1 + gx - tx * Tile;
            int ay = (id / AtlasCols) * Stride + 1 + gy - ty * Tile;
            Pixels[ay * AtlasSize + ax] = c;
        }
    }
}
