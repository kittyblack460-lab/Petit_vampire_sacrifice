using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PANEO SUAVE DE CAMERA DU TUTORIEL (MORGANA & AUTEL D'ASCENSION)
        // =====================================================================
        private const float TutorialGlanceInSec = 0.34f;
        private const float TutorialGlanceOutSec = 0.42f;

        private bool _tutorialGlanceActive;
        private Vector2 _tutorialGlanceTarget;
        private float _tutorialGlanceElapsed;
        private float _tutorialGlanceHoldSec;
        private bool _tutorialGlanceCancelling;
        private float _tutorialGlanceCancelStartWeight;
        private float _tutorialGlanceCancelElapsed;

        private void ResetTutorialCameraGlance()
        {
            _tutorialGlanceActive = false;
            _tutorialGlanceElapsed = 0f;
            _tutorialGlanceHoldSec = 0f;
            _tutorialGlanceCancelling = false;
            _tutorialGlanceCancelStartWeight = 0f;
            _tutorialGlanceCancelElapsed = 0f;
        }

        private void StartTutorialCameraGlance(Vector2 worldTarget, float holdSec)
        {
            _tutorialGlanceActive = true;
            _tutorialGlanceTarget = worldTarget;
            _tutorialGlanceElapsed = 0f;
            _tutorialGlanceHoldSec = Mathf.Clamp(holdSec, 0.4f, 1.8f);
            _tutorialGlanceCancelling = false;
            _tutorialGlanceCancelStartWeight = 0f;
            _tutorialGlanceCancelElapsed = 0f;
        }

        private void CancelTutorialCameraGlanceOnInput()
        {
            if (!_tutorialGlanceActive || _tutorialGlanceCancelling) return;
            // Garde une courte fenetre de 0.30s pour que le joueur voie au moins le debut du mouvement
            if (_tutorialGlanceElapsed < 0.30f) return;
            _tutorialGlanceCancelStartWeight = ComputeTutorialGlanceWeight();
            _tutorialGlanceCancelling = true;
            _tutorialGlanceCancelElapsed = 0f;
        }

        private void UpdateTutorialCameraGlance(float udt)
        {
            if (!_tutorialGlanceActive) return;

            if (_drawerOpen || _paused || _isDead || IsAscensionAnimActive())
            {
                ResetTutorialCameraGlance();
                return;
            }

            if (_tutorialGlanceCancelling)
            {
                _tutorialGlanceCancelElapsed += udt;
                if (_tutorialGlanceCancelElapsed >= 0.28f)
                    ResetTutorialCameraGlance();
                return;
            }

            _tutorialGlanceElapsed += udt;
            float total = TutorialGlanceInSec + _tutorialGlanceHoldSec + TutorialGlanceOutSec;
            if (_tutorialGlanceElapsed >= total)
                ResetTutorialCameraGlance();
        }

        private float ComputeTutorialGlanceWeight()
        {
            if (!_tutorialGlanceActive) return 0f;

            if (_tutorialGlanceCancelling)
            {
                float t = Mathf.Clamp01(_tutorialGlanceCancelElapsed / 0.28f);
                return Mathf.Lerp(_tutorialGlanceCancelStartWeight, 0f, EaseOutCubic(t));
            }

            if (_tutorialGlanceElapsed < TutorialGlanceInSec)
            {
                float t = Mathf.Clamp01(_tutorialGlanceElapsed / TutorialGlanceInSec);
                return EaseOutCubic(t);
            }

            float afterIn = _tutorialGlanceElapsed - TutorialGlanceInSec;
            if (afterIn < _tutorialGlanceHoldSec)
                return 1f;

            float outT = Mathf.Clamp01((afterIn - _tutorialGlanceHoldSec) / TutorialGlanceOutSec);
            return 1f - EaseOutCubic(outT);
        }

        private Vector2 GetTutorialCameraFocusPos(Vector2 playerPos)
        {
            if (!_tutorialGlanceActive) return playerPos;
            float w = ComputeTutorialGlanceWeight();
            if (w <= 0.001f) return playerPos;
            // Garde le joueur partiellement dans le champ en glissant a 78% vers la cible
            return Vector2.Lerp(playerPos, _tutorialGlanceTarget, w * 0.78f);
        }
    }
}
