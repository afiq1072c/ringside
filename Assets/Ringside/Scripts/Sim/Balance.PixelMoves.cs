// Balance.PixelMoves.cs: pixel presentation of facing (up/down/side), the rope layer (flex, part, rebound), ring
// exits/entries, the Irish whip, the turnbuckle, and the presentation-level move variants. Screen px of the 480x270
// home frame (y down); frames at 60 fps, scaled by match speed.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // FACING IN DEPTH (front / back views)
        // =====================================================================
        /// <summary>Moving (or looking) with |dy| > |dx| x this turns the body toward / away from the camera; |dx| > |dy| x this turns it back to profile.</summary>
        public const float PixelDepthFaceRatio = 1.2f;
        /// <summary>A target this many px or more away in depth (and mostly vertical) is faced with a front / back view.</summary>
        public const int PixelDepthFaceMinPx = 16;
        /// <summary>Frames per run-cycle frame (4-frame cycle).</summary>
        public const int PixelRunStepFrames = 4;

        // =====================================================================
        // RING EXITS AND ENTRIES (frames at 1x)
        // =====================================================================
        /// <summary>One quarter of the log roll toward the ropes (down, side, face down, side).</summary>
        public const int PixelRollStepFrames = 6;
        /// <summary>Rolling under the bottom rope (it lifts) onto the apron edge; rolling back in.</summary>
        public const int PixelRollUnderFrames = 12, PixelRollInFrames = 12;
        /// <summary>Sitting on the apron edge before dropping to the floor.</summary>
        public const int PixelApronSitFrames = 6;
        /// <summary>Up on one knee before getting to the feet.</summary>
        public const int PixelKneelFrames = 8;
        /// <summary>Stepping through the ropes (middle up, bottom down), and standing on the apron after it.</summary>
        public const int PixelRopeStepFrames = 16, PixelApronStandFrames = 6;
        /// <summary>Walking speed of scripted outside walks (px per frame at 1x).</summary>
        public const float PixelWalkPxPerFrame = 1.4f;
        /// <summary>Feet of a wrestler at the ring skirt stand this many px in front of it.</summary>
        public const int PixelSkirtGapPx = 4;
    }
}
