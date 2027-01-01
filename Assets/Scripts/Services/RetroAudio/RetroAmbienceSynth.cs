using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale d'une ambiance nocturne gothique bouclable sans raccord (vent doux + bourdon grave).
    public static class RetroAmbienceSynth
    {
        public static AudioClip CreateNocturnalAmbienceClip(string name = "nocturnal_ambience")
        {
            int sr = ProceduralDsp.SampleRate;
            float loopSec = 10.0f;
            float xfadeSec = 1.6f;
            int loopSamples = Mathf.RoundToInt(sr * loopSec);
            int xfadeSamples = Mathf.RoundToInt(sr * xfadeSec);
            int rawSamples = loopSamples + xfadeSamples;

            float[] raw = new float[rawSamples];
            var rng = new ProceduralDsp.DeterministicRng(4099);
            var windLowSvf = new ProceduralDsp.StateVariableFilter();
            var windAirSvf = new ProceduralDsp.StateVariableFilter();
            var pinkLp = new ProceduralDsp.OnePoleLowPass();
            var droneLp = new ProceduralDsp.OnePoleLowPass();

            // Frequences calees sur un nombre entier exact de cycles sur loopSec (10s) pour un raccord parfait.
            float fRoot = 73.4f;    // ~D2 (734 cycles / 10s)
            float fFifth = 110.1f;  // ~A2 (1101 cycles / 10s)
            float fOct = 146.8f;    // ~D3 (1468 cycles / 10s)
            float fMinor = 174.6f;  // ~F3 tres leger (1746 cycles / 10s)

            for (int i = 0; i < rawSamples; i++)
            {
                float t = i / (float)sr;

                // LFOs lents exactement periodiques sur loopSec (1, 2, 3 cycles / 10s)
                float lfoSlow = 0.5f + 0.5f * Mathf.Sin(ProceduralDsp.TwoPi * 0.1f * t);
                float lfoMed = 0.5f + 0.5f * Mathf.Sin(ProceduralDsp.TwoPi * 0.2f * t + 1.1f);
                float lfoAir = 0.5f + 0.5f * Mathf.Sin(ProceduralDsp.TwoPi * 0.3f * t + 2.4f);

                // Bruit adouci (teinte rose/brune) pour vent nocturne dans les arbres du campus
                float softNoise = pinkLp.Process(rng.NextSigned(), 1550f, sr);

                float windLowFc = Mathf.Lerp(175f, 360f, lfoSlow);
                float windLow = windLowSvf.ProcessBandPass(softNoise, windLowFc, 1.55f, sr) * (0.36f + 0.28f * lfoSlow);

                float windAirFc = Mathf.Lerp(620f, 1180f, lfoAir);
                float windAir = windAirSvf.ProcessBandPass(softNoise, windAirFc, 2.2f, sr) * (0.10f + 0.08f * lfoAir);

                // Bourdon gothique tres discret et chaleureux (Re mineur profond)
                float pRoot = ProceduralDsp.TwoPi * fRoot * t;
                float pFifth = ProceduralDsp.TwoPi * fFifth * t;
                float pOct = ProceduralDsp.TwoPi * fOct * t;
                float pMinor = ProceduralDsp.TwoPi * fMinor * t;

                float droneRaw = ProceduralDsp.Sine(pRoot) * 0.44f
                               + ProceduralDsp.Triangle(pFifth) * 0.24f * (0.72f + 0.28f * lfoMed)
                               + ProceduralDsp.Sine(pOct) * 0.14f * (0.65f + 0.35f * lfoSlow)
                               + ProceduralDsp.Sine(pMinor) * 0.07f * lfoAir;
                float drone = droneLp.Process(droneRaw, 220f + 95f * lfoMed, sr) * 0.58f;

                raw[i] = windLow + windAir + drone;
            }

            // Fondu croise a puissance constante entre la fin et le debut pour une boucle 100% sans clic
            float[] loop = new float[loopSamples];
            for (int i = 0; i < loopSamples; i++)
            {
                loop[i] = raw[i];
            }

            for (int i = 0; i < xfadeSamples; i++)
            {
                float p = i / (float)Mathf.Max(1, xfadeSamples);
                float fadeIn = Mathf.Sin(p * Mathf.PI * 0.5f);
                float fadeOut = Mathf.Cos(p * Mathf.PI * 0.5f);
                loop[i] = raw[i] * fadeIn + raw[loopSamples + i] * fadeOut;
            }

            // Suppression DC et normalisation douce (sans SmoothFadeEnds qui casserait la boucle!)
            double meanSum = 0.0;
            for (int i = 0; i < loopSamples; i++)
            {
                float v = loop[i];
                if (float.IsNaN(v) || float.IsInfinity(v))
                {
                    v = 0f;
                    loop[i] = 0f;
                }
                meanSum += v;
            }
            float mean = (float)(meanSum / Mathf.Max(1, loopSamples));

            float maxAbs = 0f;
            for (int i = 0; i < loopSamples; i++)
            {
                float v = ProceduralDsp.TanhApprox((loop[i] - mean) * 1.1f);
                loop[i] = v;
                float a = Mathf.Abs(v);
                if (a > maxAbs) maxAbs = a;
            }

            if (maxAbs > 0.0001f)
            {
                float gain = 0.72f / maxAbs;
                for (int i = 0; i < loopSamples; i++)
                    loop[i] = Mathf.Clamp(loop[i] * gain, -0.95f, 0.95f);
            }

            return ProceduralDsp.CreateClip(name, loop, sr);
        }
    }

    // Controleur leger d'ambiance nocturne: respiration lente, tension legere, coupe 100% si SoundEnabled == false.
    public class RetroAmbiencePlayer
    {
        private const float BaseVolume = 0.068f;
        private const float MaxTensionBoost = 0.032f;
        private const float MenuDimMultiplier = 0.55f;

        private readonly AudioSource _source;
        private float _fadeFactor;
        private float _tension;
        private float _duck;
        private float _musicAtten;
        private float _menuDimBlend;
        private float _breathPhase;
        private float _pitchMultiplier = 1f;

        public RetroAmbiencePlayer(GameObject host, AudioClip ambienceClip)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.priority = 220;
            _source.clip = ambienceClip;
            _source.volume = 0f;
        }

        internal void RestoreClip(AudioClip clip)
        {
            if (_source != null && _source.clip == null && clip != null) _source.clip = clip;
        }

        // Leger gonflement d'atmosphere lors des evenements dramatiques (lune, boss, menace, sacrifice).
        public void PulseTension(float amount)
        {
            _tension = Mathf.Clamp01(Mathf.Max(_tension, amount));
        }

        // Leger ducking lors des grandes fanfares (mort, ascension, nuit eternelle).
        public void Duck(float amount)
        {
            _duck = Mathf.Clamp01(Mathf.Max(_duck, amount));
        }

        public void SetPitchMultiplier(float pitchMultiplier)
        {
            _pitchMultiplier = Mathf.Clamp(pitchMultiplier, 0.45f, 1.5f);
        }

        public void Tick(float dt, bool soundEnabled, bool musicActive = false, float sfxVolume = 1f, bool menuDimmed = false)
        {
            if (_source == null || _source.clip == null) return;

            float clampedSfx = Mathf.Clamp01(sfxVolume);
            if (!soundEnabled || clampedSfx <= 0.001f)
            {
                _fadeFactor = 0f;
                _tension = 0f;
                _duck = 0f;
                _musicAtten = 0f;
                _menuDimBlend = 0f;
                _source.volume = 0f;
                if (_source.isPlaying)
                    _source.Pause();
                return;
            }

            float safeDt = Mathf.Clamp(dt, 0f, 0.1f);
            _breathPhase += safeDt * 0.42f; // respiration lente ~15s
            if (_breathPhase > ProceduralDsp.TwoPi)
                _breathPhase -= ProceduralDsp.TwoPi;

            if (!_source.isPlaying)
                _source.Play();

            _fadeFactor = Mathf.MoveTowards(_fadeFactor, 1f, safeDt * 0.75f);
            _tension = Mathf.MoveTowards(_tension, 0f, safeDt * 0.14f);
            if (_duck > 0f)
            {
                _duck *= Mathf.Exp(-safeDt * 2.2f);
                if (_duck < 0.002f) _duck = 0f;
            }
            _musicAtten = Mathf.MoveTowards(_musicAtten, musicActive ? 1f : 0f, safeDt * 1.4f);
            _menuDimBlend = Mathf.MoveTowards(_menuDimBlend, menuDimmed ? 1f : 0f, safeDt * 2.6f);

            float breath = 1f + 0.16f * Mathf.Sin(_breathPhase);
            float duckMult = 1f - _duck * 0.62f;
            float musicMult = Mathf.Lerp(1f, 0.18f, _musicAtten);
            float menuMult = Mathf.Lerp(1f, MenuDimMultiplier, _menuDimBlend);
            float targetVol = (BaseVolume * breath + _tension * MaxTensionBoost) * duckMult * musicMult * menuMult * clampedSfx * _fadeFactor;

            _source.volume = Mathf.Clamp(targetVol, 0f, 0.14f);
            float basePitch = 1f + _tension * 0.035f + 0.008f * Mathf.Sin(_breathPhase * 0.5f);
            _source.pitch = Mathf.Clamp(basePitch * _pitchMultiplier, 0.40f, 1.60f);
        }

        public void Stop()
        {
            if (_source != null)
            {
                _source.volume = 0f;
                if (_source.isPlaying)
                    _source.Stop();
            }
        }
    }
}
