using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Synthese procedurale stereo (44.1 kHz) du "Cor de Traque des Ombres" pour Varehim :
    /// - Apparition ("varehim_spawn") : appel plein et brumeux (Re2 = 73.42 Hz + ombre La2 -> Sol#2).
    /// - Poursuite ("varehim_chase_far/mid/near/close") : meme note exacte sans changement de hauteur,
    ///   intensite plus faible que l'apparition et souffle progressivement plus court pour les intervalles serres.
    /// </summary>
    public static class RetroVarehimHornSfxSynth
    {
        private const int Sr = ProceduralDsp.SampleRate; // 44100 Hz
        private const float TwoPi = ProceduralDsp.TwoPi;
        private const float BaseNoteHz = 73.42f;         // Re2 exact
        private const float GhostStartHz = 110.00f;      // La2 exact
        private const float GhostEndHz = 103.83f;        // Sol#2 (triton sombre)

        private sealed class Biquad
        {
            private double _b0 = 1, _b1, _b2, _a1, _a2;
            private double _x1, _x2, _y1, _y2;

            public void SetLowPass(double fc, double q = 0.707)
            {
                double clampedFc = Math.Max(18.0, Math.Min(fc, Sr * 0.45));
                double w0 = (TwoPi * clampedFc) / Sr;
                double c = Math.Cos(w0);
                double alpha = Math.Sin(w0) / (2.0 * Math.Max(0.1, q));
                double a0 = 1.0 + alpha;
                _b0 = ((1.0 - c) * 0.5) / a0;
                _b1 = (1.0 - c) / a0;
                _b2 = _b0;
                _a1 = (-2.0 * c) / a0;
                _a2 = (1.0 - alpha) / a0;
            }

            public void SetHighPass(double fc, double q = 0.707)
            {
                double clampedFc = Math.Max(15.0, Math.Min(fc, Sr * 0.45));
                double w0 = (TwoPi * clampedFc) / Sr;
                double c = Math.Cos(w0);
                double alpha = Math.Sin(w0) / (2.0 * Math.Max(0.1, q));
                double a0 = 1.0 + alpha;
                _b0 = ((1.0 + c) * 0.5) / a0;
                _b1 = -(1.0 + c) / a0;
                _b2 = _b0;
                _a1 = (-2.0 * c) / a0;
                _a2 = (1.0 - alpha) / a0;
            }

            public void SetBandPass(double fc, double q = 2.0)
            {
                double clampedFc = Math.Max(20.0, Math.Min(fc, Sr * 0.45));
                double w0 = (TwoPi * clampedFc) / Sr;
                double c = Math.Cos(w0);
                double alpha = Math.Sin(w0) / (2.0 * Math.Max(0.1, q));
                double a0 = 1.0 + alpha;
                _b0 = alpha / a0;
                _b1 = 0.0;
                _b2 = -alpha / a0;
                _a1 = (-2.0 * c) / a0;
                _a2 = (1.0 - alpha) / a0;
            }

            public double Process(double x)
            {
                double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

        private sealed class CombFilter
        {
            private readonly double[] _buf;
            private int _idx;
            private readonly double _fb;
            private readonly double _damp;
            private double _store;

            public CombFilter(int delaySamples, double feedback, double damp)
            {
                _buf = new double[Math.Max(4, delaySamples)];
                _fb = feedback;
                _damp = damp;
            }

            public double Process(double x)
            {
                double output = _buf[_idx];
                _store = output * (1.0 - _damp) + _store * _damp;
                _buf[_idx] = x + _store * _fb;
                _idx++;
                if (_idx >= _buf.Length) _idx = 0;
                return output;
            }
        }

        private sealed class AllpassFilter
        {
            private readonly double[] _buf;
            private int _idx;
            private readonly double _fb;

            public AllpassFilter(int delaySamples, double feedback = 0.5)
            {
                _buf = new double[Math.Max(4, delaySamples)];
                _fb = feedback;
            }

            public double Process(double x)
            {
                double bufOut = _buf[_idx];
                double y = -x + bufOut;
                _buf[_idx] = x + bufOut * _fb;
                _idx++;
                if (_idx >= _buf.Length) _idx = 0;
                return y;
            }
        }

        private struct Mulberry32
        {
            private uint _a;
            public Mulberry32(uint seed) { _a = seed; }

            public double Next01()
            {
                _a += 0x6D2B79F5u;
                uint t = (_a ^ (_a >> 15)) * (1u | _a);
                t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                return ((t ^ (t >> 14)) / 4294967296.0);
            }
        }

        private readonly struct StereoBuf
        {
            public readonly double[] L;
            public readonly double[] R;
            public readonly int N;
            public StereoBuf(int n)
            {
                N = Math.Max(1, n);
                L = new double[N];
                R = new double[N];
            }
        }

        // Cor d'apparition exact (100% fidele au prototype 07_cor_traque_ombres.wav)
        public static AudioClip CreateVarehimSpawnHornClip(string name, out float appliedGain)
        {
            var rng = new Mulberry32(7007u);
            var dry = new StereoBuf(Mathf.RoundToInt(1.38f * Sr));

            var brassLpL = new Biquad();
            var brassLpR = new Biquad();
            var airBp = new Biquad();
            airBp.SetBandPass(680.0, 2.2);

            double p1 = 0.0, p2 = 0.0, p3 = 0.0;

            for (int i = 0; i < dry.N; i++)
            {
                double t = i / (double)Sr;
                double noise = rng.Next01() * 2.0 - 1.0;

                double att = Math.Pow(Clamp01(t / 0.16), 1.3);
                double rel = t < 0.78 ? 1.0 : Math.Exp(-(t - 0.78) * 3.4);
                double env = att * rel;

                double scoop = Lerp(0.88, 1.0, Math.Min(1.0, t / 0.14));
                double vib = 1.0 + 0.008 * Math.Sin(TwoPi * 4.8 * t) * Math.Min(1.0, t / 0.35);
                double fBase = BaseNoteHz * scoop * vib;
                double fGhost = Lerp(GhostStartHz, GhostEndHz, Clamp01((t - 0.28) / 0.55)) * scoop * vib;

                p1 += (TwoPi * fBase) / Sr;
                p2 += (TwoPi * fBase * 1.004) / Sr;
                p3 += (TwoPi * fGhost) / Sr;

                double saw1 = ((p1 / TwoPi) % 1.0) * 2.0 - 1.0;
                double saw2 = ((p2 / TwoPi) % 1.0) * 2.0 - 1.0;
                double saw3 = ((p3 / TwoPi) % 1.0) * 2.0 - 1.0;

                double drive = 1.4 + env * 1.1;
                double rawL = Math.Tanh((saw1 * 0.75 + saw2 * 0.35 + saw3 * 0.38) * drive);
                double rawR = Math.Tanh((saw2 * 0.75 + saw1 * 0.35 + saw3 * 0.42) * drive);

                double cutoff = Lerp(240.0, 1250.0, Math.Pow(env, 0.85));
                brassLpL.SetLowPass(cutoff, 1.45);
                brassLpR.SetLowPass(cutoff * 1.04, 1.45);

                double air = airBp.Process(noise) * env * 0.18;
                dry.L[i] = (brassLpL.Process(rawL) * env + air) * 0.58;
                dry.R[i] = (brassLpR.Process(rawR) * env + air) * 0.58;
            }

            StereoBuf wet = ApplyCathedralReverb(dry, 0.90, 0.46, 0.90, 0.40, 28.0);
            appliedGain = (float)NormalizeStereo(wet, -13.5, 0.90);
            return BuildStereoAudioClip(name, wet);
        }

        // Rappels de poursuite (4 paliers : 0=loin, 1=moyen, 2=proche, 3=imminent).
        // Meme note exacte que l'apparition, intensite plus faible et souffle progressivement plus compact.
        public static AudioClip CreateVarehimChaseHornClip(string name, int tier, float referenceSpawnGain)
        {
            double intensity, dryDur, attackSec, holdSec, relRate, maxCutoff, wetMix, tailSec;
            uint seed;

            switch (Mathf.Clamp(tier, 0, 3))
            {
                case 0: // Loin : tres feutre & brumeux
                    intensity = 0.34; dryDur = 0.84; attackSec = 0.13; holdSec = 0.38;
                    relRate = 4.6; maxCutoff = 520.0; wetMix = 0.56; tailSec = 0.75; seed = 7301u;
                    break;
                case 1: // Moyen
                    intensity = 0.48; dryDur = 0.68; attackSec = 0.10; holdSec = 0.28;
                    relRate = 5.8; maxCutoff = 680.0; wetMix = 0.48; tailSec = 0.62; seed = 7302u;
                    break;
                case 2: // Proche : court & tendu
                    intensity = 0.60; dryDur = 0.52; attackSec = 0.072; holdSec = 0.20;
                    relRate = 7.2; maxCutoff = 820.0; wetMix = 0.40; tailSec = 0.50; seed = 7303u;
                    break;
                default: // Tout proche / contact : bref & net pour la fin legerement acceleree (jusqu'a 0.22s)
                    intensity = 0.74; dryDur = 0.23; attackSec = 0.029; holdSec = 0.074;
                    relRate = 14.2; maxCutoff = 965.0; wetMix = 0.23; tailSec = 0.29; seed = 7306u;
                    break;
            }

            var rng = new Mulberry32(seed);
            var dry = new StereoBuf(Mathf.RoundToInt((float)(dryDur * Sr)));

            var brassLpL = new Biquad();
            var brassLpR = new Biquad();
            var airBp = new Biquad();
            airBp.SetBandPass(640.0, 2.2);

            double p1 = 0.0, p2 = 0.0, p3 = 0.0;
            double driveBase = Lerp(0.95, 1.32, Clamp01(intensity));
            double driveDyn = Lerp(0.45, 0.95, Clamp01(intensity));
            double slideStart = holdSec * 0.35;
            double slideSpan = Math.Max(0.14, holdSec * 0.85);
            double scoopDur = Math.Min(0.10, attackSec * 1.1);
            double airLevel = Lerp(0.11, 0.16, intensity);

            for (int i = 0; i < dry.N; i++)
            {
                double t = i / (double)Sr;
                double noise = rng.Next01() * 2.0 - 1.0;

                double att = Math.Pow(Clamp01(t / attackSec), 1.25);
                double rel = t < holdSec ? 1.0 : Math.Exp(-(t - holdSec) * relRate);
                double env = att * rel;

                // Exactement la meme note (Re2 + La2 -> Sol#2), zero transposition
                double scoop = Lerp(0.92, 1.0, Math.Min(1.0, t / scoopDur));
                double vib = 1.0 + 0.006 * Math.Sin(TwoPi * 4.8 * t) * Math.Min(1.0, t / 0.22);
                double fBase = BaseNoteHz * scoop * vib;
                double fGhost = Lerp(GhostStartHz, GhostEndHz, Clamp01((t - slideStart) / slideSpan)) * scoop * vib;

                p1 += (TwoPi * fBase) / Sr;
                p2 += (TwoPi * fBase * 1.004) / Sr;
                p3 += (TwoPi * fGhost) / Sr;

                double saw1 = ((p1 / TwoPi) % 1.0) * 2.0 - 1.0;
                double saw2 = ((p2 / TwoPi) % 1.0) * 2.0 - 1.0;
                double saw3 = ((p3 / TwoPi) % 1.0) * 2.0 - 1.0;

                double drive = driveBase + env * driveDyn;
                double rawL = Math.Tanh((saw1 * 0.75 + saw2 * 0.35 + saw3 * 0.38) * drive);
                double rawR = Math.Tanh((saw2 * 0.75 + saw1 * 0.35 + saw3 * 0.42) * drive);

                double cutoff = Lerp(210.0, maxCutoff, Math.Pow(env, 0.85));
                brassLpL.SetLowPass(cutoff, 1.35);
                brassLpR.SetLowPass(cutoff * 1.04, 1.35);

                double air = airBp.Process(noise) * env * airLevel;
                dry.L[i] = (brassLpL.Process(rawL) * env + air) * 0.58 * intensity;
                dry.R[i] = (brassLpR.Process(rawR) * env + air) * 0.58 * intensity;
            }

            StereoBuf wet = ApplyCathedralReverb(dry, tailSec, wetMix, 0.86, 0.42, 22.0);
            double fixedGain = referenceSpawnGain > 0.01f ? referenceSpawnGain : 1.0;
            ApplyFixedGainAndFinish(wet, fixedGain, 0.88);
            return BuildStereoAudioClip(name, wet);
        }

        private static StereoBuf ApplyCathedralReverb(
            StereoBuf buf,
            double tailSec,
            double wetMix,
            double roomSize,
            double damp,
            double preDelayMs)
        {
            int extra = (int)Math.Round(tailSec * Sr);
            var output = new StereoBuf(buf.N + extra);

            int[] combTunings = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
            int[] allpassTunings = { 556, 441, 341, 225 };
            const int stereoSpread = 23;

            var combsL = new CombFilter[combTunings.Length];
            var combsR = new CombFilter[combTunings.Length];
            for (int c = 0; c < combTunings.Length; c++)
            {
                combsL[c] = new CombFilter(combTunings[c], roomSize, damp);
                combsR[c] = new CombFilter(combTunings[c] + stereoSpread, roomSize, damp);
            }

            var apsL = new AllpassFilter[allpassTunings.Length];
            var apsR = new AllpassFilter[allpassTunings.Length];
            for (int a = 0; a < allpassTunings.Length; a++)
            {
                apsL[a] = new AllpassFilter(allpassTunings[a], 0.5);
                apsR[a] = new AllpassFilter(allpassTunings[a] + stereoSpread, 0.5);
            }

            int preLen = Math.Max(1, (int)Math.Round(preDelayMs * 0.001 * Sr));
            var preL = new double[preLen];
            var preR = new double[preLen];
            int preIdx = 0;

            var wetHpL = new Biquad(); wetHpL.SetHighPass(95.0, 0.707);
            var wetHpR = new Biquad(); wetHpR.SetHighPass(95.0, 0.707);

            for (int i = 0; i < output.N; i++)
            {
                double inL = i < buf.N ? buf.L[i] : 0.0;
                double inR = i < buf.N ? buf.R[i] : 0.0;
                double monoSendL = inL * 0.65 + inR * 0.35;
                double monoSendR = inR * 0.65 + inL * 0.35;

                double delL = preL[preIdx];
                double delR = preR[preIdx];
                preL[preIdx] = monoSendL;
                preR[preIdx] = monoSendR;
                preIdx++;
                if (preIdx >= preLen) preIdx = 0;

                double accL = 0.0;
                double accR = 0.0;
                for (int c = 0; c < combsL.Length; c++)
                {
                    accL += combsL[c].Process(delL);
                    accR += combsR[c].Process(delR);
                }
                accL *= 0.145;
                accR *= 0.145;

                for (int a = 0; a < apsL.Length; a++)
                {
                    accL = apsL[a].Process(accL);
                    accR = apsR[a].Process(accR);
                }

                output.L[i] = inL + wetHpL.Process(accL) * wetMix;
                output.R[i] = inR + wetHpR.Process(accR) * wetMix;
            }

            return output;
        }

        private static double NormalizeStereo(StereoBuf buf, double targetRmsDb, double peakCeil)
        {
            ApplyHighPassAndFades(buf, 0.004, 0.065);

            double maxAbs = 1e-9;
            for (int i = 0; i < buf.N; i++)
            {
                double a = Math.Max(Math.Abs(buf.L[i]), Math.Abs(buf.R[i]));
                if (a > maxAbs) maxAbs = a;
            }

            double thresh = maxAbs * 0.015;
            double sumSq = 0.0;
            int count = 0;
            for (int i = 0; i < buf.N; i++)
            {
                double m = Math.Max(Math.Abs(buf.L[i]), Math.Abs(buf.R[i]));
                if (m >= thresh)
                {
                    sumSq += 0.5 * (buf.L[i] * buf.L[i] + buf.R[i] * buf.R[i]);
                    count++;
                }
            }

            double rms = Math.Sqrt(sumSq / Math.Max(1, count));
            double targetRms = Math.Pow(10.0, targetRmsDb / 20.0);
            double gain = rms > 1e-7 ? Math.Max(0.05, Math.Min(18.0, targetRms / rms)) : 1.0;

            double postPeak = 1e-9;
            for (int i = 0; i < buf.N; i++)
            {
                buf.L[i] = Math.Tanh(buf.L[i] * gain * 0.92) / 0.92;
                buf.R[i] = Math.Tanh(buf.R[i] * gain * 0.92) / 0.92;
                double a = Math.Max(Math.Abs(buf.L[i]), Math.Abs(buf.R[i]));
                if (a > postPeak) postPeak = a;
            }

            double ceilScale = 1.0;
            if (postPeak > peakCeil)
            {
                ceilScale = peakCeil / postPeak;
                for (int i = 0; i < buf.N; i++)
                {
                    buf.L[i] *= ceilScale;
                    buf.R[i] *= ceilScale;
                }
            }

            return gain * ceilScale;
        }

        private static void ApplyFixedGainAndFinish(StereoBuf buf, double fixedGain, double peakCeil)
        {
            ApplyHighPassAndFades(buf, 0.004, 0.055);
            for (int i = 0; i < buf.N; i++)
            {
                double sl = Math.Tanh(buf.L[i] * fixedGain * 0.92) / 0.92;
                double sr = Math.Tanh(buf.R[i] * fixedGain * 0.92) / 0.92;
                buf.L[i] = Math.Max(-peakCeil, Math.Min(peakCeil, sl));
                buf.R[i] = Math.Max(-peakCeil, Math.Min(peakCeil, sr));
            }
        }

        private static void ApplyHighPassAndFades(StereoBuf buf, double fadeInSec, double fadeOutSec)
        {
            var hpL = new Biquad(); hpL.SetHighPass(28.0, 0.707);
            var hpR = new Biquad(); hpR.SetHighPass(28.0, 0.707);
            for (int i = 0; i < buf.N; i++)
            {
                buf.L[i] = hpL.Process(buf.L[i]);
                buf.R[i] = hpR.Process(buf.R[i]);
            }

            int fadeIn = Math.Min((int)Math.Round(fadeInSec * Sr), buf.N / 10);
            int fadeOut = Math.Min((int)Math.Round(fadeOutSec * Sr), buf.N / 4);
            for (int i = 0; i < fadeIn; i++)
            {
                double g = 0.5 - 0.5 * Math.Cos((Math.PI * i) / fadeIn);
                buf.L[i] *= g;
                buf.R[i] *= g;
            }
            for (int i = 0; i < fadeOut; i++)
            {
                int idx = buf.N - 1 - i;
                double g = 0.5 - 0.5 * Math.Cos((Math.PI * i) / fadeOut);
                buf.L[idx] *= g;
                buf.R[idx] *= g;
            }
        }

        private static AudioClip BuildStereoAudioClip(string name, StereoBuf buf)
        {
            float[] interleaved = new float[buf.N * 2];
            for (int i = 0; i < buf.N; i++)
            {
                float sl = (float)buf.L[i];
                float sr = (float)buf.R[i];
                interleaved[i * 2] = (float.IsNaN(sl) || float.IsInfinity(sl)) ? 0f : Mathf.Clamp(sl, -0.96f, 0.96f);
                interleaved[i * 2 + 1] = (float.IsNaN(sr) || float.IsInfinity(sr)) ? 0f : Mathf.Clamp(sr, -0.96f, 0.96f);
            }
            AudioClip clip = AudioClip.Create(string.IsNullOrEmpty(name) ? "varehim_horn" : name, buf.N, 2, Sr, false);
            clip.SetData(interleaved, 0);
            return clip;
        }

        private static double Clamp01(double v) => v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v);
        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
