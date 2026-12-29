using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Lumiere du charme : une nappe rose s'ouvre au sol avec l'onde du Baiser, puis chaque etudiante touchee
    /// allume un petit eclat sous elle. Charmee par l'aura seule, elle allume le meme eclat.
    /// Rien autour du vampire hors du Baiser : l'aura reste un simple anneau de ronces.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private static readonly Color CharmLightColor = new Color(1.02f, -0.16f, 0.34f);
        private const int CharmGirlLights = 6;
        private const float CharmGirlRise = 0.10f, CharmGirlFade = 0.85f;
        private const float CharmWaveEnd = 1.3f;

        private struct CharmGirlLight
        {
            public GirlEntity Girl;
            public Vector2 Pos;
            public float Age; // negatif tant que l'onde n'est pas arrivee jusqu'a elle
            public float Power;
        }

        private readonly CharmGirlLight[] _charmGirlLights = new CharmGirlLight[CharmGirlLights];
        private int _charmGirlNext;
        private Vector2 _charmWavePos;
        private float _charmWaveAge = CharmWaveEnd, _charmWaveRange;

        private void ResetCharmLights()
        {
            _charmWaveAge = CharmWaveEnd;
            for (int i = 0; i < CharmGirlLights; i++) _charmGirlLights[i] = default;
        }

        private void StartCharmWaveLight(Vector2 pos, float range)
        {
            if (!_worldV2Active) return; // ailleurs, rien ne ferait avancer cette lumiere
            _charmWavePos = pos;
            _charmWaveRange = range;
            _charmWaveAge = 0f;
        }

        private void AddCharmLight(GirlEntity girl, float delay, float power)
        {
            if (girl == null || !_worldV2Active) return;
            _charmGirlLights[_charmGirlNext] = new CharmGirlLight { Girl = girl, Pos = girl.Pos, Age = -delay, Power = power };
            _charmGirlNext = (_charmGirlNext + 1) % CharmGirlLights;
        }

        private void UpdateCharmLights(float dt, bool quiet, float calm)
        {
            if (quiet)
            {
                ResetCharmLights();
                return;
            }

            if (_charmWaveAge < CharmWaveEnd)
            {
                _charmWaveAge += dt;
                float reach = Mathf.Lerp(2.2f, _charmWaveRange, AtmosphereCharmVfx.GetWaveReach01(_charmWaveAge, out float left));
                float rise = Mathf.Clamp01(_charmWaveAge / 0.08f);
                // Plus l'onde est large, plus sa lumiere se dilue
                float spread = Mathf.Lerp(1.15f, 0.70f, Mathf.Clamp01(reach / 12f));
                _fx.AddPowerLight(_charmWavePos + new Vector2(0f, 0.4f), reach, reach * 0.86f, CharmLightColor, PowerLightGain * spread * calm * rise * SoftLight(left));
            }

            for (int i = 0; i < CharmGirlLights; i++)
            {
                ref CharmGirlLight l = ref _charmGirlLights[i];
                if (l.Power <= 0f) continue;
                l.Age += dt;
                if (l.Age >= CharmGirlRise + CharmGirlFade)
                {
                    l = default;
                    continue;
                }
                if (l.Girl != null && l.Girl.Go != null) l.Pos = l.Girl.Go.transform.position;
                if (l.Age <= 0f) continue;
                float glow = l.Age < CharmGirlRise ? l.Age / CharmGirlRise : 1f - (l.Age - CharmGirlRise) / CharmGirlFade;
                _fx.AddPowerLight(l.Pos + new Vector2(0f, 0.3f), 2.6f, 2.1f, CharmLightColor, 0.95f * PowerLightGain * l.Power * SoftLight(glow));
            }
        }
    }
}
