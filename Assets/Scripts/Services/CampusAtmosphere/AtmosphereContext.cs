using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Shared state of the atmosphere services: containers, global timing/mood and renderer pools.
    /// </summary>
    internal sealed class AtmosphereContext
    {
        // Host transform (the controller's transform), used as fallback parent for the FX root.
        public Transform Host;

        // Containers
        private Transform _fxRoot;
        private Transform _ambientRoot;
        private Transform _transientRoot;
        public bool AmbientSeeded;

        // Global timing & mood state
        public float Time;
        public float BloodMoonBlend;

        private readonly Stack<SpriteRenderer> _transientPool = new Stack<SpriteRenderer>();
        private readonly Stack<SpriteRenderer> _ambientPool = new Stack<SpriteRenderer>();
        private Material _defaultSpriteMaterial;

        private void ResetMaterialToDefault(SpriteRenderer sr)
        {
            if (sr == null) return;
            if (_defaultSpriteMaterial == null)
                _defaultSpriteMaterial = sr.sharedMaterial;
            else if (sr.sharedMaterial != _defaultSpriteMaterial)
                sr.sharedMaterial = _defaultSpriteMaterial;
        }

        internal void EnsureContainers(Transform worldRoot = null)
        {
            if (_fxRoot == null)
            {
                GameObject rootGo = new GameObject("AtmosphereFX");
                rootGo.transform.SetParent(worldRoot != null ? worldRoot : Host, false);
                _fxRoot = rootGo.transform;

                GameObject ambGo = new GameObject("Ambient");
                ambGo.transform.SetParent(_fxRoot, false);
                _ambientRoot = ambGo.transform;

                GameObject trGo = new GameObject("TransientFX");
                trGo.transform.SetParent(_fxRoot, false);
                _transientRoot = trGo.transform;
            }
            else if (worldRoot != null && _fxRoot.parent != worldRoot)
            {
                _fxRoot.SetParent(worldRoot, false);
            }
        }

        internal void DetachFromWorld()
        {
            if (_fxRoot != null && Host != null && _fxRoot.parent != Host)
                _fxRoot.SetParent(Host, false);
        }

        internal SpriteRenderer CreateAmbientRenderer(string objName, Sprite sprite, int sortingOrder)
        {
            EnsureContainers();
            GameObject go = new GameObject(objName);
            go.transform.SetParent(_ambientRoot, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        internal SpriteRenderer AcquireAmbientRenderer(string objName, Sprite sprite, int sortingOrder)
        {
            EnsureContainers();
            SpriteRenderer sr = null;
            while (_ambientPool.Count > 0 && sr == null)
            {
                sr = _ambientPool.Pop();
            }

            if (sr == null)
            {
                sr = CreateAmbientRenderer(objName, sprite, sortingOrder);
                ResetMaterialToDefault(sr);
                return sr;
            }

            sr.gameObject.SetActive(true);
            sr.enabled = true;
            ResetMaterialToDefault(sr);
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.flipX = false;
            sr.flipY = false;
            sr.color = Color.white;
            sr.transform.localRotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one;
            return sr;
        }

        internal void ReleaseAmbientRenderer(SpriteRenderer sr)
        {
            if (sr == null) return;
            if (_ambientPool.Count < AtmosphereLimits.MaxSakuraPetals + AtmosphereLimits.MaxBrazierEmbers)
            {
                sr.sprite = null;
                sr.gameObject.SetActive(false);
                _ambientPool.Push(sr);
            }
            else
            {
                UnityEngine.Object.Destroy(sr.gameObject);
            }
        }

        internal SpriteRenderer AcquireTransientRenderer(string objName, Sprite sprite, int sortingOrder)
        {
            EnsureContainers();
            SpriteRenderer sr = null;
            while (_transientPool.Count > 0 && sr == null)
            {
                sr = _transientPool.Pop();
            }

            if (sr == null)
            {
                GameObject go = new GameObject(objName);
                go.transform.SetParent(_transientRoot, false);
                sr = go.AddComponent<SpriteRenderer>();
            }
            else
            {
                sr.gameObject.SetActive(true);
            }

            sr.enabled = true;
            ResetMaterialToDefault(sr);
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.flipX = false;
            sr.flipY = false;
            sr.color = Color.white;
            sr.transform.localRotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one;
            return sr;
        }

        internal void ReleaseTransientRenderer(SpriteRenderer sr)
        {
            if (sr == null) return;
            if (_transientPool.Count < AtmosphereLimits.MaxPoolSize)
            {
                sr.sprite = null;
                sr.gameObject.SetActive(false);
                _transientPool.Push(sr);
            }
            else
            {
                UnityEngine.Object.Destroy(sr.gameObject);
            }
        }
    }
}
