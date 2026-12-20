using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests.Career
{
    /// <summary>The late-career Dream Match booking: offered only at Tier 3 after settling in; build-up first, match one week later.</summary>
    public class DreamMatchTests
    {
        [Test]
        public void DreamMatch_OfferedOnlyAtTier3_BuildUpThenMatch()
        {
            int builds = 0, played = 0;
            for (int seed = 9000; seed < 9012; seed++)
            {
                var cm = CareerManager.NewCareer(new CareerOptions { Seed = seed, Name = "T", Hometown = "X" });
                var log = new List<CareerLogEntry>();
                cm.OnLog += e => log.Add(e);
                for (int w = 0; w < 500; w++) { cm.QuickWeek(); if (cm.PendingTierIntro != null) cm.AcknowledgeTierIntro(); }
                foreach (var e in log.Where(e => e.Type == "OFFER" && e.Detail.StartsWith("DREAM MATCH")))
                    Assert.AreEqual(3, e.Tier, "dream matches are a Tier 3 booking");
                int lastBuild = -1;
                foreach (var e in log)
                {
                    if (e.Type == "DREAM_BUILDUP") { builds++; lastBuild = e.Week; }
                    else if (e.Type == "DREAM_MATCH" && !e.Detail.Contains("fell through") && lastBuild >= 0)
                    {
                        played++;
                        Assert.GreaterOrEqual(e.Week - lastBuild, Balance.DreamMatchBuildUpWeeks, "the match is at least a build-up week after accepting");
                        lastBuild = -1;
                    }
                }
            }
            Assert.Greater(builds, 0, "some careers get a dream match");
            Assert.Greater(played, 0, "and the build-up pays off in a match");
        }
    }
}
