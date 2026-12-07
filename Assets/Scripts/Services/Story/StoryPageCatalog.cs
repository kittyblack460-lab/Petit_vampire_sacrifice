using UnityEngine;

namespace CrimsonCampus
{
    public enum StoryChapterId
    {
        Intro = 0,
        Victory = 1
    }

    public enum StoryPageFxKind
    {
        SunBeams = 0,
        CrimsonEclipse = 1,
        MorganaOrb = 2,
        NightMist = 3,
        CampusLanterns = 4,
        VampireGlint = 5,
        VictoryBloodMoon = 6,
        VictoryCastleRise = 7,
        VictoryVampiresFree = 8,
        VictoryVampireKing = 9
    }

    public readonly struct StoryPageDef
    {
        public readonly string ResourcePath;
        public readonly string RomanNumeral;
        public readonly StoryPageFxKind FxKind;
        public readonly string TitleFr;
        public readonly string TitleEn;
        public readonly string TitleEs;
        public readonly string CaptionFr;
        public readonly string CaptionEn;
        public readonly string CaptionEs;
        public readonly float StartZoom;
        public readonly float EndZoom;
        public readonly Vector2 StartPan;
        public readonly Vector2 EndPan;
        public readonly float AutoDurationSec;
        public readonly bool TriggerRevealCue;

        public StoryPageDef(
            string resourcePath,
            string romanNumeral,
            StoryPageFxKind fxKind,
            string titleFr,
            string titleEn,
            string titleEs,
            string captionFr,
            string captionEn,
            string captionEs,
            float startZoom,
            float endZoom,
            Vector2 startPan,
            Vector2 endPan,
            float autoDurationSec,
            bool triggerRevealCue)
        {
            ResourcePath = resourcePath;
            RomanNumeral = romanNumeral;
            FxKind = fxKind;
            TitleFr = titleFr;
            TitleEn = titleEn;
            TitleEs = titleEs;
            CaptionFr = captionFr;
            CaptionEn = captionEn;
            CaptionEs = captionEs;
            StartZoom = startZoom;
            EndZoom = endZoom;
            StartPan = startPan;
            EndPan = endPan;
            AutoDurationSec = autoDurationSec;
            TriggerRevealCue = triggerRevealCue;
        }

        public string GetTitle() => CrimsonLoc.Pick(TitleFr, TitleEn, TitleEs);
        public string GetCaption() => CrimsonLoc.Pick(CaptionFr, CaptionEn, CaptionEs);
    }

    /// <summary>
    /// Catalog of the 6 illustrated ink-on-parchment storybook pages narrating the origin
    /// of Vampire Ascension / Crimson Campus, with trilingual captions and Ken Burns cues.
    /// </summary>
    public static partial class StoryPageCatalog
    {
        public const int PageCount = 6;

