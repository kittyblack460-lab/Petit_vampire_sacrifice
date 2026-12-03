using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Banque de SFX proceduraux: construit et stocke les clips, variantes et l'ambiance nocturne.
    public class RetroSfxBank
    {
        private readonly Dictionary<string, AudioClip[]> _variants = new Dictionary<string, AudioClip[]>();

        public AudioClip AmbienceClip { get; private set; }

        public void Build()
        {
            Dispose();

            // SFX frequents avec variantes pre-synthetisees pour eviter la monotonie
            Register("woo",
                RetroSfxSynth.CreateWooClip("woo_0", 0),
                RetroSfxSynth.CreateWooClip("woo_1", 1),
                RetroSfxSynth.CreateWooClip("woo_2", 2));

            Register("pulse",
                RetroSfxSynth.CreatePulseClip("pulse_0", 0),
                RetroSfxSynth.CreatePulseClip("pulse_1", 1),
                RetroSfxSynth.CreatePulseClip("pulse_2", 2));

            Register("bat_dash",
                RetroSfxSynth.CreateBatDashClip("bat_dash_0", 0),
                RetroSfxSynth.CreateBatDashClip("bat_dash_1", 1),
                RetroSfxSynth.CreateBatDashClip("bat_dash_2", 2));

            Register("hunter_alert",
                RetroSfxSynth.CreateHunterAlertClip("hunter_alert_0", 0),
                RetroSfxSynth.CreateHunterAlertClip("hunter_alert_1", 1),
                RetroSfxSynth.CreateHunterAlertClip("hunter_alert_2", 2));

            Register("boss_hit",
                RetroV4SfxSynth.CreateBossHitClip("boss_hit_0", 0),
                RetroV4SfxSynth.CreateBossHitClip("boss_hit_1", 1),
                RetroV4SfxSynth.CreateBossHitClip("boss_hit_2", 2));

            Register("sacrifice_boom",
                RetroSfxSynth.CreateSacrificeBoomClip("sacrifice_boom_0", 0),
                RetroSfxSynth.CreateSacrificeBoomClip("sacrifice_boom_1", 1));

            Register("perfect_dodge",
                RetroSfxSynth.CreatePerfectDodgeClip("perfect_dodge_0", 0),
                RetroSfxSynth.CreatePerfectDodgeClip("perfect_dodge_1", 1));

            Register("wolf_howl",
                RetroSfxSynth.CreateWolfHowlClip("wolf_howl_0", 0),
                RetroSfxSynth.CreateWolfHowlClip("wolf_howl_1", 1));

            // SFX principaux & rituels
            Register("buy", RetroSfxSynth.CreateBuyClip("buy"));
            Register("moon", RetroSfxSynth.CreateMoonClip("moon"));
            Register("sacrifice_start", RetroSfxSynth.CreateSacrificeStartClip("sacrifice_start"));
            Register("death", RetroSfxSynth.CreateDeathClip("death"));

            // SFX v3 (bouclier, alpha, ascension, meta, menace)
            Register("shield_break", RetroSfxSynth.CreateShieldBreakClip("shield_break"));
            Register("alpha_howl", RetroSfxSynth.CreateAlphaHowlClip("alpha_howl"));
            Register("prestige_ascend", RetroSfxSynth.CreatePrestigeAscendClip("prestige_ascend"));
            Register("meta_buy", RetroSfxSynth.CreateMetaBuyClip("meta_buy"));
            Register("threat_up", RetroSfxSynth.CreateThreatUpClip("threat_up"));

            // SFX v4 (Boss, Personnages Mysteres, Missions, Lune Eternelle, Nuit Eternelle)
            Register("boss_spawn", RetroV4SfxSynth.CreateBossSpawnClip("boss_spawn"));
            Register("boss_defeat", RetroV4SfxSynth.CreateBossDefeatClip("boss_defeat"));
            Register("mystery_chime", RetroV4SfxSynth.CreateMysteryChimeClip("mystery_chime"));
            Register("mission_complete", RetroV4SfxSynth.CreateMissionCompleteClip("mission_complete"));
            Register("moon_offer", RetroV4SfxSynth.CreateMoonOfferClip("moon_offer"));
            Register("eternal_night", RetroV4SfxSynth.CreateEternalNightClip("eternal_night"));
            Register("victory_moon_quake", RetroV4SfxSynth.CreateVictoryMoonQuakeClip("victory_moon_quake"));
            Register("splash_bite", RetroV4SfxSynth.CreateSplashBiteClip("splash_bite"));
            Register("story_page_turn", RetroV4SfxSynth.CreateStoryPageTurnClip("story_page_turn"));
            Register("story_ink_reveal", RetroV4SfxSynth.CreateStoryInkRevealClip("story_ink_reveal"));
            Register("story_ink_sketch",
                RetroV4SfxSynth.CreateStoryInkSketchClip("story_ink_sketch_0", 0),
                RetroV4SfxSynth.CreateStoryInkSketchClip("story_ink_sketch_1", 1));
            Register("story_watercolor_splash",
                RetroV4SfxSynth.CreateStoryWatercolorSplashClip("story_watercolor_splash_0", 0),
                RetroV4SfxSynth.CreateStoryWatercolorSplashClip("story_watercolor_splash_1", 1));

            // SFX super-pouvoirs (Temps Ralenti, Gel Glacial, Invisibilite)
            Register("clock_tick", RetroSuperPowerSfxSynth.CreateClockTickClip("clock_tick"));
            Register("clock_tock", RetroSuperPowerSfxSynth.CreateClockTockClip("clock_tock"));
            Register("ice_freeze",
                RetroSuperPowerSfxSynth.CreateIceFreezeClip("ice_freeze_0", 0),
                RetroSuperPowerSfxSynth.CreateIceFreezeClip("ice_freeze_1", 1));
            Register("ice_shatter",
                RetroSuperPowerSfxSynth.CreateIceShatterClip("ice_shatter_0", 0),
                RetroSuperPowerSfxSynth.CreateIceShatterClip("ice_shatter_1", 1));
            Register("invis_enter",
                RetroSuperPowerSfxSynth.CreateInvisEnterClip("invis_enter_0", 0),
                RetroSuperPowerSfxSynth.CreateInvisEnterClip("invis_enter_1", 1));

            // Ambiance nocturne gothique procedurale (boucle 10s sans clic)
            AmbienceClip = RetroAmbienceSynth.CreateNocturnalAmbienceClip("nocturnal_ambience");
        }

        private void Register(string key, params AudioClip[] clips)
        {
            if (string.IsNullOrEmpty(key) || clips == null || clips.Length == 0) return;
            _variants[key] = clips;
        }

        public bool TryGet(string key, out AudioClip clip)
        {
            clip = null;
            if (string.IsNullOrEmpty(key)) return false;
            if (_variants.TryGetValue(key, out AudioClip[] list) && list != null && list.Length > 0)
            {
                clip = list[0];
                return clip != null;
            }
            return false;
        }

        public int GetVariantCount(string key)
        {
            if (string.IsNullOrEmpty(key)) return 0;
            if (_variants.TryGetValue(key, out AudioClip[] list) && list != null)
                return list.Length;
            return 0;
        }

        public bool TryGetVariant(string key, int index, out AudioClip clip)
        {
            clip = null;
            if (string.IsNullOrEmpty(key)) return false;
            if (_variants.TryGetValue(key, out AudioClip[] list) && list != null && list.Length > 0)
            {
                int safeIdx = ((index % list.Length) + list.Length) % list.Length;
                clip = list[safeIdx];
                return clip != null;
            }
            return false;
        }

        public void Dispose()
        {
            foreach (KeyValuePair<string, AudioClip[]> kv in _variants)
            {
                AudioClip[] list = kv.Value;
                if (list == null) continue;
                for (int i = 0; i < list.Length; i++)
                {
                    if (list[i] != null)
                        Object.Destroy(list[i]);
                }
            }
            _variants.Clear();

            if (AmbienceClip != null)
            {
                Object.Destroy(AmbienceClip);
                AmbienceClip = null;
            }
        }
    }
}
