# Boss one-minute validation — 2026-12-07

Unity 6000.5.3f1, actual inGame scenes, automated aim/movement, resource-limited power shots. Timing probes raise player HP; this is not a human survival test.

## Results

| Stage | Reference seconds (mean) | Richer build seconds (mean) | Richer build damage / cadence |
| --- | --- | --- | --- |
| 1 | 53.86–65.49 (59.42) | 54.35–57.36 (55.99) | 1.00× / 1.16× |
| 2 | 59.65–65.87 (62.75) | 37.30–39.00 (37.76) | 1.10× / 1.26× |
| 3 | 60.48–63.98 (62.63) | 33.28–35.17 (34.06) | 1.22× / 1.26× |

24/24 fights cleared; all three health phases observed. Reference runs stay within the 45–80 second regression envelope. All three stage averages improve with the richer build. Random forms, support effects, targeting and phase timing mean individual upgrades are not promised a fixed DPS increase.

## Upgrade coverage

Reference XP: 400 / 900 / 1,300; four / six / six transformed turrets with 0 / 3 / 7 upgrade ranks. No player-Web purchase in reference timing.
Richer XP: 800 / 1,800 / 2,600; all purchases use offered turret upgrades and affordable, connected Web nodes. CSV contains actual multipliers and XP spending; no arbitrary stat multiplier is injected.

## Fractional-damage regression

The first richer-build run exposed a twin boss that remained alive after both targetable bodies were destroyed. The original aggregate health independently subtracted each rounded damage event. Repeated 33.55 damage at 6,500 aggregate HP reproduced an untargetable 0.015625 HP remainder.
CampaignBoss now derives aggregate damage from the two bodies’ remaining HP. Killing both bodies reaches exactly zero. One body dying does not kill the other. The reproduction failed before the fix and passed after it. All 69 balance regression checks passed, including boss entry healing, power-shot bounds, single aggregate damage, phases, ordinary enemy execute, and laser warnings.

## Evidence

- Reference CSV: initial 12 fights; twin rows replaced with the final post-fix three-stage rerun. Other boss implementations are unchanged by the twin-only fix.
- Richer CSV: all 12 fights rerun after the fix. The earlier failed run is not used as a successful timing result.
- Local raw evidence: `창동/boss-one-minute-20261207` (normal, strong-fixed, normal-twins-fixed, twin-red, twin-green).
- Gameplay balance change is limited to boss HP/target seconds, plus the twin aggregate-health defect. Patterns, incoming damage, warnings, and player upgrade strengths remain unchanged.
- No minimum-duration immunity or player-DPS-based adaptive HP. Approximate one-minute reference, not a forced one-minute timer.
