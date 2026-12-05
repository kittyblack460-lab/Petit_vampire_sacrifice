using System;

namespace CrimsonCampus
{
    public static partial class RetroMusicSynth
    {
        private struct PianoPartial
        {
            public double S1, C1, SinW1, CosW1;
            public double S2, C2, SinW2, CosW2;
            public double Amp, DecayFast, DecaySlow, EnvFast, EnvSlow;
        }

        private struct ClavecinPartial
        {
            public double S, C, SinW, CosW;
            public double Amp, Decay, Env;
        }

        private static void RenderPianoTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout)
        {
            double tailScale = RetroMusicScore.Bpm / layout.Bpm;
            for (int pass = 0; pass < RetroMusicScore.Passes; pass++)
            {
                double passStart = pass * layout.LoopSec;
                for (int bar = 0; bar < RetroMusicScore.NumBars; bar++)
                {
                    RetroMusicScore.PianoBar b = RetroMusicScore.PianoBars[bar];
                    double barStart = passStart + bar * layout.BarSec;
                    double dyn = b.Dyn;

                    for (int idx = 0; idx < b.Bass.Length; idx++)
                    {
                        int midi = b.Bass[idx];
                        double subTrim = midi <= 31 ? 0.88 : 1.0;
                        double rollDelay = (b.RollTop > 0 ? idx * 0.013 : idx * 0.008) * tailScale;
                        double vel = Math.Min(0.95, (idx == 0 ? 0.82 : 0.69) * dyn * subTrim);
                        RenderPianoNote(
                            dryL, dryR, revInL, revInR, layout.TotalFrames,
                            barStart + rollDelay,
                            layout.BeatSec * (bar == 7 ? 2.18 : 2.30),
                            midi, vel, 0.36 * tailScale, 1000 + bar * 31 + idx, 0.20);
                    }

                    if (b.RollTop > 0)
                    {
                        RenderPianoNote(
                            dryL, dryR, revInL, revInR, layout.TotalFrames,
                            barStart + 0.028 * tailScale,
                            layout.BeatSec * 1.45,
                            b.RollTop, Math.Min(0.80, 0.44 * dyn), 0.34 * tailScale, 1500 + bar * 19, 0.24);
                    }

                    for (int idx = 0; idx < b.Chord.Length; idx++)
                    {
                        double topAccent = idx == b.Chord.Length - 1 ? 1.10 : 0.95;
                        RenderPianoNote(
                            dryL, dryR, revInL, revInR, layout.TotalFrames,
                            barStart + layout.BeatSec + layout.Beat2SwaySec + idx * 0.011 * tailScale,
                            layout.BeatSec * 0.84,
                            b.Chord[idx], Math.Min(0.94, 0.69 * dyn * topAccent), 0.34 * tailScale, 2000 + bar * 47 + idx, 0.25);
                    }

                    int[] chord3 = b.Chord3 ?? b.Chord;
                    for (int idx = 0; idx < chord3.Length; idx++)
                    {
                        double topAccent = idx == chord3.Length - 1 ? 1.06 : 0.92;
                        RenderPianoNote(
                            dryL, dryR, revInL, revInR, layout.TotalFrames,
                            barStart + layout.BeatSec * 2.0 + 0.008 * tailScale + idx * 0.007 * tailScale,
                            layout.BeatSec * 0.44,
                            chord3[idx], Math.Min(0.86, 0.50 * dyn * topAccent), 0.16 * tailScale, 3000 + bar * 53 + idx, 0.23);
                    }
                }
            }
        }

