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

        private void UpdateCamera(float dt)
        {
            if (_baseCamOrthoSize <= 0.1f && _cam != null)
                _baseCamOrthoSize = _cam.orthographicSize;

            if (_cam != null && _baseCamOrthoSize > 0.1f)
            {
                float spd = GetPlayerSpeed();
                float extraZoom = Mathf.Clamp((spd - 10f) / 10f, 0f, 1f) * 0.18f;
                float targetOrtho = _baseCamOrthoSize * (1f + extraZoom);
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, Mathf.Min(1f, dt * 3f));
            }

            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;

            float tx = Mathf.Clamp(_playerPos.x, halfW, WorldConfig.WorldW - halfW);
            float ty = Mathf.Clamp(_playerPos.y, halfH, WorldConfig.WorldH - halfH);

            Vector3 cur = _cam.transform.position;
            Vector3 next = Vector3.Lerp(cur, new Vector3(tx, ty, -10f), Mathf.Min(1f, dt * 8f));

            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                Vector2 off = UnityEngine.Random.insideUnitCircle * _shakeIntensity * (_shakeTimer / 0.35f);
                next.x += off.x;
                next.y += off.y;
            }

            _cam.transform.position = next;
        }

        private bool IsPointBlocked(float x, float y, float pad)
        {
            if (x < WorldConfig.BorderPad + pad || x > WorldConfig.WorldW - WorldConfig.BorderPad - pad ||
                y < WorldConfig.BorderPad + pad || y > WorldConfig.WorldH - WorldConfig.BorderPad - pad)
                return true;

            foreach (BuildingData b in GameCatalog.Buildings)
            {
                if (x > b.Bounds.xMin - pad && x < b.Bounds.xMax + pad &&
                    y > b.Bounds.yMin - pad && y < b.Bounds.yMax - 1.5f + pad)
                    return true;
            }

            Vector2 pt = new Vector2(x, y);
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

            foreach (CampusSceneryData.PropPlacement p in CampusSceneryData.Props)
            {
                if (p.BlocksMovement && Vector2.Distance(pt, p.Pos) < p.CollisionRadius + pad * 0.45f)
                    return true;
            }
            return false;
        }
    }
}
