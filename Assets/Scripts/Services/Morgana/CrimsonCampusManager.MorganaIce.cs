using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // GEL DU MONDE PENDANT LES APPARITIONS DE MORGANA
        // - Pendant la visite, Update() ne fait plus avancer que Morgana, la camera et les effets
        // - La joueuse et les filles degelent au depart de Morgana ; les ennemis 2 s plus tard
        // =====================================================================
        private const float MorganaIceWaveSpeed = 26f;
        private const float MorganaIceEnemyExtraSec = 2.0f;
        private const float MorganaIceEnemyDazeSec = 0.5f;
        private const float MorganaIceVisualRange = 24f;
        private const float MorganaIceGrowSec = 0.16f;

        private sealed class MorganaIceBlock
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public SpriteRenderer Host;
            public Color HostColor;
            public Vector2 Pos;
            public float HitAt;
            public float Scale;
            public int Variant;
            public int Stage;
            public bool Hit;
            public bool IsEnemy;
        }

        private readonly List<MorganaIceBlock> _morganaIce = new List<MorganaIceBlock>();
        private SpriteRenderer _morganaIceEyesSr;
        private bool _morganaIceCast;
        private float _morganaIceElapsed;
        private float _morganaIceVeil;
        private float _morganaIceSnowAccum;
        private float _morganaEnemyIceLeft;
        private int _morganaIceCrackSoundStage;

        /// <summary>Monde totalement fige : la visite est en cours.</summary>
        private bool IsMorganaIceHoldActive()
        {
            return _morganaMode == MorganaMode.CampusTaunt;
        }

        /// <summary>Sursis apres la visite : seuls les ennemis restent figes.</summary>
        private bool IsMorganaEnemyIceActive()
        {
            return _morganaEnemyIceLeft > 0f;
        }

        private void ResetMorganaIceState()
        {
            for (int i = _morganaIce.Count - 1; i >= 0; i--) RemoveMorganaIceBlock(i);
            if (_morganaIceEyesSr != null) Destroy(_morganaIceEyesSr.gameObject);
            _morganaIceEyesSr = null;
            _morganaIceCast = false;
            _morganaIceElapsed = 0f;
            _morganaIceVeil = 0f;
            _morganaIceSnowAccum = 0f;
            _morganaEnemyIceLeft = 0f;
            _morganaIceCrackSoundStage = 0;
        }

        // Remplace la boucle de jeu tant que Morgana est la : aucun minuteur ni ennemi n'avance
        private void UpdateMorganaIceHold(float dt)
        {
            _playerVelocity = Vector2.zero;
            _prevPlayerPosForVel = _playerPos;
            _pointerTarget = null;
            _playerMoving = false;
            _altarMoonOfferHolding = false;
            ResetGrimoireHoldState();
            UpdateMenuTimeScale();
            UpdateMorganaAntagonist(dt, dt);
            UpdateParticlesAndLabels(dt);
            UpdateCamera(dt);
            _fx?.Tick(dt, new Vector2(_cam.transform.position.x, _cam.transform.position.y), BuildAtmosphereFrameState(false));
        }

        private void PosePlayerForMorganaIce()
        {
            _pointerTarget = null;
            _playerMoving = false;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            _playerDir = 0;
            if (_playerGo != null)
            {
                _playerGo.transform.localScale = Vector3.one;
                _playerGo.transform.localRotation = Quaternion.identity;
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            }
            RefreshPlayerSprite();
        }

        private void CastMorganaIce()
        {
            _morganaIceCast = true;
            _morganaIceElapsed = 0f;
            _morganaIceCrackSoundStage = 0;
            _fx?.SpawnFrostWave(_morganaPos);
            _audio?.Play("ice_freeze");
            TriggerShake(0.16f, 0.16f);
            CrimsonGamepad.TriggerHapticPulse(0.55f, 0.75f, 0.18f);

            AddMorganaIceBlock(_playerSr, _playerPos, 1f, false);
            for (int i = 0; i < _followers.Count; i++)
                AddMorganaIceBlock(_followers[i].Sr, _followers[i].Pos, GirlScale, false);
            for (int i = 0; i < _roamingGirls.Count; i++)
                AddMorganaIceBlock(_roamingGirls[i].Sr, _roamingGirls[i].Pos, GirlScale, false);
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                // Une attaque deja chargee ne doit pas partir au degel
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                ResetEnemyPatternState(e);
                AddMorganaIceBlock(e.Sr, e.Pos, GetMorganaIceEnemyScale(e.Kind), true);
            }
        }

        private static float GetMorganaIceEnemyScale(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.WerewolfBoss: return 1.95f;
                case EnemyKind.WerewolfAlpha: return 1.65f;
                case EnemyKind.Varehim: return 1.60f;
                case EnemyKind.Werewolf: return 1.42f;
                case EnemyKind.PackHound: return 1.15f;
                default: return 1.28f;
            }
        }

        private void AddMorganaIceBlock(SpriteRenderer host, Vector2 pos, float scale, bool isEnemy)
        {
            if (host == null || (pos - _playerPos).sqrMagnitude > MorganaIceVisualRange * MorganaIceVisualRange) return;
            _morganaIce.Add(new MorganaIceBlock
            {
                Host = host,
                HostColor = host.color,
                Pos = pos,
                HitAt = Vector2.Distance(pos, _morganaPos) / MorganaIceWaveSpeed,
                Scale = scale,
                Variant = _morganaIce.Count,
                Stage = -1,
                IsEnemy = isEnemy
            });
        }

        private void HitMorganaIceBlock(MorganaIceBlock b)
        {
            b.Hit = true;
            b.HostColor = b.Host.color;
            b.Go = new GameObject("MorganaIceberg");
            b.Go.transform.position = new Vector3(b.Pos.x, b.Pos.y, 0f);
            b.Sr = b.Go.AddComponent<SpriteRenderer>();
            _fx?.SpawnFrostCrystalImpact(b.Pos + Vector2.up * 0.6f);

            if (b.Host == _playerSr && _morganaIceEyesSr == null)
            {
                GameObject eyes = new GameObject("MorganaIceEyes");
                eyes.transform.position = new Vector3(_playerPos.x, _playerPos.y + 1.08f, 0f);
                _morganaIceEyesSr = eyes.AddComponent<SpriteRenderer>();
                _morganaIceEyesSr.sprite = MorganaIceSprites.GetGlowingEyes();
            }
        }

        // crack01 : 0 = glace intacte, 1 = sur le point d'eclater
        private void UpdateMorganaIceBlocks(float dt, float crack01)
        {
            _morganaIceElapsed += dt;
            float t = Time.unscaledTime;
            int stage = crack01 <= 0f ? 0 : 1 + Mathf.Min(2, Mathf.FloorToInt(crack01 * 3f));
            if (stage > _morganaIceCrackSoundStage && _morganaIce.Count > 0)
            {
                _morganaIceCrackSoundStage = stage;
                _audio?.Play("ice_crack");
                for (int i = 0; i < _morganaIce.Count && i < 6; i++)
                    _fx?.SpawnFrostCrackChip(_morganaIce[i].Pos + Vector2.up * 0.7f);
            }

            for (int i = _morganaIce.Count - 1; i >= 0; i--)
            {
                MorganaIceBlock b = _morganaIce[i];
                if (b.Host == null)
                {
                    RemoveMorganaIceBlock(i);
                    continue;
                }
                if (!b.Hit)
                {
                    if (_morganaIceElapsed < b.HitAt) continue;
                    HitMorganaIceBlock(b);
                }
                // Pendant le depart de Morgana, seule la glace de la joueuse et des filles se fissure
                float blockCrack = b.IsEnemy && _morganaIceCast ? 0f : crack01;
                int blockStage = blockCrack > 0f ? stage : 0;
                if (b.Stage != blockStage)
                {
                    b.Stage = blockStage;
                    b.Sr.sprite = MorganaIceSprites.GetIceberg(b.Variant, blockStage);
                }
                float grow = EaseOutCubic(Mathf.Clamp01((_morganaIceElapsed - b.HitAt) / MorganaIceGrowSec));
                float shiver = blockCrack > 0.62f ? Mathf.Sin(t * 62f + b.Variant * 2.1f) * 0.035f : 0f;
                b.Go.transform.position = new Vector3(b.Pos.x + shiver, b.Pos.y, 0f);
                b.Go.transform.localScale = new Vector3(b.Scale * Mathf.Lerp(1.12f, 1f, grow), b.Scale * Mathf.Lerp(0.15f, 1f, grow), 1f);
                b.Sr.sortingOrder = b.Host.sortingOrder + 2;
                b.Sr.color = new Color(1f, 1f, 1f, 0.94f + 0.06f * Mathf.Sin(t * 2.4f + b.Variant));
                Color cold = new Color(0.70f, 0.84f, 1f, b.HostColor.a);
                b.Host.color = Color.Lerp(b.HostColor, cold, grow);
            }

            for (int i = 0; i < _projectiles.Count; i++)
            {
                ProjectileEntity p = _projectiles[i];
                if (p != null && p.Sr != null && _morganaIceElapsed >= Vector2.Distance(p.Pos, _morganaPos) / MorganaIceWaveSpeed)
                    p.Sr.color = new Color(0.73f, 0.90f, 1f, 1f);
            }

            if (_morganaIceEyesSr != null && _playerSr != null)
            {
                _morganaIceEyesSr.sortingOrder = _playerSr.sortingOrder + 3;
                _morganaIceEyesSr.color = new Color(1f, 1f, 1f, 0.72f + 0.28f * Mathf.Sin(t * 5.2f));
            }
        }

        private void UpdateMorganaIceAmbience(float dt)
        {
            _morganaIceVeil = Mathf.MoveTowards(_morganaIceVeil, _morganaIceCast ? 1f : 0f, dt * 2.4f);
            if (!_morganaIceCast) return;
            _morganaIceSnowAccum += dt;
            if (_morganaIceSnowAccum < 0.10f) return;
            _morganaIceSnowAccum = 0f;
            _fx?.SpawnFrostCrystalFlake(_playerPos + new Vector2(Random.Range(-11f, 11f), Random.Range(-4f, 8f)));
        }

        // Depart de Morgana : la joueuse et les filles sont libres, les fleches tombent en eclats
        private void ReleaseMorganaIceForPlayer()
        {
            for (int i = _morganaIce.Count - 1; i >= 0; i--)
                if (!_morganaIce[i].IsEnemy) BurstMorganaIceBlock(i);
            if (_morganaIceEyesSr != null) Destroy(_morganaIceEyesSr.gameObject);
            _morganaIceEyesSr = null;

            for (int i = 0; i < _projectiles.Count; i++)
                if (_projectiles[i] != null) _fx?.SpawnIceShardsBurst(_projectiles[i].Pos, 4, false);
            ClearProjectiles();
            ClearHolyWaterZones();

            _morganaIceCast = false;
            _morganaIceCrackSoundStage = 0;
            _morganaEnemyIceLeft = _enemies.Count > 0 ? MorganaIceEnemyExtraSec : 0f;
            _audio?.Play("ice_shatter");
            TriggerShake(0.12f, 0.12f);
            CrimsonGamepad.TriggerHapticPulse(0.45f, 0.85f, 0.12f);
        }

        // Appele a la place de l'IA ennemie pendant le sursis de 2 s
        private void UpdateMorganaEnemyIce(float dt)
        {
            _morganaEnemyIceLeft = Mathf.Max(0f, _morganaEnemyIceLeft - dt);
            UpdateMorganaIceBlocks(dt, 1f - _morganaEnemyIceLeft / MorganaIceEnemyExtraSec);
            if (_morganaEnemyIceLeft > 0f) return;

            if (_morganaIce.Count > 0) _audio?.Play("ice_shatter");
            for (int i = _morganaIce.Count - 1; i >= 0; i--) BurstMorganaIceBlock(i);
            for (int i = 0; i < _enemies.Count; i++)
                if (_enemies[i] != null) _enemies[i].StunTimer = Mathf.Max(_enemies[i].StunTimer, MorganaIceEnemyDazeSec);
            _morganaIceCrackSoundStage = 0;
        }

        private void BurstMorganaIceBlock(int index)
        {
            MorganaIceBlock b = _morganaIce[index];
            if (b.Hit) _fx?.SpawnIceShardsBurst(b.Pos + Vector2.up * 0.7f, b.IsEnemy ? 9 : 7, false);
            RemoveMorganaIceBlock(index);
        }

        private void RemoveMorganaIceBlock(int index)
        {
            MorganaIceBlock b = _morganaIce[index];
            if (b.Host != null && b.Hit) b.Host.color = b.HostColor;
            if (b.Go != null) Destroy(b.Go);
            _morganaIce.RemoveAt(index);
        }

        // Voile bleu nuit sous le HUD
        private void DrawMorganaIceVeil()
        {
            if (_morganaIceVeil <= 0.01f || _whiteTex == null) return;
            Color prev = GUI.color;
            GUI.color = new Color(0.10f, 0.11f, 0.38f, 0.17f * _morganaIceVeil);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            GUI.color = prev;
        }

        private void DrawMorganaVisitContinueButton()
        {
            float a = GetMorganaVisitButtonAlpha();
            if (a <= 0.01f) return;
            string key = _usingGamepad ? CrimsonGamepadLabels.Confirm() : "E";
            string label = (_touchMode ? "" : "[" + key + "]  ") + CrimsonLoc.Pick6("Continuer", "Continue", "Continuar", "Weiter", "Continua", "Continuar");
            float w = Mathf.Max(_touchMode ? 228f : 150f, _morganaBubbleQuoteStyle.CalcSize(new GUIContent(label)).x + 34f);
            Vector2 anchor = WorldToUiPoint(new Vector3(_playerPos.x, _playerPos.y - 0.9f, 0f));
            Rect r = new Rect(Mathf.Clamp(anchor.x - w * 0.5f, 16f, UiW - w - 16f), Mathf.Clamp(anchor.y, 80f, UiH - 150f), w, _touchMode ? 62f : 30f);

            Color prev = GUI.color;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4.2f);
            GUI.color = new Color(Mathf.Lerp(0.55f, 0.88f, pulse), Mathf.Lerp(0.50f, 0.95f, pulse), 1f, a);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(0.065f, 0.018f, 0.125f, a);
            GUI.DrawTexture(new Rect(r.x + 1.6f, r.y + 1.6f, r.width - 3.2f, r.height - 3.2f), _whiteTex);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(r, label, _touchMode ? TouchCounter : _morganaBubbleQuoteStyle);
            GUI.color = prev;
        }
    }
}
