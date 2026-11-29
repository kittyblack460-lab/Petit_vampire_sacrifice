#!/usr/bin/env python3
"""
Analyze Crimson Campus run telemetry (run_history.jsonl) against a survival target.

Default log path on macOS:
  ~/Library/Application Support/CrimsonCampus/CrimsonCampus/run_history.jsonl

Usage:
  python3 tools/analyze_runs.py
  python3 tools/analyze_runs.py --last 5 --target-min 15
  python3 tools/analyze_runs.py /path/to/run_history.jsonl
"""

import argparse
import json
import os
import statistics
import sys
from collections import Counter
from pathlib import Path

DEFAULT_LOG_PATH = os.path.expanduser(
    "~/Library/Application Support/com.crimsoncampus.game/run_history.jsonl"
)


def fmt_time(sec: float) -> str:
    sec = max(0.0, float(sec))
    m = int(sec // 60)
    s = int(sec % 60)
    return f"{m:02d}:{s:02d}"


def load_runs(path: Path):
    if not path.exists():
        print(f"No telemetry file found at: {path}", file=sys.stderr)
        sys.exit(1)
    runs = []
    with path.open("r", encoding="utf-8-sig") as f:
        for idx, line in enumerate(f, 1):
            line = line.strip()
            if not line:
                continue
            try:
                runs.append(json.loads(line))
            except json.JSONDecodeError as ex:
                print(f"Warning: skipping malformed line {idx}: {ex}", file=sys.stderr)
    return runs


def main():
    parser = argparse.ArgumentParser(description="Analyze Crimson Campus run history.")
    parser.add_argument("path", nargs="?", default=DEFAULT_LOG_PATH, help="Path to run_history.jsonl")
    parser.add_argument("--last", type=int, default=0, help="Only analyze the last N runs (0 = all)")
    parser.add_argument("--target-min", type=float, default=15.0, help="Target average survival time in minutes")
    parser.add_argument("--detail", action="store_true", help="Print per-run enemies, menu sessions, purchases, and sacrifices")
    args = parser.parse_args()

    runs = load_runs(Path(args.path))
    if args.last > 0:
        runs = runs[-args.last:]

    if not runs:
        print("No runs recorded yet.")
        return

    deaths = [r for r in runs if r.get("outcome") == "death"]
    ascensions = [r for r in runs if r.get("outcome") == "ascension"]
    target_sec = args.target_min * 60.0

    print("=" * 82)
    print(f"CRIMSON CAMPUS RUN ANALYSIS  ({len(runs)} runs: {len(deaths)} deaths, {len(ascensions)} ascensions)")
    print(f"Target average survival before death: {fmt_time(target_sec)} ({target_sec:.0f}s)")
    print("=" * 82)

    if deaths:
        surv_times = [r.get("survivalTimeSec", 0.0) for r in deaths]
        avg_s = statistics.mean(surv_times)
        med_s = statistics.median(surv_times)
        min_s = min(surv_times)
        max_s = max(surv_times)
        delta_s = avg_s - target_sec
        pct_of_target = (avg_s / target_sec * 100.0) if target_sec > 0 else 0.0

        print("\n[1] SURVIVAL TIME (DEATHS ONLY)")
        print(f"  Mean   : {fmt_time(avg_s)} ({avg_s:.1f}s)  [{pct_of_target:.1f}% of target, delta {delta_s:+.1f}s]")
        print(f"  Median : {fmt_time(med_s)} ({med_s:.1f}s)")
        print(f"  Min/Max: {fmt_time(min_s)} / {fmt_time(max_s)}")
        reached_target = sum(1 for t in surv_times if t >= target_sec)
        print(f"  Reached >= {fmt_time(target_sec)}: {reached_target}/{len(deaths)} runs")

        print("\n[2] DEATH CAUSES & CONTEXT")
        killers = Counter(f"{r.get('killerKind', '?')} ({r.get('deathSource', '?')})" for r in deaths)
        for k, c in killers.most_common():
            print(f"  {k:<32} : {c} ({c / len(deaths) * 100:.0f}%)")
        phases = Counter(r.get("nightPhaseLabel", "?") for r in deaths)
        print("  Night phase at death :", ", ".join(f"{k}={v}" for k, v in phases.most_common()))
        zones = Counter(r.get("zoneAtEnd", "?") for r in deaths)
        print("  Zone at death        :", ", ".join(f"{k}={v}" for k, v in zones.most_common()))
        raid_deaths = sum(1 for r in deaths if r.get("raidActiveAtEnd"))
        moon_deaths = sum(1 for r in deaths if r.get("bloodMoonActiveAtEnd"))
        holy_deaths = sum(1 for r in deaths if r.get("inHolyWaterAtEnd"))
        solar_deaths = sum(1 for r in deaths if r.get("inSolarBeamAtEnd"))
        print(f"  During Inquisition Raid: {raid_deaths}/{len(deaths)}  |  Blood Moon: {moon_deaths}/{len(deaths)}  |  Holy Water: {holy_deaths}/{len(deaths)}  |  Solar Beam: {solar_deaths}/{len(deaths)}")

        print("\n[3] ECONOMY & ENEMY PRESSURE AT DEATH")
        avg_blood = statistics.mean(r.get("bloodInPocket", 0.0) for r in deaths)
        avg_ratio = statistics.mean(r.get("bloodToThresholdRatio", 0.0) for r in deaths)
        over_wolf = sum(1 for r in deaths if r.get("bloodToThresholdRatio", 0.0) >= 1.0)
        avg_foll = statistics.mean(r.get("followersAtEnd", 0) for r in deaths)
        avg_tier = statistics.mean(r.get("threatTierAtEnd", 0) for r in deaths)
        avg_enemies = statistics.mean(r.get("activeEnemiesAtEnd", 0) for r in deaths)
        avg_behind = statistics.mean(r.get("enemiesBehindPlayerAtEnd", 0) for r in deaths)
        avg_w5 = statistics.mean(r.get("enemiesWithin5uAtEnd", 0) for r in deaths)
        avg_w10 = statistics.mean(r.get("enemiesWithin10uAtEnd", 0) for r in deaths)
        nearest_vals = [r.get("nearestEnemyDistAtEnd", -1.0) for r in deaths if r.get("nearestEnemyDistAtEnd", -1.0) >= 0]
        print(f"  Blood in pocket      : avg {avg_blood:.0f} ({avg_ratio:.2f}x wolf threshold; >=1x in {over_wolf}/{len(deaths)} deaths)")
        print(f"  Followers / Threat   : avg {avg_foll:.1f} followers  |  avg threat tier {avg_tier:.1f}")
        print(f"  Enemies at death     : avg {avg_enemies:.1f} active (behind: {avg_behind:.1f}, <=5u: {avg_w5:.1f}, <=10u: {avg_w10:.1f})")
        if nearest_vals:
            print(f"  Nearest enemy dist   : mean {statistics.mean(nearest_vals):.2f}u  |  median {statistics.median(nearest_vals):.2f}u")

    print("\n[4] MOVEMENT, ZONES & KITING (ALL RUNS)")
    avg_pct_move = statistics.mean(r.get("pctTimeMoving", 0.0) for r in runs)
    avg_dist = statistics.mean(r.get("totalDistanceMoved", 0.0) for r in runs)
    avg_turns = statistics.mean(r.get("directionChangesCount", 0) for r in runs)
    avg_kite = statistics.mean(r.get("timeKitingAwaySec", 0.0) for r in runs)
    avg_toward = statistics.mean(r.get("timeMovingTowardEnemySec", 0.0) for r in runs)
    avg_sanct = statistics.mean(r.get("timeInAltarSanctuarySec", 0.0) for r in runs)
    avg_tree_climbs = statistics.mean(r.get("totalTreeClimbs", 0) for r in runs)
    avg_tree_sec = statistics.mean(r.get("timeInTreeSec", 0.0) for r in runs)
    print(f"  Moving % / Dist      : {avg_pct_move:.1f}% moving  |  avg {avg_dist:.0f}u moved  |  avg {avg_turns:.0f} sharp turns")
    print(f"  Near enemy (<12u)    : kiting away {avg_kite:.1f}s vs moving toward {avg_toward:.1f}s  |  Altar sanctuary {avg_sanct:.1f}s")
    print(f"  Tree escapes         : avg {avg_tree_climbs:.1f} treeClimbs/run  |  avg {avg_tree_sec:.1f}s in trees")
    z_cour = statistics.mean(r.get("timeInCourCentraleSec", 0.0) for r in runs)
    z_bib = statistics.mean(r.get("timeInBibliothequeSec", 0.0) for r in runs)
    z_cafe = statistics.mean(r.get("timeInCafeLunaireSec", 0.0) for r in runs)
    z_sor = statistics.mean(r.get("timeInSororiteSec", 0.0) for r in runs)
    z_obs = statistics.mean(r.get("timeInObservatoireSec", 0.0) for r in runs)
    print(f"  Avg zone dwell (s)   : Cour={z_cour:.0f}s  Biblio={z_bib:.0f}s  Cafe={z_cafe:.0f}s  Sororite={z_sor:.0f}s  Obs={z_obs:.0f}s")

    print("\n[5] MENUS & PURCHASES (ALL RUNS)")
    avg_menu_opens = statistics.mean(r.get("totalMenuOpens", 0) for r in runs)
    avg_grim_opens = statistics.mean(r.get("grimoireOpens", 0) for r in runs)
    avg_menu_real = statistics.mean(r.get("totalRealTimeInMenuSec", 0.0) for r in runs)
    avg_grim_real = statistics.mean(r.get("totalRealTimeInGrimoireSec", 0.0) for r in runs)
    avg_grim_sess = statistics.mean(r.get("avgGrimoireSessionRealSec", 0.0) for r in runs)
    print(f"  Menu opens / run     : {avg_menu_opens:.1f} total ({avg_grim_opens:.1f} Grimoire)")
    print(f"  Real time in menu    : {avg_menu_real:.1f}s/run ({avg_grim_real:.1f}s Grimoire, avg {avg_grim_sess:.1f}s/visit)")
    buys = Counter()
    first_buy_times = {}
    for r in runs:
        for p in r.get("purchases", []):
            iid = p.get("itemId", "?")
            buys[iid] += 1
            first_buy_times.setdefault(iid, []).append(p.get("tSec", 0.0))
    if buys:
        top_buys = ", ".join(
            f"{k}x{c} (@{fmt_time(statistics.mean(first_buy_times[k]))})"
            for k, c in buys.most_common(8)
        )
        print(f"  Most bought items    : {top_buys}")
    else:
        print("  Most bought items    : none")

    print("\n[6] FOLLOWERS & SACRIFICE PATTERNS (ALL RUNS)")
    avg_foll_run = statistics.mean(r.get("avgFollowersOverRun", 0.0) for r in runs)
    avg_peak_foll = statistics.mean(r.get("peakFollowers", 0) for r in runs)
    avg_above_h = statistics.mean(r.get("timeAboveHunterThresholdSec", 0.0) for r in runs)
    avg_sacs = statistics.mean(r.get("totalSacrifices", 0) for r in runs)
    sac_runs = [r for r in runs if r.get("totalSacrifices", 0) > 0]
    avg_foll_sac = statistics.mean(r.get("avgFollowersPerSacrifice", 0.0) for r in sac_runs) if sac_runs else 0.0
    first_sacs = [r.get("firstSacrificeTimeSec", -1.0) for r in runs if r.get("firstSacrificeTimeSec", -1.0) >= 0]
    sac_intervals = [r.get("avgIntervalBetweenSacrificesSec", -1.0) for r in runs if r.get("avgIntervalBetweenSacrificesSec", -1.0) >= 0]
    print(f"  Followers over run   : time-weighted avg {avg_foll_run:.1f}  |  avg peak {avg_peak_foll:.1f}  |  above Hunter thresh {avg_above_h:.1f}s/run")
    print(f"  Sacrifices / run     : avg {avg_sacs:.1f} sacrifices  |  avg {avg_foll_sac:.1f} girls/sacrifice")
    if first_sacs:
        print(f"  Timing               : 1st sacrifice avg {fmt_time(statistics.mean(first_sacs))}" +
              (f"  |  avg interval {statistics.mean(sac_intervals):.1f}s" if sac_intervals else ""))

    print("\n[7] PER-RUN TABLE")
    header = (
        f"{'#':>3} {'Outcome':<9} {'Time':>5} {'Ph':>4} {'Killer/Src':<20} "
        f"{'Blood':>6} {'Foll':>4} {'En(B)':>5} {'Near':>4} {'MenuS':>5} {'Buys':>4} {'Sacs':>4} {'DashCD':>6}"
    )
    print(header)
    print("-" * len(header))
    for r in runs:
        num = r.get("runNumberInLog", "?")
        out = r.get("outcome", "?")[:9]
        t_str = fmt_time(r.get("survivalTimeSec", 0.0))
        ph = str(r.get("nightPhaseLabel", "?"))[:4]
        ks = f"{r.get('killerKind', '-')}/{r.get('deathSource', '-')}"[:20]
        blood = f"{r.get('bloodInPocket', 0.0):.0f}"
        foll = str(r.get("followersAtEnd", 0))
        en_beh = f"{r.get('activeEnemiesAtEnd', 0)}({r.get('enemiesBehindPlayerAtEnd', 0)})"
        near = f"{r.get('nearestEnemyDistAtEnd', -1.0):.1f}" if r.get("nearestEnemyDistAtEnd", -1.0) >= 0 else "-"
        menu_s = f"{r.get('totalRealTimeInMenuSec', 0.0):.0f}s"
        buys_n = str(r.get("totalUpgradesBought", 0))
        sacs_n = str(r.get("totalSacrifices", 0))
        dash_cd = "LOCK" if not r.get("dashUnlocked") else f"{r.get('dashCooldownLeftSec', 0.0):.1f}s"
        print(
            f"{num:>3} {out:<9} {t_str:>5} {ph:>4} {ks:<20} "
            f"{blood:>6} {foll:>4} {en_beh:>5} {near:>4} {menu_s:>5} {buys_n:>4} {sacs_n:>4} {dash_cd:>6}"
        )

    if args.detail:
        print("\n[8] PER-RUN DEEP DIVE")
        for r in runs:
            print("-" * 82)
            print(
                f"RUN #{r.get('runNumberInLog')} | {r.get('survivalTimeFormatted')} ({r.get('survivalTimeSec')}s) "
                f"| {r.get('killerKind')}/{r.get('deathSource')} | Ph={r.get('nightPhaseLabel')} "
                f"| Zone={r.get('zoneAtEnd')} | DistAltar={r.get('distToAltarAtEnd')}u"
            )
            print(
                f"  Blood={r.get('bloodInPocket', 0):.0f} (thresh={r.get('werewolfBloodThreshold', 0):.0f}, {r.get('bloodToThresholdRatio', 0)}x) "
                f"| RunBlood={r.get('runBloodTotal', 0):.0f} | Threat={r.get('threatTierAtEnd')} "
                f"(B:{r.get('bloodThreatTierAtEnd')} N:{r.get('nightThreatTierAtEnd')} U:{r.get('upgradeEnemyStageAtEnd')})"
            )
            print(
                f"  Speed={r.get('playerSpeedAtEnd')} | Dash: unlocked={r.get('dashUnlocked')} cd={r.get('dashCooldownLeftSec')}s "
                f"used={r.get('totalDashes')} dodges={r.get('totalPerfectDodges')} "
                f"| treeClimbs={r.get('totalTreeClimbs', 0)} ({r.get('timeInTreeSec', 0)}s) "
                f"| Shields: start={r.get('startingShields')} breaks={r.get('totalShieldBreaks')} 1stBreak={r.get('firstShieldBreakTimeSec')}s"
            )
            print(
                f"  Move: {r.get('pctTimeMoving')}% moving ({r.get('totalDistanceMoved')}u) "
                f"| Kite={r.get('timeKitingAwaySec')}s vs Toward={r.get('timeMovingTowardEnemySec')}s "
                f"| Input: pad={r.get('timeUsingGamepadSec')}s kbd={r.get('timeUsingKeyboardMoveSec')}s mouse={r.get('timeUsingMouseClickMoveSec')}s"
            )
            print(
                f"  BloodMoon={r.get('bloodMoonActiveAtEnd')} (total={r.get('totalBloodMoons')}) "
                f"| Raid={r.get('raidActiveAtEnd')} | HolyWater={r.get('inHolyWaterAtEnd')} ({r.get('timeInHolyWaterSec')}s)"
            )
            print("  Enemies at death:")
            for e in r.get("enemiesAtEnd", []):
                print(
                    f"    - {e.get('kind'):<14} dist={e.get('distance', 0):>5.2f}u angle={e.get('angleDeg', 0):>6.1f}deg "
                    f"behind={str(e.get('isBehindPlayer')):<5} state={e.get('aiState'):<12} raid={e.get('isRaidUnit')}"
                )
            print("  Menu sessions:")
            for m in r.get("menuSessions", []):
                print(
                    f"    - {m.get('menuType'):<9} @{m.get('openedAtSec', 0):>5.1f}s->{m.get('closedAtSec', 0):>5.1f}s "
                    f"(real={m.get('realDurationSec', 0):>4.1f}s) en={m.get('enemiesAtOpen')} near={m.get('nearestEnemyAtOpen')}u "
                    f"blood={m.get('bloodAtOpen', 0):.0f} buys=[{m.get('itemsBought')}]"
                )
            print("  Purchases:")
            for p in r.get("purchases", []):
                print(
                    f"    - @{p.get('tSec', 0):>5.1f}s {p.get('itemId'):<14} ({p.get('category')}) "
                    f"cost={p.get('cost', 0):.0f} {p.get('currency')} lv={p.get('newLevel')} bloodAfter={p.get('bloodAfter', 0):.0f}"
                )
            print("  Sacrifices:")
            for s in r.get("sacrifices", []):
                print(
                    f"    - @{s.get('tSec', 0):>5.1f}s girls={s.get('followersSacrificed')} +{s.get('bloodGained', 0):.0f} "
                    f"(before={s.get('bloodBefore', 0):.0f}) altar={s.get('atAltar')} hunted={s.get('wasHunted')} "
                    f"en={s.get('activeEnemies')} near={s.get('nearestEnemyDist')}u dt={s.get('timeSincePrevSacrificeSec')}s"
                )


if __name__ == "__main__":
    main()
