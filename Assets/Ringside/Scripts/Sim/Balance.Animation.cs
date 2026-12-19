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
        public const int HitStopFrames = 3;
        public const int HitStopFramesLight = 2;
        public const int HitStopFramesHeavy = 4;
        /// <summary>Torso squash on impact: scale (1+a, 1-a) decaying over SquashFrames.</summary>
        public const float SquashAmount = 0.20f;
        public const int SquashFrames = 8;
        /// <summary>Defender squash is this fraction of the attacker's.</summary>
        public const float DefenderSquashFactor = 1.3f;
        /// <summary>Torso stretch during a windup keyframe: scale (1-a, 1+a) at full windup.</summary>
        public const float StretchAmount = 0.12f;
        /// <summary>Idle breathing on the torso (scale amplitude, period in frames).</summary>
        public const float IdleBreathAmount = 0.025f;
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
        public const float ShakeLight = 0.05f;
        public const float ShakeMedium = 0.10f;
        public const float ShakeHeavy = 0.20f;
        public const float ShakeFinisher = 0.38f;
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
        public const float SpeedSlow = 1f;
        public const float SpeedNormal = 2f;
        public const float SpeedFast = 4f;
        /// <summary>Default speed for Standard matches; Title/Tournament/Grudge use DefaultSpeedBigMatch.</summary>
        public const float DefaultSpeedStandard = SpeedNormal;
        public const float DefaultSpeedBigMatch = SpeedSlow;
        /// <summary>Extra hold (seconds at 1x) after a moment so the beat reads; divided by speed.</summary>
        public const float NearFallHoldSeconds = 2.0f;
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
        public const int CommentaryFeedLines = 6;
        /// <summary>Seconds a pin count step lasts at 1x ("1... 2...").</summary>
        public const float PinCountStepSeconds = 0.45f;

        // =====================================================================
        // CROWD VISUALS AND AUDIO (read the sim's crowd channel; never recompute)
        // =====================================================================
        public const float CrowdBobMinHz = 0.35f;
        public const float CrowdBobMaxHz = 3.2f;
        public const float CrowdBobAmplitude = 0.10f;
        public const float CrowdVolumeMin = 0.05f;
        public const float CrowdVolumeMax = 0.75f;
        public const float CrowdPitchMin = 0.85f;
        public const float CrowdPitchMax = 1.25f;
        public const float CrowdAudioLerpPerSecond = 2.0f;
        public const float StingVolume = 0.7f;
        public const float ImpactVolume = 0.5f;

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

        // =====================================================================
        // CARTOON ART (procedural sprites drawn in code: Presentation/Art)
        // Colors are sRGB 0..1 triplets. "ByBuild" arrays are indexed by Archetype
        // (Powerhouse, Technician, HighFlyer, Showman).
        // =====================================================================
        /// <summary>Master toggle: false = the old flat placeholder rects everywhere.</summary>
        public const bool ArtCartoonEnabled = true;
        /// <summary>Texture density of wrestler part sprites (pixels per world unit before rig scale).</summary>
        public const float ArtPixelsPerUnit = 100f;
        public const float ArtFxPixelsPerUnit = 96f;
        public const float ArtStagePixelsPerUnit = 48f;
        public const float ArtCrowdPixelsPerUnit = 64f;
        /// <summary>Thick dark outline width (units) and inner detail line radius.</summary>
        public const float ArtOutline = 0.055f;
        public const float ArtDetailLine = 0.017f;
        public static readonly float[] ArtInkColor = { 0.07f, 0.05f, 0.10f };
        /// <summary>2-tone cel shade: shadow = fill * Mul + Add (cool purple shift), crescent width in units.</summary>
        public const float ArtShadeMulR = 0.68f, ArtShadeMulG = 0.62f, ArtShadeMulB = 0.74f;
        public const float ArtShadeAddR = 0.02f, ArtShadeAddG = 0.01f, ArtShadeAddB = 0.07f;
        public const float ArtShadeWidth = 0.11f;
        /// <summary>Far-side limbs (armL, legL) are darkened by this factor for depth.</summary>
        public const float ArtFarLimbShade = 0.82f;

        // Proportions (rig units). Oversized head, big fists, chunky boots.
        public const float ArtHeadScale = 1.12f;
        /// <summary>How far (x head scale) the skull sits down over the neck joint.</summary>
        public const float ArtHeadDrop = 0.08f;
        public const float ArtTorsoBaseWidth = 1.2f;
        public const float ArtTorsoHeight = 1.32f;
        /// <summary>Height above the pelvis where trunks/singlet gear ends and the belt sits.</summary>
        public const float ArtTrunksTop = 0.46f;
        public const float ArtArmRadius = 0.19f;
        public const float ArtArmLength = 1.05f;
        public const float ArtFistSize = 0.5f;
        public const float ArtLegRadius = 0.23f;
        public const float ArtLegLength = 1.1f;
        public const float ArtBootToe = 0.5f;
        public static readonly float[] ArtTorsoWidthByBuild = { 1.12f, 1.0f, 0.86f, 1.0f };
        public static readonly float[] ArtChestFlareByBuild = { 1.18f, 1.0f, 0.95f, 1.05f };
        public static readonly float[] ArtWaistByBuild = { 0.98f, 0.82f, 0.72f, 0.8f };
        public static readonly float[] ArtArmThicknessByBuild = { 1.5f, 1.05f, 0.85f, 1.0f };
        public static readonly float[] ArtFistByBuild = { 1.35f, 1.05f, 0.92f, 1.05f };
        public static readonly float[] ArtLegThicknessByBuild = { 1.25f, 1.0f, 0.85f, 0.95f };
        public static readonly float[] ArtBootByBuild = { 1.15f, 1.0f, 0.95f, 1.05f };
        public static readonly float[] ArtHeadByBuild = { 0.96f, 1.0f, 1.04f, 1.02f };

        public static readonly float[] ArtMouthColor = { 0.45f, 0.08f, 0.12f };
        public static readonly float[] ArtTongueColor = { 0.95f, 0.45f, 0.5f };
        public static readonly float[] ArtSweatColor = { 0.62f, 0.88f, 1.0f };

        // Expressions (seconds of real time an event-driven face holds before the pose-driven face returns).
        public const float ArtFaceHitSeconds = 0.55f;
        public const float ArtFaceStrainSeconds = 0.35f;
        public const float ArtFaceCheerSeconds = 1.6f;

        // Portrait (Tale of the Tape): canvas size in units and texture pixels, body scale inside it.
        public const float ArtPortraitUnits = 3.2f;
        public const int ArtPortraitPixels = 320;
        public const float ArtPortraitBodyScale = 1.1f;
        public const float ArtPortraitHeadScale = 1.12f;

        // Juice art
        public const int ArtSweatDrops = 3;
        public const float ArtSweatSeconds = 0.55f;
        public const int ArtDustPuffs = 4;
        public const int ArtDustPuffsHeavy = 7;
        public const float ArtDustSeconds = 0.6f;
        public const float ArtDustSize = 0.9f;
        public const float ArtStarBurstSize = 1.5f;
        public const float ArtStarBurstSpin = 90f;
        public const float ArtSpeedLineWidth = 0.22f;
        public static readonly float[] ArtStarBurstColor = { 1.0f, 0.93f, 0.45f };
        public static readonly float[] ArtStarBurstFinisherColor = { 1.0f, 0.82f, 0.18f };

        // Crowd: near rows are individual bobbing fans (one renderer each); far tiers are one baked sprite.
        public const float ArtCrowdOutline = 0.035f;
        public const int ArtCrowdVariants = 16;
        public static readonly int[] ArtCrowdRowsByTier = { 1, 3, 4, 4 };
        public static readonly float[] ArtCrowdSpacingByTier = { 2.4f, 0.95f, 0.7f, 0.62f };
        public static readonly float[] ArtCrowdDensityByTier = { 0.55f, 0.5f, 0.85f, 0.95f };
        /// <summary>Hard cap on individual fan renderers per arena.</summary>
        public const int ArtCrowdMaxFans = 260;
        /// <summary>Fans switch to the arms-up frame above this crowd intensity (0..1) or during a pop.</summary>
        public const float ArtCrowdCheerThreshold = 0.62f;
        public const float ArtCrowdCheerPop = 0.45f;
        /// <summary>Baked far-crowd backdrop (Tier 2/3): rows and heads per row.</summary>
        public static readonly int[] ArtFarCrowdRowsByTier = { 0, 0, 5, 9 };
        public const int ArtFarCrowdHeadsPerRow = 90;
        public const float ArtFarCrowdBobAmplitude = 0.04f;

        // Stage
        public const float ArtStageOutline = 0.06f;
        public const float ArtFluorescentFlickerChance = 0.05f;
        public const float ArtPyroSeconds = 0.9f;
        public const float ArtPyroHeight = 3.4f;
        public const float ArtPyroPopThreshold = 0.9f;
        public const int ArtStageLights = 5;
    }
}
