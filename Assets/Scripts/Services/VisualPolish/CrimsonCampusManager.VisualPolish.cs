using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private const float AltarRestBrightness = 0.90f;
        private const float AltarCombatBrightness = 0.62f;
        private const float AltarCalmEnemyRange = 17f;
        private const float GardenCell = 3.7f;

        private readonly List<Rect> _pavedRects = new List<Rect>(32);
        private SpriteRenderer _altarBaseVisualSr;
        private SpriteRim _playerRim;
        private SpriteRenderer _playerMoonPoolSr;
        private Transform _groundMist;
        private Vector3 _groundMistHome;
        private float _altarCalm;

        private void BuildPlayerPolish()
        {
            _playerRim = SpriteRim.Attach(_playerSr, SpriteRimStyle.Hero);
            GameObject go = new GameObject("MoonPool");
            go.transform.SetParent(_playerGo.transform, false);
            go.transform.localScale = new Vector3(1.45f, 0.72f, 1f);
            _playerMoonPoolSr = go.AddComponent<SpriteRenderer>();
            _playerMoonPoolSr.sprite = VisualPolishSprites.GetLightPool("moon", new Color(0.55f, 0.58f, 0.95f, 0.30f));
            _playerMoonPoolSr.sortingOrder = -9964;
        }

        // Appele depuis LateUpdate : vit donc aussi pendant la pause, le Grimoire et les animations
        private void LateUpdateVisualPolish(float dt)
        {
            if (_playerRim != null)
            {
                _playerRim.Suppressed = _isDead || IsAscensionAnimActive() || IsVictorySequenceActive();
                if (_playerMoonPoolSr != null)
                {
                    bool on = !_playerRim.Suppressed && _playerSr != null && _playerSr.enabled && !IsPlayerInTree();
                    if (_playerMoonPoolSr.enabled != on) _playerMoonPoolSr.enabled = on;
                    if (on) _playerMoonPoolSr.color = new Color(1f, 1f, 1f, _playerSr.color.a);
                }
            }

            if (_groundMist != null)
            {
                float t = Time.time;
                _groundMist.position = _groundMistHome + new Vector3(Mathf.Sin(t * 0.055f) * 2.6f, Mathf.Sin(t * 0.038f + 1.1f) * 0.9f, 0f);
            }

            UpdateAltarCalm(dt);
        }

        // Des qu'un ennemi approche, l'autel s'efface un peu ; il reste vif quand il est l'objectif
        private void UpdateAltarCalm(float dt)
        {
            bool altarIsObjective = IsMorganaDuelActive() || (_altarChargeSr != null && _altarChargeSr.enabled);
            float target = !altarIsObjective && IsEnemyNearPlayer(AltarCalmEnemyRange) ? 1f : 0f;
            _altarCalm = Mathf.MoveTowards(_altarCalm, target, dt * 1.6f);
            float b = altarIsObjective && _altarCalm <= 0f
                ? 1f
                : Mathf.Lerp(AltarRestBrightness, AltarCombatBrightness, _altarCalm);
            Color c = new Color(b, b, b, 1f);
            if (_altarBaseVisualSr != null) _altarBaseVisualSr.color = c;
            if (_altarRingSr != null) _altarRingSr.color = c;
        }

        private bool IsEnemyNearPlayer(float range)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && !e.IsVictoryFleeing && (e.Pos - _playerPos).sqrMagnitude < range * range)
                    return true;
            }
            return false;
        }

        private void AddLightPool(Transform parent, Vector3 localPos, string key, Color color, float radius)
        {
            GameObject go = new GameObject("LightPool");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(radius, radius * 0.64f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VisualPolishSprites.GetLightPool(key, color);
            sr.sortingOrder = -9981;
            _fx.RegisterFlickerLight(sr, 0.90f, radius * 0.64f, 3.4f, 0.08f);
        }

        private void RegisterPavedRect(Vector2 center, Vector2 size)
        {
            _pavedRects.Add(new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y));
        }

        private void BuildGothicGarden(Transform parent, MapVariantDefinition map)
        {
            _groundMist = null;
            if (map.BaseGroundKind != "grass") return;

            // Sous les allees (-9990) et sur l'herbe (-10000) : la brume ne couvre jamais le pave
            GameObject mistGo = new GameObject("GroundMist");
            mistGo.transform.SetParent(parent, false);
            _groundMistHome = new Vector3(WorldConfig.WorldW * 0.5f, WorldConfig.WorldH * 0.5f, 0f);
            mistGo.transform.position = _groundMistHome;
            SpriteRenderer msr = mistGo.AddComponent<SpriteRenderer>();
            msr.sprite = VisualPolishSprites.GetGroundMistTile();
            msr.drawMode = SpriteDrawMode.Tiled;
            msr.size = new Vector2(WorldConfig.WorldW, WorldConfig.WorldH);
            msr.sortingOrder = -9995;
            _groundMist = mistGo.transform;

            int cols = Mathf.FloorToInt(WorldConfig.WorldW / GardenCell);
            int rows = Mathf.FloorToInt(WorldConfig.WorldH / GardenCell);
            for (int gy = 0; gy < rows; gy++)
            {
                for (int gx = 0; gx < cols; gx++)
                {
                    if (PixelDraw.Hash01(gx, gy, 71) > 0.80f) continue;
                    Vector2 pos = new Vector2(
                        (gx + 0.12f + 0.76f * PixelDraw.Hash01(gx, gy, 72)) * GardenCell,
                        (gy + 0.12f + 0.76f * PixelDraw.Hash01(gx, gy, 73)) * GardenCell);
                    if (IsPointBlocked(pos.x, pos.y, 0.85f) || IsPaved(pos, 0.7f)) continue;
                    PlaceGardenPiece(parent, map, pos, PixelDraw.Hash01(gx, gy, 74));
                }
            }
        }

        private void PlaceGardenPiece(Transform parent, MapVariantDefinition map, Vector2 pos, float roll)
        {
            // Pierres tombales rares et loin de l'autel : elles ne doivent pas passer pour des obstacles de combat
            bool far = (pos - map.AltarPos).sqrMagnitude > 17f * 17f;
            string kind;
            if (far && roll < 0.05f) kind = "tomb";
            else if (far && roll < 0.09f) kind = "cross";
            else if (roll < 0.20f) kind = "rose_a";
            else if (roll < 0.33f) kind = "rose_b";
            else if (roll < 0.45f) kind = "shroom";
            else if (roll < 0.58f) kind = "root";
            else kind = roll < 0.80f ? "tuft_a" : "tuft_b";

            GameObject go = new GameObject("Garden_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = VisualPolishSprites.GetGardenSprite(kind);
            bool standing = kind == "tomb" || kind == "cross";
            sr.flipX = !standing && Mathf.Repeat(roll * 97f, 1f) > 0.5f;
            sr.sortingOrder = standing ? Mathf.RoundToInt(-pos.y * 100f) : -9983;
            sr.color = Color.Lerp(Color.white, map.BaseGroundTint, 0.35f);
        }

        private bool IsPaved(Vector2 p, float pad)
        {
            for (int i = 0; i < _pavedRects.Count; i++)
            {
                Rect r = _pavedRects[i];
                if (p.x > r.xMin - pad && p.x < r.xMax + pad && p.y > r.yMin - pad && p.y < r.yMax + pad) return true;
            }
            return false;
        }
    }
}
