using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SUPER POUVOIR 2 : TEMPS RALENTI (CHRONO)
        // =====================================================================
        private float _slowMoTimeLeft;
        private float _slowMoMoteAccum;
        private float _slowMoTickAccum;
        private float _slowMoClockPulse;
        private int _slowMoTickIndex;

        private const float SlowMoMoteInterval = 0.16f;

        private bool IsSlowMoSuperActive()
        {
            return _slowMoTimeLeft > 0f && !_isDead;
        }

        private void ApplySlowMoAuraVisual(SpriteRenderer auraSr)
        {
            if (auraSr == null) return;
            // Attenuate charm aura so the gothic ground clock dial reads cleanly
            auraSr.color = new Color(1.0f, 0.86f, 0.45f, 0.16f);
        }

        private void TriggerSuperSlowMo()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_slowmo")) return;
            if (IsAnySuperPowerActive()) return;
            if (_superPowerCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Temps Ralenti", "Slow Time", "Tiempo Lento", _superPowerCooldownLeft);
                return;
            }

            _slowMoTimeLeft = GetSuperPowerMaxDuration("super_slowmo");
            _superPowerCooldownLeft = GetSuperPowerMaxCooldown("super_slowmo");
            NotifyContextTipSuperPowerUsed();
            _slowMoMoteAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoTickIndex = 1;
            _slowMoClockPulse = 1f;

            _audio?.Play("time_enter");
            _audio?.SetSuperPowerAudioState(false, true, false);
            _fx?.SpawnChronoWave(_playerPos + Vector2.up * 0.4f, true);
            StartChronoWave(_playerPos, true);
            SpawnInitialChronoAmbientMotes(3);
            TriggerShake(0.14f, 0.16f);
            Color antiqueGold = GameCatalog.Hex("#fbbf24");
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("TEMPS RALENTI ! (5.0s)", "SLOW TIME! (5.0s)", "TIEMPO LENTO! (5.0s)"),
                antiqueGold);
            ShowToast(CrimsonLoc.Pick(
                "Temps Ralenti : le campus tourne a 20% de vitesse (5.0s) !",
                "Slow Time: campus slowed to 20% speed (5.0s)!",
                "Tiempo Lento: el campus corre al 20% de velocidad (5.0s)!"));
            NotifyVarehimImmuneToSuperPower();
        }

        private void ResetSuperSlowMoState()
        {
            _slowMoTimeLeft = 0f;
            _slowMoMoteAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoClockPulse = 0f;
            _slowMoTickIndex = 0;
            ResetSlowMoFx();
        }

        private void UpdateSuperSlowMo(float dt)
        {
            if (_slowMoTimeLeft <= 0f)
            {
                if (_slowMoClockPulse > 0f) _slowMoClockPulse = 0f;
                return;
            }

            _slowMoTimeLeft = Mathf.Max(0f, _slowMoTimeLeft - dt);
            _slowMoClockPulse = Mathf.Max(0f, _slowMoClockPulse - dt * 2.6f);

            // World-space suspended gold motes around camera (~8-10 concurrent)
            if (_slowMoTimeLeft > 0.15f && _cam != null)
            {
                _slowMoMoteAccum += dt;
                if (_slowMoMoteAccum >= SlowMoMoteInterval)
                {
                    _slowMoMoteAccum = Mathf.Clamp(_slowMoMoteAccum - SlowMoMoteInterval, 0f, SlowMoMoteInterval * 0.5f);
                    SpawnOneChronoAmbientMoteInView();
                }
            }

            // Horological tick-tock: audio + ground clock hand micro-spring only (no rings/hearts)
            _slowMoTickAccum += dt;
            float tickInterval = _slowMoTimeLeft <= 0.65f ? 0.26f : 0.52f;
            if (_slowMoTickAccum >= tickInterval && _slowMoTimeLeft > 0f)
            {
                _slowMoTickAccum = Mathf.Clamp(_slowMoTickAccum - tickInterval, 0f, tickInterval * 0.5f);
                _slowMoTickIndex++;
                _slowMoClockPulse = 1f;
                _audio?.Play(_slowMoTickIndex % 2 == 0 ? "clock_tock" : "clock_tick");
            }

            if (_slowMoTimeLeft <= 0f)
            {
                _slowMoClockPulse = 0f;
                _audio?.Play("time_exit");
                _fx?.SpawnChronoWave(_playerPos + Vector2.up * 0.4f, false);
                StartChronoWave(_playerPos, false);
            }
        }

        private void SpawnInitialChronoAmbientMotes(int count)
        {
            if (_cam == null || _fx == null) return;
            for (int i = 0; i < count; i++)
                SpawnOneChronoAmbientMoteInView();
        }

        private void SpawnOneChronoAmbientMoteInView()
        {
            if (_cam == null || _fx == null) return;
            float halfH = _cam.orthographicSize * 0.90f;
            float halfW = halfH * Mathf.Max(1.2f, _cam.aspect);
            Vector3 cp = _cam.transform.position;
            Vector2 motePos = new Vector2(
                cp.x + Random.Range(-halfW, halfW),
                cp.y + Random.Range(-halfH, halfH));
            _fx.SpawnChronoAmbientMote(motePos);
        }
    }
}
