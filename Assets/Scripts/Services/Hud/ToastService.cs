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

            if (msg.Contains("Inquisiteur d'Argent traque") || msg.Contains("Silver Inquisitor") || msg.Contains("Inquisidor de Plata"))
                return CrimsonLoc.Pick("INQUISITEUR !", "INQUISITOR!", "INQUISIDOR!");
            if (msg.Contains("Chasseur de Vampire a repere") || msg.Contains("Vampire Hunter spotted") || msg.Contains("Cazador de Vampiros"))
                return CrimsonLoc.Pick("CHASSEUR !", "HUNTER!", "CAZADOR!");
            if (msg.Contains("Loup-Garou ALPHA entre") || msg.Contains("ALPHA Werewolf") || msg.Contains("Hombre Lobo ALFA"))
                return CrimsonLoc.Pick("LOUP ALPHA !", "ALPHA WOLF!", "LOBO ALFA!");
            if (msg.Contains("Loup-Garou est attire") || msg.Contains("Werewolf is drawn") || msg.Contains("Hombre Lobo atraido"))
                return CrimsonLoc.Pick("LOUP-GAROU !", "WEREWOLF!", "HOMBRE LOBO!");
            if (msg.Contains("Inquisiteur d'Argent a perdu") || msg.Contains("Silver Inquisitor lost") || msg.Contains("Inquisidor perdio"))
                return CrimsonLoc.Pick("INQUISITEUR SEME", "INQUISITOR LOST", "INQUISIDOR PERDIDO");
            if (msg.Contains("Chasseur de Vampire a perdu") || msg.Contains("Vampire Hunter lost") || msg.Contains("Cazador perdio"))
                return CrimsonLoc.Pick("CHASSEUR SEME", "HUNTER LOST", "CAZADOR PERDIDO");
            if (msg.Contains("Loup-Garou Alpha s'est retire") || msg.Contains("Alpha Werewolf retreated") || msg.Contains("Lobo Alfa se retiro"))
                return CrimsonLoc.Pick("ALPHA RETIRE", "ALPHA RETREATED", "ALFA RETIRADO");
            if (msg.Contains("Loup-Garou s'est retire") || msg.Contains("Werewolf retreated") || msg.Contains("Hombre Lobo se retiro"))
                return CrimsonLoc.Pick("LOUP RETIRE", "WOLF RETREATED", "LOBO RETIRADO");
            if (msg.StartsWith("LUNE DE SANG !") || msg.StartsWith("BLOOD MOON!") || msg.StartsWith("LUNA DE SANGRE!"))
                return CrimsonLoc.Pick("LUNE DE SANG x2 (18s)", "BLOOD MOON x2 (18s)", "LUNA DE SANGRE x2 (18s)");
            if (msg.StartsWith("Nouvelle run commencee") || msg.StartsWith("New run started") || msg.StartsWith("Nueva partida iniciada"))
                return CrimsonLoc.Pick("NOUVELLE RUN", "NEW RUN", "NUEVA PARTIDA");
            if (msg.StartsWith("Grimoire Eternel ouvert") || msg.StartsWith("Eternal Grimoire opened") || msg.StartsWith("Grimorio Eterno abierto"))
                return CrimsonLoc.Pick("GRIMOIRE ETERNEL", "ETERNAL GRIMOIRE", "GRIMORIO ETERNO");
            if (msg.StartsWith("Un Personnage Mystere est apparu : "))
                return CrimsonLoc.Pick("MYSTERE : ", "MYSTERY: ", "MISTERIO: ") + msg.Substring("Un Personnage Mystere est apparu : ".Length).TrimEnd('!', ' ');
            if (msg.StartsWith("A Mystery Character appeared: "))
                return "MYSTERY: " + msg.Substring("A Mystery Character appeared: ".Length).TrimEnd('!', ' ');
            if (msg.StartsWith("Un Personaje Misterioso aparecio: "))
                return "MISTERIO: " + msg.Substring("Un Personaje Misterioso aparecio: ".Length).TrimEnd('!', ' ');
            if (msg.StartsWith("Amelioration acquise : "))
                return msg.Substring("Amelioration acquise : ".Length);
            if (msg.StartsWith("Upgrade acquired: "))
                return msg.Substring("Upgrade acquired: ".Length);
            if (msg.StartsWith("Mejora adquirida: "))
                return msg.Substring("Mejora adquirida: ".Length);
            if (msg.StartsWith("MENACE NIV.") || msg.StartsWith("THREAT LV.") || msg.StartsWith("AMENAZA NV."))
            {
                int bang = msg.IndexOf('!');
                if (bang > 0) return msg.Substring(0, bang + 1);
            }
            if (msg.Contains("s'est evanoui dans la brume") || msg.Contains("vanished into the mist") || msg.Contains("se desvanecio en la niebla"))
                return CrimsonLoc.Pick("MYSTERE DISPARU", "MYSTERY VANISHED", "MISTERIO DESAPARECIDO");
            if (msg.Contains("s'incline et disparait") || msg.Contains("bows and vanishes") || msg.Contains("se inclina y desaparece"))
                return CrimsonLoc.Pick("PACTE SCELLE", "PACT SEALED", "PACTO SELLADO");
            if (msg.Length > 44) return msg.Substring(0, 41) + "...";

            return msg;
        }
    }
}
