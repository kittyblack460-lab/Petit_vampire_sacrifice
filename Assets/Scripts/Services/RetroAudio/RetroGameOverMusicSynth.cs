using System;
using System.Threading;

namespace CrimsonCampus
{
    /// <summary>
    /// Procedural stereo 44.1 kHz gothic Game Over requiem ("Requiem Cramoisi"):
    /// 16.000s seamless loop in D minor (60 BPM, 4 solemn bars) featuring
    /// cathedral pipe organ, weeping solo violin, fragile crypt celesta teardrops,
    /// tolling funeral cathedral bell, and cavernous cathedral reverb.
    /// 100% thread-safe (zero UnityEngine calls) for background Task synthesis.
    /// </summary>
    public static class RetroGameOverMusicSynth
    {
        public const int SampleRate = 44100;
        public const double LoopSec = 16.0;
        public const int LoopFrames = 705600; // 16.000 s * 44100 Hz
        private const int Passes = 2;
        private const int TotalFrames = LoopFrames * Passes;
        private const double TwoPi = Math.PI * 2.0;

        private readonly struct OrganChord
        {
            public readonly double StartSec;
            public readonly double DurSec;
            public readonly int[] Notes;
            public readonly double Vel;

            public OrganChord(double startSec, double durSec, int[] notes, double vel)
            {
                StartSec = startSec;
                DurSec = durSec;
                Notes = notes;
                Vel = vel;
            }
        }

        private readonly struct MelNote
        {
            public readonly double StartSec;
            public readonly double DurSec;
            public readonly int Midi;
            public readonly double Vel;

            public MelNote(double startSec, double durSec, int midi, double vel)
            {
                StartSec = startSec;
                DurSec = durSec;
                Midi = midi;
                Vel = vel;
            }
        }

        // Progression tragique en Re mineur : Dm -> Bbmaj7 -> Gm7 -> Edim7 -> A7(b9) -> A7
        private static readonly OrganChord[] OrganScore =
        {
            new OrganChord(0.0,  4.0, new[] { 38, 50, 57, 62, 65 }, 0.88), // Dm
            new OrganChord(4.0,  4.0, new[] { 34, 46, 53, 57, 62 }, 0.82), // Bbmaj7
            new OrganChord(8.0,  2.5, new[] { 31, 43, 50, 55, 58 }, 0.84), // Gm7
            new OrganChord(10.5, 1.5, new[] { 40, 46, 52, 55, 61 }, 0.78), // Edim7
            new OrganChord(12.0, 2.2, new[] { 33, 45, 52, 58, 61 }, 0.86), // A7(b9)
            new OrganChord(14.2, 1.8, new[] { 33, 45, 52, 55, 61 }, 0.76)  // A7 resolution vers Dm
        };

        // Violon solo funebre (lamento descendant en Re mineur harmonique)
        private static readonly MelNote[] ViolinScore =
        {
            new MelNote(0.25, 1.65, 77, 0.78), // F5
            new MelNote(1.90, 0.90, 76, 0.70), // E5
            new MelNote(2.80, 1.15, 74, 0.76), // D5
            new MelNote(4.00, 1.50, 73, 0.68), // C#5 (tension tragique)
            new MelNote(5.50, 1.25, 74, 0.76), // D5
            new MelNote(6.75, 1.20, 70, 0.72), // Bb4
            new MelNote(8.00, 1.45, 69, 0.80), // A4
            new MelNote(9.45, 0.95, 67, 0.72), // G4
            new MelNote(10.40, 1.50, 65, 0.74), // F4
            new MelNote(11.95, 1.15, 64, 0.78), // E4
            new MelNote(13.10, 0.90, 69, 0.74), // A4
            new MelNote(14.00, 0.85, 67, 0.68), // G4
            new MelNote(14.85, 1.10, 64, 0.62)  // E4 -> ramene vers F5/D5
        };

