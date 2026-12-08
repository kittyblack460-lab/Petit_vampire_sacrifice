using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Coordination des voiles/elements en espace monde des 3 Super Pouvoirs.
        // Implementations detaillees : CrimsonSuperPowers.Invis.cs / .SlowMo.cs / .Freeze.cs
        private void EnsureSuperWorldVeils()
        {
            if (_cam == null) return;
            EnsureInvisWorldVeils();
            EnsureSlowMoWorldVeils();
            EnsureFreezeWorldVeils();
        }

        private void HideSuperWorldVeils()
        {
            HideInvisWorldVeils();
            HideSlowMoWorldVeils();
            HideFreezeWorldVeils();
        }

        private void UpdateSuperWorldVeils()
        {
            bool invisOn = IsPlayerInvisible();
            bool slowOn = IsSlowMoSuperActive();
            bool freezeOn = IsFreezeSuperActive();
            if (!invisOn && !slowOn && !freezeOn)
            {
                HideSuperWorldVeils();
                return;
            }
            if (_cam == null) return;
            EnsureSuperWorldVeils();

            Vector3 camPos = _cam.transform.position;
            float camH = _cam.orthographicSize * 2.35f;
            float camW = camH * Mathf.Max(1.2f, _cam.aspect);
            float t = Time.unscaledTime;

            UpdateInvisWorldVeils(invisOn, camPos, camW, camH, t);
            UpdateSlowMoWorldVeils(slowOn, camPos, camW, camH, t);
            UpdateFreezeWorldVeils(freezeOn, camPos, camW, camH, t);
        }
    }
}
