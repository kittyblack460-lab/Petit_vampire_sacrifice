#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Controle du placement d'une carte : decor bloquant sur un axe, un batiment, pres de l'autel, du depart
    /// ou d'un faisceau solaire, et zones praticables isolees. Ce qui existe deja sur la carte de reference
    /// n'est que signale.
    /// </summary>
    internal sealed class WorldPlacementAudit
    {
        private const float AltarClearRadius = 11f;
        private const float StartClearRadius = 1.5f;
        private const float SolarClearRadius = 1.2f;
        private const float CanopyHalfWidth = 2.4f;
        private const float CanopyHeight = 6.2f;
        private const float NavCell = 0.75f; // comme CampusNavGrid
        private const float NavPad = 0.50f;
        private const int MinPocketCells = 3;

        internal readonly List<string> Errors = new List<string>();
        internal readonly List<string> Inherited = new List<string>();
        internal readonly List<string> Warnings = new List<string>();
        internal readonly HashSet<int> IsolatedCells = new HashSet<int>();

        private struct Blocker
        {
            public string Name;
            public Vector2 Pos;
            public Vector2 Half;  // demi-taille d'un rectangle ; zero pour un cercle
            public float Radius;
        }

        internal static WorldPlacementAudit Run(MapVariantDefinition map, IList<Vector2> solar,
            Func<float, float, float, bool> isBlocked, MapVariantDefinition reference, WorldPlacementAudit referenceAudit)
        {
            WorldPlacementAudit audit = new WorldPlacementAudit();
            List<Blocker> known = reference != null ? Collect(reference) : null;
            foreach (Blocker b in Collect(map)) audit.CheckBlocker(map, b, solar, known);
            audit.CheckCanopies(map);
            audit.CheckReachability(map, isBlocked, referenceAudit);
            return audit;
        }

        private static List<Blocker> Collect(MapVariantDefinition map)
        {
            List<Blocker> list = new List<Blocker>();
            if (map.EnableTrees && !map.UseClassicCrossLayout && map.Trees != null)
                for (int i = 0; i < map.Trees.Length; i++)
                    list.Add(new Blocker { Name = "arbre_" + i + "_style" + map.Trees[i].Style, Pos = map.Trees[i].Pos, Radius = 0.65f });
            if (map.RectObstacles != null)
                foreach (MapObstacleRect o in map.RectObstacles)
                    if (o != null && o.BlocksMovement)
                        list.Add(new Blocker { Name = o.Id, Pos = o.Bounds.center, Half = o.Bounds.size * 0.5f });
            if (map.LampRadius > 0f && map.Lamps != null)
                for (int i = 0; i < map.Lamps.Length; i++)
                    list.Add(new Blocker { Name = "lampadaire_" + i, Pos = map.Lamps[i], Radius = map.LampRadius });
            if (map.Props != null)
                foreach (CampusSceneryData.PropPlacement p in map.Props)
                    if (p != null && p.BlocksMovement)
                        list.Add(new Blocker { Name = p.Kind, Pos = p.Pos + p.CollisionOffset, Radius = p.CollisionRadius });
            return list;
        }

        private void CheckBlocker(MapVariantDefinition map, Blocker b, IList<Vector2> solar, List<Blocker> known)
        {
            List<string> found = new List<string>();
            Vector2 a = map.AltarPos;
            // Memes axes que ClassicMapVariantV2 et BuildClassicCrossSurfaces
            if (Touches(b, RectAround(a, new Vector2(6.2f, WorldConfig.WorldH - 5.5f)))) found.Add("sur l'axe nord-sud");
            if (Touches(b, RectAround(a, new Vector2(WorldConfig.WorldW - 5.5f, 5.5f)))) found.Add("sur l'axe est-ouest");
            if (map.Buildings != null)
                foreach (BuildingData bd in map.Buildings)
                    if (bd != null && Touches(b, bd.Bounds)) found.Add("contre le batiment " + bd.Id);
            if (Distance(b, a) < AltarClearRadius) found.Add($"a {Distance(b, a):0.0} de l'autel");
            if (Distance(b, map.PlayerStartPos) < StartClearRadius) found.Add("sur le depart du joueur");
            for (int i = 0; i < solar.Count; i++)
                if (Distance(b, solar[i]) < SolarClearRadius) found.Add("sur le faisceau solaire " + i);
            if (found.Count == 0) return;

            bool inherited = false;
            if (known != null)
                foreach (Blocker k in known)
                    if (k.Name == b.Name && (k.Pos - b.Pos).sqrMagnitude < 0.01f) inherited = true;
            string line = $"{b.Name} ({b.Pos.x:0.0} ; {b.Pos.y:0.0}) : {string.Join(", ", found)}";
            (inherited ? Inherited : Errors).Add(line);
        }

        private static Rect RectAround(Vector2 c, Vector2 size) => new Rect(c - size * 0.5f, size);

        private static float Distance(Blocker b, Vector2 p)
        {
            Vector2 d = new Vector2(Mathf.Max(0f, Mathf.Abs(p.x - b.Pos.x) - b.Half.x), Mathf.Max(0f, Mathf.Abs(p.y - b.Pos.y) - b.Half.y));
            return Mathf.Max(0f, d.magnitude - b.Radius);
        }

        private static bool Touches(Blocker b, Rect r)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(r.center.x - b.Pos.x) - r.width * 0.5f - b.Half.x);
            float dy = Mathf.Max(0f, Mathf.Abs(r.center.y - b.Pos.y) - r.height * 0.5f - b.Half.y);
            return b.Radius > 0f ? dx * dx + dy * dy < b.Radius * b.Radius : dx <= 0f && dy <= 0f;
        }

        // Feuillages v2 plus larges que les anciens : a regarder a l'oeil, jamais bloquant
        private void CheckCanopies(MapVariantDefinition map)
        {
            if (!map.EnableTrees || map.UseClassicCrossLayout || map.Trees == null) return;
            for (int i = 0; i < map.Trees.Length; i++)
            {
                Vector2 t = map.Trees[i].Pos;
                Rect canopy = new Rect(t.x - CanopyHalfWidth, t.y + 1.6f, CanopyHalfWidth * 2f, CanopyHeight - 1.6f);
                foreach (Vector2 lamp in map.Lamps)
                    if (lamp.y > t.y && canopy.Contains(lamp + new Vector2(0f, 1.9f)))
                        Warnings.Add($"arbre_{i} ({t.x:0.0} ; {t.y:0.0}) cache le lampadaire ({lamp.x:0.0} ; {lamp.y:0.0})");
                foreach (BuildingData b in map.Buildings)
                    if (t.y < b.Bounds.yMin && canopy.Overlaps(b.Bounds))
                        Warnings.Add($"arbre_{i} ({t.x:0.0} ; {t.y:0.0}) couvre la facade {b.Id}");
            }
        }

        private void CheckReachability(MapVariantDefinition map, Func<float, float, float, bool> isBlocked, WorldPlacementAudit reference)
        {
            int w = Mathf.CeilToInt(WorldConfig.WorldW / NavCell);
            int h = Mathf.CeilToInt(WorldConfig.WorldH / NavCell);
            bool[] free = new bool[w * h];
            int[] zone = new int[w * h];
            for (int i = 0; i < free.Length; i++)
                free[i] = !isBlocked((i % w + 0.5f) * NavCell, (i / w + 0.5f) * NavCell, NavPad);

            int start = (int)(map.PlayerStartPos.y / NavCell) * w + (int)(map.PlayerStartPos.x / NavCell);
            if (!free[start])
            {
                Errors.Add("le depart du joueur est bloque");
                return;
            }
            Fill(free, zone, start, 1, w, h);
            int next = 2;
            for (int i = 0; i < free.Length; i++)
            {
                if (!free[i] || zone[i] != 0) continue;
                List<int> cells = Fill(free, zone, i, next++, w, h);
                int known = 0;
                foreach (int c in cells)
                {
                    IsolatedCells.Add(c);
                    if (reference != null && reference.IsolatedCells.Contains(c)) known++;
                }
                if (cells.Count < MinPocketCells) continue;
                string line = $"zone isolee de {cells.Count} cases vers ({(i % w + 0.5f) * NavCell:0.0} ; {(i / w + 0.5f) * NavCell:0.0})";
                (known * 2 >= cells.Count ? Inherited : Errors).Add(line);
            }
        }

        private static List<int> Fill(bool[] free, int[] zone, int start, int id, int w, int h)
        {
            List<int> cells = new List<int> { start };
            zone[start] = id;
            for (int k = 0; k < cells.Count; k++)
            {
                int c = cells[k];
                int x = c % w, y = c / w;
                if (x > 0) Visit(c - 1);
                if (x < w - 1) Visit(c + 1);
                if (y > 0) Visit(c - w);
                if (y < h - 1) Visit(c + w);
            }
            return cells;

            void Visit(int n)
            {
                if (!free[n] || zone[n] != 0) return;
                zone[n] = id;
                cells.Add(n);
            }
        }
    }
}
#endif
