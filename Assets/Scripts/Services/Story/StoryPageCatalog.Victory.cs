using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Victory chapter catalog (4 illustrated ink-on-parchment pages) celebrating
    /// Eternal Night and the crowning of the Vampire King.
    /// </summary>
    public static partial class StoryPageCatalog
    {
        public const int VictoryPageCount = 4;

        private static readonly StoryPageDef[] VictoryPages =
        {
            new StoryPageDef(
                "Story/victory_page_01_blood_moon",
                "I",
                StoryPageFxKind.VictoryBloodMoon,
                "La Lune de Sang",
                "The Blood Moon",
                "La Luna de Sangre",
                "Le sacrifice est accompli. Au-dessus des flèches gothiques, la pleine lune s'embrase d'un rouge sang éternel et noie la nuit sous des rayons cramoisis.",
                "The offering is complete. Above the gothic spires, the full moon ignites in eternal blood-red and floods the night with crimson rays.",
                "La ofrenda se ha cumplido. Sobre las agujas góticas, la luna llena arde en un rojo sangre eterno e inunda la noche con rayos carmesí.",
                1.03f,
                1.11f,
                new Vector2(0.0f, -0.20f),
                new Vector2(0.0f, 0.14f),
                9.2f,
                true),

            new StoryPageDef(
                "Story/victory_page_02_castle_rises",
                "II",
                StoryPageFxKind.VictoryCastleRise,
                "L'Éveil du Château",
                "Awakening of the Castle",
                "El Despertar del Castillo",
                "La terre gronde et se fend sous l'appel lunaire. Dans un nuage de poussière et d'ombres, un château gothique colossal surgit des profondeurs du sol.",
                "The earth trembles and splits beneath the lunar call. Amid billowing dust and shadow, a colossal gothic castle rises from the depths of the ground.",
                "La tierra tiembla y se abre ante la llamada lunar. Entre nubes de polvo y sombras, un colosal castillo gótico emerge de las entrañas del suelo.",
                1.08f,
                1.02f,
                new Vector2(0.0f, 0.24f),
                new Vector2(0.0f, -0.18f),
                9.4f,
                false),

            new StoryPageDef(
                "Story/victory_page_03_vampires_free",
                "III",
                StoryPageFxKind.VictoryVampiresFree,
                "La Libération des Vampires",
                "Liberation of the Vampires",
                "La Liberación de los Vampiros",
                "Les lourdes grilles du château s'ouvrent enfin. Libérés de la peur du soleil, les vampires s'élancent par dizaines dans la nuit rouge, libres à jamais.",
                "The towering iron gates swing wide at last. Freed from the terror of daylight, vampires pour forth by the dozens into the crimson night, forever unbound.",
                "Las inmensas rejas del castillo se abren al fin. Libres del temor al sol, decenas de vampiros salen a la noche carmesí, libres para siempre.",
                1.03f,
                1.10f,
                new Vector2(-0.22f, 0.08f),
                new Vector2(0.22f, -0.06f),
                9.4f,
                false),

            new StoryPageDef(
                "Story/victory_page_04_vampire_king",
                "IV",
                StoryPageFxKind.VictoryVampireKing,
                "Le Roi des Vampires",
                "The Vampire King",
                "El Rey de los Vampiros",
                "Devant son château et son peuple libéré, notre héros ceint la couronne d'or et de rubis. Sous la Nuit Éternelle, il règne désormais en Roi des Vampires.",
                "Before his castle and his liberated kin, our hero claims the crown of gold and rubies. Beneath Eternal Night, he now reigns as the Vampire King.",
                "Ante su castillo y su pueblo liberado, nuestro héroe ciñe la corona de oro y rubíes. Bajo la Noche Eterna, reina ahora como el Rey de los Vampiros.",
                1.02f,
                1.12f,
                new Vector2(0.0f, 0.14f),
                new Vector2(0.0f, -0.14f),
                10.0f,
                true)
        };

        private static readonly Texture2D[] VictoryTextureCache = new Texture2D[VictoryPageCount];
        private static readonly bool[] VictoryLoadAttempted = new bool[VictoryPageCount];

        private static StoryPageDef GetVictoryPage(int index)
        {
            int clamped = Mathf.Clamp(index, 0, VictoryPageCount - 1);
            return VictoryPages[clamped];
        }

        private static Texture2D GetVictoryPageTexture(int index)
        {
            if (index < 0 || index >= VictoryPageCount) return null;
            if (VictoryTextureCache[index] != null) return VictoryTextureCache[index];
            if (VictoryLoadAttempted[index]) return null;

            VictoryLoadAttempted[index] = true;
            string relPath = VictoryPages[index].ResourcePath;
            Texture2D tex = PixelArtCache.LoadArtTex(relPath);
            if (tex == null)
                tex = Resources.Load<Texture2D>("GothicArt/" + relPath);
            VictoryTextureCache[index] = tex;
            return tex;
        }
    }
}
