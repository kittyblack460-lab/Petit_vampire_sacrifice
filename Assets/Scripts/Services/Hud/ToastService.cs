using System.Collections.Generic;

namespace CrimsonCampus
{
    /// <summary>Gestion du cycle de vie des toasts (anti-empilement + messages compacts).</summary>
    public static class ToastService
    {
        public const int MaxVisibleToasts = 1;
        public const float MaxToastDuration = 1.9f;

        public static void Tick(List<(string msg, float time)> toasts, float dt)
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                float nt = toasts[i].time - dt;
                if (nt <= 0f) toasts.RemoveAt(i);
                else toasts[i] = (toasts[i].msg, nt);
            }
        }

        /// <summary>
        /// Garantit au plus 1 toast actif, raccourcit les anciens messages verbeux
        /// et borne la duree d'affichage pour eviter toute surcharge visuelle.
        /// </summary>
        public static void EnforceClarity(List<(string msg, float time)> toasts, bool suppressForBanner)
        {
            if (toasts == null || toasts.Count == 0) return;

            if (suppressForBanner)
            {
                toasts.Clear();
                return;
            }

            while (toasts.Count > MaxVisibleToasts)
                toasts.RemoveAt(0);

            var top = toasts[0];
            string compact = CompactMessage(top.msg);
            float clampedTime = top.time > MaxToastDuration ? MaxToastDuration : top.time;
            if (compact != top.msg || clampedTime != top.time)
                toasts[0] = (compact, clampedTime);
        }

        public static string CompactMessage(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return "";

            // Comparaison avec le texte traduit : fonctionne dans les 6 langues.
            if (msg == CrimsonLoc.Pick("L'Inquisiteur d'Argent a perdu ta trace.",
                    "The Silver Inquisitor lost your trail.",
                    "El Inquisidor de Plata perdio tu rastro."))
                return CrimsonLoc.Pick("INQUISITEUR SEME", "INQUISITOR LOST", "INQUISIDOR PERDIDO");
            if (msg == CrimsonLoc.Pick("Le Chasseur de Vampire a perdu ta trace.",
                    "The Vampire Hunter lost your trail.",
                    "El Cazador de Vampiros perdio tu rastro."))
                return CrimsonLoc.Pick("CHASSEUR SEME", "HUNTER LOST", "CAZADOR PERDIDO");
            if (msg == CrimsonLoc.Pick("Un Loup-Garou Alpha s'est retire dans la nuit.",
                    "An Alpha Werewolf retreated into the night.",
                    "Un Hombre Lobo Alfa se retiro en la noche."))
                return CrimsonLoc.Pick("ALPHA RETIRE", "ALPHA RETREATED", "ALFA RETIRADO");
            if (msg == CrimsonLoc.Pick("Un Loup-Garou s'est retire dans la nuit.",
                    "A Werewolf retreated into the night.",
                    "Un Hombre Lobo se retiro en la noche."))
                return CrimsonLoc.Pick("LOUP RETIRE", "WOLF RETREATED", "LOBO RETIRADO");
            if (msg == CrimsonLoc.Pick("DANGER : Un Inquisiteur d'Argent traque ta meute !",
                    "DANGER: A Silver Inquisitor is hunting your pack!",
                    "PELIGRO: Un Inquisidor de Plata caza tu manada!"))
                return CrimsonLoc.Pick("INQUISITEUR !", "INQUISITOR!", "INQUISIDOR!");
            if (msg == CrimsonLoc.Pick("DANGER : Un Chasseur de Vampire a repere ta meute !",
                    "DANGER: A Vampire Hunter spotted your pack!",
                    "PELIGRO: Un Cazador de Vampiros avisto tu manada!"))
                return CrimsonLoc.Pick("CHASSEUR !", "HUNTER!", "CAZADOR!");
            if (msg == CrimsonLoc.Pick("DANGER : Un Loup-Garou ALPHA entre en chasse !",
                    "DANGER: An ALPHA Werewolf joins the hunt!",
                    "PELIGRO: Un Hombre Lobo ALFA entra en caza!"))
                return CrimsonLoc.Pick("LOUP ALPHA !", "ALPHA WOLF!", "LOBO ALFA!");
            if (msg == CrimsonLoc.Pick("DANGER : Un Loup-Garou est attire par ton sang !",
                    "DANGER: A Werewolf is drawn to your blood!",
                    "PELIGRO: Un Hombre Lobo es atraido por tu sangre!"))
                return CrimsonLoc.Pick("LOUP-GAROU !", "WEREWOLF!", "HOMBRE LOBO!");
            if (msg == CrimsonLoc.Pick("LUNE DE SANG (FRENESIE) ! x2 Sang & Vitesse, mais les Loups s'enragent (18s) !",
                    "BLOOD MOON FRENZY! x2 Blood & Speed, but Werewolves go berserk (18s)!",
                    "LUNA DE SANGRE (FRENESI)! x2 Sangre y Velocidad, pero los Lobos se enfurecen (18s)!"))
                return CrimsonLoc.Pick("LUNE DE SANG x2 (18s)", "BLOOD MOON x2 (18s)", "LUNA DE SANGRE x2 (18s)");
            if (msg == CrimsonLoc.Pick("Nouvelle run a zero ! Fais une Ascension volontaire avant de mourir pour garder tes Roses.",
                    "Fresh run from scratch! Trigger a voluntary Ascension before dying to keep your Roses.",
                    "Nueva partida desde cero! Haz una Ascension voluntaria antes de morir para conservar tus Rosas."))
                return CrimsonLoc.Pick("NOUVELLE RUN", "NEW RUN", "NUEVA PARTIDA");
            if (msg == CrimsonLoc.Pick("Grimoire Eternel ouvert. Investis tes Roses Eternelles !",
                    "Eternal Grimoire opened. Invest your Eternal Roses!",
                    "Grimorio Eterno abierto. Invierte tus Rosas Eternas!"))
                return CrimsonLoc.Pick("GRIMOIRE ETERNEL", "ETERNAL GRIMOIRE", "GRIMORIO ETERNO");
            string threatPrefix = CrimsonLoc.Pick6("MENACE NIV.", "THREAT LV.", "AMENAZA NV.", "GEFAHR ST.", "MINACCIA LIV.", "AMEACA NV.");
            if (msg.StartsWith(threatPrefix, System.StringComparison.Ordinal))
            {
                int bang = msg.IndexOf('!');
                if (bang > 0) return msg.Substring(0, bang + 1);
            }
            if (msg.Length > 44) return msg.Substring(0, 41) + "...";

            return msg;
        }
    }
}
