using System;
using System.Threading;

namespace CrimsonCampus
{
    // Synthetiseur DSP procedural 100% thread-safe (sans appel UnityEngine) pour la bande-son V3:
    // Piano gothique romantique + Clavecin baroque 8'+4' + Violon PWM 8-bit + Celesta + Reverb de bal.
    // Rend 2 passes continues (30s), extrait la Passe 2 (15.000000s = 661,500 frames stereo) avec
    // micro-lissage de pente au raccord pour un bouclage sans clic.
    public static partial class RetroMusicSynth
    {
        private const int SR = RetroMusicScore.SampleRate;
        private const double TwoPi = Math.PI * 2.0;

        private struct Mulberry32
        {
            private uint _a;
            public Mulberry32(int seed) { _a = unchecked((uint)seed); }

            public double Next01()
            {
                _a = unchecked(_a + 0x6D2B79F5u);
                uint t = _a ^ (_a >> 15);
                t = unchecked(t * (1u | _a));
                t = unchecked((t + unchecked((t ^ (t >> 7)) * (61u | t))) ^ t);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        private sealed class DampedComb
        {
            private readonly double[] _buf;
            private readonly double _feedback;
            private readonly double _damp1;
            private readonly double _damp2;
            private int _idx;
            private double _filterStore;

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
                _filterStore = output * _damp2 + _filterStore * _damp1;
                _buf[_idx] = input + _filterStore * _feedback;
                if (++_idx >= _buf.Length) _idx = 0;
                return output;
            }
        }

        private sealed class AllpassDiffuser
        {
            private readonly double[] _buf;
            private readonly double _feedback;
            private int _idx;

            public AllpassDiffuser(int delaySamples, double feedback)
            {
                _buf = new double[delaySamples];
                _feedback = feedback;
            }

            public double Process(double input)
            {
                double bufOut = _buf[_idx];
                double output = -input + bufOut;
                _buf[_idx] = input + bufOut * _feedback;
                if (++_idx >= _buf.Length) _idx = 0;
                return output;
            }
        }

        private struct Biquad
        {
            public double B0, B1, B2, A1, A2, X1, X2, Y1, Y2;

            public static Biquad CreateShelf(bool isHigh, double freq, double gainDb)
            {
                double a = Math.Pow(10.0, gainDb / 40.0);
                double w0 = (TwoPi * freq) / SR;
                double cosW = Math.Cos(w0);
                double tsa = 2.0 * Math.Sqrt(a) * (Math.Sin(w0) * 0.5) * Math.Sqrt(2.0);
                double s = isHigh ? 1.0 : -1.0;

                double b0 = a * ((a + 1.0) + s * (a - 1.0) * cosW + tsa);
                double b1 = -2.0 * s * a * ((a - 1.0) + s * (a + 1.0) * cosW);
                double b2 = a * ((a + 1.0) + s * (a - 1.0) * cosW - tsa);
                double a0 = (a + 1.0) - s * (a - 1.0) * cosW + tsa;
                double a1 = 2.0 * s * ((a - 1.0) - s * (a + 1.0) * cosW);
                double a2 = (a + 1.0) - s * (a - 1.0) * cosW - tsa;

                return new Biquad
                {
                    B0 = b0 / a0, B1 = b1 / a0, B2 = b2 / a0,
                    A1 = a1 / a0, A2 = a2 / a0
                };
            }

            public double Process(double x)
            {
                double y = B0 * x + B1 * X1 + B2 * X2 - A1 * Y1 - A2 * Y2;
                X2 = X1; X1 = x; Y2 = Y1; Y1 = y;
                return y;
            }
        }

        private static double MidiToFreq(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);

        private static void PanGains(double pan, out double gL, out double gR)
        {
            double clamped = pan < -1.0 ? -1.0 : (pan > 1.0 ? 1.0 : pan);
            double angle = (clamped + 1.0) * 0.25 * Math.PI;
            gL = Math.Cos(angle);
            gR = Math.Sin(angle);
        }

        private static double PolyBlep(double t, double dt)
        {
            if (t < dt) { double x = t / dt; return x + x - x * x - 1.0; }
            if (t > 1.0 - dt) { double x = (t - 1.0) / dt; return x * x + x + x + 1.0; }
            return 0.0;
        }

