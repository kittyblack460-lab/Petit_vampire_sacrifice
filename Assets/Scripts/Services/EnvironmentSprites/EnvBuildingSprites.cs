using System.Collections.Generic;
using UnityEngine;
using static CrimsonCampus.EnvSpriteShared;

namespace CrimsonCampus
{
    /// <summary>Campus buildings.</summary>
    internal static class EnvBuildingSprites
    {
        // =====================================================================
        // 7. BESPOKE CAMPUS BUILDINGS (12 px/unit, pivot 0,0)
        // =====================================================================
        public static Sprite GetBuildingSprite(BuildingData b)
        {
            if (b == null) return null;
            string id = string.IsNullOrEmpty(b.Id) ? "default" : b.Id;
            string key = "env_bldg_" + id;
            if (SpriteCache.TryGetValue(key, out Sprite cached)) return cached;

            int w = Mathf.Max(48, Mathf.RoundToInt(b.Bounds.width * 12f));
            int h = Mathf.Max(48, Mathf.RoundToInt(b.Bounds.height * 12f));
            Texture2D tex = PixelDraw.CreateBlank(w, h);

            switch (id)
            {
                case "library":
                    EnvLibraryBuilding.DrawLibraryBuilding(tex, w, h, b);
                    break;
                case "cafe":
                    EnvCafeBuilding.DrawCafeBuilding(tex, w, h, b);
                    break;
                case "dorms":
                    EnvDormsBuilding.DrawDormsBuilding(tex, w, h, b);
                    break;
                case "observatory":
                    EnvObservatoryBuilding.DrawObservatoryBuilding(tex, w, h, b);
                    break;
                default:
                    if (!EnvCloisterArt.TryDrawBuilding(id, tex, w, h, b) &&
                        !EnvAlleysArt.TryDrawBuilding(id, tex, w, h, b) &&
                        !EnvBallroomArt.TryDrawBuilding(id, tex, w, h, b))
                    {
                        EnvGenericBuilding.DrawGenericGothicBuilding(tex, w, h, b);
                    }
                    break;
            }

            Sprite sp = PixelDraw.ToSprite(tex, 12f, new Vector2(0f, 0f));
            SpriteCache[key] = sp;
            return sp;
        }

    }
}
