using System;
using Ringside.Career;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>Display names, blurbs and small previews for the manager screens. No game logic decisions here.</summary>
    public static class UiFormat
    {
        static readonly string[] TierNamesArr = { "Backyard", "Regional Indies", "Mid-size Promotion", "Big Promotion" };
        static readonly Color[] TierColors =
        {
            new Color(0.55f, 0.75f, 0.30f), new Color(0.20f, 0.60f, 0.85f), new Color(0.62f, 0.35f, 0.85f), new Color(0.95f, 0.70f, 0.15f),
        };

        public static string TierName(int tier) => TierNamesArr[Mathf.Clamp(tier, 0, TierNamesArr.Length - 1)];
        public static string TierLabel(int tier) => "Tier " + tier + ": " + TierName(tier);
        public static Color TierColor(int tier) => TierColors[Mathf.Clamp(tier, 0, TierColors.Length - 1)];

        public static string ArchetypeName(Archetype a)
        {
            switch (a)
            {
                case Archetype.HighFlyer: return "High-Flyer";
                default: return a.ToString();
            }
        }

        public static string ArchetypeBlurb(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return "Hits like a truck. Big Power and Toughness, a little slow off the mark.";
                case Archetype.Technician: return "Wins on the mat. Deep Stamina, finishes with a submission.";
                case Archetype.HighFlyer: return "All speed and spectacle. Fast and loved, light on Power.";
                default: return "Lives for the crowd. Huge Charisma, pops every building.";
            }
        }

        public static string TraitName(Trait t)
        {
            switch (t)
            {
                case Trait.ComebackKid: return "Comeback Kid";
                case Trait.GlassCannon: return "Glass Cannon";
                case Trait.CrowdFavorite: return "Crowd Favorite";
                case Trait.IronWill: return "Iron Will";
                case Trait.OldLion: return "Old Lion";
                case Trait.RingGeneral: return "Ring General";
                case Trait.BruteForce: return "Brute Force";
                case Trait.Juggernaut: return "Juggernaut";
                case Trait.SubmissionSpecialist: return "Submission Specialist";
                case Trait.CounterWrestler: return "Counter Wrestler";
                case Trait.Daredevil: return "Daredevil";
                case Trait.SpringboardArtist: return "Springboard Artist";
                case Trait.MicWorker: return "Mic Worker";
                default: return t.ToString();
            }
        }

        public static string TraitBlurb(Trait t)
        {
            switch (t)
            {
                case Trait.ComebackKid: return "Rallies hardest when behind.";
                case Trait.GlassCannon: return "Hits harder, breaks easier.";
                case Trait.CrowdFavorite: return "The crowd carries them.";
                case Trait.IronWill: return "Kicks out when others stay down.";
                case Trait.Showman: return "Big moments get bigger.";
                case Trait.Veteran: return "Ring smarts: wastes nothing.";
                case Trait.Mentor: return "Makes partners and students better.";
                case Trait.OldLion: return "Veteran trait: +momentum when nearly beaten.";
                case Trait.RingGeneral: return "Veteran trait: opponents struggle to land finishers.";
                case Trait.BruteForce: return "Power moves knock the fight out of people.";
                case Trait.Juggernaut: return "Shrugs off hits while in control.";
                case Trait.SubmissionSpecialist: return "Once the hold is locked in, the ropes are a long way off.";
                case Trait.CounterWrestler: return "Makes you pay for every miss.";
                case Trait.Daredevil: return "Big risks, big rewards. Big misses hurt.";
                case Trait.SpringboardArtist: return "Speed moves land more often.";
                case Trait.MicWorker: return "Taunts get under the opponent's skin.";
                default: return "";
            }
        }

        public static bool IsVeteranTrait(Trait t) => t == Trait.OldLion || t == Trait.RingGeneral;

        public static string DifficultyBlurb(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Forgiving: return "Falls come rarely, comebacks are quicker, results swing less.";
                case Difficulty.Harsh: return "Falls come often, comebacks are slower, anything can happen.";
                default: return "The career as designed.";
            }
        }

        public static string FramingLine(ManagerFraming f) => PresetWrestlers.FramingLine(f);

        public static string FinishName(FinishType f) =>
            f == FinishType.Submission ? "Submission" : f == FinishType.TimeLimit ? "Time limit" : "Pinfall";

        public static string StakesName(Stakes s)
        {
            switch (s)
            {
                case Stakes.Title: return "Title match";
                case Stakes.Grudge: return "Grudge match";
                case Stakes.TournamentEarly: return "Tournament (early round)";
                case Stakes.TournamentLate: return "Tournament (semifinal+)";
                default: return "Standard";
            }
        }

        public static string BookingName(BookingKind b)
        {
            switch (b)
            {
                case BookingKind.IndieSpot: return "Indie spot";
                case BookingKind.TitleShot: return "Title shot";
                case BookingKind.TagTitleShot: return "Tag title shot";
                case BookingKind.TournamentSlot: return "Tournament slot";
                case BookingKind.Grudge: return "Grudge match";
                case BookingKind.OldRivalRematch: return "Old rival rematch";
                case BookingKind.ProveItTitleShot: return "Prove-it title shot";
                case BookingKind.LegendReturns: return "A legend returns";
                case BookingKind.DreamMatch: return "Dream match";
                default: return "Booking";
            }
        }

        public static string StatName(StatType s) => s.ToString();

        public static Color StatColor(StatType s)
        {
            switch (s)
            {
                case StatType.Power: return UiKit.Red;
                case StatType.Speed: return UiKit.Teal;
                case StatType.Toughness: return UiKit.Orange;
                case StatType.Charisma: return UiKit.Purple;
                default: return UiKit.Green;
            }
        }

        public static string Money(int m) => "$" + m.ToString("N0");

        public static string Record(int w, int l) => w + "–" + l;

        public static string Week(int w) => "Week " + w;

        public static string MilestoneTitle(MilestoneType t) => MilestoneTracker.Label(t);

        /// <summary>
        /// What one Train action would do to a stat right now (mirrors the career's documented training rule:
        /// base gain, diminishing toward the tier cap, minimum gain, never past the cap). Preview only:
        /// the career applies the real change.
        /// </summary>
        public static int TrainPreview(CareerSave s, StatType st, out int cap, out bool broke, out bool diminishing)
        {
            var p = s.Player;
            cap = Balance.TrainStatCap[Mathf.Clamp(p.Tier, 0, Balance.TrainStatCap.Length - 1)];
            int cur = p.Stat(st);
            int cost = Balance.TrainCost[Mathf.Clamp(p.Tier, 0, Balance.TrainCost.Length - 1)];
            int gain = Balance.TrainBaseGain;
            if (s.HallOfFame.Count > 0) gain += Balance.TrainLegendTrainerBonus;
            broke = p.Money < cost;
            if (broke) gain -= Balance.TrainBrokeGainPenalty;
            diminishing = cur < cap && (cap - cur) < Balance.TrainDiminishGap;
            if (cur >= cap) return 0;
            gain = Math.Max(Balance.TrainMinGain, (int)Math.Round(gain * Math.Min(1.0, (cap - cur) / Balance.TrainDiminishGap)));
            return Math.Min(gain, Math.Max(0, cap - cur));
        }

        /// <summary>One-line career health: wear, injury, confidence, age clock.</summary>
        public static (string text, Color color) CareerHealth(WrestlerState p)
        {
            if (p.Injury.WeeksRemaining > 0) return ("HURT: " + (string.IsNullOrEmpty(p.Injury.Description) ? "injured" : p.Injury.Description) + ", " + p.Injury.WeeksRemaining + " wk out", UiKit.Red);
            if (p.Injury.StatPenalty > 0) return ("Playing hurt: -" + p.Injury.StatPenalty + " to stats until rehab", UiKit.Orange);
            if (p.Wear >= Balance.UiWearDanger) return ("Running on fumes: wear " + p.Wear + ". Rest or rehab.", UiKit.Red);
            if (p.Wear >= Balance.UiWearWarn) return ("Worn down: wear " + p.Wear, UiKit.Orange);
            if (p.Confidence < Balance.UiConfidenceLow) return ("Shaken: confidence " + p.Confidence, UiKit.Orange);
            if (p.Age >= Balance.AgeDeclineFastStart) return ("Healthy, but the clock is loud (age " + p.Age + ")", UiKit.Orange);
            if (p.Age >= Balance.AgeDeclineStart) return ("Healthy. Age is starting to tell (" + p.Age + ")", UiKit.Yellow);
            return ("Healthy and hungry", UiKit.Green);
        }

        /// <summary>Readable "notableHistory" flag (the world remembers you): champion:T2:id, tournament:T1:name, grudge:id, rivalry:id, fall:n.</summary>
        public static string Notable(string flag, Ringside.World.WorldState world = null)
        {
            if (string.IsNullOrEmpty(flag)) return "";
            var parts = flag.Split(':');
            switch (parts[0])
            {
                case "champion":
                    if (parts.Length >= 3)
                    {
                        var td = PresetWrestlers.Title(parts[2], out _);
                        return "Former " + (td != null ? td.Name : parts[2]) + " holder";
                    }
                    break;
                case "goal":
                    if (parts.Length >= 3) return "Completed a " + Ringside.Career.CareerManager.GoalTitle(parts[1]) + " (year " + parts[2] + ")";
                    break;
                case "stable":
                    if (parts.Length >= 2) return "Led " + parts[1];
                    break;
                case "tournament":
                    if (parts.Length >= 3) return "Won the " + parts[2] + " (" + parts[1] + ")";
                    break;
                case "grudge":
                    if (parts.Length >= 2) return "Settled a grudge with " + NpcName(parts[1], world);
                    break;
                case "rivalry":
                    if (parts.Length >= 2) return "Rivalry with " + NpcName(parts[1], world);
                    break;
                case "fall":
                    if (parts.Length >= 2) return "Survived fall #" + parts[1];
                    break;
            }
            return flag;
        }

        static string NpcName(string id, Ringside.World.WorldState world)
        {
            var n = world?.Npc(id);
            return n != null ? n.Name : id;
        }

        /// <summary>The rival's progress toward their next tier, 0..1.</summary>
        public static float RivalFraction(Ringside.World.RivalState rv)
        {
            if (rv == null || rv.Tier >= Balance.MaxTier) return 1f;
            return Mathf.Clamp01((float)(rv.Progress / Balance.RivalClimbThreshold));
        }

        public static string Ago(DateTime utc)
        {
            var d = DateTime.UtcNow - utc;
            if (d.TotalMinutes < 1) return "just now";
            if (d.TotalHours < 1) return (int)d.TotalMinutes + " min ago";
            if (d.TotalDays < 1) return (int)d.TotalHours + " h ago";
            return (int)d.TotalDays + " d ago";
        }
    }
}
