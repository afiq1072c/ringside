# Cinematic stills (Kling AI)

Location: `Assets/Ringside/Resources/Ringside/Cinematics/` (loaded at runtime with
`Resources.Load<Texture2D>("Ringside/Cinematics/<name>")`, see `Scripts/UI/Cinematics.cs`).

480x270 stills for intro, training, tier-up, The Fall and title-win scenes.
Generated with Kling Image 4.0 on 2026-12-19, then cropped, downscaled and snapped
to the colours used by the pixel painters with `Tools/kling_pixelate.py`.

Import: Sprite, Filter Mode Point, Compression None, no mipmaps, PPU 16. `Scripts/Editor/CinematicsImporter.cs`
(AssetPostprocessor) applies this to everything in this folder, and the runtime loader also forces
`FilterMode.Point` because the repo ships no .meta files. They are animated in-engine (slow Ken Burns
pans, embers / camera flashes / rain / confetti particles), never as video. Timings and sizes: `Balance.UI.cs`
(`UiCine*`, `UiIntro*`, `UiTrain*`, `UiRain*`, `UiEmber*`, `UiFlash*`).

| File | Where it appears |
|---|---|
| walk_to_curtain, intro_entrance, title_arena | boot intro (`IntroScreen`), in that order; embers on intro_entrance, camera flashes + logo slam on title_arena |
| title_arena | also the title screen background (slow drift, darkened) |
| train_weights | training flash card for Power / Toughness; default Training tab header |
| train_ropes | training flash card for Speed / Stamina |
| train_sparring | training flash card for Charisma and the Presence action |
| tier0_backyard … tier3_stadium | tier-up (PROMOTION) celebration backdrop and the tier intro card backdrop |
| the_fall | The Fall screen background, with pixel rain, under the red tint |
| title_win_raise | TITLE_WIN celebration backdrop (with confetti) |
| title_win_kneel | TOURNAMENT_WIN and COMEBACK celebration backdrop |

## Watermarks

The free Kling tier stamps a small "AI" tag top-left and/or a "KlingAI" logo bottom-right on 7 of the 13 stills
(8 marks in all):

| File | Marks |
|---|---|
| intro_entrance | "AI" top-left |
| tier0_backyard | "AI" top-left |
| train_weights | "AI" top-left |
| the_fall | "KlingAI" bottom-right (large) |
| tier3_stadium | "KlingAI" bottom-right (large) |
| walk_to_curtain | "KlingAI" bottom-right (large) |
| title_arena | "AI" top-left (small) + "KlingAI" bottom-right (small) |

Clean: tier1_indie_hall, tier2_tv_studio, title_win_kneel, title_win_raise, train_ropes, train_sparring.

The mark rects live in `Cinematics.Marks`. `StillView` solves every frame so they stay outside the visible window:
each mark is cleared along its thinner axis (intro_entrance is forced to crop top/bottom so both pyro columns stay
in), the shot zooms in as far as needed (never below 1.06) and its centre is clamped. So no pan, aspect ratio or
window size can show a mark. Soft corner vignettes sit on top. If the stills are ever regenerated without marks,
remove their entries from `Cinematics.Marks`.
