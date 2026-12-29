using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Banque de SFX proceduraux: construit et stocke les clips, variantes et l'ambiance nocturne.
    public class RetroSfxBank
    {
        private readonly Dictionary<string, AudioClip[]> _variants = new Dictionary<string, AudioClip[]>();

        public IReadOnlyDictionary<string, AudioClip[]> AllVariants => _variants;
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
            Register("splash_wind", RetroSplashSfxSynth.CreateWindClip("splash_wind"));
            Register("splash_heartbeat", RetroSplashSfxSynth.CreateHeartbeatClip("splash_heartbeat"));
            Register("splash_breath", RetroSplashSfxSynth.CreateBreathClip("splash_breath"));
            Register("splash_drip",
                RetroSplashSfxSynth.CreateDripClip("splash_drip_0", 0),
                RetroSplashSfxSynth.CreateDripClip("splash_drip_1", 1));
            Register("splash_organ", RetroSplashSfxSynth.CreateOrganClip("splash_organ"));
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
            Register("time_enter",
                RetroSuperPowerSfxSynth.CreateTimeEnterClip("time_enter_0", 0),
                RetroSuperPowerSfxSynth.CreateTimeEnterClip("time_enter_1", 1));
            Register("time_exit",
                RetroSuperPowerSfxSynth.CreateTimeExitClip("time_exit_0", 0),
                RetroSuperPowerSfxSynth.CreateTimeExitClip("time_exit_1", 1));
            Register("ice_freeze",
                RetroSuperPowerSfxSynth.CreateIceFreezeClip("ice_freeze_0", 0),
                RetroSuperPowerSfxSynth.CreateIceFreezeClip("ice_freeze_1", 1));
            Register("ice_crack",
                RetroSuperPowerSfxSynth.CreateIceCrackClip("ice_crack_0", 0),
                RetroSuperPowerSfxSynth.CreateIceCrackClip("ice_crack_1", 1));
            Register("ice_wind_gust",
                RetroSuperPowerSfxSynth.CreateIceWindGustClip("ice_wind_gust_0", 0),
                RetroSuperPowerSfxSynth.CreateIceWindGustClip("ice_wind_gust_1", 1));
            Register("ice_shatter",
                RetroSuperPowerSfxSynth.CreateIceShatterClip("ice_shatter_0", 0),
                RetroSuperPowerSfxSynth.CreateIceShatterClip("ice_shatter_1", 1));
            Register("invis_enter",
                RetroSuperPowerSfxSynth.CreateInvisEnterClip("invis_enter_0", 0),
                RetroSuperPowerSfxSynth.CreateInvisEnterClip("invis_enter_1", 1));
            Register("invis_exit",
                RetroSuperPowerSfxSynth.CreateInvisExitClip("invis_exit_0", 0),
                RetroSuperPowerSfxSynth.CreateInvisExitClip("invis_exit_1", 1));
            Register("invis_whisper",
                RetroSuperPowerSfxSynth.CreateInvisWhisperClip("invis_whisper_0", 0),
                RetroSuperPowerSfxSynth.CreateInvisWhisperClip("invis_whisper_1", 1));

            // SFX ennemis bestiaux & Varehim
            Register("wolf_telegraph",
                RetroEnemySfxSynth.CreateWolfTelegraphClip("wolf_telegraph_0", 0),
                RetroEnemySfxSynth.CreateWolfTelegraphClip("wolf_telegraph_1", 1));
            Register("wolf_lunge",
                RetroEnemySfxSynth.CreateWolfLungeClip("wolf_lunge_0", 0),
                RetroEnemySfxSynth.CreateWolfLungeClip("wolf_lunge_1", 1));
            Register("alpha_telegraph",
                RetroEnemySfxSynth.CreateAlphaTelegraphClip("alpha_telegraph_0", 0),
                RetroEnemySfxSynth.CreateAlphaTelegraphClip("alpha_telegraph_1", 1));
            Register("wolf_boss_shockwave",
                RetroEnemySfxSynth.CreateWolfBossShockwaveClip("wolf_boss_shockwave_0", 0),
                RetroEnemySfxSynth.CreateWolfBossShockwaveClip("wolf_boss_shockwave_1", 1));
            Register("hound_bark",
                RetroEnemySfxSynth.CreateHoundBarkClip("hound_bark_0", 0),
                RetroEnemySfxSynth.CreateHoundBarkClip("hound_bark_1", 1),
                RetroEnemySfxSynth.CreateHoundBarkClip("hound_bark_2", 2));
            Register("hound_scatter",
                RetroEnemySfxSynth.CreateHoundScatterClip("hound_scatter_0", 0),
                RetroEnemySfxSynth.CreateHoundScatterClip("hound_scatter_1", 1));
            Register("varehim_spawn", RetroVarehimHornSfxSynth.CreateVarehimSpawnHornClip("varehim_spawn", out float varehimRefGain));
            Register("varehim_chase_far", RetroVarehimHornSfxSynth.CreateVarehimChaseHornClip("varehim_chase_far", 0, varehimRefGain));
            Register("varehim_chase_mid", RetroVarehimHornSfxSynth.CreateVarehimChaseHornClip("varehim_chase_mid", 1, varehimRefGain));
            Register("varehim_chase_near", RetroVarehimHornSfxSynth.CreateVarehimChaseHornClip("varehim_chase_near", 2, varehimRefGain));
            Register("varehim_chase_close", RetroVarehimHornSfxSynth.CreateVarehimChaseHornClip("varehim_chase_close", 3, varehimRefGain));
            Register("varehim_altar_seal", RetroEnemySfxSynth.CreateVarehimAltarSealClip("varehim_altar_seal"));

            // SFX chasseurs, inquisiteurs, exorcistes, projectiles & raids
            Register("hunter_stalk_cue",
                RetroEnemySfxSynth.CreateHunterStalkCueClip("hunter_stalk_cue_0", 0),
                RetroEnemySfxSynth.CreateHunterStalkCueClip("hunter_stalk_cue_1", 1));
            Register("inquisitor_spawn", RetroEnemySfxSynth.CreateInquisitorSpawnClip("inquisitor_spawn"));
            Register("inquisitor_aim",
                RetroEnemySfxSynth.CreateInquisitorAimClip("inquisitor_aim_0", 0),
                RetroEnemySfxSynth.CreateInquisitorAimClip("inquisitor_aim_1", 1));
            Register("silver_bolt_fire",
                RetroEnemySfxSynth.CreateSilverBoltFireClip("silver_bolt_fire_0", 0),
                RetroEnemySfxSynth.CreateSilverBoltFireClip("silver_bolt_fire_1", 1),
                RetroEnemySfxSynth.CreateSilverBoltFireClip("silver_bolt_fire_2", 2));
            Register("wood_projectile_fire",
                RetroEnemySfxSynth.CreateWoodProjectileFireClip("wood_projectile_fire_0", 0),
                RetroEnemySfxSynth.CreateWoodProjectileFireClip("wood_projectile_fire_1", 1));
            Register("exorcist_spawn", RetroEnemySfxSynth.CreateExorcistSpawnClip("exorcist_spawn"));
            Register("exorcist_cast",
                RetroEnemySfxSynth.CreateExorcistCastClip("exorcist_cast_0", 0),
                RetroEnemySfxSynth.CreateExorcistCastClip("exorcist_cast_1", 1));
            Register("holy_water_throw",
                RetroEnemySfxSynth.CreateHolyWaterThrowClip("holy_water_throw_0", 0),
                RetroEnemySfxSynth.CreateHolyWaterThrowClip("holy_water_throw_1", 1));
            Register("holy_water_sizzle",
                RetroEnemySfxSynth.CreateHolyWaterSizzleClip("holy_water_sizzle_0", 0),
                RetroEnemySfxSynth.CreateHolyWaterSizzleClip("holy_water_sizzle_1", 1));
            Register("raid_horn", RetroEnemySfxSynth.CreateRaidHornClip("raid_horn"));
            Register("raid_survived", RetroEnemySfxSynth.CreateRaidSurvivedClip("raid_survived"));

            // SFX attaques de boss & dangers de l'arene
            Register("boss_valen_volley",
                RetroBossAndHazardSfxSynth.CreateBossValenVolleyClip("boss_valen_volley_0", 0),
                RetroBossAndHazardSfxSynth.CreateBossValenVolleyClip("boss_valen_volley_1", 1));
            Register("boss_seraphina_orb",
                RetroBossAndHazardSfxSynth.CreateBossSeraphinaOrbClip("boss_seraphina_orb_0", 0),
                RetroBossAndHazardSfxSynth.CreateBossSeraphinaOrbClip("boss_seraphina_orb_1", 1));
            Register("boss_seraphina_teleport", RetroBossAndHazardSfxSynth.CreateBossSeraphinaTeleportClip("boss_seraphina_teleport"));
            Register("boss_solarius_pillar",
                RetroBossAndHazardSfxSynth.CreateBossSolariusPillarClip("boss_solarius_pillar_0", 0),
                RetroBossAndHazardSfxSynth.CreateBossSolariusPillarClip("boss_solarius_pillar_1", 1));
            Register("boss_dawn_lances",
                RetroBossAndHazardSfxSynth.CreateBossDawnLancesClip("boss_dawn_lances_0", 0),
                RetroBossAndHazardSfxSynth.CreateBossDawnLancesClip("boss_dawn_lances_1", 1));
            Register("morgana_orb_cast",
                RetroBossAndHazardSfxSynth.CreateMorganaOrbCastClip("morgana_orb_cast_0", 0),
                RetroBossAndHazardSfxSynth.CreateMorganaOrbCastClip("morgana_orb_cast_1", 1));
            Register("morgana_curse_warn", RetroBossAndHazardSfxSynth.CreateMorganaCurseWarnClip("morgana_curse_warn"));
            Register("morgana_curse_boom",
                RetroBossAndHazardSfxSynth.CreateMorganaCurseBoomClip("morgana_curse_boom_0", 0),
                RetroBossAndHazardSfxSynth.CreateMorganaCurseBoomClip("morgana_curse_boom_1", 1));
            Register("solar_ray_ignite",
                RetroBossAndHazardSfxSynth.CreateSolarRayIgniteClip("solar_ray_ignite_0", 0),
                RetroBossAndHazardSfxSynth.CreateSolarRayIgniteClip("solar_ray_ignite_1", 1));
            Register("wood_spikes_erupt",
                RetroBossAndHazardSfxSynth.CreateWoodSpikesEruptClip("wood_spikes_erupt_0", 0),
                RetroBossAndHazardSfxSynth.CreateWoodSpikesEruptClip("wood_spikes_erupt_1", 1));
            Register("altar_sealed_deny", RetroBossAndHazardSfxSynth.CreateAltarSealedDenyClip("altar_sealed_deny"));

            // SFX UI tactiles
            Register("click",
                RetroUiSfxSynth.CreateClickClip("click_0", 0),
                RetroUiSfxSynth.CreateClickClip("click_1", 1));

            // SFX paliers de sacrifice (10 / 20 / 30+), cascade clavecin acoustique (29 notes natives + 5 cloches), orage et eveil de l'Autel
            Register("sacrifice_harp", RetroSacrificeCascadeSfxSynth.CreateSacrificeHarpBankClips());
            Register("sacrifice_milestone_bell", RetroSacrificeCascadeSfxSynth.CreateSacrificeMilestoneBellBankClips());
            Register("sacrifice_boom_10",
                RetroWeatherAndTierSfxSynth.CreateSacrificeBoom10Clip("sacrifice_boom_10_0", 0),
                RetroWeatherAndTierSfxSynth.CreateSacrificeBoom10Clip("sacrifice_boom_10_1", 1));
            Register("sacrifice_boom_20",
                RetroWeatherAndTierSfxSynth.CreateSacrificeBoom20Clip("sacrifice_boom_20_0", 0),
                RetroWeatherAndTierSfxSynth.CreateSacrificeBoom20Clip("sacrifice_boom_20_1", 1));
            Register("sacrifice_boom_30",
                RetroWeatherAndTierSfxSynth.CreateSacrificeBoom30Clip("sacrifice_boom_30_0", 0),
                RetroWeatherAndTierSfxSynth.CreateSacrificeBoom30Clip("sacrifice_boom_30_1", 1));
            Register("weather_thunder",
                RetroWeatherAndTierSfxSynth.CreateWeatherThunderClip("weather_thunder_0", 0),
                RetroWeatherAndTierSfxSynth.CreateWeatherThunderClip("weather_thunder_1", 1));
            Register("altar_tier_up", RetroWeatherAndTierSfxSynth.CreateAltarTierUpClip("altar_tier_up"));

            // SFX dedies a la cinematique de victoire & couronnement
            Register("victory_eclipse_shatter", RetroVictorySfxSynth.CreateVictoryEclipseShatterClip("victory_eclipse_shatter"));
            Register("victory_castle_rumble", RetroVictorySfxSynth.CreateVictoryCastleRumbleClip("victory_castle_rumble"));
            Register("victory_coronation_fanfare", RetroVictorySfxSynth.CreateVictoryCoronationFanfareClip("victory_coronation_fanfare"));
            Register("victory_overlay_chime", RetroVictorySfxSynth.CreateVictoryOverlayChimeClip("victory_overlay_chime"));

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
