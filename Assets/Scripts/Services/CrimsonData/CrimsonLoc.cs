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
            { "REVOIR L'HISTOIRE", new[] { "REPLAY STORY", "VER HISTORIA" } },
            { "QUITTER", new[] { "QUIT", "SALIR" } },
            { "RETOUR", new[] { "BACK", "VOLVER" } },
            { "Quitter le jeu ?", new[] { "Quit game?", "Salir del juego?" } },
            { "Ta progression est sauvegardee automatiquement.", new[] { "Your progress is saved automatically.", "Tu progreso se guarda automaticamente." } },
            { "Echap / P : reprendre", new[] { "Esc / P: resume", "Esc / P: reanudar" } },
            { "[A] Valider   [B] Retour   [START] Reprendre", new[] { "[A] Confirm   [B] Back   [START] Resume", "[A] Aceptar   [B] Volver   [START] Reanudar" } },
            { "OUI", new[] { "ON", "SI" } },
            { "NON", new[] { "OFF", "NO" } },
            { "SON", new[] { "SOUND", "SONIDO" } },
            { "Vibrations", new[] { "Haptics", "Vibracion" } },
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

            // HUD & Onglets
            { "Sang", new[] { "Blood", "Sangre" } },
            { "Meute +", new[] { "Pack +", "Manada +" } },
            { "Charme", new[] { "Charm", "Encanto" } },
            { "Roses", new[] { "Roses", "Rosas" } },
            { "Sem ", new[] { "Sem ", "Sem " } },
            { "BOUTIQUE", new[] { "SHOP", "TIENDA" } },
            { "MEUTE", new[] { "PACK", "MANADA" } },
            { "POUVOIRS", new[] { "POWERS", "PODERES" } },
            { "SUPER", new[] { "SUPER", "SUPER" } },
            { "LOOK", new[] { "LOOK", "ESTILO" } },
            { "Double Dash Chauve-Souris", new[] { "Double Bat Dash", "Doble Dash Murcielago" } },
            { "Onde Hypnotique+", new[] { "Hypnotic Wave+", "Onda Hipnotica+" } },
            { "Invisibilite", new[] { "Invisibility", "Invisibilidad" } },
            { "Temps Ralenti", new[] { "Slow Time", "Tiempo Lento" } },
            { "Gel Glacial", new[] { "Glacial Freeze", "Hielo Glacial" } },
            { "Sablier Ecarlate", new[] { "Crimson Hourglass", "Reloj Carmesi" } },
            { "EQUIPER", new[] { "EQUIP", "EQUIPAR" } },
            { "EVOLUTIONS DE POUVOIRS", new[] { "POWER EVOLUTIONS", "EVOLUCIONES DE PODER" } },
            { "SUPER POUVOIRS", new[] { "SUPER POWERS", "SUPER PODERES" } },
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
            { "+3 Charme | x1.12 Sang | +0.5 Aura", new[] { "+3 Charm | x1.12 Blood | +0.5 Aura", "+3 Encanto | x1.12 Sangre | +0.5 Aura" } },
            { "Regard Rubis", new[] { "Ruby Gaze", "Mirada Rubi" } },
            { "+5 Charme | x1.16 Sang | +0.8 Aura", new[] { "+5 Charm | x1.16 Blood | +0.8 Aura", "+5 Encanto | x1.16 Sangre | +0.8 Aura" } },
            { "Parfum de Minuit", new[] { "Midnight Perfume", "Perfume de Medianoche" } },
            { "+7 Charme | x1.22 Sang | +1.0 Aura", new[] { "+7 Charm | x1.22 Blood | +1.0 Aura", "+7 Encanto | x1.22 Sangre | +1.0 Aura" } },
            { "Cape de Velours", new[] { "Velvet Cape", "Capa de Terciopelo" } },
            { "+10 Charme | x1.28 Sang | +16% Vit.", new[] { "+10 Charm | x1.28 Blood | +16% Spd.", "+10 Encanto | x1.28 Sangre | +16% Vel." } },
            { "Crocs Sanglants", new[] { "Bloody Fangs", "Colmillos Sangrientos" } },
            { "+12 Charme | x1.35 Sang | +45% vit. charme", new[] { "+12 Charm | x1.35 Blood | +45% charm spd", "+12 Encanto | x1.35 Sangre | +45% vel. encanto" } },
            { "Medaillon Royal", new[] { "Royal Medallion", "Medallon Real" } },
            { "+16 Charme | x1.45 Sang | +1.3 Aura", new[] { "+16 Charm | x1.45 Blood | +1.3 Aura", "+16 Encanto | x1.45 Sangre | +1.3 Aura" } },
            { "Ailes Nocturnes", new[] { "Nocturnal Wings", "Alas Nocturnas" } },
            { "+22 Charme | x1.65 Sang | +20% Vit. & Recharge Dash 1.9s", new[] { "+22 Charm | x1.65 Blood | +20% Spd & 1.9s Dash Cooldown", "+22 Encanto | x1.65 Sangre | +20% Vel. y Recarga Dash 1.9s" } },

            // Ameliorations repetables (Pouvoirs)
            { "Eclat Glamour", new[] { "Glamour Glow", "Brillo Glamour" } },
            { "+11% Sang (mult.) | +2 Charme / niv.", new[] { "+11% Blood (mult.) | +2 Charm / lv.", "+11% Sangre (mult.) | +2 Encanto / nv." } },
            { "Pas de l'Ombre", new[] { "Shadow Step", "Paso de Sombra" } },
            { "+10% Vitesse | +0.5 Aura / niv.", new[] { "+10% Speed | +0.5 Aura / lv.", "+10% Velocidad | +0.5 Aura / nv." } },
            { "Soiree Etudiante", new[] { "Campus Party", "Fiesta Estudiantil" } },
            { "+3 Etudiantes max | Spawn plus rapide", new[] { "+3 max Students | Faster spawn", "+3 Estudiantes max | Aparicion mas rapida" } },
            { "Appel Nocturne", new[] { "Nocturnal Call", "Llamada Nocturna" } },
            { "Attraction accrue des filles sur toute la map", new[] { "Increased pull on girls across the whole map", "Mayor atraccion de chicas en todo el mapa" } },
            { "Calice de Ferveur", new[] { "Chalice of Fervor", "Caliz de Fervor" } },
            { "+10% Combo Meute | +12% Sang Passif / niv.", new[] { "+10% Pack Combo | +12% Passive Blood / lv.", "+10% Combo Manada | +12% Sangre Pasiva / nv." } },
            { "Voile de Brume", new[] { "Mist Veil", "Velo de Bruma" } },
            { "-1 Chasseur | -23% Loups | -9% Recharge Dash", new[] { "-1 Hunter | -23% Wolves | -9% Dash Cooldown", "-1 Cazador | -23% Lobos | -9% Recarga Dash" } },
            { "Dime de Sang", new[] { "Blood Tithe", "Diezmo de Sangre" } },
            { "+3.5%/s Sang passif par servant", new[] { "+3.5%/s passive Blood per servant", "+3.5%/s Sangre pasiva por siervo" } },

            // Meta Ameliorations (Reliques Eternelles)
            { "Sang Noble", new[] { "Noble Blood", "Sangre Noble" } },
            { "x1.25 Sang & Sang Passif / niv. (mult.)", new[] { "x1.25 Blood & Passive Blood / lv. (mult.)", "x1.25 Sangre y Sangre Pasiva / nv. (mult.)" } },
            { "Heritage du Coven", new[] { "Coven Heritage", "Herencia del Aquelarre" } },
            { "100 x 4^(niv-1) Sang depart | +3 Charme / niv.", new[] { "100 x 4^(lv-1) Start Blood | +3 Charm / lv.", "100 x 4^(nv-1) Sangre inicial | +3 Encanto / nv." } },
            { "Magnetisme Nocturne", new[] { "Night Magnetism", "Magnetismo Nocturno" } },
            { "+22% vitesse charme | +0.5 Aura / niv.", new[] { "+22% charm speed | +0.5 Aura / lv.", "+22% vel. encanto | +0.5 Aura / nv." } },
            { "Cour Royale", new[] { "Royal Court", "Corte Real" } },
            { "+15% Combo Meute | +3 Etudiantes max / niv.", new[] { "+15% Pack Combo | +3 max Students / lv.", "+15% Combo Manada | +3 Estudiantes max / nv." } },
            { "Parfum de Rose", new[] { "Rose Perfume", "Perfume de Rosa" } },
            { "+25% vitesse apparition | +4 Etudiantes max | Afflux / niv.", new[] { "+25% spawn speed | +4 max Students | Surge / lv.", "+25% vel. aparicion | +4 Estudiantes max | Oleada / nv." } },
            { "Reflexes Nocturnes", new[] { "Night Reflexes", "Reflejos Nocturnos" } },
            { "-11% Recharge Dash (min 0.80s) | +0.04s Invuln. / niv.", new[] { "-11% Dash Cooldown (min 0.80s) | +0.04s Invuln. / lv.", "-11% Recarga Dash (min 0.80s) | +0.04s Invuln. / nv." } },
            { "Vitesse Nocturne", new[] { "Night Speed", "Velocidad Nocturna" } },
            { "+8% Vitesse Vampire / niv.", new[] { "+8% Vampire Speed / lv.", "+8% Velocidad Vampiro / nv." } },
            { "Vision Nocturne", new[] { "Night Vision", "Vision Nocturna" } },
            { "Portee radar map + (Niv.4 : toute la map)", new[] { "Map radar range + (Lv.4: full map)", "Alcance radar mapa + (Nv.4: todo el mapa)" } },
            { "Voile d'Ombre", new[] { "Shadow Veil", "Velo de Sombra" } },
            { "-1 Chasseur | -29% Loups / niv.", new[] { "-1 Hunter | -29% Wolves / lv.", "-1 Cazador | -29% Lobos / nv." } },
            { "Soif d'Adrenaline", new[] { "Adrenaline Thirst", "Sed de Adrenalina" } },
            { "+25% Bonus Sang & Roses (Traque) / niv.", new[] { "+25% Hunted Bonus Blood & Roses / lv.", "+25% Bono Sangre y Rosas (Caza) / nv." } },
            { "Testament Cramoisi", new[] { "Crimson Testament", "Testamento Carmesi" } },
            { "Mort sauve 25/45/65/80/95% des Roses", new[] { "Death keeps 25/45/65/80/95% of Roses", "Muerte guarda 25/45/65/80/95% de Rosas" } },
            { "Calice d'Eternite", new[] { "Chalice of Eternity", "Caliz de Eternidad" } },
            { "+20% Roses / Ascension / niv.", new[] { "+20% Roses / Ascension / lv.", "+20% Rosas / Ascension / nv." } },

            // Sceaux Lunaires
            { "Sceau I : Croissant Pourpre", new[] { "Seal I: Crimson Crescent", "Sello I: Creciente Carmesi" } },
            { "L'ombre s'etend", new[] { "The shadow spreads", "La sombra se extiende" } },
            { "x1.50 Sang | +3 Charme", new[] { "x1.50 Blood | +3 Charm", "x1.50 Sangre | +3 Encanto" } },
            { "Sceau II : Quartier d'Argent", new[] { "Seal II: Silver Quarter", "Sello II: Cuarto de Plata" } },
            { "La meute s'incline", new[] { "The pack bows", "La manada se inclina" } },
            { "x1.65 Sang | +5 Charme | +15% Lune", new[] { "x1.65 Blood | +5 Charm | +15% Moon", "x1.65 Sangre | +5 Encanto | +15% Luna" } },
            { "Sceau III : Gibbeuse Sanglante", new[] { "Seal III: Blood Gibbous", "Sello III: Gibosa Sangrienta" } },
            { "L'Inquisition tremble", new[] { "The Inquisition trembles", "La Inquisicion tiembla" } },
            { "x1.80 Sang | +7 Charme | Offrande de Sang", new[] { "x1.80 Blood | +7 Charm | Blood Offering", "x1.80 Sangre | +7 Encanto | Ofrenda de Sangre" } },
            { "Sceau IV : Eclipse Pourpre", new[] { "Seal IV: Crimson Eclipse", "Sello IV: Eclipse Carmesi" } },
            { "Le soleil vacille", new[] { "The sun falters", "El sol vacila" } },
            { "x2.00 Sang | +9 Charme | +25% Roses", new[] { "x2.00 Blood | +9 Charm | +25% Roses", "x2.00 Sangre | +9 Encanto | +25% Rosas" } },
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
            { "Charme Confirme", new[] { "Proven Charm", "Encanto Confirmado" } },
            { "Charme 35 etudiantes", new[] { "Charm 35 students", "Encanta 35 estudiantes" } },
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
            { "Cercle de Sang", new[] { "Circle of Blood", "Circulo de Sangre" } },
            { "80 sacrifices a vie", new[] { "80 lifetime sacrifices", "80 sacrificios totales" } },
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
            { "Conclave Lunaire", new[] { "Lunar Conclave", "Conclave Lunar" } },
            { "12 Lunes de Sang (x2)", new[] { "12 Blood Moons (x2)", "12 Lunas de Sangre (x2)" } },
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
