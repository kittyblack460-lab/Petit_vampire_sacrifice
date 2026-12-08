using UnityEngine;

namespace CrimsonCampus
{
    // Synthese acoustique par modelisation physique pour la cascade de sacrifice V3 (GRAVE -> AIGU):
    // - 29 notes natives (D2=38 .. D6=86) jouees strictement a pitch = 1.0 (ZERO pitch-shift de la caisse bois!)
    // - 5 cloches de bronze natives (A3, D4, A4, D5, F5) jouees strictement a pitch = 1.0
    // - Guide d'onde Karplus-Strong + delai fractionnaire passe-tout Thiran + double jeu 8' + jeu 4' progressif
    // - Table d'harmonie en epicea + 4 reflexions precoces douces (ZERO reverb Schroeder metallique par note!)
    public static class RetroSacrificeCascadeSfxSynth
    {
        public static readonly int[] BaroqueDmMidi =
        {
            38, 40, 41, 43, 45, 46, 48, // 0..6   : D2 .. C3 (grave profond)
            50, 52, 53, 55, 57, 58, 60, // 7..13  : D3 .. C4 (baryton / tenor)
            62, 64, 65, 67, 69, 70, 72, // 14..20 : D4 .. C5 (medium chantant)
            74, 76, 77, 79, 81, 82, 84, // 21..27 : D5 .. C6 (aigu lumineux)
            86                          // 28     : D6 (sommet noble 500+)
        };

        public static readonly int[] MilestoneBellMidi =
        {
            57, // 0 : A3
            62, // 1 : D4
            69, // 2 : A4
            74, // 3 : D5
            77  // 4 : F5
        };

        private struct Biquad
        {
            private float _b0, _b1, _b2, _a1, _a2;
            private float _x1, _x2, _y1, _y2;

            public void SetBandPass(float fc, float q, int sr)
            {
                float w0 = ProceduralDsp.TwoPi * Mathf.Clamp(fc, 20f, sr * 0.45f) / sr;
                float alpha = Mathf.Sin(w0) / (2f * Mathf.Max(0.1f, q));
                float a0 = 1f + alpha;
                _b0 = alpha / a0;
                _b1 = 0f;
                _b2 = -alpha / a0;
                _a1 = (-2f * Mathf.Cos(w0)) / a0;
                _a2 = (1f - alpha) / a0;
            }

            public void SetLowPass(float fc, float q, int sr)
            {
                float w0 = ProceduralDsp.TwoPi * Mathf.Clamp(fc, 20f, sr * 0.45f) / sr;
                float cosW = Mathf.Cos(w0);
                float alpha = Mathf.Sin(w0) / (2f * Mathf.Max(0.1f, q));
                float a0 = 1f + alpha;
                _b0 = ((1f - cosW) * 0.5f) / a0;
                _b1 = (1f - cosW) / a0;
                _b2 = ((1f - cosW) * 0.5f) / a0;
                _a1 = (-2f * cosW) / a0;
                _a2 = (1f - alpha) / a0;
            }

            public void SetHighPass(float fc, float q, int sr)
            {
                float w0 = ProceduralDsp.TwoPi * Mathf.Clamp(fc, 20f, sr * 0.45f) / sr;
                float cosW = Mathf.Cos(w0);
                float alpha = Mathf.Sin(w0) / (2f * Mathf.Max(0.1f, q));
                float a0 = 1f + alpha;
                _b0 = ((1f + cosW) * 0.5f) / a0;
                _b1 = -(1f + cosW) / a0;
                _b2 = ((1f + cosW) * 0.5f) / a0;
                _a1 = (-2f * cosW) / a0;
                _a2 = (1f - alpha) / a0;
            }

