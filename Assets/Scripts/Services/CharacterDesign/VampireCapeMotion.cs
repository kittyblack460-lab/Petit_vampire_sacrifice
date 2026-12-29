using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Cape du vampire "Ameliore 3" entre deux boucles : elle se remplit au depart, claque a la sortie du Dash, depasse le corps puis retombe a l'arret.
    /// Choisit seulement l'image : le deplacement ne l'attend jamais, et toute nouvelle commande coupe la transition en cours.
    /// </summary>
    internal sealed class VampireCapeMotion
    {
        private enum Move { None, Start, Stop, Dash, DashStop }

        private const float RunSteps = 1.5f;       // images de course par pas du compteur du joueur
        private const float CapeInAir = 0.12f;     // cape encore levee apres un arret : repartir aussitot reprend la course, sans nouveau depart
        private const float DashStopWindow = 0.09f;
        private const float RunMemory = 0.15f;     // un joystick relache passe par la marche avant l'arret
        private const float SlowGrace = 0.10f;     // la vitesse n'est connue qu'une image apres le depart
        private const int StartFoot = 4;           // foulee de la premiere image de chaque transition courue ; la derniere mene a la foulee 0
        private const int DashFoot = 0;
        private const int SoftStop = 3;            // arret depuis la marche : la cape se pose seulement

        private Move _move;
        private float _moveStart;
        private int _dir = -1;
        private bool _idle = true;
        private int _lastFrame = -10;
        private int _dashFrame = -10;
        private float _lastRun = -10f;
        private float _foot;      // decalage de la foulee : la course reprend la ou la transition s'arrete
        private float _idleStart; // la respiration commence a sa premiere image

        /// <summary>A appeler a chaque image du Dash : la premiere image de vampire qui suit est la sortie de la chauve-souris.</summary>
        internal void DashFlying() => _dashFrame = Time.frameCount;

        /// <summary>Oublie la transition en cours : retour aux boucles.</summary>
        internal void Clear()
        {
            _move = Move.None;
            _dir = -1;
            _dashFrame = -10;
        }

        /// <param name="walkTimer">Compteur de pas du joueur (9,5 par seconde).</param>
        internal Sprite Get(int dir, bool idle, bool slow, float walkTimer, float time)
        {
            int now = Time.frameCount;
            float steps = walkTimer * RunSteps;
            if (now - _dashFrame <= 2)
            {
                _dashFrame = -10;
                Begin(idle ? Move.DashStop : Move.Dash, time);
            }
            else if (_dir < 0 || now - _lastFrame > 1) // menu, scene, arbre : rien a raccorder
            {
                _move = Move.None;
                _foot = _idleStart = 0f;
            }
            else if (idle != _idle)
            {
                if (idle) StopRunning(time);
                else StartRunning(time);
            }
            else if (dir != _dir && _move != Move.None && !VampireAnimArt.AreNeighbours(dir, _dir)) // un huitieme de tour : la transition continue dans la nouvelle vue
            {
                CutToLoop(steps, time);
            }
            if (_move == Move.Start && slow && time - _moveStart > SlowGrace) _move = Move.None;
            if (!idle && !slow) _lastRun = time;
            _dir = dir;
            _idle = idle;
            _lastFrame = now;

            int view = VampireAnimArt.ViewOf(dir);
            if (_move != Move.None)
            {
                VampireAnimArt.Clip clip = GetClip(view);
                if (time - _moveStart < clip.Duration)
                {
                    Sprite sp = VampireAnimArt.Get(clip, clip.FrameAt(time - _moveStart), VampireAnimArt.IsLeft(dir));
                    if (sp != null) return sp;
                }
                _move = Move.None;
                _foot = FootOffset(0f, steps);
                _idleStart = time;
            }
            return VampireAnimArt.GetMove(dir, idle, slow, slow ? walkTimer : walkTimer + _foot / RunSteps, time - _idleStart);
        }

        private void Begin(Move move, float time, int frame = 0)
        {
            _move = move;
            _moveStart = time - (frame > 0 ? GetClip(0).Starts[frame] : 0f);
        }

        private void StopRunning(float time)
        {
            // Le Dash finit en mouvement : l'image d'apres dit si le joueur s'arrete la
            if (_move == Move.Dash && time - _moveStart < DashStopWindow)
            {
                float since = time - _moveStart;
                Begin(Move.DashStop, time - since);
                return;
            }
            bool lifted = _move != Move.Start || time - _moveStart > SlowGrace;
            Begin(Move.Stop, time, lifted && time - _lastRun < RunMemory ? 0 : SoftStop);
        }

        private void StartRunning(float time)
        {
            float since = time - _moveStart;
            if (_move == Move.DashStop && since < CapeInAir)
            {
                Begin(Move.Dash, time - since);
            }
            else if (_move == Move.Stop && since < CapeInAir) _move = Move.None;
            else Begin(Move.Start, time);
        }

        // Changement de direction : la course continue dans la nouvelle vue, sur la foulee en cours
        private void CutToLoop(float steps, float time)
        {
            if (_move == Move.Start || _move == Move.Dash)
            {
                int frame = GetClip(0).FrameAt(time - _moveStart);
                _foot = FootOffset(_move == Move.Start ? StartFoot + frame : DashFoot + frame, steps);
            }
            else _idleStart = time;
            _move = Move.None;
        }

        // Toujours positif, avec une marge contre l'arrondi qui montrerait l'image d'avant
        private static float FootOffset(float foot, float steps) => Mathf.Repeat(foot - steps, VampireAnimArt.RunFrames) + 0.01f;

        private VampireAnimArt.Clip GetClip(int view)
        {
            switch (_move)
            {
                case Move.Start: return VampireAnimArt.CapeStart[view];
                case Move.Stop: return VampireAnimArt.CapeStop[view];
                case Move.Dash: return VampireAnimArt.CapeDash[view];
                default: return VampireAnimArt.CapeDashStop[view];
            }
        }
    }

    public partial class CrimsonCampusManager
    {
        private readonly VampireCapeMotion _capeMotion = new VampireCapeMotion();

        private Sprite GetVampireMoveSprite(bool isIdle, bool slow)
        {
            if (_dashTimer > 0f)
            {
                // Premier instant du Dash, avant la chauve-souris : cape tendue. Le style neon garde son image
                if (!DashStyle.Neon) return VampireAnimArt.Get(VampireAnimArt.CapeLaunch[VampireAnimArt.ViewOf(VampireViewDir)], 0, VampireAnimArt.IsLeft(VampireViewDir));
                _capeMotion.Clear();
            }
            else if (IsPlayerClimbingOrDropping()) _capeMotion.Clear();
            return _capeMotion.Get(VampireViewDir, isIdle, slow, _playerWalkTimer, Time.time);
        }
    }
}
