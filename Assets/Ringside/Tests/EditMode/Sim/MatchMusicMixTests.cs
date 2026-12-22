using NUnit.Framework;
using Ringside.Sim;

namespace Ringside.Tests
{
    public class MatchMusicMixTests
    {
        [Test]
        public void SilentRightAfterTheBell()
        {
            Assert.AreEqual(0f, MatchMusicMix.Level(90, MatchBeat.FeelingOut, 0f));
            Assert.AreEqual(0f, MatchMusicMix.Level(90, MatchBeat.FeelingOut, Balance.MusicMatchQuietSeconds - 0.1f));
        }

        [Test]
        public void FadesInAfterTheQuietStart()
        {
            float half = MatchMusicMix.Level(100, MatchBeat.Shine, Balance.MusicMatchQuietSeconds + Balance.MusicMatchFadeInSeconds * 0.5f);
            float full = MatchMusicMix.Level(100, MatchBeat.Shine, Balance.MusicMatchQuietSeconds + Balance.MusicMatchFadeInSeconds + 1f);
            Assert.That(half, Is.GreaterThan(0f).And.LessThan(full));
            Assert.AreEqual(1f, full, 1e-4f);
        }

        [Test]
        public void HotterCrowdMeansLouderBed()
        {
            float t = Balance.MusicMatchQuietSeconds + Balance.MusicMatchFadeInSeconds + 5f;
            float cold = MatchMusicMix.Level(0, MatchBeat.Heat, t), hot = MatchMusicMix.Level(100, MatchBeat.Heat, t);
            Assert.AreEqual(Balance.MusicMatchHeatMin, cold, 1e-4f);
            Assert.That(hot, Is.GreaterThan(cold));
        }

        [Test]
        public void BackHalfOfTheMatchIsFullBed()
        {
            float t = Balance.MusicMatchQuietSeconds + Balance.MusicMatchFadeInSeconds + 60f;
            Assert.AreEqual(1f, MatchMusicMix.Level(10, MatchBeat.Comeback, t), 1e-4f);
            Assert.AreEqual(1f, MatchMusicMix.Level(10, MatchBeat.Finish, t), 1e-4f);
        }

        [Test]
        public void ShowdownSongNeverStartsSilent()
        {
            Assert.That(MatchMusicMix.Level(50, MatchBeat.FeelingOut, 0f, quietStart: false), Is.GreaterThan(0f));
        }
    }
}
