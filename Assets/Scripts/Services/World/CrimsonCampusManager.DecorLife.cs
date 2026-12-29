using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        /// <summary>Dit au decor qui marche ou : l'herbe se couche, la brume s'ecarte, le dash souleve les feuilles.</summary>
        private void SyncDecorLife()
        {
            if (_fx == null) return;
            _fx.BeginDecorMovers();
            bool grounded = !IsPlayerClimbingOrDropping() && !IsAscensionAnimActive();
            if (grounded) _fx.AddDecorMover(_playerPos, true, false);
            // Les ennemis avant les etudiantes : si la liste est pleine, ce sont elles qui n'y sont pas
            for (int i = 0; i < _enemies.Count; i++)
                if (_enemies[i] != null && _enemies[i].Kind != EnemyKind.Varehim) _fx.AddDecorMover(_enemies[i].Pos, false, true); // le spectre flotte
            AddGirlMovers(_followers);
            AddGirlMovers(_roamingGirls);
            _fx.StirDashLeaves(_dashTimer > 0f && !_isDead && !IsMorganaDuelActive(), _playerPos, _dashDir);
        }

        // Herbe jamais tondue : au pied des arbres et le long de la grille ouest. Basse, elle se traverse et ne cache personne
        private static readonly Vector2[] TallGrassEdge =
        {
            new Vector2(3.0f, 43.6f), new Vector2(2.8f, 47.4f), new Vector2(3.2f, 51.0f), new Vector2(2.6f, 24.6f), new Vector2(3.0f, 28.4f),
            new Vector2(101.0f, 47.6f), new Vector2(101.2f, 56.2f)
        };
        private const int TallGrassPerPatch = 11;

        private void SowTallGrass(Transform parent, MapVariantDefinition map)
        {
            for (int i = 0; i < map.Trees.Length; i++) SowGrassPatch(parent, map.Trees[i].Pos + new Vector2(0f, -0.35f), i);
            for (int i = 0; i < TallGrassEdge.Length; i++) SowGrassPatch(parent, TallGrassEdge[i], 100 + i);
        }

        private void SowGrassPatch(Transform parent, Vector2 center, int seed)
        {
            for (int k = 0; k < TallGrassPerPatch; k++)
            {
                // Tournesol : des touffes bien reparties, serrees au milieu, sans alignement
                float a = k * 2.39996f + seed * 1.7f;
                float r = Mathf.Sqrt((k + 0.6f) / TallGrassPerPatch) * (0.86f + 0.28f * PixelDraw.Hash01(k, seed, 61));
                Vector2 pos = center + new Vector2(Mathf.Cos(a) * r * 2.3f, Mathf.Sin(a) * r * 1.05f);
                if (pos.x < 1.3f || pos.x > WorldConfig.WorldW - 1.3f || pos.y < 1.3f || pos.y > WorldConfig.WorldH - 1.9f) continue;
                Vector2 inside = new Vector2(Mathf.Clamp(pos.x, 2.6f, WorldConfig.WorldW - 2.6f), Mathf.Clamp(pos.y, 2.6f, WorldConfig.WorldH - 2.6f));
                if (IsPaved(pos, 0.5f) || IsOnTrail(pos, 0.9f) || IsPointBlocked(inside.x, inside.y, 0.05f)) continue;
                bool flower = PixelDraw.Hash01(k, seed, 62) < 0.22f;
                string asset = flower ? "fleurs_nuit" : "touffe_herbe";
                Sprite sp = EnvArtV2.Pick(asset, PixelDraw.Hash01(k, seed, 63));
                if (sp != null) CampusWind.Apply(CreateWorldSprite(parent, "Semis_" + asset, sp, pos, WorldOrder(pos.y)), asset);
            }
        }

        private void AddGirlMovers(List<GirlEntity> girls)
        {
            Vector2 cam = _cam != null ? (Vector2)_cam.transform.position : _playerPos;
            for (int i = 0; i < girls.Count; i++)
            {
                GirlEntity g = girls[i];
                if (g != null && Mathf.Abs(g.Pos.x - cam.x) < 22f && Mathf.Abs(g.Pos.y - cam.y) < 13f) _fx.AddDecorMover(g.Pos, false, false);
            }
        }
    }
}
