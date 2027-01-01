using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Geste en cours d'un ennemi : ce que montre l'image, jamais ce que fait l'attaque.</summary>
    internal struct EnemyPose
    {
        public CharacterArtV2.Anim Gesture; // geste apres le tir, ou etat de Varehim ; Walk = aucun
        public float Time;                  // temps ecoule dans ce geste, au rythme de l'ennemi (gel, ralenti)
        public float Clock;                 // attente, etourdissement
        public bool HasGesture;
        public bool SecondSalvo;            // chasseur d'elite : deuxieme salve partie
        public bool UsesView;
        public int MoveView, ShotView;
        public bool ShotLeft;               // cote du tir : il ne se retourne pas avant la fin du geste
        public float Glow;                  // allumage du cercle
        public SpriteRenderer LightSr;      // calque lumineux
    }

    /// <summary>
    /// Rythme des planches de chasseur, chasseur_elite, exorciste et varehim (durees de sprites.json, en millisecondes),
    /// et points de depart des projectiles, en pixels depuis les pieds, vers l'avant puis vers le haut.
    /// </summary>
    internal static class EnemyPoseArt
    {
        internal const float Ppu = 37.5f;
        internal const float HunterStep = 0.070f;                 // chasseur_attaque : tir et recharge en marchant
        internal const int HunterSteps = 20;
        internal const float EliteStep = 0.38f / 6f;              // chasseur_elite_attaque : la salve 2 part a 0,38 s
        internal const int EliteSalvo = 6;
        internal const float ReleaseLead = 0.06f;                 // le bras part juste avant l'objet lance

        internal static readonly int[] HunterAim = { 100, 110, 60, 80, 500 };
        internal static readonly int[] HunterShoot = { 60, 70, 80, 110, 160 };
        internal static readonly int[] HunterReload = { 130, 150, 180, 150, 150, 160 };
        internal static readonly int[] EliteAim = { 90, 70, 80, 120, 450 };
        internal static readonly int[] EliteShoot = { 70, 130, 180, 70, 130, 170 };
        internal static readonly int[] EliteThrowWindup = { 90, 80, 110, 320 };
        internal static readonly int[] EliteThrow = { 60, 80, 120, 130, 130 };
        internal static readonly int[] ExorcistChant = { 100, 80, 80, 90, 110, 420 };
        internal static readonly int[] ExorcistThrow = { 60, 60, 80, 100, 130 };
        internal static readonly int[] VarehimArrive = { 70, 70, 70, 80, 90, 110, 120, 140 };
        internal static readonly int[] VarehimWindup = { 110, 110, 110, 240 };
        internal static readonly int[] VarehimAttack = { 60, 70, 120, 140, 110, 110 };
        internal static readonly int[] VarehimFlee = { 120, 100, 90, 90, 100, 120 };

        internal static readonly Vector2 HunterMuzzle = new Vector2(24f, 28f);
        internal static readonly Vector2 EliteMuzzle = new Vector2(26.8f, 28.5f);
        internal static readonly Vector2 EliteHand = new Vector2(35.6f, 32f);
        internal static readonly Vector2 ExorcistHand = new Vector2(45f, 31f);

        // Projections des points de lâcher Blender, dans l'ordre horaire depuis la droite.
        private static readonly float[] HunterX = { 30.12f, 28.28f, 11f, -12.73f, -27.44f, -28.28f, -11f, 12.73f };
        private static readonly float[] EliteX = { 29.1f, 30.6f, 16.5f, -7.3f, -23.9f, -30.6f, -16.5f, 7.3f };
        private static readonly float[] SpearX = { 33.1f, 16f, -13f, -34.4f, -37.2f, -16f, 13f, 34.4f };
        private static readonly float[] FlaskX = { 45f, 44.55f, 18f, -44.55f, -45f, -44.55f, -18f, 44.55f };
        private static readonly float[] FlaskY = { 31f, 30.71f, 28.15f, 30.71f, 31f, 33.38f, 35.99f, 33.38f };

        internal static Vector2 ReleasePoint(string art, CharacterArtV2.Anim gesture, int view)
        {
            if (art == "exorciste") return new Vector2(FlaskX[view], FlaskY[view]);
            if (art == "chasseur") return new Vector2(HunterX[view], 28.5f);
            return gesture == CharacterArtV2.Anim.Throw
                ? new Vector2(SpearX[view], 32f) : new Vector2(EliteX[view], 28.5f);
        }

        internal static float Total(int[] ms)
        {
            int sum = 0;
            for (int i = 0; i < ms.Length; i++) sum += ms[i];
            return sum * 0.001f;
        }

        /// <summary>Image a l'instant t (secondes) ; la derniere reste affichee.</summary>
        internal static int FrameAt(int[] ms, float t)
        {
            float left = t * 1000f + 0.5f;
            for (int i = 0; i < ms.Length; i++)
            {
                left -= ms[i];
                if (left < 0f) return i;
            }
            return ms.Length - 1;
        }
    }
}
