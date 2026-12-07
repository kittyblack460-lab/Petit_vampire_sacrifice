using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des SFX de transitions et habillages de super-pouvoirs:
    // - Invisibilite: sortie du voile ascendant + murmure spectral aere
    // - Temps ralenti: freinage temporel gothique (tape-stop / cloche) + relachement mecanique
    // - Gel glacial: craquement de tension pre-bris + brise polaire cristalline
    public static partial class RetroSuperPowerSfxSynth
    {
        // =====================================================================
        // INVISIBILITE: SORTIE DU VOILE & MURMURE SPECTRAL
        // =====================================================================

        public static AudioClip CreateInvisExitClip(string name = "invis_exit", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.62f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float shift = v == 0 ? 1.0f : 0.972f;
            var rng = new ProceduralDsp.DeterministicRng(8231 + v * 89);
            var breathSvf = new ProceduralDsp.StateVariableFilter();
            var veilSvf = new ProceduralDsp.StateVariableFilter();
            var subLp = new ProceduralDsp.OnePoleLowPass();
            var airHp = new ProceduralDsp.OnePoleHighPass();

            float subPhase = 0f;
            float veilPhaseA = 0f;
            float veilPhaseB = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // 1. Sub-bass ascendant (55 Hz -> 155 Hz), miroir inverse de invis_enter
                float subF = Mathf.Lerp(55f, 155f, Mathf.Pow(p, 0.85f)) * shift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AdsrEnv(t, duration * 0.92f, 0.024f, 0.14f, 0.54f, 0.24f);
                float subRaw = ProceduralDsp.Sine(subPhase) * 0.82f + ProceduralDsp.Triangle(subPhase * 0.5f) * 0.18f;
                float sub = subLp.Process(subRaw, 250f, sr) * subEnv * 0.58f;

                // 2. Souffle astral filtre qui s'ouvre de 300 Hz a 2600 Hz
                float noise = rng.NextSigned();
                float breathEnv = ProceduralDsp.AdsrEnv(t, duration * 0.96f, 0.035f, 0.16f, 0.52f, 0.26f);
                float breathFc = Mathf.Lerp(300f, 2600f, Mathf.Pow(p, 0.78f)) * shift;
                float breath = breathSvf.ProcessBandPass(noise, breathFc, 2.2f, sr) * breathEnv * 0.54f;

                float airReveal = Mathf.SmoothStep(0.28f, 0.88f, p);
                float airEnv = ProceduralDsp.AdsrEnv(t, duration, 0.08f, 0.15f, 0.45f, 0.28f);
                float air = airHp.Process(noise, 2600f, sr) * airEnv * airReveal * 0.18f;

                // 3. Voile harmonique qui se leve vers la clarte (D3 / A3)
                float lift = Mathf.Lerp(0.92f, 1.0f, p);
                veilPhaseA += ProceduralDsp.TwoPi * (146.83f * shift * lift) / sr;
                veilPhaseB += ProceduralDsp.TwoPi * (220.00f * shift * lift) / sr;
                float veilRaw = ProceduralDsp.GothicOrgan(veilPhaseA) * 0.52f + ProceduralDsp.Triangle(veilPhaseB) * 0.48f;
                float veilFc = Mathf.Lerp(320f, 1850f, Mathf.SmoothStep(0f, 1f, p));
                float veilEnv = ProceduralDsp.AdsrEnv(t, duration * 0.88f, 0.03f, 0.16f, 0.44f, 0.26f);
                float veil = veilSvf.ProcessLowPass(veilRaw, veilFc, 1.25f, sr) * veilEnv * 0.34f;

                data[i] = sub + breath + air + veil;
            }

            // 4. Bref arpege / accord opale clair de lune (A4 -> E5 -> A5 doux)
            float[] opalNotes = { 440.00f * shift, 659.25f * shift, 880.00f * shift };
            float[] opalStarts = v == 0
                ? new float[] { 0.11f, 0.185f, 0.265f }
                : new float[] { 0.10f, 0.175f, 0.250f };

            for (int k = 0; k < opalNotes.Length; k++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: opalStarts[k],
                    durationSec: 0.34f - k * 0.02f,
                    freq: opalNotes[k],
                    amp: 0.21f + k * 0.025f,
                    modRatio: 2.0f,
                    modIndex: 0.85f,
                    decayCurve: 2.3f,
                    sparkleNoise: 0.022f,
                    rngSeed: 8300 + v * 37 + k * 11);
            }

            ProceduralDsp.ApplyChorus(data, sr, 12f, 2.2f, 2.0f, 0.26f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.30f, 0.64f, 0.28f, 0.32f, 12f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.20f, 0.88f, 0.004f, 0.045f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        public static AudioClip CreateInvisWhisperClip(string name = "invis_whisper", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.72f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float shift = v == 0 ? 1.0f : 1.06f;
            var rng = new ProceduralDsp.DeterministicRng(8447 + v * 101);
            var formantLowSvf = new ProceduralDsp.StateVariableFilter();
            var formantHighSvf = new ProceduralDsp.StateVariableFilter();
            var airSvf = new ProceduralDsp.StateVariableFilter();

            float tonePhaseA = 0f;
            float tonePhaseB = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float noise = rng.NextSigned();

                // Enveloppe gonflee tres douce (zero transitoire agressif)
                float swell = ProceduralDsp.AdsrEnv(t, duration, 0.16f, 0.18f, 0.62f, 0.30f);

                // 1. Double bande passante formantielle douce (650 Hz & 1450 Hz) modulee lentement
                float f1 = (650f + 70f * Mathf.Sin(ProceduralDsp.TwoPi * 1.8f * t + v * 1.1f)) * shift;
                float f2 = (1450f + 130f * Mathf.Sin(ProceduralDsp.TwoPi * 2.3f * t + 0.7f)) * shift;
                float form1 = formantLowSvf.ProcessBandPass(noise, f1, 4.2f, sr) * 0.62f;
                float form2 = formantHighSvf.ProcessBandPass(noise, f2, 5.0f, sr) * 0.44f;
                float airy = airSvf.ProcessBandPass(noise, 2850f * shift, 2.6f, sr) * 0.14f;

                // 2. Harmonique sinusoidale flottante tres legere avec vibrato
                float vibrato = 1f + 0.011f * Mathf.Sin(ProceduralDsp.TwoPi * 4.8f * t);
                float drift = Mathf.Lerp(0.992f, 1.008f, Mathf.SmoothStep(0f, 1f, p));
                tonePhaseA += ProceduralDsp.TwoPi * (659.25f * shift * vibrato * drift) / sr;
                tonePhaseB += ProceduralDsp.TwoPi * (987.77f * shift * vibrato) / sr;
                float toneEnv = ProceduralDsp.AdsrEnv(t, duration, 0.20f, 0.18f, 0.56f, 0.32f);
                float floatTone = (ProceduralDsp.Sine(tonePhaseA) * 0.68f + ProceduralDsp.Sine(tonePhaseB) * 0.32f) * toneEnv * 0.16f;

                data[i] = (form1 + form2 + airy) * swell + floatTone;
            }

            ProceduralDsp.ApplyChorus(data, sr, 16f, 3.0f, 1.3f, 0.34f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.32f, 0.68f, 0.42f, 0.38f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.05f, 0.78f, 0.025f, 0.08f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // =====================================================================
        // TEMPS RALENTI: FREINAGE TEMPOREL & RELACHEMENT MECANIQUE
        // =====================================================================

        public static AudioClip CreateTimeEnterClip(string name = "time_enter", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.58f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];
            float[] bellBuf = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float shift = v == 0 ? 1.0f : 0.944f;
            var rng = new ProceduralDsp.DeterministicRng(6419 + v * 113);
            var warpSvf = new ProceduralDsp.StateVariableFilter();
            var gearSvf = new ProceduralDsp.StateVariableFilter();
            var bellLp = new ProceduralDsp.OnePoleLowPass();

            // 1. Cloche de beffroi grave etouffee (generee puis filtree passe-bas fermant)
            RetroToneSynth.AddCathedralBell(
                bellBuf, sr,
                startSec: 0.004f,
                durationSec: duration - 0.01f,
                fundamentalHz: 110.00f * shift,
                amp: 0.68f,
                rngSeed: 6490 + v * 29);

            // Cliquetis d'engrenage qui ralentit (espacement croissant)
            float[] gearClicks = v == 0
                ? new float[] { 0.014f, 0.052f, 0.112f, 0.205f, 0.340f }
                : new float[] { 0.016f, 0.058f, 0.124f, 0.222f, 0.362f };

            float subPhase = 0f;
            float warpPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float noise = rng.NextSigned();

                // 2. Glissando descendant profond de freinage temporel (tape-stop)
                float brakeCurve = Mathf.Pow(1f - p, 1.65f);
                float subF = (38f + 100f * brakeCurve) * shift;
                float warpF = (68f + 208f * brakeCurve) * shift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                warpPhase += ProceduralDsp.TwoPi * warpF / sr;

                float subEnv = ProceduralDsp.AdsrEnv(t, duration, 0.005f, 0.14f, 0.60f, 0.22f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.66f;

                float warpRaw = ProceduralDsp.WarmSaw(warpPhase) * 0.56f + ProceduralDsp.GothicOrgan(warpPhase * 0.5f) * 0.44f;
                float warpFc = Mathf.Lerp(2550f, 190f, Mathf.Pow(p, 0.72f));
                float warpEnv = ProceduralDsp.AdsrEnv(t, duration, 0.006f, 0.16f, 0.50f, 0.24f);
                float warp = warpSvf.ProcessLowPass(warpRaw, warpFc, 1.85f, sr) * warpEnv * 0.48f;

                // 3. Cloche de beffroi etouffee par fermeture progressive du passe-bas
                float bellCutoff = Mathf.Lerp(1380f, 310f, Mathf.SmoothStep(0f, 1f, p));
                float muffledBell = bellLp.Process(bellBuf[i], bellCutoff, sr) * 0.78f;

                // 4. Leger cliquetis d'engrenage mecanique qui decelere
                float gearSum = 0f;
                for (int c = 0; c < gearClicks.Length; c++)
                {
                    float dt = t - gearClicks[c];
                    if (dt >= 0f && dt < 0.022f)
                    {
                        float cEnv = ProceduralDsp.AttackDecayEnv(dt, 0.0005f, 0.020f, 3.0f);
                        float cFreq = Mathf.Lerp(3500f, 1350f, c / (float)(gearClicks.Length - 1)) * shift;
                        gearSum += gearSvf.ProcessBandPass(noise, cFreq, 3.8f, sr) * cEnv * (0.44f - c * 0.04f);
                    }
                }

                data[i] = sub + warp + muffledBell + gearSum;
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.34f, 0.70f, 0.56f, 0.34f, 14f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.32f, 0.90f, 0.002f, 0.05f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        public static AudioClip CreateTimeExitClip(string name = "time_exit", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.46f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float shift = v == 0 ? 1.0f : 1.045f;
            var rng = new ProceduralDsp.DeterministicRng(6653 + v * 97);
            var springSvf = new ProceduralDsp.StateVariableFilter();
            var latchSvf = new ProceduralDsp.StateVariableFilter();
            var sweepSvf = new ProceduralDsp.StateVariableFilter();

            float springPhase = 0f;
            float sweepPhase = 0f;
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float noise = rng.NextSigned();

                // 1. Claquement sec de ressort mecanique (transitoire initial + double cran)
                float snapEnv = ProceduralDsp.AttackDecayEnv(t, 0.0005f, 0.026f, 3.0f);
                float snapClick = springSvf.ProcessBandPass(noise, 4150f * shift, 3.6f, sr) * snapEnv * 0.82f;

                float springF = (980f + 720f * Mathf.Exp(-t * 95f)) * shift;
                springPhase += ProceduralDsp.TwoPi * springF / sr;
                float springEnv = ProceduralDsp.AttackDecayEnv(t, 0.0006f, 0.048f, 2.8f);
                float springTwang = ProceduralDsp.FmTone(springPhase, springPhase * 2.41f, 1.3f * Mathf.Exp(-t * 65f)) * springEnv * 0.38f;

                float latch = 0f;
                float dtLatch = t - 0.042f;
                if (dtLatch >= 0f && dtLatch < 0.022f)
                {
                    float lEnv = ProceduralDsp.AttackDecayEnv(dtLatch, 0.0005f, 0.020f, 3.0f);
                    latch = latchSvf.ProcessBandPass(noise, 2650f * shift, 4.2f, sr) * lEnv * 0.48f;
                }

                // 2. Balayage ascendant rapide qui relance le temps (0 -> 0.28s)
                float sweepP = Mathf.Clamp01(t / 0.28f);
                float accel = Mathf.Pow(sweepP, 1.35f);
                float sweepF = Mathf.Lerp(74f, 255f, accel) * shift;
                sweepPhase += ProceduralDsp.TwoPi * sweepF / sr;
                subPhase += ProceduralDsp.TwoPi * (sweepF * 0.5f) / sr;

                float sweepEnv = ProceduralDsp.AdsrEnv(t, 0.32f, 0.010f, 0.08f, 0.62f, 0.12f);
                float sweepRaw = ProceduralDsp.WarmSaw(sweepPhase) * 0.58f + ProceduralDsp.Triangle(sweepPhase * 2f) * 0.24f;
                float sweepFc = Mathf.Lerp(360f, 3400f, accel);
                float sweep = (sweepSvf.ProcessLowPass(sweepRaw, sweepFc, 1.65f, sr) + ProceduralDsp.Sine(subPhase) * 0.34f) * sweepEnv * 0.54f;

                data[i] = snapClick + springTwang + latch + sweep;
            }

            // 3. Bref tintement dore d'horloge relancee (A5 -> E6)
            RetroToneSynth.AddBellNote(
                data, sr,
                startSec: 0.135f,
                durationSec: 0.26f,
                freq: 880.00f * shift,
                amp: 0.28f,
                modRatio: 2.0f,
                modIndex: 1.15f,
                decayCurve: 2.6f,
                sparkleNoise: 0.035f,
                rngSeed: 6701 + v * 23);

            RetroToneSynth.AddBellNote(
                data, sr,
                startSec: 0.195f,
                durationSec: 0.24f,
                freq: 1318.51f * shift,
                amp: 0.24f,
                modRatio: 2.0f,
                modIndex: 1.05f,
                decayCurve: 2.8f,
                sparkleNoise: 0.030f,
                rngSeed: 6733 + v * 23);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.22f, 0.54f, 0.24f, 0.24f, 8f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.28f, 0.89f, 0.001f, 0.035f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // =====================================================================
        // GEL GLACIAL: CRAQUEMENT PRE-BRIS & BRISE POLAIRE CRISTALLINE
        // =====================================================================

        public static AudioClip CreateIceCrackClip(string name = "ice_crack", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.28f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float shift = v == 0 ? 1.0f : 1.055f;
            var rng = new ProceduralDsp.DeterministicRng(7411 + v * 127);
            var fracSvfA = new ProceduralDsp.StateVariableFilter();
            var fracSvfB = new ProceduralDsp.StateVariableFilter();
            var stressSvf = new ProceduralDsp.StateVariableFilter();

            // 1. 3 micro-fractures rapides passe-bande (1800-5200 Hz) sous tension
            float[] fracTimes = v == 0
                ? new float[] { 0.004f, 0.072f, 0.146f }
                : new float[] { 0.006f, 0.092f, 0.162f };
            float[] fracFreqs = { 2150f, 3480f, 4780f };
            float[] fracAmps = { 0.92f, 0.72f, 0.84f };

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float noise = rng.NextSigned();

                float crackSum = 0f;
                for (int f = 0; f < fracTimes.Length; f++)
                {
                    float dt = t - fracTimes[f];
                    if (dt >= 0f && dt < 0.042f)
                    {
                        float env = ProceduralDsp.AttackDecayEnv(dt, 0.0005f, 0.038f, 3.2f);
                        float fc = Mathf.Clamp(fracFreqs[f] * shift, 1800f, 5200f);
                        float body = fracSvfA.ProcessBandPass(noise, fc, 3.1f, sr);
                        float bite = fracSvfB.ProcessBandPass(noise, Mathf.Min(5200f, fc * 1.28f), 4.6f, sr);
                        crackSum += (body * 0.70f + bite * 0.42f) * env * fracAmps[f];
                    }
                }

                // Legere tension interne grave sur la premiere fissure
                float stressEnv = ProceduralDsp.AttackDecayEnv(t - fracTimes[0], 0.0008f, 0.045f, 2.8f);
                float stress = stressSvf.ProcessBandPass(noise, 940f * shift, 3.8f, sr) * stressEnv * 0.34f;

                data[i] = crackSum + stress;
            }

            // 2. 2 petits pings cristallins aigus annoncants le bris imminent
            AddIceShardPing(
                data, sr,
                startSec: v == 0 ? 0.022f : 0.028f,
                durationSec: 0.095f,
                freqHz: 3220f * shift,
                amp: 0.34f,
                seed: 7510 + v * 31);

            AddIceShardPing(
                data, sr,
                startSec: v == 0 ? 0.152f : 0.168f,
                durationSec: 0.105f,
                freqHz: 4420f * shift,
                amp: 0.30f,
                seed: 7547 + v * 31);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.14f, 0.48f, 0.16f, 0.18f, 6f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.30f, 0.88f, 0.0008f, 0.024f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        public static AudioClip CreateIceWindGustClip(string name = "ice_wind_gust", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.95f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float shift = v == 0 ? 1.0f : 0.955f;
            var rng = new ProceduralDsp.DeterministicRng(7907 + v * 139);
            var windSvf = new ProceduralDsp.StateVariableFilter();
            var frostSvf = new ProceduralDsp.StateVariableFilter();
            var airHp = new ProceduralDsp.OnePoleHighPass();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float noise = rng.NextSigned();

                // 1. Brise polaire passe-bande lentement modulee (900 -> 2400 -> 1300 Hz)
                float gustEnv = ProceduralDsp.AdsrEnv(t, duration, 0.22f, 0.22f, 0.58f, 0.38f);
                float windFc;
                if (p < 0.42f)
                {
                    float u = Mathf.SmoothStep(0f, 1f, p / 0.42f);
                    windFc = Mathf.Lerp(900f, 2400f, u);
                }
                else
                {
                    float u = Mathf.SmoothStep(0f, 1f, (p - 0.42f) / 0.58f);
                    windFc = Mathf.Lerp(2400f, 1300f, u);
                }
                windFc += 85f * Mathf.Sin(ProceduralDsp.TwoPi * 3.1f * t + v * 1.3f);

                float mainWind = windSvf.ProcessBandPass(noise, windFc * shift, 2.7f, sr) * 0.64f;
                float crispFrost = frostSvf.ProcessBandPass(noise, Mathf.Min(5400f, windFc * 1.65f * shift), 4.0f, sr) * 0.24f;
                float fineAir = airHp.Process(noise, 3400f, sr) * 0.12f;

                data[i] = (mainWind + crispFrost + fineAir) * gustEnv;
            }

            // 2. Tres fin scintillement de cloche glacee en fond
            float[] shimmerNotes = v == 0
                ? new float[] { 1760.00f, 2349.32f, 2637.02f }
                : new float[] { 1661.22f, 2217.46f, 2489.02f };
            float[] shimmerStarts = { 0.18f, 0.37f, 0.56f };

            for (int k = 0; k < shimmerNotes.Length; k++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: shimmerStarts[k],
                    durationSec: 0.34f,
                    freq: shimmerNotes[k],
                    amp: 0.085f - k * 0.010f,
                    modRatio: 2.756f,
                    modIndex: 1.35f,
                    decayCurve: 2.5f,
                    sparkleNoise: 0.015f,
                    rngSeed: 7960 + v * 41 + k * 13);
            }

            ProceduralDsp.ApplyChorus(data, sr, 9.5f, 1.9f, 2.6f, 0.24f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.34f, 0.62f, 0.18f, 0.30f, 12f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.08f, 0.80f, 0.03f, 0.09f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}
