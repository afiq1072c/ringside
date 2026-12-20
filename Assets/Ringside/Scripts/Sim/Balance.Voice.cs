// Balance.Voice.cs: the voiced play-by-play callouts (Sim/Commentary/VoiceCaller.cs, Presentation/MatchVoice.cs).
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>Default commentary voice volume (Settings slider, 0..1; 0 = off).</summary>
        public const float VoiceDefaultVolume = 0.8f;
        /// <summary>Quiet gap (real seconds) after a callout ends before an ordinary callout may play.
        /// Key moments (near-falls, finishers, hot tags, the finish) ignore it.</summary>
        public const double VoiceCooldownSeconds = 4.0;
        /// <summary>The gap is longer at 2x/3x so the voice does not turn into a stream of shouting.</summary>
        public const double VoiceCooldownFastSeconds = 6.0;
        /// <summary>The same moment (e.g. "slam") is not called again within this many real seconds (key moments excepted).</summary>
        public const double VoiceSameMomentSeconds = 14.0;
        /// <summary>Chance an ordinary (minor) moment is voiced when the voice is free. Keeps the booth from calling every bump.</summary>
        public const double VoiceMinorChance = 0.45;
        /// <summary>Chance a big moment (dive, signature, comeback...) is voiced when the voice is free.</summary>
        public const double VoiceBigChance = 0.9;
        /// <summary>Crowd callout ("Listen to this crowd!"): crowd intensity (0..1) needed, and its own long cooldown.</summary>
        public const double VoiceCrowdThreshold = 0.72;
        public const double VoiceCrowdCooldownSeconds = 40.0;
        public const double VoiceCrowdChance = 0.35;
        /// <summary>Clip length assumed when the real one is unknown (seconds).</summary>
        public const double VoiceDefaultClipSeconds = 1.5;
        /// <summary>Gap between a callout and its follow-up ("Cover!" then "He kicked out!"), seconds at 1x.</summary>
        public const double VoiceFollowUpGap = 0.25;
        /// <summary>The music bed drops to this fraction while the announcer speaks.</summary>
        public const float VoiceMusicDuck = 0.55f;
        /// <summary>Fade time for the duck (seconds, real time).</summary>
        public const float VoiceDuckFadeSeconds = 0.2f;

        // ---- timing: seconds at 1x from the start of the tick's presentation to the call (scaled by the speed).
        /// <summary>"Cover!" lands as the cover goes on.</summary>
        public const double VoiceCoverDelay = 0.35;
        /// <summary>"He kicked out!" / "So close!" land on the kick-out (after the cover and the two count).</summary>
        public const double VoiceKickoutDelay = 1.9;
        /// <summary>"One! Two! NO!" is called along with the count, so it starts with the cover.</summary>
        public const double VoiceCountCallDelay = 0.6;
        /// <summary>"One, two, three!" calls the count with the referee; the shorter win calls land on the three.</summary>
        public const double VoicePinCountDelay = 0.9;
        public const double VoicePinWinDelay = 2.4;
        /// <summary>The finisher call during the set-up, the "It connects!" call on the impact.</summary>
        public const double VoiceFinisherSetupDelay = 0.0;
        public const double VoiceFinisherHitDelay = 0.7;
    }
}
