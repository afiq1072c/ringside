using System;

namespace Ringside.Sim
{
    /// <summary>
    /// The story a singles match tells. APPEND ONLY: saves store these as ints. Plain is the one fixed layout (odds, tests, tag
    /// and special-rules matches); Auto lets <see cref="MatchStories"/> choose one for these two men on this night.
    /// </summary>
    public enum MatchStory
    {
        Plain = 0,
        Auto = 1,
        /// <summary>The familiar shape, but its turns come at a different time every night.</summary>
        Classic = 2,
        /// <summary>One jumps the other at the bell: no lock-up, straight into trouble.</summary>
        Ambush = 3,
        /// <summary>The comeback comes early and is crushed. The real one is still to come.</summary>
        FalseDawn = 4,
        /// <summary>One man owns nearly the whole match, and then he doesn't.</summary>
        Domination = 5,
        /// <summary>Control changes hands again and again.</summary>
        War = 6,
        /// <summary>Short and fast from the bell.</summary>
        Sprint = 7,
        /// <summary>Holds and counters for a long time before anyone gets hurt.</summary>
        Clinic = 8,
        /// <summary>One body part decides it.</summary>
        Limb = 9,
        /// <summary>A favorite with no patience: over quickly, no comeback.</summary>
        Squash = 10,
    }

    /// <summary>What nobody saw coming. At most one a match. APPEND ONLY.</summary>
    public enum MatchSurprise
    {
        None = 0,
        /// <summary>Both land at once and both stay down: the referee counts them.</summary>
        DoubleDown,
        /// <summary>He uses the other man's own finisher.</summary>
        Stolen,
        /// <summary>A big move late, and he is up at one.</summary>
        AtOne,
        /// <summary>The finisher lands, but the part that was worked on all night gives out and the cover comes too late.</summary>
        LimbGives,
        /// <summary>Left for dead on the floor, back in at nine.</summary>
        BackAtNine,
        /// <summary>The finisher is tried in the first minutes.</summary>
        EarlyTry,
        /// <summary>A roll-up in the middle of a beating, and it is three.</summary>
        FlashPin,
    }

    /// <summary>One comeback of a story, as shares of the match length.</summary>
    public readonly struct StoryAct
    {
        /// <summary>From here the man in trouble may fire up; by Force he does.</summary>
        public readonly double Start, Force;
        /// <summary>From here it can be stopped (not used by the last act: its end is the final stretch).</summary>
        public readonly double End;
        /// <summary>True: it is not stopped, he takes over and the other man is in trouble now.</summary>
        public readonly bool TakesOver;
        public StoryAct(double start, double force, double end = 0, bool takesOver = false) { Start = start; Force = force; End = end; TakesOver = takesOver; }
    }

    /// <summary>When the turns of a match come (shares of its target length).</summary>
    public sealed class StoryShape
    {
        public double FeelingOutMax = Balance.FeelingOutMaxFraction, ShineEnd = Balance.ShineEndFraction, Stretch = Balance.NearFallStretchFraction,
                      StretchForce = Balance.NearFallStretchForceFraction, LateStretch = Balance.LateStretchFraction, HeatNearFallFrom = Balance.HeatNearFallFromFraction,
                      Length = 1.0, Damage = 1.0;
        public StoryAct[] Acts = { new StoryAct(Balance.ComebackStartFraction, Balance.NearFallStretchForceFraction) };
        /// <summary>-1 = the tier's usual.</summary>
        public int HopeSpots = -1, Chains = -1;
        /// <summary>Who takes control first (-1 = the match decides).</summary>
        public int FirstControl = -1;
        public bool NoComeback, HoldFinish;
        /// <summary>If it is the winner who comes back, nobody stops him: straight from the comeback into the finish.</summary>
        public bool ComebackHolds;
        public static readonly StoryShape Plain = new StoryShape();
    }

    /// <summary>The story of one match: chosen before the bell from the config alone, so a replay tells it again.</summary>
    public sealed class StoryPick
    {
        public MatchStory Story = MatchStory.Plain;
        public StoryShape Shape = StoryShape.Plain;
        public MatchSurprise Surprise;
        /// <summary>Where in the match the surprise is due (share of the length).</summary>
        public double SurpriseAt;
        /// <summary>The team that tries an early finisher.</summary>
        public int SurpriseSide;
        public bool Scouted;
        /// <summary>The dice the match is played with.</summary>
        public int Dice;
        /// <summary>Who wins it (-1 = open: a plain match).</summary>
        public int Winner = -1;
        public StoryPick(int dice) { Dice = dice; }
    }

