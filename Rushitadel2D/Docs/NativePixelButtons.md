# Native-size pixel buttons

The shared frontend button Fill now uses a dedicated PNG matching its RectTransform dimensions (button size minus the existing 3-pixel frame on each side). Image.Type.Simple replaces the old atlas / sliced frame. Corners and inlays are drawn at fixed pixel sizes for every button dimension; no image resampling, stretched decoration or nine-slice texture is involved. UI canvas scaling remains uniform at other display resolutions.

29 original PNG assets: Assets/Resources/ButtonUI. Muted blue-purple fill, thin neutral lavender frame and four-pixel corner inlays. Existing text, callbacks, disabled/hover/pressed ColorTint, audio, save settings and menus are preserved. Theme illustrations use preserveAspect to avoid distortion within their card buttons.

Source generator: Assets/Scripts/Presentation/PixelButtonArt.cs. Future unseen sizes are drawn on their own pixel grid and cached, rather than stretching an existing size. Image generation was deterministic code-native pixel drawing, not an AI raster generation call.

Regenerate PNGs and render previews: Unity batchmode -executeMethod PixelButtonValidation.Run with BUTTON_CHECK_OUTPUT set to an artifact folder. The validation helper draws the PNGs, sets Point filtering / no compression / no mipmaps / no NPOT resizing and verifies the actual frontend buttons.

Verified 2026-12-07 on Unity 6000.5.3f1: 695 checks, zero failures across 11 frontend views plus the settings dropdown. Display, audio and controls settings reviewed. Settings rendered at 1920x1080 and 1280x720. Evidence: 창동/ui-buttons-native-20261207. These are UI layout / asset checks, not a gameplay playthrough.