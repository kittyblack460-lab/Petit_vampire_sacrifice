using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void TriggerShake(float duration, float intensity)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        }

        private float _baseCamOrthoSize;
        private float _drawerCamBlend;

        private void UpdateCamera(float dt)
        {
            if (_cam == null) return;

            if (_baseCamOrthoSize <= 0.1f)
                _baseCamOrthoSize = _cam.orthographicSize;

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            float targetDrawer = _drawerOpen ? 1f : 0f;
            _drawerCamBlend = Mathf.Lerp(_drawerCamBlend, targetDrawer, Mathf.Min(1f, udt * 9.5f));
            if (Mathf.Abs(_drawerCamBlend - targetDrawer) < 0.002f)
                _drawerCamBlend = targetDrawer;

            float drawerEase = EaseOutCubic(_drawerCamBlend);
            bool drawerTransition = _drawerCamBlend > 0.001f || _drawerOpen;

            if (_baseCamOrthoSize > 0.1f)
            {
                float spd = GetPlayerSpeed();
                float extraZoom = Mathf.Clamp((spd - 10f) / 10f, 0f, 1f) * 0.18f;
                float drawerZoom = 1f + drawerEase * 0.12f;
                float ascZoom = GetAscensionCameraZoomFactor();
                float deathZoom = GetDeathCameraZoomFactor();
                float victoryZoom = GetVictoryCameraZoomFactor();
                float targetOrtho = _baseCamOrthoSize * (1f + extraZoom) * drawerZoom * ascZoom * deathZoom * victoryZoom;
                float orthoLerp = (drawerTransition || IsAscensionAnimActive() || _isDead || IsVictorySequenceActive()) ? Mathf.Min(1f, udt * 8.5f) : Mathf.Min(1f, dt * 3f);
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, orthoLerp);
            }

            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            float drawerFrac = Mathf.Clamp01((GetDrawerWidth() + 10f) / Mathf.Max(1f, UiW));
            float worldShiftX = halfW * drawerFrac * drawerEase;

            Vector2 focusPos = _isDead ? GetDeathCameraFocusPos(halfH) : GetTutorialCameraFocusPos(_playerPos);
            float maxTx = Mathf.Max(halfW, WorldConfig.WorldW - halfW + worldShiftX * 2f);
            float maxTy = Mathf.Max(halfH, WorldConfig.WorldH - halfH);
            float tx = Mathf.Clamp(focusPos.x + worldShiftX, halfW, maxTx);
            float ty = Mathf.Clamp(focusPos.y, halfH, maxTy);

            Vector3 cur = _cam.transform.position;
            float posLerp = (drawerTransition || _isDead)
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

            Vector2 victoryQuake = GetVictoryCameraQuakeOffset();
            if (victoryQuake.sqrMagnitude > 0.000001f)
            {
                next.x += victoryQuake.x;
                next.y += victoryQuake.y;
            }

            _cam.transform.position = next;
        }

        private bool IsPointBlocked(float x, float y, float pad)
        {
            if (x < WorldConfig.BorderPad + pad || x > WorldConfig.WorldW - WorldConfig.BorderPad - pad ||
                y < WorldConfig.BorderPad + pad || y > WorldConfig.WorldH - WorldConfig.BorderPad - pad)
                return true;

            MapVariantDefinition map = GetActiveMap();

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

            if (map.Props != null)
            {
                for (int i = 0; i < map.Props.Length; i++)
                {
                    CampusSceneryData.PropPlacement p = map.Props[i];
                    if (p != null && p.BlocksMovement && Vector2.Distance(pt, p.Pos) < p.CollisionRadius + pad * 0.45f)
                        return true;
                }
            }
            return false;
        }
    }
}
