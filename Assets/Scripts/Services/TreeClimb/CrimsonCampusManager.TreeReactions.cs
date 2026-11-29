using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private class WolfTreeState
        {
            public bool Retreating;
            public Vector2 RetreatDir;
            public float RetreatTimer;
            public float RetreatDuration;
            public float OrbitAngle;
            public float OrbitDir;
            public float HopCooldown;
            public float HopTimer;
            public float HopDuration;
            public float LabelCooldown;
        }

        private class GirlPanicState
        {
            public float PanicTimer;
            public float RecharmLockTimer;
            public float ZigZagTimer;
            public Vector2 FleeDir;
            public float LabelCooldown;
            public float DustTimer;
        }

        private readonly Dictionary<EnemyEntity, WolfTreeState> _wolfTreeStates = new Dictionary<EnemyEntity, WolfTreeState>();
        private readonly Dictionary<GirlEntity, GirlPanicState> _panickedGirls = new Dictionary<GirlEntity, GirlPanicState>();

        private bool _treeWeakenedActive;
        private float _treeWeaknessIntensity;
        private int _treeWeaknessGirlsRemaining;
        private int _treeWeaknessGirlsTotal;
        private float _treeWeaknessLabelTimer;

        private const float WolfTreeOrbitRadius = 1.65f;
        private const float WolfTreeRetreatDuration = 1.6f;
        private const float GirlPanicRunSpeed = 5.0f;

        // =====================================================================
        // ETAT ENNEMIS & DECLENCHEMENT DES 2 SECONDES DANS L'ARBRE
        // =====================================================================
        private bool HasAnyActiveEnemy()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                if (!IsEnemyTreeRetreating(e))
                    return true;
            }
            return false;
        }

        private bool HasActiveWerewolf()
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                if ((e.Kind == EnemyKind.Werewolf || e.Kind == EnemyKind.WerewolfAlpha) && !IsEnemyTreeRetreating(e))
                    return true;
            }
            return false;
        }

        private void ForceAllRemainingEnemiesToRetreat(Vector2 treePos)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || IsEnemyTreeRetreating(e)) continue;

                WolfTreeState st = GetOrCreateWolfTreeState(e, treePos);
                st.Retreating = true;
                st.RetreatDuration = WolfTreeRetreatDuration;
                st.RetreatTimer = WolfTreeRetreatDuration;
                st.RetreatDir = ComputeWolfBorderFleeDir(e.Pos, treePos);
                st.HopTimer = 0f;

                e.LungeActive = 0f;
                e.TelegraphTimer = 0f;
                e.AttackTimer = 99f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                e.LifeLeft = Mathf.Max(e.LifeLeft, WolfTreeRetreatDuration + 0.35f);
            }
        }

        private bool IsEnemyTreeRetreating(EnemyEntity e)
        {
            if (e == null) return false;
            return _wolfTreeStates.TryGetValue(e, out WolfTreeState st) && st != null && st.Retreating;
        }

        private bool IsWolfTreeRetreating(EnemyEntity e) => IsEnemyTreeRetreating(e);

        private void OnTreePerchTwoSecondsReached(Vector2 treePos)
        {
            // 1. Reaction de TOUS les ennemis apres 2 secondes : ils abandonnent et quittent le campus
            int retreatedEnemies = 0;
            bool hadWolf = false;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                if (IsEnemyTreeRetreating(e)) continue;

                WolfTreeState st = GetOrCreateWolfTreeState(e, treePos);
                st.Retreating = true;
                st.RetreatDuration = WolfTreeRetreatDuration;
                st.RetreatTimer = WolfTreeRetreatDuration;
                st.RetreatDir = ComputeWolfBorderFleeDir(e.Pos, treePos);
                st.HopTimer = 0f;

                e.LungeActive = 0f;
                e.TelegraphTimer = 0f;
                e.AttackTimer = Mathf.Max(e.AttackTimer, WolfTreeRetreatDuration + 1.0f);
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                e.LifeLeft = Mathf.Max(e.LifeLeft, WolfTreeRetreatDuration + 0.5f);

                bool isWolf = e.Kind == EnemyKind.Werewolf || e.Kind == EnemyKind.WerewolfAlpha;
                if (isWolf) hadWolf = true;
                string giveUpLabel = isWolf
                    ? CrimsonLoc.Pick("GRR... ABANDON !", "GRR... GAVE UP!", "GRR... SE VAN!")
                    : CrimsonLoc.Pick("ABANDON !", "GAVE UP!", "SE RETIRA!");
                SpawnFloatLabel(
                    e.Pos + Vector2.up * 1.45f,
                    giveUpLabel,
                    GameCatalog.Hex("#fbbf24"));
                retreatedEnemies++;
            }

            // 2. Reaction des filles qui suivaient au meme seuil de 2 secondes : panique et dispersion
            //    Sans debuff d'affaiblissement/drain de sang (perdre la meute est le compromis juste)
            int scatteredCount = 0;
            int labelsSpawned = 0;
            int totalFollowers = _followers.Count;

            for (int i = 0; i < totalFollowers; i++)
            {
                GirlEntity f = _followers[i];
                if (f == null) continue;

                if (_state != null && _state.girlCounts != null && f.Type != null &&
                    f.Type.Index >= 0 && f.Type.Index < _state.girlCounts.Length)
                {
                    _state.girlCounts[f.Type.Index] = Math.Max(0, _state.girlCounts[f.Type.Index] - 1);
                }

                f.Following = false;
                f.CharmProgress = 0f;
                if (f.HeartIndicatorSr != null) f.HeartIndicatorSr.enabled = false;
                if (f.BarBgSr != null) f.BarBgSr.enabled = false;
                if (f.BarFillSr != null) f.BarFillSr.enabled = false;

                Vector2 away = f.Pos - treePos;
                if (away.sqrMagnitude < 0.04f)
                {
                    float fallbackAng = (i / (float)Mathf.Max(1, totalFollowers)) * Mathf.PI * 2f;
                    away = new Vector2(Mathf.Cos(fallbackAng), Mathf.Sin(fallbackAng));
                }
                else
                {
                    away.Normalize();
                }

                // Eventail de fuite pour qu'elles s'eparpillent dans toutes les directions
                float spreadDeg = (totalFollowers > 1)
                    ? Mathf.Lerp(-72f, 72f, i / (float)(totalFollowers - 1)) + UnityEngine.Random.Range(-18f, 18f)
                    : UnityEngine.Random.Range(-30f, 30f);
                Vector2 fleeDir = RotateVec2(away, spreadDeg).normalized;

                _panickedGirls[f] = new GirlPanicState
                {
                    PanicTimer = UnityEngine.Random.Range(8.5f, 12.5f),
                    RecharmLockTimer = 1.6f,
                    ZigZagTimer = UnityEngine.Random.Range(0.45f, 0.85f),
                    FleeDir = fleeDir,
                    LabelCooldown = UnityEngine.Random.Range(0.9f, 2.2f),
                    DustTimer = 0.08f
                };

                f.Vel = fleeDir * GirlPanicRunSpeed;
                f.Moving = true;
                if (!_roamingGirls.Contains(f))
                    _roamingGirls.Add(f);

                SpawnBurst(f.Pos + Vector2.up * 0.6f, 5, GameCatalog.Hex("#fda4af"));

                if (labelsSpawned < 4)
                {
                    string panicText = PickGirlPanicLabel(labelsSpawned);
                    SpawnFloatLabel(f.Pos + Vector2.up * 1.35f, panicText, GameCatalog.Hex("#fda4af"));
                    labelsSpawned++;
                }

                scatteredCount++;
            }

            if (totalFollowers > 0)
                _followers.Clear();

            _treeWeakenedActive = false;

            if (retreatedEnemies > 0 && scatteredCount > 0)
            {
                TriggerShake(0.22f, 0.24f);
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.28f);
                _audio?.Play(hadWolf ? "wolf_howl" : "threat_up");
                ShowToast(CrimsonLoc.Pick(
                    $"Les ennemis partent, mais tes {scatteredCount} filles fuient en panique !",
                    $"Enemies left, but your {scatteredCount} girls fled in panic!",
                    $"Los enemigos se fueron, pero tus {scatteredCount} chicas huyeron!"));
            }
            else if (retreatedEnemies > 0)
            {
                _audio?.Play(hadWolf ? "wolf_howl" : "pulse");
                ShowToast(CrimsonLoc.Pick(
                    "Les ennemis abandonnent et s'en vont !",
                    "The enemies gave up and left!",
                    "Los enemigos se rindieron y se fueron!"));
            }
            else if (scatteredCount > 0)
            {
                TriggerShake(0.20f, 0.22f);
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.26f);
                _audio?.Play("threat_up");
                ShowToast(CrimsonLoc.Pick(
                    $"Tes {scatteredCount} filles fuient en panique !",
                    $"Your {scatteredCount} girls fled in panic!",
                    $"Tus {scatteredCount} chicas huyeron en panico!"));
            }
        }

        // =====================================================================
        // IA DES ENNEMIS FACE A UN JOUEUR PERCHE DANS UN ARBRE (TOUS TYPES)
        // =====================================================================
        private static Sprite GetEnemyTreeSprite(EnemyKind kind, int frame, bool activePose)
        {
            switch (kind)
            {
                case EnemyKind.PackHound:
                    return PixelSpriteFactory.GetPackHoundSprite(frame, activePose);
                case EnemyKind.Exorcist:
                    return PixelSpriteFactory.GetExorcistSprite(frame, activePose);
                case EnemyKind.HunterElite:
                    return PixelSpriteFactory.GetHunterEliteSprite(activePose ? 0 : frame, activePose);
                case EnemyKind.Hunter:
                    return PixelSpriteFactory.GetHunterSprite(frame, activePose);
                case EnemyKind.WerewolfAlpha:
                    return PixelSpriteFactory.GetWerewolfAlphaSprite(activePose ? 0 : frame, activePose);
                default:
                    return activePose
                        ? PixelSpriteFactory.GetWerewolfLungeSprite()
                        : PixelSpriteFactory.GetWerewolfSprite(frame, false);
            }
        }

        private bool UpdateWerewolfTreeBehavior(EnemyEntity e, float baseWolfSpd, float enemySlow, float dt)
        {
            return UpdateEnemyTreeBehavior(e, baseWolfSpd, enemySlow, dt);
        }

        private bool UpdateEnemyTreeBehavior(EnemyEntity e, float baseSpd, float enemySlow, float dt)
        {
            if (e == null || e.Go == null || e.Sr == null) return false;
            bool isLargeThreat = e.Kind == EnemyKind.WerewolfAlpha || e.Kind == EnemyKind.HunterElite;

            // Cas A : l'ennemi a abandonne et quitte le campus
            if (IsEnemyTreeRetreating(e))
            {
                WolfTreeState st = _wolfTreeStates[e];
                st.RetreatTimer -= dt;
                e.LungeActive = 0f;
                e.TelegraphTimer = 0f;
                e.AttackTimer = Mathf.Max(e.AttackTimer, 1.0f);
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;

                float spd = baseSpd * 1.35f * enemySlow;
                Vector2 moveDir = st.RetreatDir.sqrMagnitude > 0.001f ? st.RetreatDir.normalized : Vector2.right;
                MoveEntityWithSlide(ref e.Pos, moveDir, spd, dt, 0.5f, out bool movedAny);
                if (!movedAny)
                {
                    st.RetreatDir = RotateVec2(moveDir, 38f).normalized;
                    moveDir = st.RetreatDir;
                }

                e.WalkTimer += dt * 15f;
                int frame = Mathf.FloorToInt(e.WalkTimer) % 4;
                float fadeWindow = Mathf.Max(0.25f, st.RetreatDuration * 0.45f);
                float alpha = Mathf.Clamp01(st.RetreatTimer / fadeWindow);

                e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y, 0f);
                e.Go.transform.localScale = Vector3.one;
                e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
                e.Sr.sprite = GetEnemyTreeSprite(e.Kind, frame, false);
                e.Sr.flipX = moveDir.x < -0.1f;
                e.Sr.color = new Color(0.86f, 0.86f, 0.94f, alpha);

                if (e.AlertRingSr != null)
                    e.AlertRingSr.enabled = false;
                if (e.AuraSr != null)
                {
                    e.AuraSr.transform.Rotate(0f, 0f, dt * 36f);
                    e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
                    Color ac = e.AuraSr.color;
                    e.AuraSr.color = new Color(ac.r, ac.g, ac.b, alpha * 0.55f);
                }

                bool nearBorder = e.Pos.x <= WorldConfig.BorderPad + 0.75f
                    || e.Pos.x >= WorldConfig.WorldW - WorldConfig.BorderPad - 0.75f
                    || e.Pos.y <= WorldConfig.BorderPad + 0.75f
                    || e.Pos.y >= WorldConfig.WorldH - WorldConfig.BorderPad - 0.75f;

                if (st.RetreatTimer <= 0f || nearBorder)
                {
                    e.LifeLeft = 0f;
                    // Evite le doublon du toast generique de repli (deja annonce lors de l'abandon)
                    e.IsRaidUnit = true;
                    _wolfTreeStates.Remove(e);
                }

                return true;
            }

            // Cas B : le joueur est dans un arbre -> aucun ennemi ne peut grimper, tirer ni lancer de sort
            if (IsPlayerInTree())
            {
                Vector2 treePos = GetActiveClimbTreePos();
                WolfTreeState st = GetOrCreateWolfTreeState(e, treePos);

                e.LungeActive = 0f;
                e.TelegraphTimer = 0f;
                e.AttackTimer = Mathf.Max(e.AttackTimer, 0.6f);
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;

                Vector2 fromTree = e.Pos - treePos;
                float distFromTree = fromTree.magnitude;
                Vector2 moveDir;
                float visualOffsetY = 0f;
                float scaleX = 1f;
                float scaleY = 1f;
                bool hopping = false;

                bool approaching = false;
                if (distFromTree > WolfTreeOrbitRadius + 0.45f)
                {
                    approaching = true;
                    moveDir = distFromTree > 0.01f ? -fromTree / distFromTree : Vector2.right;
                    float approachSpd = baseSpd * 1.05f * enemySlow;
                    MoveEntityWithSlide(ref e.Pos, moveDir, approachSpd, dt, 0.5f, out _);
                    Vector2 updated = e.Pos - treePos;
                    if (updated.sqrMagnitude > 0.01f)
                        st.OrbitAngle = Mathf.Atan2(updated.y, updated.x);
                }
                else
                {
                    // Reste au pied de l'arbre en s'agitant avec frustration vers le vampire
                    st.HopCooldown -= dt;
                    if (st.HopTimer > 0f)
                    {
                        st.HopTimer = Mathf.Max(0f, st.HopTimer - dt);
                        float t = 1f - (st.HopTimer / Mathf.Max(0.01f, st.HopDuration));
                        float barkPulse = Mathf.Sin(t * Mathf.PI);
                        visualOffsetY = barkPulse * 0.24f;
                        scaleX = 1f + barkPulse * 0.14f;
                        scaleY = 1f + barkPulse * 0.16f;
                        hopping = true;
                    }
                    else if (st.HopCooldown <= 0f)
                    {
                        st.HopDuration = 0.28f;
                        st.HopTimer = st.HopDuration;
                        st.HopCooldown = UnityEngine.Random.Range(0.42f, 0.72f);
                        _fx?.SpawnEnemyCue(e.Pos + Vector2.up * 0.7f, Vector2.up, false);
                    }
                }

                st.LabelCooldown -= dt;
                if (st.LabelCooldown <= 0f && distFromTree < 3.8f)
                {
                    st.LabelCooldown = UnityEngine.Random.Range(1.25f, 2.0f);
                    string bark = PickEnemyFrustratedLabel(e.Kind);
                    SpawnFloatLabel(e.Pos + Vector2.up * 1.45f, bark, GameCatalog.Hex("#fb923c"));
                }

                int frame = 0;
                if (approaching)
                {
                    e.WalkTimer += dt * 13.5f;
                    frame = Mathf.FloorToInt(e.WalkTimer) % 4;
                }

                e.Go.transform.position = new Vector3(e.Pos.x, e.Pos.y + visualOffsetY, 0f);
                e.Go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
                e.Sr.sprite = GetEnemyTreeSprite(e.Kind, frame, hopping);
                e.Sr.flipX = (treePos.x - e.Pos.x) < -0.05f;
                e.Sr.color = hopping
                    ? Color.Lerp(Color.white, new Color(1f, 0.76f, 0.56f, 1f), 0.55f)
                    : Color.white;

                if (e.AlertRingSr != null)
                {
                    e.AlertRingSr.enabled = true;
                    float pulse = (isLargeThreat ? 1.38f : 1.25f) + Mathf.Sin(Time.time * 10f) * 0.15f;
                    e.AlertRingSr.transform.localScale = Vector3.one * pulse;
                }

                if (e.AuraSr != null)
                {
                    e.AuraSr.transform.Rotate(0f, 0f, dt * 52f);
                    e.AuraSr.sortingOrder = e.Sr.sortingOrder - 1;
                    float auraPulse = 1.05f + Mathf.Sin(Time.time * 6f) * 0.12f;
                    e.AuraSr.transform.localScale = Vector3.one * auraPulse;
                }

                return true;
            }

            // Cas C : retour au comportement normal hors arbre
            if (_wolfTreeStates.Remove(e))
            {
                e.Go.transform.localScale = Vector3.one;
                if (e.AlertRingSr != null) e.AlertRingSr.enabled = true;
            }
            return false;
        }

        // =====================================================================
        // IA DES FILLES EN PANIQUE (FUITE EPERDUE A TRAVERS LE CAMPUS)
        // =====================================================================
        private bool UpdatePanickedRoamingGirl(GirlEntity g, float dt)
        {
            if (g == null || !_panickedGirls.TryGetValue(g, out GirlPanicState st) || st == null)
                return false;

            if (g.Go == null || g.Sr == null)
            {
                _panickedGirls.Remove(g);
                return false;
            }

            st.PanicTimer -= dt;
            st.RecharmLockTimer = Mathf.Max(0f, st.RecharmLockTimer - dt);

            if (st.PanicTimer <= 0f)
            {
                g.Go.transform.localScale = Vector3.one;
                g.Sr.color = Color.white;
                _panickedGirls.Remove(g);
                return false;
            }

            // Si le verrou de fuite est ecoule et que le vampire (au sol) la rattrape dans son aura :
            // on laisse UpdateRoamingGirls reprendre la main pour la re-charmer.
            if (st.RecharmLockTimer <= 0f && !IsPlayerInTree() &&
                g.Type != null && GetAllure() >= g.Type.ReqAllure &&
                Vector2.Distance(g.Pos, _playerPos) <= GetCharmAuraRadius())
            {
                g.Sr.color = Color.white;
                return false;
            }

            st.ZigZagTimer -= dt;
            if (st.ZigZagTimer <= 0f)
            {
                st.ZigZagTimer = UnityEngine.Random.Range(0.45f, 0.85f);
                Vector2 threatPos = IsPlayerInTree() ? GetActiveClimbTreePos() : _playerPos;
                Vector2 away = g.Pos - threatPos;
                if (away.sqrMagnitude < 0.04f)
                    away = st.FleeDir.sqrMagnitude > 0.01f ? st.FleeDir.normalized : Vector2.right;
                else
                    away.Normalize();

                // Evite de rester coincee contre les bords du campus
                Vector2 borderPush = Vector2.zero;
                float margin = WorldConfig.BorderPad + 4.5f;
                if (g.Pos.x < margin) borderPush.x += 1f;
                else if (g.Pos.x > WorldConfig.WorldW - margin) borderPush.x -= 1f;
                if (g.Pos.y < margin) borderPush.y += 1f;
                else if (g.Pos.y > WorldConfig.WorldH - margin) borderPush.y -= 1f;

                Vector2 combined = (away + borderPush * 1.15f);
                if (combined.sqrMagnitude < 0.01f) combined = away;
                st.FleeDir = RotateVec2(combined.normalized, UnityEngine.Random.Range(-50f, 50f)).normalized;
            }

            Vector2 dir = st.FleeDir.sqrMagnitude > 0.001f ? st.FleeDir.normalized : Vector2.right;
            MoveEntityWithSlide(ref g.Pos, dir, GirlPanicRunSpeed, dt, 0.75f, out bool movedAny);
            if (!movedAny)
            {
                st.FleeDir = RotateVec2(dir, UnityEngine.Random.value < 0.5f ? 110f : -110f).normalized;
                dir = st.FleeDir;
            }

            g.Vel = dir * GirlPanicRunSpeed;
            g.Moving = true;
            g.CharmProgress = 0f;
            g.WalkTimer += dt * 15f;
            g.Frame = Mathf.FloorToInt(g.WalkTimer) % 4;
            g.Dir = Mathf.Abs(dir.x) > Mathf.Abs(dir.y)
                ? (dir.x > 0f ? 3 : 2)
                : (dir.y > 0f ? 1 : 0);

            float wobble = Mathf.Sin(Time.time * 24f + g.Seed) * 0.09f;
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 16f + g.Seed)) * 0.14f;
            g.Go.transform.position = new Vector3(g.Pos.x, g.Pos.y + hop, 0f);
            g.Go.transform.localScale = new Vector3(1f - wobble * 0.65f, 1f + wobble, 1f);

            int order = Mathf.RoundToInt(-g.Pos.y * 100f);
            g.Sr.sortingOrder = order;
            if (g.Type != null)
                g.Sr.sprite = PixelSpriteFactory.GetGirlSprite(g.Type, false, g.Dir, g.Frame, g.Variant);
            g.Sr.color = Color.Lerp(Color.white, new Color(1f, 0.80f, 0.84f, 1f), 0.52f + 0.32f * Mathf.Sin(Time.time * 18f + g.Seed));

            if (g.BarBgSr != null) g.BarBgSr.enabled = false;
            if (g.BarFillSr != null) g.BarFillSr.enabled = false;
            if (g.HeartIndicatorSr != null) g.HeartIndicatorSr.enabled = false;

            st.DustTimer -= dt;
            if (st.DustTimer <= 0f)
            {
                st.DustTimer = 0.16f;
                _fx?.SpawnFootstepDust(g.Pos + Vector2.up * 0.06f, new Color(0.95f, 0.78f, 0.84f, 0.50f));
            }

            st.LabelCooldown -= dt;
            if (st.LabelCooldown <= 0f)
            {
                st.LabelCooldown = UnityEngine.Random.Range(2.1f, 3.6f);
                string cry = UnityEngine.Random.value < 0.5f
                    ? "AAAH!"
                    : (UnityEngine.Random.value < 0.5f ? "!" : CrimsonLoc.Pick("AU SECOURS !", "HELP!", "SOCORRO!"));
                SpawnFloatLabel(g.Pos + Vector2.up * 1.3f, cry, GameCatalog.Hex("#fda4af"));
            }

            return true;
        }

        // =====================================================================
        // SYSTEME D'AFFAIBLISSEMENT DU JOUEUR TANT QU'IL N'A PAS RETROUVE SES FILLES
        // =====================================================================
        private bool IsPlayerTreeWeakened() => _treeWeakenedActive;

        private float GetTreeWeaknessLevel() => _treeWeakenedActive ? _treeWeaknessIntensity : 0f;

        private int GetTreeWeaknessGirlsRemaining() => _treeWeaknessGirlsRemaining;

        private int GetTreeWeaknessGirlsTotal() => _treeWeaknessGirlsTotal;

        private float GetTreeWeaknessSpeedMult()
        {
            if (!_treeWeakenedActive) return 1f;
            return Mathf.Lerp(0.86f, 0.68f, _treeWeaknessIntensity);
        }

        private float GetTreeWeaknessCharmMult()
        {
            return _treeWeakenedActive ? 0.80f : 1f;
        }

        private void UpdateTreeWeakness(float dt)
        {
            if (!_treeWeakenedActive) return;

            _treeWeaknessIntensity = Mathf.Min(1f, _treeWeaknessIntensity + dt * 0.045f);

            if (_state != null && _state.blood > 0.0)
            {
                double drainPerSec = Mathf.Lerp(0.6f, 2.2f, _treeWeaknessIntensity)
                    + _state.blood * 0.004 * _treeWeaknessIntensity;
                _state.blood = Math.Max(0.0, _state.blood - drainPerSec * dt);
            }

            _treeWeaknessLabelTimer -= dt;
            if (_treeWeaknessLabelTimer <= 0f)
            {
                _treeWeaknessLabelTimer = 2.6f;
                SpawnFloatLabel(
                    _playerPos + Vector2.up * 1.45f,
                    CrimsonLoc.Pick("AFFAIBLI...", "WEAKENING...", "DEBILITANDOTE..."),
                    GameCatalog.Hex("#fca5a5"));
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, Mathf.Lerp(0.10f, 0.22f, _treeWeaknessIntensity));
            }
        }

        private void NotifyGirlCharmedForTreeWeakness(GirlEntity g)
        {
            if (g != null && _panickedGirls.Remove(g) && g.Sr != null)
                g.Sr.color = Color.white;

            if (!_treeWeakenedActive) return;

            _treeWeaknessGirlsRemaining = Math.Max(0, _treeWeaknessGirlsRemaining - 1);
            _treeWeaknessIntensity = Mathf.Max(0.15f, _treeWeaknessIntensity - 0.25f);

            if (_treeWeaknessGirlsRemaining <= 0)
            {
                _treeWeakenedActive = false;
                _treeWeaknessIntensity = 0f;
                _treeWeaknessGirlsTotal = 0;
                _treeWeaknessLabelTimer = 0f;

                SpawnBurst(_playerPos + Vector2.up * 0.7f, 12, GameCatalog.Hex("#fda4af"));
                _audio?.Play("woo");
                ShowToast(CrimsonLoc.Pick(
                    "Force retrouvee ! Tes filles sont de retour !",
                    "Strength restored! Your girls are back!",
                    "Fuerza recuperada! Tus chicas han vuelto!"));
            }
        }

        private void ResetTreeReactionsState()
        {
            _wolfTreeStates.Clear();
            _panickedGirls.Clear();
            _treeWeakenedActive = false;
            _treeWeaknessIntensity = 0f;
            _treeWeaknessGirlsRemaining = 0;
            _treeWeaknessGirlsTotal = 0;
            _treeWeaknessLabelTimer = 0f;
        }

        // =====================================================================
        // UTILITAIRES INTERNES
        // =====================================================================
        private WolfTreeState GetOrCreateWolfTreeState(EnemyEntity e, Vector2 treePos)
        {
            if (!_wolfTreeStates.TryGetValue(e, out WolfTreeState st) || st == null)
            {
                Vector2 rel = e.Pos - treePos;
                float startAng = rel.sqrMagnitude > 0.001f
                    ? Mathf.Atan2(rel.y, rel.x)
                    : UnityEngine.Random.Range(0f, Mathf.PI * 2f);

                st = new WolfTreeState
                {
                    OrbitAngle = startAng,
                    OrbitDir = UnityEngine.Random.value < 0.5f ? 1f : -1f,
                    HopCooldown = UnityEngine.Random.Range(0.45f, 1.15f),
                    LabelCooldown = UnityEngine.Random.Range(0.65f, 1.65f)
                };
                _wolfTreeStates[e] = st;
            }
            return st;
        }

        private static Vector2 ComputeWolfBorderFleeDir(Vector2 wolfPos, Vector2 treePos)
        {
            float distLeft = wolfPos.x - WorldConfig.BorderPad;
            float distRight = (WorldConfig.WorldW - WorldConfig.BorderPad) - wolfPos.x;
            float distBottom = wolfPos.y - WorldConfig.BorderPad;
            float distTop = (WorldConfig.WorldH - WorldConfig.BorderPad) - wolfPos.y;

            Vector2 toNearestBorder = Vector2.left;
            float minDist = distLeft;
            if (distRight < minDist) { minDist = distRight; toNearestBorder = Vector2.right; }
            if (distBottom < minDist) { minDist = distBottom; toNearestBorder = Vector2.down; }
            if (distTop < minDist) { toNearestBorder = Vector2.up; }

            Vector2 awayFromTree = wolfPos - treePos;
            awayFromTree = awayFromTree.sqrMagnitude > 0.01f ? awayFromTree.normalized : toNearestBorder;

            Vector2 combined = awayFromTree * 0.65f + toNearestBorder * 0.85f;
            return combined.sqrMagnitude > 0.01f ? combined.normalized : toNearestBorder;
        }

        private void MoveEntityWithSlide(ref Vector2 pos, Vector2 moveDir, float speed, float dt, float radius, out bool movedAny)
        {
            float nx = pos.x + moveDir.x * speed * dt;
            float ny = pos.y + moveDir.y * speed * dt;
            bool movedX = false;
            bool movedY = false;

            if (!IsPointBlocked(nx, pos.y, radius)) { pos.x = nx; movedX = true; }
            if (!IsPointBlocked(pos.x, ny, radius)) { pos.y = ny; movedY = true; }

            if (!movedX && Mathf.Abs(moveDir.x) > 0.2f)
            {
                float slideY = pos.y + (moveDir.y >= 0f ? 1f : -1f) * speed * dt;
                if (!IsPointBlocked(pos.x, slideY, radius)) { pos.y = slideY; movedY = true; }
            }
            if (!movedY && Mathf.Abs(moveDir.y) > 0.2f)
            {
                float slideX = pos.x + (moveDir.x >= 0f ? 1f : -1f) * speed * dt;
                if (!IsPointBlocked(slideX, pos.y, radius)) { pos.x = slideX; movedX = true; }
            }

            movedAny = movedX || movedY;
        }

        private static string PickEnemyFrustratedLabel(EnemyKind kind)
        {
            int r = UnityEngine.Random.Range(0, 3);
            if (kind == EnemyKind.Werewolf || kind == EnemyKind.WerewolfAlpha || kind == EnemyKind.PackHound)
            {
                if (r == 0) return "GRRR!";
                if (r == 1) return "GRR?!";
                return CrimsonLoc.Pick("DESCENDS !", "GET DOWN!", "BAJA!!");
            }
            if (r == 0) return CrimsonLoc.Pick("DESCENDS !", "GET DOWN!", "BAJA!!");
            if (r == 1) return CrimsonLoc.Pick("LACHE !", "COWARD!", "COBARDE!");
            return CrimsonLoc.Pick("HORS PORTEE !", "OUT OF REACH!", "FUERA DE ALCANCE!");
        }

        private static string PickGirlPanicLabel(int index)
        {
            switch (index % 4)
            {
                case 0: return CrimsonLoc.Pick("AAAH !!", "AAAH!!", "AAAH!!");
                case 1: return CrimsonLoc.Pick("AU SECOURS !", "HELP!!", "SOCORRO!!");
                case 2: return CrimsonLoc.Pick("OU EST-IL ?!", "WHERE IS HE?!", "DONDE ESTA?!");
                default: return CrimsonLoc.Pick("FUYONS !!", "RUN AWAY!!", "CORRAN!!");
            }
        }
    }
}