        // Gouttes de celesta / boite a musique glaciale dans la crypte
        private static readonly MelNote[] CelestaScore =
        {
            new MelNote(0.50, 1.40, 81, 0.56), // A5
            new MelNote(1.50, 1.40, 77, 0.48), // F5
            new MelNote(2.50, 1.50, 74, 0.45), // D5
            new MelNote(4.50, 1.40, 81, 0.52), // A5
            new MelNote(5.50, 1.40, 77, 0.46), // F5
            new MelNote(6.50, 1.50, 70, 0.44), // Bb4
            new MelNote(8.50, 1.40, 82, 0.54), // Bb5
            new MelNote(9.50, 1.40, 79, 0.48), // G5
            new MelNote(10.75, 1.35, 76, 0.46), // E5
            new MelNote(12.50, 1.40, 79, 0.52), // G5
            new MelNote(13.50, 1.40, 76, 0.48), // E5
            new MelNote(14.50, 1.50, 73, 0.46)  // C#5
        };

        // Glas de cathedrale grave (Re2 puis La1)
        private static readonly MelNote[] BellScore =
        {
            new MelNote(0.02, 5.20, 38, 0.90), // D2
            new MelNote(8.02, 4.80, 31, 0.78), // G1
            new MelNote(12.02, 3.80, 33, 0.72) // A1
        };

        private sealed class DampedComb
        {
            private readonly double[] _buf;
            private readonly double _feedback;
            private readonly double _damp1;
            private readonly double _damp2;
            private int _idx;
            private double _store;

            public DampedComb(int delaySamples, double feedback, double damp)
            {
                _buf = new double[delaySamples];
                _feedback = feedback;
                _damp1 = damp;
                _damp2 = 1.0 - damp;
            }

            public double Process(double input)
            {
                double output = _buf[_idx];
                _store = output * _damp2 + _store * _damp1;
                _buf[_idx] = input + _store * _feedback;
                if (++_idx >= _buf.Length) _idx = 0;
                return output;
            }
        }

        private sealed class Allpass
        {
            private readonly double[] _buf;
            private readonly double _fb;
            private int _idx;

            public Allpass(int delaySamples, double fb)
            {
                _buf = new double[delaySamples];
                _fb = fb;
            }

            public double Process(double input)
            {
                double b = _buf[_idx];
                double y = -input + b;
                _buf[_idx] = input + b * _fb;
                if (++_idx >= _buf.Length) _idx = 0;
                return y;
            }
        }

        private static double MidiToFreq(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);

        private static void PanGains(double pan, out double gL, out double gR)
        {
            double c = pan < -1.0 ? -1.0 : (pan > 1.0 ? 1.0 : pan);
            double ang = (c + 1.0) * 0.25 * Math.PI;
            gL = Math.Cos(ang);
            gR = Math.Sin(ang);
        }

