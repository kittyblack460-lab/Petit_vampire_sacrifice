#if UNITY_EDITOR
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Personnages poses dans les vues de CrimsonCI.CaptureMapV2 : la partie est a l'arret, on anime a la main.</summary>
    public partial class CrimsonCampusManager
    {
        private const int CastGirls = 1, CastEnemies = 2, CastBosses = 3, CastSeals = 4, CastMorgana = 5;
        private static readonly MorganaAnimPose[] MapV2MorganaPoses =
        {
            MorganaAnimPose.IdleHover, MorganaAnimPose.PreShootWindup, MorganaAnimPose.SpellCast, MorganaAnimPose.HitStagger, MorganaAnimPose.AwakenedPhase3
        };
        private readonly System.Collections.Generic.List<GameObject> _mapV2Statues = new System.Collections.Generic.List<GameObject>();
        private static readonly EnemyKind[] MapV2EnemyKinds =
        {
            EnemyKind.Hunter, EnemyKind.HunterElite, EnemyKind.Exorcist, EnemyKind.Werewolf, EnemyKind.WerewolfAlpha, EnemyKind.PackHound
        };

        private void PlaceMapV2Cast(int cast, Vector2 center)
        {
            foreach (EnemyEntity e in _enemies) if (e?.Go != null) e.Go.SetActive(false); // detruits seulement en fin d'image
            ClearList(_followers);
            ClearList(_roamingGirls);
            ClearEnemies();
            foreach (GameObject go in _mapV2Statues) UnityEngine.Object.DestroyImmediate(go);
            _mapV2Statues.Clear();
            for (int i = 0; i < 5 && cast >= CastSeals; i++)
            {
                float x = (i - 2) * 4.6f;
                bool seals = cast == CastSeals;
                // Boss : marche puis attaque. Morgana : ses poses, puis sa defaite image par image
                PlaceMapV2Statue(seals ? CharacterArtV2.GetBoss(i, 1f, false) : CharacterArtV2.GetMorgana(MapV2MorganaPoses[i], 3), center + new Vector2(x, 1.2f), seals ? 1f : 1.3f);
                PlaceMapV2Statue(seals ? CharacterArtV2.GetBoss(i, 1f, true) : CharacterArtV2.GetMorgana(i < 4 ? MorganaAnimPose.DefeatDissolve : MorganaAnimPose.EntranceDescent, i % 4), center + new Vector2(x, -4.4f), seals ? 1f : 1.3f);
            }
            if (cast == CastGirls)
            {
                // En haut les dix etudiantes, en bas les memes sous le charme, qui suivent le vampire
                for (int i = 0; i < GameCatalog.GirlTypes.Length; i++)
                {
                    float x = center.x + (i - 4.5f) * 2.3f;
                    GirlEntity free = CreateGirlEntity(GameCatalog.GirlTypes[i], new Vector2(x, center.y + 1.6f + (i % 2) * 0.9f), false);
                    free.Moving = i % 3 != 0;
                    free.Dir = i % 2 == 0 ? 3 : 2;
                    _roamingGirls.Add(free);
                    GirlEntity charmed = CreateGirlEntity(GameCatalog.GirlTypes[i], new Vector2(x, center.y - 3.2f - (i % 2) * 0.9f), true);
                    charmed.Moving = i % 3 != 1;
                    charmed.Dir = 3;
                    _followers.Add(charmed);
                }
            }
            else if (cast == CastEnemies)
            {
                // En haut en marche, en bas en pleine attaque
                for (int i = 0; i < MapV2EnemyKinds.Length; i++)
                {
                    float x = center.x + (i - 2.5f) * 4.0f;
                    SpawnEnemyAt(MapV2EnemyKinds[i], new Vector2(x, center.y + 2.4f), 999f, false, true);
                    SpawnEnemyAt(MapV2EnemyKinds[i], new Vector2(x, center.y - 3.4f), 999f, false, true);
                }
            }
            else if (cast == CastBosses)
            {
                SpawnEnemyAt(EnemyKind.WerewolfBoss, center + new Vector2(-6f, 1.5f), 999f, false, true);
                SpawnEnemyAt(EnemyKind.WerewolfBoss, center + new Vector2(-6f, -3.5f), 999f, false, true);
                SpawnEnemyAt(EnemyKind.Varehim, center + new Vector2(6f, 1.5f), 999f, false, true);
                SpawnEnemyAt(EnemyKind.Varehim, center + new Vector2(6f, -3.5f), 999f, false, true);
            }
        }

        private void PlaceMapV2Statue(Sprite sprite, Vector2 pos, float scale)
        {
            if (sprite == null) Debug.LogException(new System.InvalidOperationException("[MapV2Capture] image de boss absente"));
            GameObject go = new GameObject("MapV2Statue");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CharacterContour.Resolve(sprite, false);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
            _mapV2Statues.Add(go);
        }

        private void AnimateMapV2Cast(float dt)
        {
            foreach (GirlEntity g in _roamingGirls)
            {
                g.WalkTimer += dt * 8f;
                g.Walk.LastPos = g.Pos + Vector2.left * 0.05f; // comme si elle avancait
                RefreshGirlSprite(g, false, g.Moving);
                g.Sr.sortingOrder = Mathf.RoundToInt(-g.Pos.y * 100f);
            }
            foreach (GirlEntity g in _followers)
            {
                g.WalkTimer += dt * 8f;
                g.Walk.LastPos = g.Pos + Vector2.left * 0.05f;
                RefreshGirlSprite(g, true, g.Moving);
                g.Sr.sortingOrder = Mathf.RoundToInt(-g.Pos.y * 100f);
            }
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                e.WalkTimer += dt * 9f;
                e.Walk.LastPos = e.Pos + Vector2.left * 0.05f;
                ApplyEnemyDesign(e, i % 2 == 1);
                e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
                if (e.Kind != EnemyKind.Varehim) continue;
                // Son portail est fini : pose debout, visible
                e.HasVarehimPortal = false;
                ApplyVarehimEmergenceVisual(e);
                e.Sr.color = Color.white;
                e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
            }
        }

        // Le contour se calcule en parallele : attendre que chaque personnage ait le sien
        private void FinishMapV2Contours()
        {
            for (int i = 0; i < 400; i++)
            {
                int before = _contourRawCount + _contourHeldCount;
                LateUpdateCharacterContour();
                if (_contourRawCount + _contourHeldCount == before) return;
                System.Threading.Thread.Sleep(5);
            }
            Debug.LogWarning("[MapV2Capture] contours incomplets");
        }
    }
}
#endif