    /// <summary>
    /// Chooses a match's story: from the two men, the stakes, what is between them and what the audience saw last. It changes how
    /// a match goes, never who wins it: the plain match is played first (out of sight), then the story is played with fresh dice
    /// until it ends with the same winner. So odds, training and win rates mean exactly what they did.
    /// </summary>
    public static class MatchStories
    {
        const int Salt = 0x51A7E1, DiceStep = 15485863, HoldsSalt = 0x2C0B3;

        public static bool CanTell(MatchConfig c) =>
            Balance.MatchStoriesEnabled && !c.IsTag && !c.Tutorial && c.Stipulation == MatchStipulation.Standard;

        public static StoryPick For(MatchConfig cfg)
        {
            var pick = new StoryPick(cfg.Seed) { Story = cfg.Story == MatchStory.Auto ? MatchStory.Plain : cfg.Story };
            if (cfg.Story == MatchStory.Plain || !CanTell(cfg)) { pick.Story = MatchStory.Plain; return pick; }

            var clean = cfg.WithSeed(cfg.Seed);
            clean.CleanFinish = true;
            int winner = new MatchSimulator(clean, new StoryPick(cfg.Seed)).RunToEnd().WinningTeam;
            var dice = new Random(cfg.Seed ^ Salt);
            bool main = MatchBillingRules.Infer(cfg) == MatchBilling.MainEvent;
            pick.Winner = winner;
            if (cfg.Story == MatchStory.Auto) pick.Story = Choose(cfg, winner, main, dice);
            pick.Shape = ShapeOf(pick.Story, cfg, winner, dice);
            pick.Shape.ComebackHolds = !pick.Shape.NoComeback && new Random(cfg.Seed ^ HoldsSalt).NextDouble() < Balance.ComebackHoldsChance;
            pick.Surprise = pick.Story == MatchStory.Squash || MatchSimulator.WillEndIrregularly(cfg, out _) ? MatchSurprise.None : ChooseSurprise(cfg.Showdown, main, pick.Story, dice);
            pick.SurpriseAt = SurpriseTime(pick.Surprise, pick.Shape, dice);
            pick.SurpriseSide = dice.Next(2);
            pick.Scouted = cfg.LastWinnerTeam >= 0 && !string.IsNullOrEmpty(cfg.LastFinishName) && pick.Story != MatchStory.Squash && dice.NextDouble() < Balance.ScoutedChance;
            for (int i = 0; i < Balance.StoryMaxTries; i++)
            {
                pick.Dice = unchecked(cfg.Seed + i * DiceStep);
                var r = new MatchSimulator(clean, pick).RunToEnd();
                if (r.WinningTeam == winner && !r.ForcedFinish) return pick;
            }
            return new StoryPick(cfg.Seed);
        }

