using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public static class CrimsonLoc
    {
        private const string PrefLang = "cc_lang";
        public static readonly string[] LanguageNames = { "Francais", "English", "Espanol" };

        private static int _language = -1;

        public static int Language
        {
            get
            {
                if (_language < 0)
                    _language = Mathf.Clamp(PlayerPrefs.GetInt(PrefLang, 0), 0, LanguageNames.Length - 1);
                return _language;
            }
        }

        public static void SetLanguage(int lang)
        {
            _language = Mathf.Clamp(lang, 0, LanguageNames.Length - 1);
            PlayerPrefs.SetInt(PrefLang, _language);
        }

        public static string Pick(string fr, string en, string es)
        {
            int l = Language;
            if (l == 1) return en;
            if (l == 2) return es;
            return fr;
        }

        public static string T(string fr)
        {
            if (string.IsNullOrEmpty(fr)) return fr;
            int l = Language;
            if (l == 0) return fr;
            string[] v;
            if (Tr.TryGetValue(fr, out v) && v != null && v.Length >= l)
                return v[l - 1];
            return fr;
        }

        public static string Tf(string fr, params object[] args)
        {
            return string.Format(T(fr), args);
        }

        // Traductions : cle = texte francais, valeurs = { EN, ES }
        private static readonly Dictionary<string, string[]> Tr = new Dictionary<string, string[]>
        {
            // Menu Pause & Options
            { "PAUSE", new[] { "PAUSE", "PAUSA" } },
            { "Volume general", new[] { "Master volume", "Volumen general" } },
            { "Volume", new[] { "Volume", "Volumen" } },
            { "Resolution", new[] { "Resolution", "Resolucion" } },
            { "Plein ecran", new[] { "Fullscreen", "Pantalla completa" } },
            { "Langue", new[] { "Language", "Idioma" } },
            { "REPRENDRE", new[] { "RESUME", "REANUDAR" } },
            { "COMMANDES", new[] { "CONTROLS", "CONTROLES" } },
            { "OPTIONS", new[] { "OPTIONS", "OPCIONES" } },
            { "CODEX", new[] { "CODEX", "CODICE" } },
            { "QUITTER", new[] { "QUIT", "SALIR" } },
            { "RETOUR", new[] { "BACK", "VOLVER" } },
            { "Quitter le jeu ?", new[] { "Quit game?", "Salir del juego?" } },
            { "Ta progression est sauvegardee automatiquement.", new[] { "Your progress is saved automatically.", "Tu progreso se guarda automaticamente." } },
            { "Echap / P : reprendre", new[] { "Esc / P: resume", "Esc / P: reanudar" } },
            { "[A] Valider   [B] Retour   [START] Reprendre", new[] { "[A] Confirm   [B] Back   [START] Resume", "[A] Aceptar   [B] Volver   [START] Reanudar" } },
            { "OUI", new[] { "ON", "SI" } },
            { "NON", new[] { "OFF", "NO" } },
            { "SON", new[] { "SOUND", "SONIDO" } },
            { "MUET", new[] { "MUTED", "SILENCIO" } },
            { "REJOUER LE TUTORIEL", new[] { "REPLAY TUTORIAL", "REPETIR TUTORIAL" } },
            { "EFFACER PROGRESSION", new[] { "ERASE PROGRESS", "BORRAR PROGRESO" } },
            { "Reinitialiser ?", new[] { "Reset?", "Reiniciar?" } },
            { "Tout effacer (Sang, Meute, Ameliorations et Roses) pour repartir de zero ?", new[] { "Erase everything (Blood, Pack, Upgrades and Roses) and start over?", "Borrar todo (Sangre, Manada, Mejoras y Rosas) y empezar de cero?" } },
            { "Partie reinitialisee.", new[] { "Game reset.", "Partida reiniciada." } },
            { "ANNULER", new[] { "CANCEL", "CANCELAR" } },
            { "CONFIRMER", new[] { "CONFIRM", "CONFIRMAR" } },

            // Codex
            { "Les 3 Monnaies", new[] { "The 3 Currencies", "Las 3 Monedas" } },
            { "Sang (Boutique/Lune) | Charme (etudiantes) | Roses (Reliques perm.)", new[] { "Blood (Shop/Moon) | Charm (students) | Roses (Perm. Relics)", "Sangre (Tienda/Luna) | Encanto (estudiantes) | Rosas (Reliquias perm.)" } },
            { "Autel Cramoisi", new[] { "Crimson Altar", "Altar Carmesi" } },
            { "Sacrifice +50% Sang (ennemis accelerent)  |  Ascension +10% Roses", new[] { "Sacrifice +50% Blood (enemies rush)  |  Ascension +10% Roses", "Sacrificio +50% Sangre (enemigos aceleran)  |  Ascension +10% Rosas" } },
            { "Inquisition", new[] { "Inquisition", "Inquisicion" } },
            { "Chasseur, Limier (disperse meute), Exorciste (eau benite), Battues", new[] { "Hunter, Hound (scatters pack), Exorcist (holy water), Raids", "Cazador, Sabueso (dispersa manada), Exorcista (agua bendita), Batidas" } },
            { "Loup-Garou", new[] { "Werewolf", "Hombre Lobo" } },
            { "Attire par trop de Sang  |  Enrage sous Lune de Sang (+12%)", new[] { "Attracted by excess Blood  |  Enraged during Blood Moon (+12%)", "Atraido por exceso de Sangre  |  Enfurecido bajo Luna de Sangre (+12%)" } },
            { "Lune de Sang", new[] { "Blood Moon", "Luna de Sangre" } },
            { "Jauge pleine  |  x2 Sang & Vitesse (18s), Loups en frenesie", new[] { "Full gauge  |  x2 Blood & Speed (18s), Werewolves go berserk", "Barra llena  |  x2 Sangre y Velocidad (18s), Lobos en frenesi" } },
            { "Nuit & Soleils", new[] { "Night & Spotlights", "Noche y Focos" } },
            { "Minuit->Pre-Aube accelere attaques | Projecteurs +Chasseur", new[] { "Midnight->Pre-Dawn speeds attacks | Spotlights +Hunter gauge", "Medianoche->Pre-Alba acelera ataques | Focos +Cazador" } },
            { "Pactes de Sang", new[] { "Blood Pacts", "Pactos de Sangre" } },
            { "Malus volontaires en debut de run : +25% a +100% Roses", new[] { "Optional run-start handicaps: +25% to +100% Eternal Roses", "Penalizaciones opcionales al inicio: +25% a +100% Rosas" } },
            { "PACTES DE SANG", new[] { "BLOOD PACTS", "PACTOS DE SANGRE" } },
            { "PACTES", new[] { "PACTS", "PACTOS" } },
            { "-10% CD Dash (min 0.9s) | +0.03s Invuln. / niv.", new[] { "-10% Dash CD (min 0.9s) | +0.03s Invuln. / lv.", "-10% CD Dash (min 0.9s) | +0.03s Invuln. / nv." } },

            // HUD & Onglets
            { "Sang", new[] { "Blood", "Sangre" } },
            { "Meute +", new[] { "Pack +", "Manada +" } },
            { "Charme", new[] { "Charm", "Encanto" } },
            { "Roses", new[] { "Roses", "Rosas" } },
            { "Sem ", new[] { "Sem ", "Sem " } },
            { "BOUTIQUE", new[] { "SHOP", "TIENDA" } },
            { "MEUTE", new[] { "PACK", "MANADA" } },
            { "POUVOIRS", new[] { "POWERS", "PODERES" } },
            { "LOOK", new[] { "LOOK", "ESTILO" } },
            { "ARCHETYPES", new[] { "ARCHETYPES", "ARQUETIPOS" } },
            { "RESUME", new[] { "SUMMARY", "RESUMEN" } },
            { "ACTIF", new[] { "ACTIVE", "ACTIVO" } },
            { "JOURNAL", new[] { "LOG", "DIARIO" } },
            { "OFFRANDE", new[] { "OFFERING", "OFRENDA" } },
            { "SCEAUX", new[] { "SEALS", "SELLOS" } },
            { "RELIQUES", new[] { "RELICS", "RELIQUIAS" } },
            { "STATS", new[] { "STATS", "ESTADS." } },
            { "OFFRIR", new[] { "OFFER", "OFRECER" } },
            { "Bouger", new[] { "Move", "Mover" } },
            { "Charmer", new[] { "Charm", "Encantar" } },
            { "Sacrifier", new[] { "Sacrifice", "Sacrificar" } },
            { "Autel", new[] { "Altar", "Altar" } },
            { "Acheter", new[] { "Buy", "Comprar" } },
            { "Pret", new[] { "Ready", "Listo" } },
            { "SEMESTRE", new[] { "SEMESTER", "SEMESTRE" } },
            { "AUTEL", new[] { "ALTAR", "ALTAR" } },
            { "CHARME", new[] { "CHARM", "ENCANTO" } },
            { "NOUVEAU SEMESTRE", new[] { "NEW SEMESTER", "NUEVO SEMESTRE" } },
            { "STATISTIQUES", new[] { "STATISTICS", "ESTADISTICAS" } },
            { "RELOUKING VAMPIRE", new[] { "VAMPIRE MAKEOVER", "CAMBIO DE LOOK VAMPIRO" } },
            { "EQUIPE", new[] { "OWNED", "EQUIPADO" } },
            { "RECOMMENCER LA PARTIE [R]", new[] { "RESTART GAME [R]", "REINICIAR PARTIDA [R]" } },
            { "ETERNEL", new[] { "ETERNAL", "ETERNO" } },
            { "ASCENSION", new[] { "ASCENSION", "ASCENSION" } },
            { "ASCENSION ETERNELLE", new[] { "ETERNAL ASCENSION", "ASCENSION ETERNA" } },
            { "ASCENSION AUTEL", new[] { "ALTAR ASCENSION", "ASCENSION ALTAR" } },
            { "GRIMOIRE ETERNEL", new[] { "ETERNAL GRIMOIRE", "GRIMORIO ETERNO" } },
            { "NOUVELLE RUN [R]", new[] { "NEW RUN [R]", "NUEVA PARTIDA [R]" } },
            { "MENACE", new[] { "THREAT", "AMENAZA" } },
            { "NOTORIETE", new[] { "NOTORIETY", "NOTORIEDAD" } },
            { "VOUS ETES MORT", new[] { "YOU DIED", "HAS MUERTO" } },
            { "BOUCLIER DE SANG !", new[] { "BLOOD SHIELD!", "ESCUDO DE SANGRE!" } },
            { "ESQUIVE PARFAITE !", new[] { "PERFECT DODGE!", "ESQUIVE PERFECTO!" } },
            { "Economie", new[] { "Economy", "Economia" } },
            { "Servants", new[] { "Servants", "Siervos" } },
            { "Survie", new[] { "Survival", "Supervivencia" } },
            { "Risque", new[] { "Risk", "Riesgo" } },
            { "Meta", new[] { "Meta", "Meta" } },
            { "MISSIONS", new[] { "MISSIONS", "MISIONES" } },
            { "LUNE", new[] { "MOON", "LUNA" } },
            { "LA LUNE ETERNELLE", new[] { "THE ETERNAL MOON", "LA LUNA ETERNA" } },
            { "NUIT ETERNELLE", new[] { "ETERNAL NIGHT", "NOCHE ETERNA" } },

            // Batiments du campus
            { "BIBLIOTHEQUE", new[] { "LIBRARY", "BIBLIOTECA" } },
            { "CAFE LUNAIRE", new[] { "LUNAR CAFE", "CAFE LUNAR" } },
            { "SORORITE", new[] { "SORORITY", "HERMANDAD" } },
            { "OBSERVATOIRE", new[] { "OBSERVATORY", "OBSERVATORIO" } },

            // Archetypes d'etudiantes
            { "Etudiante Serieuse", new[] { "Studious Student", "Estudiante Aplicada" } },
            { "Bibliotheque & Cour", new[] { "Library & Courtyard", "Biblioteca y Patio" } },
            { "Barista de Minuit", new[] { "Midnight Barista", "Barista de Medianoche" } },
            { "Pres du Cafe Lunaire", new[] { "Near Lunar Cafe", "Cerca del Cafe Lunar" } },
            { "Etudiante en Art", new[] { "Art Student", "Estudiante de Arte" } },
            { "Jardins & Cour", new[] { "Gardens & Courtyard", "Jardines y Patio" } },
            { "Poetesse Gothique", new[] { "Gothic Poetess", "Poetisa Gotica" } },
            { "Pres de la Sororite", new[] { "Near the Sorority", "Cerca de la Hermandad" } },
            { "Capitaine Pom-Pom", new[] { "Cheer Captain", "Capitana Animadora" } },
            { "Pelouse Est & Observatoire", new[] { "East Lawn & Observatory", "Cesped Este y Observatorio" } },
            { "Reine de Sororite", new[] { "Sorority Queen", "Reina de Hermandad" } },
            { "Tout le Campus", new[] { "All Campus", "Todo el Campus" } },
            { "Pom-Pom Girl", new[] { "Cheerleader", "Animadora" } },
            { "Cour & Pelouse Est", new[] { "Courtyard & East Lawn", "Patio y Cesped Este" } },
            { "Etudiante Geek", new[] { "Geek Student", "Estudiante Geek" } },
            { "Gothique", new[] { "Goth", "Gotica" } },
            { "Sororite & Cour", new[] { "Sorority & Courtyard", "Hermandad y Patio" } },
            { "Hipster", new[] { "Hipster", "Hipster" } },
            { "Cafe Lunaire & Cour", new[] { "Lunar Cafe & Courtyard", "Cafe Lunar y Patio" } },

            // Diversite (origines & morphologies)
            { "Blanche", new[] { "White", "Blanca" } },
            { "Noire", new[] { "Black", "Negra" } },
            { "Latina", new[] { "Latina", "Latina" } },
            { "Metisse", new[] { "Mixed", "Mestiza" } },
            { "Asiatique", new[] { "Asian", "Asiatica" } },
            { "Orientale", new[] { "Middle Eastern", "Oriental" } },
            { "Athletique", new[] { "Athletic", "Atletica" } },
            { "Elancee", new[] { "Slender", "Esbelta" } },
            { "Ronde", new[] { "Curvy", "Curvy" } },
            { "Etudiante", new[] { "Student", "Estudiante" } },

            // Ameliorations Look (SexyUpgrades)
            { "Coiffure Tenebreuse", new[] { "Dark Hairstyle", "Peinado Tenebroso" } },
            { "+3 Charme | +12% Sang | +0.5 Aura", new[] { "+3 Charm | +12% Blood | +0.5 Aura", "+3 Encanto | +12% Sangre | +0.5 Aura" } },
            { "Regard Rubis", new[] { "Ruby Gaze", "Mirada Rubi" } },
            { "+5 Charme | +16% Sang | +0.9 Aura", new[] { "+5 Charm | +16% Blood | +0.9 Aura", "+5 Encanto | +16% Sangre | +0.9 Aura" } },
            { "Parfum de Minuit", new[] { "Midnight Perfume", "Perfume de Medianoche" } },
            { "+7 Charme | +20% Sang | +0.9 Aura", new[] { "+7 Charm | +20% Blood | +0.9 Aura", "+7 Encanto | +20% Sangre | +0.9 Aura" } },
            { "Cape de Velours", new[] { "Velvet Cape", "Capa de Terciopelo" } },
            { "+10 Charme | +25% Sang | +22% Vitesse", new[] { "+10 Charm | +25% Blood | +22% Speed", "+10 Encanto | +25% Sangre | +22% Velocidad" } },
            { "Crocs Sanglants", new[] { "Bloody Fangs", "Colmillos Sangrientos" } },
            { "+12 Charme | +30% Sang | Charme rapide", new[] { "+12 Charm | +30% Blood | Fast charm", "+12 Encanto | +30% Sangre | Encanto rapido" } },
            { "Medaillon Royal", new[] { "Royal Medallion", "Medallon Real" } },
            { "+16 Charme | +38% Sang | +1.15 Aura", new[] { "+16 Charm | +38% Blood | +1.15 Aura", "+16 Encanto | +38% Sangre | +1.15 Aura" } },
            { "Ailes Nocturnes", new[] { "Nocturnal Wings", "Alas Nocturnas" } },
            { "+22 Charme | +48% Sang | Dash rapide", new[] { "+22 Charm | +48% Blood | Fast Dash", "+22 Encanto | +48% Sangre | Dash rapido" } },

            // Ameliorations repetables (Pouvoirs)
            { "Eclat Glamour", new[] { "Glamour Glow", "Brillo Glamour" } },
            { "+2 Charme | +10% Sang / niv.", new[] { "+2 Charm | +10% Blood / lv.", "+2 Encanto | +10% Sangre / nv." } },
            { "Pas de l'Ombre", new[] { "Shadow Step", "Paso de Sombra" } },
            { "+12% Vitesse | +0.5 Aura / niv.", new[] { "+12% Speed | +0.5 Aura / lv.", "+12% Velocidad | +0.5 Aura / nv." } },
            { "Soiree Etudiante", new[] { "Campus Party", "Fiesta Estudiantil" } },
            { "+4 Etudiantes | Spawn plus rapide", new[] { "+4 Students | Faster spawn", "+4 Estudiantes | Aparicion mas rapida" } },
            { "Calice de Ferveur", new[] { "Chalice of Fervor", "Caliz de Fervor" } },
            { "+10% Combo Meute | +15% Dime", new[] { "+10% Pack Combo | +15% Tithe", "+10% Combo Manada | +15% Diezmo" } },
            { "+12% Combo Meute | +15% Dime", new[] { "+12% Pack Combo | +15% Tithe", "+12% Combo Manada | +15% Diezmo" } },
            { "Voile de Brume", new[] { "Mist Veil", "Velo de Bruma" } },
            { "+1 Chasseur | +25% Loups | -8% CD Dash", new[] { "+1 Hunter | +25% Wolves | -8% Dash CD", "+1 Cazador | +25% Lobos | -8% CD Dash" } },
            { "Dime de Sang", new[] { "Blood Tithe", "Diezmo de Sangre" } },
            { "+2.5% Sang/s passif par servant (run)", new[] { "+2.5% passive Blood/s per servant (run)", "+2.5% Sangre/s pasiva por siervo (run)" } },

            // Meta Ameliorations (Reliques Eternelles)
            { "Sang Noble", new[] { "Noble Blood", "Sangre Noble" } },
            { "+25% Sang & Dime / niv.", new[] { "+25% Blood & Tithe / lv.", "+25% Sangre y Diezmo / nv." } },
            { "Heritage du Coven", new[] { "Coven Heritage", "Herencia del Aquelarre" } },
            { "Sang depart | +2 Charme / niv.", new[] { "Start Blood | +2 Charm / lv.", "Sangre inicial | +2 Encanto / nv." } },
            { "Magnetisme Nocturne", new[] { "Night Magnetism", "Magnetismo Nocturno" } },
            { "+18% Charme | +0.4 Aura / niv.", new[] { "+18% Charm | +0.4 Aura / lv.", "+18% Encanto | +0.4 Aura / nv." } },
            { "Cour Royale", new[] { "Royal Court", "Corte Real" } },
            { "+20% Combo | +3 Etudiantes max / niv.", new[] { "+20% Combo | +3 max Students / lv.", "+20% Combo | +3 Estudiantes max / nv." } },
            { "Reflexes Nocturnes", new[] { "Night Reflexes", "Reflejos Nocturnos" } },
            { "-10% CD Dash | +0.06s Invuln. / niv.", new[] { "-10% Dash CD | +0.06s Invuln. / lv.", "-10% CD Dash | +0.06s Invuln. / nv." } },
            { "Coeur de Sang", new[] { "Blood Heart", "Corazon de Sangre" } },
            { "+1 Bouclier de Sang / run", new[] { "+1 Blood Shield / run", "+1 Escudo de Sangre / partida" } },
            { "Voile d'Ombre", new[] { "Shadow Veil", "Velo de Sombra" } },
            { "+1 Seuil Chasseur | x1.35 Loups / niv.", new[] { "+1 Hunter Threshold | x1.35 Wolves / lv.", "+1 Umbral Cazador | x1.35 Lobos / nv." } },
            { "Soif d'Adrenaline", new[] { "Adrenaline Thirst", "Sed de Adrenalina" } },
            { "+20% Sang & Roses (traque / esquive)", new[] { "+20% Blood & Roses (hunted / dodge)", "+20% Sangre y Rosas (caza / esquive)" } },
            { "Testament Cramoisi", new[] { "Crimson Testament", "Testamento Carmesi" } },
            { "Mort : sauve 20/40/60/75/90% Roses", new[] { "Death: keep 20/40/60/75/90% Roses", "Muerte: guarda 20/40/60/75/90% Rosas" } },
            { "Calice d'Eternite", new[] { "Chalice of Eternity", "Caliz de Eternidad" } },
            { "+15% Roses par Ascension / niv.", new[] { "+15% Roses per Ascension / lv.", "+15% Rosas por Ascension / nv." } },

            // Sceaux Lunaires
            { "Sceau I : Croissant Pourpre", new[] { "Seal I: Crimson Crescent", "Sello I: Creciente Carmesi" } },
            { "L'ombre s'etend", new[] { "The shadow spreads", "La sombra se extiende" } },
            { "x1.30 Sang | +3 Charme depart", new[] { "x1.30 Blood | +3 start Charm", "x1.30 Sangre | +3 Encanto inicial" } },
            { "Sceau II : Quartier d'Argent", new[] { "Seal II: Silver Quarter", "Sello II: Cuarto de Plata" } },
            { "La meute s'incline", new[] { "The pack bows", "La manada se inclina" } },
            { "x1.35 Sang | +5 Charme | +15% Lune", new[] { "x1.35 Blood | +5 Charm | +15% Moon", "x1.35 Sangre | +5 Encanto | +15% Luna" } },
            { "Sceau III : Gibbeuse Sanglante", new[] { "Seal III: Blood Gibbous", "Sello III: Gibosa Sangrienta" } },
            { "L'Inquisition tremble", new[] { "The Inquisition trembles", "La Inquisicion tiembla" } },
            { "x1.40 Sang | +7 Charme | +1 Bouclier", new[] { "x1.40 Blood | +7 Charm | +1 Shield", "x1.40 Sangre | +7 Encanto | +1 Escudo" } },
            { "Sceau IV : Eclipse Pourpre", new[] { "Seal IV: Crimson Eclipse", "Sello IV: Eclipse Carmesi" } },
            { "Le soleil vacille", new[] { "The sun falters", "El sol vacila" } },
            { "x1.45 Sang | +9 Charme | +20% Roses", new[] { "x1.45 Blood | +9 Charm | +20% Roses", "x1.45 Sangre | +9 Encanto | +20% Rosas" } },
            { "Sceau V : La Lune Eternelle", new[] { "Seal V: The Eternal Moon", "Sello V: La Luna Eterna" } },
            { "Fin de l'aube", new[] { "End of dawn", "Fin del alba" } },
            { "NUIT ETERNELLE : 0 danger | x2 Sang | +25% Vitesse", new[] { "ETERNAL NIGHT: 0 danger | x2 Blood | +25% Speed", "NOCHE ETERNA: 0 peligro | x2 Sangre | +25% Velocidad" } },

            // Bosses
            { "Chasseur-Chef Valen", new[] { "Chief Hunter Valen", "Cazador Jefe Valen" } },
            { "Gardien du Croissant", new[] { "Guardian of the Crescent", "Guardian del Creciente" } },
            { "Salves d'argent -> Esquive / Runes / Sacrifices", new[] { "Silver volleys -> Dodge / Runes / Sacrifices", "Salvas de plata -> Esquiva / Runas / Sacrificios" } },
            { "Fenrir, Alpha Primordial", new[] { "Fenrir, Primal Alpha", "Fenrir, Alfa Primordial" } },
            { "Seigneur des Loups", new[] { "Lord of Wolves", "Senor de los Lobos" } },
            { "Bonds & ondes -> Dash au travers", new[] { "Leaps & waves -> Dash through", "Saltos y ondas -> Dash a traves" } },
            { "Inquisitrice Seraphina", new[] { "Inquisitor Seraphina", "Inquisidora Seraphina" } },
            { "Lame de l'Aurore", new[] { "Blade of Dawn", "Hoja del Alba" } },
            { "Spirales & Autel -> Active Runes Lunaires", new[] { "Spirals & Altar -> Activate Lunar Runes", "Espirales y Altar -> Activa Runas Lunares" } },
            { "Seigneur Solarius", new[] { "Lord Solarius", "Senor Solarius" } },
            { "Archonte du Soleil", new[] { "Archon of the Sun", "Arconte del Sol" } },
            { "Colonnes solaires -> Esquive & Sacrifices", new[] { "Solar pillars -> Dodge & Sacrifices", "Columnas solares -> Esquiva y Sacrificios" } },
            { "L'Avatar de l'Aube", new[] { "The Avatar of Dawn", "El Avatar del Alba" } },
            { "Dernier Rempart du Jour", new[] { "Last Bastion of Day", "Ultimo Bastion del Dia" } },
            { "Tempete solaire -> Dash, Runes & Sacrifices", new[] { "Solar storm -> Dash, Runes & Sacrifices", "Tormenta solar -> Dash, Runas y Sacrificios" } },

            // Personnages Mysteres
            { "Marchand d'Ombres", new[] { "Shadow Merchant", "Mercader de Sombras" } },
            { "Les ombres paient bien ceux qui savent negocier...", new[] { "The shadows pay well to those who know how to bargain...", "Las sombras pagan bien a quienes saben negociar..." } },
            { "Silas arpente la cour entre deux rondes de chasseurs, troquant des reliques interdites.", new[] { "Silas roams the courtyard between hunter patrols, trading forbidden relics.", "Silas recorre el patio entre rondas de cazadores, intercambiando reliquias prohibidas." } },
            { "Sibylle Lunaire", new[] { "Lunar Sibyl", "Sibila Lunar" } },
            { "La Lune Eternelle t'observe. Prouve ta valeur en trente secondes.", new[] { "The Eternal Moon watches you. Prove your worth in thirty seconds.", "La Luna Eterna te observa. Demuestra tu valia en treinta segundos." } },
            { "Nyx lit les eclipses futures dans le reflet du bassin de l'Observatoire.", new[] { "Nyx reads future eclipses in the reflection of the Observatory basin.", "Nyx lee los eclipses futuros en el reflejo del estanque del Observatorio." } },
            { "Alchimiste Ecarlate", new[] { "Scarlet Alchemist", "Alquimista Escarlata" } },
            { "Une goutte d'elixir pour embraser la nuit, ou apaiser les loups ?", new[] { "A drop of elixir to ignite the night, or soothe the wolves?", "Una gota de elixir para encender la noche, o calmar a los lobos?" } },
            { "Ancien professeur de chimie devenu heretique apres avoir distille la rosee lunaire.", new[] { "Former chemistry professor turned heretic after distilling lunar dew.", "Antiguo profesor de quimica vuelto hereje tras destilar el rocio lunar." } },
            { "L'Archiviste", new[] { "The Archivist", "El Archivista" } },
            { "Gardien Sans Visage", new[] { "Faceless Keeper", "Guardian Sin Rostro" } },
            { "Chaque sceau brise reecrit l'histoire du campus. Prends ce savoir.", new[] { "Every broken seal rewrites the campus history. Take this knowledge.", "Cada sello roto reescribe la historia del campus. Toma este saber." } },
            { "On dit que l'Archiviste etait deja a la Bibliotheque avant la fondation de l'universite.", new[] { "They say the Archivist was already at the Library before the university was founded.", "Dicen que el Archivista ya estaba en la Biblioteca antes de fundarse la universidad." } },
            { "Reine Dechue", new[] { "Fallen Queen", "Reina Caida" } },
            { "Ta cour manque de panache. Laisse-moi sublimer ton rituel.", new[] { "Your court lacks flair. Let me elevate your ritual.", "Tu corte carece de esplendor. Dejame sublimar tu ritual." } },
            { "Ancienne souveraine de la Sororite, elle soutient quiconque ose defier l'Aube.", new[] { "Former sovereign of the Sorority, she supports anyone who dares defy the Dawn.", "Antigua soberana de la Hermandad, apoya a quien ose desafiar al Alba." } },
            { "Horloger de Minuit", new[] { "Midnight Clockmaker", "Relojero de Medianoche" } },
            { "Le temps joue contre le soleil. Je peux plier les secondes pour toi.", new[] { "Time works against the sun. I can bend the seconds for you.", "El tiempo juega contra el sol. Puedo doblar los segundos para ti." } },
            { "Ses horloges tournent a rebours depuis la nuit ou le premier sceau fut grave.", new[] { "His clocks have ticked backward since the night the first seal was carved.", "Sus relojes giran al reves desde la noche en que se grabo el primer sello." } },

            // Chapitres & Missions
            { "I. L'Eveil", new[] { "I. Awakening", "I. El Despertar" } },
            { "Premier Rituel", new[] { "First Ritual", "Primer Ritual" } },
            { "Sacrifie 1 fidele", new[] { "Sacrifice 1 follower", "Sacrifica 1 fiel" } },
            { "Charme Naissant", new[] { "Budding Charm", "Encanto Naciente" } },
            { "Charme 10 etudiantes", new[] { "Charm 10 students", "Encanta 10 estudiantes" } },
            { "Allure Nocturne", new[] { "Nocturnal Allure", "Porte Nocturno" } },
            { "Equipe 2 looks Vampire", new[] { "Equip 2 Vampire looks", "Equipa 2 estilos Vampiro" } },
            { "Ailes d'Esquive", new[] { "Evasive Wings", "Alas Evasivas" } },
            { "2 Esquives Parfaites", new[] { "2 Perfect Dodges", "2 Esquives Perfectos" } },
            { "Premiere Ascension", new[] { "First Ascension", "Primera Ascension" } },
            { "1 Ascension (Eternel)", new[] { "1 Ascension (Eternal)", "1 Ascension (Eterno)" } },

            { "II. Croissant Pourpre", new[] { "II. Crimson Crescent", "II. Creciente Carmesi" } },
            { "Rencontre Nocturne", new[] { "Nocturnal Encounter", "Encuentro Nocturno" } },
            { "Parle a 1 Mystere", new[] { "Talk to 1 Mystery", "Habla con 1 Misterio" } },
            { "Cortege de Minuit", new[] { "Midnight Procession", "Cortejo de Medianoche" } },
            { "Sacrifie 6+ a l'Autel", new[] { "Sacrifice 6+ at Altar", "Sacrifica 6+ en el Altar" } },
            { "Fureur Lunaire", new[] { "Lunar Fury", "Furia Lunar" } },
            { "1 Lune de Sang (x2)", new[] { "1 Blood Moon (x2)", "1 Luna de Sangre (x2)" } },
            { "Offrande du Croissant", new[] { "Crescent Offering", "Ofrenda del Creciente" } },
            { "Offre 80 K Sang (Lune)", new[] { "Offer 80 K Blood (Moon)", "Ofrece 80 K Sangre (Luna)" } },
            { "Chute de Valen", new[] { "Fall of Valen", "Caida de Valen" } },
            { "Vaincs Valen (Sceau I)", new[] { "Defeat Valen (Seal I)", "Vence a Valen (Sello I)" } },

            { "III. Traque d'Argent", new[] { "III. Silver Hunt", "III. Caza de Plata" } },
            { "Grimoire Renforce", new[] { "Empowered Grimoire", "Grimorio Reforzado" } },
            { "5 niveaux Reliques (Roses)", new[] { "5 Relic levels (Roses)", "5 niveles Reliquias (Rosas)" } },
            { "Sous Haute Tension", new[] { "Under High Tension", "Bajo Alta Tension" } },
            { "3 sacrifices sous traque", new[] { "3 sacrifices while hunted", "3 sacrificios bajo caza" } },
            { "Muse Gothique", new[] { "Gothic Muse", "Musa Gotica" } },
            { "Atteins 24 Charme", new[] { "Reach 24 Charm", "Alcanza 24 Encanto" } },
            { "Offrande d'Argent", new[] { "Silver Offering", "Ofrenda de Plata" } },
            { "Offre 5 M Sang (Lune)", new[] { "Offer 5 M Blood (Moon)", "Ofrece 5 M Sangre (Luna)" } },
            { "Crocs de Fenrir", new[] { "Fangs of Fenrir", "Colmillos de Fenrir" } },
            { "Vaincs Fenrir (Sceau II)", new[] { "Defeat Fenrir (Seal II)", "Vence a Fenrir (Sello II)" } },

            { "IV. Ascension", new[] { "IV. Ascension", "IV. Ascension" } },
            { "Cercle des Inconnus", new[] { "Circle of Strangers", "Circulo de Extranos" } },
            { "Decouvre 3 Mysteres", new[] { "Discover 3 Mysteries", "Descubre 3 Misterios" } },
            { "Terreur Nocturne", new[] { "Night Terror", "Terror Nocturno" } },
            { "Menace Niv.4 (1 run)", new[] { "Threat Lv.4 (1 run)", "Amenaza Nv.4 (1 partida)" } },
            { "Flux Pourpre", new[] { "Crimson Flow", "Flujo Carmesi" } },
            { "Dime de Sang Niv.1+", new[] { "Blood Tithe Lv.1+", "Diezmo de Sangre Nv.1+" } },
            { "Offrande Gibbeuse", new[] { "Gibbous Offering", "Ofrenda Gibosa" } },
            { "Offre 250 M Sang (Lune)", new[] { "Offer 250 M Blood (Moon)", "Ofrece 250 M Sangre (Luna)" } },
            { "Chute de Seraphina", new[] { "Fall of Seraphina", "Caida de Seraphina" } },
            { "Vaincs Seraphina (Sceau III)", new[] { "Defeat Seraphina (Seal III)", "Vence a Seraphina (Sello III)" } },

            { "V. Eclipse Pourpre", new[] { "V. Crimson Eclipse", "V. Eclipse Carmesi" } },
            { "Seigneur Aile", new[] { "Winged Lord", "Senor Alado" } },
            { "Ailes + 62 Charme", new[] { "Wings + 62 Charm", "Alas + 62 Encanto" } },
            { "Danseur des Ombres", new[] { "Shadow Dancer", "Bailarin de Sombras" } },
            { "15 Esquives Parfaites", new[] { "15 Perfect Dodges", "15 Esquives Perfectos" } },
            { "Moisson Cramoisie", new[] { "Crimson Harvest", "Cosecha Carmesi" } },
            { "250 sacrifices a vie", new[] { "250 lifetime sacrifices", "250 sacrificios totales" } },
            { "Offrande d'Eclipse", new[] { "Eclipse Offering", "Ofrenda de Eclipse" } },
            { "Offre 5 B Sang (Lune)", new[] { "Offer 5 B Blood (Moon)", "Ofrece 5 B Sangre (Luna)" } },
            { "Fin de Solarius", new[] { "End of Solarius", "Fin de Solarius" } },
            { "Vaincs Solarius (Sceau IV)", new[] { "Defeat Solarius (Seal IV)", "Vence a Solarius (Sello IV)" } },

            { "VI. Lune Eternelle", new[] { "VI. Eternal Moon", "VI. Luna Eterna" } },
            { "Conclave Secret", new[] { "Secret Conclave", "Conclave Secreto" } },
            { "Decouvre 5 Mysteres", new[] { "Discover 5 Mysteries", "Descubre 5 Misterios" } },
            { "Jardin d'Eternite", new[] { "Garden of Eternity", "Jardin de Eternidad" } },
            { "500 Roses a vie", new[] { "500 lifetime Roses", "500 Rosas totales" } },
            { "Sacrifice Legendaire", new[] { "Legendary Sacrifice", "Sacrificio Legendario" } },
            { "1 sacrifice de 500 M+", new[] { "1 sacrifice of 500 M+", "1 sacrificio de 500 M+" } },
            { "Sang Eternel", new[] { "Eternal Blood", "Sangre Eterna" } },
            { "Offre 50 B Sang (Lune)", new[] { "Offer 50 B Blood (Moon)", "Ofrece 50 B Sangre (Luna)" } },
            { "Abolir l'Aube", new[] { "Abolish Dawn", "Abolir el Alba" } },
            { "Vaincs L'Avatar de l'Aube", new[] { "Defeat The Avatar of Dawn", "Vence al Avatar del Alba" } },
        };
    }
}
