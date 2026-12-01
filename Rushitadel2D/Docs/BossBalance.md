# Boss endurance tuning (2026-12-02)

Target: roughly two minutes of sustained combat with a typical stage build. This is
not a minimum-duration timer. Better builds and aim may kill faster.

`Assets/Scripts/Progression/BossBalance.cs` owns shared tuning:

| Setting | Value |
| --- | ---: |
| Total boss HP, stage 1 / stages 2-3 | 15,000 / 13,000 |
| Each twin body HP, stage 1 / stages 2-3 | 7,500 / 6,500 |
| Power shot center / outer rim against bosses | 150 / 75 |
| Hostile boss projectile damage | 6 |
| Laser damage per accepted hit | 10 |
| Attacking part contact damage | 8 |
| Minimum laser warning (game seconds) | 0.85 |

The power shot uses player damage upgrades, but never executes a boss or applies
maximum-health damage to it. Ordinary enemies and interceptable projectiles retain
their previous power-shot behavior. A twin child is recognized through its parent
`CampaignBoss`; damage is forwarded once to aggregate HP.

Boss entry restores full player HP and uses the existing healing effect. The boss
has no invulnerability time gate. Its phase boundaries include 70% and 35%, with
a one-part-per-million comparison tolerance for floating-point rounding.

Higher stages already increase hostile projectile durability/speed and interact
with the player's turret build. Later-stage HP remains at 13,000 to avoid compounding those
effects. Stage 1 uses 15,000 after retro patterns opened more sustained firing
windows (the former 13,000 gave 106-120 second clears). See BossRetroPatterns.md.

## Repeatable checks

Use the project's Unity version (6000.5.3f1), not a different editor installation.
Close any batch process using this project before starting another one. The
following entry points open Title and enter real inGame play mode:

```text
Unity.exe -batchmode -projectPath <Rushitadel2D> -executeMethod BossBalanceValidation.Run -logFile <regression.log>
Unity.exe -batchmode -projectPath <Rushitadel2D> -executeMethod BossDurationValidation.Run -logFile <duration.log>
Unity.exe -batchmode -projectPath <Rushitadel2D> -executeMethod BossDurationValidation.Run --survival -logFile <survival.log>
```

Do not add `-nographics`; the real scene includes rendering-dependent gameplay art.
The probes exit the editor when complete. Check both the final result marker and
the Unity log, not just the process exit code.

Output defaults to `../output/boss-balance-validation` relative to the project.
Set `RUSHITADEL_BALANCE_OUTPUT` to override it. Save files are isolated below that
output directory, and normal user saves are not used.

The regression probe checks bounded power-shot damage on both root bosses and
twin children, single aggregate damage, full-health entry, ordinary-enemy execute,
phase boundaries, projectile damage, and warning duration (65 checks).

The duration probe uses seed 731, earned XP of 400 / 900 / 1,300, legal turret
choices, no player-web purchases, real basic attacks and resource-limited power
shots, and horizontal movement. It runs all four boss kinds across three stages.
Player HP is raised solely to finish timing; this is not a survival test. Four-times
time scale is used, and the CSV reports game seconds, not wall time.

`--survival` instead tests the first-stage bosses with normal HP and a test-only
projectile/laser avoidance controller. It does not represent beginner human input.
Neither probe is included in a non-editor build (`#if UNITY_EDITOR`).

After changes to boss HP, offensive weapon behavior, or major builds, rerun the
duration probe. After changes to incoming damage or warning time, rerun survival
and regression checks. Do not change HP dynamically based on observed player DPS:
strong builds should retain their benefit.
