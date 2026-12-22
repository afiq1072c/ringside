// Balance.Music.cs: background music levels and fades (Presentation/Music.cs).
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Default music volume (Settings slider, 0..1).</summary>
        public const float MusicDefaultVolume = 0.55f;
        /// <summary>Crossfade between tracks (seconds, real time).</summary>
        public const float MusicCrossfadeSeconds = 1.2f;
        /// <summary>The bed under a match, as a fraction of the music volume, so the crowd and impacts stay on top.</summary>
        public const float MusicMatchBedLevel = 0.4f;

        // ---- the bed follows the match (MatchMusicMix; Music.SetMatchShape / DropOut / SlamBack) ----
        /// <summary>Seconds after the bell (1x) with only the crowd and the ring, then how long the bed takes to fade in.</summary>
        public const float MusicMatchQuietSeconds = 15f, MusicMatchFadeInSeconds = 4f;
        /// <summary>The bed at a cold crowd, as a fraction of its full match level (a hot crowd = 1).</summary>
        public const float MusicMatchHeatMin = 0.6f;
        /// <summary>How fast the bed follows the match (level change per second), so heat changes are felt, not heard as jumps.</summary>
        public const float MusicMatchShapePerSecond = 0.25f;
        /// <summary>A cover: the music is gone in this many seconds, so the count is heard over the crowd.</summary>
        public const float MusicDropOutSeconds = 0.2f;
        /// <summary>A kick-out: the music slams back in this fast.</summary>
        public const float MusicSlamBackSeconds = 0.06f;
        /// <summary>Bed to comeback song crossfade when the match turns (MatchBeat.Comeback).</summary>
        public const float MusicComebackCrossfadeSeconds = 1.5f;
        /// <summary>Safety: a drop-out that nobody ends (a skip mid-count) lifts itself after this many real seconds.</summary>
        public const float MusicDropOutMaxSeconds = 8f;

        /// <summary>
        /// Per-track level, so every song plays about equally loud (the masters range from -6.8 to -15.5 LUFS;
        /// measured with ffmpeg ebur128, levelled to -14). Add a line when a track is added.
        /// </summary>
        public static float MusicTrackTrim(string track)
        {
            switch (track)
            {
                case "entrance_motivation_epic_rock": return 0.44f;
                case "entrance_hard_rock_fireman": return 0.47f;
                case "fight_intro_energetic": return 0.50f;
                case "training_oldschool_workout": return 0.53f;
                case "sting_rock_power": return 0.55f;
                case "menu_hiphop_power": return 0.56f;
                case "fight_action_rock_trailer": return 0.56f;
                case "menu_hiphop_sport": return 0.60f;
                case "entrance_heavy_hard_rock": return 0.60f;
                default: return 1f; // final_showdown, entrance_rival, and the Treblo score (ringside_theme, hub_*, match_*, sting_victory/defeat), mastered at -14 LUFS
            }
        }

        // ---- match effects and crowd mix ----
        public const float CrowdRoarVolumeMax = 0.5f;
        /// <summary>How hard a big moment pushes the roar layer (0..1), how fast it rises and how fast it dies away.</summary>
        public const float CrowdSwellStrength = 0.8f, CrowdSwellAttackPerSecond = 9f, CrowdSwellFadePerSecond = 0.35f;
        public const float CrowdPopVolume = 0.4f, WeaponVolume = 0.65f, ClockTickVolume = 0.45f;
        /// <summary>Iron man: seconds left on the clock when the ticking starts.</summary>
        public const int IronManTickFromSeconds = 10;
        /// <summary>A repeated effect: random pitch range (+/-) and the shortest gap between two of the same.</summary>
        public const float SfxPitchJitter = 0.08f, SfxRepeatGapSeconds = 0.05f;
    }
}
