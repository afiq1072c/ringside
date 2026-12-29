using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>
    /// The corner's words before the bell. Each line only says what the match maths backs up. With no real hole in the
    /// opposition the plans cost a few points of win chance and buy something else, so the corner talks about that:
    /// a small lean, a sore body, being the favourite or just the better wrestler (no plan wins most), or a coin toss (a gamble costs nothing).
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
            "A straight match suits {w} more than you.", "{W} [is|are] a step up from you. Don't wrestle the match they want.", "Toe to toe, {w} [comes|come] out a little ahead. Make it messy.",
        };
        // the same, when the real odds are against you too
        static readonly string[] Underdog =
        {
            "You're the underdog tonight. {W} [knows|know] it too.", "The smart money is on {w}. You need something they don't expect.", "Nobody is picking you over {w}. That can be useful.",
            "Long odds against {w}. Only a wild match helps you.", "{W} should win a tidy match. So don't give them one.",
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
        // better stats, but the real odds say it is anybody's match: still, no plan wins more than any plan
        static readonly string[] Edge =
        {
            "You look better on paper, but this one is close. Your own match is the best bet.", "Good as you are, {w} can win this. Tricks would cost you.", "Closer than the tape says. Keep it simple against {w}.",
            "You have the better numbers. {W} won't care. Stay steady.", "No easy night. Chase stars with {w} and you could pay for it.", "Nothing to aim at, and {w} can hang with you. Trust what you do best.",
        };
        static readonly string[] Behind =
        {
            "Most people pick {w}, and there is no hole to aim at.", "The bookies like {w} tonight. Nothing on tape says why.", "No hole on the tape, and long odds. Give {w} a fight.",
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
            weakness == GamePlan.None ? "" : Fill(Pick(weakness == GamePlan.GoForBroke && MonteCarloOdds.Booked(cfg) < Balance.OddsUnderdog ? Underdog : Holes[(int)weakness], cfg, 0), cfg.TeamB);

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
            // Better stats alone don't make a favourite (at the top they win about half): only the real odds do.
            double odds = MonteCarloOdds.Booked(cfg);
            if (odds > Balance.OddsFavourite) return Ahead;
            if (odds < Balance.OddsUnderdog) return Behind;
            return Fit(GamePlan.GoForBroke) <= -Balance.CornerCostlyFit ? Edge : Level;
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
            foreach (var set in new[] { Holes, Leans, Walls, new[] { Sore, Ahead, Edge, Behind, Level, Underdog } })
                foreach (var lines in set)
                    if (lines != null) foreach (var l in lines) yield return Fill(l, them);
        }
    }
}
