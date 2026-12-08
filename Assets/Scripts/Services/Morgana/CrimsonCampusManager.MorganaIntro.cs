using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // CHOREGRAPHIE CINEMATIQUE D'INTRO DE MORGANA (10.0s FIXES) & BANISSEMENT
        // - Beat 0 (0.0s - 1.8s) : Eclipse, ouverture du portail & carte-titre
        // - Beat 1 (1.8s - 3.5s) : Descente majestueuse & allumage des cristaux
        // - Beat 2 (3.5s - 7.5s) : Punchline 6 langues & provocation lunaire
        // - Beat 3 (7.5s - 9.4s) : Invocation d'Eclipse, scellement & Ancres
        // - Beat 4 (9.4s - 10.0s): Dezoom arene & ignition du duel (zero fuite)
        // =====================================================================
        private float _morganaIntroLetterboxBlend;
        private string _morganaIntroQuoteLine1 = "";
        private string _morganaIntroQuoteLine2 = "";
        private string _morganaIntroSubtitle = "";
        private float _morganaIntroDialogueReveal01;
        private float _morganaIntroDialogueAlpha;
        private int _morganaIntroBeat;
        private float _morganaIntroCrystalsLit01;
        private int _morganaPrevSealsForGhost;
        private float _morganaSealDamageGhostTimer;
        private int _morganaLastBrokenSealIndex = -1;

        private bool _morganaIntroTitleShown;
        private bool _morganaIntroDescentDone;
        private bool _morganaIntroTauntBurstDone;
        private bool _morganaIntroCastBoltDone;
        private bool _morganaIntroAnchorsRevealed;
        private int _morganaIntroLastCrystalLitCount;
        private float _morganaIntroSparkAccum;

        private bool IsMorganaIntroLocked()
        {
            return _morganaMode == MorganaMode.DuelIntro;
        }

        private float GetMorganaIntroProgress01()
        {
            return _morganaMode == MorganaMode.DuelIntro
                ? Mathf.Clamp01(_morganaModeElapsed / MorganaDuelIntroSec)
                : 0f;
        }

        private float GetMorganaIntroElapsedSec()
        {
            return _morganaMode == MorganaMode.DuelIntro ? _morganaModeElapsed : 0f;
        }

        private MorganaAnimPose GetCurrentMorganaAnimPose()
        {
            if (_morganaMode == MorganaMode.DuelDefeat)
                return MorganaAnimPose.DefeatDissolve;
            if (_morganaHitFlashTimer > 0.15f || _morganaStunTimer > 0f)
                return MorganaAnimPose.HitStagger;
            if (_morganaMode == MorganaMode.DuelIntro)
            {
                if (_morganaIntroBeat <= 1) return MorganaAnimPose.EntranceDescent;
                if (_morganaIntroBeat == 2) return MorganaAnimPose.PunchlineTaunt;
                return MorganaAnimPose.SpellCast;
            }
            if (_morganaMode == MorganaMode.PhaseTransition)
                return MorganaAnimPose.SpellCast;
            if (IsMorganaPreShooting())
                return MorganaAnimPose.PreShootWindup;
            if (_morganaCastPoseTimer > 0f)
                return MorganaAnimPose.SpellCast;
            if (_morganaDuelPhase >= 3)
                return MorganaAnimPose.AwakenedPhase3;
            return MorganaAnimPose.IdleHover;
        }

        private void ResetMorganaIntroAndGhostState()
        {
            _morganaIntroLetterboxBlend = 0f;
            _morganaIntroQuoteLine1 = "";
            _morganaIntroQuoteLine2 = "";
            _morganaIntroSubtitle = "";
            _morganaIntroDialogueReveal01 = 0f;
            _morganaIntroDialogueAlpha = 0f;
            _morganaIntroBeat = 0;
            _morganaIntroCrystalsLit01 = 0f;
            _morganaPrevSealsForGhost = _morganaShieldMaxSeals;
            _morganaSealDamageGhostTimer = 0f;
            _morganaLastBrokenSealIndex = -1;

            _morganaIntroTitleShown = false;
            _morganaIntroDescentDone = false;
            _morganaIntroTauntBurstDone = false;
            _morganaIntroCastBoltDone = false;
            _morganaIntroAnchorsRevealed = false;
            _morganaIntroLastCrystalLitCount = 0;
            _morganaIntroSparkAccum = 0f;
        }

        private void BanishAllEnemiesForMorganaDuel()
        {
            GetMorganaThemeColors(out Color primary, out _, out _);
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 12, primary);
                SpawnParticle(e.Pos, Vector2.zero, 0.55f, primary, ParticleKind.PerfectDodgeRing, 1.3f);
            }
            ClearEnemies();
            ClearProjectiles();
            ClearHolyWaterZones();
            _inquisitionRaidTimeLeft = 0f;
        }

        private void BeginMorganaIntroChoreography()
        {
            _morganaIntroBeat = 0;
            _morganaIntroTitleShown = false;
            _morganaIntroAnchorsRevealed = false;
            _morganaIntroDescentDone = false;
            _morganaIntroTauntBurstDone = false;
            _morganaIntroCastBoltDone = false;
            _morganaIntroLetterboxBlend = 0f;
            _morganaIntroDialogueAlpha = 0f;
            _morganaIntroDialogueReveal01 = 0f;
            _morganaIntroCrystalsLit01 = 0f;
            _morganaIntroLastCrystalLitCount = 0;
            _morganaIntroSparkAccum = 0f;

            _morganaDialogueTimer = 0f;
            _morganaDialogueText = "";
            _morganaBannerTimer = 0f;
            _morganaBannerTitle = "";

            PopulateMorganaIntroPunchlines();

            // Annule toute action en cours (dash, arbre, cible souris) et cadre le joueur face a Morgana
            if (IsPlayerClimbingOrDropping())
                ResetTreeClimbState();
            _dashTimer = 0f;
            _dashInvulnTimer = 0f;
            _pointerTarget = null;
            _playerMoving = false;

            Vector2 altar = WorldConfig.AltarPos;
            bool needSouthFrame = _playerPos.y > altar.y - 1.15f || Vector2.Distance(_playerPos, altar) > 6.8f;
            if (needSouthFrame)
            {
                Vector2[] candidates =
                {
                    altar + new Vector2(0f, -3.55f),
                    altar + new Vector2(-1.65f, -3.35f),
                    altar + new Vector2(1.65f, -3.35f),
                    altar + new Vector2(0f, -2.45f)
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (!IsPointBlocked(candidates[i].x, candidates[i].y, 0.55f))
                    {
                        _playerPos = candidates[i];
                        break;
                    }
                }
            }

            _prevPlayerPosForVel = _playerPos;
            _playerVelocity = Vector2.zero;
            _playerDir = 1;
            _facingAngle = Mathf.PI * 0.5f;
            if (_playerGo != null)
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            RefreshPlayerSprite();

            // Signal d'ouverture du portail d'Eclipse
            GetMorganaThemeColors(out Color primary, out _, out Color accent);
            Vector2 startSpot = altar + new Vector2(0f, 6.2f);
            _audio?.Play("boss_spawn");
            _crimsonFlashAlpha = 0.42f;
            TriggerShake(0.32f, 0.28f);
            SpawnParticle(startSpot, Vector2.zero, 0.90f, primary, ParticleKind.PerfectDodgeRing, 2.0f);
            SpawnParticle(altar, Vector2.zero, 0.85f, accent, ParticleKind.PerfectDodgeRing, 2.2f);
        }

        private void PopulateMorganaIntroPunchlines()
        {
            if (!_morganaIsNgPlusDuel || _morganaThemeScenario == NgPlusScenarioKind.VarehimAltar)
            {
                _morganaIntroQuoteLine1 = CrimsonLoc.Pick6(
                    "Dix billions de sang... et tu te crois deja Roi de la Nuit ?",
                    "Ten trillion blood... and you already fancy yourself King of the Night?",
                    "Diez billones de sangre... y ya te crees el Rey de la Noche?",
                    "Zehn Billionen Blut... und du haeltst dich schon fuer den Koenig der Nacht?",
                    "Dieci bilioni di sangue... e ti credi gia il Re della Notte?",
                    "Dez trilhoes de sangue... e ja te achas o Rei da Noite?");
                _morganaIntroQuoteLine2 = CrimsonLoc.Pick6(
                    "A genoux, petit vampire ! L'Eclipse scelle ton Autel - ta couronne sera ta tombe !",
                    "Kneel, little vampire! The Eclipse seals your Altar - your crown shall be your grave!",
                    "De rodillas, pequeno vampiro! El Eclipse sella tu Altar - tu corona sera tu tumba!",
                    "Auf die Knie, kleiner Vampir! Die Finsternis versiegelt deinen Altar - deine Krone wird dein Grab!",
                    "In ginocchio, piccolo vampiro! L'Eclissi sigilla il tuo Altare - la tua corona sara la tua tomba!",
                    "De joelhos, pequeno vampiro! O Eclipse sela o teu Altar - a tua coroa sera a tua tumba!");
                _morganaIntroSubtitle = CrimsonLoc.Pick6(
                    "MORGANA VERROUILLE L'ARENE  |  SOUVERAINE DE L'ECLIPSE",
                    "MORGANA LOCKS THE ARENA  |  SOVEREIGN OF THE ECLIPSE",
                    "MORGANA BLOQUEA LA ARENA  |  SOBERANA DEL ECLIPSE",
                    "MORGANA VERSIEGELT DIE ARENA  |  HERRSCHERIN DER FINSTERNIS",
                    "MORGANA SIGILLA L'ARENA  |  SOVRANA DELL'ECLISSI",
                    "MORGANA SELA A ARENA  |  SOBERANA DO ECLIPSE");
                return;
            }

            if (_morganaThemeScenario == NgPlusScenarioKind.HolyFountains)
            {
                _morganaIntroQuoteLine1 = CrimsonLoc.Pick6(
                    "Tu oses souiller mon Cloitre et defier mes Eaux Sacrees ?",
                    "You dare defile my Cloister and defy my Sacred Waters?",
                    "Te atreves a profanar mi Claustro y desafiar mis Aguas Sagradas?",
                    "Du wagst es, mein Kloster zu entweihen und meinen Heiligen Wassern zu trotzen?",
                    "Osi profanare il mio Chiostro e sfidare le mie Acque Sacre?",
                    "Ousas profanar o meu Claustro e desafiar as minhas Aguas Sagradas?");
                _morganaIntroQuoteLine2 = CrimsonLoc.Pick6(
                    "Douze Sceaux Lunaires s'abattent sur toi ! Le Cloitre noiera ton ambition !",
                    "Twelve Lunar Seals descend upon you! The Cloister shall drown your ambition!",
                    "Doce Sellos Lunares caen sobre ti! El Claustro ahogara tu ambicion!",
                    "Zwoelf Mondsiegel stuerzen auf dich herab! Das Kloster wird deinen Ehrgeiz ertraenken!",
                    "Dodici Sigilli Lunari calano su di te! Il Chiostro anneghera la tua ambizione!",
                    "Doze Selos Lunares caem sobre ti! O Claustro afogara a tua ambicao!");
                _morganaIntroSubtitle = CrimsonLoc.Pick6(
                    "MORGANA SCELLE LE CLOITRE  |  GARDIENNE DES FONTAINES",
                    "MORGANA SEALS THE CLOISTER  |  WARDEN OF THE FOUNTAINS",
                    "MORGANA SELLA EL CLAUSTRO  |  GUARDIANA DE LAS FUENTES",
                    "MORGANA VERSIEGELT DAS KLOSTER  |  HUETERIN DER BRUNNEN",
                    "MORGANA SIGILLA IL CHIOSTRO  |  GUARDIANA DELLE FONTANE",
                    "MORGANA SELA O CLAUSTRO  |  GUARDIA DAS FONTES");
                return;
            }

            if (_morganaThemeScenario == NgPlusScenarioKind.HunterSpikes)
            {
                _morganaIntroQuoteLine1 = CrimsonLoc.Pick6(
                    "Bienvenue dans mon labyrinthe d'acier et de ronces, proie pretentieuse !",
                    "Welcome to my labyrinth of steel and thorns, pretentious prey!",
                    "Bienvenido a mi laberinto de acero y espinas, presa pretenciosa!",
                    "Willkommen in meinem Labyrinth aus Stahl und Dornen, hochmuetige Beute!",
                    "Benvenuto nel mio labirinto d'acciaio e spine, preda presuntuosa!",
                    "Bem-vindo ao meu labirinto de aco e espinhos, presa presuncosa!");
                _morganaIntroQuoteLine2 = CrimsonLoc.Pick6(
                    "Ces Ruelles sont ma cage - mes douze Sceaux t'y cloueront jusqu'a l'aube !",
                    "These Alleys are my cage - my twelve Seals will pin you here until dawn!",
                    "Estos Callejones son mi jaula - mis doce Sellos te clavaran aqui hasta el alba!",
                    "Diese Gassen sind mein Kaefig - meine zwoelf Siegel nageln dich bis zum Morgengrauen fest!",
                    "Questi Vicoli sono la mia gabbia - i miei dodici Sigilli ti inchioderanno qui fino all'alba!",
                    "Estes Becos sao a minha jaula - os meus doze Selos vao prender-te aqui ate a alvorada!");
                _morganaIntroSubtitle = CrimsonLoc.Pick6(
                    "MORGANA REFERME LES RUELLES  |  MAITRESSE DES RONCES",
                    "MORGANA CLOSES THE ALLEYS  |  MISTRESS OF THORNS",
                    "MORGANA CIERRA LOS CALLEJONES  |  SENORA DE LAS ESPINAS",
                    "MORGANA SCHLIESST DIE GASSEN  |  HERRIN DER DORNEN",
                    "MORGANA CHIUDE I VICOLI  |  SIGNORA DELLE SPINE",
                    "MORGANA FECHA OS BECOS  |  SENHORA DOS ESPINHOS");
                return;
            }

            // Ballroom (SolarRays)
            _morganaIntroQuoteLine1 = CrimsonLoc.Pick6(
                "Une derniere valse sous le feu de l'Aube, usurpateur de la Lune ?",
                "One last waltz beneath the fire of Dawn, usurper of the Moon?",
                "Un ultimo vals bajo el fuego del Alba, usurpador de la Luna?",
                "Ein letzter Walzer im Feuer der Daemmerung, Usurpator des Mondes?",
                "Un ultimo valzer sotto il fuoco dell'Alba, usurpatore della Luna?",
                "Uma ultima valsa sob o fogo da Alvorada, usurpador da Lua?");
            _morganaIntroQuoteLine2 = CrimsonLoc.Pick6(
                "Je suis l'Avatar du Jour Rouge ! Mes douze Sceaux reduiront ton regne en cendres !",
                "I am the Avatar of the Red Day! My twelve Seals will burn your reign to ashes!",
                "Soy el Avatar del Dia Rojo! Mis doce Sellos reduciran tu reino a cenizas!",
                "Ich bin der Avatar des Roten Tages! Meine zwoelf Siegel verbrennen dein Reich zu Asche!",
                "Sono l'Avatar del Giorno Rosso! I miei dodici Sigilli ridurranno il tuo regno in cenere!",
                "Eu sou o Avatar do Dia Vermelho! Os meus doze Selos reduzirao o teu reino a cinzas!");
            _morganaIntroSubtitle = CrimsonLoc.Pick6(
                "MORGANA EMBRASE LA SALLE DE BAL  |  AVATAR DE L'AUBE",
                "MORGANA IGNITES THE BALLROOM  |  AVATAR OF DAWN",
                "MORGANA ENCIENDE EL SALON DE BAILE  |  AVATAR DEL ALBA",
                "MORGANA ENTFACHT DEN BALLSAAL  |  AVATAR DER DAEMMERUNG",
                "MORGANA INFIAMMA LA SALA DA BALLO  |  AVATAR DELL'ALBA",
                "MORGANA INCENDEIA O SALAO DE BAILE  |  AVATAR DA ALVORADA");
        }

        private void UpdateMorganaIntroChoreography(float realDt)
        {
            _morganaModeElapsed += realDt;
            _altarTimer = 0f;
            if (_altarChargeSr != null) _altarChargeSr.enabled = false;

            float tSec = _morganaModeElapsed;
            Vector2 altar = WorldConfig.AltarPos;
            Vector2 startSpot = altar + new Vector2(0f, 6.2f);
            _morganaPos = startSpot;
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);

            // Bandes cinematographiques (0..0.85s entree, maintien, 9.15..10.0s retrait)
            if (tSec < 0.85f)
                _morganaIntroLetterboxBlend = EaseOutCubic(Mathf.Clamp01(tSec / 0.85f));
            else if (tSec <= 9.15f)
                _morganaIntroLetterboxBlend = 1f;
            else
                _morganaIntroLetterboxBlend = 1f - EaseOutCubic(Mathf.Clamp01((tSec - 9.15f) / 0.85f));

            // Beat 0 (0.0s - 1.8s) : Eclipse & carte-titre + etincelles du portail
            _morganaIntroBeat = 0;
            if (!_morganaIntroTitleShown && tSec >= 0.30f)
            {
                _morganaIntroTitleShown = true;
                string kicker = _morganaIsNgPlusDuel
                    ? CrimsonLoc.Pick6(
                        "BOSS FINAL - NEW GAME+",
                        "FINAL BOSS - NEW GAME+",
                        "JEFE FINAL - NEW GAME+",
                        "ENDBOSS - NEW GAME+",
                        "BOSS FINALE - NEW GAME+",
                        "CHEFE FINAL - NEW GAME+")
                    : CrimsonLoc.Pick6(
                        "BOSS FINAL",
                        "FINAL BOSS",
                        "JEFE FINAL",
                        "ENDBOSS",
                        "BOSS FINALE",
                        "CHEFE FINAL");
                string sub = _morganaIsNgPlusDuel
                    ? CrimsonLoc.Pick6(
                        "12 SCEAUX LUNAIRES  |  L'ECLIPSE S'ABAT",
                        "12 LUNAR SEALS  |  THE ECLIPSE FALLS",
                        "12 SELLOS LUNARES  |  CAE EL ECLIPSE",
                        "12 MONDSIEGEL  |  DIE FINSTERNIS SENKT SICH",
                        "12 SIGILLI LUNARI  |  CALA L'ECLISSI",
                        "12 SELOS LUNARES  |  O ECLIPSE CAI")
                    : CrimsonLoc.Pick6(
                        "6 SCEAUX LUNAIRES  |  L'ECLIPSE S'ABAT",
                        "6 LUNAR SEALS  |  THE ECLIPSE FALLS",
                        "6 SELLOS LUNARES  |  CAE EL ECLIPSE",
                        "6 MONDSIEGEL  |  DIE FINSTERNIS SENKT SICH",
                        "6 SIGILLI LUNARI  |  CALA L'ECLISSI",
                        "6 SELOS LUNARES  |  O ECLIPSE CAI");
                ShowMorganaBanner(kicker, GetMorganaBossTitle(), sub, 2.7f, 1);
            }

            if (tSec < 3.4f)
            {
                _morganaIntroSparkAccum += realDt;
                if (_morganaIntroSparkAccum >= 0.18f)
                {
                    _morganaIntroSparkAccum = 0f;
                    Vector2 sparkPos = startSpot + UnityEngine.Random.insideUnitCircle * 1.85f + Vector2.up * 0.4f;
                    SpawnBurst(sparkPos, 3, UnityEngine.Random.value < 0.5f ? primary : accent);
                }
            }

            // Beat 1 (1.8s - 3.5s) : Descente majestueuse & allumage sequentiel des cristaux
            if (tSec >= 1.8f)
            {
                _morganaIntroBeat = 1;
                if (!_morganaIntroDescentDone)
                {
                    _morganaIntroDescentDone = true;
                    _audio?.Play("boss_seraphina_teleport");
                    SpawnParticle(startSpot, Vector2.zero, 1.15f, primary, ParticleKind.AscensionBeam, 1.75f);
                    SpawnParticle(startSpot, Vector2.zero, 0.85f, accent, ParticleKind.PerfectDodgeRing, 2.25f);
                    SpawnBurst(startSpot + Vector2.up * 0.9f, 22, primary);
                    SpawnBurst(startSpot + Vector2.up * 0.6f, 14, secondary);
                    TriggerShake(0.32f, 0.30f);
                }
            }

            _morganaIntroCrystalsLit01 = tSec < 2.2f ? 0f : Mathf.Clamp01((tSec - 2.2f) / 1.3f);
            int maxSeals = Mathf.Max(1, _morganaShieldMaxSeals);
            int litNow = Mathf.Clamp(Mathf.CeilToInt(_morganaIntroCrystalsLit01 * maxSeals), 0, maxSeals);
            if (litNow > _morganaIntroLastCrystalLitCount)
            {
                for (int idx = _morganaIntroLastCrystalLitCount; idx < litNow; idx++)
                {
                    float baseAng = _morganaAnimT * 2.2f + idx * (Mathf.PI * 2f / maxSeals);
                    Vector2 cPos = startSpot + new Vector2(Mathf.Cos(baseAng) * 1.75f, 0.78f + Mathf.Sin(baseAng) * 1.14f);
                    if (idx < _morganaCrystalGos.Count && _morganaCrystalGos[idx] != null && _morganaCrystalGos[idx].activeSelf)
                    {
                        Vector3 p = _morganaCrystalGos[idx].transform.position;
                        cPos = new Vector2(p.x, p.y);
                    }
                    SpawnBurst(cPos, 6, accent);
                }
                if (_morganaIntroLastCrystalLitCount == 0 || litNow == maxSeals)
                    _audio?.Play("mystery_chime");
                _morganaIntroLastCrystalLitCount = litNow;
            }

            // Beat 2 (3.5s - 7.5s) : Punchline & provocation
            if (tSec >= 3.5f)
            {
                _morganaIntroBeat = 2;
                if (!_morganaIntroTauntBurstDone)
                {
                    _morganaIntroTauntBurstDone = true;
                    _audio?.Play("morgana_orb_cast");
                    SpawnBurst(startSpot + new Vector2(-0.55f, 1.15f), 14, accent);
                    SpawnParticle(startSpot + Vector2.up * 0.8f, Vector2.zero, 0.65f, primary, ParticleKind.PerfectDodgeRing, 1.45f);
                }
            }

            // Alpha & machine a ecrire du dialogue cinematique (2.9s..9.35s)
            if (tSec < 2.9f)
                _morganaIntroDialogueAlpha = 0f;
            else if (tSec < 3.5f)
                _morganaIntroDialogueAlpha = Mathf.Clamp01((tSec - 2.9f) / 0.6f);
            else if (tSec <= 8.8f)
                _morganaIntroDialogueAlpha = 1f;
            else if (tSec < 9.35f)
                _morganaIntroDialogueAlpha = 1f - Mathf.Clamp01((tSec - 8.8f) / 0.55f);
            else
                _morganaIntroDialogueAlpha = 0f;

            if (tSec < 3.3f)
                _morganaIntroDialogueReveal01 = 0f;
            else if (tSec < 5.1f)
                _morganaIntroDialogueReveal01 = 0.5f * Mathf.Clamp01((tSec - 3.3f) / 1.8f);
            else if (tSec < 5.5f)
                _morganaIntroDialogueReveal01 = 0.5f;
            else if (tSec < 7.4f)
                _morganaIntroDialogueReveal01 = 0.5f + 0.5f * Mathf.Clamp01((tSec - 5.5f) / 1.9f);
            else
                _morganaIntroDialogueReveal01 = 1f;

            // Beat 3 (7.5s - 9.4s) : Invocation d'Eclipse, scellement de l'Autel & Ancres
            if (tSec >= 7.5f)
            {
                _morganaIntroBeat = 3;
                if (!_morganaIntroCastBoltDone && tSec >= 7.6f)
                {
                    _morganaIntroCastBoltDone = true;
                    SpawnMorganaBloodStrikeBeam(startSpot + Vector2.up * 1.1f, altar + Vector2.up * 0.35f, primary, secondary, 0.95f);
                    _audio?.Play("varehim_altar_seal");
                    TriggerShake(0.30f, 0.28f);
                    _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.34f);
                    SpawnBurst(altar + Vector2.up * 0.45f, 22, primary);
                    SpawnParticle(altar, Vector2.zero, 0.85f, accent, ParticleKind.PerfectDodgeRing, 2.3f);
                }
                if (!_morganaIntroAnchorsRevealed && tSec >= 7.9f)
                {
                    _morganaIntroAnchorsRevealed = true;
                    SpawnMorganaEclipseAnchorsForPhase(1);
                }
            }

            // Beat 4 (9.4s - 10.0s) : Ignition du combat
            if (tSec >= 9.4f)
                _morganaIntroBeat = 4;

            // Materialisation & levitation de Morgana
            float bossAlpha = tSec < 1.2f ? 0f : EaseOutCubic(Mathf.Clamp01((tSec - 1.2f) / 1.4f));
            float extraLift = 0f;
            if (tSec < 3.2f)
            {
                float descT = tSec < 1.2f ? 0f : EaseOutCubic(Mathf.Clamp01((tSec - 1.2f) / 2.0f));
                extraLift = Mathf.Lerp(4.6f, 0f, descT);
            }
            else if (tSec >= 7.5f && tSec < 9.4f)
            {
                float castT = Mathf.Clamp01((tSec - 7.5f) / 1.9f);
                extraLift = Mathf.Sin(castT * Mathf.PI) * 0.65f;
            }

            UpdateMorganaDuelVisuals(realDt, bossAlpha, extraLift);

            if (tSec >= MorganaDuelIntroSec)
            {
                _morganaMode = MorganaMode.DuelActive;
                _morganaModeElapsed = 0f;
                _morganaIntroLetterboxBlend = 0f;
                _morganaIntroDialogueAlpha = 0f;
                _morganaIntroCrystalsLit01 = 1f;
                _pointerTarget = null;
                _playerMoving = false;
                _dashTimer = 0f;
                _dashInvulnTimer = 0f;

                if (!_morganaIntroAnchorsRevealed)
                {
                    _morganaIntroAnchorsRevealed = true;
                    SpawnMorganaEclipseAnchorsForPhase(1);
                }

                _audio?.Play("wolf_boss_shockwave");
                TriggerShake(0.34f, 0.34f);
                SpawnBurst(_morganaPos + Vector2.up * 0.8f, 26, primary);
                SpawnBurst(_morganaPos + Vector2.up * 0.6f, 18, accent);
                SpawnParticle(_morganaPos, Vector2.zero, 0.90f, primary, ParticleKind.PerfectDodgeRing, 2.8f);
                EnsureMorganaArenaCrowdPopulated();
            }
        }

        private float GetMorganaIntroCameraZoomOffset()
        {
            float tSec = _morganaModeElapsed;
            if (tSec < 1.2f)
                return Mathf.Lerp(0f, -0.16f, EaseOutCubic(Mathf.Clamp01(tSec / 1.2f)));
            if (tSec < 8.6f)
                return -0.16f;
            return Mathf.Lerp(-0.16f, 0.16f, EaseOutCubic(Mathf.Clamp01((tSec - 8.6f) / 1.4f)));
        }

        private Vector2 GetMorganaIntroCameraFocusPos(Vector2 defaultPos)
        {
            float tSec = _morganaModeElapsed;
            Vector2 altar = WorldConfig.AltarPos;
            Vector2 bossFrame = Vector2.Lerp(altar, _morganaPos, 0.68f);
            if (tSec >= 7.5f && tSec < 8.6f)
            {
                float sealShift = Mathf.Sin(Mathf.Clamp01((tSec - 7.5f) / 1.1f) * Mathf.PI);
                bossFrame = Vector2.Lerp(bossFrame, Vector2.Lerp(altar, _morganaPos, 0.42f), sealShift * 0.55f);
            }

            float focusW;
            if (tSec < 1.2f)
                focusW = EaseOutCubic(Mathf.Clamp01(tSec / 1.2f));
            else if (tSec < 8.6f)
                focusW = 1f;
            else
                focusW = 1f - EaseOutCubic(Mathf.Clamp01((tSec - 8.6f) / 1.4f));

            return Vector2.Lerp(defaultPos, bossFrame, focusW * 0.90f);
        }
    }
}
