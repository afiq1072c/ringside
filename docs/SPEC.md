# Ringside: design spec (from the project owner)

Unity 6 (project uses 6000.7.1f1), C#, PC standalone, 2D, cartoon style, single-player, no backend. Versioned JSON saves to Application.persistentDataPath with rolling backups.

Owner decisions since the spec was written:
- Build all milestones straight through (no stopping between milestones).
- Tier stat caps stay as written (T0 ±30% ... T3 ±15%). Underdog tests assert realized rate within 5% of the formula value per tier (T0 ≈20%, T3 ≈35%), NOT the original 25-40% / 20-35% bands (they contradicted the caps).
- Project uses the NEW Input System only (activeInputHandler = 1). Never use UnityEngine.Input. UI = UI Toolkit built from code (no UXML assets needed), or IMGUI only for debug.

## Core concept
Player is the MANAGER of ONE wrestler. Name them, pick a placeholder look variant, pick an archetype (Powerhouse / Technician / High-Flyer / Showman: biases starting stats and trait pool). Train them, book matches, manage career, WATCH ~7 minute simulated matches (1x; 2x/3x/Skip on the speed bar) with cartoon visuals, commentary and juice. Climb from BACKYARD (Tier 0) through regional indies (1), mid-size promotion (2), to big NJPW-style promotion (3). Singles, tags, tournaments, championships.

OPTIONAL YOUNG LION START (added 22 Dec): the rookie can begin in a dojo. Seniors mostly beat them, losses cost nothing, match quality earns respect, and graduation (respect, or week 40 at the latest) opens the normal career with a popularity head start. No offers, titles or falls until then. Older saves have it off.

CAREER IS INFINITE: no week cap, no game over. Cycle: rise → peak → fall → climb back → rise again. Fall is telegraphed and player-chosen. Climb back is FASTER ("Been There" bonus), VISIBLY FELT, and MECHANICALLY DIFFERENT. Fall cycle 1 = age/injury, cycle 2 = scandal, cycle 3 = OPTIONAL torch-passing to a protégé (Mentor/Legacy mode; player may DECLINE and keep going as stubborn veteran).

## Match simulation (DONE: Assets/Ringside/Scripts/Sim/MatchSimulator.cs)
Pure C#, seeded System.Random, tick-based (~2s/tick, 150–210 ticks), momentum 0–100 per wrestler decaying to 50 at 0.5/tick (paused in near-fall windows), phases (Opening, Control, Comeback, NearFallWindow, FinishWindow), initiative Speed-weighted, small momentum shifts 1–8, finishers only when momentum > 70 and roll succeeds, pin only if defender momentum low else kickout. Ends by pinfall/submission only. Stat cap: winProb = 0.5 + clamp(statDiff*k, ±cap), cap by tier 30/25/20/15%, k = cap/50. Streak breaker N=6 / M=3, never more than 8 consecutive ticks. Crowd intensity channel (one formula, four consumers: audio, quality, visuals, commentary). Events: OnTick, OnInteraction, OnMomentumChange, OnNearFall, OnFinisher, OnKickout, OnTag, OnHotTag, OnPin, OnMatchEnd, OnCrowdIntensity, OnMove(moveName, hitFrame). Tag matches on the same engine (legal wrestler, tags, hot tags, double-team finishers, partner chemistry, strategy StartStrong/SaveHotTag, finish OwnFinisher/DoubleTeam). "Replay" = rerun same config + seed (+ recorded interventions).

## Match Quality: THE 5-STAR FORMULA (exact)
Match Quality = clamp(PreMatchHype + InMatchPerformance, 1.0, 5.0), display rounded to nearest 0.5.

Pre-Match Hype (0–2.0), computed BEFORE the match and SHOWN on the Tale of the Tape:
- Rivalry heat (0.7): 0.7 * (rivalryMeter/100). Tag matches use the hotter opponent's meter.
- Stakes (0.6): Title 0.6, Grudge 0.6, Tournament semifinal+ 0.4, Tournament early 0.2, Standard 0
- Crowd investment (0.5): 0.5 * (tierCrowd/100) * (avgPopularity/100)
- Career moment (0.4): 0.4 if a flag is set (first title shot, post-injury comeback, final match, tier debut, rival returns); only ONE counts
Sum, clamp [0, 2.0].

