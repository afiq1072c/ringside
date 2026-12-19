using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The match's playback speed for everything outside the director's own frame loop (camera follow, shake and
    /// zoom, crowd sway, impact FX, the referee's count overlay). The director sets it with the speed bar (1x/2x/3x)
    /// and resets it to 1 on teardown. Audio never reads it, so pitch stays the same.
    /// </summary>
    public static class MatchTime
    {
        public static float Speed { get; set; } = 1f;
        /// <summary>Time.deltaTime scaled by the match speed.</summary>
        public static float DeltaTime => Time.deltaTime * Speed;
        /// <summary>Time.unscaledDeltaTime scaled by the match speed.</summary>
        public static float UnscaledDeltaTime => Time.unscaledDeltaTime * Speed;
    }
}
