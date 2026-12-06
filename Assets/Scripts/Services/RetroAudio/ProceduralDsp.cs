using System;
using UnityEngine;

namespace CrimsonCampus
{
    // Primitives DSP procedurales: oscillateurs, enveloppes sans clic, filtres TPT SVF,
    // chorus, reverb Schroeder et soft-clipping/normalisation sans NaN.
    public static class ProceduralDsp
    {
        public const int SampleRate = 44100;
        public const float TwoPi = 6.28318530718f;

        public struct DeterministicRng
        {
            private uint _state;

            public DeterministicRng(int seed)
            {
                _state = seed == 0 ? 0x6D2B79F5u : unchecked((uint)seed);
                if (_state == 0u) _state = 0x9E3779B9u;
            }

            public uint NextUInt()
            {
                uint x = _state;
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                _state = x == 0u ? 0x9E3779B9u : x;
                return _state;
            }

            // Retourne un float dans [0, 1].
            public float Next01()
            {
                return (NextUInt() & 0x00FFFFFFu) / 16777215f;
            }

            // Retourne un float dans [-1, 1].
            public float NextSigned()
            {
                return Next01() * 2f - 1f;
            }
        }

        // Filtre 1-pole passe-bas rapide et stable.
        public struct OnePoleLowPass
        {
            private float _z;

            public float Process(float input, float cutoffHz, int sr)
            {
                float fc = Mathf.Clamp(cutoffHz, 15f, sr * 0.45f);
                float alpha = 1f - Mathf.Exp(-TwoPi * fc / sr);
                _z += alpha * (input - _z);
                return _z;
            }
        }

        // Filtre 1-pole passe-haut (suppression grave / DC).
        public struct OnePoleHighPass
        {
            private float _lp;

            public float Process(float input, float cutoffHz, int sr)
            {
                float fc = Mathf.Clamp(cutoffHz, 10f, sr * 0.45f);
                float alpha = 1f - Mathf.Exp(-TwoPi * fc / sr);
                _lp += alpha * (input - _lp);
                return input - _lp;
            }
        }

        // Filtre a variable d'etat Cytomic TPT (inconditionnellement stable jusqu'a Nyquist).
        public struct StateVariableFilter
        {
            private float _ic1eq;
            private float _ic2eq;

            public void Reset()
            {
                _ic1eq = 0f;
                _ic2eq = 0f;
            }

            public void Process(float input, float cutoffHz, float q, int sr, out float low, out float band, out float high)
            {
                float fc = Mathf.Clamp(cutoffHz, 20f, sr * 0.44f);
                float clampedQ = Mathf.Clamp(q, 0.5f, 14f);
                float g = Mathf.Tan(Mathf.PI * fc / sr);
                float k = 1f / clampedQ;
                float a1 = 1f / (1f + g * (g + k));
                float a2 = g * a1;
                float a3 = g * a2;

                float v3 = input - _ic2eq;
                float v1 = a1 * _ic1eq + a2 * v3;
                float v2 = _ic2eq + a2 * _ic1eq + a3 * v3;
                _ic1eq = 2f * v1 - _ic1eq;
                _ic2eq = 2f * v2 - _ic2eq;

                low = v2;
                band = v1;
                high = input - k * v1 - v2;
            }

            public float ProcessLowPass(float input, float cutoffHz, float q, int sr)
            {
                Process(input, cutoffHz, q, sr, out float low, out _, out _);
                return low;
            }

            public float ProcessBandPass(float input, float cutoffHz, float q, int sr)
            {
                Process(input, cutoffHz, q, sr, out _, out float band, out _);
                return band;
            }

            public float ProcessHighPass(float input, float cutoffHz, float q, int sr)
            {
                Process(input, cutoffHz, q, sr, out _, out _, out float high);
                return high;
            }
        }

        // Oscillateurs musicaux riches et doux (evitent l'aliasing agressif du carre brut).
        public static float Sine(float phase)
        {
            return Mathf.Sin(phase);
        }

