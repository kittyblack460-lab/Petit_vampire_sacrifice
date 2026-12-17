using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void InitHudFxStyles()
        {
            _hudHoverBloodTex = PixelSpriteFactory.GetUiTexture("hud_hover_blood");
            if (_hudHoverBloodTex != null)
            {
                _hoverBloodStyle = new GUIStyle(GUI.skin.box);
                _hoverBloodStyle.normal.background = _hudHoverBloodTex;
                _hoverBloodStyle.border = new RectOffset(14, 14, 14, 14);
            }
        }

        private void ResetHudAnimationsOnRestart()
        {
            _hudIntroT = 0f;
            _deathAnimT = 0f;
            _hudCountersInit = false;
            _hudBloodDrops.Clear();
            _hudHoverT.Clear();
            _hudHoveredNow.Clear();
            _hudHoveredPrev.Clear();
            _hudBloodyHoverNow.Clear();
            ResetFirstAscensionHudState();
            ResetUpgradeIncentiveState();
        }

        private void NotifyHudSlotTriggered(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex > 1)
            {
                _slotSacRecoil = 1f;
                return;
            }

            Rect dock = GetBottomDockRect();
            float slotS = 64f;
            float gap = 16f;
            float startX = dock.x + (dock.width - (slotS * 2f + gap)) * 0.5f;
            float slotY = dock.y + 15f;
            Rect sr = new Rect(startX + (slotS + gap) * slotIndex, slotY, slotS, slotS);

            if (slotIndex == 0) _slotDashRecoil = 1f;
            else _slotPulseRecoil = 1f;

            SpawnHudBloodBurst(sr, 6);
        }

        private void UpdateHudAnimations(float dt)
        {
            float udt = Mathf.Min(0.06f, dt);

            // Clarte des notifications : 1 toast max, texte compact, masque pendant les bannieres majeures
            ToastService.EnforceClarity(_toasts, _missionBannerTimer > 0f || _sealBreakBannerTimer > 0f || _rankUpBannerTimer > 0f || _firstAscensionBannerTimer > 0f);
            UpdateRankHudAnimations(udt);
            UpdateFirstAscensionHudAnimations(udt);
            UpdateUpgradeIncentiveAnimation(udt);
            UpdateSpiderChartAnimation(udt);

            // Navigation clavier / manette dans la fenetre de confirmation (gauche/droite + Espace/Entree/A/B/Echap)
            _modalClosedThisFrame = _modalClosedFromGui;
            _modalClosedFromGui = false;
            if (_showConfirmModal)
            {
                if (_modalInputGuardTimer > 0f)
                    _modalInputGuardTimer = Mathf.Max(0f, _modalInputGuardTimer - udt);

                Vector2 padMove = CrimsonGamepad.MoveVector;
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q)
                    || PadDown(PadButton.DpadLeft) || (padMove.x < -0.55f && _modalFocusIdx != 0))
                {
                    if (_modalFocusIdx != 0) _audio?.Play("click");
                    _modalFocusIdx = 0;
                }
                else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)
                    || PadDown(PadButton.DpadRight) || (padMove.x > 0.55f && _modalFocusIdx != 1))
                {
                    if (_modalFocusIdx != 1) _audio?.Play("click");
                    _modalFocusIdx = 1;
                }

                if (_modalInputGuardTimer <= 0f && Time.frameCount > _modalOpenedFrame)
                {
                    if (Input.GetKeyDown(KeyCode.Escape) || PadDown(PadButton.B))
                    {
                        _showConfirmModal = false;
                        _modalClosedThisFrame = true;
                        _pointerTarget = null;
                        Action cancelCb = _modalCancelAction;
                        _modalAction = null;
                        _modalCancelAction = null;
                        cancelCb?.Invoke();
                    }
                    else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                        || Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A))
                    {
                        bool confirmed = _modalFocusIdx == 1;
                        _showConfirmModal = false;
                        _modalClosedThisFrame = true;
                        _pointerTarget = null;
                        Action cb = confirmed ? _modalAction : _modalCancelAction;
                        _modalAction = null;
                        _modalCancelAction = null;
                        cb?.Invoke();
                    }
                }
            }

            // Entree fluide du HUD
            _hudIntroT = Mathf.MoveTowards(_hudIntroT, 1f, udt * 2.1f);

            // Glissement fluide du tiroir Grimoire
            float targetDrawer = _drawerOpen ? 1f : 0f;
            _drawerAnimT = Mathf.Lerp(_drawerAnimT, targetDrawer, Mathf.Min(1f, udt * 11f));
            if (Mathf.Abs(_drawerAnimT - targetDrawer) < 0.002f) _drawerAnimT = targetDrawer;

            // Glissement de la banniere de menace active
            float targetThreat = _enemies.Count > 0 ? 1f : 0f;
            _threatAnimT = Mathf.Lerp(_threatAnimT, targetThreat, Mathf.Min(1f, udt * 10f));

            // Apparition progressive de l'ecran de mort
            float targetDeath = _isDead ? 1f : 0f;
            _deathAnimT = Mathf.Lerp(_deathAnimT, targetDeath, Mathf.Min(1f, udt * 4.5f));

            if (_state != null)
            {
                int girls = GetTotalGirls();
                int allure = GetAllure();
                if (!_hudCountersInit)
                {
                    _hudCountersInit = true;
                    _displayedBlood = _state.blood;
                    _lastObservedBlood = _state.blood;
                    _lastObservedGirls = girls;
                    _lastObservedAllure = allure;
                    _lastObservedRoses = _state.roses;
                }
                else
                {
                    // Compteur de sang qui defile fluidement
                    double diff = _state.blood - _displayedBlood;
                    if (System.Math.Abs(diff) < 0.8) _displayedBlood = _state.blood;
                    else _displayedBlood += diff * Mathf.Min(1f, udt * 9.5f);

                    if (_state.blood > _lastObservedBlood + 0.5)
                    {
                        _bloodPopT = 1f;
                        Rect topR = GetTopLeftHudRect();
                        SpawnHudBloodBurst(new Rect(topR.x + 12f, topR.y + 10f, 32f, 22f), 4);
                    }
                    else if (_state.blood < _lastObservedBlood - 0.5)
                    {
                        _bloodPopT = 0.65f;
                    }
                    if (girls != _lastObservedGirls) _girlsPopT = 1f;
                    if (allure != _lastObservedAllure) _allurePopT = 1f;
                    if (_state.roses != _lastObservedRoses) _rosesPopT = 1f;

                    _lastObservedBlood = _state.blood;
                    _lastObservedGirls = girls;
                    _lastObservedAllure = allure;
                    _lastObservedRoses = _state.roses;
                }

                // Jauge Lune de Sang lissee
                float targetMoon = _state.moonTimeLeft > 0f ? (_state.moonTimeLeft / 18f) : (_state.moonCharge / 100f);
                _displayedMoonFill = Mathf.Lerp(_displayedMoonFill, Mathf.Clamp01(targetMoon), Mathf.Min(1f, udt * 8f));
            }

            // Decroissance des pops & reculs
            _bloodPopT = Mathf.Max(0f, _bloodPopT - udt * 3.4f);
            _girlsPopT = Mathf.Max(0f, _girlsPopT - udt * 3.6f);
            _allurePopT = Mathf.Max(0f, _allurePopT - udt * 3.4f);
            _rosesPopT = Mathf.Max(0f, _rosesPopT - udt * 3.0f);

            _slotDashRecoil = Mathf.Max(0f, _slotDashRecoil - udt * 5.5f);
            _slotPulseRecoil = Mathf.Max(0f, _slotPulseRecoil - udt * 5.5f);
            _slotSacRecoil = Mathf.Max(0f, _slotSacRecoil - udt * 4.5f);
            _slotDashReadyFlash = Mathf.Max(0f, _slotDashReadyFlash - udt * 2.4f);
            _slotPulseReadyFlash = Mathf.Max(0f, _slotPulseReadyFlash - udt * 2.4f);

            // Flash lumineux quand une competence finit de recharger
            bool dashCooling = _dashCooldown > 0f;
            if (_wasDashCooling && !dashCooling) _slotDashReadyFlash = 1f;
            _wasDashCooling = dashCooling;

            bool pulseCooling = _pulseCooldown > 0f;
            if (_wasPulseCooling && !pulseCooling) _slotPulseReadyFlash = 1f;
            _wasPulseCooling = pulseCooling;

            // Progression fluide de tous les hoovers sanglants
            _hudHoverKeyBuf.Clear();
            foreach (string k in _hudHoverT.Keys) _hudHoverKeyBuf.Add(k);
            foreach (string k in _hudHoveredNow)
                if (!_hudHoverT.ContainsKey(k)) _hudHoverKeyBuf.Add(k);

            _hoverDripAccum += udt;
            bool emitPeriodicDrip = false;
            if (_hoverDripAccum >= 0.14f)
            {
                _hoverDripAccum = 0f;
                emitPeriodicDrip = true;
            }

            for (int i = 0; i < _hudHoverKeyBuf.Count; i++)
            {
                string id = _hudHoverKeyBuf[i];
                bool isHov = _hudHoveredNow.Contains(id);
                bool wasHov = _hudHoveredPrev.Contains(id);
                float cur = _hudHoverT.TryGetValue(id, out float v) ? v : 0f;
                float next = isHov
                    ? Mathf.MoveTowards(cur, 1f, udt * 9.5f)
                    : Mathf.MoveTowards(cur, 0f, udt * 5.5f);

                if (next <= 0.001f && !isHov)
                {
                    _hudHoverT.Remove(id);
                    _hudHoverRects.Remove(id);
                }
                else
                {
                    _hudHoverT[id] = next;
                }

                bool wantsBlood = _hudBloodyHoverNow.Contains(id);
                if (isHov && !wasHov && wantsBlood && _hudHoverRects.TryGetValue(id, out Rect enterR))
                {
                    SpawnHudBloodBurst(enterR, 5);
                }
                else if (isHov && wantsBlood && emitPeriodicDrip && next > 0.35f && _hudHoverRects.TryGetValue(id, out Rect dripR))
                {
                    if (UnityEngine.Random.value < 0.72f)
                        SpawnHudBloodDrip(dripR);
                }
            }

            _hudHoveredPrev.Clear();
            foreach (string k in _hudHoveredNow) _hudHoveredPrev.Add(k);
            _hudHoveredNow.Clear();
            _hudBloodyHoverNow.Clear();

            // Physique des gouttes de sang sur le HUD
            for (int i = _hudBloodDrops.Count - 1; i >= 0; i--)
            {
                HudBloodDrop d = _hudBloodDrops[i];
                d.Life -= udt;
                if (d.Life <= 0f)
                {
                    _hudBloodDrops.RemoveAt(i);
                    continue;
                }
                d.Vy += (d.IsDrip ? 145f : 260f) * udt;
                d.X += d.Vx * udt;
                d.Y += d.Vy * udt;
                _hudBloodDrops[i] = d;
            }
        }
    }
}
