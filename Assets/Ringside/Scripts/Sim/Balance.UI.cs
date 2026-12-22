// Balance.UI.cs: manager-layer UI pacing numbers (toasts, feeds, list sizes, tutorial hint window).
// Same rule as the other Balance files: UI code never hardcodes a pacing number.
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>afiq (20 Dec): the in-match corner (shouts + stance) is removed from the game. The sim code
        /// stays so old replays still play back, but no match offers it.</summary>
        public const bool MatchCornerEnabled = false;
        /// <summary>Seconds a milestone / info toast stays on screen.</summary>
        public const float UiToastSeconds = 4.5f;
        /// <summary>Seconds a short info toast (saved, restored) stays on screen.</summary>
        public const float UiShortToastSeconds = 2.5f;
        /// <summary>News items shown on the World screen.</summary>
        public const int UiNewsFeedCount = 14;
        /// <summary>Career-log lines shown in the hub's "this week" feed.</summary>
        public const int UiWeekFeedLines = 10;
        /// <summary>Career History timeline rows per page.</summary>
        public const int UiHistoryPageSize = 40;
        /// <summary>Skip Time choices offered in the hub (weeks).</summary>
        public static readonly int[] UiSkipWeekChoices = { 2, 4, 8 };
        /// <summary>Tutorial: how many sim ticks the "Try the pep talk now" highlight stays up after Balance.TutorialPepTalkHintTick.</summary>
        public const int UiTutorialPepHintTicks = 30;
        /// <summary>Tutorial highlight pulse speed (cycles per second).</summary>
        public const float UiTutorialPulseHz = 2.2f;
        /// <summary>Smallest text the manager UI draws (px at the reference resolution): smaller sizes are raised to this.</summary>
        public const int UiMinTextSize = 14;
        /// <summary>Wear at or above this shows the career-health readout as "worn" (amber).</summary>
        public const int UiWearWarn = 45;
        /// <summary>Wear at or above this shows the career-health readout as "danger" (red).</summary>
        public const int UiWearDanger = 70;
        /// <summary>Confidence below this reads as "shaken" on the career-health readout.</summary>
        public const int UiConfidenceLow = 30;
        /// <summary>Volume slider step for the settings screen.</summary>
        public const float UiVolumeStep = 0.1f;
        /// <summary>Default master / crowd volume for a fresh install.</summary>
        public const float UiDefaultMasterVolume = 0.9f;
        public const float UiDefaultCrowdVolume = 1.0f;
        /// <summary>Seconds the manager UI waits for a stalled match layer before finishing the match headlessly.</summary>
        public const float UiStuckWatchdogSeconds = 3f;
        /// <summary>Mouse-wheel scroll distance (px) in lists.</summary>
        public const float UiWheelScroll = 60f;
        /// <summary>Manager UI reference resolution: smaller = everything larger on screen.</summary>
        public const int UiReferenceWidth = 1366, UiReferenceHeight = 768;
        public const int UiHubTopBarMinHeight = 92;
        /// <summary>Frame cap (vsync on as well).</summary>
        public const int UiTargetFrameRate = 60;

        // ------------------------------------------------------------------ motion & polish (manager UI only)

        /// <summary>Screen change: outgoing fade/slide (ms), incoming slide-in (ms), slide distance (px).</summary>
        public const float UiScreenOutMs = 140f, UiScreenInMs = 220f, UiScreenSlidePx = 56f;
        /// <summary>Clicks are ignored for this long after a screen change starts (ms): no double-advance.</summary>
        public const float UiInputLockMs = 160f;
        /// <summary>The dip through black between the menus and a match.</summary>
        public const float UiCurtainMs = 450f;
        /// <summary>No input lock may last longer than this (guards against a stale lock between Play sessions).</summary>
        public const float UiInputLockMaxSeconds = 2f;
        /// <summary>Modal pop-in / pop-out (ms) and the card's starting scale.</summary>
        public const float UiModalInMs = 200f, UiModalOutMs = 120f, UiModalStartScale = 0.92f;
        /// <summary>Toast slide-in / slide-out (ms) and slide distance (px).</summary>
        public const float UiToastInMs = 260f, UiToastOutMs = 300f, UiToastSlidePx = 420f;
        /// <summary>Hub tab page: duration per card (ms), delay between cards (ms), rise distance (px), how many cards stagger.</summary>
        public const float UiStaggerMs = 220f, UiStaggerStepMs = 45f, UiStaggerRisePx = 16f;
        public const int UiStaggerMaxItems = 10;
        /// <summary>Button hover lift (px), press squash scale, hover/press transition (ms).</summary>
        public const float UiButtonLiftPx = 2f, UiButtonPressScaleX = 1.03f, UiButtonPressScaleY = 0.93f, UiButtonTransitionMs = 90f;
        /// <summary>Card "shadow": bottom border thickness vs the other sides.</summary>
        public const float UiCardBorder = 3f, UiCardShadow = 6f, UiCardRadius = 12f;
        /// <summary>Spacing scale (px): xs, s, m, l, xl.</summary>
        public const float UiSpaceXs = 4f, UiSpaceS = 8f, UiSpaceM = 12f, UiSpaceL = 18f, UiSpaceXl = 28f;
        /// <summary>The display face (Bebas Neue) is condensed: its sizes are scaled up by this.</summary>
        public const float UiDisplayFontScale = 1.14f;
        /// <summary>Training: stat bar fill (ms), "+3 POWER" float (ms), burst particles.</summary>
        public const float UiStatGainMs = 900f, UiFloaterMs = 1400f, UiFloaterRisePx = 54f;
        public const int UiBurstParticles = 14;
        /// <summary>Week advance: week chip tick (ms).</summary>
        public const float UiWeekTickMs = 450f;
        /// <summary>Celebration: banner sweep (ms), headline slam (ms), count-up (ms), confetti pieces and fall time (s).</summary>
        public const float UiCelebrateSweepMs = 420f, UiCelebrateSlamMs = 380f, UiCelebrateCountMs = 1300f, UiConfettiSeconds = 3.2f;
        public const int UiConfettiPieces = 90, UiCelebrateStarRays = 16;
        /// <summary>At most this many celebration cards after one week (the rest go to toasts).</summary>
        public const int UiMaxCelebrationsPerWeek = 3;
        /// <summary>The Fall: fade to dark (ms), shake length (ms) and amplitude (px).</summary>
        public const float UiFallFadeMs = 1600f, UiFallShakeMs = 700f, UiFallShakePx = 4f;
        /// <summary>Title screen: logo pulse speed (cycles/s) and scale, spotlight drift speed.</summary>
        public const float UiTitlePulseHz = 0.6f, UiTitlePulseScale = 0.035f, UiSpotlightDriftHz = 0.07f;
        /// <summary>UI sound volume (relative to master).</summary>
        public const float UiSfxVolume = 0.35f;
        // ------------------------------------------------------------------ cinematic stills (Resources/Ringside/Cinematics)

        /// <summary>Native size of every cinematic still (px).</summary>
        public const int UiCineWidth = 480, UiCineHeight = 270;
        /// <summary>Integer scaling: use the next whole multiple of the still's size when it over-crops by at most this fraction; else scale-to-fill.</summary>
        public const float UiCineIntegerSlack = 0.12f;
        /// <summary>Every shot zooms in at least this much so the corners (watermarks) sit just outside the frame.</summary>
        public const float UiCineMinZoom = 1.0f;
        /// <summary>Kling's terms (4.5, 3.1b): keep its marks on its outputs, so never crop them out; credit every still.</summary>
        public const bool UiCineCropWatermarks = false;
        /// <summary>Show stills made with Kling? Kling's terms need a visible credit on them, so they're off: screens use
        /// their painted art until each still is regenerated elsewhere (then add it to Cinematics.NotKling).</summary>
        public const bool UiCineShowKlingStills = false;
        public const string UiCineCreditText = "Made with Kling AI";
        public const int UiCineCreditSize = 12;
        /// <summary>Corner vignette strength (alpha of the darkest disc) and radius as a fraction of the frame height.</summary>
        public const float UiCineVignetteAlpha = 0.22f, UiCineVignetteRadius = 0.55f;

        /// <summary>Boot intro: three shots (ms), crossfade between them (ms), fade to title (ms). Total ≈ 7.6 s.</summary>
        public const float UiIntroShotAMs = 2800f, UiIntroShotBMs = 2800f, UiIntroShotCMs = 3200f, UiIntroCrossfadeMs = 700f, UiIntroOutMs = 450f;
        /// <summary>Boot intro: logo slam delay into the last shot (ms), slam length (ms), start scale; shake (ms, px).</summary>
        public const float UiIntroLogoDelayMs = 700f, UiIntroLogoSlamMs = 420f, UiIntroLogoFromScale = 2.6f, UiIntroShakeMs = 380f, UiIntroShakePx = 4f;
        /// <summary>Seconds from the start of fight_intro_energetic to its first drum hit (measured), so the hit can land on the logo slam.</summary>
        public const float UiIntroMusicLeadSeconds = 0.35f;
        /// <summary>Boot intro: logo size, "Press any key" hint delay (ms) and blink speed (cycles/s), letterbox height (% of screen).</summary>
        public const int UiIntroLogoSize = 150;
        public const float UiIntroHintDelayMs = 400f, UiIntroHintBlinkHz = 1.1f, UiIntroLetterboxPct = 7f;

        /// <summary>Title screen: still drift period (s, one there-and-back), darkening alpha over it.</summary>
        public const float UiTitleStillDriftSeconds = 46f, UiTitleStillDim = 0.52f;

        /// <summary>Training: flash card length (ms), fade in/out (ms), strip height (% of screen); Training tab header height (px).</summary>
        public const float UiTrainFlashMs = 1200f, UiTrainFlashFadeInMs = 160f, UiTrainFlashFadeOutMs = 320f, UiTrainFlashHeightPct = 40f;
        public const float UiTrainHeaderHeight = 150f, UiTrainHeaderDriftSeconds = 30f;

        /// <summary>Celebration / tier intro backdrop: pan length (s) and darkening alpha.</summary>
        public const float UiCelebrateStillPanSeconds = 16f, UiCelebrateStillDim = 0.55f, UiTierIntroStillDim = 0.45f;
        /// <summary>Music level (fraction of the music volume) under the fall screen and under a celebration fanfare.</summary>
        public const float UiFallMusicDuck = 0.15f, UiCelebrateMusicDuck = 0.4f;

        /// <summary>The Fall: still push-in length (s) and rain (streaks on screen, speed px/s, length in still pixels, slant px per px fallen).</summary>
        public const float UiFallStillPushSeconds = 24f;
        /// <summary>How long the fall screen holds on the still alone before the title drops.</summary>
        public const float UiFallHoldMs = 1400f;
        /// <summary>Celebration cold open (tier promotion, title win): seconds per shot and the dissolve between them.</summary>
        public const float UiColdOpenShotSeconds = 1.8f, UiColdOpenCrossfadeSeconds = 0.45f;
        public const int UiRainStreaks = 90;
        public const float UiRainSpeedMin = 620f, UiRainSpeedMax = 980f, UiRainLenMin = 5f, UiRainLenMax = 12f, UiRainSlant = 0.12f, UiRainAlpha = 0.38f;

        /// <summary>Embers: spawned per second, life (s), rise speed (px/s); sparks per burst and burst interval (s).</summary>
        public const float UiEmberRate = 26f, UiEmberLifeMin = 1.2f, UiEmberLifeMax = 2.6f, UiEmberRiseMin = 40f, UiEmberRiseMax = 120f;
        public const int UiSparkBurst = 10;
        public const float UiSparkIntervalMin = 0.35f, UiSparkIntervalMax = 0.9f, UiSparkSpeed = 260f, UiSparkGravity = 520f;
        /// <summary>Camera flashes per second and flash life (s).</summary>
        public const float UiFlashRate = 9f, UiFlashLifeMin = 0.08f, UiFlashLifeMax = 0.2f;
        /// <summary>Hard cap on live particles in one field.</summary>
        public const int UiParticleCap = 140;
    }
}