        // Genere le tampon PCM stereo entrelace [L0, R0, L1, R1, ...] en Sol mineur harmonique (A4 = 440 Hz):
        // - arrangementTier 0 : 96 BPM (661,500 frames) — Reference V3 + Violoncelle baroque subtil
        // - arrangementTier 1 : 112 BPM (567,000 frames) — Reference V3 + Violoncelle + Cordes Pizzicato + Flute baroque
        // - arrangementTier 2 : 128 BPM (496,125 frames) — Ensemble de chambre complet + Timbales d'orchestre 3/4
        public static float[] SynthesizeV3WaltzPcm(int arrangementTier = 0, CancellationToken ct = default)
        {
            if (ct.IsCancellationRequested) return null;

            double bpm = RetroMusicScore.GetTierBpm(arrangementTier);
            RetroMusicScore.TempoLayout layout = new RetroMusicScore.TempoLayout(bpm);
            int totalFrames = layout.TotalFrames;
            int loopFrames = layout.LoopFrames;

            double[] dryL = new double[totalFrames];
            double[] dryR = new double[totalFrames];
            double[] revInL = new double[totalFrames];
            double[] revInR = new double[totalFrames];

            // 1. Ensemble de reference V3 (intact dans son solfege et sa justesse A4 = 440 Hz)
            RenderPianoTrack(dryL, dryR, revInL, revInR, in layout);
            if (ct.IsCancellationRequested) return null;
            RenderClavecinTrack(dryL, dryR, revInL, revInR, in layout);
            if (ct.IsCancellationRequested) return null;

            int leadVibCycles = Math.Max(1, (int)Math.Round(84.0 * (RetroMusicScore.Bpm / layout.Bpm)));
            int harmVibCycles = Math.Max(1, (int)Math.Round(78.0 * (RetroMusicScore.Bpm / layout.Bpm)));

            RenderChiptuneViolinTrack(
                dryL, dryR, revInL, revInR, in layout,
                RetroMusicScore.ViolinLead,
                pan: -0.22, level: 0.148, reverbSend: 0.34,
                pwmCyclesPerLoop: 3, vibCyclesPerLoop: leadVibCycles, vibCents: 12.0,
                cutoffBase: 2750.0, triBlend: 0.33);
            if (ct.IsCancellationRequested) return null;

            RenderChiptuneViolinTrack(
                dryL, dryR, revInL, revInR, in layout,
                RetroMusicScore.ViolinHarmony,
                pan: +0.26, level: 0.076, reverbSend: 0.36,
                pwmCyclesPerLoop: 2, vibCyclesPerLoop: harmVibCycles, vibCents: 10.0,
                cutoffBase: 2150.0, triBlend: 0.45);
            if (ct.IsCancellationRequested) return null;

            RenderChimeTrack(dryL, dryR, revInL, revInR, in layout);
            if (ct.IsCancellationRequested) return null;

            // 2. Instruments de chambre acoustiques audites (solfege strict, 0 paralleles, meme salle de bal)
            double celloLevel = arrangementTier == 0 ? 0.068 : (arrangementTier == 1 ? 0.112 : 0.132);
            RenderBaroqueCelloTrack(dryL, dryR, revInL, revInR, in layout, celloLevel);
            if (ct.IsCancellationRequested) return null;

            if (arrangementTier >= 1)
            {
                double pizzLevel = arrangementTier == 1 ? 0.125 : 0.165;
                double fluteLevel = arrangementTier == 1 ? 0.082 : 0.106;
                RenderPizzicatoStringsTrack(dryL, dryR, revInL, revInR, in layout, pizzLevel);
                if (ct.IsCancellationRequested) return null;
                RenderBaroqueFluteTrack(dryL, dryR, revInL, revInR, in layout, fluteLevel);
                if (ct.IsCancellationRequested) return null;
            }

            if (arrangementTier >= 2)
            {
                RenderConcertTimpaniTrack(dryL, dryR, revInL, revInR, in layout, 0.145);
                if (ct.IsCancellationRequested) return null;
            }

            // Reverb salle de bal + Bus master (EQ + M/S + DC block + soft tanh)
            if (!ApplyBallroomReverbAndMaster(revInL, revInR, dryL, dryR, totalFrames, ct))
                return null;

            // Extraction Passe 2 [loopFrames .. totalFrames), normalisation -1.00 dBFS + micro-lissage raccord
            double[] outL = new double[loopFrames];
            double[] outR = new double[loopFrames];
            double peak = 0.0;
            for (int i = 0; i < loopFrames; i++)
            {
                if ((i & 8191) == 0 && ct.IsCancellationRequested) return null;
                double l = dryL[loopFrames + i];
                double r = dryR[loopFrames + i];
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
                double normGain = Math.Pow(10.0, -1.0 / 20.0) / peak;
                for (int i = 0; i < loopFrames; i++)
                {
                    if ((i & 8191) == 0 && ct.IsCancellationRequested) return null;
                    outL[i] *= normGain;
                    outR[i] *= normGain;
                }
            }

            PolishLoopSeam(outL);
            PolishLoopSeam(outR);
            if (ct.IsCancellationRequested) return null;

            float[] interleaved = new float[loopFrames * 2];
            for (int i = 0, o = 0; i < loopFrames; i++, o += 2)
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

        private static void PolishLoopSeam(double[] ch)
        {
            const int halfWin = 24; // 0.54 ms micro-lissage de pente au raccord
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

        private static bool ApplyBallroomReverbAndMaster(double[] revInL, double[] revInR, double[] dryL, double[] dryR, int totalFrames, CancellationToken ct)
        {
            int preDelaySamples = (int)Math.Round(0.018 * SR);
            double[] preBufL = new double[preDelaySamples];
            double[] preBufR = new double[preDelaySamples];
            int preIdx = 0;

            int[] combLens = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
            int[] apLens = { 556, 441, 341, 225 };
            const int spread = 23;
            DampedComb[] combsL = new DampedComb[8];
            DampedComb[] combsR = new DampedComb[8];
            for (int c = 0; c < 8; c++)
            {
                combsL[c] = new DampedComb(combLens[c], 0.805, 0.40);
                combsR[c] = new DampedComb(combLens[c] + spread, 0.805, 0.40);
            }
            AllpassDiffuser[] apsL = new AllpassDiffuser[4];
            AllpassDiffuser[] apsR = new AllpassDiffuser[4];
            for (int a = 0; a < 4; a++)
            {
                apsL[a] = new AllpassDiffuser(apLens[a], 0.5);
                apsR[a] = new AllpassDiffuser(apLens[a] + spread, 0.5);
            }

            double hpCoeff = Math.Exp((-TwoPi * 150.0) / SR);
            double hpXL = 0.0, hpYL = 0.0, hpXR = 0.0, hpYR = 0.0;
            const double wetGain = 0.036;

            Biquad lowL = Biquad.CreateShelf(false, 115.0, 1.0);
            Biquad lowR = Biquad.CreateShelf(false, 115.0, 1.0);
            Biquad airL = Biquad.CreateShelf(true, 7200.0, 0.7);
            Biquad airR = Biquad.CreateShelf(true, 7200.0, 0.7);
            const double dcR = 0.9993;
            double dcXL = 0.0, dcYL = 0.0, dcXR = 0.0, dcYR = 0.0;
            const double drive = 1.24;
            double invTanhDrive = 1.0 / Math.Tanh(drive);

            for (int i = 0; i < totalFrames; i++)
            {
                if ((i & 4095) == 0 && ct.IsCancellationRequested) return false;
                double feedL = revInL[i] * 0.78 + revInR[i] * 0.22;
                double feedR = revInR[i] * 0.78 + revInL[i] * 0.22;
                double pdL = preBufL[preIdx];
                double pdR = preBufR[preIdx];
                preBufL[preIdx] = feedL;
                preBufR[preIdx] = feedR;
                if (++preIdx >= preDelaySamples) preIdx = 0;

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

                double rL = accL * wetGain;
                double rR = accR * wetGain;
                double fL = hpCoeff * (hpYL + rL - hpXL); hpXL = rL; hpYL = fL;
                double fR = hpCoeff * (hpYR + rR - hpXR); hpXR = rR; hpYR = fR;

                double l = airL.Process(lowL.Process(dryL[i] + fL));
                double r = airR.Process(lowR.Process(dryR[i] + fR));
                double mid = 0.5 * (l + r);
                double side = 0.5 * (l - r) * 1.08;
                l = mid + side;
                r = mid - side;

                double yL = l - dcXL + dcR * dcYL; dcXL = l; dcYL = yL;
                double yR = r - dcXR + dcR * dcYR; dcXR = r; dcYR = yR;

                dryL[i] = Math.Tanh(yL * drive) * invTanhDrive;
                dryR[i] = Math.Tanh(yR * drive) * invTanhDrive;
            }
            return true;
        }
    }
}
