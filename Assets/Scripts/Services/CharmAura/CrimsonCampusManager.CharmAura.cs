using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private CharmAuraRing _charmAuraRing;

        /// <summary>
        /// Anneau de ronces de l'aura. A appeler une fois la couleur du voile (_auraSr) reglee.
        /// Le rayon dessine est exactement GetCharmAuraRadius(), sans pulsation.
        /// </summary>
        private void StepCharmAuraRing(float dt)
        {
            if (_auraSr == null) return;
            if (_charmAuraRing == null)
            {
                _charmAuraRing = _auraSr.gameObject.AddComponent<CharmAuraRing>();
                _charmAuraRing.Bind(_auraSr);
            }
            float power01 = CrimsonBalance.CalcCharmPowerProgress01(_state);
            bool silver = HasCustomAuraColor();
            _charmAuraRing.Step(dt, GetCharmAuraRadius(), power01, silver);
        }

        /// <summary>Reaction de l'anneau quand une fille est charmee.</summary>
        private void BloomCharmAura(Vector2 girlPos)
        {
            if (_charmAuraRing == null) return;
            _charmAuraRing.BloomToward(girlPos);
        }

        // Une teinte choisie dans l'armoire se pose sur des ronces argentees, sinon elle vire au sombre.
        private bool HasCustomAuraColor()
        {
            string auraId = _state != null ? _state.wardrobeAuraColorId : null;
            if (string.IsNullOrEmpty(auraId) || auraId == WardrobeCatalog.DefaultAuraColorId) return false;
            WardrobeAuraColorDef def = WardrobeCatalog.FindAuraColor(auraId);
            return def != null
                && def.Id != WardrobeCatalog.DefaultAuraColorId
                && WardrobeCatalog.IsAuraColorUnlocked(_state, def);
        }
    }
}
