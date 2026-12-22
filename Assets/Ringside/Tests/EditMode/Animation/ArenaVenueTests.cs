using NUnit.Framework;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace Ringside.Tests.Animation
{
    public class ArenaVenueTests
    {
        [TestCase(ArenaVenue.Dojo)]
        [TestCase(ArenaVenue.Overseas)]
        public void Venue_PaintsEveryLayerTheViewNeeds(ArenaVenue venue)
        {
            var l = PixelArenaPainter.Paint(0, 5, venue);
            Assert.That(l.Venue, Is.EqualTo(venue));
            Assert.That(l.Crowd.Length, Is.EqualTo(PixelArenaPainter.CrowdFrameCount));
            Assert.That(l.Crowd[0].CountOpaque(), Is.GreaterThan(100));
            Assert.That(l.Barricade.CountOpaque(), Is.GreaterThan(100), "whips still have a rail to hit");
        }

        [Test]
        public void Venue_LooksTheSameAtAnyTier_AndUnlikeTheSmallHall()
        {
            var dojo = PixelArenaPainter.Paint(0, 5, ArenaVenue.Dojo).Background.Pixels;
            Assert.That(PixelArenaPainter.Paint(3, 5, ArenaVenue.Dojo).Background.Pixels, Is.EqualTo(dojo));
            Assert.That(PixelArenaPainter.Paint(1, 5).Background.Pixels, Is.Not.EqualTo(dojo));
            Assert.That(PixelArenaPainter.Paint(1, 5, ArenaVenue.Overseas).Background.Pixels, Is.Not.EqualTo(dojo));
        }
    }
}
