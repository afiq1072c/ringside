using System;
using Ringside.Career;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>The coach's notebook: fighting habits, the moveset, and what training buys against this week's opponent.</summary>
    public sealed partial class BookScreen
    {
        static readonly StatType[] ForecastStats = (StatType[])Enum.GetValues(typeof(StatType));

        // The last forecast worked out, so redrawing the page doesn't simulate it all again.
        static string _forecastKey;
        static double[] _forecastOdds;

        void MovesPage(VisualElement page)
        {
            page.Add(HabitCard());
            page.Add(MovesetCard());
            page.Add(ForecastCard());
        }

        /// <summary>"4 weeks of Power (+12): 51% → 57%". The simulations run a batch per frame.</summary>
        VisualElement ForecastCard()
        {
            var card = UiKit.Card(UiKit.Paper, 16);
            card.Add(UiKit.Section("What training buys"));
            TrainingForecast f = null;
            try { f = C.ForecastTraining(new JsonSaveSerializer()); }
            catch (Exception e) { Debug.LogException(e); }
            if (f == null)
            {
                card.Add(UiKit.Text("No match to measure against this week.", 15, UiKit.Muted));
                return card;
            }

            var head = UiKit.Text("Working out your odds against " + f.OpponentName + "...", 16, null, true);
            card.Add(head);
            var configs = new MatchConfig[ForecastStats.Length + 1];
            var rows = new Label[ForecastStats.Length];
            var gains = new int[ForecastStats.Length];
            configs[0] = f.Config;
            var key = f.OpponentName + "|" + f.Config.Seed + "|" + StatKey(f.Config.TeamA[0]);
            for (int i = 0; i < ForecastStats.Length; i++)
            {
                gains[i] = C.ProjectTraining(ForecastStats[i], Balance.ForecastWeeks);
                configs[i + 1] = f.With(ForecastStats[i], gains[i]);
                rows[i] = UiKit.Text("", 15);
                card.Add(rows[i]);
                key += "|" + gains[i];
            }

            var sums = new double[configs.Length];
            int done = 0, total = configs.Length * Balance.ForecastBatches;

            void Fill()
            {
                int now = Mathf.RoundToInt((float)_forecastOdds[0] * 100f);
                head.text = "Against " + f.OpponentName + " (who training this week leads to) you win " + now + "% of the time today.";
                for (int i = 0; i < ForecastStats.Length; i++)
                {
                    int then = Mathf.RoundToInt((float)_forecastOdds[i + 1] * 100f);
                    string stat = UiFormat.StatName(ForecastStats[i]);
                    rows[i].text = gains[i] <= 0 ? stat + ": at your cap."
                        : Balance.ForecastWeeks + " weeks of " + stat + " (+" + gains[i] + "): " + (then >= now + 2 ? now + "% → " + then + "%" : "about the same odds"); // smaller moves are simulation noise
                    rows[i].text += "\n" + StatUse(ForecastStats[i]);
                    rows[i].style.color = then >= now + 3 ? UiKit.Green : UiKit.Ink;
                }
            }

            if (_forecastKey == key) { Fill(); return card; }
            card.schedule.Execute(() =>
            {
                if (done >= total) return;
                int config = done % configs.Length, batch = done / configs.Length;
                sums[config] += TrainingForecast.Odds(configs[config], batch);
                if (++done < total) return;
                for (int i = 0; i < sums.Length; i++) sums[i] /= Balance.ForecastBatches;
                _forecastKey = key; _forecastOdds = sums;
                Fill();
            }).Every(1).Until(() => done >= total);
            return card;
        }

        /// <summary>What a stat buys, in the words the player sees it happen.</summary>
        static string StatUse(StatType s)
        {
            switch (s)
            {
                case StatType.Power: return "Your power moves land.";
                case StatType.Speed: return "You strike first more often, and fast moves land.";
                case StatType.Toughness: return "Their moves miss you, and you win forearm exchanges.";
                case StatType.Charisma: return "The crowd lifts you when you're losing. More stars, pay and fans.";
                default: return "You're stronger late in a match, and harder to hold.";
            }
        }

        static string StatKey(WrestlerSnapshot w) =>
            w.Power + "," + w.Speed + "," + w.Toughness + "," + w.Charisma + "," + w.Stamina + "," + (w.Favorites == null ? "" : string.Join(",", w.Favorites)) + "," + (w.Habits == null ? "" : string.Join(",", w.Habits));

        static readonly string[] SituationTitles = { "When you're ahead", "When you're hurt", "Late in the match" };

        /// <summary>Three picks on how your wrestler fights. Free, and can be changed any week.</summary>
        VisualElement HabitCard()
        {
            var card = UiKit.Card(UiKit.Paper, 16);
            card.Add(UiKit.Section("How you fight"));
            for (var s = Situation.Ahead; s <= Situation.Late; s++)
            {
                var situation = s;
                int picked = C.HabitChoice(s);
                card.Add(UiKit.Text(SituationTitles[(int)s], 16, null, true));
                var row = UiKit.Row();
                row.style.flexWrap = Wrap.Wrap;
                for (int i = 0; i < Habits.Options[(int)s].Length; i++)
                {
                    int choice = i;
                    row.Add(UiKit.Button(Habits.Options[(int)s][i].Name, () =>
                    {
                        if (!C.SetHabit(situation, choice)) return;
                        App.Autosave();
                        Refresh();
                    }, choice == picked ? UiKit.Yellow : UiKit.PaperDim, null, 15));
                }
                card.Add(row);
                card.Add(UiKit.Text(Habits.Of(new[] { C.HabitChoice(Situation.Ahead), C.HabitChoice(Situation.Hurt), C.HabitChoice(Situation.Late) }, s).Sight, 14, UiKit.Muted));
            }
            return card;
        }

        /// <summary>Pick the moves your wrestler reaches for. Free, and can be changed any week.</summary>
        VisualElement MovesetCard()
        {
            var card = UiKit.Card(UiKit.Paper, 16);
            var favorites = C.Player.Favorites ?? (C.Player.Favorites = new System.Collections.Generic.List<string>());
            favorites.RemoveAll(n => !Moveset.IsPickable(n));
            card.Add(UiKit.Section("Your moves (" + favorites.Count + " of " + Balance.FavoriteMoveCount + ")"));
            card.Add(UiKit.Text("Favored moves come up much more often. A move lands more when the stat beside it is high.", 15));
            var grid = UiKit.Row();
            grid.style.flexWrap = Wrap.Wrap;
            foreach (var mv in Moveset.Pickable)
            {
                var move = mv;
                if (!Moveset.Offered(mv, C.Player.Archetype) && !favorites.Contains(mv.Name)) continue;
                bool on = favorites.Contains(mv.Name), full = favorites.Count >= Balance.FavoriteMoveCount;
                string stat = UiFormat.StatName((StatType)Enum.Parse(typeof(StatType), mv.Stat.ToString()));
                var b = UiKit.Button(mv.Name + " · " + stat, () =>
                {
                    if (!C.ToggleFavorite(move.Name)) return;
                    App.Autosave();
                    Refresh();
                }, on ? UiKit.Yellow : UiKit.PaperDim, null, 15);
                if (!on && full) UiKit.SetEnabled(b, false);
                grid.Add(b);
            }
            card.Add(grid);
            return card;
        }
    }
}
