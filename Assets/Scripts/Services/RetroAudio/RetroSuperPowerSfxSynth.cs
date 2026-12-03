using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des SFX de super-pouvoirs:
    // - Temps ralenti: tic-tac d'horloge gothique (bois + mecanisme metallique + resonance de pendule)
    // - Gel glacial: souffle de givre + claquement cristallin + craquement grave / eclatement de glacons en cascade
    // - Invisibilite: voile grave descendant (sub-bass sombre + souffle spectral sourd)
    public static class RetroSuperPowerSfxSynth
    {
        // =====================================================================
        // TEMPS RALENTI: HORLOGE GOTHIQUE (TIC / TAC)
        // =====================================================================

        public static AudioClip CreateClockTickClip(string name = "clock_tick")
        {
            return CreateClockPulseClip(name, isTick: true);
        }

        public static AudioClip CreateClockTockClip(string name = "clock_tock")
        {
            return CreateClockPulseClip(name, isTick: false);
        }

        private static AudioClip CreateClockPulseClip(string name, bool isTick)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = isTick ? 0.165f : 0.180f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(isTick ? 6101 : 6199);
            var clickHiSvf = new ProceduralDsp.StateVariableFilter();
            var clickMidSvf = new ProceduralDsp.StateVariableFilter();
            var woodSvf = new ProceduralDsp.StateVariableFilter();

            // Contraste net entre "tic" (plus sec et brillant) et "tac" (plus grave et boise)
            float woodStartHz = isTick ? 1280f : 930f;
            float woodEndHz = isTick ? 840f : 590f;
            float woodFormantHz = isTick ? 1090f : 770f;
            float metalHz = isTick ? 2380f : 1810f;
            float clickBandA = isTick ? 4050f : 2900f;
            float clickBandB = isTick ? 5700f : 4350f;
            float cavityHz = isTick ? 248f : 196f;

            float woodPhase = 0f;
            float metalCarrier = 0f;
            float metalMod = 0f;
            float cavPhase1 = 0f;
            float cavPhase2 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // 1. Claquement sec de l'echappement metallique (transitoire 12 ms)
                float noise = rng.NextSigned();
                float clickEnv = ProceduralDsp.AttackDecayEnv(t, 0.0006f, 0.014f, 2.8f);
                float clickA = clickHiSvf.ProcessBandPass(noise, clickBandA, 4.4f, sr);
                float clickB = clickMidSvf.ProcessBandPass(noise, clickBandB, 3.6f, sr);
                float mechClick = (clickA * 0.72f + clickB * 0.45f) * clickEnv * 0.95f;

                // 2. Corps boise d'horloge de grand-pere (acajou/ebene)
                float woodF = woodEndHz + (woodStartHz - woodEndHz) * Mathf.Exp(-t * 145f);
                woodPhase += ProceduralDsp.TwoPi * woodF / sr;
                float woodEnv = ProceduralDsp.AttackDecayEnv(t, 0.0008f, isTick ? 0.032f : 0.038f, 2.5f);
                float woodCore = (ProceduralDsp.Sine(woodPhase) * 0.68f + ProceduralDsp.Triangle(woodPhase * 1.5f) * 0.32f) * woodEnv;
                float woodKnock = woodSvf.ProcessBandPass(noise, woodFormantHz, 5.2f, sr)
                                * ProceduralDsp.AttackDecayEnv(t, 0.0008f, 0.022f, 2.6f) * 0.52f;

                // 3. Tintement bref de roue dentee metallique (FM courte)
                metalCarrier += ProceduralDsp.TwoPi * metalHz / sr;
                metalMod += ProceduralDsp.TwoPi * (metalHz * 2.76f) / sr;
                float metalEnv = ProceduralDsp.AttackDecayEnv(t, 0.0007f, 0.034f, 3.2f);
                float metalPing = ProceduralDsp.FmTone(metalCarrier, metalMod, 1.45f * Mathf.Exp(-t * 75f)) * metalEnv * 0.32f;

                // 4. Subtile resonance creuse de la caisse et du balancier gothique
                cavPhase1 += ProceduralDsp.TwoPi * cavityHz / sr;
                cavPhase2 += ProceduralDsp.TwoPi * (cavityHz * 1.498f) / sr;
                float cavEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, duration * 0.92f, 2.7f);
                float cavity = (ProceduralDsp.Sine(cavPhase1) * 0.65f + ProceduralDsp.Sine(cavPhase2) * 0.35f) * cavEnv * 0.16f;

                data[i] = mechClick + woodCore * 0.68f + woodKnock + metalPing + cavity;
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.28f, 0.88f, 0.0008f, 0.016f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // =====================================================================
        // GEL GLACIAL: CONGELATION & ECLATEMENT DE GLACE
        // =====================================================================

        public static AudioClip CreateIceFreezeClip(string name = "ice_freeze", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.78f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float pitchShift = v == 0 ? 1.0f : 0.944f; // legere variation d'un demi-ton
            var rng = new ProceduralDsp.DeterministicRng(7211 + v * 97);
            var windSvf = new ProceduralDsp.StateVariableFilter();
            var airHp = new ProceduralDsp.OnePoleHighPass();
            var crackSvf = new ProceduralDsp.StateVariableFilter();
            var snapSvf = new ProceduralDsp.StateVariableFilter();

            float subPhase = 0f;
            float frostPhaseA = 0f;
            float frostPhaseB = 0f;

            // Instants des craquements graves d'emprisonnement dans la glace
            float[] crackTimes = v == 0
                ? new float[] { 0.018f, 0.085f, 0.175f, 0.285f }
                : new float[] { 0.015f, 0.098f, 0.190f, 0.305f };

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float n = rng.NextSigned();

                // 1. Souffle glacial balaye (rafale d'air gele qui monte puis se fige)
                float windEnv = ProceduralDsp.AdsrEnv(t, 0.64f, 0.025f, 0.16f, 0.42f, 0.32f);
                float windFc = p < 0.30f
                    ? Mathf.Lerp(720f, 4100f, p / 0.30f)
                    : Mathf.Lerp(4100f, 2100f, (p - 0.30f) / 0.70f);
                float windBand = windSvf.ProcessBandPass(n, windFc * pitchShift, 2.3f, sr);
                float frostAir = airHp.Process(n, 3600f, sr) * ProceduralDsp.AttackDecayEnv(t, 0.012f, 0.48f, 2.1f) * 0.24f;
                float wind = (windBand * 0.62f + frostAir) * windEnv;

                // 2. Impact et craquement grave d'emprisonnement
                float subF = (46f + 86f * Mathf.Exp(-t * 11f)) * pitchShift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.36f, 2.0f);
                float subLock = ProceduralDsp.Sine(subPhase) * subEnv * 0.56f;

                float crackSum = 0f;
                for (int c = 0; c < crackTimes.Length; c++)
                {
                    float dt = t - crackTimes[c];
                    if (dt >= 0f && dt < 0.065f)
                    {
                        float cEnv = ProceduralDsp.AttackDecayEnv(dt, 0.0012f, 0.062f, 2.9f);
                        float cFreq = (480f + c * 290f) * pitchShift;
                        crackSum += crackSvf.ProcessBandPass(n, cFreq, 3.0f, sr) * cEnv * (0.58f - c * 0.08f);
                    }
                }

                // 3. Claquement cristallin sec a l'instant du gel
                float snapEnv = ProceduralDsp.AttackDecayEnv(t, 0.0008f, 0.055f, 3.0f);
                float snap = snapSvf.ProcessBandPass(n, 5200f * pitchShift, 4.8f, sr) * snapEnv * 0.52f;

                // 4. Nappe fine d'harmoniques glacees (battement froid tres pur)
                frostPhaseA += ProceduralDsp.TwoPi * (1174.66f * pitchShift) / sr;
                frostPhaseB += ProceduralDsp.TwoPi * (1765.50f * pitchShift) / sr;
                float frostEnv = ProceduralDsp.AdsrEnv(t, duration, 0.018f, 0.14f, 0.36f, 0.40f);
                float frostPad = (ProceduralDsp.Sine(frostPhaseA) * 0.55f + ProceduralDsp.Sine(frostPhaseB) * 0.45f) * frostEnv * 0.22f;

                data[i] = wind + subLock + crackSum + snap + frostPad;
            }

            // 5. Eclats cristallins et cloche froide en cascade (notes glacees aigues)
            float[] crystalNotes = v == 0
                ? new float[] { 1174.66f, 1760.00f, 2637.02f, 2093.00f, 3135.96f }
                : new float[] { 1108.73f, 1661.22f, 2489.02f, 1975.53f, 2959.96f };
            float[] crystalStarts = { 0.006f, 0.032f, 0.064f, 0.105f, 0.150f };

            for (int k = 0; k < crystalNotes.Length; k++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: crystalStarts[k],
                    durationSec: 0.44f - k * 0.035f,
                    freq: crystalNotes[k],
                    amp: 0.30f - k * 0.025f,
                    modRatio: 2.756f,
                    modIndex: 2.1f,
                    decayCurve: 2.6f,
                    sparkleNoise: 0.055f,
                    rngSeed: 7300 + v * 31 + k * 7);
            }

            ProceduralDsp.ApplyChorus(data, sr, 7.5f, 1.6f, 3.8f, 0.22f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.34f, 0.62f, 0.20f, 0.30f, 10f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.32f, 0.90f, 0.0015f, 0.045f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        public static AudioClip CreateIceShatterClip(string name = "ice_shatter", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.64f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            var rng = new ProceduralDsp.DeterministicRng(7603 + v * 131);
            var burstSvf = new ProceduralDsp.StateVariableFilter();
            var sprayHp = new ProceduralDsp.OnePoleHighPass();
            float subPhase = 0f;

            // 1. Fracture initiale + pluie de givre qui se disperse
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float n = rng.NextSigned();

                float subF = 58f + 115f * Mathf.Exp(-t * 26f);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.0012f, 0.085f, 2.5f);
                float thump = ProceduralDsp.Sine(subPhase) * subEnv * 0.42f;

                float crackEnv = ProceduralDsp.AttackDecayEnv(t, 0.0007f, 0.068f, 2.7f);
                float crackFc = Mathf.Lerp(4600f, 1750f, Mathf.Clamp01(p * 3.5f));
                float crack = burstSvf.ProcessBandPass(n, crackFc, 1.9f, sr) * crackEnv * 0.85f;

                float sprayEnv = ProceduralDsp.AttackDecayEnv(t, 0.005f, 0.40f, 2.4f);
                float spray = sprayHp.Process(n, 4200f, sr) * sprayEnv * 0.28f;

                data[i] = thump + crack + spray;
            }

            // 2. Cascade de 13 eclats de glacons / cristaux qui se brisent et rebondissent
            int shardCount = 13;
            for (int s = 0; s < shardCount; s++)
            {
                float frac = s / (float)(shardCount - 1);
                // Dense au depart, puis eclats epars qui tintent en retombant
                float startSec = (frac * frac) * 0.41f + rng.Next01() * 0.018f;
                float shardDur = Mathf.Lerp(0.065f, 0.135f, rng.Next01());
                float baseFreq = Mathf.Lerp(2050f, 5650f, rng.Next01());
                float shardAmp = Mathf.Lerp(0.36f, 0.15f, frac) * (0.82f + 0.32f * rng.Next01());

                AddIceShardPing(data, sr, startSec, shardDur, baseFreq, shardAmp, 7800 + v * 53 + s * 19);
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.24f, 0.56f, 0.18f, 0.24f, 8f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.35f, 0.90f, 0.001f, 0.035f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        private static void AddIceShardPing(
            float[] data,
            int sr,
            float startSec,
            float durationSec,
            float freqHz,
            float amp,
            int seed)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.Min(data.Length - start, Mathf.RoundToInt(durationSec * sr));
            if (len <= 0) return;

            var rng = new ProceduralDsp.DeterministicRng(seed);
            var clickSvf = new ProceduralDsp.StateVariableFilter();

            // Partiels inharmoniques de verre/glace
            float f1 = Mathf.Min(sr * 0.40f, freqHz);
            float f2 = Mathf.Min(sr * 0.42f, freqHz * 2.34f);
            float f3 = Mathf.Min(sr * 0.43f, freqHz * 3.68f);

            float p1 = 0f;
            float p2 = 0f;
            float p3 = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = ProceduralDsp.AttackDecayEnv(t, 0.0006f, durationSec, 3.1f);
                float envHi = Mathf.Exp(-t * 48f);

                p1 += ProceduralDsp.TwoPi * f1 / sr;
                p2 += ProceduralDsp.TwoPi * f2 / sr;
                p3 += ProceduralDsp.TwoPi * f3 / sr;

                float crystal = (ProceduralDsp.Sine(p1) * 0.58f
                               + ProceduralDsp.Sine(p2) * 0.28f * envHi
                               + ProceduralDsp.Sine(p3) * 0.14f * envHi) * env;

                float microClick = 0f;
                if (t < 0.009f)
                {
                    float cEnv = Mathf.Exp(-t * 280f);
                    microClick = clickSvf.ProcessBandPass(rng.NextSigned(), Mathf.Min(sr * 0.41f, f1 * 1.4f), 4.0f, sr) * cEnv * 0.45f;
                }

                data[start + i] += (crystal + microClick) * amp;
            }
        }

        // =====================================================================
        // INVISIBILITE: VOILE ETHERE & GRAVE DESCENDANT
        // =====================================================================

        public static AudioClip CreateInvisEnterClip(string name = "invis_enter", int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.88f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = Mathf.Abs(variant) % 2;
            float shift = v == 0 ? 1.0f : 0.94f;
            var rng = new ProceduralDsp.DeterministicRng(8111 + v * 73);
            var whooshSvf = new ProceduralDsp.StateVariableFilter();
            var airSvf = new ProceduralDsp.StateVariableFilter();
            var veilSvf = new ProceduralDsp.StateVariableFilter();
            var subLp = new ProceduralDsp.OnePoleLowPass();

            float subPhase = 0f;
            float shadowPhaseA = 0f;
            float shadowPhaseB = 0f;
            float shadowPhaseC = 0f;
            float etherPhaseA = 0f;
            float etherPhaseB = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // 1. Sub-bass sombre qui glisse vers les profondeurs
                float subF = Mathf.Lerp(142f, 52f, Mathf.Pow(p, 0.72f)) * shift;
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AdsrEnv(t, duration, 0.028f, 0.18f, 0.56f, 0.34f);
                float subRaw = ProceduralDsp.Sine(subPhase) * 0.80f + ProceduralDsp.Triangle(subPhase * 0.5f) * 0.20f;
                float sub = subLp.Process(subRaw, 210f, sr) * subEnv * 0.68f;

                // 2. Souffle spectral sourd descendant + brume aerienne etheree
                float noise = rng.NextSigned();
                float whooshEnv = ProceduralDsp.AdsrEnv(t, duration * 0.95f, 0.04f, 0.22f, 0.44f, 0.34f);
                float whooshFc = Mathf.Lerp(1480f, 240f, Mathf.Pow(p, 0.68f)) * shift;
                float whoosh = whooshSvf.ProcessBandPass(noise, whooshFc, 2.5f, sr) * whooshEnv * 0.54f;

                float airEnv = ProceduralDsp.AdsrEnv(t, duration, 0.06f, 0.20f, 0.48f, 0.38f);
                float airFc = Mathf.Lerp(2100f, 950f, p) * shift;
                float airMist = airSvf.ProcessBandPass(noise, airFc, 4.2f, sr) * airEnv * 0.22f;

                // 3. Accord fantome grave + halo ethere en quinte pure flottante (D3/F3/A3 + A4/E5 doux)
                float glide = Mathf.Lerp(1.0f, 0.88f, p);
                float vibrato = 1f + 0.008f * Mathf.Sin(ProceduralDsp.TwoPi * 4.2f * t);
                shadowPhaseA += ProceduralDsp.TwoPi * (146.83f * shift * glide) / sr;
                shadowPhaseB += ProceduralDsp.TwoPi * (174.61f * shift * glide) / sr;
                shadowPhaseC += ProceduralDsp.TwoPi * (220.00f * shift * glide) / sr;
                float veilRaw = (ProceduralDsp.GothicOrgan(shadowPhaseA) * 0.44f
                               + ProceduralDsp.Triangle(shadowPhaseB) * 0.30f
                               + ProceduralDsp.Sine(shadowPhaseC) * 0.26f);
                float veilFc = Mathf.Lerp(960f, 260f, Mathf.SmoothStep(0f, 1f, p));
                float veilEnv = ProceduralDsp.AdsrEnv(t, duration, 0.045f, 0.18f, 0.52f, 0.36f);
                float veil = veilSvf.ProcessLowPass(veilRaw, veilFc, 1.35f, sr) * veilEnv * 0.48f;

                etherPhaseA += ProceduralDsp.TwoPi * (440.00f * shift * vibrato) / sr;
                etherPhaseB += ProceduralDsp.TwoPi * (659.25f * shift * vibrato) / sr;
                float etherEnv = ProceduralDsp.AdsrEnv(t, duration, 0.09f, 0.22f, 0.45f, 0.40f);
                float etherHalo = (ProceduralDsp.Sine(etherPhaseA) * 0.62f + ProceduralDsp.Sine(etherPhaseB) * 0.38f) * etherEnv * 0.22f;

                data[i] = sub + whoosh + airMist + veil + etherHalo;
            }

            ProceduralDsp.ApplyChorus(data, sr, 18f, 3.8f, 1.4f, 0.36f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.48f, 0.78f, 0.52f, 0.46f, 22f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.22f, 0.88f, 0.006f, 0.07f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}
