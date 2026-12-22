using NUnit.Framework;
using Ringside.Animation.Pixel;

namespace Ringside.Tests.Animation
{
    /// <summary>Every screen picture is a staged scene now, so each name has to build and paint a full frame.</summary>
    public class CineScenesTests
    {
        [Test]
        public void EverySceneBuildsAndFillsTheFrame()
        {
            foreach (var name in CineScenes.Names)
            {
                var s = CineScenes.Build(name, new CineCast());
                var c = CineStage.Render(s, s.Hero);
                foreach (var p in c.Pixels) Assert.AreEqual(255, p.A, name);
            }
        }

        [Test]
        public void TheOneLyingBeatenIsTheOpponentNotAStockWrestler()
        {
            var cast = new CineCast();
            foreach (var name in CineScenes.Names)
            {
                if (name == "breakthrough_dojo") continue; // sparring: the partner takes the fall
                foreach (var actor in CineScenes.Build(name, cast).Actors)
                    if (actor.Keys.Exists(k => k.Pose == "down")) Assert.AreNotSame(cast.Other, actor.Look, name);
            }
            foreach (var name in new[] { "first_win", "tournament", "upset", "title_win_raise" })
                Assert.IsTrue(CineScenes.Build(name, cast).Actors.Exists(a => a.Look == cast.Rival), name);
        }
    }
}
