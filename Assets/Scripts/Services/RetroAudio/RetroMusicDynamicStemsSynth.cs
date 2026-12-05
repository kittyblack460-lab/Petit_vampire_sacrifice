using System;

namespace CrimsonCampus
{
    // Instruments acoustiques de musique de chambre audites en solfege strict (0 quintes/octaves paralleles,
    // 100% Sol mineur harmonique A4 = 440 Hz, resolutions F#->G / C->Bb / Eb->D):
    // - Violoncelle baroque (archet chaleureux)
    // - Cordes Pizzicato viennoises (temps 1-2-3 avec elan viennois)
    // - Flute traversiere baroque (reponses dans les soupirs du violon + contrechant aigu)
    // - Timbales d'orchestre classiques (valse 3/4, fondamentales/dominantes d'accord uniquement)
    public static partial class RetroMusicSynth
    {
        // =====================================================================
        // INSTRUMENT ADDITIONNEL 1 : VIOLONCELLE BAROQUE (ARCHET CHALEUREUX)
        // =====================================================================
        private static void RenderBaroqueCelloTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout, double level)
        {
            RetroMusicScore.ViolinNote[] notes = RetroMusicScore.BaroqueCello;
            PanGains(+0.16, out double gL, out double gR);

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

            int vibCycles = Math.Max(1, (int)Math.Round(76.0 * (RetroMusicScore.Bpm / layout.Bpm)));
            double vibOmega = (TwoPi * vibCycles) / loopFrames;
            var rng = new Mulberry32(7103);

            double phase = 0.0;
            double currentFreq = totalNotes > 0 ? timeline[0].Freq : 196.0;
            int noteIdx = 0;
            int activeIdx = -1;
            int noteAge = 0;
            double env = 0.0;
            double lp1 = 0.0, lp2 = 0.0;
            double rosinLp = 0.0;

            for (int i = 0; i < totalFrames; i++)
            {
                while (noteIdx < totalNotes && i >= timeline[noteIdx].StartFrame)
                {
                    TimelineNote next = timeline[noteIdx];
                    bool wasSilent = activeIdx < 0 || env < 0.01;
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
                    // Changement de note propre (~10 ms en legato, sans glissando artificiel)
                    double stepAlpha = act.Legato ? 0.0045 : 0.025;
                    currentFreq += (act.Freq - currentFreq) * stepAlpha;

                    double atkSamples = (act.Legato ? 0.048 : 0.072) * SR;
                    double tailFade = 0.036 * SR;
                    int remain = act.EndFrame - i;

                    double targetEnv = act.Vel;
                    if (noteLen > 0.55 * SR)
                        targetEnv *= 0.88 + 0.14 * Math.Sin(Math.PI * Math.Min(1.0, noteAge / (double)noteLen));
                    if (noteAge < atkSamples)
                    {
                        double u = noteAge / atkSamples;
                        targetEnv *= u * u * (3.0 - 2.0 * u);
                    }
                    if (remain < tailFade)
                        targetEnv *= Math.Max(0.0, remain / tailFade);

                    env += (targetEnv - env) * (targetEnv > env ? 0.0038 : 0.0032);
                    noteAge++;
                }
                else
                {
                    env *= 0.9978;
                    if (env < 1e-6)
                    {
                        env = 0.0;
                        lp1 *= 0.99;
                        lp2 *= 0.99;
                        continue;
                    }
                }

                double vibDelay = Math.Max(0.0, Math.Min(1.0, (noteAge - 0.16 * SR) / (0.18 * SR)));
                double instFreq = currentFreq * Math.Pow(2.0, vibDelay * (8.5 / 1200.0) * Math.Sin(vibOmega * i));
                double dt = instFreq / SR;

                // Timbre acoustique de violoncelle en bois (harmoniques 1..7 equilibrees + chaleur boisee)
                double p = TwoPi * phase;
                double s1 = Math.Sin(p);
                double s2 = Math.Sin(2.0 * p + 0.18);
                double s3 = Math.Sin(3.0 * p + 0.34);
                double s4 = Math.Sin(4.0 * p + 0.12);
                double s5 = Math.Sin(5.0 * p + 0.45);
                double s6 = Math.Sin(6.0 * p + 0.25);
                double s7 = Math.Sin(7.0 * p + 0.10);
                double raw = s1 * 0.46 + s2 * 0.27 + s3 * 0.16 + s4 * 0.095 + s5 * 0.055 + s6 * 0.032 + s7 * 0.018;

                // Legere attaque de colophane d'archet sur les 25 premieres ms
                if (noteAge < (int)(0.025 * SR))
                {
                    double u = noteAge / (0.025 * SR);
                    rosinLp += 0.16 * ((rng.Next01() * 2.0 - 1.0) - rosinLp);
                    raw += rosinLp * 0.08 * Math.Sin(Math.PI * u);
                }

                phase += dt;
                if (phase >= 1.0) phase -= 1.0;

                // Double filtre passe-bas doux pour une rondeur chaleureuse de caisse en bois (~1350 Hz)
                double alpha = 0.16 + 0.06 * env;
                lp1 += alpha * (raw - lp1);
                lp2 += (alpha * 0.85) * (lp1 - lp2);

                double output = lp2 * env * level;
                double l = output * gL;
                double r = output * gR;
                dryL[i] += l;
                dryR[i] += r;
                revInL[i] += l * 0.32;
                revInR[i] += r * 0.32;
            }
        }

