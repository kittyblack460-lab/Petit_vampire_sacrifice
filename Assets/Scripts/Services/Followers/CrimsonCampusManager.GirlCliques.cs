using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RELIQUE CERCLES DU CAMPUS : GROUPES THEMATIQUES DE 5 A 10 ETUDIANTES
        // =====================================================================
        private const float CliqueCohesionDurationSec = 28f;
        private const float CliqueCohesionRadius = 3.8f;
        private const float CliqueRetryDelaySec = 4f;
        private const float CliquePingDurationSec = 10f;

        private float _girlCliqueTimer;
        private string _lastGirlCliqueArchetypeId;
        private Vector2 _cliquePingPos;
        private Color _cliquePingColor = Color.white;
        private float _cliquePingTimer;

        private void ResetGirlCliquesState()
        {
            _lastGirlCliqueArchetypeId = null;
            _cliquePingTimer = 0f;

            float initialDelay = CrimsonBalance.CalcGirlCliqueInitialDelaySec(_state);
            _girlCliqueTimer = initialDelay > 0f
                ? initialDelay * UnityEngine.Random.Range(0.90f, 1.10f)
                : 0f;
        }

        private void OnGirlCliqueRelicPurchased(int newLevel)
        {
            if (newLevel <= 0) return;

            if (newLevel == 1)
            {
                // Ressenti immediat apres deblocage en pleine run
                _girlCliqueTimer = UnityEngine.Random.Range(9f, 12f);
                return;
            }

            float nextInterval = CrimsonBalance.CalcGirlCliqueIntervalSec(_state);
            if (nextInterval <= 0f) return;

            if (_girlCliqueTimer <= 0f)
                _girlCliqueTimer = nextInterval * 0.45f;
            else if (_girlCliqueTimer > nextInterval)
                _girlCliqueTimer = nextInterval * UnityEngine.Random.Range(0.85f, 1.0f);
        }

        private void UpdateGirlCliques(float dt)
        {
            if (_cliquePingTimer > 0f)
                _cliquePingTimer = Mathf.Max(0f, _cliquePingTimer - dt);

            float interval = CrimsonBalance.CalcGirlCliqueIntervalSec(_state);
            if (interval <= 0f) return;

            if (IsTutorialActive() || IsAscensionAnimActive() || IsVictorySequenceActive() || _isDead || _showVictoryOverlay || _drawerOpen)
                return;

            if (_girlCliqueTimer <= 0f)
            {
                float initialDelay = CrimsonBalance.CalcGirlCliqueInitialDelaySec(_state);
                _girlCliqueTimer = initialDelay * UnityEngine.Random.Range(0.90f, 1.10f);
                return;
            }

            _girlCliqueTimer -= dt;
            if (_girlCliqueTimer > 0f) return;

            if (_roamingGirls.Count > GetMaxRoamingGirls() + CrimsonBalance.GirlCliqueMaxSoftOverflow)
            {
                _girlCliqueTimer = CliqueRetryDelaySec;
                return;
            }

            if (TrySpawnGirlClique())
                _girlCliqueTimer = interval * UnityEngine.Random.Range(0.85f, 1.15f);
            else
                _girlCliqueTimer = CliqueRetryDelaySec;
        }

        private GirlArchetype PickCliqueArchetype()
        {
            int myAllure = GetAllure();
            List<GirlArchetype> unlocked = new List<GirlArchetype>(GameCatalog.GirlTypes.Length);
            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++)
            {
                GirlArchetype g = GameCatalog.GirlTypes[i];
                if (myAllure >= g.ReqAllure) unlocked.Add(g);
            }

            if (unlocked.Count == 0 && GameCatalog.GirlTypes.Length > 0)
                unlocked.Add(GameCatalog.GirlTypes[0]);

            if (unlocked.Count == 0) return null;

            if (unlocked.Count >= 2 && !string.IsNullOrEmpty(_lastGirlCliqueArchetypeId))
            {
                for (int i = unlocked.Count - 1; i >= 0; i--)
                {
                    if (unlocked[i].Id == _lastGirlCliqueArchetypeId)
                    {
                        unlocked.RemoveAt(i);
                        break;
                    }
                }
            }

            return unlocked[UnityEngine.Random.Range(0, unlocked.Count)];
        }

        private bool IsValidCliqueAnchor(Vector2 p, float minPlayerDist, float maxPlayerDist)
        {
            const float edgeMargin = 5f;
            if (p.x < edgeMargin || p.x > WorldConfig.WorldW - edgeMargin) return false;
            if (p.y < edgeMargin || p.y > WorldConfig.WorldH - edgeMargin) return false;
            if (IsPointBlocked(p.x, p.y, 1.4f)) return false;
            if (Vector2.Distance(p, WorldConfig.AltarPos) <= 5f) return false;

            float dPlayer = Vector2.Distance(p, _playerPos);
            if (dPlayer < minPlayerDist) return false;
            if (maxPlayerDist > 0f && dPlayer > maxPlayerDist) return false;
            return true;
        }

        private bool TryFindCliqueAnchor(GirlArchetype type, out Vector2 anchor)
        {
            // 1. 24 essais dans la zone naturelle de l'archetype
            for (int i = 0; i < 24; i++)
            {
                float x = UnityEngine.Random.Range(type.SpawnBox.xMin, type.SpawnBox.xMax);
                float y = UnityEngine.Random.Range(type.SpawnBox.yMin, type.SpawnBox.yMax);
                Vector2 p = new Vector2(x, y);
                if (IsValidCliqueAnchor(p, 9f, 38f))
                {
                    anchor = p;
                    return true;
                }
            }

            // 2. 20 essais de secours sur tout le campus (compatible toutes cartes)
            for (int i = 0; i < 20; i++)
            {
                float x = UnityEngine.Random.Range(5f, WorldConfig.WorldW - 5f);
                float y = UnityEngine.Random.Range(5f, WorldConfig.WorldH - 5f);
                Vector2 p = new Vector2(x, y);
                if (IsValidCliqueAnchor(p, 9f, 38f))
                {
                    anchor = p;
                    return true;
                }
            }

            // 3. Repli large distance > 7u si le joueur est dans un recoin
            for (int i = 0; i < 16; i++)
            {
                float x = UnityEngine.Random.Range(5f, WorldConfig.WorldW - 5f);
                float y = UnityEngine.Random.Range(5f, WorldConfig.WorldH - 5f);
                Vector2 p = new Vector2(x, y);
                if (IsValidCliqueAnchor(p, 7f, 0f))
                {
                    anchor = p;
                    return true;
                }
            }

            anchor = Vector2.zero;
            return false;
        }

        private bool TrySpawnGirlClique()
        {
            GirlArchetype chosen = PickCliqueArchetype();
            if (chosen == null) return false;

            if (!TryFindCliqueAnchor(chosen, out Vector2 anchor))
                return false;

            int targetCount = UnityEngine.Random.Range(
                CrimsonBalance.GirlCliqueMinSize,
                CrimsonBalance.GirlCliqueMaxSize + 1);

            List<Vector2> positions = new List<Vector2>(targetCount);
            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float sectorStep = (Mathf.PI * 2f) / targetCount;

            for (int s = 0; s < targetCount; s++)
            {
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    float ang = baseAngle + s * sectorStep + UnityEngine.Random.Range(-0.42f, 0.42f);
                    float rad = UnityEngine.Random.Range(1.1f, 3.3f);
                    Vector2 candidate = anchor + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;

                    if (candidate.x < 2.2f || candidate.x > WorldConfig.WorldW - 2.2f) continue;
                    if (candidate.y < 2.2f || candidate.y > WorldConfig.WorldH - 2.2f) continue;
                    if (IsPointBlocked(candidate.x, candidate.y, 0.7f)) continue;
                    if (Vector2.Distance(candidate, WorldConfig.AltarPos) <= 4.5f) continue;

                    bool tooClose = false;
                    for (int j = 0; j < positions.Count; j++)
                    {
                        if ((positions[j] - candidate).sqrMagnitude < 0.75f * 0.75f)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    positions.Add(candidate);
                    break;
                }
            }

            if (positions.Count < CrimsonBalance.GirlCliqueMinSize)
                return false;

            for (int i = 0; i < positions.Count; i++)
            {
                GirlEntity g = CreateGirlEntity(chosen, positions[i], false);
                g.HasCliqueAnchor = true;
                g.CliqueAnchor = anchor;
                g.CliqueCohesionLeft = CliqueCohesionDurationSec * UnityEngine.Random.Range(0.88f, 1.12f);
                g.WanderTimer = UnityEngine.Random.Range(0.4f, 1.8f);
                _roamingGirls.Add(g);
            }

            _lastGirlCliqueArchetypeId = chosen.Id;

            Color fxCol = GetCliqueFeedbackColor(chosen);
            SpawnBurst(anchor + Vector2.up * 0.7f, 12, fxCol);
            for (int i = 0; i < positions.Count; i++)
                _fx?.SpawnCharmSparkle(positions[i] + new Vector2(0f, 0.9f));

            _cliquePingPos = anchor;
            _cliquePingColor = fxCol;
            _cliquePingTimer = CliquePingDurationSec;

            _audio?.Play("mystery_chime", 0.55f);

            string zoneName = GetZoneNameAt(anchor);
            string pluralName = GetCliquePluralName(chosen);
            int count = positions.Count;
            ShowToast(CrimsonLoc.Pick6(
                $"Groupe de {count} {pluralName} - {zoneName} !",
                $"Group of {count} {pluralName} - {zoneName}!",
                $"Grupo de {count} {pluralName} - {zoneName}!",
                $"Gruppe von {count} {pluralName} - {zoneName}!",
                $"Gruppo di {count} {pluralName} - {zoneName}!",
                $"Grupo de {count} {pluralName} - {zoneName}!"));

            return true;
        }

        private static Color GetCliqueFeedbackColor(GirlArchetype type)
        {
            if (type == null) return GameCatalog.Hex("#fb7185");
            Color c = type.DressColor;
            float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            if (lum < 0.28f)
            {
                Color acc = type.AccentColor;
                float accLum = acc.r * 0.299f + acc.g * 0.587f + acc.b * 0.114f;
                return accLum >= 0.28f ? acc : Color.Lerp(c, GameCatalog.Hex("#fb7185"), 0.65f);
            }
            return c;
        }

        private string GetCliquePluralName(GirlArchetype type)
        {
            if (type == null) return CrimsonLoc.Pick("Etudiantes", "Students", "Estudiantes");
            switch (type.Id)
            {
                case "study":
                    return CrimsonLoc.Pick("Etudiantes Serieuses", "Studious Students", "Estudiantes Aplicadas");
                case "barista":
                    return CrimsonLoc.Pick("Baristas de Minuit", "Midnight Baristas", "Baristas de Medianoche");
                case "artist":
                    return CrimsonLoc.Pick("Etudiantes en Art", "Art Students", "Estudiantes de Arte");
                case "goth":
                    return CrimsonLoc.Pick("Poetesses Gothiques", "Gothic Poetesses", "Poetisas Goticas");
                case "cheer":
                    return CrimsonLoc.Pick("Capitaines Pom-Pom", "Cheer Captains", "Capitanas Animadoras");
                case "queen":
                    return CrimsonLoc.Pick("Reines de Sororite", "Sorority Queens", "Reinas de Hermandad");
                case "cheer_junior":
                    return CrimsonLoc.Pick("Pom-Pom Girls", "Cheerleaders", "Animadoras");
                case "geek":
                    return CrimsonLoc.Pick("Etudiantes Geeks", "Geek Students", "Estudiantes Geeks");
                case "goth_junior":
                    return CrimsonLoc.Pick("Gothiques", "Goths", "Goticas");
                case "hipster":
                    return CrimsonLoc.Pick("Hipsters", "Hipsters", "Hipsters");
                default:
                    return T(type.Name);
            }
        }
    }
}
