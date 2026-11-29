using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Calcule l'intensite de l'ecran rouge selon la taille de la meute.</summary>
    public static class FollowerRedService
    {
        public static float Step(float current, int followers, int startCount, int maxCount, float dt)
        {
            float targetRed = 0f;
            if (followers >= startCount)
            {
                float span = Mathf.Max(1f, maxCount - startCount);
                float norm = Mathf.Clamp01((followers - startCount) / span);
                targetRed = Mathf.Pow(norm, 0.85f);
            }
            float redRate = targetRed > current ? 2.2f : 3.6f;
            return Mathf.Lerp(current, targetRed, Mathf.Min(1f, dt * redRate));
        }
    }
}
