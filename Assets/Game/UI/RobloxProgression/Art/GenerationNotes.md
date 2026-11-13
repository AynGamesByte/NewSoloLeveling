# Roblox progression icons

Six individual original icons generated with the built-in image_gen tool. These are the only authored raster shapes in this style set; panel and button surfaces reuse the user's existing Square_Rounded.png.

Final files: Strength.png, Dexterity.png, Posture.png, Vitality.png, Points.png, AttackSpeed.png. Each is a transparent RGBA 512x512 PNG, alpha-trimmed and normalized so the longest opaque dimension occupies92% of the canvas (approximately4% clear padding each side). Originals are preserved in Library/ProgressionArt/Originals and in the image tool's generated_images directory. Mechanical crop/export used System.Drawing; no semantic painting or recoloring was applied.

## Prompt set

Each icon was generated with the common prompt below plus its subject sentence, with transparent_background=true:

Use case: stylized-concept. Asset type: production game UI icon, individual transparent PNG. Style: premium polished Roblox simulator upgrade menu, simple chunky 2D cartoon game icon with a VERY thick near-black dark navy outer outline and a thin darker internal outline, juicy saturated colors, smoothly shaded bevels, slightly toy-like volume, a few crisp white glossy highlights. Strong readable silhouette at100px and40px. Centered standalone icon, facing the viewer with slight three-quarter dimensional depth. Fill about80 percent of the square canvas with generous clean transparent padding. True transparent alpha background, no drop shadow outside silhouette, no backdrop, no frame, no panel, no labels, no text, no decorative particles, no logos, no watermark. Avoid pixel art, realistic photography, fine texture, strokes outside the one icon. Keep the art crisp, charming and cohesive with the other attribute icons in this set.

- Strength: two crossed heroic short swords forming a strong X, thick luminous pale lavender silver blades, bright golden yellow guards and handles, small dark-plum grip sections.
- Dexterity: one energetic cyan-blue sneaker with a bright white sole and laces and a small white feather wing attached at its ankle, three-quarter side view, toe pointing left, one cohesive shoe.
- Posture: one upright royal purple shield with a pale silver beveled rim and rich luminous violet center, stylized broad defensive shield silhouette.
- Vitality: one big glossy raspberry pink and red heart, chunky full silhouette, bright pink dimensional bevel and a small white highlight near the upper left.
- Points: one glowing golden four-point upgrade star with four broad tapered points, orange dimensional bevel, lemon-yellow center, one small upper-left white gloss highlight.
- AttackSpeed: one bold zigzag lightning bolt, luminous golden-yellow face, warm orange dimensional bevel, centered dynamic diagonal silhouette.

## Reuse and font

The row and sidebar should reuse the same icon sprites. No changes were made to Layer Lab assets or their importers. The existing Assets/Feel/MMTools/Demos/MMTween/Fonts/Lato/TTF/Lato-Black.ttf was verified through its cmap to support the required Cyrillic text, Ё/Й, digits, multiplication sign and right arrow. Layer Lab's LilitaOne lacks those Cyrillic glyphs.

Suggested import: Sprite, alpha transparency enabled, max texture size512, mipmaps off, bilinear. The main author owns actual Unity import/atlas settings and editable UI prefab wiring.
