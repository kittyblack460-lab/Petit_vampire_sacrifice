using UnityEngine;

namespace CrimsonCampus
{
    // Synthese musicale de base et briques harmoniques partagees (cloches, orgue, arpeges, accords).
    public static class RetroToneSynth
    {
        public static AudioClip CreateArpeggio(string name, float[] freqs, float noteLen, bool square)
        {
            if (freqs == null || freqs.Length == 0)
                return ProceduralDsp.CreateClip(name, new float[64]);

            int sr = ProceduralDsp.SampleRate;
            float safeNoteLen = Mathf.Max(0.02f, noteLen);
            float tail = Mathf.Max(0.16f, safeNoteLen * 2.4f);
            int stepSamples = Mathf.Max(1, Mathf.RoundToInt(sr * safeNoteLen));
            int total = stepSamples * freqs.Length + Mathf.RoundToInt(sr * tail);
            float[] data = new float[total];

            for (int n = 0; n < freqs.Length; n++)
            {
                float f = Mathf.Max(30f, freqs[n]);
                int start = n * stepSamples;
                float dur = safeNoteLen + tail * 0.85f;
                int len = Mathf.Min(total - start, Mathf.RoundToInt(sr * dur));
                var lp = new ProceduralDsp.OnePoleLowPass();
                float p1 = 0f, p2 = 0f, pSub = 0f;

                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)sr;
                    float env = ProceduralDsp.AttackDecayEnv(t, 0.004f, dur, 2.2f);
                    p1 += ProceduralDsp.TwoPi * f / sr;
                    p2 += ProceduralDsp.TwoPi * (f * 1.0045f) / sr;
                    pSub += ProceduralDsp.TwoPi * (f * 0.5f) / sr;

                    float body = square
                        ? (ProceduralDsp.SoftPulse(p1, 0.42f, 2.6f) * 0.55f + ProceduralDsp.Triangle(p2) * 0.45f)
                        : (ProceduralDsp.Sine(p1) * 0.65f + ProceduralDsp.Triangle(p2) * 0.35f);
                    float shimmer = ProceduralDsp.FmTone(p1 * 2f, p1 * 3f, 0.9f * Mathf.Exp(-t * 14f)) * 0.22f;
                    float sub = ProceduralDsp.Sine(pSub) * 0.16f;
                    float cutoff = Mathf.Lerp(f * 6.5f, f * 1.8f, Mathf.Clamp01(t / dur));
                    float filt = lp.Process(body + shimmer, cutoff, sr);

                    data[start + i] += (filt * 0.82f + sub) * env * 0.48f;
                }
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.2f, 0.86f, 0.003f, 0.025f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        public static AudioClip CreateChord(string name, float[] freqs, float duration)
        {
            if (freqs == null || freqs.Length == 0)
                return ProceduralDsp.CreateClip(name, new float[64]);

            int sr = ProceduralDsp.SampleRate;
            float safeDur = Mathf.Max(0.08f, duration);
            int total = Mathf.Max(64, Mathf.RoundToInt(sr * safeDur));
            float[] data = new float[total];
            var svf = new ProceduralDsp.StateVariableFilter();

            float[] phasesA = new float[freqs.Length];
            float[] phasesB = new float[freqs.Length];
            float invCount = 1f / freqs.Length;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float env = ProceduralDsp.AdsrEnv(t, safeDur, Mathf.Min(0.025f, safeDur * 0.18f), safeDur * 0.28f, 0.55f, safeDur * 0.48f);

                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float f = Mathf.Max(30f, freqs[k]);
                    phasesA[k] += ProceduralDsp.TwoPi * (f * 0.997f) / sr;
                    phasesB[k] += ProceduralDsp.TwoPi * (f * 1.003f) / sr;
                    sum += (ProceduralDsp.GothicOrgan(phasesA[k]) + ProceduralDsp.Triangle(phasesB[k]) * 0.55f) * 0.65f;
                }

