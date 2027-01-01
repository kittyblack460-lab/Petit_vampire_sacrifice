using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void TriggerShake(float duration, float intensity)
        {
            if (!CrimsonVfxSettings.ScreenShakeEnabled) return;
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        }

        private float _baseCamOrthoSize;
        private float _appliedTouchZoom = 1f;
        private float _drawerCamBlend;
        private float _sacZoomTimer;
        private float _sacZoomDuration;
        private float _sacZoomFactor = 1f;

        private void TriggerSacrificeCameraZoomPunch(float targetFactor, float duration)
        {
            if (!CrimsonVfxSettings.ScreenShakeEnabled || duration <= 0f || targetFactor >= 0.999f) return;
            _sacZoomFactor = Mathf.Min(_sacZoomTimer > 0f ? _sacZoomFactor : 1f, Mathf.Clamp(targetFactor, 0.85f, 0.999f));
            _sacZoomDuration = Mathf.Max(_sacZoomTimer, duration);
            _sacZoomTimer = _sacZoomDuration;
        }

        private float GetSacrificeCameraZoomFactor(float udt)
        {
            if (_sacZoomTimer <= 0f || _sacZoomDuration <= 0.001f)
            {
                _sacZoomTimer = 0f;
                _sacZoomFactor = 1f;
                return 1f;
            }
            _sacZoomTimer = Mathf.Max(0f, _sacZoomTimer - udt);
            float t = 1f - (_sacZoomTimer / _sacZoomDuration);
            float weight;
            if (t < 0.22f)
            {
                float p = t / 0.22f;
                weight = p * (2f - p);
            }
            else
            {
                float r = (t - 0.22f) / 0.78f;
                float inv = 1f - r;
                weight = inv * inv * (1f + 0.35f * r);
            }
            if (_sacZoomTimer <= 0f)
            {
                _sacZoomFactor = 1f;
                return 1f;
            }
            return Mathf.Lerp(1f, _sacZoomFactor, Mathf.Clamp01(weight));
        }

        private void UpdateCamera(float dt)
        {
            if (_cam == null) return;

            if (_baseCamOrthoSize <= 0.1f)
                _baseCamOrthoSize = _cam.orthographicSize;

            if (UpdateTrailerCamera(dt)) return;
            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            float targetDrawer = _drawerOpen ? 1f : 0f;
            _drawerCamBlend = Mathf.Lerp(_drawerCamBlend, targetDrawer, Mathf.Min(1f, udt * 9.5f));
            if (Mathf.Abs(_drawerCamBlend - targetDrawer) < 0.002f)
                _drawerCamBlend = targetDrawer;

            float drawerEase = EaseOutCubic(_drawerCamBlend);
            bool drawerTransition = _drawerCamBlend > 0.001f || _drawerOpen;

            // Mode Camera Ultrawide : Cadre 16:9 (pillarbox) ou Etendu (Equilibre / Total)
            float screenAspect = Screen.width / Mathf.Max(1f, (float)Screen.height);
            if (CrimsonDisplayProfile.UltrawideCamera == UltrawideCameraMode.Framed16x9 && screenAspect > (16f / 9f) + 0.02f)
            {
                float targetFrac = (16f / 9f) / screenAspect;
                Rect targetRect = new Rect((1f - targetFrac) * 0.5f, 0f, targetFrac, 1f);
                if (Mathf.Abs(_cam.rect.x - targetRect.x) > 0.0005f || Mathf.Abs(_cam.rect.width - targetRect.width) > 0.0005f)
                    _cam.rect = targetRect;
            }
            else if (_cam.rect.x != 0f || _cam.rect.y != 0f || _cam.rect.width != 1f || _cam.rect.height != 1f)
            {
                _cam.rect = new Rect(0f, 0f, 1f, 1f);
            }

            if (_baseCamOrthoSize > 0.1f)
            {
                float spd = GetPlayerSpeed();
                float extraZoom = Mathf.Clamp((spd - 10f) / 10f, 0f, 1f) * 0.18f;
                float drawerZoom = 1f + drawerEase * 0.12f;
                float ascZoom = GetAscensionCameraZoomFactor();
                float deathZoom = GetDeathCameraZoomFactor();
                float victoryZoom = GetVictoryCameraZoomFactor();
                float superZoom = GetSuperPowerCameraZoomFactor();
                float morganaZoom = GetMorganaCameraZoomFactor();
                float sacZoom = GetSacrificeCameraZoomFactor(udt);

                int fovLvl = CrimsonBalance.GetMetaLevel(_state, "meta_fov");
                if (_drawerOpen && _spiderPreviewId == "meta_fov" && fovLvl < CrimsonBalance.FovMaxLevel)
                    fovLvl++;
                float fovZoom = CrimsonBalance.CalcCameraFovMultForLevel(fovLvl);

                // En mode Etendu Equilibre, compense legerement le zoom vertical sur 21:9 -> 32:9
                // pour preserver la lisibilite des sprites et limiter la vue hors clotures
                float uwZoomFactor = 1f;
                if (CrimsonDisplayProfile.UltrawideCamera == UltrawideCameraMode.Balanced && _cam.aspect > 2.15f)
                {
                    float uwT = Mathf.Clamp01((_cam.aspect - 2.15f) / 1.40f);
                    uwZoomFactor = Mathf.Lerp(1f, 0.86f, uwT);
                }

                float targetOrtho = _baseCamOrthoSize * uwZoomFactor * fovZoom * (1f + extraZoom) * drawerZoom * ascZoom * deathZoom * victoryZoom * superZoom * morganaZoom * sacZoom;
                float orthoLerp;
                if (Mathf.Abs(sacZoom - 1f) > 0.002f)
                    orthoLerp = Mathf.Min(1f, udt * 10f);
                else if (drawerTransition || IsAscensionAnimActive() || _isDead || IsVictorySequenceActive())
                    orthoLerp = Mathf.Min(1f, udt * 8.5f);
                else if (IsSlowMoSuperActive() || Mathf.Abs(superZoom - 1f) > 0.002f || IsMorganaDuelActive())
                    orthoLerp = Mathf.Min(1f, udt * 6.5f);
                else
                    orthoLerp = Mathf.Min(1f, dt * 3f);
                float currentOrtho = _cam.orthographicSize;
                if (_touchMode)
                {
                    // Retirer d'abord le grossissement precedent. Le cadrage du jeu
                    // garde ainsi ses transitions, meme pendant un pouvoir au ralenti.
                    currentOrtho *= _appliedTouchZoom;
                    bool cinematic = _isDead || IsVictorySequenceActive() || IsAscensionAnimActive()
                        || IsMorganaIntroLocked() || IsMorganaOpeningVisitBlocking();
                    float zoom = cinematic ? 1f : _touchZoom;
                    if (Mathf.Abs(zoom - _appliedTouchZoom) < 0.001f)
                        _appliedTouchZoom = zoom;
                    else
                        _appliedTouchZoom = Mathf.Lerp(_appliedTouchZoom, zoom, 1f - Mathf.Exp(-20f * udt));
                }
                _cam.orthographicSize = Mathf.Lerp(currentOrtho, targetOrtho, orthoLerp) / _appliedTouchZoom;
            }

            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            float drawerFrac = Mathf.Clamp01((GetDrawerWidth() + 10f) / Mathf.Max(1f, UiW));
            float worldShiftX = halfW * drawerFrac * drawerEase;

            Vector2 focusPos = _isDead
                ? GetDeathCameraFocusPos(halfH)
                : (IsVictorySequenceActive() && _victoryStage.IsActive
                    ? _victoryStage.FocusWorldPos
                    : GetMorganaCameraFocusPos(GetTutorialCameraFocusPos(_playerPos)));
            float tx;
            if (halfW * 2f >= WorldConfig.WorldW)
            {
                tx = WorldConfig.WorldW * 0.5f + worldShiftX * 0.5f;
            }
            else
            {
                float maxTx = Mathf.Max(halfW, WorldConfig.WorldW - halfW + worldShiftX * 2f);
                tx = Mathf.Clamp(focusPos.x + worldShiftX, halfW, maxTx);
            }

            float ty;
            if (halfH * 2f >= WorldConfig.WorldH)
            {
                ty = WorldConfig.WorldH * 0.5f;
            }
            else
            {
                float maxTy = Mathf.Max(halfH, WorldConfig.WorldH - halfH);
                ty = Mathf.Clamp(focusPos.y, halfH, maxTy);
            }

            Vector3 cur = _cam.transform.position;
            float posLerp = (drawerTransition || _isDead || IsMorganaIntroLocked())
                ? Mathf.Min(1f, Mathf.Max(dt * 8f, udt * 11f))
                : Mathf.Min(1f, dt * 8f);
            Vector3 next = Vector3.Lerp(cur, new Vector3(tx, ty, -10f), posLerp);

            if (_shakeTimer > 0f)
            {
                float shakeDt = _isDead ? udt : dt;
                _shakeTimer = Mathf.Max(0f, _shakeTimer - shakeDt);
                Vector2 off = UnityEngine.Random.insideUnitCircle * _shakeIntensity * (_shakeTimer / 0.35f);
                next.x += off.x;
                next.y += off.y;
            }

            Vector2 victoryQuake = CrimsonVfxSettings.ScreenShakeEnabled ? GetVictoryCameraQuakeOffset() : Vector2.zero;
            if (victoryQuake.sqrMagnitude > 0.000001f)
            {
                next.x += victoryQuake.x;
                next.y += victoryQuake.y;
            }

            _cam.transform.position = next;
        }

        private CampusCollisionGrid _mobileCollisionGrid;

        private bool IsPointBlocked(float x, float y, float pad)
        {
            if (x < WorldConfig.BorderPad + pad || x > WorldConfig.WorldW - WorldConfig.BorderPad - pad ||
                y < WorldConfig.BorderPad + pad || y > WorldConfig.WorldH - WorldConfig.BorderPad - pad)
                return true;

            MapVariantDefinition map = GetActiveMap();
            if (_touchMode && pad >= 0f && pad <= CampusCollisionGrid.MaxPad && x >= 0f && y >= 0f)
            {
                // Les deux campus classiques ont le meme Id mais des obstacles differents.
                if (_mobileCollisionGrid == null || _mobileCollisionGrid.Map != map)
                    _mobileCollisionGrid = new CampusCollisionGrid(map);
                return _mobileCollisionGrid.IsBlocked(x, y, pad);
            }

            if (map.Buildings != null)
            {
                for (int i = 0; i < map.Buildings.Length; i++)
                {
                    BuildingData b = map.Buildings[i];
                    if (b == null) continue;
                    if (x > b.Bounds.xMin - pad && x < b.Bounds.xMax + pad &&
                        y > b.Bounds.yMin - pad && y < b.Bounds.yMax - 1.5f + pad)
                        return true;
                }
            }

            if (map.RectObstacles != null)
            {
                for (int i = 0; i < map.RectObstacles.Length; i++)
                {
                    MapObstacleRect obs = map.RectObstacles[i];
                    if (obs == null || !obs.BlocksMovement) continue;
                    float topTrim = obs.VisualKind == "pond" ? 0.15f : 0.45f;
                    if (x > obs.Bounds.xMin - pad * 0.75f && x < obs.Bounds.xMax + pad * 0.75f &&
                        y > obs.Bounds.yMin - pad * 0.75f && y < obs.Bounds.yMax - topTrim + pad * 0.75f)
                        return true;
                }
            }

            Vector2 pt = new Vector2(x, y);
            if (map.EnableTrees)
            {
                if (map.UseClassicCrossLayout)
                {
                    foreach (TreeData t in GameCatalog.Trees)
                    {
                        if (Vector2.Distance(pt, t.Position) < 0.65f + pad * 0.45f)
                            return true;
                    }
                    foreach (CampusSceneryData.ExtraTree et in CampusSceneryData.BorderTrees)
                    {
                        if (Vector2.Distance(pt, et.Pos) < 0.65f + pad * 0.45f)
                            return true;
                    }
                }
                else if (map.Trees != null)
                {
                    for (int i = 0; i < map.Trees.Length; i++)
                    {
                        CampusSceneryData.ExtraTree et = map.Trees[i];
                        if (et != null && Vector2.Distance(pt, et.Pos) < 0.65f + pad * 0.45f)
                            return true;
                    }
                }
            }

            if (map.LampRadius > 0f && map.Lamps != null)
            {
                for (int i = 0; i < map.Lamps.Length; i++)
                    if (Vector2.Distance(pt, map.Lamps[i]) < map.LampRadius + pad * 0.45f)
                        return true;
            }

            if (map.Props != null)
            {
                for (int i = 0; i < map.Props.Length; i++)
                {
                    CampusSceneryData.PropPlacement p = map.Props[i];
                    if (p != null && p.BlocksMovement && Vector2.Distance(pt, p.Pos + p.CollisionOffset) < p.CollisionRadius + pad * 0.45f)
                        return true;
                }
            }
            return false;
        }
    }
}
