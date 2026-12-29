using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Sons et vibrations demandes par une ouverture, joues par le manager.</summary>
    public enum SplashCue : byte
    {
        None = 0,
        EyesDash,
        Bite,
        Wind,
        Heartbeat,
        Breath,
        Drip,
        Organ
    }

    /// <summary>Contrat commun aux deux ouvertures : V1 (logo Unity) et V2 (OFG Studio).</summary>
    public interface ISplashSequence
    {
        bool IsFinished { get; }
        bool CanSkip { get; }
        void Initialize();
        void Update(float dt);
        void RequestSkip();
        bool TryConsumeCue(out SplashCue cue);
        void Draw(float uiW, float uiH, Texture2D whiteTex, Texture2D vignetteTex, GUIStyle hintStyle);
        void Release();
    }

    /// <summary>Adaptation de l'ouverture V1, conservee telle quelle.</summary>
    public sealed partial class VampireSplashScreen : ISplashSequence
    {
        public bool TryConsumeCue(out SplashCue cue)
        {
            cue = ConsumeEyesCue() ? SplashCue.EyesDash
                : ConsumeBiteImpact() ? SplashCue.Bite
                : SplashCue.None;
            return cue != SplashCue.None;
        }

        public void Release() { }
    }
}