        public static float Triangle(float phase)
        {
            float p = phase / TwoPi;
            p -= Mathf.Floor(p);
            return 4f * Mathf.Abs(p - 0.5f) - 1f;
        }

        // Onde impulsionnelle adoucie par tanh (largeur d'impulsion variable, peu d'aliasing).
        public static float SoftPulse(float phase, float duty = 0.5f, float drive = 3.2f)
        {
            float bias = Mathf.Clamp(duty, 0.12f, 0.88f) * 2f - 1f;
            float s = Mathf.Sin(phase) + bias;
            return TanhApprox(s * drive);
        }

        // Dents de scie additives douces (6 harmoniques, son analogique/orgue propre).
        public static float WarmSaw(float phase)
        {
            return (Mathf.Sin(phase)
                + 0.50f * Mathf.Sin(phase * 2f)
                + 0.33f * Mathf.Sin(phase * 3f)
                + 0.22f * Mathf.Sin(phase * 4f)
                + 0.14f * Mathf.Sin(phase * 5f)
                + 0.08f * Mathf.Sin(phase * 6f)) * 0.56f;
        }

        // Timbre d'orgue gothique (fondamentale + octaves + quinte harmonique).
        public static float GothicOrgan(float phase)
        {
            return (Mathf.Sin(phase) * 0.52f
                + Mathf.Sin(phase * 2f) * 0.30f
                + Mathf.Sin(phase * 3f) * 0.18f
                + Mathf.Sin(phase * 4f) * 0.13f
                + Mathf.Sin(phase * 6f) * 0.06f);
        }

        // Cloche/carillon FM a 2 operateurs (harmonique metallique ou cristalline).
        public static float FmTone(float carrierPhase, float modPhase, float modIndex)
        {
            return Mathf.Sin(carrierPhase + Mathf.Sin(modPhase) * modIndex);
        }

        // Enveloppe attaque/decroissance lisse (zero clic au depart et a la fin).
        public static float AttackDecayEnv(float t, float attackSec, float durationSec, float decayCurve = 1.6f)
        {
            if (t <= 0f || t >= durationSec) return 0f;
            float a = Mathf.Max(0.0005f, attackSec);
            float d = Mathf.Max(a + 0.001f, durationSec);
            float att = t < a ? 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (t / a)) : 1f;
            float relP = Mathf.Clamp01((t - a) / Mathf.Max(0.001f, d - a));
            float dec = Mathf.Pow(Mathf.Max(0f, 1f - relP), Mathf.Max(0.25f, decayCurve));
            return att * dec;
        }

        // Enveloppe ADSR simple sur une note de duree connue.
        public static float AdsrEnv(float t, float durationSec, float attackSec, float decaySec, float sustainLevel, float releaseSec)
        {
            if (t <= 0f || t >= durationSec) return 0f;
            float a = Mathf.Max(0.0005f, attackSec);
            float d = Mathf.Max(0.0005f, decaySec);
            float r = Mathf.Clamp(releaseSec, 0.001f, durationSec * 0.75f);
            float s = Mathf.Clamp01(sustainLevel);
            float releaseStart = Mathf.Max(a, durationSec - r);

            float level;
            if (t < a)
            {
                level = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * (t / a));
            }
            else if (t < a + d)
            {
                float dp = Mathf.Clamp01((t - a) / d);
                level = Mathf.Lerp(1f, s, dp * dp);
            }
            else
            {
                level = s;
            }

            if (t > releaseStart)
            {
                float rp = Mathf.Clamp01((t - releaseStart) / Mathf.Max(0.0005f, durationSec - releaseStart));
                level *= 0.5f + 0.5f * Mathf.Cos(Mathf.PI * rp);
            }

