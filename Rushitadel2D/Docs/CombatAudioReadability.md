# Combat audio and hostile projectile readability — 2026-12-07

## Player-facing behavior
- InGame loads the original Quiet Circuit track: 100 BPM, 32 bars / 76.8 seconds, seamless stereo loop. Soft triangle-style lead, sine bass/pads, low-pass synthetic percussion. No external audio samples.
- BGM fades in, ducks to 28% during paused combat / menus and fades out on the result screen. A scene-owned source is destroyed on returning to Title. Uses the existing music and master sliders.
- Destroying a hostile projectile produces a short, quiet break sound and three small sparks. Three pooled voices and a 65 ms global interval prevent simultaneous bullet clears from becoming a loud stack. Uses the effects and master sliders. Despawn, expiry and player contact do not trigger the break cue.
- Emitted CampaignBoss bullets require exactly two valid damage events, independently of attack damage and upgrades. Invalid / paused hits do not count. One piercing projectile cannot count twice on the same target. Periodic attacks count their successive damage ticks. Normal enemy bullets and boss body parts retain damage-based HP; lasers retain their existing non-destructible behavior. The normal ConfigureBoss method is also used by ordinary enemies, so the rule is explicitly enabled only in CampaignBoss.FireAt (including child shots).
- Hostile bullets use a pale ivory inner contour approximately 1.3 screen pixels wide. It preserves the original dark body contrast, sprite colors, physical size and escape gaps. Shared material, one additional sprite renderer per projectile; no extra colliders. Source sprite, frame, alpha and tiled laser shape are followed. Palette swaps exclude the outline renderer.

## Verification
Unity 6000.5.3f1, Play Mode via batchmode with graphics enabled.
- Red: production boss projectile died after its first 100000-damage hit, confirming the previous behavior.
- HostileReadabilityValidation: 275 checks, 0 failures. Five themes, stages 1–3, damage 1 and 100000, duplicate projectile-hit rejection, second-hit break, invalid/paused damage, ordinary HP, effect lifetime/rate limit/mute, all 35 theme/variant combinations, boss palettes, live lasers, actual InGame BGM playback, pause duck, volume mute and Title cleanup.
- InterceptionValidation: 60 existing checks passed. XP budgets, counter volleys, limited pierce and regular projectile health remain intact.
- Rendered 1920×1080 normal and boss bullet samples in the actual water/electric scene. The normal before/after pair differs at 8486 contour pixels. These are controlled visual checks, not a full survival/difficulty playthrough.
- Music PCM: 22050 Hz stereo, peak 0.70, RMS 0.12377 before source/user volume. High-frequency synthesis filtered around 2.8 kHz. Source gain 0.38 before music/master settings. Listening comfort is subjective and adjustable with the existing BGM slider.

Run checks with -executeMethod Rushitadel.Editor.HostileReadabilityValidation.Run and HOSTILE_CHECK_OUTPUT set to a writable artifact folder. Existing regression: -executeMethod Rushitadel.Editor.InterceptionValidation.Run.
Composition source: Docs/Audio/compose_bgm.py (Python + NumPy; writes WAV beside the script). Runtime asset: Assets/Resources/Audio/QuietCircuit.wav.
Evidence: 창동/combat-audio-readability-20261207/final and interception.log.