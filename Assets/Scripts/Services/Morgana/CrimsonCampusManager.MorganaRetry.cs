using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MORT PENDANT LE DUEL DE MORGANA : ON RECOMMENCE LE DUEL, PAS LA RUN
        // Le duel sert de point de reprise : Sang, pouvoirs, Roses et reliques restent.
        // Morgana retrouve tous ses cristaux (acte I) et la meute se disperse.
        // morganaFinalDuelPending reste vrai : quitter depuis l'ecran de mort puis
        // CONTINUER ramene aussi au duel (InitMorganaAntagonist).
        // =====================================================================
        private const float MorganaRetryIntroStartSec = 7.5f; // saute titre, descente et longue replique (reste 2,5 s)

        private bool _deathRetriesMorganaDuel;

        /// <summary>Appele par TriggerDeath. Vrai si la mort ne doit rien effacer.</summary>
        private bool TryKeepRunForMorganaRetry()
        {
            _deathRetriesMorganaDuel = IsMorganaDuelActive();
            if (!_deathRetriesMorganaDuel) return false;

            _deathSalvagedRoses = 0;
            _deathLostRoses = 0;
            _deathLostRelics = 0;
            ClearMorganaDuelHazards();
            _state.morganaFinalDuelPending = true;
            _state.runInProgressAlive = true;
            _state.hasSavedPlayerPos = false;
            _state.EnsureValid();
            SaveGame(false);
            return true;
        }

        private void RestartMorganaDuelAfterDeath()
        {
            _deathRetriesMorganaDuel = false;
            _isDead = false;
            _showVictoryOverlay = false;

            ResetMorganaAntagonistState();
            ClearEnemies();
            ClearProjectiles();
            ClearHolyWaterZones();
            ClearRitualsAndParticles();
            CleanupDeathVisuals();
            ResetTreeClimbState();
            ResetSuperPowersState();

            _playerVelocity = Vector2.zero;
            _pointerTarget = null;
            _altarTimer = 0f;
            _pulseCooldown = 0f;
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            _dashCooldown = 0f;
            _dashCharges = GetMaxDashCharges();
            _followerRedIntensity = 0f;
            _sacrificeHitstopLeft = 0f;
            _sacrificeAftershockTimer = 0f;
            _sacZoomTimer = 0f;
            CrimsonGamepad.StopHaptics();
            CrimsonGamepad.ClearLightFlash();
            ResetHudAnimationsOnRestart();
            ResetRunTelemetry();

            TryStartMorganaFinalDuel(); // disperse la meute, replace le joueur et sauvegarde
            for (int i = 0; i < _state.girlCounts.Length; i++) _state.girlCounts[i] = 0;
            SyncCompanionVisuals(snapToPlayer: true);
            ShortenMorganaIntroForRetry();
        }

        private void ShortenMorganaIntroForRetry()
        {
            if (_morganaMode != MorganaMode.DuelIntro) return;
            _morganaModeElapsed = MorganaRetryIntroStartSec;
            _morganaIntroTitleShown = true;
            _morganaIntroDescentDone = true;
            _morganaIntroTauntBurstDone = true;
            _morganaHowToShown = true; // carte d'explication deja vue
            _morganaIntroQuoteLine1 = CrimsonLoc.Pick6(
                "Encore toi, petit vampire ?",
                "You again, little vampire?",
                "Otra vez tu, pequeno vampiro?",
                "Schon wieder du, kleiner Vampir?",
                "Ancora tu, piccolo vampiro?",
                "Tu outra vez, pequeno vampiro?");
            _morganaIntroQuoteLine2 = CrimsonLoc.Pick6(
                "Releve-toi. L'Eclipse n'en a pas fini avec toi !",
                "Get up. The Eclipse is not done with you!",
                "Levantate. El Eclipse no ha terminado contigo!",
                "Steh auf. Die Finsternis ist noch nicht fertig mit dir!",
                "Alzati. L'Eclissi non ha finito con te!",
                "Levanta-te. O Eclipse ainda nao acabou contigo!");
        }

        private static string GetMorganaRetryButtonLabel()
        {
            return CrimsonLoc.Pick6("REPRENDRE LE DUEL", "RETRY THE DUEL", "REPETIR EL DUELO", "DUELL WIEDERHOLEN", "RIPETI IL DUELLO", "REPETIR O DUELO");
        }

        private static string GetMorganaRetryKeptLine()
        {
            return CrimsonLoc.Pick6(
                "RIEN N'EST PERDU : Sang, pouvoirs, Roses et reliques gardes",
                "NOTHING LOST: Blood, powers, Roses and relics kept",
                "NADA PERDIDO: conservas Sangre, poderes, Rosas y reliquias",
                "NICHTS VERLOREN: Blut, Krafte, Rosen und Relikte bleiben",
                "NULLA E PERSO: tieni Sangue, poteri, Rose e reliquie",
                "NADA PERDIDO: manteste Sangue, poderes, Rosas e reliquias");
        }

        private static string GetMorganaRetryHintLine()
        {
            return CrimsonLoc.Pick6(
                "Le duel recommence au debut : Morgana retrouve tous ses cristaux.",
                "The duel restarts from the beginning: Morgana regains all her crystals.",
                "El duelo empieza de nuevo: Morgana recupera todos sus cristales.",
                "Das Duell beginnt von vorn: Morgana hat wieder alle Kristalle.",
                "Il duello ricomincia da capo: Morgana recupera tutti i cristalli.",
                "O duelo recomeca do inicio: Morgana recupera todos os cristais.");
        }
    }
}
