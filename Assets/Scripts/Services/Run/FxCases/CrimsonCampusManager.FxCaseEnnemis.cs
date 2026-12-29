using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private readonly List<EnemyEntity> _fxFoes = new List<EnemyEntity>();
        private readonly List<Vector2> _fxFoePins = new List<Vector2>();

        // Scenes filmees par : tools/fx_capture.sh ennemis
        private IEnumerator FxCaseEnnemis(string outDir)
        {
            _state.runSurvivalTimeSec = 200f; // les chasseurs ne tirent qu'apres 45 s
            Vector2 altar = WorldConfig.AltarPos;
            Vector2 grass = FxOpenSpot(altar + new Vector2(18f, 11f));
            Vector2 paved = FxOpenSpot(altar + new Vector2(17f, 0f));

            // Une attaque chacun, du debut de la preparation a la fin du geste
            yield return FxEnemyAttack(outDir, "chasseur", EnemyKind.Hunter, paved, 6.4f, 0, 72);
            yield return FxEnemyAttack(outDir, "elite_salves", EnemyKind.HunterElite, paved, 7f, 1, 64);
            yield return FxEnemyAttack(outDir, "elite_lance", EnemyKind.HunterElite, grass, 7f, 2, 56);
            yield return FxEnemyAttack(outDir, "exorciste", EnemyKind.Exorcist, paved, 6.6f, 0, 50);

            // Varehim sort de son portail et fond sur le vampire
            FxStage(paved);
            yield return FxWait(20, f => FxKeepFoes());
            FxAddFoe(EnemyKind.Varehim, _playerPos + new Vector2(5.6f, 0.6f), false);
            yield return FxFilm(outDir, "varehim", 46, f => FxKeepFoes(), 1);

            yield return FxRings(outDir, "cercles_herbe", grass, 0f);
            yield return FxRings(outDir, "cercles_paves", paved, 0f);
            yield return FxRings(outDir, "cercles_lune", paved, 30f);
            yield return FxEnemyStates(outDir, paved);
            yield return FxRingMeasure(outDir, grass);
        }

        private IEnumerator FxEnemyAttack(string outDir, string name, EnemyKind kind, Vector2 where, float dist, int pattern, int frames)
        {
            FxStage(where);
            _fxFoes.Clear();
            _fxFoePins.Clear();
            yield return FxWait(20, f => FxKeepFoes());
            EnemyEntity e = FxAddFoe(kind, _playerPos + new Vector2(dist, 0.5f), false);
            e.PatternCycle = pattern;
            e.AttackTimer = 0.25f;
            yield return FxFilm(outDir, name, frames, f =>
            {
                FxKeepFoes();
                // La lance n'est tiree qu'a une menace elevee : meme preparation, declenchee ici
                if (pattern == 2 && e.TelegraphTimer > 0f && e.ActivePatternId != 2)
                {
                    e.ActivePatternId = 2;
                    e.TelegraphTimer = e.TelegraphDuration = EnemyAttackConfig.EliteSniperTelegraphSec;
                }
            }, 1);
        }

        // Quatre ennemis tenus en place, qui attaquent a tour de role
        private IEnumerator FxRings(string outDir, string name, Vector2 where, float moon)
        {
            FxStage(where, 0, moon);
            _fxFoes.Clear();
            _fxFoePins.Clear();
            yield return FxWait(40, f => FxKeepFoes());
            FxAddFoe(EnemyKind.Hunter, _playerPos + new Vector2(-5.2f, 1.6f), true).AttackTimer = 1.0f;
            FxAddFoe(EnemyKind.HunterElite, _playerPos + new Vector2(5.4f, 1.8f), true).AttackTimer = 0.5f;
            FxAddFoe(EnemyKind.Exorcist, _playerPos + new Vector2(4.6f, -2.4f), true).AttackTimer = 1.6f;
            FxAddFoe(EnemyKind.Werewolf, _playerPos + new Vector2(-4.4f, -2.2f), true).LungeTimer = 0.8f;
            yield return FxWait(10, f => FxKeepFoes());
            yield return FxFilm(outDir, name, 72, f => FxKeepFoes());
        }

        // Etourdissement, ralenti puis gel : l'animation suit
        private IEnumerator FxEnemyStates(string outDir, Vector2 where)
        {
            foreach (string id in new[] { "super_freeze", "super_slowmo" })
                if (!_state.upgrades.Contains(id)) _state.upgrades.Add(id);
            string[] names = { "etat_etourdi", "etat_repli", "etat_arbre", "etat_ralenti", "etat_gel" };
            for (int k = 0; k < names.Length; k++)
            {
                bool tree = k == 2;
                FxStage(where);
                GameObject trunk = tree ? new GameObject("ArbreDeFilm") : null; // la nouvelle carte n'a pas d'arbre a grimper : point invisible
                if (tree)
                {
                    trunk.transform.position = _playerPos + Vector2.up * 0.6f;
                    RegisterClimbableTree(999, _playerPos + Vector2.up * 0.6f, trunk.transform, trunk.AddComponent<SpriteRenderer>());
                }
                _fxFoes.Clear();
                _fxFoePins.Clear();
                yield return FxWait(20, f => FxKeepFoes());
                FxAddFoe(EnemyKind.Hunter, _playerPos + new Vector2(-5.2f, 1.6f), !tree).AttackTimer = 0.4f;
                FxAddFoe(EnemyKind.HunterElite, _playerPos + new Vector2(5.4f, 1.8f), !tree).AttackTimer = 0.4f;
                FxAddFoe(EnemyKind.Exorcist, _playerPos + new Vector2(4.6f, -2.4f), !tree).AttackTimer = 0.4f;
                FxAddFoe(EnemyKind.Varehim, _playerPos + new Vector2(-4.8f, -2.2f), !tree);
                int kind = k;
                yield return FxFilm(outDir, names[k], tree ? 90 : 48, f =>
                {
                    FxKeepFoes();
                    if (f != 24) return;
                    _superPowerCooldownLeft = 0f;
                    if (kind == 3) TriggerSuperPower("super_slowmo");
                    else if (kind == 4) TriggerSuperPower("super_freeze");
                    else if (tree) StartClimbingTree(FindNearestClimbableTree(_playerPos, 9f, out _));
                    else if (kind == 1)
                        for (int i = 0; i < _fxFoes.Count; i++) { _fxFoePins[i] = Vector2.zero; StartEnemyRetreat(_fxFoes[i], false); }
                    else foreach (EnemyEntity e in _fxFoes) e.StunTimer = 1.1f;
                }, 3);
                yield return FxWait(120, f => FxKeepFoes());
                if (!tree) continue;
                ResetTreeClimbState();
                _climbableTrees.RemoveAll(n => n.TreeTransform == trunk.transform);
                Destroy(trunk);
            }
        }

        // Ancien et nouveau cercle, meme place et meme echelle : image vide, ancien, nouveau
        private IEnumerator FxRingMeasure(string outDir, Vector2 where)
        {
            FxStage(where);
            _fxFoes.Clear();
            _fxFoePins.Clear();
            yield return FxWait(20, f => FxKeepFoes());
            GameObject go = new GameObject("Mesure");
            go.transform.position = new Vector3(_playerPos.x - 3.5f, _playerPos.y - 1f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6000; // au-dessus des lumieres, pour compter les pixels
            float[] scales = { 1.10f, 1.25f, 1.40f };
            for (int i = 0; i < 9; i++)
            {
                FxKeepFoes();
                go.transform.localScale = Vector3.one * scales[i / 3];
                sr.sprite = i % 3 == 0 ? null : (i % 3 == 1
                    ? VisualPolishSprites.GetDangerZone("ring_enemy_orange", GameCatalog.Hex("#f97316"), 0.38f, 2.5f)
                    : EnemyRingArt.Get(false));
                sr.color = i % 3 == 2 ? EnemyRingArt.Tint(0.8f) : Color.white;
                yield return null;
                yield return CaptureScreenshotToFile(System.IO.Path.Combine(outDir, $"mesure_{i:D3}.png"));
            }
            Destroy(go);
        }

        private EnemyEntity FxAddFoe(EnemyKind kind, Vector2 pos, bool pinned)
        {
            SpawnEnemyAt(kind, pos, 60f, false, true);
            EnemyEntity e = _enemies[_enemies.Count - 1];
            _fxFoes.Add(e);
            _fxFoePins.Add(pinned ? pos : Vector2.zero);
            return e;
        }

        // Ni renfort, ni etudiante, ni mort : seuls les ennemis de la scene restent
        private void FxKeepFoes()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                int k = _fxFoes.IndexOf(_enemies[i]);
                if (k < 0)
                {
                    Destroy(_enemies[i].Go);
                    _enemies.RemoveAt(i);
                    continue;
                }
                _enemies[i].StuckTimer = _enemies[i].NavForceTimer = 0f; // tenus en place, ils ne sont pas coinces
                if (_fxFoePins[k] != Vector2.zero) _enemies[i].Pos = _fxFoePins[k];
                else if ((_enemies[i].Pos - _playerPos).sqrMagnitude < 1.7f * 1.7f)
                    _enemies[i].Pos = _playerPos + (_enemies[i].Pos - _playerPos).normalized * 1.7f;
            }
            for (int i = _projectiles.Count - 1; i >= 0; i--)
                if ((_projectiles[i].Pos - _playerPos).sqrMagnitude < 1.6f * 1.6f)
                {
                    Destroy(_projectiles[i].Go);
                    _projectiles.RemoveAt(i);
                }
            ClearList(_roamingGirls);
        }

        // Grand espace libre le plus proche : 14 x 7 unites sans mur ni arbre
        private Vector2 FxOpenSpot(Vector2 around)
        {
            for (int ring = 0; ring < 24; ring++)
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * Mathf.PI / 8f;
                    Vector2 c = around + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (ring * 0.5f);
                    bool free = true;
                    for (float x = -7f; x <= 7f && free; x += 1f)
                        for (float y = -3.5f; y <= 3.5f && free; y += 1f)
                            free = !IsPointBlocked(c.x + x, c.y + y, 0.5f);
                    if (free) return c;
                }
            Debug.LogWarning("[FxCapture] pas d'espace libre pres de " + around);
            return around;
        }
    }
}
