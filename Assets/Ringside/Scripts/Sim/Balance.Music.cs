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
        public const float MusicMatchBedLevel = 0.28f;
    }
}
