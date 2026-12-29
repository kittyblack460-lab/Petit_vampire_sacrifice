using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Bouts d'ailes et queue de la chauve-souris neon du Dash, en pixels depuis le corps, pour chaque vue et chaque image.
    /// Fichier produit par _blender/bouts.py a partir du modele 3D : ne pas modifier a la main.
    /// </summary>
    internal static class DashNeonAnchors
    {
        internal const int PerFrame = 3; // aile proche, aile lointaine, queue

        private static readonly Vector2[] Points =
        {
            // cote
            new Vector2(-22.7f, 47.4f), new Vector2(18.5f, 64.8f), new Vector2(-17.8f, 6.2f),
            new Vector2(-23.6f, 42f), new Vector2(35f, 65.7f), new Vector2(-17.9f, 5.8f),
            new Vector2(-36.9f, 20.6f), new Vector2(49.3f, 54.2f), new Vector2(-17.9f, 5.8f),
            new Vector2(-45.3f, -17.4f), new Vector2(57.3f, 25.4f), new Vector2(-17.9f, 6.1f),
            new Vector2(-40.6f, -45.9f), new Vector2(51.9f, -4.4f), new Vector2(-17.8f, 6.2f),
            new Vector2(-32.1f, -58f), new Vector2(34.7f, -30.9f), new Vector2(-17.8f, 6.1f),
            new Vector2(-35.5f, -45.8f), new Vector2(13.6f, -26.6f), new Vector2(-17.9f, 6.4f),
            new Vector2(-43.8f, -22.9f), new Vector2(9.2f, -9.3f), new Vector2(-17.9f, 6.5f),
            new Vector2(-44.6f, 5.5f), new Vector2(20.2f, 32.5f), new Vector2(-17.8f, 6.7f),
            new Vector2(-40.6f, 18.2f), new Vector2(18.8f, 54.7f), new Vector2(-17.8f, 6.8f),
            new Vector2(-21.1f, 48.7f), new Vector2(-2.4f, 56f), new Vector2(-17.7f, 10f),
            new Vector2(-33.2f, -25.8f), new Vector2(-3.2f, -11.9f), new Vector2(-17.9f, 5.7f),
            // face
            new Vector2(-28.5f, 50.5f), new Vector2(28.5f, 50.5f), new Vector2(0f, -3.1f),
            new Vector2(-36.9f, 51.4f), new Vector2(36.9f, 51.4f), new Vector2(0f, -3.6f),
            new Vector2(-53.9f, 37.5f), new Vector2(53.9f, 37.5f), new Vector2(0f, -3.6f),
            new Vector2(-65.2f, 9.5f), new Vector2(65.2f, 9.5f), new Vector2(0f, -3.3f),
            new Vector2(-60.6f, -18.6f), new Vector2(60.6f, -18.6f), new Vector2(0f, -3.2f),
            new Vector2(-42.2f, -38.9f), new Vector2(42.2f, -38.9f), new Vector2(0f, -3.2f),
            new Vector2(-27.4f, -35.6f), new Vector2(27.4f, -35.6f), new Vector2(0f, -2.9f),
            new Vector2(-25f, -22.4f), new Vector2(25f, -22.4f), new Vector2(0f, -2.9f),
            new Vector2(-37.7f, -11.5f), new Vector2(37.7f, -11.5f), new Vector2(0f, -2.6f),
            new Vector2(-45.6f, 25.1f), new Vector2(45.6f, 25.1f), new Vector2(0f, -2.5f),
            new Vector2(-15.5f, 44.2f), new Vector2(15.5f, 44.2f), new Vector2(0f, 1f),
            new Vector2(-15.6f, -22.1f), new Vector2(15.6f, -22.1f), new Vector2(0f, -3.7f),
            // dos
            new Vector2(50.9f, 29.3f), new Vector2(-50.9f, 29.3f), new Vector2(0f, -10.3f),
            new Vector2(56f, 32.1f), new Vector2(-56f, 32.1f), new Vector2(0f, -10.8f),
            new Vector2(62.5f, 21.9f), new Vector2(-62.5f, 21.9f), new Vector2(0f, -10.8f),
            new Vector2(65.7f, 5.5f), new Vector2(-65.7f, 5.5f), new Vector2(0f, -10.5f),
            new Vector2(62.7f, -9.9f), new Vector2(-62.7f, -9.9f), new Vector2(0f, -10.3f),
            new Vector2(53f, -24.2f), new Vector2(-53f, -24.2f), new Vector2(0f, -10.3f),
            new Vector2(38.8f, -28.5f), new Vector2(-38.8f, -28.5f), new Vector2(0f, -10.2f),
            new Vector2(33.2f, -21.3f), new Vector2(-33.2f, -21.3f), new Vector2(0f, -10.1f),
            new Vector2(39.9f, -12f), new Vector2(-39.9f, -12f), new Vector2(0f, -9.8f),
            new Vector2(50.5f, 8.7f), new Vector2(-50.5f, 8.7f), new Vector2(0f, -9.8f),
            new Vector2(14.3f, 36.9f), new Vector2(-14.3f, 36.9f), new Vector2(0f, -6.5f),
            new Vector2(17.2f, -25.5f), new Vector2(-17.2f, -25.5f), new Vector2(0f, -10.8f),
        };

        internal static Vector2 Get(BatDashView view, int frame, int point)
        {
            int f = Mathf.Clamp(frame, 0, NeonBatDashSpriteService.FormFrames - 1);
            return Points[((int)view * NeonBatDashSpriteService.FormFrames + f) * PerFrame + point];
        }
    }
}
