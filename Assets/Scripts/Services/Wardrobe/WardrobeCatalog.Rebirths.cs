namespace CrimsonCampus
{
    public sealed class WardrobeRebirthDef
    {
        public string Id;
        public string[] Names; // fr, en, es, de, it, pt
        public string[] Descs;

        public string GetName() => CrimsonLoc.Pick6(Names[0], Names[1], Names[2], Names[3], Names[4], Names[5]);
        public string GetDesc() => CrimsonLoc.Pick6(Descs[0], Descs[1], Descs[2], Descs[3], Descs[4], Descs[5]);
    }

    /// <summary>Reveils du vampire apres une Ascension : purement visuels, tous offerts des le debut.</summary>
    public static partial class WardrobeCatalog
    {
        public const string DefaultRebirthId = "headback";

        public static readonly WardrobeRebirthDef[] Rebirths =
        {
            new WardrobeRebirthDef
            {
                Id = DefaultRebirthId,
                Names = new[] { "Premier souffle", "First Breath", "Primer aliento", "Erster Atemzug", "Primo respiro", "Primeiro sopro" },
                Descs = new[]
                {
                    "Il monte de la mare de sang, puis rejette la tete en arriere.",
                    "He rises from the pool of blood, then throws his head back.",
                    "Surge del charco de sangre y echa la cabeza hacia atras.",
                    "Er steigt aus der Blutlache und wirft den Kopf in den Nacken.",
                    "Emerge dalla pozza di sangue e getta la testa all'indietro.",
                    "Ele sobe da poca de sangue e joga a cabeca para tras."
                }
            },
            new WardrobeRebirthDef
            {
                Id = "cocoon",
                Names = new[] { "Cocon de chauves-souris", "Bat Cocoon", "Capullo de murcielagos", "Fledermauskokon", "Bozzolo di pipistrelli", "Casulo de morcegos" },
                Descs = new[]
                {
                    "La nuee se referme en deux ailes, puis elles claquent.",
                    "The swarm closes into two wings, then they snap open.",
                    "El enjambre se cierra en dos alas que se abren de golpe.",
                    "Der Schwarm schliesst sich zu zwei Schwingen, die aufschlagen.",
                    "Lo stormo si chiude in due ali che si spalancano.",
                    "O enxame se fecha em duas asas que se abrem de repente."
                }
            },
            new WardrobeRebirthDef
            {
                Id = "statue",
                Names = new[] { "Statue de sang", "Blood Statue", "Estatua de sangre", "Blutstatue", "Statua di sangue", "Estatua de sangue" },
                Descs = new[]
                {
                    "Le sang le sculpte, durcit, se fissure, puis eclate.",
                    "Blood sculpts him, hardens, cracks, then shatters.",
                    "La sangre lo esculpe, se endurece, se agrieta y estalla.",
                    "Blut formt ihn, erstarrt, bekommt Risse und zerspringt.",
                    "Il sangue lo scolpisce, si indurisce, si crepa ed esplode.",
                    "O sangue o esculpe, endurece, racha e explode."
                }
            },
            new WardrobeRebirthDef
            {
                Id = "coffin",
                Names = new[] { "Cercueil", "Coffin", "Ataud", "Sarg", "Bara", "Caixao" },
                Descs = new[]
                {
                    "Son cercueil sort du sang. Il dort, ouvre les yeux, et sort.",
                    "His coffin rises from the blood. He sleeps, wakes, steps out.",
                    "Su ataud surge de la sangre. Duerme, despierta y sale.",
                    "Sein Sarg steigt aus dem Blut. Er schlaeft, erwacht, tritt heraus.",
                    "La sua bara emerge dal sangue. Dorme, si sveglia ed esce.",
                    "Seu caixao surge do sangue. Ele dorme, acorda e sai."
                }
            }
        };

        /// <summary>Reveil choisi ; celui par defaut si le nom est vide ou inconnu.</summary>
        public static WardrobeRebirthDef ResolveRebirth(SaveState state)
        {
            string id = state != null ? state.wardrobeRebirthId : null;
            for (int i = 0; i < Rebirths.Length; i++)
                if (Rebirths[i].Id == id) return Rebirths[i];
            return Rebirths[0];
        }

        /// <summary>Reveil d'un favori. Vide = favori d'avant les reveils : il ne change pas celui du moment.</summary>
        public static string ResolvePresetRebirth(string id)
        {
            for (int i = 0; i < Rebirths.Length; i++)
                if (Rebirths[i].Id == id) return id;
            return "";
        }
    }
}
