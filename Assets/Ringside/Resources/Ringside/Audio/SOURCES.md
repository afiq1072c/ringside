# Match audio (procedurally synthesized)

Every file here was synthesized from scratch on 2026-12-20 with `Tools/AudioGen/synth_sfx.py` (Python, numpy, scipy,
ffmpeg for the mp3 encode). No samples, recordings or third-party audio are used, so the project owns these outright
(no licence obligations, commercial use fine). They replace earlier ElevenLabs free-plan sounds, which had no
commercial licence. Same filenames and similar lengths and levels as before, so MatchAudio is unchanged.

| File | Length | How it is made |
|---|---|---|
| bell.mp3 | 2.5 s | Ring bell, three strikes. Seven inharmonic bronze partials with individual decays and beating pairs, a noise click on each strike, short room reverb. |
| impact_heavy.mp3 | 1.5 s | Body slam. Pitch-dropping sine thump (~50 Hz), band-passed noise body, high-passed mat slap and crack, soft saturation, small reverb. |
| impact_light.mp3 | 0.6 s | Same recipe, higher thump, shorter decays, lower level. |
| crowd_murmur_loop.mp3 | 10 s | Loop. 60 band-passed noise "voices" (120 to 1100 Hz) with slow independent amplitude modulation plus a low wash, vowel-ish formant colour, decorrelated stereo, equal-power crossfaded so the loop is seamless. Distant (raised 14 dB on 22 Dec so it can be heard). |
| crowd_roar_loop.mp3 | 10 s | Loop. 110 noise voices (180 to 2800 Hz), slow swelling envelope, formant colour, soft saturation, seamless crossfade. |
| nearfall_gasp.mp3 | 3 s | Crowd "ooh". 40 detuned glottal-style voices with vibrato through formant filters (about 300, 800 Hz) plus a breathy inhale hiss, swelling then fading. |
| finisher_sting.mp3 | 3 s | Brass-style hit. A-minor stack of detuned saws, fast filter-opening envelope, sub boom and noise transient, soft clip, hall reverb. |

Seeded RNG, so re-running the script reproduces the same sounds.

The story's sounds, made in code by Tools/AudioGen/synth_story.py (seeded too): story_phone.ogg (four rings of a wall phone),
story_fall.ogg (a body on the mat, then one bell), story_snap.ogg (a kite string), story_wind.ogg, story_rain.ogg, story_room.ogg (an empty room) story_clock.ogg (a kitchen at night) and story_van.ogg (the back seat of a van) (loops).
