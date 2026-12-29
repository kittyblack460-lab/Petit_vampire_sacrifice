using System.Collections;
using System.IO;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Le vampire en diagonale : tools/fx_capture.sh biais
        private IEnumerator FxCaseBiais(string outDir)
        {
            Time.captureFramerate = 60;
            _fxCapeTrack.Length = 0;
            _usingGamepad = true;
            Vector2 cour = WorldConfig.AltarPos + new Vector2(0f, -6.5f);
            string[] names = { "bas_droite", "bas_gauche", "haut_droite", "haut_gauche" };
            Vector2[] dirs = { new Vector2(1f, -1f), new Vector2(-1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };

            FxCapeStage(cour);
            yield return FxWait(300);
            for (int d = 0; d < 4; d++)
            {
                Vector2 dir = dirs[d].normalized;
                string run = "course_" + names[d];
                yield return FxCapeRest(cour - dir * 2f, 0);
                // Arret, course, puis une touche relachee avant l'autre : il doit s'arreter en biais
                yield return FxFilm(outDir, run, 90, f =>
                {
                    FxCapeQuiet();
                    Vector2 go = f < 50 ? dir : new Vector2(dir.x, 0f).normalized;
                    _pointerTarget = f >= 8 && f < 53 ? _playerPos + go * 3f : (Vector2?)null;
                    FxBiaisLog(run, f);
                }, 2);
                string dash = "dash_" + names[d];
                yield return FxCapeRest(cour - dir * 3f, 0);
                yield return FxFilm(outDir, dash, 72, f =>
                {
                    FxCapeQuiet();
                    bool keep = d % 2 == 0;
                    _pointerTarget = f < 6 || (keep && f < 56) ? _playerPos + dir * 3f : (Vector2?)null;
                    if (f == 6) FxCapeDash(dir);
                    FxBiaisLog(dash, f);
                }, 2);
            }

            // Un tour complet, comme un joystick tourne a la main
            yield return FxCapeRest(cour + new Vector2(0f, 1.6f), 0);
            yield return FxFilm(outDir, "tour", 144, f =>
            {
                FxCapeQuiet();
                float a = f / 144f * Mathf.PI * 2f;
                _pointerTarget = _playerPos + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * 3f;
                FxBiaisLog("tour", f);
            }, 2);
            File.WriteAllText(Path.Combine(outDir, "vues.txt"), _fxCapeTrack.ToString());
        }

        private void FxBiaisLog(string film, int f)
        {
            _fxCapeTrack.Append(film).Append(' ').Append(f).Append(" dir ").Append(_playerDir).Append(" vue ").Append(VampireViewDir)
                .Append(' ').Append(_playerMoving ? "bouge" : "arret").Append(' ').Append(_playerSr.sprite != null ? _playerSr.sprite.rect.size.ToString() : "vide").Append('\n');
        }
    }
}
