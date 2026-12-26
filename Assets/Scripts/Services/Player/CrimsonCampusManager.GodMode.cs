using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // OPTION ACCESSIBILITE / TEST : GOD MODE (IMMORTEL)
        // =====================================================================
        private const string PrefGodMode = "cc_god_mode";

        private bool _godModeEnabled;
        private float _godModeBlockFxCooldown;

        private bool IsGodModeActive() => _godModeEnabled;

        private void InitGodModeFlag()
        {
            _godModeEnabled = PlayerPrefs.GetInt(PrefGodMode, 0) == 1;
            _godModeBlockFxCooldown = 0f;
        }

        private void ToggleGodModeSetting()
        {
            _godModeEnabled = !_godModeEnabled;
            PlayerPrefs.SetInt(PrefGodMode, _godModeEnabled ? 1 : 0);
            PlayerPrefs.Save();

            if (_godModeEnabled)
            {
                _holyWaterBurnTimer = 0f;
                _inHolyWater = false;
                _inSolarBeam = false;
                _godModeBlockFxCooldown = 0f;
                _audio?.Play("mystery_chime");
                if (_hapticsEnabled) TriggerHapticOptionConfirm();
                ShowToast(CrimsonLoc.Pick6(
                    "God Mode (Immortel) ACTIVE : tu ne peux plus mourir !",
                    "God Mode (Immortal) ON: you cannot die!",
                    "God Mode (Inmortal) ACTIVO: ya no puedes morir!",
                    "God Mode (Unsterblich) AN: Du kannst nicht sterben!",
                    "God Mode (Immortale) ATTIVO: non puoi piu morire!",
                    "God Mode (Imortal) ATIVO: voce nao pode morrer!"));
            }
            else
            {
                _audio?.Play("click");
                ShowToast(CrimsonLoc.Pick6(
                    "God Mode (Immortel) DESACTIVE.",
                    "God Mode (Immortal) OFF.",
                    "God Mode (Inmortal) DESACTIVADO.",
                    "God Mode (Unsterblich) AUS.",
                    "God Mode (Immortale) DISATTIVO.",
                    "God Mode (Imortal) DESATIVADO."));
            }
        }

        private void TickGodModeTimers(float dt)
        {
            if (_godModeBlockFxCooldown > 0f)
                _godModeBlockFxCooldown = Mathf.Max(0f, _godModeBlockFxCooldown - dt);
        }

        private void TriggerGodModeBlockFx(Vector2 fxPos)
        {
            if (!_godModeEnabled || _godModeBlockFxCooldown > 0f) return;
            _godModeBlockFxCooldown = 0.65f;

            SpawnBurst(fxPos, 5, GameCatalog.Hex("#fde047"));
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.85f,
                CrimsonLoc.Pick6("IMMORTEL", "IMMORTAL", "INMORTAL", "UNSTERBLICH", "IMMORTALE", "IMORTAL"),
                GameCatalog.Hex("#fde047"));
        }

        private Rect GetGodModeBadgeRect()
        {
            if (!_godModeEnabled || _isDead || _showVictoryOverlay || IsVictorySequenceActive())
                return Rect.zero;
            Rect sw = IsMapSwitcherAvailable() ? GetMapQuickSwitcherRect() : GetSurvivalTimerRect();
            float topY = sw.yMax + (IsMap1NgPlusVarehimActive() ? 32f : 5f);
            return new Rect(sw.x, topY, sw.width, 22f);
        }

        /// <summary>Discreet golden indicator below the right-hand HUD pills when God Mode is active.</summary>
        private void DrawGodModeBadgePill()
        {
            Rect r = GetGodModeBadgeRect();
            if (r.width <= 1f) return;

            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 4.5f);
            Color prev = GUI.color;
            GUI.color = new Color(0.14f, 0.09f, 0.03f, 0.90f);
            GUI.DrawTexture(r, _whiteTex);

            Color gold = GameCatalog.Hex("#f2cc72");
            GUI.color = new Color(gold.r, gold.g, gold.b, pulse);
            GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);

            Texture2D ic = PixelSpriteFactory.GetUiIcon("shield");
            if (ic != null)
            {
                GUI.color = Color.Lerp(gold, Color.white, 0.35f * pulse);
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + 4f, 14f, 14f), ic);
            }

            string txt = CrimsonLoc.Pick6(
                "GOD MODE",
                "GOD MODE",
                "GOD MODE",
                "GOD MODE",
                "GOD MODE",
                "GOD MODE");

            GUIStyle lbl = new GUIStyle(_keyStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = GameCatalog.Hex("#fde68a") }
            };
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 18f, r.y + 1f, r.width - 22f, r.height - 2f), txt, lbl);
            GUI.color = prev;
        }
    }
}
