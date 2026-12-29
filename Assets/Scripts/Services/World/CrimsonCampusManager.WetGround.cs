using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Sol mouille : dit a CampusWetGround ce qui est de la pierre, ou sont les lumieres et ou se forment les flaques.
    /// Lampes, fenetres et autel sont lus dans les donnees de la carte ; rien n'est ajoute a la scene quand il fait sec.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        // Luminance des joints, des faces, puis du debut et de la fin des aretes claires (images de World/V2)
        private static readonly Vector4 WetPurpleStone = new Vector4(0.13f, 0.20f, 0.275f, 0.36f);
        private static readonly Vector4 WetTerraceStone = new Vector4(0.21f, 0.30f, 0.37f, 0.44f);
        private static readonly string[] WetStoneArt =
        {
            "tile_allee", "tile_parvis", "tile_terrasse", "bord_allee", "coin_allee", "bord_terrasse", "coin_terrasse",
            "bordure_parvis", "bout_parvis", "seuil_parvis", "anneau_autel", "medaillon", "dalle_sentier", "decal_fissure"
        };
        private static readonly string[] WetStoneKinds = { "cobble", "plaza", "kerb_h", "kerb_v", "wet_cobble", "sidewalk", "marble_checker" };

        // Carte principale : flaques posees a la main sur les chemins, loin de l'autel. x, y, rayons
        private static readonly Vector4[] WetPuddleSpots =
        {
            // Place : deux coins, sous les lampes
            new Vector4(45.2f, 30.6f, 1.60f, 0.72f), new Vector4(59.3f, 44.4f, 1.45f, 0.66f),
            // Allee sud, puis nord
            new Vector4(51.3f, 14.2f, 1.80f, 0.78f), new Vector4(53.3f, 23.0f, 1.30f, 0.60f),
            new Vector4(53.2f, 54.7f, 1.65f, 0.74f), new Vector4(50.4f, 63.0f, 1.30f, 0.58f),
            // Allees ouest et est, au pied des lampes
            new Vector4(28.5f, 38.2f, 1.60f, 0.70f), new Vector4(75.6f, 38.0f, 1.70f, 0.74f),
            // Terrasse du cafe
            new Vector4(79.0f, 53.8f, 1.70f, 0.74f), new Vector4(88.7f, 52.4f, 1.35f, 0.60f),
            // Devant la bibliotheque, la sororite et l'observatoire
            new Vector4(19.9f, 49.2f, 1.15f, 0.56f), new Vector4(20.1f, 28.4f, 1.15f, 0.56f), new Vector4(83.5f, 28.8f, 1.15f, 0.56f)
        };

        private readonly List<Rect> _wetStoneRects = new List<Rect>(32);
        private readonly List<Rect> _wetSoftRects = new List<Rect>(16); // tapis et terre poses par-dessus la pierre : pas de flaque
        private readonly List<int> _wetAltarIds = new List<int>(16);
        private int _wetAltarTier = -1;

        // Dernier appel de BuildCampusWorld : tous les sols et obstacles existent
        private void BuildWetGround(Transform root, MapVariantDefinition map)
        {
            _wetStoneRects.Clear();
            _wetSoftRects.Clear();
            _wetAltarIds.Clear();
            _wetAltarTier = -1;
            if (_fx == null || !_fx.WetGround.Prepare(_fx.transform)) return;

            RegisterWetSurfaces(root, map);
            RegisterWetLights(map);

            List<PuddleAnchor> puddles = new List<PuddleAnchor>(WetPuddleSpots.Length);
            if (_worldV2Active)
            {
                for (int i = 0; i < WetPuddleSpots.Length; i++)
                    puddles.Add(new PuddleAnchor(new Vector2(WetPuddleSpots[i].x, WetPuddleSpots[i].y), WetPuddleSpots[i].z, WetPuddleSpots[i].w));
            }
            else ScatterWetPuddles(map, puddles);
            _fx.WetGround.SetPuddles(puddles);
            _fx.Weather.SetRainPuddles(puddles);
        }

        // =====================================================================
        // PIERRE, HERBE ET TERRE
        // =====================================================================
        private void RegisterWetSurfaces(Transform root, MapVariantDefinition map)
        {
            HashSet<Sprite> stones = new HashSet<Sprite>();
            for (int i = 0; i < WetStoneKinds.Length; i++) stones.Add(GetWorldGroundSprite(WetStoneKinds[i]));
            Dictionary<Texture2D, Vector4> levels = new Dictionary<Texture2D, Vector4>();
            Material plain = null; // materiau normal des images : ce qui en a deja un autre (vent) n'est pas touche

            SpriteRenderer[] all = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                SpriteRenderer sr = all[i];
                if (sr.sortingOrder < -10000 || sr.sortingOrder > OrderPavedDetail || sr.sprite == null || sr.name == "GroundMist") continue;
                if (plain == null) plain = sr.sharedMaterial;
                if (sr.sharedMaterial != plain || sr.sprite == GetWorldGroundSprite("water_pond")) continue;
                _fx.GroundRelief.Apply(sr); // avant le sol mouille, qui rend ce materiau quand il seche

                bool stone = _worldV2Active ? IsWetStoneArt(sr.sprite.name) : stones.Contains(sr.sprite);
                if (!stone)
                {
                    _fx.WetGround.AddSoil(sr);
                    if (sr.drawMode == SpriteDrawMode.Tiled && sr.sortingOrder >= -9990) _wetSoftRects.Add(new Rect((Vector2)sr.transform.position - sr.size * 0.5f, sr.size));
                    continue;
                }
                Vector4 lv = sr.sprite.name.Contains("terrasse") ? WetTerraceStone : WetPurpleStone;
                if (!_worldV2Active && !levels.TryGetValue(sr.sprite.texture, out lv))
                {
                    lv = MeasureWetLevels(sr.sprite.texture);
                    levels[sr.sprite.texture] = lv;
                }
                _fx.WetGround.AddStone(sr, lv, _worldV2Active);
                // Les bords d'allee sont a moitie en herbe : seul le pave plein compte pour poser une lumiere ou une flaque
                bool full = !_worldV2Active || sr.sprite.name.StartsWith("tile_", System.StringComparison.Ordinal);
                if (full && sr.drawMode == SpriteDrawMode.Tiled && Mathf.Min(sr.size.x, sr.size.y) > 2.2f)
                    _wetStoneRects.Add(new Rect((Vector2)sr.transform.position - sr.size * 0.5f, sr.size));
            }
        }

        private static bool IsWetStoneArt(string sprite)
        {
            for (int i = 0; i < WetStoneArt.Length; i++)
                if (sprite.StartsWith(WetStoneArt[i], System.StringComparison.Ordinal)) return true;
            return false;
        }

        // Cartes d'origine : joints, faces et aretes sont lus dans l'image, chaque pave a ses couleurs
        private static Vector4 MeasureWetLevels(Texture2D tex)
        {
            Vector4 usual = new Vector4(0.05f, 0.14f, 0.24f, 0.36f);
            if (tex == null || !tex.isReadable) return usual;
            Color32[] px = tex.GetPixels32();
            int[] histogram = new int[256];
            int total = 0;
            for (int i = 0; i < px.Length; i++)
            {
                if (px[i].a < 128) continue;
                histogram[(px[i].r * 30 + px[i].g * 59 + px[i].b * 11) / 100]++;
                total++;
            }
            if (total == 0) return usual;
            float joint = WetPercentile(histogram, total, 0.10f);
            float face = Mathf.Max(joint + 0.03f, WetPercentile(histogram, total, 0.35f));
            float edge = Mathf.Max(face + 0.02f, WetPercentile(histogram, total, 0.88f));
            return new Vector4(joint, face, edge, Mathf.Max(edge + 0.04f, WetPercentile(histogram, total, 0.985f)));
        }

        private static float WetPercentile(int[] histogram, int total, float part)
        {
            int left = Mathf.RoundToInt(total * part);
            for (int i = 0; i < histogram.Length; i++)
            {
                left -= histogram[i];
                if (left <= 0) return i / 255f;
            }
            return 1f;
        }

        private bool IsOnWetStone(Vector2 p, float pad)
        {
            for (int i = 0; i < _wetStoneRects.Count; i++)
            {
                Rect r = _wetStoneRects[i];
                if (p.x > r.xMin + pad && p.x < r.xMax - pad && p.y > r.yMin + pad && p.y < r.yMax - pad) return true;
            }
            return false;
        }

        // =====================================================================
        // LUMIERES : une trainee part du pied de chaque source et descend, plus vive a la distance de sa hauteur
        // =====================================================================
        private void RegisterWetLights(MapVariantDefinition map)
        {
            if (map.Lamps != null)
            {
                EnvArtV2.Asset lamp = EnvArtV2.Find("lampadaire");
                for (int i = 0; i < map.Lamps.Length; i++)
                    AddWetLight(map.Lamps[i], lamp.LightY, 0.17f, lamp.Light, _worldV2Active ? 0.60f + 0.50f * WorldLampPower[i % WorldLampPower.Length] : 0.85f);
            }

            for (int i = 0; map.Buildings != null && i < map.Buildings.Length; i++)
            {
                BuildingData b = map.Buildings[i];
                if (b == null) continue;
                Vector2 foot = new Vector2(b.Bounds.center.x, b.Bounds.yMin);
                EnvArtV2.LightSpot[] spots = _worldV2Active ? EnvArtV2.GetLightSpots(EnvArtV2.AssetForBuilding(b.Id), 2.6f) : null;
                if (spots != null)
                {
                    for (int k = 0; k < spots.Length; k++)
                        if (spots[k].Offset.y < 3.4f) AddWetLight(foot + new Vector2(spots[k].Offset.x, 0f), spots[k].Offset.y, 0.42f, spots[k].Color, 0.80f);
                    continue;
                }
                for (int k = -1; k <= 1; k++)
                    AddWetLight(foot + new Vector2(k * b.Bounds.width * 0.28f, 0f), 1.5f, 0.40f, b.WindowColor, 0.70f);
            }

            for (int i = 0; map.Props != null && i < map.Props.Length; i++)
            {
                CampusSceneryData.PropPlacement p = map.Props[i];
                if (p == null || p.IsGroundDecal) continue;
                EnvArtV2.Asset def = _worldV2Active ? EnvArtV2.Find(EnvArtV2.AssetForProp(p.Kind)) : null;
                if (def != null && def.LightR > 0f) AddWetLight(p.Pos, def.LightY, 0.20f, def.Light, 0.60f * def.LightPower);
                else if (def == null && p.HasWarmGlow) AddWetLight(p.Pos, 1.2f, 0.20f, p.GlowColor, 0.55f);
            }

            // Autel : trois longues trainees rouges devant le socle, une plus courte de chaque cote, et ses bougies
            Vector2 altar = map.AltarPos;
            AddWetAltarLight(altar + new Vector2(0f, -3.0f), 0.62f, 9.5f);
            AddWetAltarLight(altar + new Vector2(-2.3f, -2.4f), 0.36f, 8.2f);
            AddWetAltarLight(altar + new Vector2(2.3f, -2.4f), 0.36f, 8.2f);
            AddWetAltarLight(altar + new Vector2(-4.4f, -0.4f), 0.24f, 5.0f);
            AddWetAltarLight(altar + new Vector2(4.4f, -0.4f), 0.24f, 5.0f);
        }

        private void AddWetLight(Vector2 foot, float height, float halfWidth, Color color, float strength)
        {
            float length = Mathf.Clamp(height * 1.3f + 2.6f, 2.6f, 6.0f);
            float x = NearestWetStoneX(foot + Vector2.down * 0.8f, 2.6f);
            if (x != foot.x)
            {
                // Lampe plantee dans l'herbe au bord d'une allee : c'est le bord mouille de l'allee qui la renvoie
                foot.x = x;
                halfWidth *= 1.6f;
            }
            // Rien a refleter si la trainee ne tombe que sur l'herbe
            if (!IsOnWetStone(foot + Vector2.down * 0.5f, 0f) && !IsOnWetStone(foot + Vector2.down * (length * 0.5f), 0f)
                && !IsOnWetStone(foot + Vector2.down * (length * 0.85f), 0f)) return;
            color.a = 1f;
            _fx.WetGround.AddReflection(foot + Vector2.down * 0.05f, halfWidth, length, color, strength, Mathf.Clamp(height * 0.75f / length, 0.12f, 0.5f));
        }

        private float NearestWetStoneX(Vector2 p, float reach)
        {
            float best = p.x, dist = reach;
            for (int i = 0; i < _wetStoneRects.Count; i++)
            {
                Rect r = _wetStoneRects[i];
                if (p.y < r.yMin || p.y > r.yMax) continue;
                if (p.x >= r.xMin && p.x <= r.xMax) return p.x;
                float x = Mathf.Clamp(p.x, r.xMin + 0.7f, r.xMax - 0.7f);
                if (Mathf.Abs(x - p.x) >= dist) continue;
                dist = Mathf.Abs(x - p.x);
                best = x;
            }
            return best;
        }

        private void AddWetAltarLight(Vector2 top, float halfWidth, float length)
        {
            _wetAltarIds.Add(_fx.WetGround.AddReflection(top, halfWidth, length, AltarLightColor, 0f, 0.38f));
        }

        // =====================================================================
        // FLAQUES DES AUTRES CARTES : toujours les memes, sur les larges dalles, loin de l'autel et des obstacles
        // =====================================================================
        private void ScatterWetPuddles(MapVariantDefinition map, List<PuddleAnchor> puddles)
        {
            const float cell = 12f;
            for (int gy = 0; gy < Mathf.CeilToInt(WorldConfig.WorldH / cell); gy++)
            {
                for (int gx = 0; gx < Mathf.CeilToInt(WorldConfig.WorldW / cell); gx++)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        Vector2 pos = new Vector2((gx + PixelDraw.Hash01(gx, gy, 200 + k)) * cell, (gy + PixelDraw.Hash01(gx, gy, 220 + k)) * cell);
                        if (!IsOnWetStone(pos, 1.2f) || (pos - map.AltarPos).sqrMagnitude < 8.5f * 8.5f || IsPointBlocked(pos.x, pos.y, 1.3f)) continue;
                        bool close = false;
                        for (int i = 0; i < _wetSoftRects.Count && !close; i++)
                            close = Mathf.Abs(pos.x - _wetSoftRects[i].center.x) < _wetSoftRects[i].width * 0.5f + 1.8f && Mathf.Abs(pos.y - _wetSoftRects[i].center.y) < _wetSoftRects[i].height * 0.5f + 1f;
                        for (int i = 0; i < puddles.Count && !close; i++) close = (puddles[i].Pos - pos).sqrMagnitude < 9f * 9f;
                        if (close) continue;
                        float rx = Mathf.Lerp(1.15f, 1.6f, PixelDraw.Hash01(gx, gy, 240));
                        puddles.Add(new PuddleAnchor(pos, rx, rx * 0.45f));
                        break;
                    }
                }
            }
        }

        // =====================================================================
        // CHAQUE IMAGE : apres les animations, pour refleter la bonne pose
        // =====================================================================
        private void LateUpdateWetGround()
        {
            if (_fx == null) return;
            if (_altarEvolution != null && _altarEvolution.CurrentTier != _wetAltarTier)
            {
                _wetAltarTier = _altarEvolution.CurrentTier;
                for (int i = 0; i < _wetAltarIds.Count; i++)
                    _fx.WetGround.SetReflection(_wetAltarIds[i], AltarLightColor, AltarLightByTier[_wetAltarTier] * (i == 0 ? 1.45f : 1.20f));
            }

            CampusWetGround wet = _fx.WetGround;
            wet.BeginActors();
            if (wet.WantsActors)
            {
                if (!_isDead && _treeClimbPhase == TreeClimbPhase.Grounded) wet.AddActor(_playerSr, _playerPos);
                for (int i = 0; i < _followers.Count; i++) if (_followers[i] != null) wet.AddActor(_followers[i].Sr, _followers[i].Pos);
                for (int i = 0; i < _roamingGirls.Count; i++) if (_roamingGirls[i] != null) wet.AddActor(_roamingGirls[i].Sr, _roamingGirls[i].Pos);
            }
            wet.EndActors();
        }
    }
}
