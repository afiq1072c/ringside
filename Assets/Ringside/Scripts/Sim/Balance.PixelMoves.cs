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
    }
}
