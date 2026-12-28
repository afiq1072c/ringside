using System;
using Ringside.Career;
using Ringside.Sim;

namespace Ringside.Walk
{
    /// <summary>The few words the walking screen shows without anybody being asked.</summary>
    public static partial class WalkTalks
    {
        public const int MaxGoal = 90, MaxWarning = 120, TipMatches = 3;

        /// <summary>Somebody in this room wants the player: an offer on the desk, a decision to make.</summary>
        public static bool RoomAlert(CareerManager c, WalkPlace place) => People(c, place).Exists(p => p.Alert);

        /// <summary>What the player is working towards right now, one short line ("" for none).</summary>
        public static string Goal(CareerManager c)
        {
            var s = c.Save;
            if (s.Goal.Active)
                return Counted(CareerManager.GoalTask(s.Goal.Kind), s.Goal.Progress, s.Goal.Target, Math.Max(0, s.Goal.EndWeek - c.Week));
            if (c.IsYoungLion)
                return Clip("Dojo: " + Math.Min(s.YoungLion.Matches, Balance.YoungLionMatches) + " of " + Balance.YoungLionMatches + " matches, then beat your classmate.", MaxGoal);
            if (c.IsOnExcursion)
                return Clip("On excursion: " + Weeks(Math.Max(0, s.Excursion.EndWeek - c.Week)) + " left. Better matches teach more.", MaxGoal);
            var season = c.Season;
            if (season.Active && c.SeasonTask().Length > 0)
                return Counted(c.SeasonTask(), season.Progress, season.Target, c.SeasonWeeksLeft);
            string story = c.StoryNext() == null ? null : c.StoryGoalNow();
            if (!string.IsNullOrEmpty(story)) return Clip(Clean(story), MaxGoal);
            var tp = c.GetTierProgress();
            if (tp.AtTop) return "The top of the mountain: titles, tournaments and legacy.";
            if (tp.Qualified) return "Ready for the next level. The phone should ring.";
            return Clip("Next level: popularity " + tp.Popularity + " of " + tp.PopularityRequired + ", prestige "
                + (int)tp.Prestige + " of " + (int)Math.Ceiling(tp.PrestigeRequired)
                + (tp.NeedsHonor && !tp.HasHonor ? ", and a TV title or cup." : "."), MaxGoal);
        }

        static string Counted(string task, int progress, int target, int left)
        {
            string tail = " (" + Math.Min(progress, target) + " of " + target + ", " + (left <= 1 ? "last week" : Weeks(left) + " left") + ")";
            return Clip(Clean(task), MaxGoal - tail.Length) + tail;
        }

        /// <summary>A fall is on its way: what the signs say ("" for none).</summary>
        public static string Warning(CareerManager c)
        {
            // an unanswered re-sign offer lapses with the week, and the contract with it
            bool last = false;
            foreach (var o in c.Offers) last |= o.IsReSign && o.ExpiresWeek <= c.Week + 1;
            return Clip(last ? "Last week to re-sign. See the promoter, or you are released." : Clean(c.FallForeshadow), MaxWarning);
        }

        /// <summary>What the trophy case and the locker have to show for this wrestler's career. The reigns of whoever was
        /// managed before stay in the save, so only those since the last retirement count.</summary>
        public static WalkKeepsakes Keepsakes(CareerManager c)
        {
            var s = c.Save; var p = s.Player;
            var own = new WalkKeepsakes
            {
                Champion = !string.IsNullOrEmpty(s.CurrentTitleId) || !string.IsNullOrEmpty(s.FarewellTitleId), TagChampion = !string.IsNullOrEmpty(s.CurrentTagTitleId), Injured = c.IsInjured,
                FiveStars = p.BestStars >= MilestoneTracker.FiveStars, HundredMatches = p.Matches >= MilestoneTracker.MatchMilestone, OldFriend = s.Generation > 0,
                GymKit = c.Owns(Purchase.GymKit), IceBath = c.Owns(Purchase.IceBath), Entrance = c.Owns(Purchase.Entrance),
                School = c.SchoolLevel, SchoolName = c.SchoolLevel > 0 ? c.SchoolFounder : null,
                Pictures = p.Matches >= 60 ? 3 : p.Matches >= 15 ? 2 : p.Matches >= 1 ? 1 : 0,
            };
            int since = 0;
            foreach (var h in s.HallOfFame) since = Math.Max(since, h.RetiredWeek);
            foreach (var r in s.TitleReigns)
            {
                if (r.StartWeek < since || r.EndWeek >= 0 && r.EndWeek <= since) continue;
                int level = r.Tier + 1;
                if (level > own.Belt) { own.SecondBelt = own.Belt; own.SecondIsTag = own.BeltIsTag; own.Belt = level; own.BeltIsTag = r.IsTag; }
                else if (level > own.SecondBelt) { own.SecondBelt = level; own.SecondIsTag = r.IsTag; }
            }
            foreach (var n in s.NotableHistory)
                if (n.StartsWith("tournament:", StringComparison.Ordinal) && own.Cups < WalkKeepsakes.MaxCups) own.Cups++;
            return own;
        }

        /// <summary>One sentence of help for a new player in this room, or null.</summary>
        public static string Tip(CareerManager c, WalkPlace place)
        {
            var p = c.Player;
            if (p.Matches >= TipMatches) return null;
            if (place == WalkPlace.Corridor) return p.Matches > 0 ? null : p.Tier <= 0 ? "Walk right, past the bed sheet, to the ring." : "Walk right, through the curtain.";

            // A worn or hurt body first: the bench is in the locker room.
            if (c.IsInjured)
                return place == WalkPlace.LockerRoom ? "Injured: sit on the bench, press E and rehab."
                    : "Injured: rehab on the bench in the locker room.";
            if (p.Wear >= Balance.UiWearWarn)
                return place == WalkPlace.LockerRoom ? "Your body is worn down, so sit on the bench, press E and rest."
                    : "Your body is worn down, so rest on the locker room bench before the next match.";

            if (c.IsYoungLion)
            {
                if (place == WalkPlace.Gym)
                    return p.Matches < 2 ? "Walk to the weights and press E to pick this week's session."
                        : "Every dojo match makes you better; beat your classmate to graduate.";
                return "This week's session is in the gym, " + (place == WalkPlace.Office ? "past the locker room." : "the door on the left.");
            }

            if (TakesBookings(c) && c.Offers.Count > 0)
            {
                if (place == WalkPlace.Office) return "Walk to the promoter and press E to take a booking.";
                if (place == WalkPlace.LockerRoom) return "The promoter has an offer, and the office is the door on the right.";
                return p.Matches == 0 ? "The promoter has an offer. The office is the door on the right of the locker room."
                    : "One move a week: train here, or take the booking in the promoter's office.";
            }

            if (place == WalkPlace.Gym) return "Walk to the weights and press E: training raises a stat and adds wear.";
            return "No offers yet, so train in the gym, " + (place == WalkPlace.Office ? "past the locker room." : "the door on the left.");
        }
    }
}
