using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Calcule en temps reel l'intensite musicale dynamique (acceleration + couches Poursuite / Cortege)
        // selon les ennemis qui poursuivent activement le joueur, la taille de la meute de filles,
        // les combats de Boss et la Lune de Sang.
        private void UpdateDynamicMusicIntensity()
        {
            if (_audio == null) return;

            if (_state == null || _onSplashScreen || _onStoryScreen || _onLandingScreen || _isDead)
            {
                _audio.SetMusicIntensity(0f);
                return;
            }

            if (IsVictorySequenceActive() || _showVictoryOverlay || _state.eternalNightAchieved)
            {
                // Nuit Eternelle / Victoire : retour au tempo majestueux 96 BPM
                _audio.SetMusicIntensity(0f);
                return;
            }

            int followers = GetTotalGirls();
            float startGirls = Mathf.Max(1f, followerRedStartCount);
            float maxGirls = Mathf.Max(startGirls + 1f, followerRedMaxCount);
            float crowdIntensity = followers >= followerRedStartCount
                ? Mathf.Clamp01((followers - startGirls + 1f) / (maxGirls - startGirls + 1f))
                : 0f;

            bool playerInvisible = IsPlayerInvisible();
            bool playerInTree = IsPlayerInTree();
            bool enemiesFrozen = IsFreezeSuperActive();

            float enemyPressure = 0f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.IsRetreating || e.IsVictoryFleeing || IsEnemyTreeRetreating(e))
                    continue;

                bool isVarehim = e.Kind == EnemyKind.Varehim;
                if (!isVarehim && (enemiesFrozen || playerInvisible || playerInTree))
                    continue;

                float dist = Vector2.Distance(e.Pos, _playerPos);
                bool activelyEngaged = isVarehim || dist <= 18.5f || e.TelegraphTimer > 0f || e.LungeActive > 0f;
                if (!activelyEngaged)
                    continue;

                float weight;
                switch (e.Kind)
                {
                    case EnemyKind.Varehim:
                        weight = 2.60f;
                        break;
                    case EnemyKind.WerewolfBoss:
                        weight = 2.25f;
                        break;
                    case EnemyKind.WerewolfAlpha:
                        weight = 1.65f;
                        break;
                    case EnemyKind.HunterElite:
                    case EnemyKind.Exorcist:
                        weight = 1.30f;
                        break;
                    default:
                        weight = 1.00f;
                        break;
                }

                if (dist < 7.5f)
                    weight += 0.35f;
                if (e.TelegraphTimer > 0f || e.LungeActive > 0f)
                    weight += 0.25f;
                if (e.StunTimer > 0f)
                    weight *= 0.45f;

                enemyPressure += weight;
            }

            float chaseIntensity = Mathf.Clamp01((enemyPressure - 0.65f) / 4.85f);

            float morganaFloor = GetMorganaMusicIntensityFloor();
            if (_bossActive)
                chaseIntensity = Mathf.Max(chaseIntensity, _bossPhase2 ? 0.88f : 0.66f);
            if (morganaFloor > 0f)
                chaseIntensity = Mathf.Max(chaseIntensity, morganaFloor);

            bool bloodMoonActive = _state.moonTimeLeft > 0f;
            if (bloodMoonActive)
                chaseIntensity = Mathf.Clamp01(chaseIntensity + 0.16f);

            // Synergie tempo :
            // - Calme (0..0.27) -> 96 BPM (valse de reference + violoncelle baroque subtil)
            // - Tension / cortege (0.28..0.63) -> 112 BPM (+ violoncelle, pizzicato, flute baroque)
            // - Poursuite intense / beaucoup d'ennemis + filles / Boss / Morgana (0.64..1.0) -> 128 BPM (+ timbales 3/4)
            float soloEnemies = chaseIntensity * 0.62f;
            float soloGirls = crowdIntensity * 0.34f;
            float synergy = Mathf.Sqrt(chaseIntensity * crowdIntensity) * 0.36f;
            float moonBoost = bloodMoonActive ? 0.14f : 0f;
            float bossFloor = Mathf.Max(_bossActive ? (_bossPhase2 ? 0.88f : 0.68f) : 0f, morganaFloor);
            float combinedIntensity = Mathf.Clamp01(Mathf.Max(bossFloor, soloEnemies + soloGirls + synergy + moonBoost));

            _audio.SetMusicIntensity(combinedIntensity);
        }
    }
}
