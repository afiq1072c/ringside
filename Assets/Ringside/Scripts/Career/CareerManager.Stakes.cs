using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// What careless play costs. A company only moves up somebody who is winning, a long run of losses gets a wrestler
    /// sent back down a level, and a body that never rests fights worse and breaks harder. There is always a way back:
    /// the level below is easier. Tunables: Balance.Stakes.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        /// <summary>Wins and matches among the last <see cref="Balance.FormMatches"/> at this level.</summary>
        public void Form(out int wins, out int matches)
        {
            wins = matches = 0;
            var p = _s.Player;
            for (int i = _s.MatchHistory.Count - 1; i >= 0 && matches < Balance.FormMatches; i--)
            {
                var m = _s.MatchHistory[i];
                if (m.Week < p.WeekEnteredTier || m.Tier != p.Tier || m.PlayerName != p.Name) break;
                matches++;
                if (m.Won) wins++;
            }
        }

        /// <summary>Is the form good enough for a bigger company to call? A short record counts its wins in proportion.</summary>
        public bool InForm
        {
            get
            {
                Form(out int wins, out int n);
                return n == 0 || wins * Balance.FormMatches >= n * Balance.FormWinsToMoveUp;
            }
        }

        void FormWeek()
        {
            var p = _s.Player;
            if (_ctx.Match == null || p.Tier == 0 || _s.YoungLion.Active || _s.Excursion.Active || _s.FinalRun.Active || PendingFall != null) return;
            // A fall already on its way does its own dropping; being released just before it would cost two levels.
            if (_s.Fall.Stage != FallStage.None || _s.Fall.DelayedDropActive) return;
            Form(out int wins, out int n);
            if (n < Balance.FormMatches) return;
            if (wins <= Balance.FormWinsSentDown && _s.Week - _s.LastSentDownWeek >= Balance.SentDownCooldownWeeks)
            {
                _s.LastSentDownWeek = _s.Week;
                _s.World.AddNews(new NewsItem { Week = _s.Week, Tier = p.Tier, Kind = "player_tier", Headline = p.Name + " is sent back down after " + (n - wins) + " losses in " + n });
                Release(wins + " wins in " + n + " matches. Go and win somewhere smaller, then come back");
            }
            else if (wins <= Balance.FormWinsWarning && EventAllowed("form-warning", Balance.FormMatches, int.MaxValue))
            {
                NoteEvent("form-warning");
                Log("WARNING", "The office is watching: " + wins + " wins in the last " + n + ". Much more of this and you are gone.");
            }
        }

        /// <summary>Stat points lost to a body that has not been rested.</summary>
        public int WornPenalty => _s.Player.Wear <= Balance.WornFrom ? 0 : (_s.Player.Wear - Balance.WornFrom) / Balance.WornWearPerStat;
    }
}
