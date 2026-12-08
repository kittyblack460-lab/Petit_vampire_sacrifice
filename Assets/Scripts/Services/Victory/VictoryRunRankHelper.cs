using System;
using UnityEngine;

namespace CrimsonCampus
{
    internal struct VictorySummaryData
    {
        public string RankGrade;
        public Color RankColor;
        public string RankSubtitle;
        public bool IsNewBestTime;
        public bool IsNewBestBlood;
        public int ExtraMapsCleared;
        public string Title;
        public string Subtitle;
        public string RewardBadge;
        public string RewardDesc;
    }

    internal struct VictoryStatTileData
    {
        public string IconKey;
        public string Label;
        public string Value;
        public string Subtext;
        public Color ValueColor;
    }

    /// <summary>
    /// Evaluates the player's victorious run to compute the Royal Rank grade (S+, S, A, B),
    /// post-game extra-map progress, and 6-language localized victory copy/labels for all 4 endings.
    /// Zero emoji; pure deterministic calculation.
    /// </summary>
    internal static class VictoryRunRankHelper
    {
        public static VictorySummaryData Evaluate(
            SaveState state,
            VictoryEndingKind ending,
            bool newBestTime,
            bool newBestBlood)
        {
            VictorySummaryData data = new VictorySummaryData
            {
                IsNewBestTime = newBestTime,
                IsNewBestBlood = newBestBlood,
                ExtraMapsCleared = CountExtraMapsCleared(state)
            };

            ComputeRoyalRank(state, newBestTime, out data.RankGrade, out data.RankColor, out data.RankSubtitle);
            PopulateEndingCopy(ending, out data.Title, out data.Subtitle, out data.RewardBadge, out data.RewardDesc);
            return data;
        }

        public static int CountExtraMapsCleared(SaveState state)
        {
            if (state == null) return 0;
            return (state.mapCloisterCompleted ? 1 : 0)
                 + (state.mapAlleysCompleted ? 1 : 0)
                 + (state.mapBallroomCompleted ? 1 : 0);
        }

        public static string GetRankHeaderLabel()
        {
            return CrimsonLoc.Pick6(
                "RANG ROYAL DE LA RUN", "ROYAL RUN RANK", "RANGO REAL DE PARTIDA",
                "KONIGLICHER LAUFRANG", "RANGO REALE DELLA RUN", "CLASSIFICACAO REAL");
        }

        public static string GetNewBestTimeBadge()
        {
            return CrimsonLoc.Pick6(
                "NOUVEAU RECORD TEMPS !", "NEW BEST TIME!", "NUEVO RECORD TIEMPO!",
                "NEUE BESTZEIT!", "NUOVO RECORD TEMPO!", "NOVO RECORDE TEMPO!");
        }

        public static string GetNewBestBloodBadge()
        {
            return CrimsonLoc.Pick6(
                "RECORD SANG !", "NEW BLOOD RECORD!", "RECORD SANGRE!",
                "BLUT-REKORD!", "RECORD SANGUE!", "RECORDE SANGUE!");
        }

        public static string GetEternalNightActiveToast()
        {
            return CrimsonLoc.Pick6(
                "NUIT ETERNELLE ACTIVE", "ETERNAL NIGHT ACTIVE", "NOCHE ETERNA ACTIVA",
                "EWIGE NACHT AKTIV", "NOTTE ETERNA ATTIVA", "NOITE ETERNA ATIVA");
        }

