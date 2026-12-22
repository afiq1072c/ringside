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
    }
}