                float cutoff = Mathf.Lerp(3200f, 820f, p * p);
                float filtered = svf.ProcessLowPass(sum * invCount, cutoff, 1.05f, sr);
                data[i] = filtered * env;
            }

            ProceduralDsp.ApplyChorus(data, sr, 11f, 2.2f, 2.4f, 0.28f);
            ProceduralDsp.FinalizeBuffer(data, sr, 1.25f, 0.86f, 0.004f, 0.03f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        public static AudioClip CreateSweep(string name, float startFreq, float endFreq, float duration)
        {
            int sr = ProceduralDsp.SampleRate;
            float safeDur = Mathf.Max(0.06f, duration);
            int total = Mathf.Max(64, Mathf.RoundToInt(sr * safeDur));
            float[] data = new float[total];
            var svf = new ProceduralDsp.StateVariableFilter();

            float phase = 0f;
            float subPhase = 0f;
            float f0 = Mathf.Max(25f, startFreq);
            float f1 = Mathf.Max(25f, endFreq);

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float freq = f0 * Mathf.Pow(f1 / f0, p);
                phase += ProceduralDsp.TwoPi * freq / sr;
                subPhase += ProceduralDsp.TwoPi * (freq * 0.5f) / sr;

                float env = ProceduralDsp.AdsrEnv(t, safeDur, safeDur * 0.12f, safeDur * 0.25f, 0.7f, safeDur * 0.35f);
                float body = ProceduralDsp.WarmSaw(phase) * 0.65f + ProceduralDsp.SoftPulse(phase, 0.38f, 2.5f) * 0.35f;
                float sub = ProceduralDsp.Sine(subPhase) * 0.35f;
                float cutoff = Mathf.Clamp(freq * 4.5f, 180f, 5500f);
                data[i] = (svf.ProcessLowPass(body, cutoff, 1.3f, sr) + sub) * env;
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.3f, 0.86f, 0.004f, 0.025f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Ajoute une note de cloche/celesta FM cristalline dans un buffer existant.
        public static void AddBellNote(
            float[] data,
            int sr,
            float startSec,
            float durationSec,
            float freq,
            float amp,
            float modRatio = 2.0f,
            float modIndex = 1.6f,
            float decayCurve = 2.4f,
            float sparkleNoise = 0.04f,
            int rngSeed = 101)
        {
            if (data == null || durationSec <= 0.005f || freq <= 20f) return;
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.Min(data.Length - start, Mathf.RoundToInt(durationSec * sr));
            if (len <= 0) return;

            var rng = new ProceduralDsp.DeterministicRng(rngSeed);
            var bp = new ProceduralDsp.StateVariableFilter();
            float p1 = 0f, p2 = 0f, pMod = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = ProceduralDsp.AttackDecayEnv(t, 0.0025f, durationSec, decayCurve);
                float modEnv = Mathf.Exp(-t * 14f);

                p1 += ProceduralDsp.TwoPi * freq / sr;
                p2 += ProceduralDsp.TwoPi * (freq * 1.0035f) / sr;
                pMod += ProceduralDsp.TwoPi * (freq * modRatio) / sr;

                float fm = ProceduralDsp.FmTone(p1, pMod, modIndex * modEnv);
                float warm = ProceduralDsp.Triangle(p2) * 0.38f + ProceduralDsp.Sine(p1 * 0.5f) * 0.14f;
                float ping = 0f;
                if (sparkleNoise > 0.0001f && t < 0.035f)
                {
                    float nEnv = Mathf.Exp(-t * 120f);
                    ping = bp.ProcessBandPass(rng.NextSigned(), Mathf.Min(sr * 0.4f, freq * 3.5f), 4.0f, sr) * sparkleNoise * nEnv;
                }

                data[start + i] += ((fm * 0.68f + warm) * env + ping) * amp;
            }
        }

        // Ajoute une cloche de cathedrale grave aux partiels inharmoniques realistes.
        public static void AddCathedralBell(
            float[] data,
            int sr,
            float startSec,
            float durationSec,
            float fundamentalHz,
            float amp,
            int rngSeed = 313)
        {
            if (data == null || durationSec <= 0.02f || fundamentalHz <= 20f) return;
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.Min(data.Length - start, Mathf.RoundToInt(durationSec * sr));
            if (len <= 0) return;

            // Partiels classiques d'une grosse cloche en bronze (hum, prime, tierce mineure, quinte, nominal, super-octave).
            float[] ratios = { 0.5f, 1.0f, 1.189f, 1.498f, 2.0f, 2.756f, 3.98f };
            float[] amps   = { 0.42f, 0.65f, 0.46f, 0.30f, 0.38f, 0.18f, 0.10f };
            float[] decays = { 1.35f, 1.85f, 2.35f, 2.85f, 3.4f, 4.8f, 6.5f };

            var rng = new ProceduralDsp.DeterministicRng(rngSeed);
            var bp = new ProceduralDsp.StateVariableFilter();

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float att = t < 0.004f ? (0.5f - 0.5f * Mathf.Cos(Mathf.PI * t / 0.004f)) : 1f;
                float sum = 0f;

                for (int k = 0; k < ratios.Length; k++)
                {
                    float f = fundamentalHz * ratios[k];
                    if (f > sr * 0.42f) continue;
                    float dec = Mathf.Exp(-t * decays[k] / Mathf.Max(0.25f, durationSec));
                    // Leger battement metallique
                    float beat = 1f + 0.0028f * Mathf.Sin(ProceduralDsp.TwoPi * (2.2f + k * 0.7f) * t);
                    sum += Mathf.Sin(ProceduralDsp.TwoPi * f * beat * t) * amps[k] * dec;
                }

                // Impact du battant metallique sur les premieres 22 ms
                float clapper = 0f;
                if (t < 0.028f)
                {
                    float cEnv = Mathf.Exp(-t * 160f);
                    clapper = bp.ProcessBandPass(rng.NextSigned(), Mathf.Min(sr * 0.4f, fundamentalHz * 5.2f), 2.8f, sr) * 0.55f * cEnv;
                }

                float endFade = 1f - Mathf.Pow(i / (float)len, 4f);
                data[start + i] += (sum * 0.45f + clapper) * att * endFade * amp;
            }
        }

