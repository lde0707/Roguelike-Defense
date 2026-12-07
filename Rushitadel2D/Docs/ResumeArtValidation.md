# Resume artwork lifecycle regression — 2026-12-07

## Reproduced cause
ProjectSettings/EditorSettings.asset enables Enter Play Mode options with domain reload disabled. On stopping Play, Unity destroys runtime materials, sprites and generated animation textures, but static C# dictionaries survive. EnemyArchetype checked only dictionary membership for materials; EnemyProjectileArt returned cached sprites/materials without Unity-object validity checks. ThemePressureVisual and ThemeBossAnimation similarly reused arrays/clips whose Unity objects were destroyed.

Three in-session Title → Continue cycles alone passed. A real Play → Stop → Play sequence with domain reload still disabled reproduced the supplied symptom: enemies rendered magenta, bullets disappeared, pressure strips vanished, and cached boss animation frames became invalid. Expanded pre-fix second-session validation recorded 156 failures. The user save folder was not used.

## Fix
- Clear owned sprite/material/frame caches at SubsystemRegistration in EnemyArchetype, EnemyProjectileArt, ThemePressureVisual and ThemeBossAnimation.
- Also reject Unity-null sprites, textures and materials when reading caches, rebuilding as needed during a running session.
- Release owned generated boss animation sprites and cropped textures before replacing their clips. Imported source textures are not destroyed.
- Keep the existing Enter Play Mode settings and save format.

## Final verification
Unity 6000.5.3f1, graphics-enabled batch Play Mode; actual project configuration retained.
- Same isolated saved run retained across Play → Stop → Play.
- Three Continue → InGame → pause → Title cycles per Play session, six entries total.
- Five theme selections × seven enemy/projectile variants rendered; all enabled sprite materials and shader support inspected.
- Seven boss animation clips (body, ring/drone and both twin halves), idle/attack frames and textures verified alive after restart.
- All five theme selections for trailing pressure animation verified alive.
- First session: 396 checks, zero failures. Second session: 394 checks, zero failures.
- Six 1920×1080 captures contained zero error-magenta pixels. Final restored enemy, bullet and lava artwork visually inspected.
- Controlled asset grids are rendering regression fixtures, not ordinary combat / difficulty footage.

Repeat: -executeMethod ResumeArtValidation.Run with RESUME_ART_OUTPUT set to an artifact folder. The probe uses an isolated test-saves directory and calls the production ContinueSlot handler plus pause/title confirmation callbacks.
Evidence: 창동/resume-art-20261207/expanded-before and final.