using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des sons tactiles d'interface gothique (fermoir de grimoire / parchemin).
    public static class RetroUiSfxSynth
    {
        // Clic tactile doux de grimoire (~0.075s): fermoir boise/bronze feutre + effleurement de parchemin, sans fatigue.
        public static AudioClip CreateClickClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.075f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.045f : 0.965f;
            var rng = new ProceduralDsp.DeterministicRng(4801 + v * 31);
            var parchmentSvf = new ProceduralDsp.StateVariableFilter();
            var softLp = new ProceduralDsp.OnePoleLowPass();

            float pWood = 0f, pOver = 0f, pClasp = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Tapotement feutre de bois/cuir du grimoire
                float fWood = (560f + 160f * Mathf.Exp(-t * 140f)) * pitchMul;
                pWood += ProceduralDsp.TwoPi * fWood / sr;
                pOver += ProceduralDsp.TwoPi * (1080f * pitchMul) / sr;
                pClasp += ProceduralDsp.TwoPi * (2240f * pitchMul) / sr;

                float tapEnv = ProceduralDsp.AttackDecayEnv(t, 0.0018f, 0.028f, 2.5f);
                float tap = (ProceduralDsp.Triangle(pWood) * 0.58f + ProceduralDsp.Sine(pOver) * 0.30f) * tapEnv;

                // Micro-declic discret de fermoir en bronze
                float claspEnv = ProceduralDsp.AttackDecayEnv(t, 0.0012f, 0.018f, 3.0f);
                float clasp = ProceduralDsp.Sine(pClasp) * claspEnv * 0.16f;

                // Effleurement soyeux de parchemin
                float paperEnv = ProceduralDsp.AttackDecayEnv(t, 0.003f, 0.048f, 2.2f);
                float paper = parchmentSvf.ProcessBandPass(rng.NextSigned(), 1580f * pitchMul, 1.35f, sr) * paperEnv * 0.34f;

                data[i] = softLp.Process(tap + clasp + paper, 3600f, sr);
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -18.5f, 0.90f, 260f, 0.002f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }
    }
}