        // =====================================================================
        // INSTRUMENT ADDITIONNEL 2 : CORDES PIZZICATO VIENNOISES (3/4 STRICT)
        // =====================================================================
        private static void RenderPizzicatoStringsTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout, double level)
        {
            for (int pass = 0; pass < RetroMusicScore.Passes; pass++)
            {
                double passStart = pass * layout.LoopSec;
                for (int bar = 0; bar < RetroMusicScore.NumBars; bar++)
                {
                    RetroMusicScore.PianoBar b = RetroMusicScore.PianoBars[bar];
                    double barStart = passStart + bar * layout.BarSec;
                    double dyn = b.Dyn;

                    // Temps 1 : contrebasse/violoncelle pizzicato sur la basse d'accord (octave superieure)
                    int bassMidi = b.Bass[b.Bass.Length - 1];
                    RenderPizzicatoNote(
                        dryL, dryR, revInL, revInR, layout.TotalFrames,
                        barStart, bassMidi, 0.88 * dyn * level, -0.18, 8200 + bar * 17);

                    // Temps 2 (avec anticipation viennoise exacte) : accord pizzicato d'altos/violons
                    for (int idx = 0; idx < b.Chord.Length; idx++)
                    {
                        double pan = -0.26 + (idx / (double)Math.Max(1, b.Chord.Length - 1)) * 0.54;
                        RenderPizzicatoNote(
                            dryL, dryR, revInL, revInR, layout.TotalFrames,
                            barStart + layout.BeatSec + layout.Beat2SwaySec + idx * 0.004,
                            b.Chord[idx] + 12,
                            0.52 * dyn * level,
                            pan,
                            8400 + bar * 31 + idx);
                    }

                    // Temps 3 : reponse pizzicato legere et aerienne (respecte la conduite Chord3 en mesure 8)
                    int[] chord3 = b.Chord3 ?? b.Chord;
                    for (int idx = 0; idx < chord3.Length; idx++)
                    {
                        double pan = -0.22 + (idx / (double)Math.Max(1, chord3.Length - 1)) * 0.48;
                        RenderPizzicatoNote(
                            dryL, dryR, revInL, revInR, layout.TotalFrames,
                            barStart + layout.BeatSec * 2.0 + 0.005 + idx * 0.003,
                            chord3[idx] + 12,
                            0.38 * dyn * level,
                            pan,
                            8600 + bar * 37 + idx);
                    }
                }
            }
        }

        private static void RenderPizzicatoNote(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR, int totalFrames,
            double startSec, int midi, double gain, double pan, int seed)
        {
            double f0 = MidiToFreq(midi);
            int startFrame = (int)Math.Round(startSec * SR);
            double durSec = midi < 50 ? 0.52 : 0.34;
            int totalLen = Math.Max(1, (int)Math.Round(durSec * SR));
            if (startFrame >= totalFrames || startFrame + totalLen <= 0) return;

            PanGains(pan, out double gL, out double gR);
            var rng = new Mulberry32(seed);

            const int numPartials = 6;
            double[] ph = new double[numPartials];
            double[] w = new double[numPartials];
            double[] amp = new double[numPartials];
            double[] env = new double[numPartials];
            double[] dec = new double[numPartials];
            int count = 0;
            double normSum = 0.0;
            double baseTau = midi < 50 ? 0.24 : 0.145;

            for (int n = 1; n <= numPartials; n++)
            {
                double fn = n * f0 * Math.Sqrt(1.0 + 0.00014 * n * n);
                if (fn >= SR * 0.40) break;
                double a = (n == 1 ? 1.15 : 1.0) / Math.Pow(n, 1.48);
                double tau = baseTau / Math.Pow(n, 0.88);
                ph[count] = rng.Next01() * 0.25;
                w[count] = (TwoPi * fn) / SR;
                amp[count] = a;
                env[count] = 1.0;
                dec[count] = Math.Exp(-1.0 / (tau * SR));
                normSum += a;
                count++;
            }

            double scale = gain / Math.Max(1.0, normSum * 0.55);
            int atkFrames = Math.Max(1, (int)Math.Round(0.0032 * SR));
            int pluckFrames = (int)Math.Round(0.008 * SR);
            double pluckLp = 0.0;

            for (int i = 0; i < totalLen; i++)
            {
                int idx = startFrame + i;
                if (idx < 0) continue;
                if (idx >= totalFrames) break;

                double sample = 0.0;
                for (int k = 0; k < count; k++)
                {
                    sample += Math.Sin(ph[k]) * amp[k] * env[k];
                    ph[k] += w[k];
                    env[k] *= dec[k];
                }

                if (i < pluckFrames)
                {
                    double u = i / (double)pluckFrames;
                    pluckLp += 0.28 * ((rng.Next01() * 2.0 - 1.0) - pluckLp);
                    sample += pluckLp * 0.14 * Math.Sin(Math.PI * u);
                }

                double atk = i < atkFrames ? (i / (double)atkFrames) : 1.0;
                double output = sample * atk * scale;
                double l = output * gL;
                double r = output * gR;
                dryL[idx] += l;
                dryR[idx] += r;
                revInL[idx] += l * 0.24;
                revInR[idx] += r * 0.24;

                if (count > 0 && env[0] < 1e-4) break;
            }
        }

        // =====================================================================
        // INSTRUMENT ADDITIONNEL 3 : FLUTE TRAVERSIERE BAROQUE (BOIS AERIEN)
        // =====================================================================
        private static void RenderBaroqueFluteTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout, double level)
        {
            RetroMusicScore.ViolinNote[] notes = RetroMusicScore.BaroqueFlute;
            PanGains(+0.32, out double gL, out double gR);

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

            int vibCycles = Math.Max(1, (int)Math.Round(80.0 * (RetroMusicScore.Bpm / layout.Bpm)));
            double vibOmega = (TwoPi * vibCycles) / loopFrames;
            var rng = new Mulberry32(9311);

            double phase = 0.0;
            double currentFreq = totalNotes > 0 ? timeline[0].Freq : 784.0;
            int noteIdx = 0;
            int activeIdx = -1;
            int noteAge = 0;
            double env = 0.0;
            double breathBp1 = 0.0, breathBp2 = 0.0;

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
                    double stepAlpha = act.Legato ? 0.0055 : 0.030;
                    currentFreq += (act.Freq - currentFreq) * stepAlpha;

                    double atkSamples = (act.Legato ? 0.036 : 0.058) * SR;
                    double tailFade = (act.Breath ? 0.048 : 0.028) * SR;
                    int remain = act.EndFrame - i;

                    double targetEnv = act.Vel;
                    if (noteLen > 0.45 * SR)
                        targetEnv *= 0.86 + 0.16 * Math.Sin(Math.PI * Math.Min(1.0, noteAge / (double)noteLen));
                    if (noteAge < atkSamples)
                    {
                        double u = noteAge / atkSamples;
                        targetEnv *= u * u * (3.0 - 2.0 * u);
                    }
                    if (remain < tailFade)
                        targetEnv *= Math.Max(0.0, remain / tailFade);

                    env += (targetEnv - env) * (targetEnv > env ? 0.0045 : 0.0038);
                    noteAge++;
                }
                else
                {
                    env *= 0.9970;
                    if (env < 1e-6)
                    {
                        env = 0.0;
                        continue;
                    }
                }

                double vibDelay = Math.Max(0.0, Math.Min(1.0, (noteAge - 0.14 * SR) / (0.16 * SR)));
                double vibLfo = Math.Sin(vibOmega * i);
                double instFreq = currentFreq * Math.Pow(2.0, vibDelay * (9.5 / 1200.0) * vibLfo);
                double dt = instFreq / SR;

                // Timbre pur de flute traversiere en bois (fondamentale douce + 2e/3e harmoniques)
                double p = TwoPi * phase;
                double tone = Math.Sin(p) * 0.78
                            + Math.Sin(2.0 * p + 0.15) * (0.17 + 0.04 * env)
                            + Math.Sin(3.0 * p + 0.30) * 0.04;

                // Souffle boise tres fin a l'attaque
                double white = rng.Next01() * 2.0 - 1.0;
                breathBp1 += 0.32 * (white - breathBp1);
                breathBp2 += 0.10 * (breathBp1 - breathBp2);
                double breathAmt = noteAge < (int)(0.032 * SR)
                    ? 0.055 * Math.Sin(Math.PI * (noteAge / (0.032 * SR)))
                    : 0.012;
                double raw = tone + (breathBp1 - breathBp2) * breathAmt;

                phase += dt;
                if (phase >= 1.0) phase -= 1.0;

                double trem = 1.0 + 0.04 * vibDelay * vibLfo;
                double output = raw * env * trem * level;
                double l = output * gL;
                double r = output * gR;
                dryL[i] += l;
                dryR[i] += r;
                revInL[i] += l * 0.42;
                revInR[i] += r * 0.42;
            }
        }

        // =====================================================================
        // INSTRUMENT ADDITIONNEL 4 : TIMBALES D'ORCHESTRE CLASSIQUES (3/4)
        // =====================================================================
        private static void RenderConcertTimpaniTrack(
            double[] dryL, double[] dryR, double[] revInL, double[] revInR,
            in RetroMusicScore.TempoLayout layout, double level)
        {
            int totalFrames = layout.TotalFrames;
            int totalLen = (int)Math.Round(0.75 * SR);
            double d1 = Math.Exp(-1.0 / (0.28 * SR));
            double d2 = Math.Exp(-1.0 / (0.13 * SR));
            double d3 = Math.Exp(-1.0 / (0.07 * SR));
            int atkFrames = Math.Max(1, (int)Math.Round(0.005 * SR));
            int malletFrames = (int)Math.Round(0.016 * SR);

            for (int pass = 0; pass < RetroMusicScore.Passes; pass++)
            {
                double passStart = pass * layout.LoopSec;
                for (int tIdx = 0; tIdx < RetroMusicScore.ConcertTimpani.Length; tIdx++)
                {
                    RetroMusicScore.ChimeNote hit = RetroMusicScore.ConcertTimpani[tIdx];
                    int startFrame = (int)Math.Round((passStart + hit.Beat * layout.BeatSec) * SR);
                    if (startFrame >= totalFrames) continue;

                    double f0 = MidiToFreq(hit.Midi);
                    PanGains(hit.Pan, out double gL, out double gR);
                    var rng = new Mulberry32(9700 + tIdx * 19);

                    double ph1 = 0.0, ph2 = 0.0, ph3 = 0.0;
                    double e1 = 1.0, e2 = 1.0, e3 = 1.0;
                    double malletLp = 0.0;
                    double bodyLp = 0.0;
                    double gain = level * hit.Vel;

                    for (int i = 0; i < totalLen; i++)
                    {
                        int idx = startFrame + i;
                        if (idx < 0) continue;
                        if (idx >= totalFrames) break;

                        // Tension acoustique tres naturelle de peau de timbale (+3.5% sur 18ms, zero effet bongo)
                        double t = i / (double)SR;
                        double freq = f0 * (1.0 + 0.035 * Math.Exp(-t * 55.0));
                        ph1 += (TwoPi * freq) / SR;
                        ph2 += (TwoPi * freq * 1.50) / SR; // harmonique de quinte classique des timbales accordees
                        ph3 += (TwoPi * freq * 2.00) / SR;

                        double raw = Math.Sin(ph1) * 0.78 * e1
                                   + Math.Sin(ph2) * 0.17 * e2
                                   + Math.Sin(ph3) * 0.06 * e3;

                        if (i < malletFrames)
                        {
                            double u = i / (double)malletFrames;
                            malletLp += 0.14 * ((rng.Next01() * 2.0 - 1.0) - malletLp);
                            raw += malletLp * 0.24 * Math.Sin(Math.PI * u) * Math.Exp(-u * 3.5);
                        }

                        // Filtrage chaud (~460 Hz) pour garder un grave propre sous le piano et le violoncelle
                        bodyLp += 0.065 * (raw - bodyLp);

                        double atk = i < atkFrames ? (i / (double)atkFrames) : 1.0;
                        double output = bodyLp * atk * gain;
                        double l = output * gL;
                        double r = output * gR;
                        dryL[idx] += l;
                        dryR[idx] += r;
                        revInL[idx] += l * 0.30;
                        revInR[idx] += r * 0.30;

                        e1 *= d1; e2 *= d2; e3 *= d3;
                        if (e1 < 1e-4) break;
                    }
                }
            }
        }
    }
}
