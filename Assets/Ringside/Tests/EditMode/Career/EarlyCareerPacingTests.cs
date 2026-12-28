using System.Collections.Generic;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    /// <summary>The first two hours (about 24 weeks) must give a new career a title match and, often, a move up.</summary>
    public class EarlyCareerPacingTests
    {
        /// <summary>Enough careers to tell a slower career from other dice: over 16 sets of 100 seeds the median ran from 25 to 28, with 26 for all of them together.</summary>
        const int Careers = 400, TwoHours = 24;

        [Test]
        public void TitleMatchAndFirstPromotionArriveEarly()
        {
            int titleInTime = 0;
            var tierUp = new List<int>();
            for (int seed = 1; seed <= Careers; seed++)
            {
                var cm = CareerManager.NewCareer(new CareerOptions { Seed = seed, Name = "Kid" });
                int firstTitle = int.MaxValue, firstUp = int.MaxValue;
                cm.OnLog += e =>
                {
                    if ((e.Type == "TITLE_SHOT" || e.Type == "TITLE_WIN") && firstTitle == int.MaxValue) firstTitle = e.Week;
                    if (e.Type == "TIER_UP" && firstUp == int.MaxValue) firstUp = e.Week;
                };
                for (int week = 0; week < 60; week++) cm.QuickWeek();
                if (firstTitle <= TwoHours) titleInTime++;
                tierUp.Add(firstUp);
            }
            tierUp.Sort();
            Assert.GreaterOrEqual(titleInTime, Careers * 80 / 100, "careers with a title match inside two hours");
            Assert.LessOrEqual(tierUp[Careers / 2], 27, "median week of the first move up");
            Assert.GreaterOrEqual(tierUp[Careers / 4], 14, "the first tier should still last a while");
        }
    }
}