        private static void RenderPianoNote(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR, int totalFrames,
            double startSec, double durSec, int midi, double velocity, double sustainTail, int seed, double reverbSend)
        {
            double f0 = MidiToFreq(midi);
            int startFrame = (int)Math.Round(startSec * SR);
            int holdFrames = Math.Max(1, (int)Math.Round(durSec * SR));
            int releaseFrames = (int)Math.Round(sustainTail * SR);
            int totalLen = holdFrames + releaseFrames;
            if (startFrame >= totalFrames || startFrame + totalLen <= 0) return;

            var rng = new Mulberry32(seed);
            double pan = midi < 48
                ? Math.Max(-0.14, -0.04 - ((48 - midi) / 24.0) * 0.09)
                : Math.Max(-0.24, Math.Min(0.34, ((midi - 54) / 24.0) * 0.30));
            PanGains(pan, out double gL, out double gR);
            double panL = gL * 0.90 + gR * 0.10;
            double panR = gR * 0.90 + gL * 0.10;

            double inharmB = Math.Min(0.00072, 0.00009 * Math.Pow(f0 / 110.0, 0.65));
            int maxHarmonics = midi < 48 ? 14 : (midi < 66 ? 11 : 8);
            double brightExp = 1.62 - 0.52 * velocity;
            double pitchScale = Math.Pow(220.0 / Math.Max(45.0, f0), 0.36);

            PianoPartial[] partials = new PianoPartial[maxHarmonics];
            int count = 0;
            double normSum = 0.0;
            for (int n = 1; n <= maxHarmonics; n++)
            {
                double fn = n * f0 * Math.Sqrt(1.0 + inharmB * n * n);
                if (fn >= SR * 0.42) break;
                double strikeColor = 0.74 + 0.26 * Math.Abs(Math.Sin((Math.PI * n) / 7.2));
                double warmBoost = n == 1 ? 1.24 : (n == 2 ? 1.08 : 1.0);
                double amp = (warmBoost * strikeColor) / Math.Pow(n, brightExp);
                double tauFast = (0.42 * pitchScale) / Math.Pow(n, 0.92);
                double tauSlow = (2.55 * pitchScale) / Math.Pow(n, 1.22);
                double detuneHz = n * f0 * (0.00052 * (1.0 + 0.14 * (n % 3)));
                double w1 = (TwoPi * fn) / SR;
                double w2 = (TwoPi * (fn + detuneHz)) / SR;
                double p1 = rng.Next01() * 0.25;
                double p2 = rng.Next01() * 0.45 + 0.3;

                partials[count++] = new PianoPartial
                {
                    S1 = Math.Sin(p1), C1 = Math.Cos(p1), SinW1 = Math.Sin(w1), CosW1 = Math.Cos(w1),
                    S2 = Math.Sin(p2), C2 = Math.Cos(p2), SinW2 = Math.Sin(w2), CosW2 = Math.Cos(w2),
                    Amp = amp,
                    DecayFast = Math.Exp(-1.0 / (tauFast * SR)),
                    DecaySlow = Math.Exp(-1.0 / (tauSlow * SR)),
                    EnvFast = 0.58,
                    EnvSlow = 0.42
                };
                normSum += amp;
            }

            double gain = (0.35 * Math.Pow(velocity, 1.32)) / Math.Max(1.0, normSum * 0.50);
            int hammerFrames = (int)Math.Round(0.022 * SR);
            double thumpW = (TwoPi * (120.0 + Math.Min(165.0, f0 * 0.42))) / SR;
            double hammerLp = 0.0;
            double releaseEnv = 1.0;
            double lpAlpha = 0.14 + 0.18 * velocity;
            int attackFrames = Math.Max(1, (int)Math.Round((0.004 + 0.004 * (1.0 - velocity)) * SR));
            double relDecay = Math.Exp(-1.0 / (Math.Max(0.05, sustainTail * 0.28) * SR));

            for (int i = 0; i < totalLen; i++)
            {
                int idx = startFrame + i;
                if (idx < 0) continue;
                if (idx >= totalFrames) break;

                double sample = 0.0;
                for (int k = 0; k < count; k++)
                {
                    ref PianoPartial p = ref partials[k];
                    sample += (0.62 * p.S1 + 0.38 * p.S2) * p.Amp * (p.EnvFast + p.EnvSlow);
                    double ns1 = p.S1 * p.CosW1 + p.C1 * p.SinW1;
                    double nc1 = p.C1 * p.CosW1 - p.S1 * p.SinW1;
                    p.S1 = ns1; p.C1 = nc1;
                    double ns2 = p.S2 * p.CosW2 + p.C2 * p.SinW2;
                    double nc2 = p.C2 * p.CosW2 - p.S2 * p.SinW2;
                    p.S2 = ns2; p.C2 = nc2;
                    p.EnvFast *= p.DecayFast;
                    p.EnvSlow *= p.DecaySlow;
                }

                if (i < hammerFrames)
                {
                    double u = i / (double)hammerFrames;
                    double feltEnv = Math.Sin(Math.PI * u) * Math.Exp(-u * 4.5);
                    hammerLp += lpAlpha * ((rng.Next01() * 2.0 - 1.0) - hammerLp);
                    double thump = Math.Sin(i * thumpW) * Math.Exp(-u * 5.8);
                    sample += (hammerLp * 0.19 + thump * 0.16) * feltEnv * (0.45 + 0.55 * velocity);
                }

                double env = i < attackFrames ? (i / (double)attackFrames) : 1.0;
                if (i >= holdFrames)
                {
                    releaseEnv *= relDecay;
                    env *= releaseEnv;
                    if (releaseEnv < 1e-5) break;
                }

                double output = sample * gain * env;
                double l = output * panL;
                double r = output * panR;
                dryL[idx] += l;
                dryR[idx] += r;
                revInL[idx] += l * reverbSend;
                revInR[idx] += r * reverbSend;
            }
        }

