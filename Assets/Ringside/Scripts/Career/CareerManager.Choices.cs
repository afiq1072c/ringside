using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>What this week's training is worth against the opponent it would lead to.</summary>
    public sealed class TrainingForecast
    {
        public string OpponentName = "";
        /// <summary>The match a week of training would book, with the player as they are today.</summary>
        public MatchConfig Config;

        /// <summary>The same match with <paramref name="stat"/> raised by <paramref name="gain"/>.</summary>
        public MatchConfig With(StatType stat, int gain)
        {
            var c = Config.WithSeed(Config.Seed);
            var me = Config.TeamA[0];
            var w = new WrestlerSnapshot
            {
                Name = me.Name, Archetype = me.Archetype, Power = me.Power, Speed = me.Speed, Toughness = me.Toughness, Charisma = me.Charisma,
                Stamina = me.Stamina, Traits = me.Traits, FinisherName = me.FinisherName, FinisherType = me.FinisherType,
                SignatureName = me.SignatureName, Favorites = me.Favorites, Habits = me.Habits, Popularity = me.Popularity, Chemistry = me.Chemistry,
                Hometown = me.Hometown, Dream = me.Dream, Taunt = me.Taunt,
            };
            int Add(int v) => Math.Max(Balance.StatMin, Math.Min(Balance.StatMax, v + gain));
            switch (stat)
            {
                case StatType.Power: w.Power = Add(w.Power); break;
                case StatType.Speed: w.Speed = Add(w.Speed); break;
                case StatType.Toughness: w.Toughness = Add(w.Toughness); break;
                case StatType.Charisma: w.Charisma = Add(w.Charisma); break;
                case StatType.Stamina: w.Stamina = Add(w.Stamina); break;
            }
            c.TeamA[0] = w;
            return c;
        }

        /// <summary>
        /// Win chance over <paramref name="batch"/>'s slice of the simulations. Every config uses the same seeds per
        /// batch, so two answers differ by the stat change and not by luck of the draw.
        /// </summary>
        public static double Odds(MatchConfig cfg, int batch) =>
            MonteCarloOdds.WinRateA(cfg, Balance.ForecastBatchSize, 1 + batch * Balance.ForecastBatchSize);
    }

    public sealed partial class CareerManager
    {
        static int[] HabitPicks(WrestlerState p) =>
            p.HabitAhead == 0 && p.HabitHurt == 0 && p.HabitLate == 0 ? null : new[] { p.HabitAhead, p.HabitHurt, p.HabitLate };

        /// <summary>The player's pick for one situation (an index into Habits.Options). False if there is no such pick.</summary>
        public bool SetHabit(Situation s, int choice)
        {
            if (choice < 0 || choice >= Habits.Options[(int)s].Length) return false;
            if (s == Situation.Ahead) _s.Player.HabitAhead = choice;
            else if (s == Situation.Hurt) _s.Player.HabitHurt = choice;
            else _s.Player.HabitLate = choice;
            return true;
        }

        public int HabitChoice(Situation s) =>
            s == Situation.Ahead ? _s.Player.HabitAhead : s == Situation.Hurt ? _s.Player.HabitHurt : _s.Player.HabitLate;

        /// <summary>Favor or drop a move. False if the list is already full or the move can't be picked. Free: no week passes.</summary>
        public bool ToggleFavorite(string move)
        {
            var list = _s.Player.Favorites ?? (_s.Player.Favorites = new List<string>());
            if (list.Remove(move)) return true;
            list.RemoveAll(n => !Moveset.IsPickable(n)); // names dropped from the list must not hold a slot
            if (list.Count >= Balance.FavoriteMoveCount || !Moveset.IsPickable(move)) return false;
            list.Add(move);
            return true;
        }

        /// <summary>The total gain from training <paramref name="stat"/> for <paramref name="weeks"/> weeks in a row.</summary>
        public int ProjectTraining(StatType stat, int weeks)
        {
            var p = _s.Player;
            int cap = Balance.TrainStatCap[p.Tier], cost = Balance.TrainCost[p.Tier], money = p.Money, start = p.Stat(stat), cur = start;
            for (int i = 0; i < weeks && cur < cap; i++)
            {
                int gain = Balance.TrainBaseGain + (_s.HallOfFame.Count > 0 ? Balance.TrainLegendTrainerBonus : 0);
                if (money < cost) gain -= Balance.TrainBrokeGainPenalty; else money -= cost;
                gain = Math.Max(Balance.TrainMinGain, (int)Math.Round(gain * Math.Min(1.0, (cap - cur) / Balance.TrainDiminishGap)));
                cur += Math.Min(gain, cap - cur);
            }
            return cur - start;
        }

        /// <summary>
        /// Plays the training week on a throwaway copy of the save to find the match it books (matchmaking is seeded
        /// per week, so this is the real opponent). Null if training can't be done or books no match.
        /// </summary>
        public TrainingForecast ForecastTraining(ISaveSerializer serializer)
        {
            if (_pending != null || PendingFall != null || IsInjured) return null;
            var copy = serializer.Deserialize(serializer.Serialize(_s));
            copy.SimpleMode = false;
            var sim = Load(copy, new CareerOptions { InteractiveMatches = true });
            sim.Perform(CareerAction.Train(StatType.Power));
            var pm = sim.PendingMatch;
            if (pm == null || pm.IsTutorialMatch) return null;
            var cfg = pm.Config.WithSeed(pm.Config.Seed);
            cfg.TeamA[0] = PlayerSnapshot();
            return new TrainingForecast { OpponentName = pm.OpponentName, Config = cfg };
        }
    }
}
