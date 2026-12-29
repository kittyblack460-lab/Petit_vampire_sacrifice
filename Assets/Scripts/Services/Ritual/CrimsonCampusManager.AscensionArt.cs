using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Ascension et resurrection du vampire 3D : ses images portent deja l'envol, la lune, le geyser et les chauves-souris.
    /// Les phases de AscensionAnim gardent leur role (secousses, sons, Roses, remise a zero) mais prennent la duree des images.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _ascArt;
        private bool _ascArtSpreadDone;

        // Hauteur du corps quand il se disperse devant la lune
        private float AscArtLift => _ascArt ? 1.55f : 0f;

        private static float AscArtStart(VampireAnimArt.Clip clip, int frame) => clip.Starts[frame];

        // Les bras s'ouvrent d'un coup : le moment fort de la scene
        private void TickAscensionArtSpread()
        {
            if (!_ascArt || _ascArtSpreadDone || _ascPhaseTimer < AscArtStart(VampireAnimArt.Ascension, VampireAnimArt.AscensionSpread)) return;
            _ascArtSpreadDone = true;
            TriggerShake(0.20f, 0.24f);
            _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.26f);
            _audio?.Play("sacrifice_start");
        }

        // L'envol et les etirements sont dessines : le personnage reste pose sur son point de depart
        private void ResetAscensionArtTransform()
        {
            if (!_ascArt || _playerGo == null) return;
            bool sacrifice = _ascPhase == AscensionAnimPhase.Levitate || _ascPhase == AscensionAnimPhase.CircleAbsorb;
            Vector2 at = sacrifice ? _ascOriginPos : _playerPos;
            _playerGo.transform.position = new Vector3(at.x, at.y, 0f);
            _playerGo.transform.localScale = Vector3.one;
            _playerGo.transform.rotation = Quaternion.identity;
        }

        private void ApplyAscensionArt()
        {
            VampireAnimArt.Clip clip = VampireAnimArt.Rebirth;
            float time = _ascPhaseTimer;
            switch (_ascPhase)
            {
                case AscensionAnimPhase.Levitate:
                    clip = VampireAnimArt.Ascension;
                    break;
                case AscensionAnimPhase.CircleAbsorb:
                    clip = VampireAnimArt.Ascension;
                    time += AscLevitateDuration;
                    break;
                case AscensionAnimPhase.CrimsonFadeOut:
                    _playerSr.enabled = false;
                    PrepareVampireScene(clip, -1);
                    return;
                case AscensionAnimPhase.NextRunHandRise:
                    time += AscArtStart(clip, VampireAnimArt.RebirthHand);
                    break;
                case AscensionAnimPhase.NextRunReform:
                    time += AscArtStart(clip, VampireAnimArt.RebirthGeyser);
                    break;
                case AscensionAnimPhase.NextRunReborn:
                    time += AscArtStart(clip, VampireAnimArt.RebirthSpread);
                    break;
            }

            _playerSr.enabled = true;
            _playerSr.flipX = false;
            _playerSr.color = Color.white;
            _playerSr.sortingOrder = 5610;
            int frame = clip.FrameAt(time);
            _playerSr.sprite = VampireAnimArt.Get(clip, frame);
            PrepareVampireScene(clip, frame);
        }
    }
}
