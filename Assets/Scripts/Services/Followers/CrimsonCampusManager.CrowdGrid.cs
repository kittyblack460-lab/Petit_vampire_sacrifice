using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private CrowdGrid _crowdGrid;

        // A partir de 20 personnes, limiter les tests de separation aux voisines.
        // Une seule grille reutilisee pour les deux groupes, jamais de tri ni d'allocation par recherche.
        private CrowdGrid BeginCrowdGrid(List<GirlEntity> girls)
        {
            if (!_touchMode || girls.Count < 20) return null;
            if (_crowdGrid == null) _crowdGrid = new CrowdGrid();
            _crowdGrid.Build(girls);
            return _crowdGrid;
        }

        private sealed class CrowdGrid
        {
            // Le rayon de separation (0.8) tient dans une case de 1 unite. Bordure vide
            // pour consulter les neuf cases voisines sans condition aux bords du campus.
            private readonly int _stride = Mathf.CeilToInt(WorldConfig.WorldW) + 2;
            private readonly int _rows = Mathf.CeilToInt(WorldConfig.WorldH) + 2;
            private Vector2[] _positions;
            private uint[] _bits;
            private int _groups;
#if UNITY_EDITOR
            internal int Candidates;
#endif

            private int Cell(Vector2 p)
            {
                int x = Mathf.Clamp((int)p.x, 0, _stride - 3);
                int y = Mathf.Clamp((int)p.y, 0, _rows - 3);
                return ((y + 1) * _stride + x + 1) * _groups;
            }

            internal void Build(List<GirlEntity> girls)
            {
                _groups = (girls.Count + 31) / 32;
                if (_positions == null || _positions.Length < girls.Count)
                {
                    _positions = new Vector2[32 * _groups];
                    _bits = new uint[_rows * _stride * _groups];
                }
                else System.Array.Clear(_bits, 0, _rows * _stride * _groups);

                for (int i = 0; i < girls.Count; i++)
                {
                    Vector2 p = _positions[i] = girls[i].Pos;
                    _bits[Cell(p) + (i >> 5)] |= 1u << (i & 31);
                }
            }

            // Les etudiantes libres sont traitees a rebours. Une capture ne change
            // jamais l'indice de celles restant a traiter et on garde leur ordre initial.
            internal void Remove(int i)
            {
                _bits[Cell(_positions[i]) + (i >> 5)] &= ~(1u << (i & 31));
            }

            internal void Move(int i, Vector2 p)
            {
                int before = Cell(_positions[i]);
                int after = Cell(p);
                _positions[i] = p;
                if (before == after) return;
                uint bit = 1u << (i & 31);
                _bits[before + (i >> 5)] &= ~bit;
                _bits[after + (i >> 5)] |= bit;
            }

            internal Vector2 Separation(int i, bool pack)
            {
                Vector2 pos = _positions[i], sep = Vector2.zero;
                int center = Cell(pos);
                int row = _stride * _groups;
                // Un bit par etudiante, dans l'ordre de la liste d'origine. Le cumul
                // des forces reste identique meme si elles ont traverse plusieurs cases.
                for (int g = 0; g < _groups; g++)
                {
                    int c = center + g;
                    uint nearby = Row(c - row) | Row(c) | Row(c + row);
                    if (g == (i >> 5)) nearby &= ~(1u << (i & 31));
                    int j = g * 32;
                    while (nearby != 0)
                    {
                        if ((nearby & 65535u) == 0) { nearby >>= 16; j += 16; }
                        if ((nearby & 255u) == 0) { nearby >>= 8; j += 8; }
                        if ((nearby & 15u) == 0) { nearby >>= 4; j += 4; }
                        if ((nearby & 3u) == 0) { nearby >>= 2; j += 2; }
                        if ((nearby & 1u) == 0) { nearby >>= 1; j++; }
#if UNITY_EDITOR
                        Candidates++;
#endif
                        AddSeparation(ref sep, pos - _positions[j], pack);
                        nearby >>= 1;
                        j++;
                    }
                }
                return sep;
            }

            private uint Row(int c) => _bits[c - _groups] | _bits[c] | _bits[c + _groups];
        }

        private static void AddSeparation(ref Vector2 sep, Vector2 diff, bool pack)
        {
            float sqr = diff.sqrMagnitude;
            if (sqr <= (pack ? 0.0001f : 0.0004f) || sqr >= (pack ? PackSeparation * PackSeparation : 0.64f)) return;
            float d = Mathf.Sqrt(sqr);
            sep += pack ? (diff / d) * (PackSeparation - d) * 0.7f : (diff / d) * ((0.80f - d) * 0.55f);
        }

        private static Vector2 CrowdSeparation(List<GirlEntity> girls, int i, bool pack, CrowdGrid grid)
        {
            if (grid != null) return grid.Separation(i, pack);
            Vector2 pos = girls[i].Pos, sep = Vector2.zero;
            for (int j = 0; j < girls.Count; j++)
                if (i != j) AddSeparation(ref sep, pos - girls[j].Pos, pack);
            return sep;
        }
    }
}
