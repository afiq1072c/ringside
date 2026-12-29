using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// The corner's words before the bell. Each line only says what the match maths backs up. With no real hole in the
    /// opposition the plans cost a few points of win chance and buy something else, so the corner talks about that:
    /// a small lean, a sore body, being the better wrestler (no plan wins most), or a coin toss (a gamble costs nothing).
    /// </summary>
    public static class CornerTalk
    {
        // {W} / {w} = the opponent's name or "these two" (capital / not); [one|two] picks the verb for one or for a team.
        static readonly string[] Leg =
        {
            "{W} [does|do] their damage on the move.", "It all starts from quick feet with {w}.", "Watch the footwork. {W} [is|are] never where you swing.",
            "{W} [lives|live] on speed. Take it away and see what is left.", "{W} [runs|run] circles round people. That needs two good legs.", "Nobody catches {w} standing still.",
        };
        static readonly string[] Chin =
        {
            "One clean shot and {w} [wobbles|wobble].", "{W} [does|do] not like getting hit. You can see it.", "The chin is the question with {w}.",
            "{W} [goes|go] down easier than you would think.", "When {w} [gets|get] caught clean, it shows.", "{W} [covers|cover] up fast when the punches come.",
        };
        static readonly string[] Lungs =
        {
            "{W} [was|were] blowing hard late on the last tapes.", "The longer it goes, the less {w} [has|have] left.", "{W} [skips|skip] the roadwork. It shows late.",
            "Small gas tank on {w}. Keep it going and see.", "Look at {w} near the end of a match. Hands on knees.", "{W} [has|have] never looked good in a long one.",
        };
        static readonly string[] Better =
        {
            "{W} [has|have] the better of you on paper.", "Hold for hold, {w} [has|have] the edge on you.", "{W} [does|do] most things a bit better than you.",
            "You're the underdog tonight. {W} [knows|know] it too.", "The smart money is on {w}. You need something they don't expect.", "A straight match suits {w} more than you.",
        };
        static readonly string[][] Holes = { null, Leg, Chin, Lungs, Better };

        static readonly string[][] Leans =
        {
            null,
            new[] { "No big hole. If anything, {w} [leans|lean] on speed a little.", "Hard to find much. {W} [does|do] like to keep moving, though.", "Small thing: speed is a touch ahead of the rest with {w}.", "Not a lot on tape. The feet are the best part of {w}." },
            new[] { "No big hole. If anything, {w} [does|do] not love getting hit.", "Hard to find much. A few good shots did make {w} blink, though.", "Small thing: the chin on {w} is only all right.", "Not a lot on tape. {W} [looks|look] a bit happier when nobody swings." },
            new[] { "No big hole. If anything, {w} [slows|slow] a little near the end.", "Hard to find much. The breathing got a bit heavy late, though.", "Small thing: {w} [likes|like] a short night better than a long one.", "Not a lot on tape. The last minutes are the weakest part of {w}." },
            new[] { "Close one. If anything, {w} [has|have] the last inch on you.", "Not much between you. {W} [is|are] a hair better.", "Small thing: {w} [does|do] everything just a bit cleaner than you.", "Nearly level. A straight match leans to {w}, just a little." },
        };

        static readonly string[] Sore =
        {
            "No hole to go after, and you're sore. A slow night would spare your body.", "You're carrying knocks. Hold {w} down and save yourself for next week.",
            "Nothing special about {w}. Your body is the worry. Keep it slow.", "You're moving stiff. No need to take big bumps against {w}.", "The tape is quiet. Your back isn't. Long holds hurt you less.",
        };
        static readonly string[] Ahead =
        {
            "You're better than {w}. Anything fancy is for the crowd.", "No trick needed for {w}. Want more stars? Risk buys them.",
            "{W} can't match you. Safe is the best bet, bold gets talked about.", "You've got the edge. A plan tonight is about the show, not the win.",
            "Be yourself against {w}. Save the risks for a night you need them.", "You're the favourite. Keep it plain, or give people something to remember.",
        };
        static readonly string[] Level =
        {
            "Dead level with {w}. A gamble is as good a bet as any, if your body can pay.", "Coin toss, this one. Big risks cost you nothing but bruises.", "Nothing between you and {w}. Somebody has to try something.",
            "No hole, no edge. The brave one gets the crowd tonight.", "You and {w} are even. Playing safe won't tip it.",
        };

        static readonly string[][] Walls =
        {
            null,
            new[] { "Not one to run around.|They plant their feet.", "Slow feet, so leave the legs.", "Speed isn't the danger here.", "Never in a hurry." },
            new[] { "Can take a punch all night.", "Punches just bounce off.", "Hard as a kerb.", "Swinging won't scare anybody here." },
            new[] { "Never seems to get tired.", "Could go all night.", "Great lungs.", "Don't expect anybody to tire." },
        };

        /// <summary>The corner's read: what they saw (or what is worth going for when they saw nothing), and a strength to steer clear of.</summary>
        public static string Scouting(MatchConfig cfg)
        {
            var own = cfg.TeamA; var them = cfg.TeamB;
            var wall = GamePlan.None;
            double worst = -Balance.PlanWarnFit;
            for (var p = GamePlan.WorkLeg; p <= GamePlan.WearDown; p++)
            {
                double f = GamePlans.Fit(p, own, them);
                if (f <= worst) { worst = f; wall = p; }
            }
            string warn = wall == GamePlan.None ? "" : " " + Fill(Pick(Walls[(int)wall], cfg, 1), them);
            var best = GamePlans.Best(own, them);
            return (best != GamePlan.None ? Hole(best, cfg) : Fill(Pick(Quiet(cfg), cfg, 0), them)) + warn;
        }

        /// <summary>The line about one weakness of tonight's opposition: the same one before and after the match.</summary>
        public static string Hole(GamePlan weakness, MatchConfig cfg) =>
            weakness == GamePlan.None ? "" : Fill(Pick(Holes[(int)weakness], cfg, 0), cfg.TeamB);

        /// <summary>Which lines fit when nothing stands out.</summary>
        static string[] Quiet(MatchConfig cfg)
        {
            double Fit(GamePlan p) => GamePlans.Fit(p, cfg.TeamA, cfg.TeamB);
            bool slowIsFine = Fit(GamePlan.WearDown) > -Balance.CornerCostlyFit;
            if (cfg.OwnWear >= Balance.CornerSoreWear && slowIsFine) return Sore;
            var lean = GamePlan.None; double top = Balance.CornerLeanFit;
            foreach (var p in GamePlans.All)
                if (p != GamePlan.None && Fit(p) >= top) { top = Fit(p); lean = p; }
            if (lean != GamePlan.None) return Leans[(int)lean];
            return Fit(GamePlan.GoForBroke) <= -Balance.CornerCostlyFit ? Ahead : Level;
        }

        /// <summary>Lines take turns from match to match, so the same words never come twice running.</summary>
        static string Pick(string[] lines, MatchConfig cfg, int salt)
        {
            int at = cfg.CareerMatches > 0 ? cfg.CareerMatches + cfg.CareerMatches / lines.Length * salt : cfg.Seed & 0x7FFFFFFF;
            return lines[at % lines.Length];
        }

        static string Fill(string line, IList<WrestlerSnapshot> them)
        {
            bool many = them.Count > 1;
            if (line.IndexOf('[') < 0 && line.IndexOf('|') >= 0) line = line.Split('|')[many ? 1 : 0];
            for (int i = line.IndexOf('['); i >= 0; i = line.IndexOf('['))
            {
                int mid = line.IndexOf('|', i), end = line.IndexOf(']', i);
                line = line.Substring(0, i) + (many ? line.Substring(mid + 1, end - mid - 1) : line.Substring(i + 1, mid - i - 1)) + line.Substring(end + 1);
            }
            string who = GamePlans.Who(them);
            return line.Replace("{W}", char.ToUpperInvariant(who[0]) + who.Substring(1)).Replace("{w}", who);
        }

        /// <summary>Every line, for the tests that keep them short and honest.</summary>
        public static IEnumerable<string> AllLines(IList<WrestlerSnapshot> them)
        {
            foreach (var set in new[] { Holes, Leans, Walls, new[] { Sore, Ahead, Level } })
                foreach (var lines in set)
                    if (lines != null) foreach (var l in lines) yield return Fill(l, them);
        }
    }
}
