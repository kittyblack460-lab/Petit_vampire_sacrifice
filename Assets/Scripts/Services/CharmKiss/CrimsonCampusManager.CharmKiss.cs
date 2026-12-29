using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Baiser de Charme : le vampire porte la main aux levres, puis envoie le baiser. Purement visuel.</summary>
    public partial class CrimsonCampusManager
    {
        // Fin de chaque image : main levee, baiser, envoi, tenue
        private static readonly float[] CharmKissPoseEnds = { 0.05f, 0.14f, 0.27f, 0.38f };
        private const float CharmKissThrowTime = 0.14f; // le baiser part avec le bras
        private const float CharmKissPoseIdle = -10f;
        private float _charmKissPoseStart = CharmKissPoseIdle;

        private void StartCharmKissPose()
        {
            bool left = _playerDir == 2 || (_playerDir != 3 && _designPlayerLeft);
            bool posing = VampireLookArt.Look == VampireLookArt.KissLook && !_playerMoving && _dashTimer <= 0f;
            _charmKissPoseStart = posing ? Time.time : CharmKissPoseIdle;
            if (_playerGo != null)
                _fx?.SpawnCharmKiss(_playerGo.transform, _playerPos, left, posing ? CharmKissThrowTime : 0f);
        }

        private void ResetCharmKissPose() => _charmKissPoseStart = CharmKissPoseIdle;

        // Marcher coupe la pose ; dash, mort et Ascension passent avant dans RefreshPlayerSprite
        private bool TryGetCharmKissPose(int look, bool isIdle, out Sprite sprite)
        {
            sprite = null;
            if (look != VampireLookArt.KissLook) return false;
            if (!isIdle)
            {
                ResetCharmKissPose();
                return false;
            }

            float t = Time.time - _charmKissPoseStart;
            if (t < 0f || t >= CharmKissPoseEnds[CharmKissPoseEnds.Length - 1])
            {
                WarmUpCharmKissPose();
                return false;
            }
            int frame = 0;
            while (t >= CharmKissPoseEnds[frame]) frame++;
            sprite = VampireLookArt.GetKiss(frame, _designPlayerLeft);
            return sprite != null;
        }

        // Le contour se calcule en arriere-plan : on le prepare a l'arret pour que la pose sorte des la premiere image
        private void WarmUpCharmKissPose()
        {
            if (!CharacterContour.Active || !IsCharmPulseUnlocked()) return;
            int i = Time.frameCount % (VampireLookArt.KissFrames * 2);
            int mood = CharacterContour.Style != ContourPainter.Reactive ? 0 : (IsAnySuperPowerActive() ? 2 : 1);
            CharacterContour.Resolve(VampireLookArt.GetKiss(i / 2, (i & 1) == 0), true, mood);
        }
    }
}
