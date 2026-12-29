using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static readonly string[] FxCapeViews = { "cote", "bas", "haut" };
        private static readonly Vector2[] FxCapeDirs = { Vector2.right, Vector2.down, Vector2.up };
        private readonly StringBuilder _fxCapeTrack = new StringBuilder(); // place du vampire a l'ecran, pour recadrer les GIF

        // Scenes filmees par : tools/fx_capture.sh cape. 60 images par seconde, vampire de pres (1 pixel de contour = 1 pixel d'ecran).
        private IEnumerator FxCaseCape(string outDir)
        {
            Time.captureFramerate = 60;
            _fxCapeTrack.Length = 0;
            _usingGamepad = true;
            Vector2 cour = WorldConfig.AltarPos + new Vector2(0f, -6.5f);

            FxCapeStage(cour);
            yield return FxWait(240); // le jeu prepare les contours pendant ce temps, comme en vrai
            for (int v = 0; v < 3; v++)
            {
                Vector2 dir = FxCapeDirs[v];
                yield return FxCapeRest(cour - dir * 2f, v);
                // 12 images d'arret, course, puis arret net
                yield return FxFilm(outDir, "depart_arret_" + FxCapeViews[v], 96, f =>
                {
                    FxCapeQuiet();
                    _pointerTarget = f >= 12 && f < 52 ? _playerPos + dir * 3f : (Vector2?)null;
                    FxCapeLog("depart_arret_" + FxCapeViews[v], f);
                }, 1);
            }
            for (int v = 0; v < 3; v++)
            {
                Vector2 dir = FxCapeDirs[v];
                for (int k = 0; k < 2; k++)
                {
                    bool keep = k == 1; // continue de courir a l'arrivee, ou s'arrete net
                    string name = (keep ? "dash_course_" : "dash_arret_") + FxCapeViews[v];
                    yield return FxCapeRest(cour - dir * (keep && v == 0 ? 6.5f : 4f), v); // plus a gauche : un lampadaire cachait la fin
                    yield return FxWait(20, f => { FxCapeQuiet(); _pointerTarget = _playerPos + dir * 3f; });
                    yield return FxFilm(outDir, name, 72, f =>
                    {
                        FxCapeQuiet();
                        _pointerTarget = f < 6 || (keep && f < 60) ? _playerPos + dir * 3f : (Vector2?)null;
                        if (f == 6) FxCapeDash(dir);
                        FxCapeLog(name, f);
                    }, 1);
                }
            }

            // Parcours : zigzags, demi-tours, diagonales, petits arrets, dash
            Vector2[] path =
            {
                new Vector2(1f, 0.55f), new Vector2(1f, -0.55f), new Vector2(1f, 0.55f), Vector2.zero, new Vector2(-1f, 0f), new Vector2(1f, 0f),
                new Vector2(-1f, 0f), new Vector2(0f, -1f), Vector2.zero, new Vector2(0f, 1f), new Vector2(-1f, 0.9f), new Vector2(0.9f, -1f), Vector2.zero,
                new Vector2(-1f, 0f), Vector2.zero
            };
            int[] frames = { 22, 22, 22, 5, 26, 14, 26, 24, 40, 24, 16, 16, 4, 44, 50 };
            int total = 0;
            foreach (int n in frames) total += n;
            yield return FxCapeRest(cour + new Vector2(-2.5f, 0f), 0);
            yield return FxFilm(outDir, "parcours", total, f =>
            {
                FxCapeQuiet();
                int i = 0, left = f;
                while (left >= frames[i]) left -= frames[i++];
                _pointerTarget = path[i] == Vector2.zero ? (Vector2?)null : _playerPos + path[i].normalized * 3f;
                if (i == 13 && left == 16) FxCapeDash(path[i]);
                FxCapeLog("parcours", f);
            }, 1);

            // Controle : les autres apparences et le Dash neon gardent leurs images, sans erreur
            for (int look = 0; look <= VampireLookArt.LookCount; look++)
            {
                bool neon = look == VampireLookArt.LookCount;
                string name = neon ? "controle_neon" : "controle_v" + look;
                VampireLookArt.Set(neon ? VampireAnimArt.Look : look, false);
                if (neon)
                {
                    _state.lifetimeBlood = 1e9; // le neon est a debloquer
                    _state.wardrobeDashStyleId = WardrobeCatalog.NeonDashStyleId;
                }
                yield return FxCapeRest(cour - Vector2.right * 3f, 0);
                yield return FxFilm(outDir, name, 60, f =>
                {
                    FxCapeQuiet();
                    _pointerTarget = f >= 3 && f < 40 ? _playerPos + Vector2.right * 3f : (Vector2?)null;
                    if (f == 15) FxCapeDash(Vector2.right);
                    if (f % 3 == 0) FxCapeLog(name, f / 3);
                }, 3);
            }
            VampireLookArt.Set(VampireAnimArt.Look, false);
            File.WriteAllText(Path.Combine(outDir, "place.txt"), _fxCapeTrack.ToString());
        }

        private void FxCapeStage(Vector2 pos)
        {
            FxStage(pos);
            _baseCamOrthoSize = _cam.orthographicSize = 3.2f;
        }

        private IEnumerator FxCapeRest(Vector2 pos, int view)
        {
            FxCapeStage(pos);
            _dashCharges = GetMaxDashCharges();
            _dashCooldown = 0f;
            _pointerTarget = null;
            _playerDir = view == 0 ? 3 : view - 1;
            _facingAngle = Mathf.Atan2(FxCapeDirs[view].y, FxCapeDirs[view].x);
            yield return FxWait(50, f => FxCapeQuiet());
        }

        private void FxCapeDash(Vector2 dir)
        {
            _usingGamepad = true;
            _facingAngle = Mathf.Atan2(dir.y, dir.x);
            TriggerBatDash();
        }

        private void FxCapeQuiet()
        {
            ClearEnemies();
            ClearList(_roamingGirls);
            _toasts.Clear();
        }

        private void FxCapeLog(string film, int f)
        {
            Vector3 p = _cam.WorldToScreenPoint(new Vector3(_playerPos.x, _playerPos.y, 0f));
            _fxCapeTrack.Append(film).Append(' ').Append(f).Append(' ').Append(Mathf.RoundToInt(p.x)).Append(' ').Append(Screen.height - Mathf.RoundToInt(p.y)).Append('\n');
        }
    }
}