        public static string GetOverlayHintText(bool usingGamepad)
        {
            if (usingGamepad)
            {
                string ok = CrimsonGamepadLabels.Confirm();
                string back = CrimsonGamepadLabels.CancelShort();
                return CrimsonLoc.Pick6(
                    $"[STICK / CROIX] Naviguer   |   [{ok}] Selectionner   |   [{back}] Continuer",
                    $"[STICK / D-PAD] Navigate   |   [{ok}] Select   |   [{back}] Continue",
                    $"[STICK / CRUZ] Navegar   |   [{ok}] Seleccionar   |   [{back}] Continuar",
                    $"[STICK / KREUZ] Navigieren   |   [{ok}] Auswahlen   |   [{back}] Weiter",
                    $"[STICK / CROCE] Naviga   |   [{ok}] Seleziona   |   [{back}] Continua",
                    $"[STICK / D-PAD] Navegar   |   [{ok}] Selecionar   |   [{back}] Continuar");
            }

            return CrimsonLoc.Pick6(
                "[FLECHES / SOURIS] Naviguer   |   [ENTREE] Selectionner   |   [ECHAP] Continuer",
                "[ARROWS / MOUSE] Navigate   |   [ENTER] Select   |   [ESC] Continue",
                "[FLECHAS / RATON] Navegar   |   [ENTER] Seleccionar   |   [ESC] Continuar",
                "[PFEILE / MAUS] Navigieren   |   [ENTER] Auswahlen   |   [ESC] Weiter",
                "[FRECCE / MOUSE] Naviga   |   [INVIO] Seleziona   |   [ESC] Continua",
                "[SETAS / MOUSE] Navegar   |   [ENTER] Selecionar   |   [ESC] Continuar");
        }

        public static string GetActionButtonLabel(int actionIdx, int extraMapsCleared)
        {
            switch (actionIdx)
            {
                case 0:
                    return CrimsonLoc.Pick6(
                        $"POST-GAME : 3 CARTES EXTRA ({extraMapsCleared}/3)",
                        $"POST-GAME: 3 EXTRA MAPS ({extraMapsCleared}/3)",
                        $"POST-GAME: 3 MAPAS EXTRA ({extraMapsCleared}/3)",
                        $"POST-GAME: 3 EXTRAKARTEN ({extraMapsCleared}/3)",
                        $"POST-GAME: 3 MAPPE EXTRA ({extraMapsCleared}/3)",
                        $"POS-JOGO: 3 MAPAS EXTRAS ({extraMapsCleared}/3)");
                case 1:
                    return CrimsonLoc.Pick6(
                        "ARMOIRE : EQUIPER RECOMPENSE",
                        "WARDROBE: EQUIP REWARD",
                        "ARMARIO: EQUIPAR RECOMPENSA",
                        "GARDEROBE: BELOHNUNG ANLEGEN",
                        "GUARDAROBA: EQUIPAGGIA PREMIO",
                        "GUARDA-ROUPA: EQUIPAR PREMIO");
                case 2:
                    return CrimsonLoc.Pick6(
                        "CONTINUER (NUIT ETERNELLE)",
                        "CONTINUE (ETERNAL NIGHT)",
                        "CONTINUAR (NOCHE ETERNA)",
                        "WEITER (EWIGE NACHT)",
                        "CONTINUA (NOTTE ETERNA)",
                        "CONTINUAR (NOITE ETERNA)");
                case 3:
                    return CrimsonLoc.Pick6(
                        "REVOIR L'ANIMATION",
                        "REPLAY ANIMATION",
                        "VER ANIMACION",
                        "ANIMATION WIEDERHOLEN",
                        "RIVEDI ANIMAZIONE",
                        "REVER ANIMACAO");
                default:
                    return CrimsonLoc.Pick6(
                        "NOUVELLE PARTIE",
                        "NEW GAME",
                        "NUEVA PARTIDA",
                        "NEUES SPIEL",
                        "NUOVA PARTITA",
                        "NOVO JOGO");
            }
        }

