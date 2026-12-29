using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Map v2 : place, anime et teinte les images Blender d'EnvArtV2 (rien n'est dessine ici).
    /// Un element sans PNG garde son dessin actuel, ou n'est pas pose s'il n'en a pas.
    /// Sols, chemins et semis : CrimsonCampusManager.WorldV2Ground.cs.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float WorldFadeAlpha = 0.42f;
        private const float WorldFadeSpeed = 3.6f;

        // Feuillage ou toit qui s'estompe : Zone = la ou un personnage est cache par l'image
        private struct WorldFade
        {
            public SpriteRenderer Sr;
            public SpriteRenderer Extra; // calque lumineux du batiment
            public Rect Zone;
            public float Alpha;
            public float Opacity; // transparence normale de l'image ; 0 = pleine
        }

        private bool _worldV2Active;
        private readonly List<WorldFade> _worldFades = new List<WorldFade>(64);

        // =====================================================================
        // CHOIX DU DECOR (Options, onglet Design)
        // =====================================================================
        private void SetWorldArt(int mode)
        {
            WorldArtSetting.SetMode(mode);
            ApplyWorldArtChange();
            _audio?.Play("mystery_chime");
        }

        // Reconstruit le decor sur place : ni la partie, ni Morgana, ni les ennemis ne sont remis a zero
        private void ApplyWorldArtChange()
        {
            if (_campusWorldRoot == null || _activeMap == null) return;
            MapVariantDefinition next = MapVariantCatalog.GetById(_activeMap.Id);
            if (next == null || ReferenceEquals(next, _activeMap)) return; // carte NG+ : le choix servira au retour
            _activeMap = next;

            RebuildWorldForActiveMap();
            RefreshRitualSprites();
            UpdateAltarAscensionVisual(true);
            UpdateAltarDesign();
            if (_cam != null)
                _cam.backgroundColor = CrimsonDisplayProfile.GetBackdropColor(next.CameraBgColor);

            if (IsPointBlocked(_playerPos.x, _playerPos.y, 0.45f))
            {
                _playerPos = FindSafeWalkablePos(_playerPos, 0.72f);
                _prevPlayerPosForVel = _playerPos;
                _playerVelocity = Vector2.zero;
                _dashTimer = 0f;
                if (_playerGo != null)
                    _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                SyncCompanionVisuals(snapToPlayer: true);
            }
            RelocateEntitiesOutOfBlockedTiles(regroupFollowers: false);
            RelocateBossOutOfBlockedTiles();
            UpdateEnemyNavFlowField(true);
        }

        private void RelocateBossOutOfBlockedTiles()
        {
            if (!_bossActive) return;
            if (IsPointBlocked(_bossWorldPos.x, _bossWorldPos.y, 0.70f))
            {
                _bossWorldPos = FindSafeWalkablePos(_bossWorldPos, 0.95f);
                if (_bossGo != null) _bossGo.transform.position = new Vector3(_bossWorldPos.x, _bossWorldPos.y, 0f);
            }
            for (int i = 0; i < _bossRunes.Count; i++)
            {
                BossArenaRune rune = _bossRunes[i];
                if (!IsPointBlocked(rune.Pos.x, rune.Pos.y, 0.55f)) continue;
                rune.Pos = FindSafeWalkablePos(rune.Pos, 0.72f);
                if (rune.Go != null) rune.Go.transform.position = new Vector3(rune.Pos.x, rune.Pos.y, 0f);
            }
        }

        // =====================================================================
        // CONSTRUCTION : appels depuis BuildCampusWorld
        // =====================================================================
        private void BeginWorldV2(MapVariantDefinition map)
        {
            _worldV2Active = map.IsArtV2;
            _worldFades.Clear();
            _pavedRects.Clear();
            _trailStones.Clear();
            _worldGroundGlows.Clear();
            _worldGroundGlowsHidden = false;
            _altarLightTier = -1;
            EnvArtV2.WorldActive = _worldV2Active;
            _fx.SetLightLayerEnabled(_worldV2Active);
        }

        private Sprite GetWorldGroundSprite(string kind)
        {
            if (_worldV2Active)
            {
                Sprite art = EnvArtV2.Get(EnvArtV2.AssetForGround(kind));
                if (art != null) return art;
            }
            return EnvironmentSpriteAtlas.GetGroundTileSprite(kind);
        }

        private static int WorldOrder(float y) => Mathf.RoundToInt(-y * 100f);

        private static SpriteRenderer CreateWorldSprite(Transform parent, string name, Sprite sprite, Vector2 pos, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        private static SpriteRenderer CreateWorldTiled(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, int order)
        {
            SpriteRenderer sr = CreateWorldSprite(parent, name, sprite, pos, order);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            return sr;
        }

        // Calque lumineux facultatif <asset>_lumiere, pose juste devant l'image
        private static SpriteRenderer AttachArtLight(SpriteRenderer owner, string asset, int frame)
        {
            Sprite light = EnvArtV2.GetLight(asset, frame);
            if (light == null) return null;
            SpriteRenderer sr = CreateWorldSprite(owner.transform, "Lumiere", light, owner.transform.position, owner.sortingOrder + 1);
            CampusWind.Apply(sr, asset); // meme mouvement que l'image
            return sr;
        }

        // Halos et lueurs de fenetres : image Blender teintee. Faux = garder l'image actuelle
        private bool TryRegisterWorldV2Glow(SpriteRenderer sr, string asset, Color tint, float worldWidth, float speed, float amp)
        {
            if (!_worldV2Active) return false;
            Sprite art = EnvArtV2.Get(asset);
            if (art == null) return false;
            float scale = worldWidth / art.bounds.size.x;
            sr.sprite = art;
            sr.color = new Color(tint.r, tint.g, tint.b, 1f);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            _fx.RegisterFlickerLight(sr, 0.92f * tint.a, scale, speed, amp);
            return true;
        }

        private void RegisterWorldFade(SpriteRenderer sr, SpriteRenderer extra, float widthFrac, float topFrac)
        {
            // sprite.bounds et non sr.bounds : insensible au balancement deja commence
            Bounds b = sr.sprite.bounds;
            Vector3 p = sr.transform.position;
            float w = b.size.x * widthFrac;
            Rect zone = new Rect(p.x + b.center.x - w * 0.5f, p.y + 0.25f, w, Mathf.Max(0.2f, b.max.y * topFrac - 0.25f));
            _worldFades.Add(new WorldFade { Sr = sr, Extra = extra, Zone = zone, Alpha = 1f });
        }

        // ----- Grille : la face sud est devant les personnages, la face nord derriere -----
        private bool TryBuildWorldV2Fence(Transform parent, MapVariantDefinition map, float gateGap)
        {
            if (!_worldV2Active) return false;
            Sprite face = EnvArtV2.Get("grille_face");
            Sprite side = EnvArtV2.Get("grille_cote");
            if (face == null || side == null) return false;

            float halfW = (WorldConfig.WorldW - gateGap) * 0.5f;
            Vector2 faceSize = new Vector2(halfW, face.bounds.size.y);
            float north = WorldConfig.WorldH - 1.6f;
            const float south = 0.25f;
            const int southOrder = -125; // derriere les piliers (y = 1,20), devant les personnages
            CreateWorldTiled(parent, "GrilleN_O", face, new Vector2(halfW * 0.5f, north), faceSize, -9985).color = map.FenceTint;
            CreateWorldTiled(parent, "GrilleN_E", face, new Vector2(WorldConfig.WorldW - halfW * 0.5f, north), faceSize, -9985).color = map.FenceTint;
            CreateWorldTiled(parent, "GrilleS_O", face, new Vector2(halfW * 0.5f, south), faceSize, southOrder).color = map.FenceTint;
            CreateWorldTiled(parent, "GrilleS_E", face, new Vector2(WorldConfig.WorldW - halfW * 0.5f, south), faceSize, southOrder).color = map.FenceTint;

            Vector2 sideSize = new Vector2(side.bounds.size.x, WorldConfig.WorldH);
            CreateWorldTiled(parent, "GrilleO", side, new Vector2(0.75f, WorldConfig.WorldH * 0.5f), sideSize, -9985).color = map.FenceTint;
            CreateWorldTiled(parent, "GrilleE", side, new Vector2(WorldConfig.WorldW - 0.75f, WorldConfig.WorldH * 0.5f), sideSize, -9985).color = map.FenceTint;
            return true;
        }

        private bool TrySpawnWorldV2Hedge(Transform parent, MapObstacleRect obs)
        {
            if (!_worldV2Active || obs.VisualKind != "haie") return false;
            Sprite middle = EnvArtV2.Get("haie", 0);
            if (middle == null) return true;
            float end = middle.bounds.size.x * 0.5f; // demi-case : un bout remplit presque toute sa case
            int order = WorldOrder(obs.Bounds.yMin) + obs.SortingOrderOffset;
            Vector2 foot = new Vector2(obs.Bounds.center.x, obs.Bounds.yMin);
            float inner = Mathf.Max(0.05f, obs.Bounds.width - end * 4f + 0.5f);
            CreateWorldTiled(parent, "Haie_" + obs.Id, middle, foot, new Vector2(inner, middle.bounds.size.y), order);
            CreateWorldSprite(parent, "HaieBoutG_" + obs.Id, EnvArtV2.Get("haie", 1), new Vector2(foot.x - inner * 0.5f - end, foot.y), order);
            CreateWorldSprite(parent, "HaieBoutD_" + obs.Id, EnvArtV2.Get("haie", 2), new Vector2(foot.x + inner * 0.5f + end, foot.y), order);
            return true;
        }

        // ----- Batiments : meme emprise au sol qu'avant, l'image v2 peut seulement depasser en hauteur -----
        private static readonly Color SmokeTint = new Color(0.72f, 0.76f, 0.96f, 0.6f);

        private void ApplyWorldV2Building(Transform parent, BuildingData b, SpriteRenderer sr, MapVariantDefinition map)
        {
            if (!_worldV2Active) return;
            string asset = EnvArtV2.AssetForBuilding(b.Id);
            Sprite art = EnvArtV2.Get(asset);
            SpriteRenderer lit = null;
            Vector2 foot = new Vector2(b.Bounds.center.x, b.Bounds.yMin);
            if (art != null)
            {
                sr.sprite = art;
                sr.transform.position = new Vector3(foot.x, foot.y, 0f);
                sr.transform.localScale = Vector3.one;
                lit = AttachArtLight(sr, asset, 0);
                EnvArtV2.Asset def = EnvArtV2.Find(asset);
                CampusGroundShadows.Attach(sr.transform, def.ShadowW, def.ShadowL);
            }
            RegisterWorldFade(sr, lit, 1f, 1f);
            RegisterBuildingLights(b, asset, art != null);
            if (lit != null) _fx.RegisterFacade(foot, lit.sprite, lit); // carreaux au sol et passants
            if (art == null) return; // les pieces animees sont calees sur la facade v2

            Rect zone = _worldFades[_worldFades.Count - 1].Zone;
            WorldV2Layout.Attachment[] parts = map.V2.Attachments;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].BuildingId != b.Id) continue;
                Sprite[] frames = EnvArtV2.GetPlayFrames(parts[i].Asset);
                if (frames == null) continue;
                SpriteRenderer psr = CreateWorldSprite(parent, "Piece_" + parts[i].Asset, frames[0], foot + parts[i].Offset, sr.sortingOrder + 2);
                _fx.RegisterAnimatedSprite(psr, frames, EnvArtV2.Find(parts[i].Asset).Fps);
                bool smoke = parts[i].Asset == "fumee_cheminee"; // image blanche : teintee par la lune, a demi transparente
                if (smoke) psr.color = SmokeTint;
                _worldFades.Add(new WorldFade { Sr = psr, Zone = zone, Alpha = 1f, Opacity = smoke ? SmokeTint.a : 1f });
            }
        }

        // ----- Arbres et lampadaires : l'objet existe deja, on change son image -----
        private void ApplyWorldV2Tree(SpriteRenderer sr, int style)
        {
            if (!_worldV2Active) return;
            string asset = EnvArtV2.TreeAssets[Mathf.Clamp(style, 0, EnvArtV2.TreeAssets.Length - 1)];
            Sprite art = EnvArtV2.Get(asset);
            if (art != null) sr.sprite = art;
            CampusWind.Apply(sr, asset);
            RegisterWorldFade(sr, null, art != null ? 0.72f : 0.86f, 0.90f);
            EnvArtV2.Asset def = EnvArtV2.Find(asset);
            if (art != null) CampusGroundShadows.Attach(sr.transform, def.ShadowW, def.ShadowL);
            else CampusGroundShadows.Attach(sr.transform, 2.1f, 2f, 0.7f); // l'arbre actuel est plus petit et a deja une ombre
        }

        private void ApplyWorldV2Lamp(SpriteRenderer sr, Vector2 pos, int index)
        {
            if (!_worldV2Active) return;
            Sprite art = EnvArtV2.Get("lampadaire");
            if (art != null)
            {
                sr.sprite = art;
                AttachArtLight(sr, "lampadaire", 0);
            }
            EnvArtV2.Asset def = EnvArtV2.Find("lampadaire");
            CampusGroundShadows.Attach(sr.transform, def.ShadowW, def.ShadowL, art != null ? 1f : 0.7f);
            // Des lampes inegales : quelques-unes faiblissent, pour garder des ilots de lumiere dans la nuit
            float power = WorldLampPower[index % WorldLampPower.Length];
            RegisterArtLights(def, pos, art != null, power, power < 0.7f ? 0.24f : 0.08f);
        }

        // ----- Decors -----
        /// <summary>Vrai si le decor est traite ici ; faux s'il garde son dessin actuel.</summary>
        private bool TrySpawnWorldV2Prop(Transform parent, CampusSceneryData.PropPlacement p, int index)
        {
            if (!_worldV2Active) return false;
            string asset = EnvArtV2.AssetForProp(p.Kind);
            EnvArtV2.Asset def = EnvArtV2.Find(asset);
            if (def == null) return false;
            Sprite[] frames = EnvArtV2.GetFrames(asset);
            if (frames == null) return asset == p.Kind; // nouveau decor sans image : pas pose

            float roll = PixelDraw.Hash01(index, Mathf.RoundToInt(p.Pos.x * 10f), 31);
            int frame = def.Fps > 0f ? 0 : Mathf.Clamp(p.ArtFrame > 0 ? p.ArtFrame - 1 : (int)(roll * frames.Length), 0, frames.Length - 1);
            bool flat = p.IsGroundDecal || def.View == EnvArtV2.ArtView.Ground;
            SpriteRenderer sr = CreateWorldSprite(parent, "Prop_" + asset + "_" + index, frames[frame], p.Pos,
                flat ? -9983 : WorldOrder(p.Pos.y) + def.Sort);
            sr.flipX = p.ArtFlip;
            SpriteRenderer lit = AttachArtLight(sr, asset, frame);
            if (def.Fps > 0f && frames.Length > 1)
                _fx.RegisterAnimatedSprite(sr, EnvArtV2.GetPlayFrames(asset), def.Fps, lit, lit != null ? EnvArtV2.GetLightFrames(asset) : null);

            RegisterPropAmbience(p);
            if (p.HasWarmGlow) AttachPropGlow(sr.transform, p);
            if (!CampusWind.Apply(sr, asset) && (p.SwaysInWind || def.Sways)) _fx.RegisterSwayObject(sr.transform, 1.6f, 1.6f);
            if (def.Fades) RegisterWorldFade(sr, lit, 0.72f, 0.9f);
            DecorateWorldV2Prop(sr.transform, p, true);
            return true;
        }

        private void DecorateWorldV2Prop(Transform prop, CampusSceneryData.PropPlacement p, bool hasArt)
        {
            if (!_worldV2Active) return;
            EnvArtV2.Asset def = EnvArtV2.Find(EnvArtV2.AssetForProp(p.Kind));
            if (def == null) return;
            if (def.ShadowW > 0f) CampusGroundShadows.Attach(prop, def.ShadowW, def.ShadowL, hasArt ? 1f : 0.7f);
            RegisterArtLights(def, p.Pos, hasArt, 1f, def.Fps > 0f ? 0.16f : 0.08f);
        }

        // =====================================================================
        // CHAQUE IMAGE : appele depuis LateUpdate, donc aussi en pause et dans le Grimoire
        // =====================================================================
        private void LateUpdateWorldV2(float dt)
        {
            if (!_worldV2Active) return;
            _fx?.SetPlayerLight(_playerPos + new Vector2(0f, 0.7f), 5.2f, _isDead ? 0.35f : 0.62f);

            SyncDecorLife();
            SyncWorldV2AltarLights();
            SyncWorldV2GroundGlows();
            UpdatePowerLights();

            float step = Mathf.Min(0.1f, dt) * WorldFadeSpeed;
            for (int i = 0; i < _worldFades.Count; i++)
            {
                WorldFade f = _worldFades[i];
                if (f.Sr == null) continue;
                float target = IsSomeoneBehind(f.Zone) ? WorldFadeAlpha : 1f;
                if (f.Alpha == target) continue;
                f.Alpha = Mathf.MoveTowards(f.Alpha, target, step);
                _worldFades[i] = f;
                Color c = f.Sr.color;
                c.a = f.Alpha * (f.Opacity > 0f ? f.Opacity : 1f);
                f.Sr.color = c;
                if (f.Extra != null) f.Extra.color = new Color(1f, 1f, 1f, f.Alpha);
            }
        }

        // Le joueur, mais aussi les ennemis : un loup ne doit pas arriver cache par un feuillage
        private bool IsSomeoneBehind(Rect zone)
        {
            if (zone.Contains(_playerPos)) return true;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && zone.Contains(e.Pos)) return true;
            }
            return _bossActive && zone.Contains(_bossWorldPos);
        }
    }
}
