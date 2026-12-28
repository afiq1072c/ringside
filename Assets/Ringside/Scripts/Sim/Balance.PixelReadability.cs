// Balance.PixelReadability.cs: numbers that make the pixel match easy to read (how close the camera sits,
// the move-name caption). Part of Ringside.Core: never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // MATCH VIEW (camera zoom)
        // =====================================================================
        /// <summary>
        /// At normal framing the camera shows about this much of the 480x270 layout frame (all layout, art and positions keep
        /// using PixelRefWidth/Height). 320x180 = a 1.5x closer camera: wrestlers fill ~24% of the screen height
        /// instead of ~16%, and 1920x1080 is still an exact 6x upscale (the whole ring width still fits). The follow camera pans the extra margin.
        /// </summary>
        public const int PixelViewWidth = 320;
        public const int PixelViewHeight = 180;
        /// <summary>How far the view centre may pan from the home frame's centre (arena margin + the zoom slack).</summary>
        public const int PixelViewPanX = PixelArenaMarginX + (PixelRefWidth - PixelViewWidth) / 2;
        public const int PixelViewPanY = PixelArenaMarginY + (PixelRefHeight - PixelViewHeight) / 2;

        // ---- the fight camera (FightCamera): whole screen pixels per art pixel, so every distance is sharp
        /// <summary>Normal framing always shows at least this much of the arena's width (the ring and its corners).</summary>
        public const int FightCameraMinWidth = 300;
        /// <summary>How much closer than normal framing the two pushes are (big moves and holds; near-falls, the tap and the finish).</summary>
        public const double FightCameraMedium = 1.33, FightCameraClose = 1.67, FightCameraTight = 2.0;
        /// <summary>The story's last fight: how bright the hall is with the house lights down (the ring and its lamps stay lit), and how long they take to come up.</summary>
        public const float HouseLightsDown = 0.38f, HouseLightsSeconds = 1.6f;
        /// <summary>The ring under one lamp while the hall is dark: how much is taken off the mat under it and at the ropes, in how many rings of light.</summary>
        public const float RingShadeMiddle = 0.36f, RingShadeEdge = 0.70f;
        public const int RingShadeSteps = 6;
        /// <summary>How bright the front of the ring (skirt and posts) is then.</summary>
        public const float RingFrontDown = 0.62f;
        /// <summary>Phones held up in the dark: about one watcher in this many.</summary>
        public const int HousePhonesOneIn = 12;
        /// <summary>Seconds between two whole scales while pushing in or pulling out (at 1080p: two steps to Medium, four to Close).</summary>
        public const float FightCameraStepSeconds = 0.10f;
        /// <summary>After the view opened up for a run or a whip: this long with both of them close again before it pushes back in.</summary>
        public const float FightCameraSettleSeconds = 0.6f;
        /// <summary>Room (art px) kept around the outermost feet when pushed in.</summary>
        public const int FightCameraRoomX = 34, FightCameraRoomY = 50;
        /// <summary>How far the action may drift from the centre when pushed in before the camera follows.</summary>
        public const int FightCameraCloseDeadzone = 6;

        /// <summary>Hit flash: how far (0..1) the struck body is washed toward white (1 = the old flat white silhouette).</summary>
        public const float PixelHitFlashWhite = 0.6f;

        // =====================================================================
        // MOVE-NAME CAPTION
        // =====================================================================
        /// <summary>Seconds (real time at 1x) the move-name caption stays up before fading.</summary>
        public const float MoveCaptionSeconds = 1.5f;
        /// <summary>Seconds of the caption's fade out.</summary>
        public const float MoveCaptionFadeSeconds = 0.25f;
        /// <summary>The caption's top sits this many layout px below the action's feet: on the mat under the pair, so it
        /// never covers a lifted body (a suplex holds the man ~75 px up) and stays clear of the top bar and the banner.</summary>
        public const int MoveCaptionBelowPx = 10;
        /// <summary>Caption font size (HUD px at 1080p) for a regular move / a heavy (high-value) move.</summary>
        public const int MoveCaptionFontSize = 30, MoveCaptionFontSizeHeavy = 36;
        /// <summary>Never draw the caption closer than this to the top of the screen (HUD px at 1080p: below the top bar).</summary>
        public const float MoveCaptionMinTop = 228f;
        /// <summary>Keep the caption's bottom this far above the bottom of the screen (HUD px: clear of the commentary feed).</summary>
        public const float MoveCaptionMinBottom = 172f;
    }
}