        // Ajoute un accord d'orgue/choeur gothique avec filtre passe-bas module.
        public static void AddGothicOrganChord(
            float[] data,
            int sr,
            float startSec,
            float durationSec,
            float[] freqs,
            float amp,
            float attackSec,
            float lpStartHz,
            float lpEndHz,
            float resonanceQ = 1.2f)
        {
            if (data == null || freqs == null || freqs.Length == 0 || durationSec <= 0.02f) return;
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.Min(data.Length - start, Mathf.RoundToInt(durationSec * sr));
            if (len <= 0) return;

            var svf = new ProceduralDsp.StateVariableFilter();
            float[] pA = new float[freqs.Length];
            float[] pB = new float[freqs.Length];
            float inv = 1f / freqs.Length;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)len;
                float env = ProceduralDsp.AdsrEnv(t, durationSec, attackSec, durationSec * 0.22f, 0.72f, durationSec * 0.42f);

                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float f = Mathf.Max(28f, freqs[k]);
                    pA[k] += ProceduralDsp.TwoPi * (f * 0.9965f) / sr;
                    pB[k] += ProceduralDsp.TwoPi * (f * 1.0038f) / sr;
                    sum += ProceduralDsp.GothicOrgan(pA[k]) * 0.62f + ProceduralDsp.WarmSaw(pB[k]) * 0.38f;
                }

                float cutoff = Mathf.Lerp(lpStartHz, lpEndHz, Mathf.SmoothStep(0f, 1f, p));
                float sample = svf.ProcessLowPass(sum * inv, cutoff, resonanceQ, sr);
                data[start + i] += sample * env * amp;
            }
        }
    }
}