            public float Process(float x)
            {
                float y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

        public static AudioClip[] CreateSacrificeHarpBankClips()
        {
            AudioClip[] clips = new AudioClip[BaroqueDmMidi.Length];
            for (int i = 0; i < BaroqueDmMidi.Length; i++)
            {
                int midi = BaroqueDmMidi[i];
                float highness = Mathf.Clamp01((midi - 38f) / 48f);
                float baseFreq = 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
                // Le jeu 4' s'ouvre progressivement du grave sombre (0.05) vers l'aigu lumineux (0.44)
                float coupler4 = Mathf.Lerp(0.05f, 0.44f, highness);
                float holdSec = Mathf.Lerp(0.24f, 0.16f, highness);
                float releaseSec = Mathf.Lerp(0.11f, 0.085f, highness);
                clips[i] = CreateAcousticHarpsichordClip(
                    "sacrifice_harp_" + i,
                    baseFreq,
                    holdSec,
                    releaseSec,
                    coupler4,
                    highness,
                    7100 + i * 37);
            }
            return clips;
        }

        public static AudioClip[] CreateSacrificeMilestoneBellBankClips()
        {
            AudioClip[] clips = new AudioClip[MilestoneBellMidi.Length];
            for (int i = 0; i < MilestoneBellMidi.Length; i++)
            {
                int midi = MilestoneBellMidi[i];
                float freq = 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
                clips[i] = CreateBronzeBellClip("sacrifice_milestone_bell_" + i, freq, 7900 + i * 53);
            }
            return clips;
        }

        private static AudioClip CreateBronzeBellClip(string name, float f0, int seed)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.58f;
            int total = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(seed);
            float[] ratios = { 0.5f, 1.0f, 1.189f, 1.498f, 2.0f, 2.756f };
            float[] amps = { 0.22f, 0.72f, 0.26f, 0.22f, 0.30f, 0.10f };
            float[] decays = { 1.8f, 2.2f, 3.4f, 4.0f, 4.8f, 7.2f };

            Biquad malletBp = default;
            malletBp.SetBandPass(Mathf.Clamp(f0 * 2.0f, 500f, 2800f), 2.2f, sr);
            int malletLen = Mathf.RoundToInt(0.012f * sr);

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float att = t < 0.005f ? (0.5f - 0.5f * Mathf.Cos(Mathf.PI * t / 0.005f)) : 1f;

                float sum = 0f;
                for (int k = 0; k < ratios.Length; k++)
                {
                    float fk = f0 * ratios[k];
                    if (fk > sr * 0.34f) continue;
                    float dec = Mathf.Exp((-t * decays[k]) / Mathf.Max(0.28f, duration));
                    float beat = 1f + 0.0018f * Mathf.Sin(ProceduralDsp.TwoPi * (2.6f + k * 0.9f) * t);
                    sum += Mathf.Sin(ProceduralDsp.TwoPi * fk * beat * t) * amps[k] * dec;
                }

                float mallet = 0f;
                if (i < malletLen)
                {
                    float u = i / (float)malletLen;
                    mallet = malletBp.Process(rng.NextSigned()) * Mathf.Sin(Mathf.PI * u) * Mathf.Exp(-u * 3.5f) * 0.24f;
                }

                float endFade = 1f - Mathf.Pow(p, 4f);
                data[i] = (sum * 0.48f + mallet) * att * endFade;
            }

            float[] room = ApplyWarmEarlyReflections(data, sr, 0.12f, 0.22f);
            ProceduralDsp.NormalizeLoudness(room, sr, targetRmsDb: -15.2f, maxPeak: 0.80f, highPassHz: 0f, fadeInSec: 0.003f, fadeOutSec: 0.040f);
            return ProceduralDsp.CreateClip(name, room, sr);
        }

