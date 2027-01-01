#if UNITY_EDITOR
using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void TestMobileCollisions()
        {
            MapVariantDefinition previousMap = _activeMap;
            CampusCollisionGrid previousGrid = _mobileCollisionGrid;
            bool previousTouch = _touchMode;
            var maps = new[]
            {
                ClassicMapVariant.Get(), ClassicMapVariantV2.Get(), CloisterMapVariant.Get(),
                AlleysMapVariant.Get(), BallroomMapVariant.Get()
            };
            float[] margins = { 0f, 0.22f, 0.45f, 0.55f, 0.9f, CampusCollisionGrid.MaxPad };
            int width = Mathf.CeilToInt(WorldConfig.WorldW);
            int height = Mathf.CeilToInt(WorldConfig.WorldH);
            var expected = new bool[width * height];
            var scan = new System.Diagnostics.Stopwatch();
            var grid = new System.Diagnostics.Stopwatch();
            try
            {
                foreach (MapVariantDefinition map in maps)
                {
                    _activeMap = map;
                    _touchMode = true;
                    IsPointBlocked(30f, 30f, 0f); // Indexation hors mesure.
                    if (_mobileCollisionGrid == null || _mobileCollisionGrid.Map != map)
                        throw new InvalidOperationException("Stale collision grid for " + map.Id);

                    foreach (float pad in margins)
                    {
                        _touchMode = false;
                        scan.Start();
                        for (int y = 0; y < height; y++)
                        for (int x = 0; x < width; x++)
                            expected[y * width + x] = IsPointBlocked(x, y, pad);
                        scan.Stop();

                        _touchMode = true;
                        grid.Start();
                        for (int y = 0; y < height; y++)
                        for (int x = 0; x < width; x++)
                            if (IsPointBlocked(x, y, pad) != expected[y * width + x])
                                throw new InvalidOperationException($"Collision mismatch on {map.Id} V2={map.IsArtV2} at ({x},{y}), pad={pad}");
                        grid.Stop();
                    }
                }
                int count = width * height * maps.Length * margins.Length;
                Debug.Log($"Mobile collisions: {count} matches, scan={scan.Elapsed.TotalMilliseconds:F2}ms grid={grid.Elapsed.TotalMilliseconds:F2}ms (Editor)");
            }
            finally
            {
                _touchMode = previousTouch;
                _activeMap = previousMap;
                _mobileCollisionGrid = previousGrid;
            }
        }
    }
}
#endif