        public static VictoryStatTileData BuildStatTile(
            int tileIndex,
            SaveState state,
            VictorySummaryData summary,
            float countT,
            string formattedRunTime,
            string formattedTotalTime)
        {
            switch (tileIndex)
            {
                case 0:
                    return new VictoryStatTileData
                    {
                        IconKey = "hourglass",
                        Label = CrimsonLoc.Pick6("TEMPS DE RUN", "RUN TIME", "TIEMPO PARTIDA", "LAUFZEIT", "TEMPO RUN", "TEMPO PARTIDA"),
                        Value = formattedRunTime,
                        Subtext = CrimsonLoc.Pick6(
                            $"Total : {formattedTotalTime}", $"Total: {formattedTotalTime}", $"Total: {formattedTotalTime}",
                            $"Gesamt: {formattedTotalTime}", $"Totale: {formattedTotalTime}", $"Total: {formattedTotalTime}"),
                        ValueColor = summary.IsNewBestTime ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#fff3e2")
                    };

                case 1:
                {
                    string lifeStr = GameCatalog.FormatNumber(state.lifetimeBlood);
                    return new VictoryStatTileData
                    {
                        IconKey = "blood",
                        Label = CrimsonLoc.Pick6("SANG DE LA RUN", "RUN BLOOD", "SANGRE PARTIDA", "LAUF-BLUT", "SANGUE RUN", "SANGUE PARTIDA"),
                        Value = GameCatalog.FormatNumber(state.runBlood * countT),
                        Subtext = CrimsonLoc.Pick6(
                            $"A vie : {lifeStr}", $"Lifetime: {lifeStr}", $"Total: {lifeStr}",
                            $"Gesamt: {lifeStr}", $"Totale: {lifeStr}", $"Total: {lifeStr}"),
                        ValueColor = summary.IsNewBestBlood ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#fb7185")
                    };
                }

                case 2:
                {
                    int runs = Math.Max(1, state.totalRuns + 1);
                    return new VictoryStatTileData
                    {
                        IconKey = "ascend",
                        Label = CrimsonLoc.Pick6("ASCENSIONS", "ASCENSIONS", "ASCENSIONES", "AUFSTIEGE", "ASCENSIONI", "ASCENSOES"),
                        Value = Mathf.RoundToInt(state.semesters * countT).ToString(),
                        Subtext = CrimsonLoc.Pick6(
                            $"Runs : {runs}", $"Runs: {runs}", $"Partidas: {runs}",
                            $"Laufe: {runs}", $"Run: {runs}", $"Partidas: {runs}"),
                        ValueColor = GameCatalog.Hex("#f2cc72")
                    };
                }

                case 3:
                {
                    int relics = CrimsonBalance.CalcTotalMetaLevelsBought(state);
                    int extra = summary.ExtraMapsCleared;
                    return new VictoryStatTileData
                    {
                        IconKey = "chalice",
                        Label = CrimsonLoc.Pick6("RELIQUES", "RELICS", "RELIQUIAS", "RELIKTE", "RELIQUIE", "RELIQUIAS"),
                        Value = Mathf.RoundToInt(relics * countT).ToString(),
                        Subtext = CrimsonLoc.Pick6(
                            $"Cartes Extra : {extra}/3", $"Extra Maps: {extra}/3", $"Mapas Extra: {extra}/3",
                            $"Extrakarten: {extra}/3", $"Mappe Extra: {extra}/3", $"Mapas Extras: {extra}/3"),
                        ValueColor = GameCatalog.Hex("#e2c4ff")
                    };
                }

                case 4:
                {
                    int totalMissions = GameCatalog.StoryMissions != null ? GameCatalog.StoryMissions.Length : 30;
                    int contracts = state.completedRunContracts;
                    return new VictoryStatTileData
                    {
                        IconKey = "grimoire",
                        Label = CrimsonLoc.Pick6("MISSIONS", "MISSIONS", "MISIONES", "MISSIONEN", "MISSIONI", "MISSOES"),
                        Value = $"{Mathf.RoundToInt(state.completedStoryMissions * countT)}/{totalMissions}",
                        Subtext = CrimsonLoc.Pick6(
                            $"Contrats : {contracts}", $"Contracts: {contracts}", $"Contratos: {contracts}",
                            $"Vertrage: {contracts}", $"Contratti: {contracts}", $"Contratos: {contracts}"),
                        ValueColor = GameCatalog.Hex("#fff3e2")
                    };
                }

                default:
                    return new VictoryStatTileData
                    {
                        IconKey = "prestige",
                        Label = CrimsonLoc.Pick6("ROSES", "ROSES", "ROSAS", "ROSEN", "ROSE", "ROSAS"),
                        Value = Mathf.RoundToInt(state.roses * countT).ToString(),
                        Subtext = CrimsonLoc.Pick6(
                            $"Cumul : {state.lifetimeRoses}", $"Lifetime: {state.lifetimeRoses}", $"Total: {state.lifetimeRoses}",
                            $"Gesamt: {state.lifetimeRoses}", $"Totale: {state.lifetimeRoses}", $"Total: {state.lifetimeRoses}"),
                        ValueColor = GameCatalog.Hex("#fda4af")
                    };
            }
        }

