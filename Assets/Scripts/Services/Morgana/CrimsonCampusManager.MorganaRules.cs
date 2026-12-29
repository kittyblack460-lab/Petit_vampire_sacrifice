using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // REGLES DU DUEL DE MORGANA : boucle simple, un seul but a la fois
        // 1) ORBES (debut d'acte seulement) -> 2) CHARMER -> 3) FRAPPER A L'AUTEL
        // -> 4) MORGANA ETOURDIE 2.5 s (arene videe) -> retour en 2, ou acte suivant
        //
        // Une touche = la mort, donc :
        // - toute attaque est annoncee au moins MorganaMinWarnSec avant de tuer
        // - jamais plus de deux sortes de danger a la fois, jamais rayons + lances
        // - l'onde de changement d'acte repousse et ne tue pas
        // - l'onde de choc mortelle laisse deux passages, car le Bat Dash peut etre verrouille
        // =====================================================================
        private const float MorganaMinWarnSec = 1.15f;
        private const float MorganaStrikeStunSec = 2.50f;
        private const float MorganaOrbMinRadius = 7.0f;
        private const float MorganaOrbMaxRadius = 9.5f;
        private const float MorganaTeleportMinRadius = 6.4f;
        private const float MorganaTeleportMaxRadius = 9.5f;
        private const float MorganaLanceSecondWaveSec = 1.10f;
        private const float MorganaShockwaveGapHalfDeg = 26f;
        private const float MorganaFirstAttackDelaySec = 4.2f;

        // Cristaux a briser par acte. Un gros cortege en brise deux, sans jamais sauter un acte.
        private static readonly int[] MorganaActCrystalsNormal = { 1, 2, 2 };
        private static readonly int[] MorganaActCrystalsNgPlus = { 2, 3, 4 };

        private float _morganaStrikeStunLeft;      // etourdissement du a une frappe (et non a une contre-eclipse)
        private Vector2 _morganaKnockVel;          // recul doux du joueur par l'onde de changement d'acte

        [Flags]
        private enum MorganaDanger
        {
            None = 0,
            Orbs = 1,
            Curse = 2,
            Beams = 4,
            Lances = 8,
            Comets = 16,
            Shockwave = 32
        }

        private int GetMorganaActCrystals(int act)
        {
            int[] table = _morganaIsNgPlusDuel ? MorganaActCrystalsNgPlus : MorganaActCrystalsNormal;
            return table[Mathf.Clamp(act, 1, 3) - 1];
        }

        private int GetMorganaTotalCrystals()
        {
            return GetMorganaActCrystals(1) + GetMorganaActCrystals(2) + GetMorganaActCrystals(3);
        }

        // Cristaux restants a la fin de l'acte
        private int GetMorganaActFloor(int act)
        {
            int floor = 0;
            for (int a = act + 1; a <= 3; a++) floor += GetMorganaActCrystals(a);
            return floor;
        }

        private MorganaDanger GetActiveMorganaDangers()
        {
            MorganaDanger d = MorganaDanger.None;
            for (int i = 0; i < _morganaOrbs.Count; i++)
                d |= _morganaOrbs[i].IsLance ? MorganaDanger.Lances : MorganaDanger.Orbs;
            for (int i = 0; i < _morganaCurseCircles.Count; i++)
                d |= _morganaCurseCircles[i].IsComet ? MorganaDanger.Comets : MorganaDanger.Curse;
            if (_morganaMirages.Count > 0) d |= MorganaDanger.Orbs;
            if (_morganaEclipseBeams.Count > 0) d |= MorganaDanger.Beams;
            if (_morganaLanceSecondWaveLeft > 0f) d |= MorganaDanger.Lances;
            if (_morganaCometBurstRemaining > 0) d |= MorganaDanger.Comets;
            for (int i = 0; i < _morganaShockwaves.Count; i++)
                if (!_morganaShockwaves[i].Harmless) d |= MorganaDanger.Shockwave;
            switch (_morganaPreShootKind)
            {
                case MorganaPreShootKind.OrbFan: d |= MorganaDanger.Orbs; break;
                case MorganaPreShootKind.CurseWave: d |= MorganaDanger.Curse; break;
                case MorganaPreShootKind.EclipseBeams: d |= MorganaDanger.Beams; break;
                case MorganaPreShootKind.LanceStorm: d |= MorganaDanger.Lances; break;
                case MorganaPreShootKind.Shockwave: d |= MorganaDanger.Shockwave; break;
            }
            return d;
        }

        private bool CanAddMorganaDanger(MorganaDanger kind)
        {
            MorganaDanger next = GetActiveMorganaDangers() | kind;
            const MorganaDanger beamsAndLances = MorganaDanger.Beams | MorganaDanger.Lances;
            if ((next & beamsAndLances) == beamsAndLances) return false;
            int bits = (int)next, count = 0;
            while (bits != 0) { count += bits & 1; bits >>= 1; }
            return count <= 2;
        }

        // Morgana reste sur place tant qu'une attaque part d'elle : le danger dessine au sol ne bouge pas
        private bool IsMorganaRooted()
        {
            return IsMorganaPreShooting() || _morganaLanceSecondWaveLeft > 0f || _morganaEclipseBeams.Count > 0;
        }

        // Pendant le rituel a l'Autel, Morgana est tenue : la frappe reussie ne peut plus tuer le joueur
        private bool IsMorganaHeldByRitual()
        {
            for (int i = 0; i < _ritualFx.Count; i++)
            {
                RitualSigilFx fx = _ritualFx[i];
                if (fx.AtAltar && !fx.ClimaxDone && fx.SacrificedCount + _morganaCounterStacks * 4 >= GetMorganaMinRitualFollowers())
                    return true;
            }
            return false;
        }

        private void HoldMorganaDuringRitual()
        {
            if (_morganaOrbs.Count + _morganaCurseCircles.Count + _morganaEclipseBeams.Count + _morganaMirages.Count + _morganaShockwaves.Count > 0
                || IsMorganaPreShooting() || _morganaTeleportTelegraphLeft > 0f || _morganaLanceSecondWaveLeft > 0f || _morganaCometBurstRemaining > 0)
                ClearMorganaDuelHazards();
        }

        private void BeginMorganaStrikeStun()
        {
            _morganaStrikeStunLeft = MorganaStrikeStunSec;
            _morganaStunTimer = Mathf.Max(_morganaStunTimer, MorganaStrikeStunSec);
            // Rien ne part a l'instant du reveil
            ResetMorganaPatternCooldownsForPhase(_morganaDuelPhase);
        }

        private void PushPlayerFromMorganaWave(Vector2 center)
        {
            Vector2 away = _playerPos - center;
            _morganaKnockVel = (away.sqrMagnitude > 0.04f ? away.normalized : Vector2.down) * 11f;
            _audio?.PlayAt("boss_hit", _playerPos, 0.7f);
        }

        private void UpdateMorganaKnockback(float dt)
        {
            if (_morganaKnockVel.sqrMagnitude < 0.09f) { _morganaKnockVel = Vector2.zero; return; }
            Vector2 next = _playerPos + _morganaKnockVel * dt;
            if (!IsPointBlocked(next.x, next.y, 0.55f))
            {
                _playerPos = next;
                ClampPlayerInsideMorganaArena();
                if (_playerGo != null) _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            }
            _morganaKnockVel *= Mathf.Exp(-dt * 5.5f);
        }

        // Un passage s'ouvre toujours a cote du joueur, l'autre a l'oppose
        private float PickMorganaShockwaveGapAngle(Vector2 center)
        {
            Vector2 to = _playerPos - center;
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            return Mathf.Atan2(to.y, to.x) + side * UnityEngine.Random.Range(30f, 48f) * Mathf.Deg2Rad;
        }

        private static bool IsInMorganaShockwaveGap(Vector2 rel, float gapAngleRad)
        {
            float deg = Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg;
            float a = Mathf.Abs(Mathf.DeltaAngle(deg, gapAngleRad * Mathf.Rad2Deg));
            return a <= MorganaShockwaveGapHalfDeg || a >= 180f - MorganaShockwaveGapHalfDeg;
        }

        // Chaque attaque dit comment l'eviter : la mort doit apprendre quelque chose
        private static string GetMorganaDeathReason(string source)
        {
            switch (source)
            {
                case "morgana_orb":
                    return CrimsonLoc.Pick6(
                        "Un orbe rouge de Morgana vous a touche ! Placez-vous entre deux couloirs rouges avant le tir.",
                        "Morgana's red orb hit you! Stand between two red lanes before she fires.",
                        "Un orbe rojo de Morgana te alcanzo! Ponte entre dos carriles rojos antes del disparo.",
                        "Morganas roter Orb hat dich getroffen! Stell dich zwischen zwei rote Bahnen, bevor sie schiesst.",
                        "Una sfera rossa di Morgana ti ha colpito! Mettiti tra due corsie rosse prima del tiro.",
                        "Um orbe vermelho de Morgana acertou-te! Fica entre dois corredores vermelhos antes do disparo.");
                case "morgana_lance":
                    return CrimsonLoc.Pick6(
                        "Une lance de Morgana vous a transperce ! Restez entre les couloirs rouges, puis changez de place pour la seconde vague.",
                        "Morgana's lance pierced you! Stand between the red lanes, then move for the second wave.",
                        "Una lanza de Morgana te atraveso! Ponte entre los carriles rojos y muevete para la segunda oleada.",
                        "Morganas Lanze hat dich durchbohrt! Steh zwischen den roten Bahnen und wechsle fuer die zweite Welle.",
                        "Una lancia di Morgana ti ha trafitto! Stai tra le corsie rosse, poi spostati per la seconda ondata.",
                        "Uma lanca de Morgana trespassou-te! Fica entre as faixas vermelhas e muda de lugar na segunda vaga.");
                case "morgana_curse":
                    return CrimsonLoc.Pick6(
                        "Un cercle maudit de Morgana vous a consume ! Sortez du disque rouge avant qu'il soit plein.",
                        "Morgana's curse circle consumed you! Step out of the red disc before it fills up.",
                        "Un circulo maldito de Morgana te consumio! Sal del disco rojo antes de que se llene.",
                        "Morganas Fluchkreis hat dich verzehrt! Verlasse die rote Scheibe, bevor sie voll ist.",
                        "Un cerchio maledetto di Morgana ti ha consumato! Esci dal disco rosso prima che si riempia.",
                        "Um circulo maldito de Morgana consumiu-te! Sai do disco vermelho antes de encher.");
                case "morgana_comet":
                    return CrimsonLoc.Pick6(
                        "Une comete de Morgana vous a ecrase ! Elle vise l'endroit ou vous etes : continuez de bouger.",
                        "Morgana's comet crushed you! It aims where you stand: keep moving.",
                        "Un cometa de Morgana te aplasto! Apunta a donde estas: sigue moviendote.",
                        "Morganas Komet hat dich zermalmt! Er zielt auf deinen Standort: bleib in Bewegung.",
                        "Una cometa di Morgana ti ha schiacciato! Mira dove ti trovi: continua a muoverti.",
                        "Um cometa de Morgana esmagou-te! Aponta para onde estas: continua a mexer-te.");
                case "morgana_beam":
                    return CrimsonLoc.Pick6(
                        "Un rayon de Morgana vous a brule ! Les rayons tournent : marchez dans le meme sens qu'eux.",
                        "Morgana's beam burned you! The beams rotate: walk the same way they turn.",
                        "Un rayo de Morgana te quemo! Los rayos giran: camina en su mismo sentido.",
                        "Morganas Strahl hat dich verbrannt! Die Strahlen drehen sich: geh in ihre Richtung.",
                        "Un raggio di Morgana ti ha bruciato! I raggi ruotano: cammina nel loro stesso verso.",
                        "Um raio de Morgana queimou-te! Os raios rodam: anda no mesmo sentido.");
                case "morgana_shockwave":
                    return CrimsonLoc.Pick6(
                        "L'onde de choc de Morgana vous a fauche ! Placez-vous dans une ouverture de l'anneau.",
                        "Morgana's shockwave cut you down! Stand in one of the openings of the ring.",
                        "La onda de choque de Morgana te barrio! Colocate en una abertura del anillo.",
                        "Morganas Druckwelle hat dich erfasst! Stell dich in eine Oeffnung des Rings.",
                        "L'onda d'urto di Morgana ti ha travolto! Mettiti in un'apertura dell'anello.",
                        "A onda de choque de Morgana varreu-te! Coloca-te numa abertura do anel.");
                default:
                    return null;
            }
        }
    }
}
