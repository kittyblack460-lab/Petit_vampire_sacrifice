namespace CrimsonCampus
{
    public sealed class WardrobeDashStyleDef
    {
        public string Id;
        public string[] Names; // fr, en, es, de, it, pt
        public string[] Descs;
        public double RequiredLifetimeBlood;

        public string GetName() => CrimsonLoc.Pick6(Names[0], Names[1], Names[2], Names[3], Names[4], Names[5]);
        public string GetDesc() => CrimsonLoc.Pick6(Descs[0], Descs[1], Descs[2], Descs[3], Descs[4], Descs[5]);
    }

    /// <summary>Apparences du Dash : purement visuelles, la gothique est offerte et sert de repli.</summary>
    public static partial class WardrobeCatalog
    {
        public const string DefaultDashStyleId = "gothic";
        public const string NeonDashStyleId = "neon";
        private const string DashKeyPrefix = "dash:";

        public static readonly WardrobeDashStyleDef[] DashStyles =
        {
            new WardrobeDashStyleDef
            {
                Id = DefaultDashStyleId,
                Names = new[] { "Chauve-souris gothique", "Gothic Bat", "Murcielago gotico", "Gotische Fledermaus", "Pipistrello gotico", "Morcego gotico" },
                Descs = new[]
                {
                    "Fourrure sombre, ailes cramoisies et voile de cape.",
                    "Dark fur, crimson wings and a trailing cape veil.",
                    "Pelaje oscuro, alas carmesi y velo de capa.",
                    "Dunkles Fell, blutrote Schwingen und ein Umhangschleier.",
                    "Pelo scuro, ali cremisi e velo di mantello.",
                    "Pelo escuro, asas carmesim e veu de capa."
                },
                RequiredLifetimeBlood = 0
            },
            new WardrobeDashStyleDef
            {
                Id = NeonDashStyleId,
                Names = new[] { "Chauve-souris neon", "Neon Bat", "Murcielago neon", "Neon-Fledermaus", "Pipistrello neon", "Morcego neon" },
                Descs = new[]
                {
                    "Corps d'ombre dessine par des tubes de lumiere rose et cyan.",
                    "A body of shadow drawn by pink and cyan light tubes.",
                    "Cuerpo de sombra dibujado por tubos de luz rosa y cian.",
                    "Ein Schattenkoerper, gezeichnet aus rosa und cyanfarbenem Licht.",
                    "Corpo d'ombra disegnato da tubi di luce rosa e ciano.",
                    "Corpo de sombra desenhado por tubos de luz rosa e ciano."
                },
                RequiredLifetimeBlood = 40000
            }
        };

        public static WardrobeDashStyleDef FindDashStyle(string id)
        {
            for (int i = 0; i < DashStyles.Length; i++)
                if (DashStyles[i].Id == id) return DashStyles[i];
            return DashStyles[0];
        }

        public static bool IsDashStyleUnlocked(SaveState state, WardrobeDashStyleDef def)
        {
            if (def == null) return false;
            return def.RequiredLifetimeBlood <= 0 || (state != null && state.lifetimeBlood >= def.RequiredLifetimeBlood);
        }

        /// <summary>Style equipe, ou la gothique s'il est vide, inconnu ou encore verrouille.</summary>
        public static WardrobeDashStyleDef ResolveDashStyle(SaveState state)
        {
            WardrobeDashStyleDef def = FindDashStyle(state != null ? state.wardrobeDashStyleId : DefaultDashStyleId);
            return IsDashStyleUnlocked(state, def) ? def : DashStyles[0];
        }

        /// <summary>Style d'un favori. Vide = favori enregistre avant les styles de Dash : il ne change pas le style du moment.</summary>
        public static string ResolvePresetDashStyle(SaveState state, string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            WardrobeDashStyleDef def = FindDashStyle(id);
            return IsDashStyleUnlocked(state, def) ? def.Id : DefaultDashStyleId;
        }

        private static int CountUnlockedDashStyles(SaveState state)
        {
            int count = 0;
            for (int i = 0; i < DashStyles.Length; i++)
                if (IsDashStyleUnlocked(state, DashStyles[i])) count++;
            return count;
        }

        private static bool IsRewardDashStyleUnlocked(SaveState state, string id)
        {
            WardrobeDashStyleDef def = FindDashStyle(id);
            return def.Id == id && def.RequiredLifetimeBlood > 0 && IsDashStyleUnlocked(state, def);
        }
    }
}
