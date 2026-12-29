using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Les pouvoirs eclairent le decor et le relief du sol : dash simple cramoisi, second dash amethyste, charme rose
    /// (CrimsonCampusManager.CharmLights.cs), gel bleu, sacrifice rouge sang, orbes de sang.
    /// Lit seulement l'etat du jeu, a chaque image ; monte vite, s'eteint en douceur. Rien pendant le duel de Morgana.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        // Composante negative : couleur retiree au decor (voir CampusLightLayer.Power)
        // Le dash prend la couleur de la chauve-souris affichee : cramoisi ou rose neon, puis amethyste pour le second
        private static readonly Color DashLightColor = new Color(1.02f, -0.34f, 0.16f);
        private static readonly Color DashNeonLightColor = new Color(1.02f, -0.34f, 0.52f);
        private static readonly Color SecondDashLightColor = new Color(0.50f, -0.34f, 1.05f);
        private static readonly Color FreezeLightColor = new Color(-0.34f, 0.14f, 0.95f);
        private static readonly Color BloodLightColor = new Color(1.05f, -0.36f, -0.34f);

        /// <summary>Force du dash, du charme, du sacrifice et de ses orbes : reglage de la creatrice. Le gel n'est pas concerne.</summary>
        private const float PowerLightGain = 0.5f;

        private const int DashTrailLights = 5;
        private const float DashTrailStep = 1.3f;
        private const float DashFade = 0.50f, FreezeFade = 0.80f;
        private const int FreezePrisonLights = 6;
        private const int OrbLights = 8;

        private readonly Vector2[] _dashTrailPos = new Vector2[DashTrailLights];
        private readonly float[] _dashTrailPower = new float[DashTrailLights];
        private readonly Color[] _dashTrailColor = new Color[DashTrailLights];
        private Color _dashLightColor = DashLightColor;
        private int _dashTrailNext;
        private Vector2 _dashLightPos;
        private float _dashLight;
        private float _freezeLight, _freezeFlash;
        private Vector2 _sacrificeLightPos;
        private float _sacrificeGlow, _sacrificeFlash, _sacrificeReach;
        private readonly Vector2[] _nearLightPos = new Vector2[OrbLights];
        private readonly float[] _nearLightDist = new float[OrbLights];
        private readonly float[] _nearLightPower = new float[OrbLights];
        private int _nearLightCount;

        private void ResetPowerLights()
        {
            for (int i = 0; i < DashTrailLights; i++) _dashTrailPower[i] = 0f;
            _dashLight = _freezeLight = _freezeFlash = _sacrificeGlow = _sacrificeFlash = 0f;
            ResetCharmLights();
            _fx?.ClearPowerLights();
        }

        private void UpdatePowerLights()
        {
            if (_fx == null) return;
            _fx.ClearPowerLights();
            if (!_fx.LightLayerVisible) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime); // suit le ralenti des menus
            bool quiet = _isDead || IsMorganaDuelActive();
            float calm = CrimsonVfxSettings.ScreenShakeEnabled ? 1f : 0.6f; // confort : pas de grand eclat

            UpdateDashLight(dt, quiet);
            UpdateCharmLights(dt, quiet, calm);
            UpdateFreezeLight(dt, quiet, calm);
            UpdateSacrificeLight(dt, quiet, calm);
            if (!quiet) AddOrbLights();
            _fx.DrawPowerGround();
        }

        private void UpdateDashLight(float dt, bool quiet)
        {
            if (_dashTimer > 0f && !quiet && !IsPlayerInvisible())
            {
                Vector2 now = _playerPos + new Vector2(0f, 0.6f);
                _dashLightColor = _secondDashLook ? SecondDashLightColor : DashStyle.Neon ? DashNeonLightColor : DashLightColor;
                if (_dashLight <= 0.001f || (now - _dashLightPos).sqrMagnitude >= DashTrailStep * DashTrailStep)
                {
                    _dashLightPos = now;
                    _dashTrailPos[_dashTrailNext] = now;
                    _dashTrailPower[_dashTrailNext] = 1f;
                    _dashTrailColor[_dashTrailNext] = _dashLightColor; // deux dash enchaines : chaque bout de trainee garde sa couleur
                    _dashTrailNext = (_dashTrailNext + 1) % DashTrailLights;
                }
                _dashLight = Mathf.MoveTowards(_dashLight, 1f, dt / 0.06f);
            }
            else
            {
                _dashLight = Mathf.MoveTowards(_dashLight, 0f, dt / DashFade);
            }

            _fx.AddPowerLight(_playerPos + new Vector2(0f, 0.6f), 5.4f, 4.4f, _dashLightColor, 1.35f * PowerLightGain * SoftLight(_dashLight));
            for (int i = 0; i < DashTrailLights; i++)
            {
                if (_dashTrailPower[i] <= 0f) continue;
                _dashTrailPower[i] = Mathf.MoveTowards(_dashTrailPower[i], 0f, dt / (DashFade + 0.15f));
                _fx.AddPowerLight(_dashTrailPos[i], 3.8f, 3.1f, _dashTrailColor[i], 0.65f * PowerLightGain * SoftLight(_dashTrailPower[i]));
            }
        }

        private void UpdateFreezeLight(float dt, bool quiet, float calm)
        {
            bool on = IsFreezeSuperActive() && !quiet;
            _freezeLight = Mathf.MoveTowards(_freezeLight, on ? 1f : 0f, dt / (on ? 0.10f : FreezeFade));
            // Eclat du depart, qui grandit avec l'onde de givre
            _freezeFlash = on && _freezeWaveElapsed < 0.08f ? 1f : Mathf.MoveTowards(_freezeFlash, 0f, dt / 0.9f);
            if (_freezeLight <= 0.001f) return;

            float power = SoftLight(_freezeLight);
            float grow = Mathf.Clamp01(_freezeWaveElapsed / 0.30f);
            float reach = Mathf.Lerp(3.5f, 12.5f, 1f - (1f - grow) * (1f - grow));
            float jolt = 1f + GetFreezeCrackPulse01() * 0.35f * calm;
            _fx.AddPowerLight(_freezeWaveOrigin, reach, reach * 0.78f, FreezeLightColor, 0.95f * power * jolt);
            _fx.AddPowerLight(_freezeWaveOrigin, reach * 1.25f, reach, FreezeLightColor, 1.10f * calm * SoftLight(_freezeFlash));
            if (!on) return;

            // Chaque prison de glace eclaire le sol autour d'elle
            _nearLightCount = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && e.FreezeWaveHit) KeepNearLight(e.Pos + new Vector2(0f, 0.5f), 1f, FreezePrisonLights);
            }
            for (int i = 0; i < _nearLightCount; i++)
                _fx.AddPowerLight(_nearLightPos[i], 3.2f, 2.5f, FreezeLightColor, 0.75f * power * jolt);
        }

        private void UpdateSacrificeLight(float dt, bool quiet, float calm)
        {
            float glow = 0f;
            for (int i = 0; i < _ritualFx.Count && !quiet; i++)
            {
                RitualSigilFx r = _ritualFx[i];
                float climax = Mathf.Max(0.05f, r.ClimaxTime);
                _sacrificeLightPos = r.CenterPos;
                if (!r.ClimaxDone)
                {
                    float pre = Mathf.Clamp01(r.Elapsed / climax);
                    float beat = 1f + 0.12f * calm * Mathf.Sin(r.Elapsed * Mathf.Lerp(7f, 16f, pre));
                    glow = Mathf.Max(glow, Mathf.Sqrt(pre) * beat * 0.85f);
                }
                else if (r.Elapsed - climax < 0.08f)
                {
                    _sacrificeFlash = 1f;
                    _sacrificeReach = 13f + Mathf.Min(6f, r.SacrificedCount * 0.35f);
                }
            }
            _sacrificeGlow = Mathf.MoveTowards(_sacrificeGlow, glow, dt / (glow > _sacrificeGlow ? 0.25f : 0.70f));
            if (_sacrificeFlash > 0f) _sacrificeFlash = Mathf.MoveTowards(_sacrificeFlash, 0f, dt / 1.5f);

            float g = _sacrificeGlow;
            _fx.AddPowerLight(_sacrificeLightPos, 5f + 4.5f * g, 4f + 3.6f * g, BloodLightColor, 0.85f * PowerLightGain * g, 2.4f); // la gerbe de sang doit ressortir : le sol reste plus sombre qu'elle
            float open = 1f - _sacrificeFlash;
            float reach = Mathf.Lerp(_sacrificeReach * 0.55f, _sacrificeReach, 1f - Mathf.Exp(-open * 9f));
            _fx.AddPowerLight(_sacrificeLightPos, reach, reach * 0.80f, BloodLightColor, 1.45f * PowerLightGain * calm * SoftLight(_sacrificeFlash), 3f); // surtout sur les aretes des pierres
        }

        private void AddOrbLights()
        {
            _nearLightCount = 0;
            for (int i = 0; i < _particles.Count; i++)
            {
                ParticleFx p = _particles[i];
                if (p.Kind == ParticleKind.BloodOrb) KeepNearLight(p.Pos, Mathf.Clamp01(p.Life * 1.8f / Mathf.Max(0.01f, p.MaxLife)), OrbLights);
            }
            for (int i = 0; _fx.TryGetSoulWisp(i, out Vector2 pos); i++) KeepNearLight(pos, 1f, OrbLights);
            // Groupees sur l'autel, elles ne doivent pas noyer le pentagramme
            float each = 1.7f * PowerLightGain / (1f + 0.22f * Mathf.Max(0, _nearLightCount - 1)) * (1f - 0.6f * Mathf.Clamp01(_sacrificeFlash));
            for (int i = 0; i < _nearLightCount; i++)
                _fx.AddPowerLight(_nearLightPos[i], 1.9f, 1.5f, BloodLightColor, each * _nearLightPower[i]);
        }

        /// <summary>Garde les max sources les plus proches du vampire.</summary>
        private void KeepNearLight(Vector2 pos, float power, int max)
        {
            float dist = (pos - _playerPos).sqrMagnitude;
            int slot = _nearLightCount;
            if (slot >= max)
            {
                slot = 0;
                for (int i = 1; i < max; i++)
                    if (_nearLightDist[i] > _nearLightDist[slot]) slot = i;
                if (_nearLightDist[slot] <= dist) return;
            }
            else
            {
                _nearLightCount++;
            }
            _nearLightPos[slot] = pos;
            _nearLightDist[slot] = dist;
            _nearLightPower[slot] = power;
        }

        private static float SoftLight(float t) => t * t * (3f - 2f * t);
    }
}
