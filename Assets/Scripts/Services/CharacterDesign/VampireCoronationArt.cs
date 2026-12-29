using UnityEngine;
using Clip = CrimsonCampus.VampireAnimArt.Clip;

namespace CrimsonCampus
{
    /// <summary>
    /// Fins du jeu avec le vampire "Ameliore 3" : envol, ailes de sang ouvertes, couronne, version doree, et invites de la fete.
    /// Planches preparees par tools/vampire_coronation_sheets.py. Une planche absente laisse l'ancien dessin.
    /// </summary>
    internal static class VampireCoronationArt
    {
        private const int LoopStart = 13; // images 0 a 12 : envol et ouverture ; 13 a 20 : il plane, en aller-retour
        private const int LoopFrames = 8;
        private const float LoopStep = 0.11f;
        private static readonly int[] Times = { 140, 140, 160, 150, 150, 180, 180, 80, 100, 100, 100, 100, 100, 110, 110, 110, 110, 110, 110, 110, 110 };

        private static readonly Clip Bare = new Clip("couronnement", 144, Times);
        private static readonly Clip Crowned = new Clip("couronnement_roi", 144, Times);
        private static readonly Clip Gold = new Clip("couronnement_or", 144, Times);
        private static readonly Clip GoldCrowned = new Clip("couronnement_or_roi", 144, Times);
        private static readonly Clip Crown = new Clip("couronne", 48, 100);
        private static readonly Clip[] Guests = { Guest(0), Guest(1), Guest(2) };

        internal const float BodyLift = 0.70f;  // hauteur du corps dans sa case une fois les ailes ouvertes
        internal const float CrownSeat = 2.24f; // des pieds de la case a la base de la couronne

        // Interieur de la case occupe par le vampire qui plane, en pixels depuis le bas
        private const float LoopWidth = 140f, LoopBottom = 28f, LoopTop = 126f, Feet = 6f;

        private const int GuestRunFrames = 8;
        private const int GuestCheerFrames = 4;

        internal static bool Available => VampireAnimArt.Available
            && VampireAnimArt.Get(Bare, 0) != null && VampireAnimArt.Get(Crowned, 0) != null
            && VampireAnimArt.Get(Gold, 0) != null && VampireAnimArt.Get(GoldCrowned, 0) != null;

        internal static Clip GetClip(bool crown, bool gold) => gold ? (crown ? GoldCrowned : Gold) : (crown ? Crowned : Bare);

        /// <summary>Image a cet instant de la scene, compte depuis l'envol.</summary>
        internal static int SceneFrame(float time)
        {
            float loopTime = time - Bare.Starts[LoopStart];
            return loopTime < 0f ? Bare.FrameAt(Mathf.Max(0f, time)) : LoopFrame(loopTime);
        }

        internal static int LoopFrame(float time)
        {
            return LoopStart + Mathf.RoundToInt(Mathf.PingPong(Mathf.FloorToInt(time / LoopStep), LoopFrames - 1));
        }

        /// <summary>Place le vampire qui plane au centre du cadre, a la meme echelle d'une image a l'autre.</summary>
        internal static void FitLoop(Rect r, out float scale, out float feetY)
        {
            scale = Mathf.Min(r.width / LoopWidth, r.height / (LoopTop - LoopBottom));
            feetY = r.center.y + ((LoopBottom + LoopTop) * 0.5f - Feet) * scale;
        }

        /// <summary>Couronne seule, posee sur son point d'ancrage ; null si le vampire choisi n'est pas le nouveau.</summary>
        internal static Sprite GetCrown() => Available ? VampireAnimArt.Get(Crown, 0) : null;

        internal static Sprite GetGuest(int variant, bool cheering, float phase)
        {
            if (!VampireAnimArt.Available) return null;
            int count = cheering ? GuestCheerFrames : GuestRunFrames;
            int frame = Mathf.FloorToInt(phase) % count;
            return VampireAnimArt.Get(Guests[variant % Guests.Length], cheering ? GuestRunFrames + frame : frame);
        }

        private static Clip Guest(int i) => new Clip("fete_" + i, 84, 70, 70, 70, 70, 70, 70, 70, 70, 140, 140, 140, 140);
    }
}