        public static float[] SynthesizeGameOverRequiemPcm(CancellationToken ct = default)
        {
            if (ct.IsCancellationRequested) return null;

            double[] dryL = new double[TotalFrames];
            double[] dryR = new double[TotalFrames];
            double[] revL = new double[TotalFrames];
            double[] revR = new double[TotalFrames];

            for (int pass = 0; pass < Passes; pass++)
            {
                if (ct.IsCancellationRequested) return null;
                double passOffset = pass * LoopSec;

                for (int i = 0; i < OrganScore.Length; i++)
                {
                    if (ct.IsCancellationRequested) return null;
                    RenderOrganChord(dryL, dryR, revL, revR, passOffset, OrganScore[i]);
                }

                for (int i = 0; i < ViolinScore.Length; i++)
                {
                    if (ct.IsCancellationRequested) return null;
                    RenderWeepingViolinNote(dryL, dryR, revL, revR, passOffset, ViolinScore[i], i);
                }

                for (int i = 0; i < CelestaScore.Length; i++)
                {
                    if (ct.IsCancellationRequested) return null;
                    RenderCelestaNote(dryL, dryR, revL, revR, passOffset, CelestaScore[i], i);
                }

                for (int i = 0; i < BellScore.Length; i++)
                {
                    if (ct.IsCancellationRequested) return null;
                    RenderCathedralBell(dryL, dryR, revL, revR, passOffset, BellScore[i]);
                }
            }

            if (!ApplyCathedralReverbAndMaster(revL, revR, dryL, dryR, ct))
                return null;

            // Extraction Passe 2 (queues de reverb deja stabilisees -> boucle parfaitement continue)
            double[] outL = new double[LoopFrames];
            double[] outR = new double[LoopFrames];
            double peak = 0.0;
            for (int i = 0; i < LoopFrames; i++)
            {
                if ((i & 8191) == 0 && ct.IsCancellationRequested) return null;
                double l = dryL[LoopFrames + i];
                double r = dryR[LoopFrames + i];
                if (double.IsNaN(l) || double.IsInfinity(l)) l = 0.0;
                if (double.IsNaN(r) || double.IsInfinity(r)) r = 0.0;
                outL[i] = l;
                outR[i] = r;
                double al = Math.Abs(l);
                double ar = Math.Abs(r);
                if (al > peak) peak = al;
                if (ar > peak) peak = ar;
            }

            if (peak > 1e-6)
            {
                double norm = Math.Pow(10.0, -1.2 / 20.0) / peak;
                for (int i = 0; i < LoopFrames; i++)
                {
                    if ((i & 8191) == 0 && ct.IsCancellationRequested) return null;
                    outL[i] *= norm;
                    outR[i] *= norm;
                }
            }

            PolishSeam(outL);
            PolishSeam(outR);
            if (ct.IsCancellationRequested) return null;

            float[] interleaved = new float[LoopFrames * 2];
            for (int i = 0, o = 0; i < LoopFrames; i++, o += 2)
            {
                if ((i & 8191) == 0 && ct.IsCancellationRequested) return null;
                double l = outL[i];
                double r = outR[i];
                if (l < -0.98) l = -0.98; else if (l > 0.98) l = 0.98;
                if (r < -0.98) r = -0.98; else if (r > 0.98) r = 0.98;
                interleaved[o] = (float)l;
                interleaved[o + 1] = (float)r;
            }

            return interleaved;
        }

        private static void RenderOrganChord(
            double[] dryL, double[] dryR, double[] revL, double[] revR,
            double passOffset, OrganChord chord)
        {
            double start = passOffset + chord.StartSec;
            int startF = (int)Math.Round(start * SampleRate);
            double relSec = 0.55;
            int holdF = (int)Math.Round(chord.DurSec * SampleRate);
            int totalF = holdF + (int)Math.Round(relSec * SampleRate);
            int attF = Math.Max(1, (int)Math.Round(0.24 * SampleRate));

            for (int nIdx = 0; nIdx < chord.Notes.Length; nIdx++)
            {
                int midi = chord.Notes[nIdx];
                double f0 = MidiToFreq(midi);
                double pan = midi < 46 ? -0.10 + nIdx * 0.05 : ((nIdx - 2.0) * 0.16);
                PanGains(pan, out double gL, out double gR);
                double voiceGain = (midi < 46 ? 0.145 : 0.088) * chord.Vel;

                // Tuyaux d'orgue gothique : fondamental + octave + quinte + double octave legerement desacordes
                double w1 = TwoPi * f0 / SampleRate;
                double w2 = TwoPi * (f0 * 2.0012) / SampleRate;
                double w3 = TwoPi * (f0 * 3.0018) / SampleRate;
                double w4 = TwoPi * (f0 * 4.0025) / SampleRate;
                double p1 = nIdx * 0.7, p2 = nIdx * 1.1, p3 = nIdx * 1.5, p4 = nIdx * 2.1;
                double lp = 0.0;
                double lpAlpha = midi < 46 ? 0.065 : 0.115;

                for (int i = 0; i < totalF; i++)
                {
                    int idx = startF + i;
                    if (idx < 0) continue;
                    if (idx >= TotalFrames) break;

                    double env;
                    if (i < attF)
                    {
                        double u = i / (double)attF;
                        env = u * u * (3.0 - 2.0 * u);
                    }
                    else if (i < holdF)
                    {
                        // Respiration lente du soufflet d'orgue
                        double swell = 0.93 + 0.07 * Math.Sin((i / (double)SampleRate) * 1.4 + nIdx);
                        env = swell;
                    }
                    else
                    {
                        double r = (i - holdF) / (double)(totalF - holdF);
                        env = (1.0 - r) * (1.0 - r);
                    }

                    double raw = Math.Sin(p1) * 0.56
                        + Math.Sin(p2) * 0.28
                        + Math.Sin(p3) * 0.11
                        + Math.Sin(p4) * 0.05;
                    p1 += w1; p2 += w2; p3 += w3; p4 += w4;

                    lp += (raw - lp) * lpAlpha;
                    double s = lp * env * voiceGain;
                    dryL[idx] += s * gL * 0.72;
                    dryR[idx] += s * gR * 0.72;
                    revL[idx] += s * gL * 0.62;
                    revR[idx] += s * gR * 0.62;
                }
            }
        }