            return level;
        }

        // Approximation rapide et lisse de tanh pour saturation douce sans NaN.
        public static float TanhApprox(float x)
        {
            if (float.IsNaN(x)) return 0f;
            if (x > 6f) return 1f;
            if (x < -6f) return -1f;
            float e2 = Mathf.Exp(2f * x);
            return (e2 - 1f) / (e2 + 1f);
        }

        // Ajoute un chorus leger (ligne a retard modulee par LFO) pour epaissir les accords/choeurs.
        public static void ApplyChorus(float[] data, int sr, float baseDelayMs, float depthMs, float rateHz, float wetMix)
        {
            if (data == null || data.Length < 64 || wetMix <= 0.001f) return;
            float wet = Mathf.Clamp01(wetMix);
            float dry = 1f - wet * 0.45f;
            int n = data.Length;
            float[] copy = new float[n];
            Array.Copy(data, copy, n);

            float baseSamples = Mathf.Max(2f, baseDelayMs * 0.001f * sr);
            float depthSamples = Mathf.Max(0.5f, depthMs * 0.001f * sr);

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float mod = Mathf.Sin(TwoPi * rateHz * t) * depthSamples;
                float delay = baseSamples + mod;
                float readPos = i - delay;
                float delayed = 0f;
                if (readPos >= 0f && readPos < n - 1)
                {
                    int idx = (int)readPos;
                    float frac = readPos - idx;
                    delayed = copy[idx] * (1f - frac) + copy[idx + 1] * frac;
                }
                data[i] = copy[i] * dry + delayed * wet;
            }
        }

        // Reverb procedurale type Schroeder (4 filtres en peigne amortis + 2 passe-tout).
        // Ideal pour cloches d'autel, sacrifices, lune de sang, ascension et boss.
        public static float[] ApplyReverbWithTail(float[] input, int sr, float tailSec, float feedback, float damping, float wetMix, float preDelayMs = 14f)
        {
            if (input == null || input.Length == 0) return input;
            int tailSamples = Mathf.Max(0, Mathf.RoundToInt(Mathf.Max(0f, tailSec) * sr));
            int total = input.Length + tailSamples;
            float[] output = new float[total];

            float fb = Mathf.Clamp(feedback, 0.1f, 0.83f);
            float damp = Mathf.Clamp(damping, 0.05f, 0.85f);
            float wet = Mathf.Clamp01(wetMix);
            int preDelay = Mathf.Clamp(Mathf.RoundToInt(preDelayMs * 0.001f * sr), 0, sr / 4);

            // Longueurs de retard premieres calibrees pour 44100 Hz (adaptees a sr).
            float scale = sr / 44100f;
            int[] combLens =
            {
                Mathf.Max(64, Mathf.RoundToInt(1559 * scale)),
                Mathf.Max(64, Mathf.RoundToInt(1877 * scale)),
                Mathf.Max(64, Mathf.RoundToInt(2203 * scale)),
                Mathf.Max(64, Mathf.RoundToInt(2549 * scale))
            };
            int[] apLens =
            {
                Mathf.Max(32, Mathf.RoundToInt(347 * scale)),
                Mathf.Max(32, Mathf.RoundToInt(563 * scale))
            };

            float[][] combs = new float[combLens.Length][];
            int[] combIdx = new int[combLens.Length];
            float[] combStore = new float[combLens.Length];
            for (int c = 0; c < combLens.Length; c++)
                combs[c] = new float[combLens[c]];

            float[][] aps = new float[apLens.Length][];
            int[] apIdx = new int[apLens.Length];
            for (int a = 0; a < apLens.Length; a++)
                aps[a] = new float[apLens[a]];

            for (int i = 0; i < total; i++)
            {
                float dry = i < input.Length ? input[i] : 0f;
                int srcIdx = i - preDelay;
                float feedIn = (srcIdx >= 0 && srcIdx < input.Length) ? input[srcIdx] : 0f;

                float combSum = 0f;
                for (int c = 0; c < combs.Length; c++)
                {
                    int idx = combIdx[c];
                    float delayed = combs[c][idx];
                    combStore[c] = delayed * (1f - damp) + combStore[c] * damp;
                    combs[c][idx] = feedIn + combStore[c] * fb;
                    idx++;
                    if (idx >= combs[c].Length) idx = 0;
                    combIdx[c] = idx;
                    combSum += delayed;
                }

                float rev = combSum * 0.25f;

                for (int a = 0; a < aps.Length; a++)
                {
                    int idx = apIdx[a];
                    float bufOut = aps[a][idx];
                    float apIn = rev + bufOut * 0.5f;
                    aps[a][idx] = apIn;
                    rev = bufOut - rev * 0.5f;
                    idx++;
                    if (idx >= aps[a].Length) idx = 0;
                    apIdx[a] = idx;
                }

                output[i] = dry + rev * wet;
            }

            SmoothFadeEnds(output, sr, 0.002f, Mathf.Min(0.08f, tailSec * 0.35f + 0.015f));
            return output;
        }

        // Fondu d'entree/sortie garanti sans clic aux bornes du clip.
        public static void SmoothFadeEnds(float[] data, int sr, float fadeInSec, float fadeOutSec)
        {
            if (data == null || data.Length == 0) return;
            int n = data.Length;
            int fadeIn = Mathf.Clamp(Mathf.RoundToInt(fadeInSec * sr), 0, n / 2);
            int fadeOut = Mathf.Clamp(Mathf.RoundToInt(fadeOutSec * sr), 0, n / 2);

            for (int i = 0; i < fadeIn; i++)
            {
                float p = i / (float)Mathf.Max(1, fadeIn);
                data[i] *= 0.5f - 0.5f * Mathf.Cos(Mathf.PI * p);
            }

            for (int i = 0; i < fadeOut; i++)
            {
                float p = i / (float)Mathf.Max(1, fadeOut);
                float g = 0.5f + 0.5f * Mathf.Cos(Mathf.PI * p);
                data[n - fadeOut + i] *= g;
            }
        }

        // Supprime l'offset DC, applique un soft-clip chaleureux et normalise au pic cible.
        public static void FinalizeBuffer(float[] data, int sr, float drive = 1.25f, float targetPeak = 0.88f, float fadeInSec = 0.003f, float fadeOutSec = 0.012f)
        {
            if (data == null || data.Length == 0) return;
            int n = data.Length;

            // Nettoyage NaN/Inf + moyenne DC
            double sum = 0.0;
            for (int i = 0; i < n; i++)
            {
                float v = data[i];
                if (float.IsNaN(v) || float.IsInfinity(v))
                {
                    v = 0f;
                    data[i] = 0f;
                }
                sum += v;
            }
            float mean = (float)(sum / n);

            float maxAbs = 0f;
            float clampedDrive = Mathf.Max(0.2f, drive);
            float invNorm = 1f / Mathf.Max(0.05f, TanhApprox(clampedDrive));

            for (int i = 0; i < n; i++)
            {
                float v = data[i] - mean;
                v = TanhApprox(v * clampedDrive) * invNorm;
                data[i] = v;
                float a = Mathf.Abs(v);
                if (a > maxAbs) maxAbs = a;
            }

            float clampedTarget = Mathf.Clamp(targetPeak, 0.1f, 0.96f);
            if (maxAbs > 0.0001f)
            {
                float gain = clampedTarget / maxAbs;
                for (int i = 0; i < n; i++)
                    data[i] = Mathf.Clamp(data[i] * gain, -0.98f, 0.98f);
            }

            SmoothFadeEnds(data, sr, fadeInSec, fadeOutSec);
        }

        // Filtre passe-haut 1-pole en place pour nettoyer les sous-graves et l'encombrement bas.
        public static void ApplyHighPass(float[] data, int sr, float cutoffHz)
        {
            if (data == null || data.Length == 0 || cutoffHz <= 10f) return;
            int safeSr = sr > 1000 ? sr : SampleRate;
            var hp = new OnePoleHighPass();
            for (int i = 0; i < data.Length; i++)
            {
                float v = data[i];
                if (float.IsNaN(v) || float.IsInfinity(v))
                    v = 0f;
                data[i] = hp.Process(v, cutoffHz, safeSr);
            }
        }

        // Normalisation RMS active avec suppression DC, passe-haut optionnel, soft-clip progressif
        // sur les cretes au-dessus de maxPeak et fondu sans clic aux bornes.
        public static void NormalizeLoudness(
            float[] data,
            int sr,
            float targetRmsDb = -14.5f,
            float maxPeak = 0.90f,
            float highPassHz = 0f,
            float fadeInSec = 0.002f,
            float fadeOutSec = 0.018f)
        {
            if (data == null || data.Length == 0) return;
            int n = data.Length;
            int safeSr = sr > 1000 ? sr : SampleRate;

            // 1. Nettoyage NaN/Inf + suppression offset DC
            double sum = 0.0;
            for (int i = 0; i < n; i++)
            {
                float v = data[i];
                if (float.IsNaN(v) || float.IsInfinity(v))
                {
                    v = 0f;
                    data[i] = 0f;
                }
                sum += v;
            }
            float mean = (float)(sum / n);
            for (int i = 0; i < n; i++)
                data[i] -= mean;

            // 2. Passe-haut optionnel pour nettoyer la boue sub-basse
            if (highPassHz > 15f)
                ApplyHighPass(data, safeSr, highPassHz);

            // 3. Mesure du pic et de la RMS active (ignore les queues de reverb tres faibles)
            float peak = 0f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Abs(data[i]);
                if (a > peak) peak = a;
            }

            if (peak <= 1e-6f)
            {
                SmoothFadeEnds(data, safeSr, fadeInSec, fadeOutSec);
                return;
            }

            float activeThreshold = 0.012f * peak;
            double activeSqSum = 0.0;
            int activeCount = 0;
            double fullSqSum = 0.0;

            for (int i = 0; i < n; i++)
            {
                float v = data[i];
                double sq = (double)v * v;
                fullSqSum += sq;
                if (Mathf.Abs(v) > activeThreshold)
                {
                    activeSqSum += sq;
                    activeCount++;
                }
            }

            float rms = activeCount > 0
                ? Mathf.Sqrt((float)(activeSqSum / activeCount))
                : Mathf.Sqrt((float)(fullSqSum / n));
            if (rms <= 1e-6f)
                rms = Mathf.Sqrt((float)(fullSqSum / n));
            if (rms <= 1e-6f)
                rms = peak * 0.70710678f;

            // 4. Gain lineaire vers targetRmsDb (plafonne pour ne jamais amplifier le silence)
            float clampedTargetDb = Mathf.Clamp(targetRmsDb, -30f, -6f);
            float targetRmsLinear = Mathf.Pow(10f, clampedTargetDb / 20f);
            float gain = Mathf.Clamp(targetRmsLinear / rms, 0.01f, 12f);

            // 5. Application du gain + soft-clip doux par tanh uniquement si les cretes depassent maxPeak
            float clampedMaxPeak = Mathf.Clamp(maxPeak, 0.10f, 0.96f);
            bool needsSoftClip = (peak * gain) > clampedMaxPeak;
            float knee = clampedMaxPeak * 0.78f;
            float headroom = Mathf.Max(0.001f, clampedMaxPeak - knee);

            for (int i = 0; i < n; i++)
            {
                float scaled = data[i] * gain;
                if (needsSoftClip)
                {
                    float absScaled = Mathf.Abs(scaled);
                    if (absScaled > knee)
                    {
                        float excess = (absScaled - knee) / headroom;
                        float shaped = knee + headroom * TanhApprox(excess);
                        scaled = scaled >= 0f ? shaped : -shaped;
                    }
                }
                data[i] = Mathf.Clamp(scaled, -clampedMaxPeak, clampedMaxPeak);
            }

            // 6. Fondus doux aux extremites (zero clic garanti)
            SmoothFadeEnds(data, safeSr, fadeInSec, fadeOutSec);
        }

        public static AudioClip CreateClip(string name, float[] data, int sr = SampleRate)
        {
            if (data == null || data.Length == 0)
            {
                data = new float[64];
            }
            int safeSr = sr > 1000 ? sr : SampleRate;
            AudioClip clip = AudioClip.Create(string.IsNullOrEmpty(name) ? "proc_sfx" : name, data.Length, 1, safeSr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
