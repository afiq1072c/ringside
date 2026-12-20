# Cinematic stills (Google Flow)

Location: `Assets/Ringside/Resources/Ringside/Cinematics/` (loaded at runtime with
`Resources.Load<Texture2D>("Ringside/Cinematics/<name>")`, see `Scripts/UI/Cinematics.cs`).

480x270 stills for intro, training, tier-up, The Fall and title-win scenes.
All 13 stills were made in Google Flow on 2026-12-20 (no watermark) as one matching pixel-art set; they replace
the earlier Kling-made stills, so no Kling output ships any more. Full-size sources and the older
backyard alternates: /mnt/project-files/ringside/media/flow/pixel_scenes/. All were then cropped, downscaled and snapped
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

(Historical, the shipped stills are no longer Kling.) The free Kling tier stamps a small "AI" tag top-left and/or a "KlingAI" logo bottom-right. Historical note (no longer applies, every still is
now Google Flow): before the replacements, 4 of the 13 Kling stills carried a mark:

| File | Marks |
|---|---|
| tier0_backyard | "AI" top-left |
| train_weights | "AI" top-left |
| the_fall | "KlingAI" bottom-right (large) |
| tier3_stadium | "KlingAI" bottom-right (large) |

Clean Kling (historical): tier1_indie_hall, tier2_tv_studio, title_win_kneel, title_win_raise, train_ropes, train_sparring.

Kling stills are switched off in game (`Balance.UiCineShowKlingStills = false`, afiq did not want the credit shown): screens fall back to their painted art until each still is regenerated without Kling. Kling's terms (sections 4.5 and 3.1(b)) require its outputs to keep the Kling mark or carry a "made with Kling AI"
credit, and bar altering them to remove it. So the framing no longer crops the marks out
(`Balance.UiCineCropWatermarks = false`), and every `StillView` of a Kling still (`Cinematics.IsKling`) shows a visible "Made with Kling AI" credit in its
bottom-left corner. The mark rects stay in `Cinematics.Marks` for reference. If the stills are replaced with clean
paid-plan copies or other art, revisit both.
