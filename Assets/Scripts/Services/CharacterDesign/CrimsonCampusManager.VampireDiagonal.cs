using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Vues en biais du vampire "Ameliore 3". Purement visuel : le reste du jeu ne connait que les quatre directions de _playerDir.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float DiagonalEnter = 23f;    // degres entre le deplacement et l'axe le plus proche
        private const float DiagonalLeave = 17f;    // plus petit : un joystick tenu entre deux vues n'hesite pas
        private const float DiagonalRelease = 0.07f; // les deux touches d'une diagonale ne se relachent jamais exactement ensemble

        private int _playerDirValue;
        private int _playerDiagonal;     // 0 = aucune, sinon VampireAnimArt.DownLeft a UpRight
        private int _diagonalHeld;
        private float _diagonalTime = -10f;
        private int _diagonalFrame = -10;

        /// <summary>0 = bas, 1 = haut, 2 = gauche, 3 = droite. L'ecrire efface le biais : une scene qui tourne le vampire est toujours obeie.</summary>
        private int _playerDir
        {
            get => _playerDirValue;
            set
            {
                _playerDirValue = value;
                _playerDiagonal = 0;
            }
        }

        private int VampireViewDir => _playerDiagonal != 0 ? _playerDiagonal : _playerDirValue;

        /// <summary>A appeler juste apres avoir choisi _playerDir pour un deplacement.</summary>
        private void SetPlayerDiagonal(Vector2 move)
        {
            bool following = _diagonalHeld != 0 && Time.frameCount - _diagonalFrame <= 1;
            float angle = Mathf.Atan2(Mathf.Abs(move.y), Mathf.Abs(move.x)) * Mathf.Rad2Deg;
            float fromAxis = Mathf.Min(angle, 90f - angle);
            if (fromAxis > (following ? DiagonalLeave : DiagonalEnter))
            {
                _diagonalHeld = move.y < 0f
                    ? (move.x < 0f ? VampireAnimArt.DownLeft : VampireAnimArt.DownRight)
                    : (move.x < 0f ? VampireAnimArt.UpLeft : VampireAnimArt.UpRight);
                _diagonalTime = Time.time;
            }
            else if (!following || Time.time - _diagonalTime > DiagonalRelease || !VampireAnimArt.AreNeighbours(_diagonalHeld, _playerDirValue))
            {
                _diagonalHeld = 0;
            }
            _diagonalFrame = Time.frameCount;
            _playerDiagonal = _diagonalHeld;
        }
    }
}
