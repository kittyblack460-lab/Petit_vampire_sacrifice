using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // IA DES FILLES EN PANIQUE (FUITE EPERDUE A TRAVERS LE CAMPUS)
        // =====================================================================
        private void CalmPanickedGirl(GirlEntity g)
        {
            if (g == null) return;
            if (_panickedGirls.Remove(g))
            {
                if (g.Go != null) g.Go.transform.localScale = Vector3.one;
                if (g.Sr != null) g.Sr.color = Color.white;
            }
        }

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
            MoveEntityWithSlide(ref g.Pos, dir, GirlPanicRunSpeed, dt, 0.6f, out bool movedAny);
            if (!movedAny)
            {
                st.FleeDir = RotateVec2(dir, UnityEngine.Random.value < 0.5f ? 110f : -110f).normalized;
                dir = st.FleeDir;
            }

            g.Vel = dir * GirlPanicRunSpeed;
            g.Moving = true;
            if (g.CharmProgress > 0f)
                g.CharmProgress = Mathf.Max(0f, g.CharmProgress - dt * 0.35f);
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

            bool showBar = g.CharmProgress > 0.01f;
            if (g.BarBgSr != null)
            {
                g.BarBgSr.enabled = showBar;
                if (showBar) g.BarBgSr.sortingOrder = order + 50;
            }
            if (g.BarFillSr != null)
            {
                g.BarFillSr.enabled = showBar;
                if (showBar)
                {
                    g.BarFillSr.sortingOrder = order + 51;
                    g.BarFillSr.transform.localScale = new Vector3(Mathf.Clamp01(g.CharmProgress), 0.12f, 1f);
                }
            }
            if (g.HeartIndicatorSr != null) g.HeartIndicatorSr.enabled = false;
            if (g.IsTeddyBearGirl) UpdateTeddyBearIndicatorVisual(g, order, dt);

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
        // UTILITAIRES DEPLACEMENT & LABELS PANIQUE
        // =====================================================================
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
