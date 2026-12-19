// Balance.UI.cs: manager-layer UI pacing numbers (toasts, feeds, list sizes, tutorial hint window).
// Same rule as the other Balance files: UI code never hardcodes a pacing number.
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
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
        /// <summary>Frame cap (vsync on as well).</summary>
        public const int UiTargetFrameRate = 60;
    }
}
