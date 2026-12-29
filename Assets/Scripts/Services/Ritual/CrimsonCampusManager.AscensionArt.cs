using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Ascension et resurrection du vampire 3D : ses images portent deja l'envol, ses ailes de sang, et le reveil choisi dans l'Armoire.
    /// Les phases de AscensionAnim gardent leur role (secousses, sons, Roses, remise a zero) mais prennent la duree des images.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _ascArt;
        private bool _ascArtSpreadDone;
        private float _ascVfxAccum;
        private RebirthScene _ascRebirth = VampireRebirthArt.Default;
        private int _ascRebirthBeat;

        // Hauteur du corps quand il se disperse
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
            _fx?.SpawnBloodWingsBurst(_ascOriginPos + Vector2.up * AscArtLift);
        }

        // Montee : le sang du sol monte vers lui. Ailes ouvertes : des chauves-souris tournent au loin.
        private void TickAscensionArtVfx(float dt)
        {
            if (!_ascArt || _fx == null) return;
            _ascVfxAccum += dt;
            if (_ascVfxAccum < (_ascArtSpreadDone ? 0.20f : 0.10f)) return;
            _ascVfxAccum = 0f;
            if (_ascArtSpreadDone) _fx.SpawnBloodAscensionSwarm(_ascOriginPos + Vector2.up * AscArtLift);
            else _fx.SpawnBloodAscensionGather(_ascOriginPos, Mathf.Clamp01(_ascPhaseTimer / AscArtStart(VampireAnimArt.Ascension, VampireAnimArt.AscensionSpread)));
        }

        // Le vampire 3D ne laisse que du sang ; l'ancienne scene garde ses eclats dores
        private Color AscSparkColor(bool gold) => GameCatalog.Hex(_ascArt ? (gold ? "#fb7185" : "#9f1239") : (gold ? "#fde047" : "#e11d48"));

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

        // Temps ecoule dans la scene du reveil ; negatif avant qu'elle commence
        private float RebirthTime()
        {
            switch (_ascPhase)
            {
                case AscensionAnimPhase.NextRunBloodPool: return _ascPhaseTimer;
                case AscensionAnimPhase.NextRunHandRise: return _ascPhaseTimer + AscArtStart(_ascRebirth.Clip, _ascRebirth.Sign);
                case AscensionAnimPhase.NextRunReform: return _ascPhaseTimer + AscArtStart(_ascRebirth.Clip, _ascRebirth.Burst);
                case AscensionAnimPhase.NextRunReborn: return _ascPhaseTimer + AscArtStart(_ascRebirth.Clip, _ascRebirth.Peak);
                default: return -1f;
            }
        }

        // Un reveil plus long ne doit pas laisser plus d'avance aux ennemis : ils attendent la difference au
        // debut de la scene, quand la nouvelle run est encore vide.
        private const float RebirthThreatTime = 3.9f;

        private bool AreThreatsHeldByRebirth()
        {
            if (!_ascArt || !IsAscensionAnimActive()) return false;
            float time = RebirthTime();
            return time >= 0f && time < _ascRebirth.Clip.Duration - RebirthThreatTime;
        }

        // Sons, secousses et sang de chaque reveil, cales sur ses images
        private void TickRebirthBeats()
        {
            if (!_ascArt) return;
            float time = RebirthTime();
            while (_ascRebirthBeat < _ascRebirth.Beats.Length && time >= _ascRebirth.Clip.Starts[_ascRebirth.Beats[_ascRebirthBeat].Frame])
            {
                RebirthBeat beat = _ascRebirth.Beats[_ascRebirthBeat++];
                if (beat.Sound != null) _audio?.Play(beat.Sound);
                if (beat.Shake > 0f) TriggerShake(beat.Shake, beat.Shake + 0.04f);
                if (beat.Flash > 0f) _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, beat.Flash);
                if (beat.Fx == RebirthFx.Burst) _fx?.SpawnBloodWingsBurst(_playerPos + Vector2.up * AscArtLift);
                else if (beat.Fx == RebirthFx.Drops)
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = UnityEngine.Random.Range(0.25f, Mathf.PI - 0.25f);
                        float spd = UnityEngine.Random.Range(1.8f, 3.4f);
                        SpawnParticle(_playerPos + Vector2.up * 0.20f, new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.6f), 0.50f, AscSparkColor(i % 2 == 0), ParticleKind.BloodOrb, 0.50f);
                    }
            }
        }

        private void ApplyAscensionArt()
        {
            VampireAnimArt.Clip clip = _ascRebirth.Clip;
            float time = RebirthTime();
            switch (_ascPhase)
            {
                case AscensionAnimPhase.Levitate:
                    clip = VampireAnimArt.Ascension;
                    time = _ascPhaseTimer;
                    break;
                case AscensionAnimPhase.CircleAbsorb:
                    clip = VampireAnimArt.Ascension;
                    time = _ascPhaseTimer + AscLevitateDuration;
                    break;
                case AscensionAnimPhase.CrimsonFadeOut:
                    _playerSr.enabled = false;
                    PrepareVampireScene(clip, -1);
                    return;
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