        static MatchStory Choose(MatchConfig c, int winner, bool main, Random dice)
        {
            var w = (double[])(main ? Balance.StoryWeightsMainEvent : Balance.StoryWeights).Clone();
            if (c.Showdown)
            {
                var epic = (double[])Balance.StoryWeightsShowdown.Clone();
                if (c.LastStoryBetween > MatchStory.Auto) epic[(int)c.LastStoryBetween] = 0; // a last night is not last time again
                return (MatchStory)Draw(epic, dice);
            }
            var a = c.TeamA[0]; var b = c.TeamB[0];
            void Fit(Archetype t, MatchStory s, double add) { if (a.Archetype == t) w[(int)s] += add; if (b.Archetype == t) w[(int)s] += add; }
            Fit(Archetype.Technician, MatchStory.Clinic, Balance.StoryTechnicianClinic);
            Fit(Archetype.Technician, MatchStory.Limb, Balance.StoryTechnicianLimb);
            if (!main) Fit(Archetype.HighFlyer, MatchStory.Sprint, Balance.StoryQuickSprint);
            Fit(Archetype.Powerhouse, MatchStory.War, Balance.StoryHeavyWar);
            if (c.Tier == 0) w[(int)MatchStory.Clinic] *= 0.3; // nobody comes to a backyard for holds
            w[(int)MatchStory.Ambush] += Balance.StoryAmbushRivalry * Math.Min(1.0, c.RivalryMeter / 100.0);
            if (c.Stakes == Stakes.Grudge) w[(int)MatchStory.Ambush] += Balance.StoryAmbushRivalry * 0.5;
            double lead = (a.StatAverage - b.StatAverage) * (winner == 0 ? 1 : -1); // how much better the winner is
            if (lead <= Balance.StoryFavoriteGap) w[(int)MatchStory.Squash] = 0;
            else if (!main) w[(int)MatchStory.Squash] += Balance.StorySquashGapWeight * Math.Min(1.0, (lead - Balance.StoryFavoriteGap) / 8.0);
            if (lead < -Balance.StoryFavoriteGap) w[(int)MatchStory.Domination] += Balance.StoryUpsetWeight;
            // never the story they told last time, and seldom the one the player saw last
            if (c.LastStoryBetween > MatchStory.Auto) w[(int)c.LastStoryBetween] = 0;
            if (c.LastStorySeen > MatchStory.Auto) w[(int)c.LastStorySeen] *= 0.15;
            return (MatchStory)Draw(w, dice);
        }

        static MatchSurprise ChooseSurprise(bool showdown, bool main, MatchStory story, Random dice)
        {
            if (showdown) return (MatchSurprise)Draw(Balance.SurpriseWeightsShowdown, dice);
            if (dice.NextDouble() >= (main ? Balance.SurpriseChanceMainEvent : Balance.SurpriseChance)) return MatchSurprise.None;
            var w = (double[])(main ? Balance.SurpriseWeightsMainEvent : Balance.SurpriseWeights).Clone();
            if (story == MatchStory.Limb) w[(int)MatchSurprise.LimbGives] *= 2.5;
            if (story == MatchStory.Sprint) { w[(int)MatchSurprise.BackAtNine] = 0; w[(int)MatchSurprise.FlashPin] = 0; }
            if (story == MatchStory.Ambush || story == MatchStory.Clinic) w[(int)MatchSurprise.EarlyTry] = 0;
            return (MatchSurprise)Draw(w, dice);
        }

        static double SurpriseTime(MatchSurprise s, StoryShape shape, Random dice)
        {
            double r = dice.NextDouble();
            switch (s)
            {
                case MatchSurprise.EarlyTry: return shape.FeelingOutMax + 0.02 + 0.06 * r;
                case MatchSurprise.BackAtNine: return 0.40 + 0.30 * r;
                case MatchSurprise.FlashPin: return 0.45 + 0.15 * r;
                case MatchSurprise.DoubleDown: return shape.Acts[shape.Acts.Length - 1].Start + 0.04 + 0.18 * r;
                default: return 0;
            }
        }

        static int Draw(double[] w, Random dice)
        {
            double total = 0; foreach (var x in w) total += x;
            double r = dice.NextDouble() * total;
            for (int i = 0; i < w.Length; i++) { if (w[i] <= 0) continue; r -= w[i]; if (r <= 0) return i; }
            for (int i = w.Length - 1; i > 0; i--) if (w[i] > 0) return i;
            return 0;
        }

