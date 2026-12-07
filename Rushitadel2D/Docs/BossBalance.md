# Boss endurance tuning (2026-12-07)

Target: roughly **60 seconds** with the stage-reference turret progression. This
replaces the previous two-minute target. It is not a timer gate: offensive
upgrades and better aim can end the battle sooner, and missed shots can take longer.

`Assets/Scripts/Progression/BossBalance.cs` owns the tuning. `EnemySpawner` applies
it when spawning the boss; twin bodies each receive half of the aggregate budget.

| Setting | Previous | Current |
| --- | ---: | ---: |
| Target seconds | 120 | 60 |
| Total boss HP, stage 1 | 15,000 | 6,800 |
| Total boss HP, stages 2–3 | 13,000 | 6,500 |
| Each twin body HP, stage 1 | 7,500 | 3,400 |
| Each twin body HP, stages 2–3 | 6,500 | 3,250 |

Unchanged: power-shot center/rim boss damage 150/75 before player upgrades,
hostile projectile damage 6, laser damage 10, attacking-part contact damage 8,
minimum laser warning 0.85 seconds, full-health boss entry, and the 70% / 35%
phase boundaries. No runtime player-DPS scaling or minimum-duration invulnerability
was added. Existing saves use the new budget when the boss is spawned again.

## Growth assumptions

Reference runs use seed 731 and earned XP 400 / 900 / 1,300 for stages 1 / 2 / 3.
The probe applies legal offered forms and upgrades through the real selection
methods: four transformed turrets at stage 1, six transformed turrets plus 3
upgrade ranks at stage 2, and six transformed turrets plus 7 ranks at stage 3.
The reference does not buy player-Web nodes. Later stages already have tougher
hostile projectiles and greater pattern pressure, so boss HP is not increased
again merely because the player has upgraded.

The additional `--strong-build` comparison doubles the earned XP, applies actual
turret choices, pauses, and buys only accessible, affordable Web nodes through
`CampaignDirector.BuyNode`. Offensive stats are prioritized among available nodes.
It records upgrade ranks, actual damage/cadence multipliers, node count, and XP
spent. This is a richer build comparison, not a claim that every random upgrade
will increase boss DPS: defense, interception, and support can have other benefits.

## Verified timing

Four boss kinds × three stages cleared in 53.86–65.87 game seconds, with all
three health phases observed and no runtime errors.

| Stage | Reference clear range | Mean |
| --- | ---: | ---: |
| 1 | 53.86–65.49 s | 59.42 s |
| 2 | 59.65–65.87 s | 62.75 s |
| 3 | 60.48–63.98 s | 62.63 s |

See `BossOneMinuteValidation.md` and the accompanying CSV files for the complete
reference and upgraded-build measurements and regression results.

These are automated real-scene tests with movement, basic shots, and
resource-limited power shots. Timing runs raise player HP solely to finish the
measurement; they do not establish beginner-human survival rates. The numbers
are measured in game seconds at 4× time scale. No universal exact 60-second
clear guarantee is implied for every build, seed, or player.

## Repeatable validation

Use Unity **6000.5.3f1**, one process per project, without `-nographics`.
Set `RUSHITADEL_BALANCE_OUTPUT` to a separate output folder for each run.
Saves are isolated below that directory. Entry points exit when complete.

```text
Unity.exe -batchmode -projectPath <Rushitadel2D> -executeMethod BossDurationValidation.Run -logFile <normal.log>
Unity.exe -batchmode -projectPath <Rushitadel2D> -executeMethod BossDurationValidation.Run --strong-build -logFile <strong.log>
Unity.exe -batchmode -projectPath <Rushitadel2D> -executeMethod BossBalanceValidation.Run -logFile <regression.log>
```

Reference duration checks fail outside 45–80 game seconds or if the boss is still
alive. Always inspect the completion marker, all CSV rows, and Unity errors.
The wider test tolerance permits frame/aim variance; the measured design target
remains approximately 60 seconds. The regression probe also checks bounded power
damage, single twin aggregate damage, healing, phase transitions, and warning time.

Fractional upgraded hits on twin bodies are now synchronized from their actual remaining HP, preventing a tiny untargetable aggregate remainder after both bodies die. See the red/green reproduction in the validation report.
