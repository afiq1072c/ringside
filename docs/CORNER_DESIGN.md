# The corner: in-match shouts and stance

> Cut from the game. The panel, buttons and tutorial hint were removed; only the sim hooks below remain, so that old replays with recorded calls still match.

The player is the wrestler's manager. During a match they stand in the corner. The corner is **optional**: a match with
no input plays exactly as it did before (the sim makes no extra rolls, so the log stays the same byte for byte).

## The problem with the old panel

There were three big stacked buttons over the arena: Pep Talk, Call the Finish and Tactics.

- "Call the Finish (wait...)" was a dead button for most of the match.
- Tactics cycled through Balanced, Aggressive and Defensive with no word on what each one did.
- A pep talk added one line of commentary and a big banner, and nothing else.

The player had no reason to look at the panel and got no feedback when they used it.

## What the player can do, and when

The panel sits in the bottom-left corner and is about 440 x 200 px. It holds four contextual shouts in a 2x2 grid and a
stance toggle. Each shout is a real button. It has a key cap, charge pips and a status line that says why it is or isn't
available right now.

| Shout (key) | Lit when | Charges | Sim kind |
|---|---|---|---|
| **FIRE UP!** (P) | Always while charges are left. It pulses ("THEY NEED YOU") when your wrestler is being worked over in the heat or trails by 10+ momentum. | 2 | `PepTalk` |
| **GO FOR THE FINISH!** (F) | Only when it can matter: the finish window is open, the finisher tease is out of the way and your wrestler is within 8 momentum of the finisher threshold. It pulses "READY NOW". Before then it counts down ("OPENS IN 0:42") or reads "BUILDING UP". | 1 | `CallFinish` |
| **WATCH THE COUNTER!** (C) | The opponent is building to a finisher: the near-fall stretch, the tease is done and they are near the finisher threshold. It pulses "THEY'RE BUILDING". | 1 | `Brace` |
| **WORK THE ARM / LEG / BACK / NECK!** (W) | Your side controls the heat and has a target body part. The button names the part the sim picked. Otherwise it reads "WHEN ON TOP" or "AFTER THE CUT-OFF". | 1 | `WorkPart` |
| **Stance** (T cycles) | AGGRESSIVE / BALANCED / DEFENSIVE as a 3-way toggle. A one-line effect shows under it. A change locks the stance for 6 ticks. | free | `Tactics` |

Stance lines:
- AGGRESSIVE: "More big moves. Hits harder, leaves openings."
- BALANCED: "Let them wrestle their match."
- DEFENSIVE: "Rest holds. Absorbs damage, less offense."

Five charges and a stance make the corner a set of decisions, not a button to mash. Each shout has a moment when it is
right. A shout spent early is gone.

## What each action does in the sim

Every effect is a small, time-boxed bias on rolls the sim already makes. The values live in `Balance.cs` under
INTERVENTIONS, and the code is in `Sim/MatchSimulator.Corner.cs`.

- **Fire up!** Your wrestler gains +6 momentum, or +9 when behind on momentum. Your side also gets a 5-tick **rally**:
  +0.08 initiative. During the heat, a rally makes a hope spot more likely.
- **Go for the finish!** For 8 ticks, your finisher-attempt chance is +0.25 and your finisher is 0.10 harder to counter.
- **Watch the counter!** For 8 ticks, the opponent's finisher-attempt chance is halved and their finisher is 0.10 easier
  to counter. It can still come, and it can still land.
- **Work the [part]!** For 12 ticks, the heat's body-part damage is x1.75. For the rest of the match, the payoff caps on
  that part are x1.3: the attempt bonus, the counter reduction, the pin threshold and the selling.
- **Stance**
  - Aggressive: big moves are 1.5x as likely, big moves hit 0.04 less often, hits you land take x1.15 momentum and hits
    you take cost x1.08.
  - Defensive: rest holds are 1.8x as likely, hits you land take x0.88 and hits you take cost x0.90.
  - Balanced: no change.

