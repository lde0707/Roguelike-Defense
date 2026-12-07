# Boss pattern rhythm update — 2026-12-07

## Behaviour

- Butterfly: mirrored three-arm spirals and sinusoidal wing fans, borrowed butterfly formations and signalled dives.
- Lava: three-beat ember fans with a rest on beat four; alternate palm laser salvos; staggered flame petals.
- Ice: rotating six-spoke crystals, discrete angular petals and alternating open gates; existing ring deployment/return retained.
- Water/electric twins: broad slower water ribbons (1.8 speed) interleaved with narrower faster electric needles (2.3 speed). Each body has its own emitter; the survivor takes over missing laser salvos.
- Boss-specific attack sequences replace the shared sequence. Later health phases increase the existing pattern counts and change sequence entry point.
- Boss health, damage values and two-hit bullet durability are unchanged.

## Laser correction

Previously `RetroBeams` pointed outward, then silently skipped lasers intersecting the bullet escape corridor. This could produce no beam or an attack directed outside the useful play area.

Each new salvo samples one player position, warns for 0.95 seconds, then fires three 0.30-second pulses separated by harmless 0.28-second gaps. The next salvo warns independently. All durations account for CombatTempo's 1.7 multiplier. The 0.95-second warning is separate from the general pattern introduction.

The warning and visible beam use the same current animated palm and fixed world target. A palm changing pose no longer leaves the shot aimed from its old pose. The target never tracks subsequent player movement. Laser salvos run sequentially, not as simultaneous crossing walls. Existing 0.95-world-unit bullet corridor is a bullet opening, **not a safe zone against orange laser warnings**.

## Validation

`BossRhythmValidation.Run`: actual Unity play-mode, four boss kinds × three phases. Verifies two salvos, six separated damage pulses, initial aim, warning time, arena-reaching beam length and coroutine completion. Uses isolated test saves; no changes to real player saves.

`RetroPatternValidation.Run --full-patterns`: all 13 entry patterns × four kinds × three phases. Checks windup, emission and completion. Bullet-only phrases additionally check that the indicated corridor remains free of damage. Laser phrases deliberately require movement and do not claim a stationary player is safe.

These automated checks establish attack timing and geometry, not a complete human playthrough or a final subjective difficulty verdict.

## Design references

- [GDC, Itay Keren — Boss Up!](https://www.gdcvault.com/play/1024921/Boss-Up-): telegraph attacks, design the player's escape space, alternate pressure and relief.
- [BulletHell-RMMV author tutorial — Bosses](https://hashakgik.github.io/BulletHell-RMMV/tutorial-bosses.html): multiple body emitters, symmetric spiral patterns, aimed attacks and pauses between firing states.

These are design references; no external game art or attack code was copied.

## Recorded results

- Laser regression: 72 / 72 assertions passed (4 kinds × 3 health phases).
- Full pattern sweep: all 156 cases completed. 585 assertions passed; three old emission assertions incorrectly rejected butterfly dives because they reuse existing butterflies instead of creating shots. The assertion now observes authored-part movement. Targeted rerun of all 12 dive cases passed all 48 assertions.
- Surviving twin: 18 / 18 assertions passed across three phases after defeating the left body; both salvos still produce six pulses.
- Eight actual 1920 × 1080 Unity renders captured (bullet pattern and laser per boss kind). Lava muzzle attachment and distinct butterfly / ice / twin patterns inspected visually.
- No player HP assistance or enemy forced kills were used in the pattern sweep. The separate survivor test intentionally defeats one twin to test that specific transition. Player shooting is disabled in probes so the boss can finish its attack.
- No commit or push performed by this change.

Local evidence: `C:/Users/doun0/OneDrive/Documents/ChatGPT/창동/boss-patterns-20261207/` (`after`, `all-patterns`, `dash`, `survivor`, `captures`).

## Phase-change presentation

`BossPhaseFeedback` observes the health phase each frame, independently of attack coroutine completion. Initial spawn is silent. An increase triggers one 0.46-second soft two-note chime and two translucent expanding rings around each authored boss body, fading over 0.75 seconds. A hit skipping a phase emits a single destination cue. Audio uses the existing effects channel (base volume 0.38), pauses with gameplay and is destroyed with the boss. No attack timings, damage, immunity, health thresholds or camera properties are changed.

`BossPhaseValidation.Run`: 40 assertions passed across four boss kinds using actual health damage to cross both thresholds. Checks entrance suppression, one cue per change, audio playback/effects-channel routing, pause, expiry, death suppression and scene cleanup. Four 1920 × 1080 captures saved under `boss-patterns-20261207/phase-feedback`.