        private static void RenderWeepingViolinNote(
            double[] dryL, double[] dryR, double[] revL, double[] revR,
            double passOffset, MelNote note, int noteIdx)
        {
            double start = passOffset + note.StartSec;
            int startF = (int)Math.Round(start * SampleRate);
            int holdF = (int)Math.Round(note.DurSec * SampleRate);
            int relF = (int)Math.Round(0.42 * SampleRate);
            int totalF = holdF + relF;
            int attF = Math.Max(1, (int)Math.Round(Math.Min(0.18, note.DurSec * 0.25) * SampleRate));

            double f0 = MidiToFreq(note.Midi);
            PanGains(-0.18, out double gL, out double gR);

            double phase = 0.0;
            double vibPhase = noteIdx * 0.9;
            double lp1 = 0.0, lp2 = 0.0;
            double gain = 0.165 * note.Vel;

            for (int i = 0; i < totalF; i++)
            {
                int idx = startF + i;
                if (idx < 0) continue;
                if (idx >= TotalFrames) break;

                double t = i / (double)SampleRate;
                double env;
                if (i < attF)
                {
                    double u = i / (double)attF;
                    env = u * u * (3.0 - 2.0 * u);
                }
                else if (i < holdF)
                {
                    double bodyU = (i - attF) / Math.Max(1.0, (double)(holdF - attF));
                    env = 1.0 - 0.16 * bodyU;
                }
                else
                {
                    double r = (i - holdF) / (double)relF;
                    env = 0.84 * (1.0 - r) * (1.0 - r);
                }

                // Vibrato expressif qui s'etablit apres l'attaque d'archet
                double vibDepth = Math.Min(1.0, t / 0.35) * 0.0085;
                vibPhase += TwoPi * 5.2 / SampleRate;
                double freq = f0 * (1.0 + Math.Sin(vibPhase) * vibDepth);
                phase += TwoPi * freq / SampleRate;

                // Timbre d'archet chaud (harmoniques de corde filtrees en passe-bas 2 poles)
                double saw = Math.Sin(phase) * 0.62
                    + Math.Sin(phase * 2.0) * 0.34
                    + Math.Sin(phase * 3.0) * 0.22
                    + Math.Sin(phase * 4.0) * 0.13
                    + Math.Sin(phase * 5.0) * 0.07;

                double cut = 0.15 + 0.06 * env;
                lp1 += (saw - lp1) * cut;
                lp2 += (lp1 - lp2) * cut;

                double s = lp2 * env * gain;
                dryL[idx] += s * gL * 0.78;
                dryR[idx] += s * gR * 0.78;
                revL[idx] += s * gL * 0.70;
                revR[idx] += s * gR * 0.70;
            }
        }

