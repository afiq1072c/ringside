// Balance.PixelReferee.cs: the pixel referee (look, where he stands, how fast he moves, the pin count's slap
// timing, the outside count, the dodge). Screen px of the 480x270 home frame (y down); frames at 60 fps,
// scaled by the match speed. Presentation only: the referee never changes the sim.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // LOOK
        // =====================================================================
        /// <summary>Shirt stripes: every Nth pixel column of the white shirt is a dark stripe.</summary>
        public const int PixelRefStripePeriod = 3;
        /// <summary>Raised fingers (counts, the two-fingers signal): length (px) and the fan angle between them.</summary>
        public const float PixelRefFingerPx = 3.2f;
        public const float PixelRefFingerSpreadDeg = 34f;
        /// <summary>Colours: trousers, shoes, skin, hair (hex RGB).</summary>
        public const int PixelRefTrousers = 0x2B2D3A, PixelRefShoes = 0x16151C, PixelRefSkin = 0xE2A983, PixelRefHair = 0x4A4038;

        // =====================================================================
        // WHERE HE STANDS (watching)
        // =====================================================================
        /// <summary>Watching: this far (px) to the side of the outer wrestler, and this far behind (up the screen) the pair's feet line.</summary>
        public const float PixelRefSideGapPx = 34f;
        public const float PixelRefBackPx = 12f;
        /// <summary>The front alternative (when the back spot is blocked): this far in front of the feet line.</summary>
        public const float PixelRefFrontPx = 16f;
        /// <summary>A spot is blocked if a wrestler stands within this many px across and in depth (a sprite is ~43 px tall: closer in depth still overlaps on screen).</summary>
        public const float PixelRefClearPx = 26f, PixelRefClearDepthPx = 40f;
        /// <summary>The spot is re-picked once it is this far (px) from the ideal one (the action moved on).</summary>
        public const float PixelRefDriftPx = 46f;
        /// <summary>Close to the action (px): he crouches, hands on his knees; further away he stands.</summary>
        public const float PixelRefCrouchWithinPx = 72f;
        /// <summary>Kept inside the ropes: insets (px) from the mat edges.</summary>
        public const float PixelRefInsetBack = 12f, PixelRefInsetFront = 8f, PixelRefInsetSide = 16f;

        // =====================================================================
        // MOVING
        // =====================================================================
        /// <summary>Walk, hurry (runs) and slide (on his knees into a cover) speeds, px per frame at 1x.</summary>
        public const float PixelRefWalkPxPerFrame = 0.9f, PixelRefHurryPxPerFrame = 1.9f, PixelRefSlidePxPerFrame = 3.4f;
        /// <summary>Farther than this (px) from a cover / hold he slides in rather than runs.</summary>
        public const float PixelRefSlideFromPx = 44f;
        /// <summary>Walking round a wrestler in his way: the waypoint is this many px behind (or in front of) him.</summary>
        public const float PixelRefWayDepthPx = 22f;
        /// <summary>Arrived when within this many px of the target.</summary>
        public const float PixelRefArrivePx = 1.0f;

        // =====================================================================
        // GETTING OUT OF THE WAY
        // =====================================================================
        /// <summary>A body moving faster than this (px per frame), or in the air, is a threat.</summary>
        public const float PixelRefFastPxPerFrame = 1.6f;
        /// <summary>A threat this close (px across / in depth) makes him hop away.</summary>
        public const float PixelRefDodgeRadiusPx = 34f, PixelRefDodgeDepthPx = 30f;
        /// <summary>The hop: frames, px away across and in depth, arc height, and the cooldown before the next one.</summary>
        public const int PixelRefHopFrames = 14, PixelRefHopCooldownFrames = 30;
        public const float PixelRefHopDx = 18f, PixelRefHopDy = 14f;
        public const int PixelRefHopArcPx = 5;

        // =====================================================================
        // THE PIN COUNT
        // =====================================================================
        /// <summary>He kneels beside the pinned man's shoulders: this far (px) past the head, slightly behind him.</summary>
        public const float PixelRefCoverHeadPx = 16f, PixelRefCoverBeyondPx = 12f, PixelRefCoverBackPx = 5f;
        /// <summary>Checking a hold he is this far (px) toward the head of the man in it and this far behind the pair, a body width clear of the face, so he never covers it...</summary>
        public const float PixelRefCheckHeadPx = 56f, PixelRefCheckBackPx = 16f, PixelRefCheckRopesBackPx = 24f;
        /// <summary>...and he shuffles along with them, still down, at most this fast (px per frame).</summary>
        public const float PixelRefCheckShufflePx = 1.2f;
        /// <summary>Getting down once there (frames), then ready to count.</summary>
        public const int PixelRefDownFrames = 6;
        /// <summary>A slap: the hand goes up for this many frames, then hits the mat (the count lands) and stays down this long.</summary>
        public const int PixelRefSlapRaiseFrames = 12, PixelRefSlapHoldFrames = 7;
        /// <summary>The longest the count waits for him to get there (frames at 1x); then he is placed and counts.</summary>
        public const int PixelRefMaxApproachFrames = 34;
        /// <summary>A kick-out lands this many frames after the slap (a 1 or a 2).</summary>
        public const int PixelRefKickoutDelayFrames = 7;
        /// <summary>2.9: the shoulder comes up this many frames into the third slap (before the hand lands).</summary>
        public const int PixelRefCloseKickoutFrames = 10;
        /// <summary>The kick-out signal (two fingers, on his knees), then getting back up.</summary>
        public const int PixelRefSignalFrames = 42, PixelRefRiseFrames = 10;

        // =====================================================================
        // SUBMISSIONS, THE BELL, THE HAND RAISE, TAGS
        // =====================================================================
        /// <summary>Checking a hold: alternate asking poses every N frames; an arm check every M frames.</summary>
        public const int PixelRefCheckStepFrames = 18, PixelRefArmCheckEvery = 90, PixelRefArmCheckFrames = 20;
        /// <summary>A hold has to last this many frames before he goes over to check it.</summary>
        public const int PixelRefHoldCheckAfterFrames = 24;
        /// <summary>Calling for the bell: waving frames per image.</summary>
        public const int PixelRefBellStepFrames = 9;
        /// <summary>Raising the winner's hand: he stands this far (px) beside the winner.</summary>
        public const float PixelRefRaiseDx = 18f;
        /// <summary>Tag matches: he stands this far (px) into the ring from the tag spot, a hand out.</summary>
        public const float PixelRefTagStandPx = 34f;

        // =====================================================================
        // THE OUTSIDE COUNT
        // =====================================================================
        /// <summary>He leans on the front ropes here (feet line, screen y) to count the wrestlers on the floor.</summary>
        public const float PixelRefRopesY = 186f;
        /// <summary>Each new number: the counting hand (fingers) shows for this many frames, then he leans on the ropes.</summary>
        public const int PixelRefCountShowFrames = 40;

        // =====================================================================
        // DRAW ORDER AND CAMERA
        // =====================================================================
        /// <summary>Sorting base behind / in front of the wrestlers (in-ring wrestlers sort 100..200).</summary>
        public const int PixelRefOrderBehind = 60, PixelRefOrderFront = 300;
        /// <summary>While he counts the camera keeps him at least this many px inside the frame edges.</summary>
        public const float PixelRefFrameMarginX = 48f, PixelRefFrameMarginY = 50f;
    }
}