In-Match Performance (0–3.0), from the event log:
- Internal logic (0.6): SELLING DEBT — big hits add debt, rest holds/restarts reduce it. Low debt at finish = high score. CALLBACK BONUS +0.2 if an established trait fired and mattered; TRAIT IGNORED −0.2 if a trait should have fired and didn't (e.g. Glass Cannon in a long brawl with no payoff).
- Shape (0.8): VARIANCE SLOPE, not raw variance. Momentum variance per phase; ideal = low early → rising mid → peak in finish window; score the slope. Plus NEAR-FALL COUNT (0–4 capped): each +0.15, DIMINISHING after 3 (kickout-spam penalty).
- Crowd investment (0.5): read the crowd intensity channel (already computed by the sim).
- Finish payoff (0.7): finisher +0.3; finish out of a near-fall exchange +0.2; comeback finish (winner had LOWER momentum in prior 10 ticks) +0.2; call-back finisher (kicked out of earlier, hit again) +0.2; sudden squash with no prior near-fall −0.3.
- Novelty/execution (0.4): VARIETY 0.4 * min(1, distinctEventTypes/8) over (tag, hot tag, finisher, near-fall, counter, reversal, comeback, signature). CHEMISTRY BONUS +0.1 if wrestlers have history.
Sum, clamp [0, 3.0].

Sanity tests (NUnit): 1) squash in empty backyard ≈ 1.0★; 2) two strangers, mid-size promotion, decent match ≈ 2.5★; 3) hot rivalry title match, big promotion, great match with call-back finisher ≈ 5.0★; 4) same as 3 but sudden squash finish loses ≥ 0.5★ (≈ 4.0★). 5★ must be RARE.

Quality feeds popularity/prestige, commentary, Tale of the Tape, Highlights Reel.

## Tag partner relationship
Trust/loyalty meter: builds with shared wins, drops with losses where you don't tag them in; feeds storylines: partner betrayal → rivalry; loyal partner → tag-title run; injured partner → carry-the-team arc.

## Wrestler data
Template = ScriptableObject WrestlerData: name, 5 stats (Power, Speed, Toughness, Charisma, Stamina 1–100), age, 2–3 traits (Comeback Kid, Glass Cannon, Crowd Favorite, Iron Will, Showman, Veteran, Mentor...), named finisher, named signature move (display + animation only: the sim keeps the archetype signature for odds; blank = an archetype default from the name, e.g. "Mulli-Slam"; old saves get the default on load), sprite refs, partner chemistry profile, 2–3 NARRATIVE traits (hometown, dream, fear, signature taunt) surfaced in commentary/news/events, not mechanical. Ship 8 preset opponent templates + the player's configurable wrestler.

