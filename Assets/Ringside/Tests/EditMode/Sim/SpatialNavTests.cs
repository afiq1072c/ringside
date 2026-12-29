using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    public class SpatialNavTests
    {
        // A top row of three, then a column of two under the first one.
        static readonly NavBox[] Page =
        {
            new NavBox(0, 0, 100, 40), new NavBox(120, 0, 100, 40), new NavBox(240, 0, 100, 40),
            new NavBox(0, 100, 100, 40), new NavBox(0, 160, 100, 40),
        };

        [Test]
        public void MovesToTheNearestInThatDirection()
        {
            Assert.AreEqual(1, SpatialNav.Pick(Page, 0, 1, 0));
            Assert.AreEqual(3, SpatialNav.Pick(Page, 0, 0, 1));
            Assert.AreEqual(4, SpatialNav.Pick(Page, 3, 0, 1));
            Assert.AreEqual(0, SpatialNav.Pick(Page, 3, 0, -1));
        }

        [Test]
        public void WrapsAtTheEdgeAlongTheSameRowOrColumn()
        {
            Assert.AreEqual(0, SpatialNav.Pick(Page, 2, 1, 0));
            Assert.AreEqual(0, SpatialNav.Pick(Page, 4, 0, 1));
        }

        [Test]
        public void ReachesAButtonThatIsOffToTheSide()
        {
            Assert.AreEqual(3, SpatialNav.Pick(Page, 1, 0, 1), "down from the middle of the top row reaches the column");
        }

        [Test]
        public void DownFromTheHeaderEntersTheColumnUnderIt()
        {
            // The hub: a header button on the right, a middle column on the left, a feed button low down on the right.
            var hub = new[]
            {
                new NavBox(800, 10, 200, 40), new NavBox(250, 200, 150, 40), new NavBox(420, 200, 150, 40),
                new NavBox(250, 300, 150, 40), new NavBox(1000, 650, 150, 40),
            };
            Assert.AreEqual(4, SpatialNav.Pick(hub, 0, 0, 1), "straight ahead alone skips the column");
            Assert.AreEqual(2, SpatialNav.Enter(hub, 0, new[] { 1, 2, 3 }));
            Assert.AreEqual(-1, SpatialNav.Enter(hub, 0, new int[0]));
        }

        [Test]
        public void SidewaysKeepsToTheRow()
        {
            // The pause menu: the speeds above, then "-" and "+" on either side of a long volume bar.
            var pause = new[] { new NavBox(100, 0, 60, 30), new NavBox(240, 0, 60, 30), new NavBox(180, 50, 40, 30), new NavBox(480, 50, 40, 30) };
            Assert.AreEqual(3, SpatialNav.Pick(pause, 2, 1, 0));
            Assert.AreEqual(2, SpatialNav.Pick(pause, 3, -1, 0));
        }

        [Test]
        public void StaysPutWithNowhereToGo()
        {
            Assert.AreEqual(0, SpatialNav.Pick(new[] { new NavBox(0, 0, 10, 10) }, 0, 1, 0));
        }
    }
}