        private static void RenderClavecinTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout)
        {
            for (int pass = 0; pass < RetroMusicScore.Passes; pass++)
            {
                double passStart = pass * layout.LoopSec;
                for (int idx = 0; idx < RetroMusicScore.ClavecinNotes.Length; idx++)
                {
                    RetroMusicScore.ClavecinNote c = RetroMusicScore.ClavecinNotes[idx];
                    RenderClavecinNote(
                        dryL, dryR, revInL, revInR, layout.TotalFrames,
                        passStart + c.Beat * layout.BeatSec,
                        c.Dur * layout.BeatSec,
                        c.Midi, c.Vel, 5000 + idx * 17, 0.22);
                }
            }
        }

        private static void RenderClavecinNote(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR, int totalFrames,
            double startSec, double durSec, int midi, double velocity, int seed, double reverbSend)
        {
            double f0 = MidiToFreq(midi);
            int startFrame = (int)Math.Round(startSec * SR);
            int holdFrames = Math.Max(1, (int)Math.Round(durSec * SR));
            int releaseFrames = (int)Math.Round(0.105 * SR);
            int totalLen = holdFrames + releaseFrames;
            if (startFrame >= totalFrames || startFrame + totalLen <= 0) return;

            var rng = new Mulberry32(seed);
            double pan = Math.Max(0.12, Math.Min(0.54, 0.32 + ((midi - 72) / 36.0) * 0.18));
            PanGains(pan, out double gL, out double gR);

            ClavecinPartial[] partials = new ClavecinPartial[23];
            int count = 0;
            double normSum = 0.0;
            double f0Scale = Math.Pow(440.0 / Math.Max(110.0, f0), 0.35);

            for (int n = 1; n <= 16; n++)
            {
                double fn = n * f0 * Math.Sqrt(1.0 + 0.00018 * n * n);
                if (fn >= SR * 0.42) break;
                double comb = Math.Abs(Math.Sin(Math.PI * n * 0.138));
                double amp = (0.38 + 0.62 * comb) / Math.Pow(n, 0.84);
                double tau = (0.98 * f0Scale) / Math.Pow(n, 0.76);
                double w = (TwoPi * fn) / SR;
                double ph = rng.Next01() * 0.2;
                partials[count++] = new ClavecinPartial
                {
                    S = Math.Sin(ph), C = Math.Cos(ph), SinW = Math.Sin(w), CosW = Math.Cos(w),
                    Amp = amp, Decay = Math.Exp(-1.0 / (tau * SR)), Env = 1.0
                };
                normSum += amp;
            }

            double f4 = f0 * 2.0007;
            for (int n = 1; n <= 7; n++)
            {
                double fn = n * f4;
                if (fn >= SR * 0.42) break;
                double comb = Math.Abs(Math.Sin(Math.PI * n * 0.17));
                double amp = 0.24 * (0.42 + 0.58 * comb) / Math.Pow(n, 0.90);
                double w = (TwoPi * fn) / SR;
                double ph = rng.Next01() * 0.3 + 0.1;
                partials[count++] = new ClavecinPartial
                {
                    S = Math.Sin(ph), C = Math.Cos(ph), SinW = Math.Sin(w), CosW = Math.Cos(w),
                    Amp = amp, Decay = Math.Exp(-1.0 / ((0.52 / Math.Pow(n, 0.85)) * SR)), Env = 1.0
                };
                normSum += amp;
            }

            double gain = (0.215 * (0.68 + 0.32 * velocity)) / Math.Max(1.0, normSum * 0.36);
            int quillFrames = (int)Math.Round(0.0055 * SR);
            int jackFrames = (int)Math.Round(0.0045 * SR);
            int attackFrames = Math.Max(1, (int)Math.Round(0.0016 * SR));
            double relDecay = Math.Exp(-1.0 / (0.022 * SR));
            double hpCoeff = Math.Exp((-TwoPi * 210.0) / SR);
            double qBp1 = 0.0, qBp2 = 0.0, hpPrevX = 0.0, hpPrevY = 0.0, lpStore = 0.0, releaseEnv = 1.0;

            for (int i = 0; i < totalLen; i++)
            {
                int idx = startFrame + i;
                if (idx < 0) continue;
                if (idx >= totalFrames) break;

                double sample = 0.0;
                for (int k = 0; k < count; k++)
                {
                    ref ClavecinPartial p = ref partials[k];
                    sample += p.S * p.Amp * p.Env;
                    double ns = p.S * p.CosW + p.C * p.SinW;
                    double nc = p.C * p.CosW - p.S * p.SinW;
                    p.S = ns; p.C = nc;
                    p.Env *= p.Decay;
                }

                if (i < quillFrames)
                {
                    double u = i / (double)quillFrames;
                    qBp1 += 0.42 * ((rng.Next01() * 2.0 - 1.0) - qBp1);
                    qBp2 += 0.12 * (qBp1 - qBp2);
                    sample += (qBp1 - qBp2) * 0.72 * Math.Sin(Math.PI * u) * Math.Exp(-u * 3.2);
                }

                double env = i < attackFrames ? (i / (double)attackFrames) : 1.0;
                if (i >= holdFrames)
                {
                    releaseEnv *= relDecay;
                    env *= releaseEnv;
                    int ji = i - holdFrames;
                    if (ji < jackFrames)
                        sample += (rng.Next01() * 2.0 - 1.0) * Math.Sin((Math.PI * ji) / jackFrames) * 0.032;
                    if (releaseEnv < 1e-5 && ji >= jackFrames) break;
                }

                double raw = sample * gain * env;
                double hp = hpCoeff * (hpPrevY + raw - hpPrevX);
                hpPrevX = raw;
                hpPrevY = hp;
                lpStore += 0.64 * (hp - lpStore);

                double l = lpStore * gL;
                double r = lpStore * gR;
                dryL[idx] += l;
                dryR[idx] += r;
                revInL[idx] += l * reverbSend;
                revInR[idx] += r * reverbSend;
            }
        }

        private readonly struct TimelineNote
        {
            public readonly int StartFrame, EndFrame;
            public readonly double Freq, Vel;
            public readonly bool Legato, Breath, Grace;

            public TimelineNote(int s, int e, double f, double v, bool leg, bool br, bool gr)
            {
                StartFrame = s; EndFrame = e; Freq = f; Vel = v; Legato = leg; Breath = br; Grace = gr;
            }
        }

        private static void RenderChiptuneViolinTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout,
            RetroMusicScore.ViolinNote[] notes,
            double pan, double level, double reverbSend,
            int pwmCyclesPerLoop, int vibCyclesPerLoop, double vibCents,
            double cutoffBase, double triBlend)
        {
            PanGains(pan, out double gL, out double gR);
            int totalFrames = layout.TotalFrames;
            int loopFrames = layout.LoopFrames;
            int totalNotes = notes.Length * RetroMusicScore.Passes;
            TimelineNote[] timeline = new TimelineNote[totalNotes];
            int tIdx = 0;
            for (int pass = 0; pass < RetroMusicScore.Passes; pass++)
            {
                double beatOffset = pass * RetroMusicScore.LoopBeats;
                for (int j = 0; j < notes.Length; j++)
                {
                    RetroMusicScore.ViolinNote n = notes[j];
                    timeline[tIdx++] = new TimelineNote(
                        (int)Math.Round((n.Beat + beatOffset) * layout.BeatSec * SR),
                        (int)Math.Round((n.Beat + n.Dur + beatOffset) * layout.BeatSec * SR),
                        MidiToFreq(n.Midi), n.Vel, n.Legato, n.Breath, n.Grace);
                }
            }

            double phase = 0.0;
            double currentFreq = totalNotes > 0 ? timeline[0].Freq : 440.0;
            int noteIdx = 0;
            int activeIdx = -1;
            int noteAge = 0;
            double env = 0.0, svfLow = 0.0, svfBand = 0.0;
            double pwmOmega = (TwoPi * pwmCyclesPerLoop) / loopFrames;
            double vibOmega = (TwoPi * vibCyclesPerLoop) / loopFrames;

            for (int i = 0; i < totalFrames; i++)
            {
                while (noteIdx < totalNotes && i >= timeline[noteIdx].StartFrame)
                {
                    TimelineNote next = timeline[noteIdx];
                    bool wasSilent = activeIdx < 0 || env < 0.008;
                    if (wasSilent || !next.Legato)
                    {
                        currentFreq = next.Freq;
                        if (wasSilent) phase = 0.0;
                    }
                    activeIdx = noteIdx;
                    noteAge = 0;
                    noteIdx++;
                }

                bool inNote = activeIdx >= 0 && i < timeline[activeIdx].EndFrame;
                if (inNote)
                {
                    TimelineNote act = timeline[activeIdx];
                    int noteLen = Math.Max(1, act.EndFrame - act.StartFrame);
                    double glideAlpha = act.Grace ? 0.008 : (act.Legato ? 0.0020 : 0.016);
                    currentFreq += (act.Freq - currentFreq) * glideAlpha;

                    double atkSamples = (act.Grace ? 0.018 : (act.Legato ? 0.032 : 0.068)) * SR;
                    double tailFade = (act.Breath ? 0.045 : 0.022) * SR;
                    int remain = act.EndFrame - i;

                    double targetEnv = act.Vel;
                    if (noteLen > 0.65 * SR)
                        targetEnv *= 0.86 + 0.18 * Math.Sin(Math.PI * Math.Min(1.0, noteAge / (double)noteLen));
                    if (noteAge < atkSamples)
                    {
                        double u = noteAge / atkSamples;
                        targetEnv *= u * u * (3.0 - 2.0 * u);
                    }
                    if (remain < tailFade)
                        targetEnv *= Math.Max(0.0, remain / tailFade);

                    env += (targetEnv - env) * (targetEnv > env ? 0.0048 : 0.0040);
                    noteAge++;
                }
                else
                {
                    env *= 0.9972;
                    if (env < 1e-6)
                    {
                        env = 0.0;
                        svfLow *= 0.99;
                        svfBand *= 0.99;
                        continue;
                    }
                }

                double vibDelay = Math.Max(0.0, Math.Min(1.0, (noteAge - 0.12 * SR) / (0.17 * SR)));
                double instFreq = currentFreq * Math.Pow(2.0, vibDelay * (vibCents / 1200.0) * Math.Sin(vibOmega * i));
                double duty = 0.34 + 0.13 * Math.Sin(pwmOmega * i + 0.4);
                double dt = instFreq / SR;

                double pulse = phase < duty ? 1.0 : -1.0;
                pulse += PolyBlep(phase, dt);
                double shifted = phase - duty;
                if (shifted < 0.0) shifted += 1.0;
                pulse -= PolyBlep(shifted, dt);
                pulse -= 2.0 * duty - 1.0;

                double tri8 = Math.Round((4.0 * Math.Abs(phase - 0.5) - 1.0) * 15.0) / 15.0;
                double rawOsc = pulse * (1.0 - triBlend) + tri8 * triBlend;

                phase += dt;
                if (phase >= 1.0) phase -= 1.0;

                double cutoff = Math.Min(SR * 0.34, cutoffBase + env * 1150.0);
                double f = 2.0 * Math.Sin((Math.PI * cutoff) / SR);
                double high = rawOsc - svfLow - 0.85 * svfBand;
                svfBand += f * high;
                svfLow += f * svfBand;

                double output = svfLow * env * level;
                double l = output * gL;
                double r = output * gR;
                dryL[i] += l;
                dryR[i] += r;
                revInL[i] += l * reverbSend;
                revInR[i] += r * reverbSend;
            }
        }

        private static void RenderChimeTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout)
        {
            int totalFrames = layout.TotalFrames;
            int totalLen = (int)Math.Round(1.60 * SR);
            double d1 = Math.Exp(-1.0 / (0.50 * SR));
            double d2 = Math.Exp(-1.0 / (0.25 * SR));
            double d3 = Math.Exp(-1.0 / (0.14 * SR));
            int atkFrames = Math.Max(1, (int)Math.Round(0.004 * SR));

            for (int pass = 0; pass < RetroMusicScore.Passes; pass++)
            {
                double passStart = pass * layout.LoopSec;
                for (int cIdx = 0; cIdx < RetroMusicScore.ChimeNotes.Length; cIdx++)
                {
                    RetroMusicScore.ChimeNote c = RetroMusicScore.ChimeNotes[cIdx];
                    double f0 = MidiToFreq(c.Midi);
                    int startFrame = (int)Math.Round((passStart + c.Beat * layout.BeatSec) * SR);
                    if (startFrame >= totalFrames) continue;

                    PanGains(c.Pan, out double gL, out double gR);
                    double dt = f0 / SR;
                    double w2 = (TwoPi * f0 * 2.0) / SR;
                    double w3 = (TwoPi * f0 * 3.004) / SR;
                    double ph = 0.0, ph2 = 0.0, ph3 = 0.0;
                    double e1 = 1.0, e2 = 1.0, e3 = 1.0;
                    double gain = 0.155 * c.Vel;

                    for (int i = 0; i < totalLen; i++)
                    {
                        int idx = startFrame + i;
                        if (idx >= totalFrames) break;
                        double triNes = Math.Round((4.0 * Math.Abs(ph - 0.5) - 1.0) * 7.5) / 7.5;
                        double bell = Math.Sin(ph2) * 0.24 * e2 + Math.Sin(ph3) * 0.14 * e3;
                        double atk = i < atkFrames ? (i / (double)atkFrames) : 1.0;
                        double output = (triNes * 0.72 * e1 + bell) * atk * gain;
                        double l = output * gL;
                        double r = output * gR;
                        dryL[idx] += l;
                        dryR[idx] += r;
                        revInL[idx] += l * 0.42;
                        revInR[idx] += r * 0.42;

                        ph += dt; if (ph >= 1.0) ph -= 1.0;
                        ph2 += w2; ph3 += w3;
                        e1 *= d1; e2 *= d2; e3 *= d3;
                        if (e1 < 1e-5) break;
                    }
                }
            }
        }
    }
}