STARTING TRAITS (new career screen): after the archetype, the player picks ONE starting trait from three offered by that archetype (Career/StartingTraits.cs; default = the first, the trait every rookie of that archetype had before the pick, so CareerOptions.StartingTrait = None keeps old behaviour). A trait the archetype doesn't offer falls back to the default (veteran/legacy traits stay gated). All effects are small, roll-free arithmetic in the match sim (numbers in Balance.cs TRAITS and Balance.Traits.cs), fire a TraitFired event with commentary, and in 60-vs-60 mirror matches move the holder's win rate by only a few points (about the size of Iron Will):
- Powerhouse: Iron Will (default: −8 pin threshold, kicks out when others stay down) / Brute Force (landed Power moves cost the defender ×1.15 momentum) / Juggernaut (while level or ahead on momentum, hits cost ×0.8).
- Technician: Veteran (default: ×0.7 selling debt) / Submission Specialist (a landed submission finisher gets +6 on the pin threshold: harder to reach the ropes) / Counter Wrestler (countering a missed move gives ×1.3 momentum).
- High-Flyer: Comeback Kid (default: ×1.35 gains below 30 momentum) / Daredevil (landed big moves ×1.2 gain; a missed big move costs ×1.5 of the usual self-loss) / Springboard Artist (+4% hit chance on Speed moves).
- Showman: Showman (default: ×1.6 taunt gains) / Crowd Favorite (+1 gain with crowd ≥ 60) / Mic Worker (a landed taunt also costs the opponent 0.6× a normal hit's loss).
Trait enum values are stored as ints in saves: new traits are APPENDED after RingGeneral, never inserted, so old saves load unchanged.
CRITICAL: all MUTABLE career state (tier, popularity, prestige, confidence, wear-and-tear, legacy, age, been-there flags, rivalry meters, contracts, match history, narrative traits, notableHistory set, milestone flags) lives in PLAIN C# [Serializable] classes, NOT ScriptableObjects. Static definitions only in ScriptableObjects. No state bleeding between saves.

## Career & world (CareerManager.cs, WorldState.cs: 100% pure C#)
Week-tick = one player action: Train, Rest, Rehab, Presence (promo folded into training), Accept/Decline Booking, Resolve Event, Skip Time. Calendar rolls forever.

Tiers: 0 Backyard (no crowd/pay, high variance, low prestige, LAWLESS: chaos, unpredictable opponents, no contracts). 1 Regional Indies (small crowds/pay, weekly shows, local titles, PERSONAL: promoters know your name). 2 Mid-size (TV deal, roster, mid-card title, tag division, SPONSORS AND SCRUTINY, ratings matter). 3 Big Promotion (G1-style round-robin, Super-Juniors-style bracket, World Championship, MEDIA, POLITICS, EXPECTATIONS). Each tier plays differently.

Calendar: 3–4 annual events per tier (G1-style tournament ~every 40 weeks, "Road to the Title" arc, "Big Show"), recurring.
Advancement: popularity (0–100 per tier) + global prestige + match quality. Higher tiers send OFFERS when you qualify. Tier 3 requires high prestige + tournament or title win at tier 2.
Offers: generated when (a) qualified AND (b) per-tier offer-rate roll passes AND (c) no pending offer from that promotion. 1–2 week expiry. A title shot earned by winning a #1 contender match is the exception: it waits 4 weeks, and does not run down while injured. Max 3 concurrent. SAFETY-NET generator fires ONLY when zero offers exist.
Match types: Singles, Tag, Tournament, Title (when #1 contender or champion), Grudge. Stipulations Standard/Title/Tournament/Grudge ONLY.
Contracts: sign for N weeks. At expiry re-offer (performance) or release. Breaking early = prestige hit + cooldown. Release = SOFT FALL (drop a tier, "released" narrative beat), not a full Fall.
Career clocks (ONLY two in v1): Age (slow decline past ~35, faster past ~40); Wear-and-tear (per hard match; serious injury = skipped weeks + reduced stats until rehab). NO popularity decay, NO promotion patience in v1.
Title reigns: TITLE PRESTIGE 0–100, starts 50; each successful defense +5 (+10 if quality ≥ 4★); weak defense (opponent popularity below threshold, or quality ≤ 2★) −5; losing sets "vacated" flag affecting next champion's starting prestige.
Marked Man: first 3 wins in a row at a tier → flag: opponent difficulty +1 tier for next 2 matches, one higher-tier offer blocked; clears after a loss or 4 weeks.

Rivalries: meter 0–100 per pair: +15 per meeting, +10 title match, +5 promo callout, −10 clean handshake. At 100 a one-time GRUDGE MATCH unlocks (boosted quality, permanent resolution, meter resets, history flag). Boosts crowd heat and quality, rivalry commentary, Fall-cycle narrative. Per-pair lightweight match history. Rivalry History mini-screen: head-to-head W–L, best match, last match, current meter.

The Rival (parallel arc): rival wrestler climbs on the same week tick with abstracted progression (no full sim), loosely coupled to player tier (±1), a player fall does NOT drop the rival. Rival title wins logged to news. Plus a rival MANAGER or PROMOTION who antagonizes you.

## Fall cycle & ANTI-ANNOYANCE RULES (hard constraints)
1. Every fall TELEGRAPHED: warning at START of a week; player has that week's action to respond.
2. Every fall is a CHOICE: 2–3 options, never a random rug-pull.
3. Floor is SOFT: max one tier drop per fall; keep stats, name, legacy.
4. Comebacks FASTER: Been There bonus on prestige gain re-climbing a reached tier (~40–60% faster). Store been-there tier flags.
5. SURFACE THE COMEBACK: visible "Veteran's Resolve" indicator, commentary lines, VISIBLY SHORTER progress bar on second climb.
6. NO SPIRALS: confidence, momentum, losing streak have hard floors; streak-breaker extended to career RNG.
7. Player ALWAYS has a next move: SAFETY-NET priority list (1) Tier-1-or-lower indie booking, (2) training, (3) rest, (4) flavor event. Test asserts ≥1 always available.
8. Falls dramatic, not punishing; unlock content (Veteran/Mentor traits, comeback storylines, "one last run").
9. NEVER hard-ends.
10. THE COMEBACK IS A DIFFERENT GAME: on the second climb unlock VETERAN TRAITS (Old Lion: +10% momentum below 20%; Ring General: reduces opponent finisher chance), OLD RIVALS RESURFACE (history flag, Grudge rematches, "prove it" title shots), MENTOR OPPORTUNITIES (take a protégé: new action), THE WORLD REMEMBERS YOU (notableHistory set: former champion per tier, tournament wins, grudge resolutions, rivalries; commentary/news slots {formerChampionLine}, {returningLine}; promoters pay better, expect more). Must NOT appear on the first climb.

Fall presentation: FULL-SCREEN event: TITLE ("THE KNEE"), short prose paragraph, options, CONSEQUENCE PREVIEW ("Rest: lose 4 weeks, keep stats. Fight: risk a worse injury."), framing line ("This is where legends are made."), music sting, CONFIRMATION ("Are you sure?"). The FIRST fall must tell the player the fall is the point, not a punishment.
Cycles: 1 age/injury BUILT FULLY; 2 scandal/backstage politics STUB as variant of same framework; 3 OPTIONAL torch-passing (accept → Mentor/Legacy mode; decline → stubborn veteran with escalating age/wear penalties). Each cycle adds LEGACY (permanent stat: unlocks Veteran traits, Mentor path, Hall of Fame).
Mentor mode: retire wrestler (becomes NPC with legacy stat), pick new rookie with LEGACY BONUS (a trait, a stat floor, popularity head start). Retired wrestler can appear as TRAINER NPC or RIVAL. A real mode.
Final Match arc: player can TRIGGER (age, legacy threshold, or choice) a farewell tour / last title shot / torch-pass. Optional, repeatable.
THE STORY (one storyline, told once per save by its first wrestler; Career/Story/, CareerManager.Story.cs, Animation/Core/Cinematic/StoryScenes.cs + StoryArt.cs, UI/StoryPlayer.cs): the player's wrestler is the child of Theo Vance, "the Red Kite", who died at the Grand Dome in front of the chair he kept for his tag partner: the manager, who tells the story and is never shown. The antagonist is Silas Crane, who said "One more match", and lied about a phone call. Eleven chapters: The Red Kite (START GAME: slow fade to black, then the opening, ending on "What do I call you?"), The Boots (before the first match), Learn to Fall (after it, won or lost), The Man in the Good Suit (Tier 1), The Empty Chair (Tier 2), One More Match (the first fall, or a bad night some weeks after), The Boy from Greenwich (Tier 3), The Phone Call (6 weeks later), The Last Night and Ringside (around the Showdown, won or lost), The Boots, Again (when that wrestler retires). It needs the career to move, never to be won; the Showdown first catches up on anything untold. Rules for new text: the wrestler is always called by name (no he/she), the past is grey with only red left, no voices, the kite line is said twice only. The hub's story card shows the next goal and replays every chapter seen. Preview any chapter as a film with sound: Tools/PixelPreview, `-- outDir storyfilm Prologue` (`storyshots all` for contact sheets).

THE SHOWDOWN (final-antagonist match, Career/ShowdownRules.cs, ShowdownScript.cs, CareerManager.Showdown.cs; tunables Balance.Showdown.cs): the climactic meeting with The Rival, once per Rival (a new generation's new Rival gets their own). It is whichever comes FIRST of: a title match against The Rival at Tier 3; the rivalry's one-time Grudge Match against The Rival at Tier 3; the Final Match when its opponent is The Rival; or a booking the career makes itself after 30 match-weeks at Tier 3 with The Rival there (never during a fall, a farewell run or a tournament, never while The Rival is hurt), so it always happens in a normal career. The match is flagged PendingMatch.IsShowdown (career-moment hype +0.4, settles the rivalry like a Grudge Match, +1 legacy, +1 more for a win; losing is never punished beyond a normal loss) and is always watched even on a quick week. Cutscene: after the Tale of the Tape, a skippable (click/Space/Enter = next beat, Esc or Skip = end) 6-beat sequence over pixel stills with camera moves (arena, The Rival's taunt, Silas Crane's words, your line from the ringside chair, your reply, face-off card with records and head-to-head) over the song, which keeps playing through both entrances instead of the entrance themes; the normal match bed starts at the bell. After the match, the first career plays the story's ending (chapter "Ringside", won or lost); later generations get one ending card. Lines are a data bank in Core code: one set for the story, one for later rivals. The song is Resources/Ringside/Music/final_showdown.mp3 ("Final Boss: Before It Has Begun", by afiq); if it is missing the cutscene falls back to entrance_motivation_epic_rock.

## Manager layer (light)
Train (money/energy → stat bumps, diminishing returns, tier-gated), Presence (week: small Charisma/popularity bump, tiny RNG), manage wear (rest, rehab, lighter match), choose booking, handle events.
QUICK-WEEK auto-resolve (first-class): train weakest stat, rest if wear high, accept best offer.
DOWNTIME FLAVOR EVENTS: tiny no-mechanic events (fan letter, promoter's dinner, kid at a signing, veteran advice, sponsor offer, podcast) — procedural templates.
SIMPLE MODE: auto-resolve every week, no match visuals except result + quality + highlights.
MILESTONES: MilestoneTracker (first title, 100th match, first 5★, first Grudge Match, comeback from retirement) → toast + career history.
"WHAT DID I MISS": after skip/quick-week, one-screen summary (expired offers, news, rival progress). World sim emits MissedEvents during skip.
TIER INTRO CARDS: on debut at a new tier: promotion name, vibe, champion, why it matters. One TierIntro data asset per tier, shown once.
Odds visibility: offers show opponent + difficulty tier, NOT odds. Exact odds ONLY on Tale of the Tape after booking (Monte Carlo N=200, never a stat formula).

## Visuals
Cartoon: chunky proportions (big hands, oversized heads), thick outlines, bold flat colors, 2-tone cel shading, squash-and-stretch. Placeholder shapes OK; sprite swap trivial later.
Animation: Fire Pro-style POSE-TO-POSE, code-driven, NO Animator controllers, NO DOTween for bodies (DOTween only camera/UI, optional behind RINGSIDE_DOTWEEN define). Rig of 6 parts (head, torso, armL, armR, legL, legR). POSE = local transform per part (pos, rot, scale). POSE LIBRARY per archetype as DATA (ScriptableObject or JSON): idle, windup, strike, hit-react, grapple-start, grapple-hold, thrown, down, get-up, celebrate, taunt. MOVE = sequence of (poseName, durationFrames, easing, hitFrame); e.g. Clothesline = [windup 6f, swing 3f (HIT at frame 9), follow 8f, recover 6f]. PoseAnimator (~150 lines) lerps parts between keyframes with easing. Anticipation + follow-through; torso squash on impact, stretch on windup. HIT-STOP global timer 2–4 frames on every hitFrame + impact flash + speed lines + defender knockback. SELLING: defender hit-react sequence (recoil → stagger → recover) triggered by attacker hitFrame. Sim emits OnMove(moveName, hitFrame); animator syncs hitFrame. Start ~10 poses per archetype, ~8 moves (clothesline, punch, kick, grapple, slam, dropkick, finisher, taunt). Mark SPRITE SWAP points in code.
Pose animator tests: after N frames pose fully applied; hitFrame fires impact exactly once; hit-stop freezes configured frames; selling triggers on defender.

MatchDirector: subscribes to sim events, drives visuals + audio + commentary. Momentum bars, scrolling commentary feed, match clock, a speed bar at the top of the match screen: 1x / 2x / 3x + Skip (keys 1/2/3, S; Skip = run the sim to the end, then result + highlights; first-class). Speed scales every wait, animation, camera move and crowd loop, never audio pitch; the last pick is kept in the settings for the next match (default 1x). PACING (Balance.Pacing.cs, MatchPacing): the sim stays at 150–210 ticks (~168 average, SecondsPerTick 2.0 of sim time). 1x plays at Balance.PlayRate1x = 0.80 of the old speed (afiq, 21 Dec: "the fight is too fast paced even at 1x"): the director multiplies it into the speed bar's pick (animation frames, holds, waits, camera and FX time; 2x and 3x keep their ratios, UI toasts, input and menu fades stay real-time). The broadcast clock runs at 2.1/PlayRate1x s per tick and each tick gets a beat by content (rest holds and lock-ups held longest, strikes shortest, extra for signatures/finishers/turns; overruns from pins, near-falls and outside spots are paid back), so at 1x the clock at the bell matches the watch time: normal singles about 3:45, big singles (title, grudge, tournament) about 6:15, normal tag about 6:15, big tag about 8:45 (each +-10%; SignatureAndPacingTests). The referee counts 0.95 s per number at 1x (Balance.PinCountRealSeconds). A submission hold lasts about 2.5x longer (Balance.SubmissionHoldSeconds / SubmissionRopeBreakSeconds): the referee checks the hold, the victim strains toward the ropes with a one-pixel shake, the attacker cranks in pulses, a SUBMISSION cue shows a struggle meter, then the tap or a rope break. Dynamic audio wired even with empty clips: crowd volume/pitch from crowd channel, near-fall gasp, finisher sting, title fanfare.
Tale of the Tape: two portraits, stat bars, trait icons, rivalry status, pre-match HYPE score, HONEST Monte Carlo odds (N=200).
Highlights Reel: top 5–8 events (finishers > near-falls > hot tags > big momentum swings > opening), take top 8 by priority then sort chronologically; ~30s replay with camera juice and commentary; shows stars. Each match stores top-8 highlight event indices + seed in the career save; replayable from Career History (re-run sim deterministically).
Commentary: PROCEDURAL TEMPLATES WITH SLOTS ({winner} kicks out! {traitLine}! The {crowdNoun} {crowdReaction}!). Slots: wrestler, opponent, trait, history, tier, rivalry, arena, crowdNoun, crowdReaction, notableHistory flags, beenThere flags. No-repeat-recently + slot variation. 5+ variants per event type. Also career event templates (title win, fall, comeback, rivalry beat).
World sim: promotions track champions + contender lists; abstract non-player matches; NEWS FEED (procedural templates) + ONE marquee world event per week that can cross into your career (champion injured → title shot opens; tournament slot opens). Rosters implied (opponents from templates).
Tutorial match: first match scripted-ish: separate seeded sim with RNG bias toward a comeback, FORCED near-fall at tick 80, FORCED finish at tick 140, explanatory commentary, highlight interventions ("Shout FIRE UP! now").
Difficulty: Forgiving / Standard / Harsh: fall frequency, comeback bonus, RNG variance.

## UI screens
Roster/Career (stats, age, tier, popularity, prestige, confidence, wear, legacy, traits, narrative traits, been-there flags, Veteran's Resolve indicator, career health), Booking/Offers, Training/Presence, Event/choice (fall: full-screen), World/Tier map (promotions, champions, your tier, tournaments, news, rival's progress), Tale of the Tape, Match + Highlights, Career History (timeline), Rivalry History, Hall of Fame, Save/Load (versioned + backups).

## Design constraints (do not violate)
1 No single roll decides a match. 2 Stats shift probabilities, tier caps. 3 Matches feel close (rubber banding). 4 Losses explicable from commentary. 5 Every tick visible reaction. 6 Sim pure C#, event-driven. 7 Anti-Annoyance Rules hard. 8 Comeback Is a Different Game hard. 9 CareerManager + WorldState 100% pure C#, mutable state in plain serializable classes. 10 Exact 5-Star Formula. 11 Crowd = one channel, four consumers. 12 Fall = full-screen moment with consequence preview. 13 Commentary/news/flavor = procedural templates. 14 CUT: count-outs, timeout draws, No-DQ/Cage/Iron Man, promo minigame. 15 Saves versioned + rolling backups (keep last 3, auto-backup before each week-tick). 16 Offers never show odds. 17 Promo minigame cut (Presence action). 18 Bodies pose-based, not DOTween. 19 No Animator controllers. 20 Hit-stop global timer on every hitFrame; selling is defender pose sequence triggered by attacker's hitFrame.

TUNING VIA LOGS: every balance constant is a NAMED const in Balance (partial class: Balance.cs for sim, Balance.Quality.cs, Balance.Career.cs, Balance.Animation.cs in Scripts/Sim — merged later). Never hardcode tuning numbers in logic.
SCOPE DISCIPLINE: do not add systems not listed here. No animation editor, timeline tool, ragdolls, dynamic lighting, shader library, custom UI framework, plugin system.

Career-log harness format: `Week N | Tier T | EVENT_TYPE | Detail`, e.g. `Week 12 | Tier 1 | TITLE_WIN | Won Regional Title vs. "Mad Dog" Mulligan (4.5★)`. One command: `dotnet run --project Tools/CareerLogHarness`.