        private static readonly StoryPageDef[] Pages =
        {
            new StoryPageDef(
                "Story/story_page_01_sun",
                "I",
                StoryPageFxKind.SunBeams,
                "La Malédiction du Soleil",
                "Curse of the Sun",
                "La Maldición del Sol",
                "Brûlé par l'aube impitoyable, notre vampire recule dans l'ombre glacée des pierres. Un seul désir le hante : ne plus jamais fuir la lumière du jour.",
                "Scorched by merciless daylight, our vampire retreats into cold stone shadows. One longing consumes him: never to hide from the sun again.",
                "Quemado por el alba implacable, nuestro vampiro retrocede hacia la fría sombra de la piedra. Un solo anhelo lo consume: no volver jamás a ocultarse del sol.",
                1.03f,
                1.10f,
                new Vector2(-0.28f, -0.15f),
                new Vector2(0.24f, 0.10f),
                9.2f,
                false),

            new StoryPageDef(
                "Story/story_page_02_prophecy",
                "II",
                StoryPageFxKind.CrimsonEclipse,
                "La Prophétie Oubliée",
                "The Forgotten Prophecy",
                "La Profecía Olvidada",
                "Un ancien grimoire astral révèle une éclipse interdite : le soleil peut être voilé à jamais dans une Nuit Éternelle... au prix d'un océan de sang.",
                "An ancient celestial chart unveils a forbidden eclipse: the sun can be veiled forever in Eternal Night... at the price of an unimaginable sea of blood.",
                "Un antiguo códice celestial revela un eclipse prohibido: el sol puede ocultarse para siempre en la Noche Eterna... a cambio de un mar inimaginable de sangre.",
                1.09f,
                1.02f,
                new Vector2(0.18f, -0.22f),
                new Vector2(-0.14f, 0.14f),
                9.4f,
                false),

            new StoryPageDef(
                "Story/story_page_03_morgana",
                "III",
                StoryPageFxKind.MorganaOrb,
                "Le Défi de Morgana",
                "Morgana's Dare",
                "El Reto de Morgana",
                "« Voiler le soleil à jamais ? Quelle charmante illusion... » D'un sourire railleur, Morgana la Sorcière Lunaire lance son défi impossible : seul un océan de sang pourrait éveiller la Lune Éternelle. « Bonne chance. »",
                "\"Veil the sun forever? How adorable...\" With a mocking smirk, Morgana the Lunar Witch issues her impossible dare: only a colossal sea of blood could awaken the Eternal Moon. \"Good luck with that.\"",
                "«¿Ocultar el sol para siempre? Qué adorable...» Con una sonrisa burlona, Morgana la Bruja Lunar lanza su reto imposible: solo un mar colosal de sangre podría despertar la Luna Eterna. «Buena suerte con eso.»",
                1.02f,
                1.10f,
                new Vector2(-0.20f, 0.12f),
                new Vector2(0.16f, -0.14f),
                9.6f,
                true),

            new StoryPageDef(
                "Story/story_page_04_wandering",
                "IV",
                StoryPageFxKind.NightMist,
                "Errance dans la Brume",
                "Wandering in Doubt",
                "Errante en la Niebla",
                "Seul dans les ruelles noyées de brouillard, le vampire rumine en silence. Où donc réunir autant de cœurs à charmer et autant de sang à offrir ?",
                "Alone along misty gothic streets, the vampire broods in silence. Where on earth could one gather so many charmed hearts and so much blood?",
                "Solo por las calles góticas envueltas en bruma, el vampiro medita en silencio. ¿Dónde diablos reunir tantos corazones seducidos y tanta sangre?",
                1.03f,
                1.09f,
                new Vector2(-0.34f, 0.04f),
                new Vector2(0.32f, -0.06f),
                9.0f,
                false),

            new StoryPageDef(
                "Story/story_page_05_university",
                "V",
                StoryPageFxKind.CampusLanterns,
                "Rires derrière les Grilles",
                "Laughter Beyond the Gates",
                "Risas tras las Rejas",
                "En longeant les grilles d'une université animée, il découvre une cour baignée de lanternes où rient et s'amusent des dizaines de jeunes étudiantes.",
                "Passing the wrought-iron gates of a lively university campus at night, he glimpses a lantern-lit courtyard filled with young women laughing together.",
                "Al pasar junto a las rejas de hierro de un animado campus universitario, descubre un patio iluminado por faroles donde decenas de jóvenes ríen juntas.",
                1.09f,
                1.02f,
                new Vector2(0.24f, 0.14f),
                new Vector2(-0.20f, -0.10f),
                9.4f,
                false),

            new StoryPageDef(
                "Story/story_page_06_solution",
                "VI",
                StoryPageFxKind.VampireGlint,
                "La Solution Écarlate",
                "The Crimson Solution",
                "La Solución Carmesí",
                "Un sourire entendu effleure ses lèvres, ses yeux s'embrasent de pourpre et les chauves-souris s'élancent vers la lune : la solution est juste ici.",
                "A knowing smile curves his lips, crimson eyes gleaming as bats rise into the moonlight: the solution is right here.",
                "Una sonrisa astuta dibuja sus labios, sus ojos brillan en carmesí y los murciélagos alzan el vuelo hacia la luna: la solución está justo aquí.",
                1.02f,
                1.12f,
                new Vector2(0.0f, 0.18f),
                new Vector2(0.0f, -0.14f),
                9.7f,
                true)
        };

        private static readonly Texture2D[] TextureCache = new Texture2D[PageCount];
        private static readonly bool[] LoadAttempted = new bool[PageCount];

        public static int GetPageCount(StoryChapterId chapter)
        {
            return chapter == StoryChapterId.Victory ? VictoryPageCount : PageCount;
        }

        public static StoryPageDef GetPage(int index)
        {
            return GetPage(StoryChapterId.Intro, index);
        }

        public static StoryPageDef GetPage(StoryChapterId chapter, int index)
        {
            if (chapter == StoryChapterId.Victory)
                return GetVictoryPage(index);
            int clamped = Mathf.Clamp(index, 0, PageCount - 1);
            return Pages[clamped];
        }

        public static Texture2D GetPageTexture(int index)
        {
            return GetPageTexture(StoryChapterId.Intro, index);
        }

        public static Texture2D GetPageTexture(StoryChapterId chapter, int index)
        {
            if (chapter == StoryChapterId.Victory)
                return GetVictoryPageTexture(index);

            if (index < 0 || index >= PageCount) return null;
            if (TextureCache[index] != null) return TextureCache[index];
            if (LoadAttempted[index]) return null;

            LoadAttempted[index] = true;
            string relPath = Pages[index].ResourcePath;
            Texture2D tex = PixelArtCache.LoadArtTex(relPath);
            if (tex == null)
                tex = Resources.Load<Texture2D>("GothicArt/" + relPath);
            TextureCache[index] = tex;
            return tex;
        }

        public static void PreloadAll()
        {
            PreloadChapter(StoryChapterId.Intro);
        }

        public static void PreloadChapter(StoryChapterId chapter)
        {
            int count = GetPageCount(chapter);
            for (int i = 0; i < count; i++)
                GetPageTexture(chapter, i);
        }
    }
}
