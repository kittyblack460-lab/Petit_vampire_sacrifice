using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Ombres portees de la map v2 : une image douce partagee, posee au pied et etiree vers le bas a gauche
    /// (la lune est en haut a droite). Images Blender World/V2/ombre_longue (objets etroits) et ombre_ronde
    /// (objets larges : batiments, portail) ; halo existant teinte en attendant.
    /// Visibles seulement quand la couche de lumiere v2 est active, et des le niveau d'effets Reduit.
    /// </summary>
    public static class CampusGroundShadows
    {
        /// <summary>Au-dessus des sols, halos et autel (-10000..-9972), sous les zones de danger (-9970 et plus).</summary>
        private const int ShadowSortingOrder = -9971;
        /// <summary>Leger recul : a ordre egal, l'ombre passe sous le reste.</summary>
        private const float ShadowDepth = 0.02f;
        private const float BaseAlpha = 0.88f;
        /// <summary>Etirement de l'ombre au sol, vue legerement plongeante.</summary>
        private const float DirX = 0.85f;
        private const float DirY = 0.50f;
        /// <summary>Ombres longues : l'image s'efface vite vers la pointe, on l'etire pour garder une vraie longueur.</summary>
        private const float LengthScale = 1.35f;
        /// <summary>Ombre ronde des batiments : plus large, donc plus legere.</summary>
        private const float RoundAlpha = 0.70f;
        /// <summary>Part de sa case reellement couverte par l'image Blender.</summary>
        private const float ArtFill = 0.75f;
        /// <summary>Largeur / longueur au-dela de laquelle l'objet prend l'ombre ronde etalee.</summary>
        private const float WideRatio = 1.5f;
        private const string ShadowName = "CampusGroundShadow";

        private static readonly Color ShadowTint = new Color(0.035f, 0.020f, 0.095f, 1f);
        private static readonly List<SpriteRenderer> Active = new List<SpriteRenderer>(128);
        private static int _pruneAt = 128;
        private static bool _hidden = true;

        /// <summary>
        /// Ajoute (ou met a jour) l'ombre d'un objet dont la position est au pied.
        /// width = largeur au sol, length = longueur de l'ombre, en unites du monde.
        /// </summary>
        public static SpriteRenderer Attach(Transform owner, float width, float length, float alpha = 1f)
        {
            if (owner == null) return null;

            SpriteRenderer sr = null;
            Transform tr = owner.Find(ShadowName);
            if (tr != null) sr = tr.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                GameObject go = new GameObject(ShadowName);
                go.layer = owner.gameObject.layer;
                tr = go.transform;
                tr.SetParent(owner, false);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = ShadowSortingOrder;
                Track(sr);
            }

            width = Mathf.Max(0.05f, width);
            length = Mathf.Max(0.05f, length);
            bool wide = width > length * WideRatio;
            if (!wide) length *= LengthScale;
            Sprite art = EnvArtV2.Get(wide ? "ombre_ronde" : "ombre_longue");
            bool hasArt = art != null;
            sr.sprite = hasArt ? art : VfxSpriteAtlas.GetSoftGlowSprite("campus_ground_shadow", Color.white, 64);
            sr.color = new Color(ShadowTint.r, ShadowTint.g, ShadowTint.b, Mathf.Clamp01((wide ? RoundAlpha : BaseAlpha) * alpha));
            sr.forceRenderingOff = _hidden;

            Place(tr, owner, sr.sprite, width, length, hasArt && !wide);
            return sr;
        }

        /// <summary>Appele par CampusAtmosphereController : ne parcourt les ombres que si l'etat change.</summary>
        internal static void SyncVisibility(bool layerActive)
        {
            bool hidden = !layerActive || CrimsonVfxSettings.VfxLevel <= CrimsonVfxSettings.LevelOff;
            if (hidden == _hidden) return;
            _hidden = hidden;
            Prune();
            for (int i = 0; i < Active.Count; i++)
                Active[i].forceRenderingOff = hidden;
        }

        private static void Place(Transform tr, Transform owner, Sprite sprite, float width, float length, bool pivotAtFoot)
        {
            // Rectangle couvert au sol : l'empreinte du pied, prolongee dans la direction de l'ombre
            float spanX = (width + length * DirX) / ArtFill;
            float spanY = (Mathf.Min(width * 0.35f, 0.9f) + length * DirY) / ArtFill;

            Vector3 foot = owner.position;
            foot.z += ShadowDepth;
            if (!pivotAtFoot)
            {
                // Image centree : decale pour que le pied reste dans son bord haut droit
                foot.x -= length * DirX * 0.5f;
                foot.y -= length * DirY * 0.5f;
            }
            tr.position = foot;
            tr.rotation = Quaternion.identity;

            Vector3 parentScale = owner.lossyScale;
            Vector3 size = sprite != null ? sprite.bounds.size : Vector3.one;
            tr.localScale = new Vector3(
                spanX / Mathf.Max(0.01f, size.x) / SafeScale(parentScale.x),
                spanY / Mathf.Max(0.01f, size.y) / SafeScale(parentScale.y),
                1f);
        }

        // Signe conserve : un proprietaire retourne (echelle negative) garde son ombre a gauche
        private static float SafeScale(float s)
        {
            return Mathf.Abs(s) < 0.01f ? 1f : s;
        }

        private static void Track(SpriteRenderer sr)
        {
            if (Active.Count >= _pruneAt)
            {
                Prune();
                _pruneAt = Mathf.Max(128, Active.Count * 2);
            }
            Active.Add(sr);
        }

        private static void Prune()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                if (Active[i] != null) continue;
                int last = Active.Count - 1;
                Active[i] = Active[last];
                Active.RemoveAt(last);
            }
        }
    }
}