        private static void RenderCelestaNote(
            double[] dryL, double[] dryR, double[] revL, double[] revR,
            double passOffset, MelNote note, int noteIdx)
        {
            double start = passOffset + note.StartSec;
            int startF = (int)Math.Round(start * SampleRate);
            int totalF = (int)Math.Round(note.DurSec * SampleRate);
            double f0 = MidiToFreq(note.Midi);

            double pan = (noteIdx % 2 == 0) ? 0.30 : 0.14;
            PanGains(pan, out double gL, out double gR);

            double w1 = TwoPi * f0 / SampleRate;
            double w2 = TwoPi * (f0 * 2.0) / SampleRate;
            double w3 = TwoPi * (f0 * 4.01) / SampleRate;
            double p1 = 0.0, p2 = 0.0, p3 = 0.0;
            double gain = 0.095 * note.Vel;

            for (int i = 0; i < totalF; i++)
            {
                int idx = startF + i;
                if (idx < 0) continue;
                if (idx >= TotalFrames) break;

                double t = i / (double)SampleRate;
                double att = t < 0.005 ? (t / 0.005) : 1.0;
                double e1 = Math.Exp(-t * 2.4);
                double e2 = Math.Exp(-t * 6.2);
                double e3 = Math.Exp(-t * 14.0);

                double s = (Math.Sin(p1) * 0.72 * e1 + Math.Sin(p2) * 0.22 * e2 + Math.Sin(p3) * 0.12 * e3) * att * gain;
                p1 += w1; p2 += w2; p3 += w3;

                dryL[idx] += s * gL * 0.64;
                dryR[idx] += s * gR * 0.64;
                revL[idx] += s * gL * 0.85;
                revR[idx] += s * gR * 0.85;
            }
        }

        private static void RenderCathedralBell(
            double[] dryL, double[] dryR, double[] revL, double[] revR,
            double passOffset, MelNote bell)
        {
            double start = passOffset + bell.StartSec;
            int startF = (int)Math.Round(start * SampleRate);
            int totalF = (int)Math.Round(bell.DurSec * SampleRate);
            double f0 = MidiToFreq(bell.Midi);

            // Partiels de cloche de bronze gothique (tierce mineure caracteristique a 2.40x)
            double[] ratios = { 0.5, 1.0, 2.0, 2.40, 3.0, 4.18 };
            double[] amps = { 0.42, 0.58, 0.34, 0.26, 0.16, 0.10 };
            double[] decays = { 0.48, 0.72, 1.15, 1.45, 2.10, 3.20 };
            double[] phases = new double[ratios.Length];
            double[] omegas = new double[ratios.Length];
            for (int k = 0; k < ratios.Length; k++)
                omegas[k] = TwoPi * (f0 * ratios[k]) / SampleRate;

            double gain = 0.21 * bell.Vel;

            for (int i = 0; i < totalF; i++)
            {
                int idx = startF + i;
                if (idx < 0) continue;
                if (idx >= TotalFrames) break;

                double t = i / (double)SampleRate;
                double att = t < 0.008 ? (t / 0.008) : 1.0;
                double sum = 0.0;
                for (int k = 0; k < ratios.Length; k++)
                {
                    sum += Math.Sin(phases[k]) * amps[k] * Math.Exp(-t * decays[k]);
                    phases[k] += omegas[k];
                }

                double s = sum * att * gain;
                dryL[idx] += s * 0.52;
                dryR[idx] += s * 0.52;
                revL[idx] += s * 0.88;
                revR[idx] += s * 0.88;
            }
        }

