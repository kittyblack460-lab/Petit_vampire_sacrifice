using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Rangee unique des Super Pouvoirs : l'equipe est un peu plus grand, et retrecit pendant sa recharge
        private const float SuperTileSmall = 22f;
        private const float SuperTileCooling = 28f;
        private const float SuperTileSelected = 36f;
        private const float SuperTileGap = 4f;

        private readonly Dictionary<string, float> _superTileSizes = new Dictionary<string, float>(3);

        private float GetSuperTileTargetSize(string id)
        {
            if (!IsSuperPowerEquipped(id)) return SuperTileSmall;
            bool cooling = _superPowerCooldownLeft > 0f && !IsAnySuperPowerActive();
            return cooling ? SuperTileCooling : SuperTileSelected;
        }

        private float GetSuperTileSize(string id)
        {
            return _superTileSizes.TryGetValue(id, out float size) ? size : GetSuperTileTargetSize(id);
        }

        private void UpdateSuperTileSizes(float udt)
        {
            float k = 1f - Mathf.Exp(-13f * udt);
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                string id = GameCatalog.SuperPowers[i].Id;
                if (!IsSuperPowerOwned(id)) continue;
                float target = GetSuperTileTargetSize(id);
                float size = Mathf.Lerp(GetSuperTileSize(id), target, k);
                _superTileSizes[id] = Mathf.Abs(size - target) < 0.1f ? target : size;
            }
        }

        // Zone fixe (taille max de la rangee) : les tuiles s'animent dedans, alignees en bas
        private Rect GetSuperPowersDockRect()
        {
            if (_touchMode) return Rect.zero;
            int owned = CountOwnedSuperPowers();
            if (owned <= 0) return Rect.zero;

            Rect dock = GetBottomDockRect();
            float w = SuperTileSelected + (owned - 1) * (SuperTileSmall + SuperTileGap);
            float availRight = HudRight - GetDrawerWidth() * EaseOutCubic(_drawerAnimT) - 14f;

            // 1. Position preferee : a droite du dock principal
            float rightX = dock.xMax + 14f;
            if (rightX + w <= availRight)
                return new Rect(rightX, dock.yMax - SuperTileSelected - 2f, w, SuperTileSelected);

            // 2. Repli centre au-dessus du dock (ecran etroit ou Grimoire ouvert)
            float maxLeft = Mathf.Max(HudLeft + 14f, availRight - w);
            float x = Mathf.Clamp(dock.center.x - w * 0.5f, HudLeft + 14f, maxLeft);
            float extraLift = 10f;
            if (ShouldShowUpgradeIncentive())
                extraLift = (_state.moonTimeLeft > 0f || IsAltarBottomPillVisible()) ? 84f : 64f;
            else if (_state.moonTimeLeft > 0f)
                extraLift = 24f;
            return new Rect(x, Mathf.Max(14f, dock.y - SuperTileSelected - extraLift), w, SuperTileSelected);
        }

        private void DrawSuperPowersDock()
        {
            if (_state == null || _isDead || _showVictoryOverlay || !HasAnySuperPowerOwned()) return;

            EnsureSuperHudStyles();
            Rect area = GetSuperPowersDockRect();
            SuperPowerDef equipped = ResolveEquippedSuperPower();
            if (equipped == null || area.width <= 1f) return;

            bool prevEn = GUI.enabled;
            Color prevCol = GUI.color;
            bool dimmed = IsAnySuperPowerActive() || _superPowerCooldownLeft > 0.01f;

            // L'equipe se dessine en dernier : son halo et son rebond passent devant les voisins
            Rect equippedRect = area;
            float x = area.x;
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                if (!IsSuperPowerOwned(sp.Id)) continue;
                float size = GetSuperTileSize(sp.Id);
                Rect tile = new Rect(x, area.yMax - size, size, size);
                x += size + SuperTileGap;
                if (sp.Id == equipped.Id) equippedRect = tile;
                else DrawSuperSmallTile(sp, tile, prevEn, dimmed);
            }
            DrawSuperEquippedTile(equipped, equippedRect, prevEn);

            GUI.color = prevCol;
            GUI.enabled = prevEn;
        }

        private void DrawSuperTileIcon(SuperPowerDef sp, Rect r, float size, float yOffset, Color tint)
        {
            Texture2D icon = PixelSpriteFactory.GetUiIcon(sp.IconKey);
            if (icon == null) return;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(r.center.x - size * 0.5f, r.center.y - size * 0.5f + yOffset, size, size), icon);
        }

        private void DrawSuperSmallTile(SuperPowerDef sp, Rect r, bool prevEn, bool dimmed)
        {
            bool canSwitch = prevEn && !IsAnySuperPowerActive();
            Color accent = GameCatalog.Hex(sp.AccentHex);
            float hov = TrackHudHover("slot_sp_mini_" + sp.Id, r, canSwitch, false);

            GUI.enabled = canSwitch;
            bool clicked = GUI.Button(r, GUIContent.none, _btnDarkStyle);
            GUI.enabled = prevEn;
            if (clicked) EquipSuperPower(sp.Id);

            GUI.color = new Color(0.07f, 0.04f, 0.10f, dimmed ? 0.55f : 0.88f);
            GUI.DrawTexture(r, _whiteTex);
            if (_hudSlotTex != null)
            {
                GUI.color = new Color(0.68f, 0.62f, 0.72f, dimmed ? 0.45f : 0.78f);
                GUI.DrawTexture(r, _hudSlotTex);
            }
            DrawSuperTileIcon(sp, r, r.width * 0.62f, 0f, new Color(1f, 1f, 1f, dimmed ? 0.42f : 0.82f));

            GUI.color = new Color(accent.r, accent.g, accent.b, dimmed ? 0.22f : 0.46f);
            DrawRectOutline(r, 1f);
            if (hov > 0.01f && canSwitch)
                DrawCleanHoverOverlay(r, hov, GameCatalog.Hex("#fde047"));
        }

        private void DrawSuperEquippedTile(SuperPowerDef sp, Rect slot, bool prevEn)
        {
            float timeLeft = GetSuperPowerTimeLeft(sp.Id);
            float cdLeft = GetSharedSuperPowerCooldownLeft();
            bool isActive = timeLeft > 0.01f;
            bool isCooling = !isActive && cdLeft > 0.01f;
            bool isReady = !isActive && !isCooling && !IsAnySuperPowerActive();
            Color accent = GameCatalog.Hex(sp.AccentHex);

            float hov = TrackHudHover("slot_sp_equipped", slot, prevEn && isReady);
            Rect r = ApplySuperReadyBounce(ApplyHoverTransform(slot, hov, 2f, 1.5f));
            if (isReady) DrawSuperReadyHalo(r, accent);

            GUI.enabled = prevEn && isReady;
            bool clicked = GUI.Button(r, GUIContent.none, _btnDarkStyle);
            GUI.enabled = prevEn;
            if (clicked)
            {
                TriggerEquippedSuperPower();
                SpawnHudBloodBurst(r, 8);
            }

            float pulse = 0.60f + 0.40f * Mathf.Sin(Time.unscaledTime * 11f);
            if (isActive) GUI.color = Color.Lerp(Color.white, accent, 0.35f + 0.35f * pulse);
            else if (isReady) GUI.color = Color.Lerp(Color.white, accent, 0.18f);
            else GUI.color = new Color(0.42f, 0.36f, 0.46f, 0.85f);
            if (_hudSlotTex != null) GUI.DrawTexture(r, _hudSlotTex);

            if (isCooling)
                DrawSuperTileIcon(sp, r, r.width * 0.62f, 0f, new Color(0.55f, 0.50f, 0.62f, 0.60f));
            else
                DrawSuperTileIcon(sp, r, r.width * 0.55f, -r.height * 0.13f, Color.white);

            if (hov > 0.01f)
                DrawBloodyHoverOverlay(r, hov, true);

            Rect footer = new Rect(r.x, r.yMax - 14f, r.width, 12f);
            if (isActive)
            {
                GUI.color = Color.Lerp(accent, Color.white, 0.22f * pulse);
                DrawRectOutline(r, 2f);

                float frac = Mathf.Clamp01(timeLeft / Mathf.Max(0.1f, GetSuperPowerMaxDuration(sp.Id)));
                Rect bar = new Rect(r.x + 3f, r.y + 3f, r.width - 6f, 3f);
                GUI.color = new Color(0.05f, 0.01f, 0.07f, 0.90f);
                GUI.DrawTexture(bar, _whiteTex);
                GUI.DrawTexture(new Rect(r.x + 3f, footer.y, r.width - 6f, footer.height), _whiteTex);
                GUI.color = Color.Lerp(accent, Color.white, 0.40f);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * frac, bar.height), _whiteTex);
                GUI.Label(footer, timeLeft.ToString("0.0") + "s", _spTileLabelStyle);
            }
            else if (isCooling)
            {
                float ratio = Mathf.Clamp01(cdLeft / Mathf.Max(0.1f, GetSuperPowerMaxCooldown(sp.Id)));
                float sweepH = (r.height - 4f) * ratio;
                GUI.color = new Color(0.04f, 0.01f, 0.06f, 0.66f);
                GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 2f - sweepH, r.width - 4f, sweepH), _whiteTex);
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.42f);
                DrawRectOutline(r, 1f);
                GUI.color = Color.white; // DrawShadowedLabel reprend l'alpha courant
                DrawShadowedLabel(r, FormatSuperCooldown(cdLeft), _spTileTimerStyle, GameCatalog.Hex("#ffd3dc"), 0.95f);
            }
            else
            {
                float readyPulse = 0.76f + 0.24f * Mathf.Sin(Time.unscaledTime * 4.6f);
                GUI.color = new Color(accent.r, accent.g, accent.b, readyPulse);
                DrawRectOutline(r, 1.5f);
                GUI.color = hov > 0.1f ? Color.white : Color.Lerp(accent, Color.white, 0.48f);
                GUI.Label(footer, GetSuperPowerActivateKeyHint(), _spTileLabelStyle);
                DrawSuperReadyFlash(r, accent);
            }
        }
    }
}
