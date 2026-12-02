# Art manifest (menus and cutscenes)

All images in this folder are **PLACEHOLDERS** until the final art is ready.
To use final art, overwrite each file in Explorer with the same file name and keep its `.meta` file. Every scene and prefab reference then updates automatically.
New files get crisp pixel import settings automatically (`PixelArtImportRules.cs`: point filtering, no compression, no mipmaps).

## UI/ (sprites, 25 pixels per unit = 4x at 1920x1080)

| File | Placeholder size | Use | Notes |
|---|---|---|---|
| `menu_background.png` | 480x270 (16:9) | Main menu background | Shown full screen (4x at 1080p). Keep the centre column calm, because the title sits in the top 300 px and the buttons in the middle third. |
| `button_normal.png` | 32x16 | Button, normal state | 9-slice, border 3 px on every side |
| `button_highlighted.png` | 32x16 | Button hovered or selected | 9-slice, border 3 px. It must be clearly different from normal, because it is the visible keyboard and mouse selection. |
| `button_pressed.png` | 32x16 | Button pressed | 9-slice, border 3 px |
| `button_disabled.png` | 32x16 | Button disabled (Continue with no save) | 9-slice, border 3 px |
| `panel.png` | 24x24 | Pause panel, cutscene frame, caption box | 9-slice, border 5 px |
| `icon_pause.png` | 12x12 | Pause button icon | Drawn at 48x48 (4x) |
| `icon_select_arrow.png` | 6x7 | Selection marker next to the selected button | Drawn at 30x35 |

If final UI art comes at full resolution instead of low-res pixel art, set Pixels Per Unit to 100 and update the 9-slice borders in the Sprite Editor.

## Cutscenes/ (sprites, 16:9)

Each shot is displayed in a 1440x810 frame: exactly 3x at 1920x1080 and 2x at 1280x720. 480x270 art is therefore always pixel-perfect.
Larger 16:9 art such as 1440x810 or 1920x1080 also works (Preserve Aspect is on). The caption is drawn in a separate box below the image, so the whole image stays visible.

| File | Shot | Caption (editable in the scene's CutsceneController) |
|---|---|---|
| `opening_01_march.png` | The colony heads toward the ocean; the two friends walk side by side | The colony marches toward the ocean. Two best friends waddle side by side, as always. |
| `opening_02_blizzard.png` | The storm intensifies; snow hides the path | The wind howls. A snowstorm swallows the path, and the colony can barely see ahead. |
| `opening_03_avalanche.png` | An avalanche separates the two penguins | With a deafening roar, an avalanche crashes down between the two friends. |
| `opening_04_search.png` | The hero leaves the colony's route to search | When the snow settles, his friend is gone. He leaves the colony's route and sets off to search. |
| `ending_01_thanks.png` | The colony thanks the hero on the beach after the seal is defeated | Back on the beach, the seal is beaten. The whole colony gathers to thank their brave hero. |
| `ending_02_silence.png` | He asks about his friend; the penguins fall silent and exchange looks | "Where is my friend?" he asks. The penguins fall silent and exchange looks. |
| `ending_03_reveal.png` | The missing friend emerges from the colony | Then the crowd parts, and his missing friend steps out from the colony. |
| `ending_04_reunion.png` | The two friends hug by the ocean | Together again at last, the two friends hug by the ocean. |

Character reference in the placeholders: the hero wears a red scarf and the friend a teal scarf. Replace them with the team's penguin sprites.

## Fonts/

`PolarPixel.ttf` is an original 5x7 pixel font made for this project. It is imported as "Hinted Raster", which gives hard pixel edges.
Use font sizes that are multiples of 10 (30, 40, 50, 80, 120) for whole-pixel glyphs at 1920x1080.
