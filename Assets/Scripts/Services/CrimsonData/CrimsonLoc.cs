using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Localisation centralisee : 6 langues (Francais, English, Espanol, Deutsch, Italiano, Portugues)
    /// Anglais par defaut, avec detection au premier lancement sur Android et iOS.
    /// </summary>
    public static partial class CrimsonLoc
    {
        private const string PrefLang = "cc_lang";
        private const int English = 1;

        public static readonly string[] LanguageNames =
        {
            "Francais",
            "English",
            "Espanol",
            "Deutsch",
            "Italiano",
            "Portugues"
        };

        public static readonly string[] LanguageCodes =
        {
            "FR",
            "EN",
            "ES",
            "DE",
            "IT",
            "PT"
        };

        private static readonly Dictionary<string, string[]> AudioOptionTr = new Dictionary<string, string[]>
        {
            { "Alertes Ennemis", new[] { "Enemy Alerts", "Alertas Enemigos", "Feind-Alarme", "Avvisi Nemici", "Alertas Inimigos" } },
            { "Normal", new[] { "Normal", "Normal", "Normal", "Normale", "Normal" } },
            { "Renforce (+25%)", new[] { "Boosted (+25%)", "Reforzado (+25%)", "Verstarkt (+25%)", "Potenziato (+25%)", "Reforcado (+25%)" } }
        };

        private static int _language = -1;

        public static int Language
        {
            get
            {
                if (_language < 0)
                {
                    _language = ResolveLanguage(PlayerPrefs.GetInt(PrefLang, -1),
                        Application.platform, Application.systemLanguage);
                }
                return _language;
            }
        }

        public static int DetectSystemLanguage()
        {
            return ResolveLanguage(-1, Application.platform, Application.systemLanguage);
        }

        internal static int ResolveLanguage(int savedLanguage, RuntimePlatform platform, SystemLanguage systemLanguage)
        {
            if (savedLanguage >= 0 && savedLanguage < LanguageNames.Length)
                return savedLanguage;

            if (platform != RuntimePlatform.Android && platform != RuntimePlatform.IPhonePlayer)
                return English;

            switch (systemLanguage)
            {
                case SystemLanguage.French: return 0;
                case SystemLanguage.English: return English;
                case SystemLanguage.Spanish: return 2;
                case SystemLanguage.German: return 3;
                case SystemLanguage.Italian: return 4;
                case SystemLanguage.Portuguese: return 5;
                default: return English;
            }
        }

        public static string GetLanguageName(int index)
        {
            return LanguageNames[Mathf.Clamp(index, 0, LanguageNames.Length - 1)];
        }

        public static string GetLanguageCode(int index)
        {
            return LanguageCodes[Mathf.Clamp(index, 0, LanguageCodes.Length - 1)];
        }

        public static void SetLanguage(int lang)
        {
            _language = Mathf.Clamp(lang, 0, LanguageNames.Length - 1);
            PlayerPrefs.SetInt(PrefLang, _language);
            PlayerPrefs.Save();
        }

        public static string Pick(string fr, string en, string es)
        {
            int l = Language;
            if (l == 0) return fr;
            if (l == 1) return en;
            if (l == 2) return es;

            // Pour Deutsch (3), Italiano (4), Portugues (5) :
            // recherche dans le dictionnaire etendu puis dans Tr, sinon repli propre vers l'anglais.
            string translated;
            if (TryTranslateExtra(fr, en, l, out translated))
                return translated;

            if (!string.IsNullOrEmpty(fr) && Tr.TryGetValue(fr, out string[] v) && v != null && v.Length >= l)
                return v[l - 1];

            if (!string.IsNullOrEmpty(fr) && AudioOptionTr.TryGetValue(fr, out string[] av) && av != null && av.Length >= l)
                return av[l - 1];

            return !string.IsNullOrEmpty(en) ? en : fr;
        }

        public static string Pick6(string fr, string en, string es, string de, string it, string pt)
        {
            switch (Language)
            {
                case 1: return en;
                case 2: return es;
                case 3: return de;
                case 4: return it;
                case 5: return pt;
                default: return fr;
            }
        }

        public static string T(string fr)
        {
            if (string.IsNullOrEmpty(fr)) return fr;
            int l = Language;
            if (l == 0) return fr;
            string[] v;
            if (Tr.TryGetValue(fr, out v) && v != null)
            {
                if (v.Length >= l && !string.IsNullOrEmpty(v[l - 1]))
                    return v[l - 1];
                if (v.Length >= 1 && !string.IsNullOrEmpty(v[0]))
                    return v[0];
            }
            if (AudioOptionTr.TryGetValue(fr, out v) && v != null)
            {
                if (v.Length >= l && !string.IsNullOrEmpty(v[l - 1]))
                    return v[l - 1];
                if (v.Length >= 1 && !string.IsNullOrEmpty(v[0]))
                    return v[0];
            }
            string extra;
            if (l >= 3 && TryTranslateExtra(fr, null, l, out extra))
                return extra;
            return fr;
        }

        public static string Tf(string fr, params object[] args)
        {
            return string.Format(T(fr), args);
        }
    }
}