        private static AudioClip CreateAcousticHarpsichordClip(
            string name,
            float baseFreq,
            float holdSec,
            float releaseSec,
            float coupler4,
            float highness,
            int seed)
        {
            int sr = ProceduralDsp.SampleRate;
            int holdFrames = Mathf.Max(32, Mathf.RoundToInt(holdSec * sr));
            int releaseFrames = Mathf.Max(32, Mathf.RoundToInt(releaseSec * sr));
            int total = holdFrames + releaseFrames;
            float[] raw = new float[total];

            float bright8 = Mathf.Lerp(0.32f, 0.24f, Mathf.Sin(highness * Mathf.PI * 0.85f));
            float decay8 = Mathf.Lerp(0.9991f, 0.9968f, highness);

            float[] s8a = SynthesizePluckedString(
                sr, baseFreq, holdFrames, releaseFrames, 0.90f,
                Mathf.Lerp(0.19f, 0.135f, highness), bright8, decay8, seed * 3 + 1);

            float[] s8b = SynthesizePluckedString(
                sr, baseFreq * 1.00065f, holdFrames, releaseFrames, 0.82f,
                Mathf.Lerp(0.22f, 0.165f, highness), bright8 + 0.04f, decay8 - 0.00025f, seed * 3 + 2);

            float[] s4 = null;
            if (coupler4 > 0.02f && baseFreq * 2f < 2800f)
            {
                s4 = SynthesizePluckedString(
                    sr, baseFreq * 2.0011f, Mathf.RoundToInt(holdFrames * 0.85f), releaseFrames, 0.80f,
                    0.155f, Mathf.Clamp(bright8 + 0.06f, 0.20f, 0.42f), 0.9962f, seed * 3 + 3);
            }

            var rng = new ProceduralDsp.DeterministicRng(seed);
            int woodFrames = Mathf.RoundToInt(0.018f * sr);
            Biquad woodBp = default;
            woodBp.SetBandPass(Mathf.Lerp(135f, 270f, highness), 2.3f, sr);
            Biquad quillBp = default;
            quillBp.SetBandPass(Mathf.Lerp(1700f, 3100f, highness), 1.8f, sr);

            for (int i = 0; i < total; i++)
            {
                float v = s8a[i] * 0.64f + s8b[i] * 0.42f;
                if (s4 != null && i < s4.Length) v += s4[i] * coupler4 * 0.38f;

                if (i < woodFrames)
                {
                    float u = i / (float)woodFrames;
                    float n = rng.NextSigned();
                    float woodThock = woodBp.Process(n) * Mathf.Exp(-u * 6.0f) * 0.22f;
                    float quillSnap = 0f;
                    if (i < woodFrames * 0.36f)
                    {
                        float qU = i / (woodFrames * 0.36f);
                        quillSnap = quillBp.Process(n) * Mathf.Sin(Mathf.PI * qU) * 0.13f;
                    }
                    v += woodThock + quillSnap;
                }

                raw[i] = v;
            }

            // Table d'harmonie en epicea (6 modes bois de 96 Hz a 2350 Hz + HP 48 Hz + LP air 6200 Hz)
            Biquad m0 = default, m1 = default, m2 = default, m3 = default, m4 = default, m5 = default;
            Biquad hp = default, airLp = default;
            m0.SetBandPass(96f, 2.4f, sr);
            m1.SetBandPass(185f, 2.8f, sr);
            m2.SetBandPass(330f, 3.0f, sr);
            m3.SetBandPass(640f, 2.5f, sr);
            m4.SetBandPass(1280f, 2.3f, sr);
            m5.SetBandPass(2350f, 2.0f, sr);
            hp.SetHighPass(48f, 0.707f, sr);
            airLp.SetLowPass(6200f, 0.707f, sr);

            float[] bodyOut = new float[total];
            for (int i = 0; i < total; i++)
            {
                float x = raw[i];
                float body =
                    m0.Process(x) * 0.48f +
                    m1.Process(x) * 0.44f +
                    m2.Process(x) * 0.52f +
                    m3.Process(x) * 0.48f +
                    m4.Process(x) * 0.40f +
                    m5.Process(x) * 0.28f;
                bodyOut[i] = airLp.Process(hp.Process(x * 0.54f + body * 0.76f));
            }

            // Reflexions precoces bois/pierre (zero filtre en peigne Schroeder -> zero son metallique!)
            float[] room = ApplyWarmEarlyReflections(bodyOut, sr, 0.065f, 0.18f);
            // Normalisation RMS homogene : toutes les 29 notes ont exactement le meme volume percu (-15 dB)
            ProceduralDsp.NormalizeLoudness(room, sr, targetRmsDb: -15.0f, maxPeak: 0.82f, highPassHz: 0f, fadeInSec: 0.0025f, fadeOutSec: 0.032f);
            return ProceduralDsp.CreateClip(name, room, sr);
        }

