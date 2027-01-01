#if UNITY_EDITOR || UNITY_IOS
using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
#if UNITY_EDITOR
        // Appel uniquement depuis la scene jetable de CrimsonCI, jamais depuis une partie.
        public void TestMobileControls()
        {
            _menuCaptureActive = true; // les achats et l'arret du test ne doivent pas sauvegarder
            SetupBatDashDemo();
            _onStoryScreen = false;
            _state.morganaIntroVisitSeen = true;
            _touchMode = true;
            _usingGamepad = false;

            void Check(bool success, string message)
            {
                if (!success) throw new InvalidOperationException("Touch test: " + message);
            }

            foreach (string key in new[] { "dash", "book", "super", "super_invis", "super_slowmo", "super_freeze" })
            {
                Texture2D icon = PixelArtCache.LoadArtTex("MobileIcons/" + key);
                Check(icon != null && icon.width == 84 && icon.height == 84 &&
                    icon.filterMode == FilterMode.Point && icon.mipmapCount == 1, "mobile icon " + key);
            }

            int listeners = 0;
#if UNITY_2022_2_OR_NEWER
            foreach (var listener in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
#else
            foreach (var listener in UnityEngine.Object.FindObjectsOfType<AudioListener>())
#endif
                if (listener.isActiveAndEnabled) listeners++;
            Check(listeners == 1 && _cam.TryGetComponent<AudioListener>(out var mainListener)
                && mainListener.isActiveAndEnabled, "one active listener on gameplay camera");

            var swipe = new TabSwipe();
            swipe.Begin(Vector2.zero, true);
            Check(swipe.Move(new Vector2(-85, 7), 500, false, out int dir) && dir == 0 && swipe.Offset == -85f, "follow finger");
            Check(swipe.Move(new Vector2(-90, 12), 500, true, out dir) && dir == 1, "next tab");
            swipe.Begin(Vector2.zero, true);
            Check(swipe.Move(new Vector2(100, 8), 500, true, out dir) && dir == -1, "previous tab");
            swipe.Begin(Vector2.zero, true);
            Check(swipe.Move(new Vector2(45, 0), 500, true, out dir) && dir == 0, "snap back without buying");
            swipe.Begin(Vector2.zero, true);
            Check(!swipe.Move(new Vector2(10, 25), 500, false, out dir)
                && !swipe.Move(new Vector2(110, 30), 500, true, out dir), "scroll retains vertical axis");
            for (int tab = 0; tab < WardrobeTabCount; tab++)
            {
                SwitchWardrobeTab(tab);
                ResolveFocusedWardrobeDetails(out string name, out _, out _, out _, out _, out _, out _, out _);
                Check(!string.IsNullOrEmpty(name), "wardrobe item label on tab " + tab);
                SwitchWardrobeTab(tab + 3);
                Check(_wardrobeTab == (tab + 3) % WardrobeTabCount, "next wardrobe page");
                SwitchWardrobeTab(_wardrobeTab - 3);
                Check(_wardrobeTab == tab, "previous wardrobe page");
            }
            SwitchWardrobeTab(0);
            TestMobileCollisions();
            Check(CrimsonLoc.ResolveLanguage(-1, RuntimePlatform.Android, SystemLanguage.French) == 0, "French Android");
            Check(CrimsonLoc.ResolveLanguage(-1, RuntimePlatform.IPhonePlayer, SystemLanguage.Portuguese) == 5, "Portuguese iOS");
            Check(CrimsonLoc.ResolveLanguage(-1, RuntimePlatform.Android, SystemLanguage.Japanese) == 1, "unsupported language");
            Check(CrimsonLoc.ResolveLanguage(-1, RuntimePlatform.OSXPlayer, SystemLanguage.French) == 1, "desktop default");
            Check(CrimsonLoc.ResolveLanguage(3, RuntimePlatform.IPhonePlayer, SystemLanguage.French) == 3, "saved language");
            Check(ShowTouchControls(), "controls hidden in gameplay");
            TrackTouch(7, StickCenter + Vector2.left * 5f, TouchPhase.Began);
            Check(ReadKeyboardDirection() == Vector2.zero, "dead zone");
            TrackTouch(7, StickCenter + Vector2.right * 40f, TouchPhase.Moved);
            Check(Mathf.Abs(ReadKeyboardDirection().x - 0.5f) < 0.001f, "analog movement");
            Vector2 center = new Vector2(HudCenterX, UiH * 0.45f);
            void Pinch(float halfWidth, TouchPhase phase)
            {
                TrackTouch(9, center + Vector2.right * halfWidth, phase);
                TrackTouch(6, center - Vector2.right * halfWidth, phase);
                _touchZoom = _pinch.Resolve(_touchZoom);
            }
            Pinch(100f, TouchPhase.Began);
            Pinch(101f, TouchPhase.Moved);
            Check(_pinch.Active && _touchZoom == 1f, "pinch jitter");
            Pinch(150f, TouchPhase.Moved);
            Check(Mathf.Approximately(_touchZoom, 1.5f), "proportional pinch");
            TrackTouch(6, StickCenter, TouchPhase.Moved);
            TrackTouch(9, TouchButton(TouchAction.Dash).center, TouchPhase.Moved);
            _touchZoom = _pinch.Resolve(_touchZoom);
            Check(_touchZoom == 2f && _touchPressed == 0 && _stickFinger == 7
                && Mathf.Abs(ReadKeyboardDirection().x - 0.5f) < 0.001f, "pinch cap and input isolation");
            for (int i = 0; i < 90; i++) UpdateCamera(1f / 60f);
            float zoomedSize = _cam.orthographicSize;
            Pinch(50f, TouchPhase.Moved);
            Check(_touchZoom == 1f, "pinch floor");
            for (int i = 0; i < 90; i++) UpdateCamera(1f / 60f);
            Check(Mathf.Abs(_cam.orthographicSize / zoomedSize - 2f) < 0.03f, "camera responds to pinch");
            Pinch(50f, TouchPhase.Canceled);
            Check(!_pinch.Active, "pinch cancellation");
            Vector2 start = _playerPos;
            UpdatePlayerMovement(0.03f);
            Check(_playerPos.x > start.x, "player motion");
            TrackTouch(7, StickCenter + new Vector2(150f, -150f), TouchPhase.Moved);
            Vector2 diagonal = new Vector2(1f, 1f).normalized;
            Check(Vector2.Distance(ReadKeyboardDirection(), diagonal) < 0.001f, "diagonal clamp");
            TrackTouch(3, TouchButton(TouchAction.Dash).center, TouchPhase.Began);
            HandleShortcuts();
            Check(_dashTimer > 0f && Vector2.Distance(_dashDir, diagonal) < 0.001f, "simultaneous dash");
            _touchPressed = 0;
            TrackTouch(3, StickCenter, TouchPhase.Moved);
            TrackTouch(3, StickCenter, TouchPhase.Ended);
            Check(!TouchDown(TouchAction.Dash) && _stickFinger == 7, "finger isolation");
            TrackTouch(7, Vector2.zero, TouchPhase.Canceled);
            Check(!_stickFinger.HasValue && _touchMove == Vector2.zero, "cancellation");

            _dashTimer = 0f;
            _pulseCooldown = 0f;
            TriggerCharmPulse();
            Check(!IsCharmPulseUnlocked() && _pulseCooldown == 0f, "no charm even on legacy saves");
            var first = GameCatalog.SuperPowers[0];
            _state.equippedSuperPowerId = first.Id; // un ancien choix ne vaut pas achat
            var super = TouchButton(TouchAction.Super);
            Check(super.width > 0 && !super.Overlaps(TouchButton(TouchAction.Dash)), "super bounds");
            TrackTouch(5, super.center, TouchPhase.Began);
            HandleShortcuts();
            Check(TouchDown(TouchAction.Super) && ResolveEquippedSuperPower() == null
                && !IsAnySuperPowerActive() && _superPowerCooldownLeft == 0f, "locked super");
            ResetTouch();
            _toasts.Clear();
            _floatLabels.Clear();
            DismissActiveContextTip();
            _state.repGlamour = 56;
            _state.blood = first.Cost;
            BuySuperPower(first);
            Check(_toasts.Count == 0 && _floatLabels.Count == 0 && _contextTipActive == TutorialContextTipKind.None,
                "mobile purchase without popup");
            Check(IsSuperPowerEquipped(first.Id) && _state.blood == 0 && TouchButton(TouchAction.Cycle).width == 0, "first purchase");
            TrackTouch(5, super.center, TouchPhase.Began);
            HandleShortcuts();
            Check(IsAnySuperPowerActive(), "purchased super");
            ResetSuperPowersState();
            ResetTouch();
            var second = GameCatalog.SuperPowers[1];
            _state.blood = second.Cost;
            BuySuperPower(second);
            TrackTouch(5, TouchButton(TouchAction.Cycle).center, TouchPhase.Began);
            HandleShortcuts();
            Check(IsSuperPowerEquipped(second.Id), "cycle purchased powers");
            ResetTouch();
            TrackTouch(7, StickCenter + Vector2.right * 66f, TouchPhase.Began);
            Pinch(100f, TouchPhase.Began);
            TrackTouch(4, TouchButton(TouchAction.Book).center, TouchPhase.Began);
            Check(HandleDrawerMenuInput() && _drawerOpen && !ShowTouchControls(), "grimoire");
            PollTouch();
            Check(!_pinch.Active, "menu cancels pinch");
            CloseDrawerAndMerchant();
            TrackTouch(7, StickCenter, TouchPhase.Stationary);
            Check(!_stickFinger.HasValue && _touchPressed == 0, "no held input after closing");
            _drawerClosedThisFrame = false;
            TrackTouch(2, TouchButton(TouchAction.Pause).center, TouchPhase.Began);
            HandlePauseInput();
            Check(_paused && !ShowTouchControls(), "pause");
            _toasts.Clear();
            foreach (EnemyKind kind in new[] { EnemyKind.Hunter, EnemyKind.HunterElite, EnemyKind.Exorcist, EnemyKind.WerewolfAlpha })
            {
                SpawnEnemyAt(kind, WorldConfig.AltarPos, 60f, false, false);
                EnemyEntity enemy = _enemies[_enemies.Count - 1];
                Check(enemy.Kind == kind && enemy.AuraSr != null &&
                    enemy.AuraSr.sprite == PixelSpriteFactory.GetThreatSkullAuraSprite(), "enemy aura " + kind);
            }
            Check(_toasts.Count == 0, "mobile enemy spawn without popup");
            foreach (ProjectileKind kind in new[] { ProjectileKind.WoodenArrow, ProjectileKind.SilverBolt, ProjectileKind.HolyWaterJet })
            {
                SpawnTypedProjectile(kind, _playerPos, Vector2.up, 8f, 1f, 0.4f, false);
                var shot = _projectiles[_projectiles.Count - 1];
                Sprite initial = shot.Sr.sprite;
                Check(initial != null && shot.Vel == Vector2.up * 8f && shot.HitRadius == 0.4f
                    && shot.LifeLeft == 1f, "shot parameters " + kind);
                UpdateArrowVisual(shot, true);
                if (kind == ProjectileKind.HolyWaterJet)
                    Check(shot.Sr.sprite == initial, "water jet unchanged");
                else
                    Check(initial.texture.width == 300 && initial.texture.height == 120
                        && shot.Sr.sprite.rect.x == 240f, "unlit frozen arrow " + kind);
                UpdateArrowVisual(shot, false);
                Check(shot.Sr.sprite == initial, "thawed arrow " + kind);
            }
            ClearProjectiles();
            TestMobileCrowd();
            TestAscensionClearing();
        }
#else
        // Diagnostic sur demande via devicectl. Seul le pic du mix du jeu est journalise.
        private System.Collections.IEnumerator CheckDeviceAudio()
        {
            var buffer = new float[1024];
            var delay = new WaitForSecondsRealtime(0.5f);
            float peak = 0f;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                yield return delay;
                AudioListener.GetOutputData(buffer, 0);
                foreach (float sample in buffer) peak = Mathf.Max(peak, Mathf.Abs(sample));
                if (peak > 0.001f) break;
            }
            Debug.Log($"[CrimsonAudio] peak={peak:F6} enabled={_audio.SoundEnabled} master={_audio.MasterVolume:F2} paused={AudioListener.pause} Hz={AudioSettings.outputSampleRate}");
        }
#endif
    }
}
#endif
