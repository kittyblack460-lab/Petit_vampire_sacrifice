using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des attaques de Boss (Valen, Seraphina, Solarius, Morgana)
    // et des dangers de l'arene (Rayon Solaire, Pieux de Bois, Autel Scelle).
    public static class RetroBossAndHazardSfxSynth
    {
        // Salve de Valen (~0.36s): triple claquement d'arbalete decale + accord de resonance argentee.
        public static AudioClip CreateBossValenVolleyClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.36f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.045f : 0.96f;
            var rng = new ProceduralDsp.DeterministicRng(4101 + v * 43);
            var zipSvf = new ProceduralDsp.StateVariableFilter();
            var strSvf = new ProceduralDsp.StateVariableFilter();

            float[] times = { 0.000f, 0.052f, 0.104f };
            float[] mults = { 1.00f, 1.08f, 1.16f };
            float[] pStr = new float[3];
            float pFrame = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // Punch lourd du fut d'arbalete de boss
                if (t < 0.16f)
                {
                    float fFrame = (118f + 95f * Mathf.Exp(-t * 36f)) * pitchMul;
                    pFrame += ProceduralDsp.TwoPi * fFrame / sr;
                    sample += ProceduralDsp.Sine(pFrame) * ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.15f, 2.2f) * 0.48f;
                }

                // 3 tirs en eventail decales
                for (int k = 0; k < 3; k++)
                {
                    float dt = t - times[k];
                    if (dt < 0f || dt >= 0.16f) continue;

                    float pm = pitchMul * mults[k];
                    float fStr = (210f + 220f * Mathf.Exp(-dt * 54f)) * pm;
                    pStr[k] += ProceduralDsp.TwoPi * fStr / sr;

                    float sEnv = ProceduralDsp.AttackDecayEnv(dt, 0.001f, 0.068f, 2.5f);
                    float twang = strSvf.ProcessLowPass(ProceduralDsp.SoftPulse(pStr[k], 0.24f, 3.4f), 3200f, 1.5f, sr) * sEnv * 0.52f;

                    float zEnv = ProceduralDsp.AttackDecayEnv(dt, 0.002f, 0.14f, 1.9f);
                    float zFc = Mathf.Lerp(4500f, 1300f, Mathf.Clamp01(dt / 0.14f)) * pm;
                    float zip = zipSvf.ProcessBandPass(rng.NextSigned(), zFc, 2.9f, sr) * zEnv * 0.62f;

                    sample += twang + zip;
                }

                data[i] = sample;
            }

            // Accord lourd d'argent inquisitorial (A4, C5, E5)
            RetroToneSynth.AddBellNote(data, sr, 0.010f, 0.32f, 440.00f * pitchMul, 0.34f, 2.41f, 1.8f, 2.3f, 0.03f, 4110 + v);
            RetroToneSynth.AddBellNote(data, sr, 0.056f, 0.29f, 523.25f * pitchMul, 0.30f, 2.41f, 1.6f, 2.3f, 0.03f, 4115 + v);
            RetroToneSynth.AddBellNote(data, sr, 0.106f, 0.25f, 659.25f * pitchMul, 0.34f, 2.41f, 1.5f, 2.4f, 0.03f, 4120 + v);

            ProceduralDsp.NormalizeLoudness(data, sr, -12.5f, 0.90f, 110f, 0.0015f, 0.020f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Orbe lumineux de Seraphina (~0.26s): celesta/harpe seraphique + tourbillon aerien cristallin (1.4-4.5 kHz).
        public static AudioClip CreateBossSeraphinaOrbClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.26f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.055f : 0.96f;
            var rng = new ProceduralDsp.DeterministicRng(4151 + v * 47);
            var swirlSvf = new ProceduralDsp.StateVariableFilter();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float env = ProceduralDsp.AttackDecayEnv(t, 0.008f, duration, 1.9f);
                float shimmer = 0.65f + 0.35f * Mathf.Sin(ProceduralDsp.TwoPi * 24f * t);
                float fc = Mathf.Lerp(1450f, 4350f, Mathf.Sin(p * Mathf.PI * 0.85f)) * pitchMul;
                data[i] = swirlSvf.ProcessBandPass(rng.NextSigned(), fc, 3.2f, sr) * env * shimmer * 0.56f;
            }

            // Carillon celesta lumineux (A5 -> E6 ou C#6)
            float secondNote = v == 1 ? 1108.73f : 1318.51f;
            RetroToneSynth.AddBellNote(data, sr, 0.005f, 0.22f, 880.00f * pitchMul, 0.44f, 3.0f, 0.85f, 2.3f, 0.04f, 4160 + v);
            RetroToneSynth.AddBellNote(data, sr, 0.045f, 0.21f, secondNote * pitchMul, 0.40f, 3.0f, 0.78f, 2.4f, 0.05f, 4165 + v);

            ProceduralDsp.NormalizeLoudness(data, sr, -13.8f, 0.90f, 240f, 0.002f, 0.020f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Teleportation de Seraphina (~0.56s): balayage angelique cristallin + eclat choral lumineux (distinct de moon).
        public static AudioClip CreateBossSeraphinaTeleportClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.40f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(4183);
            var flashSvf = new ProceduralDsp.StateVariableFilter();
            var choirF1 = new ProceduralDsp.StateVariableFilter();
            var choirF2 = new ProceduralDsp.StateVariableFilter();

            float pWarp = 0f;
            float[] chord = { 739.99f, 932.33f, 1108.73f }; // F#5, A#5, C#6 radieux
            float[] pCh = new float[chord.Length];

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Balayage de phase cristallin rapide montant puis redescendant
                float warpF = p < 0.38f
                    ? Mathf.Lerp(640f, 2480f, Mathf.SmoothStep(0f, 1f, p / 0.38f))
                    : Mathf.Lerp(2480f, 920f, Mathf.SmoothStep(0f, 1f, (p - 0.38f) / 0.62f));
                pWarp += ProceduralDsp.TwoPi * warpF / sr;
                float warpEnv = ProceduralDsp.AdsrEnv(t, dryDur, 0.025f, 0.09f, 0.55f, 0.14f);
                float warp = ProceduralDsp.FmTone(pWarp, pWarp * 2.0f, 1.15f * warpEnv) * warpEnv * 0.44f;

                // Eclat lumineux aerien au point de distorsion (t = 0.13s)
                float flashEnv = Mathf.Exp(-Mathf.Pow((t - 0.135f) / 0.055f, 2f));
                float flash = flashSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2600f, 5400f, p), 2.5f, sr) * flashEnv * 0.68f;

                // Choeur angelique lumineux tres aigu
                float chEnv = ProceduralDsp.AdsrEnv(t, dryDur, 0.04f, 0.08f, 0.68f, 0.15f);
                float chRaw = 0f;
                for (int k = 0; k < chord.Length; k++)
                {
                    pCh[k] += ProceduralDsp.TwoPi * chord[k] / sr;
                    chRaw += ProceduralDsp.WarmSaw(pCh[k]) * 0.36f;
                }
                float choir = (choirF1.ProcessBandPass(chRaw, 880f, 3.2f, sr) * 0.72f
                    + choirF2.ProcessBandPass(chRaw, 2150f, 3.8f, sr) * 0.68f) * chEnv * 0.75f;

                data[i] = warp + flash + choir;
            }

            RetroToneSynth.AddBellNote(data, sr, 0.09f, 0.28f, 1479.98f, 0.34f, 2.0f, 0.9f, 2.2f, 0.04f, 4188);
            RetroToneSynth.AddBellNote(data, sr, 0.14f, 0.25f, 1864.66f, 0.30f, 2.0f, 0.8f, 2.3f, 0.04f, 4189);

            ProceduralDsp.ApplyChorus(data, sr, 9f, 2.2f, 2.8f, 0.28f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.16f, 0.66f, 0.32f, 0.36f, 12f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -12.5f, 0.90f, 140f, 0.003f, 0.030f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Pilier Solaire de Solarius (~0.52s): sifflement descendant + explosion de flammes dorees + impact de cuivres.
        public static AudioClip CreateBossSolariusPillarClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.38f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.04f : 0.96f;
            var rng = new ProceduralDsp.DeterministicRng(4201 + v * 53);
            var diveSvf = new ProceduralDsp.StateVariableFilter();
            var fireLo = new ProceduralDsp.StateVariableFilter();
            var fireHi = new ProceduralDsp.StateVariableFilter();

            float pDive = 0f, pSub = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // Sifflement solaire descendant rapide (0.00s -> 0.13s)
                if (t < 0.145f)
                {
                    float u = t / 0.145f;
                    float fDive = Mathf.Lerp(3150f, 490f, u * u) * pitchMul;
                    pDive += ProceduralDsp.TwoPi * fDive / sr;
                    float dEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.145f, 1.3f);
                    sample += (ProceduralDsp.Sine(pDive) * 0.42f
                        + diveSvf.ProcessBandPass(rng.NextSigned(), fDive, 4.0f, sr) * 0.56f) * dEnv * 0.68f;
                }

                // Explosion de flammes dorees + boom grave a t = 0.11s
                if (t >= 0.11f)
                {
                    float tb = t - 0.11f;
                    float ub = Mathf.Clamp01(tb / 0.27f);
                    float fSub = (46f + 82f * Mathf.Exp(-tb * 15f)) * pitchMul;
                    pSub += ProceduralDsp.TwoPi * fSub / sr;

                    float boomEnv = ProceduralDsp.AttackDecayEnv(tb, 0.002f, 0.26f, 1.75f);
                    float sub = ProceduralDsp.Sine(pSub) * boomEnv * 0.85f;

                    float flutter = 0.62f + 0.38f * Mathf.Sin(ProceduralDsp.TwoPi * 29f * tb);
                    float n = rng.NextSigned();
                    float roar = fireLo.ProcessBandPass(n, Mathf.Lerp(1150f, 380f, ub), 1.4f, sr) * boomEnv * flutter * 0.88f;
                    float crackle = fireHi.ProcessBandPass(n, Mathf.Lerp(3200f, 1650f, ub), 2.3f, sr)
                        * ProceduralDsp.AttackDecayEnv(tb, 0.003f, 0.22f, 2.1f) * 0.42f;

                    sample += sub + roar + crackle;
                }

                data[i] = sample;
            }

            // Impact de cuivres solaires radieux (D3, A3, F#4)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.11f, 0.26f,
                new float[] { 146.83f * pitchMul, 220.00f * pitchMul, 369.99f * pitchMul },
                amp: 0.52f, attackSec: 0.008f, lpStartHz: 2900f, lpEndHz: 780f, resonanceQ: 1.45f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.14f, 0.60f, 0.42f, 0.30f, 12f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -12.2f, 0.90f, 45f, 0.002f, 0.028f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Lances de l'Aube (~0.40s): barrage prismatique cristallin + tranchant radial de l'air.
        public static AudioClip CreateBossDawnLancesClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.40f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.05f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(4251 + v * 59);
            var sliceSvf = new ProceduralDsp.StateVariableFilter();
            var sheenSvf = new ProceduralDsp.StateVariableFilter();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float n = rng.NextSigned();

                // Tranchant radial rapide (5200 -> 1450 Hz)
                float sEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.28f, 1.95f);
                float slice = sliceSvf.ProcessBandPass(n, Mathf.Lerp(5200f, 1450f, Mathf.Pow(p, 0.72f)) * pitchMul, 2.8f, sr) * sEnv * 0.78f;

                float shEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.02f), 0.01f, 0.36f, 2.0f);
                float sheen = sheenSvf.ProcessBandPass(n, Mathf.Lerp(3600f, 5600f, p), 4.6f, sr) * shEnv * 0.34f;

                data[i] = slice + sheen;
            }

            // Eventail de 4 harmoniques prismatiques cristallines
            float[] lanceNotes = { 1318.51f, 1567.98f, 1975.53f, 2637.02f };
            for (int k = 0; k < lanceNotes.Length; k++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr, k * 0.042f, 0.24f, lanceNotes[k] * pitchMul,
                    0.34f - k * 0.02f, 2.756f, 1.35f, 2.6f, 0.04f, 4260 + v * 10 + k);
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -12.5f, 0.90f, 180f, 0.0015f, 0.022f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Lancer d'orbe lunaire de Morgana (~0.32s): miroitement FM mineur veloute + tourbillon mystique bas-medium.
        public static AudioClip CreateMorganaOrbCastClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.32f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.05f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(4301 + v * 61);
            var fmLp = new ProceduralDsp.StateVariableFilter();
            var swirlSvf = new ProceduralDsp.StateVariableFilter();

            float p1 = 0f, p2 = 0f, pMod = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float wob = 1f + 0.014f * Mathf.Sin(ProceduralDsp.TwoPi * 12.5f * t);
                p1 += ProceduralDsp.TwoPi * 392.00f * pitchMul * wob / sr; // G4
                p2 += ProceduralDsp.TwoPi * 466.16f * pitchMul * wob / sr; // Bb4
                pMod += ProceduralDsp.TwoPi * 587.33f * pitchMul / sr;

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.015f, 0.07f, 0.65f, 0.11f);
                float fmIdx = 1.25f * Mathf.Exp(-t * 6.5f);
                float arcane = ProceduralDsp.FmTone(p1, pMod, fmIdx) * 0.54f
                    + ProceduralDsp.FmTone(p2, pMod * 1.5f, fmIdx * 0.8f) * 0.42f;
                float velvety = fmLp.ProcessLowPass(arcane, Mathf.Lerp(1850f, 680f, p), 1.6f, sr) * env * 0.85f;

                float swirlFc = Mathf.Lerp(420f, 1450f, Mathf.Sin(p * Mathf.PI)) * pitchMul;
                float swirl = swirlSvf.ProcessBandPass(rng.NextSigned(), swirlFc, 2.4f, sr) * env * 0.44f;

                data[i] = velvety + swirl;
            }

            RetroToneSynth.AddBellNote(data, sr, 0.018f, 0.24f, 1174.66f * pitchMul, 0.24f, 2.0f, 1.0f, 2.4f, 0.02f, 4312 + v);
            ProceduralDsp.NormalizeLoudness(data, sr, -13.2f, 0.90f, 160f, 0.003f, 0.022f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Alerte de malediction de Morgana (~0.48s): resonance de sceau occulte montante + pulsation arcanique acceleree.
        public static AudioClip CreateMorganaCurseWarnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.48f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(4343);
            var sigilSvf = new ProceduralDsp.StateVariableFilter();
            var airSvf = new ProceduralDsp.StateVariableFilter();

            float pA = 0f, pB = 0f, pRing = 0f, pulsePhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float fA = Mathf.Lerp(233.08f, 466.16f, p * p); // Bb3 -> Bb4
                float fB = Mathf.Lerp(329.63f, 659.25f, p * p); // E4 -> E5 (triton occulte)
                float fRing = Mathf.Lerp(1100f, 2650f, p);

                pA += ProceduralDsp.TwoPi * fA / sr;
                pB += ProceduralDsp.TwoPi * fB / sr;
                pRing += ProceduralDsp.TwoPi * fRing / sr;

                // Acceleration de la pulsation d'urgence (6 Hz -> 18 Hz)
                float pulseHz = Mathf.Lerp(6f, 18f, p);
                pulsePhase += ProceduralDsp.TwoPi * pulseHz / sr;
                float pulse = 0.56f + 0.44f * Mathf.Sin(pulsePhase);

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.035f, 0.05f, 0.92f, 0.06f) * (0.35f + 0.65f * p);
                float raw = ProceduralDsp.GothicOrgan(pA) * 0.52f + ProceduralDsp.WarmSaw(pB) * 0.40f;
                float hum = sigilSvf.ProcessLowPass(raw, Mathf.Lerp(900f, 2800f, p), 2.0f, sr);
                float ring = ProceduralDsp.Sine(pRing) * 0.24f;
                float air = airSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(750f, 2400f, p), 2.8f, sr) * 0.28f;

                data[i] = (hum * 0.78f + ring + air) * env * pulse;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -12.5f, 0.90f, 120f, 0.004f, 0.022f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Detonation de malediction de Morgana (~0.46s): implosion-explosion du vide + eclat de verre noir cristallin.
        public static AudioClip CreateMorganaCurseBoomClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.34f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.05f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(4361 + v * 67);
            var implSvf = new ProceduralDsp.StateVariableFilter();
            var shardSvf = new ProceduralDsp.StateVariableFilter();

            float pSub = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // Breve implosion d'aspiration (0.00s -> 0.055s)
                if (t < 0.058f)
                {
                    float u = t / 0.058f;
                    float iEnv = u * u;
                    sample += implSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2400f, 360f, u), 2.4f, sr) * iEnv * 0.65f;
                }

                // Explosion abyssale + eclats de verre sombre a t = 0.052s
                if (t >= 0.052f)
                {
                    float tb = t - 0.052f;
                    float ub = Mathf.Clamp01(tb / 0.288f);
                    float fSub = (42f + 98f * Mathf.Exp(-tb * 15f)) * pitchMul;
                    pSub += ProceduralDsp.TwoPi * fSub / sr;

                    float subEnv = ProceduralDsp.AttackDecayEnv(tb, 0.0015f, 0.28f, 1.85f);
                    float sub = ProceduralDsp.Sine(pSub) * subEnv * 0.90f;

                    float shEnv = ProceduralDsp.AttackDecayEnv(tb, 0.001f, 0.22f, 2.3f);
                    float shards = shardSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(5400f, 2100f, ub) * pitchMul, 3.0f, sr) * shEnv * 0.72f;

                    sample += sub + shards;
                }

                data[i] = sample;
            }

            // Eclats de verre cristallin sombre (FM inharmonique)
            RetroToneSynth.AddBellNote(data, sr, 0.054f, 0.22f, 1864.66f * pitchMul, 0.30f, 2.756f, 1.9f, 2.8f, 0.04f, 4370 + v);
            RetroToneSynth.AddBellNote(data, sr, 0.072f, 0.20f, 2489.02f * pitchMul, 0.26f, 2.756f, 1.7f, 2.9f, 0.04f, 4375 + v);
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.055f, 0.26f,
                new float[] { 98.00f * pitchMul, 146.83f * pitchMul, 207.65f * pitchMul },
                amp: 0.42f, attackSec: 0.006f, lpStartHz: 1900f, lpEndHz: 420f, resonanceQ: 1.5f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.12f, 0.62f, 0.40f, 0.32f, 10f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -12.2f, 0.90f, 42f, 0.002f, 0.028f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Allumage du Rayon Solaire (~0.34s): bourdonnement solaire cristallin dore + cloche harmonique + gresillement.
        public static AudioClip CreateSolarRayIgniteClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.34f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.05f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(4401 + v * 71);
            var sizzleSvf = new ProceduralDsp.StateVariableFilter();

            float p1 = 0f, p2 = 0f, p3 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float baseF = Mathf.Lerp(493.88f, 523.25f, Mathf.Clamp01(t / 0.08f)) * pitchMul;
                p1 += ProceduralDsp.TwoPi * baseF / sr;
                p2 += ProceduralDsp.TwoPi * (baseF * 2.0f) / sr;
                p3 += ProceduralDsp.TwoPi * (baseF * 3.0f) / sr;

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.028f, 0.06f, 0.72f, 0.11f);
                float shimmer = 0.78f + 0.22f * Mathf.Sin(ProceduralDsp.TwoPi * 20f * t);

                float beam = (ProceduralDsp.Sine(p1) * 0.48f
                    + ProceduralDsp.Triangle(p2) * 0.30f
                    + ProceduralDsp.Sine(p3) * 0.22f) * shimmer * env * 0.78f;

                float sizzle = sizzleSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2350f, 4250f, p) * pitchMul, 2.8f, sr) * env * 0.42f;

                data[i] = beam + sizzle;
            }

            RetroToneSynth.AddBellNote(data, sr, 0.012f, 0.28f, 1046.50f * pitchMul, 0.36f, 2.0f, 1.2f, 2.3f, 0.03f, 4412 + v);
            ProceduralDsp.NormalizeLoudness(data, sr, -14.0f, 0.90f, 220f, 0.003f, 0.024f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Eruption de Pieux de Bois (~0.24s): declic mecanique de trappe + 3 pieux en bois sec jaillissant.
        public static AudioClip CreateWoodSpikesEruptClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.24f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.06f : 0.94f;
            var rng = new ProceduralDsp.DeterministicRng(4451 + v * 73);
            var latchSvf = new ProceduralDsp.StateVariableFilter();
            var scrapeSvf = new ProceduralDsp.StateVariableFilter();

            float[] spikeTimes = { 0.018f, 0.046f, 0.074f };
            float[] spikeBase = { 235f, 280f, 255f };
            float[] pW1 = new float[3];
            float[] pW2 = new float[3];

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // Declic metallique sec de la trappe au sol (0.00s - 0.022s)
                if (t < 0.024f)
                {
                    float lEnv = ProceduralDsp.AttackDecayEnv(t, 0.0008f, 0.020f, 3.0f);
                    sample += latchSvf.ProcessBandPass(rng.NextSigned(), 2950f * pitchMul, 4.5f, sr) * lEnv * 0.82f;
                }

                // 3 pieux de bois sec qui claquent vers le haut
                for (int k = 0; k < 3; k++)
                {
                    float dt = t - spikeTimes[k];
                    if (dt < 0f || dt >= 0.095f) continue;

                    float f1 = (spikeBase[k] + 90f * Mathf.Exp(-dt * 85f)) * pitchMul;
                    pW1[k] += ProceduralDsp.TwoPi * f1 / sr;
                    pW2[k] += ProceduralDsp.TwoPi * (f1 * 1.88f) / sr;

                    float env = ProceduralDsp.AttackDecayEnv(dt, 0.0012f, 0.072f, 2.6f);
                    float wood = (ProceduralDsp.Triangle(pW1[k]) * 0.58f + ProceduralDsp.Sine(pW2[k]) * 0.34f) * env * 0.72f;
                    float crunch = scrapeSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(1050f, 2150f, Mathf.Clamp01(dt / 0.07f)), 1.9f, sr)
                        * ProceduralDsp.AttackDecayEnv(dt, 0.001f, 0.055f, 2.4f) * 0.55f;

                    sample += wood + crunch;
                }

                data[i] = sample;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -13.5f, 0.90f, 130f, 0.0015f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Refus sur Autel Scelle (~0.28s): coup lourd de fer verrouille + bref bourdonnement occulte dissonant.
        public static AudioClip CreateAltarSealedDenyClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.28f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(4493);
            var ironSvf = new ProceduralDsp.StateVariableFilter();
            var buzzLp = new ProceduralDsp.StateVariableFilter();

            float pThud = 0f, pBuzz1 = 0f, pBuzz2 = 0f, pTrit = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Coup lourd de fer verrouille (0.00s - 0.11s)
                float fThud = 72f + 42f * Mathf.Exp(-t * 32f);
                pThud += ProceduralDsp.TwoPi * fThud / sr;
                float thudEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.115f, 2.4f);
                float thud = ProceduralDsp.Sine(pThud) * thudEnv * 0.85f;
                float clank = ironSvf.ProcessBandPass(rng.NextSigned(), 1380f, 3.8f, sr)
                    * ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.052f, 2.8f) * 0.65f;

                // Double impulsion grave dissonante de refus (F#2 + G2 + C3)
                pBuzz1 += ProceduralDsp.TwoPi * 92.50f / sr;
                pBuzz2 += ProceduralDsp.TwoPi * 98.00f / sr;
                pTrit += ProceduralDsp.TwoPi * 130.81f / sr;

                float b1 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.015f), 0.006f, 0.10f, 1.9f);
                float b2 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.125f), 0.006f, 0.145f, 1.9f) * 0.88f;
                float rawBuzz = ProceduralDsp.SoftPulse(pBuzz1, 0.34f, 3.0f) * 0.45f
                    + ProceduralDsp.WarmSaw(pBuzz2) * 0.35f
                    + ProceduralDsp.WarmSaw(pTrit) * 0.30f;
                float buzz = buzzLp.ProcessLowPass(rawBuzz, 580f, 1.6f, sr) * (b1 + b2) * 0.72f;

                data[i] = thud + clank + buzz;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -14.0f, 0.90f, 80f, 0.002f, 0.020f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }
    }
}
