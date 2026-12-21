using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>What the pixel crowd is doing. Each mood has <see cref="CrowdReactions.FramesPerMood"/> frames in the painted layers.</summary>
    public enum CrowdMood { Calm = 0, Cheer = 1, Stand = 2 }

    /// <summary>
    /// The pixel crowd's reaction state, pure C# so it can be tested. Pops make the crowd cheer (hands up) for a
    /// moment, a near-fall holds hands up through the count, an ovation (finisher, hot tag, the finish, a new champion)
    /// gets them on their feet, and a crowd channel that stays very high eventually stands by itself.
    /// </summary>
    public sealed class CrowdReactions
    {
        public const int FramesPerMood = 2;
        /// <summary>Crowd channel (0..1) above which the crowd cheers, and the level that must hold for <see cref="SustainedSeconds"/> to stand.</summary>
        public const float CheerLevel = 0.72f, StandLevel = 0.88f, SustainedSeconds = 5f;

        float _cheerLeft, _handsUpLeft, _ovationLeft, _sustained;

        public CrowdMood Mood { get; private set; }

        /// <summary>A big moment: cheer for roughly 0.8 s at strength 0.3 up to 2.2 s at 1.</summary>
        public void Pop(float strength = 1f) => _cheerLeft = Math.Max(_cheerLeft, 0.5f + 1.7f * Clamp01(strength));

        /// <summary>Hands up for a while (a near-fall count); refreshed, not stacked.</summary>
        public void HandsUp(float seconds) => _handsUpLeft = Math.Max(_handsUpLeft, Math.Max(0f, seconds));

        /// <summary>On their feet for a while (a finisher landing, a hot tag, the finish, a new champion).</summary>
        public void Ovation(float seconds) => _ovationLeft = Math.Max(_ovationLeft, Math.Max(0f, seconds));

        /// <summary>Hands down at once (the near-fall ended without a finish).</summary>
        public void Settle() { _handsUpLeft = 0f; }

        /// <summary>Advance by <paramref name="dt"/> seconds with the current crowd channel (0..1).</summary>
        public void Tick(float dt, float intensity)
        {
            dt = Math.Max(0f, dt);
            _cheerLeft = Math.Max(0f, _cheerLeft - dt);
            _handsUpLeft = Math.Max(0f, _handsUpLeft - dt);
            _ovationLeft = Math.Max(0f, _ovationLeft - dt);
            _sustained = intensity >= StandLevel ? _sustained + dt : Math.Max(0f, _sustained - dt * 2f);
            if (_ovationLeft > 0f || _sustained >= SustainedSeconds) Mood = CrowdMood.Stand;
            else if (_cheerLeft > 0f || _handsUpLeft > 0f || intensity >= CheerLevel) Mood = CrowdMood.Cheer;
            else Mood = CrowdMood.Calm;
        }

        /// <summary>Index into the painted crowd frames (<paramref name="toggle"/> alternates the two frames of a mood).</summary>
        public static int FrameIndex(CrowdMood mood, int toggle) => (int)mood * FramesPerMood + (toggle & 1);

        /// <summary>Seconds per frame swap: slow sway when calm, quick bounce when cheering, a lively jump when standing.</summary>
        public static float SwapSeconds(CrowdMood mood, float intensity)
        {
            float i = Clamp01(intensity);
            switch (mood)
            {
                case CrowdMood.Stand: return 0.20f - 0.06f * i;
                case CrowdMood.Cheer: return 0.34f - 0.12f * i;
                default: return 1.4f - 0.9f * i;
            }
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