        private static bool ApplyCathedralReverbAndMaster(double[] revL, double[] revR, double[] dryL, double[] dryR, CancellationToken ct)
        {
            int preDelay = (int)Math.Round(0.028 * SampleRate);
            double[] pdBufL = new double[preDelay];
            double[] pdBufR = new double[preDelay];
            int pdIdx = 0;

            int[] combLens = { 1356, 1422, 1491, 1557, 1617, 1713, 1801, 1907 };
            int[] apLens = { 556, 441, 341, 225 };
            const int spread = 29;
            DampedComb[] combsL = new DampedComb[8];
            DampedComb[] combsR = new DampedComb[8];
            for (int c = 0; c < 8; c++)
            {
                combsL[c] = new DampedComb(combLens[c], 0.855, 0.46);
                combsR[c] = new DampedComb(combLens[c] + spread, 0.855, 0.46);
            }
            Allpass[] apsL = new Allpass[4];
            Allpass[] apsR = new Allpass[4];
            for (int a = 0; a < 4; a++)
            {
                apsL[a] = new Allpass(apLens[a], 0.5);
                apsR[a] = new Allpass(apLens[a] + spread, 0.5);
            }

            double hpCoeff = Math.Exp((-TwoPi * 110.0) / SampleRate);
            double hpXL = 0.0, hpYL = 0.0, hpXR = 0.0, hpYR = 0.0;
            const double wetGain = 0.046;
            const double dcR = 0.9993;
            double dcXL = 0.0, dcYL = 0.0, dcXR = 0.0, dcYR = 0.0;
            const double drive = 1.18;
            double invTanh = 1.0 / Math.Tanh(drive);

            for (int i = 0; i < TotalFrames; i++)
            {
                if ((i & 4095) == 0 && ct.IsCancellationRequested) return false;
                double fL = revL[i] * 0.76 + revR[i] * 0.24;
                double fR = revR[i] * 0.76 + revL[i] * 0.24;
                double pdL = pdBufL[pdIdx];
                double pdR = pdBufR[pdIdx];
                pdBufL[pdIdx] = fL;
                pdBufR[pdIdx] = fR;
                if (++pdIdx >= preDelay) pdIdx = 0;

                double accL = 0.0, accR = 0.0;
                for (int c = 0; c < 8; c++)
                {
                    accL += combsL[c].Process(pdL);
                    accR += combsR[c].Process(pdR);
                }
                for (int a = 0; a < 4; a++)
                {
                    accL = apsL[a].Process(accL);
                    accR = apsR[a].Process(accR);
                }

                double wL = accL * wetGain;
                double wR = accR * wetGain;
                double hL = hpCoeff * (hpYL + wL - hpXL); hpXL = wL; hpYL = hL;
                double hR = hpCoeff * (hpYR + wR - hpXR); hpXR = wR; hpYR = hR;

                double l = dryL[i] + hL;
                double r = dryR[i] + hR;

                double yL = l - dcXL + dcR * dcYL; dcXL = l; dcYL = yL;
                double yR = r - dcXR + dcR * dcYR; dcXR = r; dcYR = yR;

                dryL[i] = Math.Tanh(yL * drive) * invTanh;
                dryR[i] = Math.Tanh(yR * drive) * invTanh;
            }
            return true;
        }

        private static void PolishSeam(double[] ch)
        {
            const int halfWin = 24;
            int n = ch.Length;
            if (n < halfWin * 4) return;
            double gap = ch[0] - ch[n - 1];
            double slopeIn = ch[n - 1] - ch[n - 2];
            double slopeOut = ch[1] - ch[0];
            double err = gap - 0.5 * (slopeIn + slopeOut);
            for (int k = 0; k < halfWin; k++)
            {
                double w = 0.5 * (1.0 + Math.Cos((Math.PI * (k + 0.5)) / halfWin));
                ch[n - 1 - k] += 0.5 * err * w;
                ch[k] -= 0.5 * err * w;
            }
        }
    }
}
