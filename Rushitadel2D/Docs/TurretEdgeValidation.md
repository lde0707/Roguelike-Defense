# Turret rotating-edge correction — 2026-12-07

The compact turret shader snapped UVs to its 18-pixel art grid before sampling, while rotation coverage was disabled. Moving/rotating screen pixels therefore abruptly switched between bright outline and transparent pixels.

The turret renderer now enables coverage. ElementSprite integrates a 4×4 screen-pixel footprint using derivatives of the original, unsnapped UV. Every sample evaluates the same compact shape, muzzle lamp and inner outline, then combines premultiplied colors. This preserves point-filtered artwork and crisp flat interiors without a full-sprite blur. Hull rendering remains on its original branch. Rotation rate, shot intervals, recoil, damage, sprite dimensions, pivots and colliders are unchanged.

## Validation

Unity 6000.5.3f1 actual URP render/readback, default turret plus all 16 forms. Before: two failing coverage checks, zero partial-coverage pixels across 120 rotation frames. After: 40 checks pass, including all forms visible with Point-filtered textures, actual turret coverage enabled, continuous rotation, stationary player, pause freeze and shader compilation.

Across the tested angles/forms, maximum silhouette alpha-area variation fell from 0.03396226 to 0.0100309. This is a rendered silhouette metric, not a percentage claim about perceived flicker. There will still be normal pixel-art stepping at very small display sizes.

Reproduce using `TurretEdgeValidation.Run` in batch mode (no -nographics), with `TURRET_EDGE_OUTPUT` set to a separate absolute output folder. The editor-only probe uses isolated saves and exits with a failing status if checks fail.

Original and corrected 120-frame captures plus the side-by-side MP4 are in `창동/turret-visual-check-20261207`. The introduction video is re-recorded from the corrected project, retaining the generated wave/tool flow, new logo and 8-second tool section.
