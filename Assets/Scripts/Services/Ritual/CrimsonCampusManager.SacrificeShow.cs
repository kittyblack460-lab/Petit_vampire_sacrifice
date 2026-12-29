using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private readonly SacrificeShow _sacrificeShow = new SacrificeShow();
        private MapVariantDefinition _sacrificeShowMap;

        /// <summary>Appele a la fin de UpdateSacrificeAnimations, donc dans toutes les branches ou le rituel vit.</summary>
        private void UpdateSacrificeShow(float dt)
        {
            if (_sacrificeShowMap != _activeMap)
            {
                _sacrificeShowMap = _activeMap; // autre carte : ni petale ni sang de l'ancienne
                _sacrificeShow.Clear();
            }
            bool duel = IsMorganaDuelActive(); // le duel garde son image
            for (int i = 0; i < _ritualFx.Count && !duel; i++)
                if (!_ritualFx[i].ClimaxDone) _sacrificeShow.Prewarm(transform, _ritualFx[i].CenterPos);
            _sacrificeShow.Tick(dt, _playerSr != null ? _playerSr.sortingOrder : 0);
        }
    }
}