        private static float[] ApplyWarmEarlyReflections(float[] input, int sr, float tailSec, float wetMix)
        {
            int tail = Mathf.Max(0, Mathf.RoundToInt(tailSec * sr));
            int n = input.Length + tail;
            float[] output = new float[n];

            int d1 = Mathf.RoundToInt(0.0115f * sr);
            int d2 = Mathf.RoundToInt(0.0228f * sr);
            int d3 = Mathf.RoundToInt(0.0362f * sr);
            int d4 = Mathf.RoundToInt(0.0510f * sr);

            Biquad lp = default;
            lp.SetLowPass(2900f, 0.707f, sr);

            for (int i = 0; i < n; i++)
            {
                float dry = i < input.Length ? input[i] : 0f;
                float er = 0f;
                if (i >= d1 && i - d1 < input.Length) er += input[i - d1] * 0.42f;
                if (i >= d2 && i - d2 < input.Length) er += input[i - d2] * 0.30f;
                if (i >= d3 && i - d3 < input.Length) er += input[i - d3] * 0.22f;
                if (i >= d4 && i - d4 < input.Length) er += input[i - d4] * 0.14f;
                output[i] = dry + lp.Process(er) * wetMix;
            }
            return output;
        }

        private static float[] SynthesizePluckedString(
            int sr,
            float freq,
            int holdFrames,
            int releaseFrames,
            float velocity,
            float pluckPos,
            float brightness,
            float decayRate,
            int seed)
        {
            int totalLen = holdFrames + releaseFrames;
            float[] output = new float[totalLen];
            var rng = new ProceduralDsp.DeterministicRng(seed);

            float g = Mathf.Clamp(brightness, 0.10f, 0.46f);
            float exactDelay = sr / Mathf.Max(40f, freq) - g;
            if (exactDelay < 2.2f) return output;

            int m = Mathf.Max(2, Mathf.FloorToInt(exactDelay - 0.5f));
            float frac = exactDelay - m;
            float apCoeff = (1f - frac) / (1f + frac);

            float[] ring = new float[m];
            int pluckOffset = Mathf.Clamp(Mathf.RoundToInt(m * pluckPos), 1, m - 1);
            int pad = pluckOffset + 32;
            float[] rawNoise = new float[m + pad];

            float lowFactor = Mathf.Clamp01((freq - 70f) / 500f);
            float excCutoff = Mathf.Lerp(1650f, 5200f, Mathf.Clamp01(velocity * 0.6f + lowFactor * 0.4f));
            Biquad lpInit = default;
            lpInit.SetLowPass(excCutoff, 0.78f, sr);

            for (int i = 0; i < rawNoise.Length; i++)
            {
                float n = (rng.NextSigned() + rng.NextSigned()) * 0.5f;
                rawNoise[i] = lpInit.Process(n);
            }

            float combMix = Mathf.Lerp(0.72f, 0.86f, lowFactor);
            float mean = 0f;
            for (int i = 0; i < m; i++)
            {
                float a = rawNoise[i + pad];
                float b = rawNoise[i + pad - pluckOffset];
                ring[i] = a - combMix * b;
                mean += ring[i];
            }
            mean /= m;

            float peak = 0f;
            for (int i = 0; i < m; i++)
            {
                ring[i] -= mean;
                float ab = Mathf.Abs(ring[i]);
                if (ab > peak) peak = ab;
            }
            float initNorm = peak > 1e-6f ? 1f / peak : 1f;
            for (int i = 0; i < m; i++) ring[i] *= initNorm;

            int rIdx = 0;
            float prevSample = 0f;
            float apPrevX = 0f, apPrevY = 0f;
            const float dispA = -0.12f;
            float dispPrevX = 0f, dispPrevY = 0f;

            int attackFrames = Mathf.Max(1, Mathf.RoundToInt(0.0022f * sr));
            float releaseDamp = Mathf.Pow(0.003f, 1f / Mathf.Max(32, releaseFrames));
            float dampMult = 1f;

            for (int i = 0; i < totalLen; i++)
            {
                float s = ring[rIdx];
                float lp = (1f - g) * s + g * prevSample;
                prevSample = s;

                float disp = dispA * lp + dispPrevX - dispA * dispPrevY;
                dispPrevX = lp;
                dispPrevY = disp;

                float delayed = apCoeff * disp + apPrevX - apCoeff * apPrevY;
                apPrevX = disp;
                apPrevY = delayed;

                bool released = i >= holdFrames;
                float rho = released ? decayRate * 0.962f : decayRate;
                ring[rIdx] = delayed * rho;
                rIdx++;
                if (rIdx >= m) rIdx = 0;

                if (released) dampMult *= releaseDamp;
                float att = i < attackFrames ? (0.5f - 0.5f * Mathf.Cos(Mathf.PI * i / attackFrames)) : 1f;
                output[i] = delayed * att * dampMult;
            }

            return output;
        }
    }
}
