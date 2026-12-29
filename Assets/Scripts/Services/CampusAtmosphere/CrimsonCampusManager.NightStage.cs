namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        /// <summary>Chaque image de jeu : temps de Lune de Sang restant, et places que la nuee doit laisser libres.</summary>
        private void FeedNightStage()
        {
            if (_fx == null) return;
            _fx.BeginNightStage(_state.moonTimeLeft, _playerPos);
            if (_state.moonTimeLeft <= 0f) return;
            for (int i = 0; i < _enemies.Count; i++) _fx.AddNightStageClear(_enemies[i].Pos);
        }
    }

    public partial class CampusAtmosphereController
    {
        internal void BeginNightStage(float moonTimeLeft, UnityEngine.Vector2 player)
        {
            _nightStage.SetMoonTimeLeft(moonTimeLeft);
            _nightStage.BeginClear(player);
        }

        internal void AddNightStageClear(UnityEngine.Vector2 feet)
        {
            _nightStage.AddClear(feet);
        }
    }
}
