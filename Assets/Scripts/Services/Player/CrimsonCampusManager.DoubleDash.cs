using UnityEngine;

namespace CrimsonCampus
{
    // Second Dash (Double Dash debloque, derniere charge consommee) : identite visuelle amethyste.
    // Uniquement du visuel : duree, vitesse, invulnerabilite et recharge restent celles du Dash.
    public partial class CrimsonCampusManager
    {
        private bool _secondDashLook;
        private int _secondDashSeenCharges = -1;

        /// <summary>A appeler juste apres la consommation d'une charge.</summary>
        private void BeginSecondDashLook(float duration)
        {
            _secondDashLook = HasDoubleDash() && _dashCharges <= 0;
            if (!_secondDashLook) return;
            _fx?.SetDoubleDashPose(DashStyle.Neon
                ? NeonBatDashSpriteService.GetBatDashSprite(BatDashView.Side, 0)
                : PixelSpriteFactory.GetBatDashSprite(0));
            _fx?.BeginDoubleDash(_playerGo.transform, _playerSr, _dashDir, duration, IsMorganaDuelActive());
        }

        /// <summary>Repeint la chauve-souris du moment en amethyste, quelle que soit son image.</summary>
        private void ApplySecondDashLook()
        {
            if (!_secondDashLook || _playerSr == null) return;
            Sprite raw = _playerSr.sprite;
            _fx?.SetDoubleDashPose(raw);
            _playerSr.sprite = VfxDoubleDashSprites.GetAmethyst(raw, DashStyle.Neon);
        }

        /// <summary>Une petite chauve-souris s'envole quand la seconde charge revient.</summary>
        private void UpdateSecondDashReadyCue()
        {
            bool recharged = HasDoubleDash() && _secondDashSeenCharges == 1 && _dashCharges == 2;
            _secondDashSeenCharges = _dashCharges;
            if (!recharged || _playerGo == null) return;
            if (_dashTimer <= 0f && _dashCapeTimer <= 0f) SyncDashStyle(); // change dans l'Armoire entre-temps
            _fx?.SpawnDoubleDashReady(_playerGo.transform, _playerSr);
        }
    }
}
