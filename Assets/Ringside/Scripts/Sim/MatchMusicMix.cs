// MatchMusicMix.cs: how loud the music under a live match should be, from the match itself.
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.
// Used by Presentation/MatchDirector + Presentation/Music. Track-agnostic, so a new Treblo bed drops in by name only.

using Ringside.Sim;

namespace Ringside
{
    /// <summary>
    /// The match's music follows the match without ever changing track (afiq: the music changed too often):
    /// crowd and ring only for the first seconds after the bell, then the bed fades in quietly and rises with
    /// crowd heat and the match's beat. Near-fall drop-outs are separate (Music.DropOut / SlamBack).
    /// </summary>
    public static class MatchMusicMix
    {
        /// <summary>
        /// The bed's level (0..1, a multiplier on top of the track's own level) at this moment of the match.
        /// secondsSinceBell is 1x match time; crowd is 0..100; quietStart false = the song was already playing
        /// before the bell (the Showdown), so it never drops out at the start.
        /// </summary>
        public static float Level(double crowd, MatchBeat beat, float secondsSinceBell, bool quietStart = true)
        {
            float heat = Clamp01((float)crowd / 100f);
            float level = Lerp(Balance.MusicMatchHeatMin, 1f, heat);
            if (beat == MatchBeat.Comeback || beat == MatchBeat.NearFall || beat == MatchBeat.Finish) level = 1f; // the back half of the match: full bed
            if (!quietStart) return level;
            if (secondsSinceBell < Balance.MusicMatchQuietSeconds) return 0f;
            float fade = (secondsSinceBell - Balance.MusicMatchQuietSeconds) / Balance.MusicMatchFadeInSeconds;
            return level * Clamp01(fade);
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }
}