        static StoryShape ShapeOf(MatchStory story, MatchConfig c, int winner, Random dice)
        {
            double In(double lo, double hi) => lo + (hi - lo) * dice.NextDouble();
            var s = new StoryShape();
            void End(double stretch) { s.Stretch = stretch; s.StretchForce = stretch + 0.07; s.LateStretch = Math.Max(s.StretchForce, Balance.LateStretchFraction); }
            switch (story)
            {
                case MatchStory.Ambush:
                {
                    // the man who lost the last meeting has been waiting for this; otherwise the heavier hand does it
                    s.FirstControl = c.LastWinnerTeam >= 0 ? 1 - c.LastWinnerTeam : dice.Next(2);
                    s.FeelingOutMax = s.ShineEnd = 0;
                    double one = In(0.22, 0.32);
                    s.Acts = new[] { new StoryAct(one, one + 0.10, one + 0.10), new StoryAct(In(0.58, 0.66), 0.76) };
                    End(In(0.75, 0.79));
                    s.HopeSpots = 1; s.HeatNearFallFrom = 0.12;
                    break;
                }
                case MatchStory.FalseDawn:
                {
                    s.FeelingOutMax = In(0.08, 0.12); s.ShineEnd = In(0.13, 0.19);
                    double one = In(0.32, 0.42);
                    s.Acts = new[] { new StoryAct(one, one + 0.08, one + 0.08), new StoryAct(In(0.64, 0.70), 0.80) };
                    End(In(0.76, 0.81));
                    s.HopeSpots = dice.Next(0, 3); s.Length = Balance.StoryLongLength; s.HeatNearFallFrom = 0.50;
                    break;
                }
                case MatchStory.Domination:
                    // an upset is told by the favorite running the match; otherwise it is anyone's
                    s.FirstControl = dice.NextDouble() < 0.7 ? 1 - winner : -1;
                    s.FeelingOutMax = In(0.05, 0.09); s.ShineEnd = In(0.08, 0.12);
                    s.Acts = new[] { new StoryAct(In(0.72, 0.77), 0.82) };
                    End(In(0.83, 0.86));
                    s.HopeSpots = dice.Next(0, 3); s.HeatNearFallFrom = 0.35;
                    break;
                case MatchStory.War:
                {
                    s.FeelingOutMax = In(0.06, 0.11); s.ShineEnd = In(0.11, 0.16);
                    double one = In(0.25, 0.31), two = one + In(0.19, 0.24);
                    s.Acts = dice.NextDouble() < 0.6
                        ? new[] { new StoryAct(one, one + 0.06, one + 0.06, true), new StoryAct(two, two + 0.06, two + 0.06, true), new StoryAct(In(0.68, 0.73), 0.78) }
                        : new[] { new StoryAct(one + 0.08, one + 0.15, one + 0.15, true), new StoryAct(In(0.63, 0.70), 0.77) };
                    End(In(0.77, 0.81));
                    s.HopeSpots = dice.Next(0, 2); s.HeatNearFallFrom = 0.40;
                    break;
                }
                case MatchStory.Sprint:
                    s.Length = Balance.StorySprintLength; s.Chains = 1;
                    s.FeelingOutMax = 0.06; s.ShineEnd = In(0.14, 0.26);
                    s.Acts = new[] { new StoryAct(In(0.42, 0.55), 0.62) };
                    End(In(0.60, 0.68));
                    s.HopeSpots = 1; s.LateStretch = 0.80;
                    break;
                case MatchStory.Clinic:
                    s.Chains = 5; s.FeelingOutMax = In(0.26, 0.34); s.ShineEnd = s.FeelingOutMax + In(0.05, 0.10);
                    s.Acts = new[] { new StoryAct(In(0.62, 0.70), 0.80) };
                    End(In(0.76, 0.81));
                    s.HopeSpots = dice.Next(0, 3); s.HeatNearFallFrom = 0.5;
                    break;
                case MatchStory.Limb:
                    s.FeelingOutMax = In(0.08, 0.14); s.ShineEnd = In(0.12, 0.18); s.Damage = Balance.StoryLimbDamage; s.HoldFinish = true;
                    s.Acts = new[] { new StoryAct(In(0.63, 0.70), 0.80) };
                    End(In(0.77, 0.81));
                    s.HopeSpots = dice.Next(1, 4);
                    break;
                case MatchStory.Squash:
                    s.Length = Balance.StorySquashLength; s.Chains = 1; s.FirstControl = winner; s.NoComeback = true;
                    s.FeelingOutMax = 0.05; s.ShineEnd = 0.12;
                    s.Acts = new[] { new StoryAct(2, 2) };
                    End(In(0.66, 0.80));
                    s.HopeSpots = dice.Next(0, 3);
                    break;
                default: // Classic
                {
                    double back = In(0.46, 0.68);
                    s.FeelingOutMax = In(0.07, 0.18); s.ShineEnd = s.FeelingOutMax + In(0.03, 0.12);
                    s.Acts = new[] { new StoryAct(back, back + 0.16) };
                    End(Math.Max(back + In(0.10, 0.18), 0.68));
                    s.HopeSpots = dice.Next(0, 4);
                    break;
                }
            }
            return s;
        }
    }
}
