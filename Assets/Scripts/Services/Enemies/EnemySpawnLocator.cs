using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Picks a free spawn position around the player for a new enemy.</summary>
    public static class EnemySpawnLocator
    {
        public static Vector2 FindSpawnPosition(Vector2 playerPos, Func<float, float, float, bool> isPointBlocked)
        {
            Vector2 spawnPos = playerPos + new Vector2(15f, 0f);
            for (int tries = 0; tries < 30; tries++)
            {
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float dist = UnityEngine.Random.Range(14f, 19f);
                Vector2 cand = playerPos + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
                if (!isPointBlocked(cand.x, cand.y, 0.9f))
                {
                    spawnPos = cand;
                    break;
                }
            }
            return spawnPos;
        }
    }
}
