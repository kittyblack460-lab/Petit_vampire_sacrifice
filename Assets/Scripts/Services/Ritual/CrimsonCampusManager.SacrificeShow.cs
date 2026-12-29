using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Court noir : commence juste avant l'impact, finit sur la premiere image de sang
        private const float SacrificeBlackLead = 0.09f;
        private const float SacrificeBlackHold = 0.025f;
        private const float SacrificeBlackOut = 0.035f;
        // Secousses et flashs coupes : simple assombrissement, plus lent
        private const float SacrificeCalmIn = 0.06f;
        private const float SacrificeCalmOut = 0.16f;

        private static readonly Color SacrificeAltarInk = new Color(0.26f, 0.01f, 0.06f, 1f);
        private static readonly Color SacrificeSealInk = new Color(0.50f, 0.02f, 0.10f, 1f);
        private static readonly Color SacrificeBodyInk = new Color(1f, 0.16f, 0.26f, 1f);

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
            float black = 0f;
            RitualSigilFx ritual = null;
            for (int i = 0; i < _ritualFx.Count && !duel; i++)
            {
                if (!_ritualFx[i].ClimaxDone) _sacrificeShow.Prewarm(transform, _ritualFx[i].CenterPos);
                float b = CalcSacrificeBlack(_ritualFx[i]);
                if (b <= black) continue;
                black = b;
                ritual = _ritualFx[i];
            }

            // Le flash rouge attend la fin du noir : les bords restent eteints
            if (black > 0.3f)
            {
                _sacrificeShow.HeldFlash = Mathf.Max(_sacrificeShow.HeldFlash, _crimsonFlashAlpha);
                _crimsonFlashAlpha = 0f;
            }
            else if (_sacrificeShow.HeldFlash > 0f)
            {
                _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, _sacrificeShow.HeldFlash);
                _sacrificeShow.HeldFlash = 0f;
            }

            // Jamais de noir sous un menu : le ralenti le laisserait a l'ecran
            if (ritual == null || _cam == null || IsMenuSlowMotionActive())
            {
                _sacrificeShow.HideVeil();
            }
            else
            {
                _sacrificeShow.BeginVeil(transform, _cam, black);
                _sacrificeShow.AddShape(_altarBaseVisualSr, SacrificeAltarInk, true, 0);
                _sacrificeShow.AddShape(_altarRingSr, SacrificeSealInk, true, 1);
                _sacrificeShow.AddShape(ritual.Sr, SacrificeSealInk, true, 2);
                for (int i = 0; i < _sacrificeGhosts.Count; i++)
                    _sacrificeShow.AddShape(_sacrificeGhosts[i].Sr, SacrificeBodyInk, false, 3);
                _sacrificeShow.AddShape(_playerSr, SacrificeBodyInk, false, 4);
                _sacrificeShow.EndShapes();
            }
            _sacrificeShow.Tick(dt, _playerSr != null ? _playerSr.sortingOrder : 0);
        }

        private static float CalcSacrificeBlack(RitualSigilFx fx)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return 0f;
            bool calm = !CrimsonVfxSettings.ScreenShakeEnabled;
            float at = fx.Elapsed - fx.ClimaxTime;
            float fadeIn = calm ? SacrificeCalmIn : 0.001f;
            float fadeOut = calm ? SacrificeCalmOut : SacrificeBlackOut;
            float shape = Mathf.Min((at + SacrificeBlackLead) / fadeIn, 1f - (at - SacrificeBlackHold) / fadeOut);
            return 0.97f * Mathf.Clamp01(shape) * Mathf.Clamp01(CrimsonVfxSettings.FlashIntensity);
        }
    }
}