        private static void ComputeRoyalRank(
            SaveState state,
            bool newBestTime,
            out string grade,
            out Color color,
            out string subtitle)
        {
            float runSec = state != null ? Mathf.Max(0f, state.runSurvivalTimeSec) : 0f;
            int missions = state != null ? state.completedStoryMissions : 0;
            int relics = state != null ? CrimsonBalance.CalcTotalMetaLevelsBought(state) : 0;
            double runBlood = state != null ? state.runBlood : 0.0;

            int score = 0;
            if (runSec > 1f && runSec <= 480f) score += 55;
            else if (runSec > 1f && runSec <= 720f) score += 42;
            else if (runSec > 1f && runSec <= 900f) score += 32;
            else if (runSec <= 1500f) score += 20;
            else score += 8;

            if (missions >= 25) score += 30;
            else if (missions >= 20) score += 22;
            else if (missions >= 12) score += 12;
            else if (missions >= 5) score += 6;

            if (relics >= 20) score += 10;
            else if (relics >= 10) score += 6;
            else if (relics >= 4) score += 3;

            if (runBlood >= 1e13) score += 10;
            else if (runBlood >= 1e12) score += 6;
            else if (runBlood >= 1e11) score += 3;

            bool isFirstVictory = newBestTime || (state != null && !state.victoryModalDismissed);

            if ((runSec > 1f && runSec <= 480f) || (missions >= 25 && runSec <= 720f) || score >= 95)
            {
                grade = "S+";
                color = GameCatalog.Hex("#fde047");
                subtitle = CrimsonLoc.Pick6(
                    "SOUVERAIN LEGENDAIRE", "LEGENDARY SOVEREIGN", "SOBERANO LEGENDARIO",
                    "LEGENDARER HERRSCHER", "SOVRANO LEGGENDARIO", "SOBERANO LENDARIO");
            }
            else if ((runSec > 1f && runSec <= 900f) || missions >= 20 || score >= 72)
            {
                grade = "S";
                color = GameCatalog.Hex("#f2cc72");
                subtitle = CrimsonLoc.Pick6(
                    "MONARQUE IMPERIAL", "IMPERIAL MONARCH", "MONARCA IMPERIAL",
                    "KAISERLICHER MONARCH", "MONARCA IMPERIALE", "MONARCA IMPERIAL");
            }
            else if (isFirstVictory || runSec <= 1500f || score >= 48)
            {
                grade = "A";
                color = GameCatalog.Hex("#fb7185");
                subtitle = CrimsonLoc.Pick6(
                    "SEIGNEUR DE LA NUIT", "LORD OF THE NIGHT", "SENOR DE LA NOCHE",
                    "HERR DER NACHT", "SIGNORE DELLA NOTTE", "SENHOR DA NOITE");
            }
            else
            {
                grade = "B";
                color = GameCatalog.Hex("#c084fc");
                subtitle = CrimsonLoc.Pick6(
                    "MAITRE DES OMBRES", "MASTER OF SHADOWS", "MAESTRO DE LAS SOMBRAS",
                    "MEISTER DER SCHATTEN", "MAESTRO DELLE OMBRE", "MESTRE DAS SOMBRAS");
            }
        }

