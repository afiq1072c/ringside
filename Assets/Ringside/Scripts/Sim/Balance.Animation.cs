// Balance.Animation.cs: every presentation tuning number (pose animator, juice, camera,
// match pacing on screen, audio mix). Part of Ringside.Core: never reference UnityEngine.
// Per-move keyframe durations live in the move DATA (Resources/Ringside/Moves/moves.json) and a
// test asserts their hit frames equal MoveCatalog.HitFrame.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // POSE ANIMATOR (frames are 60 fps animation frames, scaled by match speed)
        // =====================================================================
        public const int AnimFramesPerSecond = 60;
        /// <summary>Global hit-stop on a landed hit (frames). Spec: 2..4.</summary>
        public const int HitStopFrames = 8;
        public const int HitStopFramesLight = 5;
        public const int HitStopFramesHeavy = 10;
        /// <summary>Fire Pro-style long freeze on the finisher contact frame.</summary>
        public const int HitStopFramesFinisher = 14;
        /// <summary>Defender side-to-side jitter during hit-stop (rig units, shrinks to 0; ~1 px per 0.06 at PPU 16).</summary>
        public const float DefenderShakeLight = 0.06f;
        public const float DefenderShakeMedium = 0.12f;
        public const float DefenderShakeHeavy = 0.12f;
        public const float DefenderShakeFinisher = 0.18f;
        /// <summary>Torso squash on impact: scale (1+a, 1-a) decaying over SquashFrames.</summary>
        public const float SquashAmount = 0f; // snappy sprite look: no squash
        public const int SquashFrames = 8;
        /// <summary>Defender squash is this fraction of the attacker's.</summary>
        public const float DefenderSquashFactor = 1.3f;
        /// <summary>Torso stretch during a windup keyframe: scale (1-a, 1+a) at full windup.</summary>
        public const float StretchAmount = 0f;
        /// <summary>Idle breathing on the torso (scale amplitude, period in frames).</summary>
        public const float IdleBreathAmount = 0f;
        public const int IdleBreathPeriodFrames = 96;
        /// <summary>Default blend when snapping to a pose outside a move.</summary>
        public const int PoseBlendFrames = 8;

        // =====================================================================
        // KNOCKBACK (world units, slide over KnockbackFrames with ease-out)
        // =====================================================================
        public const float KnockbackLight = 0.25f;
        public const float KnockbackMedium = 0.55f;
        public const float KnockbackHeavy = 0.95f;
        public const float KnockbackFinisher = 1.3f;
        public const int KnockbackFrames = 12;
        /// <summary>Units the attacker drifts back after a whiff.</summary>
        public const float WhiffStumble = 0.3f;

        // =====================================================================
        // CAMERA JUICE (all scaled by crowd intensity: lerp(CrowdJuiceMin, CrowdJuiceMax, crowd/100))
        // =====================================================================
        public const float CameraOrthoSize = 4.4f;
        public const float CameraFollowLerpPerSecond = 3.5f;
        public const float CameraYOffset = 1.4f;
        public const float ShakeLight = 0f;
        public const float ShakeMedium = 0f;
        public const float ShakeHeavy = 0.07f;
        public const float ShakeFinisher = 0.10f;
        /// <summary>Shake trauma decays at this rate per second (trauma 1 = full amplitude).</summary>
        public const float ShakeDecayPerSecond = 3.0f;
        public const float ShakeFrequency = 28f;
        /// <summary>Punch-zoom: fraction of ortho size removed on impact, eased back.</summary>
        public const float PunchZoomLight = 0.025f;
        public const float PunchZoomHeavy = 0.07f;
        public const float PunchZoomFinisher = 0.16f;
        public const float PunchZoomReturnSeconds = 0.35f;
        public const float CrowdJuiceMin = 0.6f;
        public const float CrowdJuiceMax = 1.45f;
        public const float ImpactFlashAlpha = 0.45f;
        public const float ImpactFlashAlphaFinisher = 0.8f;
        public const float ImpactFlashSeconds = 0.09f;
        public const int SpeedLineCount = 12;
        public const float SpeedLineSeconds = 0.18f;
        public const float SpeedLineLength = 2.2f;
        /// <summary>Move value (MoveCatalog.Value) at or above which a hit counts as heavy for juice.</summary>
        public const int HeavyHitValue = 5;

        // =====================================================================
        // MATCH SPEED AND ON-SCREEN PACING
        // =====================================================================
        /// <summary>The speed bar's choices: 1x, 2x, 3x (plus Skip). See MatchSpeeds and Balance.Pacing.cs.</summary>
        public const float SpeedSlow = 1f;
        public const float SpeedNormal = 2f;
        public const float SpeedFast = 3f;
        /// <summary>Speed until the player picks one (the pick is remembered in the settings).</summary>
        public const float DefaultMatchSpeed = SpeedSlow;
        /// <summary>Default speed for Standard matches; Title/Tournament/Grudge use DefaultSpeedBigMatch.</summary>
        public const float DefaultSpeedStandard = DefaultMatchSpeed;
        public const float DefaultSpeedBigMatch = SpeedSlow;
        /// <summary>Extra hold (seconds at 1x) after a moment so the beat reads; divided by speed.</summary>
        /// <summary>Near-fall length around the count (the cover, the count, the kickout, a breath); raised with the slower referee count.</summary>
        public const float NearFallHoldSeconds = 2.6f;
        public const float FinisherHoldSeconds = 1.2f;
        public const float HotTagHoldSeconds = 1.0f;
        public const float TagHoldSeconds = 0.6f;
        public const float PinHoldSeconds = 2.6f;
        /// <summary>Delay (seconds at 1x) between the tick firing and the move starting (approach time).</summary>
        public const float ExchangeLeadSeconds = 0.15f;
        /// <summary>Distance between the two legal wrestlers' feet during an exchange.</summary>
        public const float ExchangeSpacing = 1.9f;
        /// <summary>World units per second the wrestlers walk back to their marks.</summary>
        public const float WalkSpeed = 3.2f;
        public const float RingHalfWidth = 4.6f;
        public const float RingFloorY = -2.0f;
        public const float ApronOffsetX = 5.4f;
        public const float ApronOffsetY = 0.55f;
        public const float WrestlerScale = 0.85f;
        public const float ApronScale = 0.75f;
        /// <summary>Feed length on screen.</summary>
        public const int CommentaryFeedLines = 2;
        /// <summary>Seconds (real) a line stays up, and how many shown ticks the booth lets pass before it says a word about a routine move.</summary>
        public const float CommentaryLineSeconds = 5.5f;
        public const int CommentaryQuietTicks = 4;
        /// <summary>When the next move starts, lines about the last one go; one said only just before stays up this long (real seconds) to be read.</summary>
        public const float CommentaryReadSeconds = 1.2f;
        /// <summary>Real seconds a pin count step lasts at 1x ("1... 2...": afiq, 21 Dec: the referee counts too fast).</summary>
        public const float PinCountRealSeconds = 0.95f;
        /// <summary>The same step in the director's play-rate units (what WaitScaled and the PinCount clock take).</summary>
        public const float PinCountStepSeconds = PinCountRealSeconds * (float)PlayRate1x;
        /// <summary>A cover in the last stretch of a main event is counted slower still.</summary>
        public const float PinCountLateMainEvent = 1.2f;

        // =====================================================================
        // CROWD VISUALS AND AUDIO (read the sim's crowd channel; never recompute)
        // =====================================================================
        public const float CrowdBobMinHz = 0.35f;
        public const float CrowdBobMaxHz = 3.2f;
        public const float CrowdBobAmplitude = 0.10f;
        public const float CrowdVolumeMin = 0.25f;
        public const float CrowdVolumeMax = 0.75f;
        public const float CrowdPitchMin = 0.96f;
        public const float CrowdPitchMax = 1.08f;
        public const float CrowdAudioLerpPerSecond = 2.0f;
        public const float StingVolume = 0.7f;
        public const float ImpactVolume = 0.65f;

        // =====================================================================
        // HIGHLIGHTS REEL
        // =====================================================================
        public const float HighlightPlaybackSpeed = 1f;
        /// <summary>Ticks shown before each highlight tick (context).</summary>
        public const int HighlightLeadInTicks = 1;
        /// <summary>Target reel length; per-moment time is shortened to fit.</summary>
        public const float HighlightTargetSeconds = 30f;
        public const float HighlightCardSeconds = 0.8f;
        public const float HighlightOutroSeconds = 3.0f;
    }
}
