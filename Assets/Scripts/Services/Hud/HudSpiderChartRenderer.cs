using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Snapshot des 6 axes du graphe araignee (Vitesse, Taille Aura, Puissance Aura,
    /// Multiplicateur de Sang, Taux d'Apparition, Taux d'Attraction) + normalisation
    /// visuelle par rapport a la base (anneau Base = 0.25, max = 1.00).
    /// </summary>
    public struct SpiderStatsSnapshot
    {
        public const int AxisCount = 6;
        public const float BaseRadiusNorm = 0.25f;

        // 0: Vitesse, 1: Taille Aura, 2: Puissance Aura, 3: Multiple Sang, 4: Apparition Filles, 5: Taux Attraction
        public float SpeedMult;       // base = 1.0 (7.8 u/s)
        public float AuraRadius;      // base = 3.3
        public float AuraPowerMult;   // base = 1.0
        public double BloodMult;      // base = 1.02 (allure 1)
        public float SpawnRateMult;   // base = 1.0 (interval 1.15s, cap 18)
        public float AttractPct;      // base = 0.0 (0..100%+, +20%/niv. rep_lure)

        public float Norm0;
        public float Norm1;
        public float Norm2;
        public float Norm3;
        public float Norm4;
        public float Norm5;

        public float GetNorm(int axis)
        {
            switch (axis)
            {
                case 0: return Norm0;
                case 1: return Norm1;
                case 2: return Norm2;
                case 3: return Norm3;
                case 4: return Norm4;
                case 5: return Norm5;
                default: return BaseRadiusNorm;
            }
        }

        public bool IsAboveBase(int axis)
        {
            return GetNorm(axis) > BaseRadiusNorm + 0.006f;
        }

        public static SpiderStatsSnapshot Compute(SaveState s, int followers, string previewUpgradeId = null)
        {
            SpiderStatsSnapshot snap = new SpiderStatsSnapshot
            {
                SpeedMult = 1f,
                AuraRadius = 3.3f,
                AuraPowerMult = 1f,
                BloodMult = 1.02,
                SpawnRateMult = 1f,
                AttractPct = 0f
            };

            if (s == null)
            {
                FillNorms(ref snap);
                return snap;
            }

            int repGlamour = Math.Max(0, s.repGlamour);
            int repBoots = Math.Max(0, s.repBoots);
            int repParty = Math.Max(0, s.repParty);
            int repLure = Math.Max(0, s.repLure);

            int metaBlood = CrimsonBalance.GetMetaLevel(s, "meta_blood");
            int metaHeritage = CrimsonBalance.GetMetaLevel(s, "meta_heritage");
            int metaMagnet = CrimsonBalance.GetMetaLevel(s, "meta_magnet");
            int metaCourt = CrimsonBalance.GetMetaLevel(s, "meta_court");
            int metaBloom = CrimsonBalance.GetMetaLevel(s, "meta_bloom");
            int metaCliques = CrimsonBalance.GetMetaLevel(s, "meta_cliques");
            int metaShield = CrimsonBalance.GetMetaLevel(s, "meta_shield");

            SexyUpgrade previewSexy = null;

            if (!string.IsNullOrEmpty(previewUpgradeId))
            {
                if (previewUpgradeId == "rep_glamour" && repGlamour < 20) repGlamour++;
                else if (previewUpgradeId == "rep_boots" && repBoots < 10) repBoots++;
                else if (previewUpgradeId == "rep_party" && repParty < 12) repParty++;
                else if (previewUpgradeId == "rep_lure" && repLure < 5) repLure++;
                else if (previewUpgradeId == "meta_blood" && metaBlood < GetMetaMaxLevel("meta_blood", 13)) metaBlood++;
                else if (previewUpgradeId == "meta_heritage" && metaHeritage < GetMetaMaxLevel("meta_heritage", 5)) metaHeritage++;
                else if (previewUpgradeId == "meta_magnet" && metaMagnet < GetMetaMaxLevel("meta_magnet", 5)) metaMagnet++;
                else if (previewUpgradeId == "meta_court" && metaCourt < GetMetaMaxLevel("meta_court", 8)) metaCourt++;
                else if (previewUpgradeId == "meta_bloom" && metaBloom < GetMetaMaxLevel("meta_bloom", 7)) metaBloom++;
                else if (previewUpgradeId == "meta_cliques" && metaCliques < GetMetaMaxLevel("meta_cliques", 6)) metaCliques++;
                else if (previewUpgradeId == "meta_shield" && metaShield < GetMetaMaxLevel("meta_shield", 5)) metaShield++;
                else if (s.upgrades == null || !s.upgrades.Contains(previewUpgradeId))
                {
                    for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
                    {
                        if (GameCatalog.SexyUpgrades[i].Id == previewUpgradeId)
                        {
                            previewSexy = GameCatalog.SexyUpgrades[i];
                            break;
                        }
                    }
                }
            }

            bool moonActive = s.moonTimeLeft > 0f;

            // Sommes provenant des ameliorations de Look possedees (+ apercu eventuel)
            float sexySpeed = 0f;
            float sexyAura = 0f;
            float sexyCharmSpd = 0f;
            int sexyAllure = 0;
            double sexyBloodMult = 1.0;

            for (int i = 0; i < GameCatalog.SexyUpgrades.Length; i++)
            {
                SexyUpgrade u = GameCatalog.SexyUpgrades[i];
                bool active = (s.upgrades != null && s.upgrades.Contains(u.Id)) || (previewSexy != null && previewSexy.Id == u.Id);
                if (!active) continue;
                sexySpeed += u.SpeedBonus;
                sexyAura += u.AuraBonus;
                sexyCharmSpd += u.CharmSpeedBonus;
                sexyAllure += u.Allure;
                if (u.BloodMult > 0.0) sexyBloodMult *= u.BloodMult;
            }

            // 0. Vitesse (base = 1.0 -> 7.8 u/s)
            float spdM = 1f + sexySpeed + repBoots * 0.10f + metaShield * 0.08f;
            if (moonActive) spdM *= 1.3f;
            if (s.eternalNightAchieved) spdM *= 1.25f;
            snap.SpeedMult = spdM;

            // 1. Taille Aura (base = 3.3)
            float auraR = 3.3f + metaMagnet * 0.5f + sexyAura + repBoots * 0.5f;
            if (moonActive) auraR += 1.4f;
            snap.AuraRadius = auraR;

            // 2. Puissance Aura (vitesse de charme, base = 1.0)
            float charmSpd = 1f + metaMagnet * 0.22f + sexyCharmSpd;
            if (followers >= 20) charmSpd += 0.20f;
            else if (followers >= 12) charmSpd += 0.10f;
            if (moonActive) charmSpd *= 1.8f;
            snap.AuraPowerMult = charmSpd;

            // 3. Multiplicateur de Sang (base = 1.02)
            int runSacrificed = 0;
            if (s.sacrificedCounts != null)
            {
                for (int i = 0; i < s.sacrificedCounts.Length; i++)
                    runSacrificed += Math.Max(0, s.sacrificedCounts[i]);
            }
            int allure = 1
                + metaHeritage * 3
                + CrimsonProgressionBalance.CalcLunarSealAllureBonus(s)
                + sexyAllure
                + repGlamour * 2
                + runSacrificed / 22
                + Math.Min(10, Math.Max(0, s.lifetimeSacrificed) / 50);

            double bloodM = (1.0 + allure * 0.020)
                * sexyBloodMult
                * Math.Pow(1.11, Math.Min(20, repGlamour))
                * Math.Pow(1.25, metaBlood)
                * CrimsonProgressionBalance.CalcRoseBloodMult(s)
                * CrimsonProgressionBalance.CalcLunarSealBloodMult(s)
                * CrimsonProgressionBalance.CalcMissionBloodMult(s);
            if (moonActive) bloodM *= 2.0;
            snap.BloodMult = bloodM;

            // 4. Taux d'apparition des filles (cadence + afflux + capacite campus, base = 1.0)
            float baseInterval = Mathf.Max(0.38f, 1.15f - repParty * 0.06f);
            float minInterval = metaBloom > 0 ? 0.20f : 0.38f;
            float interval = Mathf.Max(minInterval, baseInterval / (1f + metaBloom * 0.25f));
            float cadenceMult = (1.15f / interval) * (1f + metaBloom * 0.15f);
            float capMult = (18f + repParty * 3f + metaCourt * 3f + metaBloom * 4f) / 18f;
            snap.SpawnRateMult = 0.5f * cadenceMult + 0.5f * capMult + metaCliques * 0.08f;

            // 5. Taux d'attraction globale (rep_lure 0..5 -> 0..100%, x1.30 Lune de Sang)
            float attract = Math.Min(5, repLure) * 20f;
            if (attract > 0f && moonActive) attract *= 1.30f;
            snap.AttractPct = attract;

            FillNorms(ref snap);
            return snap;
        }

        private static int GetMetaMaxLevel(string id, int fallback)
        {
            if (GameCatalog.MetaUpgrades == null || string.IsNullOrEmpty(id)) return fallback;
            for (int i = 0; i < GameCatalog.MetaUpgrades.Length; i++)
            {
                MetaUpgradeDef def = GameCatalog.MetaUpgrades[i];
                if (def != null && def.Id == id)
                    return def.MaxLevel;
            }
            return fallback;
        }

        private static void FillNorms(ref SpiderStatsSnapshot snap)
        {
            const float b = BaseRadiusNorm;
            const float span = 1f - b;

            float gSpeed = Mathf.Max(0f, snap.SpeedMult - 1f);
            float n0 = Mathf.Clamp01(Mathf.Log(1f + gSpeed * 2.2f) / Mathf.Log(1f + 2.5f * 2.2f));
            snap.Norm0 = b + span * n0;

            float gAura = Mathf.Max(0f, (snap.AuraRadius - 3.3f) / 3.3f);
            float n1 = Mathf.Clamp01(Mathf.Log(1f + gAura * 1.8f) / Mathf.Log(1f + 4.5f * 1.8f));
            snap.Norm1 = b + span * n1;

            float gPower = Mathf.Max(0f, snap.AuraPowerMult - 1f);
            float n2 = Mathf.Clamp01(Mathf.Log(1f + gPower * 2.2f) / Mathf.Log(1f + 2.6f * 2.2f));
            snap.Norm2 = b + span * n2;

            double relBlood = Math.Max(1.0, snap.BloodMult / 1.02);
            float n3 = Mathf.Clamp01((float)(Math.Log(1.0 + (relBlood - 1.0) * 5.0) / Math.Log(1.0 + 80.0 * 5.0)));
            snap.Norm3 = b + span * n3;

            float gSpawn = Mathf.Max(0f, snap.SpawnRateMult - 1f);
            float n4 = Mathf.Clamp01(Mathf.Log(1f + gSpawn * 1.8f) / Mathf.Log(1f + 3.0f * 1.8f));
            snap.Norm4 = b + span * n4;

            float n5 = Mathf.Clamp01(snap.AttractPct / 100f);
            snap.Norm5 = b + span * n5;
        }

        public string FormatGainShort(int axis)
        {
            switch (axis)
            {
                case 0:
                {
                    int pct = Mathf.RoundToInt((SpeedMult - 1f) * 100f);
                    return pct <= 0 ? "Base" : $"+{pct}%";
                }
                case 1:
                {
                    int pct = Mathf.RoundToInt(((AuraRadius - 3.3f) / 3.3f) * 100f);
                    return pct <= 0 ? "Base" : $"+{pct}%";
                }
                case 2:
                {
                    int pct = Mathf.RoundToInt((AuraPowerMult - 1f) * 100f);
                    return pct <= 0 ? "Base" : $"+{pct}%";
                }
                case 3:
                {
                    double rel = Math.Max(1.0, BloodMult / 1.02);
                    if (rel < 1.015) return "x1.0";
                    if (rel < 10.0) return $"x{rel:0.0}";
                    if (rel < 1000.0) return $"x{Math.Round(rel):0}";
                    return "x" + GameCatalog.FormatNumber(rel);
                }
                case 4:
                {
                    int pct = Mathf.RoundToInt((SpawnRateMult - 1f) * 100f);
                    return pct <= 0 ? "Base" : $"+{pct}%";
                }
                case 5:
                {
                    int pct = Mathf.RoundToInt(AttractPct);
                    return pct <= 0 ? "0%" : $"+{pct}%";
                }
                default:
                    return "Base";
            }
        }

        public string FormatDeltaShort(int axis, SpiderStatsSnapshot preview)
        {
            if (preview.GetNorm(axis) <= GetNorm(axis) + 0.002f) return null;
            switch (axis)
            {
                case 0:
                {
                    int d = Mathf.RoundToInt((preview.SpeedMult - SpeedMult) * 100f);
                    return d > 0 ? $"+{d}%" : null;
                }
                case 1:
                {
                    int d = Mathf.RoundToInt(((preview.AuraRadius - AuraRadius) / 3.3f) * 100f);
                    return d > 0 ? $"+{d}%" : null;
                }
                case 2:
                {
                    int d = Mathf.RoundToInt((preview.AuraPowerMult - AuraPowerMult) * 100f);
                    return d > 0 ? $"+{d}%" : null;
                }
                case 3:
                {
                    double relCur = Math.Max(1.0, BloodMult / 1.02);
                    double relNext = Math.Max(1.0, preview.BloodMult / 1.02);
                    int pct = (int)Math.Round(((relNext / relCur) - 1.0) * 100.0);
                    return pct > 0 ? $"+{pct}%" : null;
                }
                case 4:
                {
                    int d = Mathf.RoundToInt((preview.SpawnRateMult - SpawnRateMult) * 100f);
                    return d > 0 ? $"+{d}%" : null;
                }
                case 5:
                {
                    int d = Mathf.RoundToInt(preview.AttractPct - AttractPct);
                    return d > 0 ? $"+{d}%" : null;
                }
                default:
                    return null;
            }
        }
    }

    /// <summary>
    /// Genere une texture 8-bit nette (144x144, FilterMode.Point) pour le graphe araignee
    /// gothique : toile hexagonale, polygone Base (argent), polygone Actuel (rubis),
    /// polygone Apercu au survol (or) et gemmes pixel-art aux sommets.
    /// </summary>
    public static class HudSpiderChartRenderer
    {
        public const int TexSize = 144;
        private const float Center = (TexSize - 1) * 0.5f;
        private const float MaxRadius = 62f;

        private static Texture2D _tex;
        private static Color32[] _pixels;
        private static readonly float[] _lastCurr = new float[SpiderStatsSnapshot.AxisCount];
        private static readonly float[] _lastPrev = new float[SpiderStatsSnapshot.AxisCount];
        private static bool _lastHasPreview;
        private static float _lastPulseBucket = -1f;
        private static bool _initialized;

        // Angles en coordonnees GUI (+X droite, +Y bas), sens horaire depuis le haut (-90 deg)
        private static readonly Vector2[] AxisDirs = BuildAxisDirs();

        private static Vector2[] BuildAxisDirs()
        {
            Vector2[] dirs = new Vector2[SpiderStatsSnapshot.AxisCount];
            for (int i = 0; i < dirs.Length; i++)
            {
                float rad = (-90f + i * 60f) * Mathf.Deg2Rad;
                dirs[i] = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            }
            return dirs;
        }

        public static Vector2 GetAxisDirection(int axis)
        {
            return AxisDirs[(axis % SpiderStatsSnapshot.AxisCount + SpiderStatsSnapshot.AxisCount) % SpiderStatsSnapshot.AxisCount];
        }

        public static string GetAxisIconKey(int axis)
        {
            switch (axis)
            {
                case 0: return "stat_speed";
                case 1: return "stat_aura";
                case 2: return "stat_charm_speed";
                case 3: return "blood";
                case 4: return "stat_spawn";
                case 5: return "lure";
                default: return "star";
            }
        }

        public static Color GetAxisColor(int axis)
        {
            switch (axis)
            {
                case 0: return GameCatalog.Hex("#5eead4"); // Vitesse (cyan)
                case 1: return GameCatalog.Hex("#d896ff"); // Taille Aura (violet)
                case 2: return GameCatalog.Hex("#f472b6"); // Puissance Aura (rose-magenta)
                case 3: return GameCatalog.Hex("#ff6b8b"); // Sang (rubis)
                case 4: return GameCatalog.Hex("#fb7185"); // Apparition Filles (corail)
                case 5: return GameCatalog.Hex("#f9a8d4"); // Attraction (rose clair)
                default: return Color.white;
            }
        }

        public static string GetAxisLabel(int axis)
        {
            switch (axis)
            {
                case 0: return CrimsonLoc.Pick("Vitesse", "Speed", "Velocidad");
                case 1: return CrimsonLoc.Pick("Taille Aura", "Aura Size", "Tam. Aura");
                case 2: return CrimsonLoc.Pick("Puiss. Aura", "Aura Power", "Pod. Aura");
                case 3: return CrimsonLoc.Pick("Sang x", "Blood x", "Sangre x");
                case 4: return CrimsonLoc.Pick("Apparition", "Spawn Rate", "Aparicion");
                case 5: return CrimsonLoc.Pick("Attraction", "Attraction", "Atraccion");
                default: return "";
            }
        }

        public static Texture2D GetOrRenderTexture(float[] currNorms, float[] previewNorms, bool hasPreview, float pulse01)
        {
            if (_tex == null)
            {
                _tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _pixels = new Color32[TexSize * TexSize];
                _initialized = false;
            }

            float pulseBucket = hasPreview ? Mathf.Round(pulse01 * 8f) / 8f : 0f;
            bool dirty = !_initialized || _lastHasPreview != hasPreview || Mathf.Abs(_lastPulseBucket - pulseBucket) > 0.01f;
            if (!dirty)
            {
                for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
                {
                    if (Mathf.Abs(_lastCurr[i] - currNorms[i]) > 0.002f) { dirty = true; break; }
                    if (hasPreview && Mathf.Abs(_lastPrev[i] - previewNorms[i]) > 0.002f) { dirty = true; break; }
                }
            }

            if (!dirty) return _tex;

            _initialized = true;
            _lastHasPreview = hasPreview;
            _lastPulseBucket = pulseBucket;
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                _lastCurr[i] = currNorms[i];
                _lastPrev[i] = hasPreview ? previewNorms[i] : currNorms[i];
            }

            RenderInternal(currNorms, previewNorms, hasPreview, pulseBucket);
            _tex.SetPixels32(_pixels);
            _tex.Apply(false, false);
            return _tex;
        }

        private static void RenderInternal(float[] currNorms, float[] previewNorms, bool hasPreview, float pulse01)
        {
            Array.Clear(_pixels, 0, _pixels.Length);

            Vector2[] outerPts = ComputePolyPoints(1.0f);
            Vector2[] basePts = ComputePolyPoints(SpiderStatsSnapshot.BaseRadiusNorm);
            Vector2[] currPts = ComputePolyPoints(currNorms);
            Vector2[] prevPts = hasPreview ? ComputePolyPoints(previewNorms) : null;

            Color bgInner = new Color(0.08f, 0.025f, 0.11f, 0.90f);
            Color bgOuter = new Color(0.05f, 0.015f, 0.08f, 0.94f);
            Color baseFill = new Color(0.68f, 0.74f, 0.86f, 0.17f);
            Color currFillCore = new Color(0.70f, 0.07f, 0.24f, 0.42f);
            Color currFillRim = new Color(0.98f, 0.22f, 0.44f, 0.50f);
            Color prevFill = new Color(0.99f, 0.86f, 0.28f, 0.24f + 0.12f * pulse01);

            // 1. Remplissage par pixel (fond hexagone + apercu or + actuel rubis + base argent)
            for (int gy = 0; gy < TexSize; gy++)
            {
                float dy = gy - Center;
                for (int gx = 0; gx < TexSize; gx++)
                {
                    float dx = gx - Center;
                    Vector2 p = new Vector2(gx + 0.5f, gy + 0.5f);
                    if (!IsInsideStarHex(p, outerPts)) continue;

                    float distNorm = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / MaxRadius);
                    Color c = Color.Lerp(bgInner, bgOuter, distNorm);

                    if (hasPreview && IsInsideStarHex(p, prevPts))
                        c = BlendOver(c, prevFill);

                    bool inCurr = IsInsideStarHex(p, currPts);
                    if (inCurr)
                    {
                        Color rf = Color.Lerp(currFillCore, currFillRim, distNorm);
                        c = BlendOver(c, rf);
                    }

                    if (IsInsideStarHex(p, basePts))
                        c = BlendOver(c, baseFill);

                    SetGuiPixel(gx, gy, c);
                }
            }

            // 2. Toile d'araignee : anneaux concentriques (50%, 75%, 100%) et 6 rayons
            Color webLine = new Color(0.36f, 0.14f, 0.34f, 0.78f);
            Color rimLine = new Color(0.56f, 0.18f, 0.40f, 0.95f);
            Color spokeLine = new Color(0.34f, 0.13f, 0.32f, 0.72f);

            Vector2[] ring50 = ComputePolyPoints(0.50f);
            Vector2[] ring75 = ComputePolyPoints(0.75f);
            DrawPolyOutline(ring50, webLine, 1, false);
            DrawPolyOutline(ring75, webLine, 1, false);
            DrawPolyOutline(outerPts, rimLine, 1, false);

            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
                DrawLine(Center, Center, outerPts[i].x, outerPts[i].y, spokeLine, 1, false);

            // Point central 8-bit
            DrawDiamondGem(Mathf.RoundToInt(Center), Mathf.RoundToInt(Center), new Color(0.52f, 0.24f, 0.46f, 0.9f), false);

            // 3. Contour Base (hexagone argent en pointilles nets)
            Color baseOutline = new Color(0.84f, 0.88f, 0.96f, 0.92f);
            DrawPolyOutline(basePts, baseOutline, 1, true);

            // 4. Contour Apercu au survol (or lumineux)
            if (hasPreview && prevPts != null)
            {
                Color prevOutline = Color.Lerp(GameCatalog.Hex("#f59e0b"), GameCatalog.Hex("#fef08a"), 0.45f + 0.55f * pulse01);
                DrawPolyOutline(prevPts, prevOutline, 2, false);
            }

            // 5. Contour Actuel (rubis lumineux)
            Color currOutline = GameCatalog.Hex("#ff4d7d");
            DrawPolyOutline(currPts, currOutline, 2, false);

            // 6. Gemmes 8-bit aux 6 sommets (apercu or sur axes boostes + actuel colore)
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                if (hasPreview && previewNorms[i] > currNorms[i] + 0.004f)
                {
                    DrawDiamondGem(
                        Mathf.RoundToInt(prevPts[i].x),
                        Mathf.RoundToInt(prevPts[i].y),
                        GameCatalog.Hex("#fde047"),
                        true);
                }

                bool aboveBase = currNorms[i] > SpiderStatsSnapshot.BaseRadiusNorm + 0.006f;
                Color gemCol = aboveBase ? GetAxisColor(i) : new Color(0.72f, 0.76f, 0.85f, 0.95f);
                DrawDiamondGem(
                    Mathf.RoundToInt(currPts[i].x),
                    Mathf.RoundToInt(currPts[i].y),
                    gemCol,
                    aboveBase);
            }
        }

        private static Vector2[] ComputePolyPoints(float uniformNorm)
        {
            Vector2[] pts = new Vector2[SpiderStatsSnapshot.AxisCount];
            float r = MaxRadius * uniformNorm;
            for (int i = 0; i < pts.Length; i++)
                pts[i] = new Vector2(Center + AxisDirs[i].x * r, Center + AxisDirs[i].y * r);
            return pts;
        }

        private static Vector2[] ComputePolyPoints(float[] norms)
        {
            Vector2[] pts = new Vector2[SpiderStatsSnapshot.AxisCount];
            for (int i = 0; i < pts.Length; i++)
            {
                float r = MaxRadius * Mathf.Clamp01(norms[i]);
                pts[i] = new Vector2(Center + AxisDirs[i].x * r, Center + AxisDirs[i].y * r);
            }
            return pts;
        }

        private static bool IsInsideStarHex(Vector2 p, Vector2[] pts)
        {
            Vector2 c = new Vector2(Center, Center);
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % SpiderStatsSnapshot.AxisCount];
                if (PointInTriangle(p, c, a, b)) return true;
            }
            return false;
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b);
            float d2 = Cross(p, b, c);
            float d3 = Cross(p, c, a);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos);
        }

        private static float Cross(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static void DrawPolyOutline(Vector2[] pts, Color col, int thickness, bool dashed)
        {
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % SpiderStatsSnapshot.AxisCount];
                DrawLine(a.x, a.y, b.x, b.y, col, thickness, dashed);
            }
        }

        private static void DrawLine(float x0f, float y0f, float x1f, float y1f, Color col, int thickness, bool dashed)
        {
            int x0 = Mathf.RoundToInt(x0f);
            int y0 = Mathf.RoundToInt(y0f);
            int x1 = Mathf.RoundToInt(x1f);
            int y1 = Mathf.RoundToInt(y1f);

            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            int step = 0;

            while (true)
            {
                if (!dashed || (step % 5) < 3)
                {
                    BlendGuiPixel(x0, y0, col);
                    if (thickness >= 2)
                    {
                        BlendGuiPixel(x0 + 1, y0, col);
                        BlendGuiPixel(x0, y0 + 1, col);
                    }
                }

                if (x0 == x1 && y0 == y1) break;
                int e2 = err * 2;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
                step++;
            }
        }

        private static void DrawDiamondGem(int cx, int cy, Color col, bool brightCore)
        {
            Color outline = new Color(0.06f, 0.01f, 0.08f, 0.96f);
            int r = brightCore ? 3 : 2;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int manh = Mathf.Abs(dx) + Mathf.Abs(dy);
                    if (manh > r) continue;
                    if (manh == r)
                        BlendGuiPixel(cx + dx, cy + dy, outline);
                    else if (brightCore && manh == 0)
                        SetGuiPixel(cx + dx, cy + dy, Color.white);
                    else
                        SetGuiPixel(cx + dx, cy + dy, col);
                }
            }
        }

        private static void SetGuiPixel(int gx, int gy, Color c)
        {
            if (gx < 0 || gx >= TexSize || gy < 0 || gy >= TexSize) return;
            int ty = (TexSize - 1) - gy;
            _pixels[ty * TexSize + gx] = c;
        }

        private static void BlendGuiPixel(int gx, int gy, Color src)
        {
            if (gx < 0 || gx >= TexSize || gy < 0 || gy >= TexSize) return;
            int ty = (TexSize - 1) - gy;
            int idx = ty * TexSize + gx;
            Color dst = _pixels[idx];
            _pixels[idx] = BlendOver(dst, src);
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float a = src.a;
            float outA = a + dst.a * (1f - a);
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * a + dst.r * dst.a * (1f - a)) / outA,
                (src.g * a + dst.g * dst.a * (1f - a)) / outA,
                (src.b * a + dst.b * dst.a * (1f - a)) / outA,
                outA);
        }
    }
}