        private static void PopulateEndingCopy(
            VictoryEndingKind ending,
            out string title,
            out string subtitle,
            out string rewardBadge,
            out string rewardDesc)
        {
            switch (ending)
            {
                case VictoryEndingKind.CloisterBloodFountains:
                    title = CrimsonLoc.Pick6(
                        "SORTILEGE DES FONTAINES BRISE !", "FOUNTAIN CURSE SHATTERED!", "HECHIZO DE LAS FUENTES ROTO!",
                        "BRUNNENFLUCH GEBROCHEN!", "INCANTESIMO DELLE FONTANE SPEZZATO!", "FEITICO DAS FONTES QUEBRADO!");
                    subtitle = CrimsonLoc.Pick6(
                        "COMPAGNON DEBLOQUE : NIGHTMARE", "COMPANION UNLOCKED: NIGHTMARE", "COMPANERO DESBLOQUEADO: NIGHTMARE",
                        "GEFAHRTE FREIGESCHALTET: NIGHTMARE", "COMPAGNO SBLOCCATO: NIGHTMARE", "COMPANHEIRO DESBLOQUEADO: NIGHTMARE");
                    rewardBadge = CrimsonLoc.Pick6(
                        "NIGHTMARE (+5% SANG)", "NIGHTMARE (+5% BLOOD)", "NIGHTMARE (+5% SANGRE)",
                        "NIGHTMARE (+5% BLUT)", "NIGHTMARE (+5% SANGUE)", "NIGHTMARE (+5% SANGUE)");
                    rewardDesc = CrimsonLoc.Pick6(
                        "Nightmare (chat noir aux yeux rouges) vous suit partout et confere +5% de Sang permanent !",
                        "Nightmare (black cat with crimson eyes) follows you everywhere and grants +5% Blood permanently!",
                        "Nightmare (gato negro de ojos rojos) te acompana en todos los mapas y da +5% de Sangre permanente!",
                        "Nightmare (schwarze Katze mit roten Augen) folgt dir uberall hin und gewahrt dauerhaft +5% Blut!",
                        "Nightmare (gatto nero dagli occhi rossi) ti segue in ogni mappa e dona +5% di Sangue permanente!",
                        "Nightmare (gato preto de olhos vermelhos) segue voce em todos os mapas e da +5% de Sangue!");
                    break;

                case VictoryEndingKind.AlleysBlackRoses:
                    title = CrimsonLoc.Pick6(
                        "SORTILEGE DES PIQUES BRISE !", "SPIKE CURSE SHATTERED!", "HECHIZO DE LOS PICOS ROTO!",
                        "STACHELFLUCH GEBROCHEN!", "INCANTESIMO DEGLI SPUNTONI SPEZZATO!", "FEITICO DOS ESPINHOS QUEBRADO!");
                    subtitle = CrimsonLoc.Pick6(
                        "ESCORTE DE CHAUVES-SOURIS DEBLOQUEE", "BAT ENTOURAGE UNLOCKED", "SEQUITO DE MURCIELAGOS DESBLOQUEADO",
                        "FLEDERMAUS-GEFOLGE FREIGESCHALTET", "SCORTA DI PIPISTRELLI SBLOCCATA", "ESCOLTA DE MORCEGOS DESBLOQUEADA");
                    rewardBadge = CrimsonLoc.Pick6(
                        "3 CHAUVES-SOURIS (+3% VIT.)", "3 ROYAL BATS (+3% SPD)", "3 MURCIELAGOS (+3% VEL.)",
                        "3 FLEDERMAUSE (+3% TEMPO)", "3 PIPISTRELLI (+3% VEL.)", "3 MORCEGOS (+3% VEL.)");
                    rewardDesc = CrimsonLoc.Pick6(
                        "Des roses noires fleurissent partout — 3 chauves-souris royales vous escortent (+3% Vitesse) !",
                        "Black roses bloom across the floor — 3 royal bats orbit you permanently (+3% Speed)!",
                        "Brotan rosas negras del piso — 3 murcielagos reales te escoltan (+3% Velocidad)!",
                        "Schwarze Rosen bluhen auf dem Boden — 3 konigliche Fledermause umkreisen dich (+3% Tempo)!",
                        "Rose nere sbocciano sul pavimento — 3 pipistrelli reali ti scortano (+3% Velocita)!",
                        "Rosas negras florescem no chao — 3 morcegos reais escoltam voce (+3% Velocidade)!");
                    break;

                case VictoryEndingKind.BallroomSolarAscension:
                    title = CrimsonLoc.Pick6(
                        "SOUVERAIN DU JOUR ET DE LA NUIT !", "LORD OF DAY AND NIGHT!", "SOBERANO DEL DIA Y LA NOCHE!",
                        "HERRSCHER UBER TAG UND NACHT!", "SOVRANO DEL GIORNO E DELLA NOTTE!", "SOBERANO DO DIA E DA NOITE!");
                    subtitle = CrimsonLoc.Pick6(
                        "FINAL ULTIME — COSTUME DORE GOTHIQUE", "GRAND FINALE — GOLDEN GOTHIC SUIT", "FINAL DEFINITIVO — TRAJE DORADO GOTICO",
                        "GROSSES FINALE — GOLDENER GOTIK-ANZUG", "FINALE SUPREMO — ABITO GOTICO DORATO", "GRANDE FINAL — TRAJE DOURADO GOTICO");
                    rewardBadge = CrimsonLoc.Pick6(
                        "MARCHE AU SOLEIL", "DAYLIGHT WALK", "PASEO SOLAR",
                        "TAGESLICHT-WANDEL", "CAMMINO SOLARE", "CAMINHADA SOLAR");
                    rewardDesc = CrimsonLoc.Pick6(
                        "Vous avez absorbe le soleil ! Costume Dore Gothique debloque — marchez meme en plein jour !",
                        "You absorbed the sun! Golden Gothic Suit unlocked — you can walk freely even in broad daylight!",
                        "Absorbiste el sol! Traje Dorado Gotico desbloqueado — ahora puedes salir incluso de dia!",
                        "Du hast die Sonne absorbiert! Goldener Gotik-Anzug freigeschaltet — wandle sogar bei Tageslicht!",
                        "Hai assorbito il sole! Abito Gotico Dorato sbloccato — puoi camminare persino in pieno giorno!",
                        "Voce absorveu o sol! Traje Dourado Gotico desbloqueado — caminhe ate a luz do dia!");
                    break;

                default: // MorganaKingCoronation
                    title = CrimsonLoc.Pick6(
                        "LE ROI DES VAMPIRES !", "THE VAMPIRE KING!", "EL REY DE LOS VAMPIROS!",
                        "DER VAMPIRKONIG!", "IL RE DEI VAMPIRI!", "O REI DOS VAMPIROS!");
                    subtitle = CrimsonLoc.Pick6(
                        "COURONNE & CAPE ROYALE DEBLOQUEES", "ROYAL CROWN & CAPE UNLOCKED", "CORONA Y CAPA REAL DESBLOQUEADAS",
                        "KONIGSKRONE & UMHANG FREIGESCHALTET", "CORONA E MANTELLO REALE SBLOCCATI", "COROA E CAPA REAL DESBLOQUEADAS");
                    rewardBadge = CrimsonLoc.Pick6(
                        "REGALIA ROYAL", "ROYAL REGALIA", "REGALIA REAL",
                        "KONIGSREGALIEN", "INSEGNE REALI", "INSIGNIAS REAIS");
                    rewardDesc = CrimsonLoc.Pick6(
                        "Morgana est vaincue ! Brisez ses 3 derniers sortileges dans les 3 cartes extra !",
                        "Morgana is vanquished! Shatter her 3 lingering curses across the 3 extra maps!",
                        "Morgana ha caido! Rompe sus 3 ultimos hechizos en los 3 mapas extra!",
                        "Morgana ist besiegt! Brich ihre 3 verbliebenen Fluchzauber auf den 3 Extrakarten!",
                        "Morgana e sconfitta! Spezza i suoi 3 ultimi incantesimi nelle 3 mappe extra!",
                        "Morgana foi derrotada! Quebre seus 3 ultimos feiticos nos 3 mapas extras!");
                    break;
            }
        }
    }
}