### Bounds

These are tested in `Tests/EditMode/Sim/CornerTests.cs`.

- Charges and context are enforced **in the sim**, not only in the UI. Spamming every shout every tick still applies at
  most 2 / 1 / 1 / 1, and only in context. Stance changes respect the cooldown.
- A greedy corner that uses every shout the moment it is lit, plus one stance from the bell, measured over 3000 matches:

  | Matchup | No corner | Greedy corner |
  |---|---|---|
  | Even match | 50% | about 58% |
  | 40 vs 90 underdog | 26% | about 31% |

  Defensive helps an underdog a little more. Aggressive hurts an underdog and is neutral in an even match. The test
  asserts that the shift is at most 12 points (`Balance.CornerMaxWinShift`) and that a 40 never becomes the favourite
  against a 90. No corner input can guarantee a win.
- The tier caps (T0 ±30 … T3 ±15) and the underdog-vs-formula calibration are unchanged. They are measured with no
  input, and no input means no change.

### Replays

The `Intervention` events stay the single record of what happened, just as before.
- `MatchDirector` records each press at `CurrentTick + 1`, the tick the sim applies it.
- `CareerManager` stores the applied `Intervention` events (`Kind`, `Team`, `Tick`, `Arg`).
- Replay re-schedules them with `ScheduleIntervention`, which gives an identical log. This holds for every kind (test:
  `Replay_ReproducesEveryCornerKind`).
- An event's `Value` carries the stance for `Tactics`, the momentum lift for `PepTalk` and the body part for
  `WorkPart`. Only `Tactics` reads it back as `arg`.

Older saved records that called the finish more than once in the window will diverge on replay, because there is now one
call per match. The sim changes from match to match anyway.

## How the player knows it worked

1. **On press**, in real time: a click sound and a speech bubble above the panel with the shout in Bebas on paper with an
   ink border ("FIRE UP! YOU GOT THIS!", "HIT IT NOW! END IT!", "STAY ON THE ARM!", and so on), with the line "your
   corner to <name>".
2. **When the sim applies it** (the next tick):
   - The wrestler turns to their corner before the exchange. They fist-pump (the Taunt pose) for Fire up and Go for the
     finish, and take a quick look for the rest. This lasts about 0.45 s at 1x and scales with speed.
   - The crowd pops: audio, plus an arena flash for Fire up.
   - The booth calls it. CommentaryBank has `intervention.PepTalk`, `CallFinish`, `Brace`, `WorkPart` and `Tactics`
     lines, six variants each.
   - A floater rises under your momentum bar: "+9 MOMENTUM", "FINISH CALLED", "ON ALERT", "TARGET: ARM" or the stance
     name.
   - The button pops.
3. **While it lasts:** a gold bar drains along the bottom of the button ("RALLYING", "CALLED", "ON ALERT", "ON THE
   ARM"). The pips show the charges left, and "USED" appears when none are left.

The big centre banner is no longer used for corner shouts, because it covered the ring.

## Rules the UI keeps

- The panel never covers the ring: it is bottom-left, left of the commentary feed.
- It is hidden during the entrance (the lower-third card sits there), in replays, in highlights and as soon as Skip is
  pressed.
- It works at 1x, 2x and 3x. The pulses, bubbles and floaters run on real time.
- The keys are P, F, C, W and T, shown as key caps. They only act while the panel is up and the action is lit.
- The buttons are real `Button`s with plain text: "FIRE UP!", "GO FOR THE FINISH!", "WATCH THE COUNTER!", "WORK THE
  ARM!", "AGGRESSIVE", "BALANCED" and "DEFENSIVE". The autoplay bot sees them. In watch mode it only presses "3x".
- The tutorial highlights FIRE UP! at its hint tick and adds its own border pulse. The panel's ready glow is a separate
  outline, so the two do not fight.
