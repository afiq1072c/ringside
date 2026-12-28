using System.Linq;
using NUnit.Framework;
using Ringside.Quality;

namespace Ringside.Tests.Quality
{
    public class QualitySentenceTests
    {
        static QualityReport Report(double logic, double shape, double crowd, double finish, double novelty, double stars) => new QualityReport
        {
            InternalLogic = logic * Balance.InternalLogicMax, Shape = shape * Balance.ShapeMax, CrowdInvestment = crowd * Balance.CrowdInvestmentMax,
            FinishPayoff = finish * Balance.FinishPayoffMax, Novelty = novelty * Balance.NoveltyMax, DisplayStars = stars,
        };

        [Test]
        public void IsOneSentence_WithoutNumbers_ForAnyMatch()
        {
            double[] shares = { 0, 0.4, 0.6, 1 };
            foreach (var a in shares)
                foreach (var b in shares)
                    foreach (var c in shares)
                        foreach (var stars in new[] { 1.0, 2.5, 3.5, 5.0 })
                        {
                            string s = QualitySentence.For(Report(a, b, c, a, b, stars));
                            Assert.That(s, Does.EndWith("."));
                            Assert.That(s.Count(x => x == '.'), Is.EqualTo(1), s);
                            Assert.That(s.Any(char.IsDigit), Is.False, s);
                        }
        }

        [Test]
        public void NamesWhatEarnedAndWhatCost()
        {
            Assert.That(QualitySentence.For(Report(0.6, 0.6, 1, 0.1, 0.6, 3)), Is.EqualTo("A crowd louder than usual lifted it, but a flat finish held it back."));
            Assert.That(QualitySentence.For(Report(0.1, 0.1, 0.1, 0, 0.2, 1.5)), Is.EqualTo("What held it back: too little variety."));
            var great = Report(1, 1, 0.13, 0.5, 0.78, 4.5);
            great.NearFalls = 3;
            Assert.That(QualitySentence.For(great), Is.EqualTo("What made it: selling that made every big hit count and a build full of near-falls."));
        }

        [Test]
        public void WhatIsAlwaysLowOnATier_IsNotBlamed()
        {
            // A backyard crowd is small on every night: that is the venue, not the match.
            for (int tier = 0; tier < 4; tier++)
            {
                var usual = Report(Balance.UsualLogic[tier], Balance.UsualShape[tier], Balance.UsualCrowd[tier], Balance.UsualFinish[tier], Balance.UsualNovelty[tier], 3);
                usual.Tier = tier;
                Assert.That(QualitySentence.For(usual), Is.EqualTo("A solid match, about what this level expects."));
            }
        }
    }
}
