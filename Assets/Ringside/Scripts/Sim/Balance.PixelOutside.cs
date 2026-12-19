// Balance.PixelOutside.cs: pixel presentation of the outside-the-ring action (roll-outs, dives, floor
// brawling, barricade whips, apron spots, sliding back in, the ref count overlay) and the lock-up.
// Screen px of the 480x270 home frame (y down); frames at 60 fps, scaled by match speed.
//
// Part of Ringside.Core (noEngineReferences = true): never reference UnityEngine.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // OUTSIDE: WHERE (screen px)
        // =====================================================================
        /// <summary>Feet line on the front apron (just outside the front ropes, mat level).</summary>
        public const int PixelApronFeetY = 196;
        /// <summary>A body on screen y below this is outside the front ropes: drawn in front of them.</summary>
        public const int PixelOutsideSortY = 190;
        /// <summary>Feet line of a wrestler smashed into the front barricade.</summary>
        public const int PixelBarricadeHitY = 242;
        /// <summary>Floor brawling range (screen x): wider than the screen so the follow camera pans.</summary>
        public const int PixelFloorMinX = 20, PixelFloorMaxX = 460;
        /// <summary>The roll-out lands this far (px) toward the camera side; the follower lands beside them.</summary>
        public const int PixelFloorSpacingPx = 22;
        /// <summary>The diver takes off from this feet line (inside the front ropes).</summary>
        public const int PixelDiveTakeoffY = 184;
        /// <summary>Peak height (px) of the plancha arc over the top rope; climb/slide hops.</summary>
        public const int PixelDiveArcPx = 30;
        public const int PixelHopArcPx = 8;
        /// <summary>A dive that misses: the target sidesteps this far (px).</summary>
        public const int PixelDiveDodgePx = 26;
        /// <summary>The barricade whip sends the victim this far (px) sideways on the way to the rail.</summary>
        public const int PixelBarricadeTravelPx = 14;
        /// <summary>Barricade wobble after an impact (frames, px).</summary>
        public const int PixelBarricadeShakeFrames = 14, PixelBarricadeShakePx = 2;

        // =====================================================================
        // OUTSIDE: HOW LONG (frames at 1x)
        // =====================================================================
        public const int PixelRollSlideFrames = 16;    // roll under the bottom rope onto the apron edge
        public const int PixelRollDropFrames = 10;     // drop off the apron to the floor
        public const int PixelRollRecoverFrames = 14;  // lie there, then get up
        public const int PixelClimbOutWalkFrames = 12; // follower walks to the ropes
        public const int PixelClimbOutHopFrames = 14;  // and hops down to the floor
        public const int PixelApronClimbFrames = 16;   // floor up onto the apron
        public const int PixelSlideInHopFrames = 10;   // floor -> apron edge
        public const int PixelSlideInFrames = 14;      // slide under the bottom rope
        public const int PixelSlideInGetUpFrames = 12;
        public const int PixelClimbInFrames = 14;      // apron -> through the ropes
        public const int PixelReturnLagFrames = 12;    // the second wrestler back in starts this much later
        public const int PixelRegroupFrames = 16;      // walk back to the floor line after a barricade spot
        /// <summary>Plancha: the run to the ropes and the take-off (the flight takes the rest of the hit frame).</summary>
        public const int PixelDiveRunFrames = 8, PixelDiveJumpFrames = 4;
        /// <summary>Barricade whip: the victim starts travelling this many frames before the hit frame.</summary>
        public const int PixelBarricadeTravelFrames = 6;

        // =====================================================================
        // REF COUNT OVERLAY (pixel font, top centre)
        // =====================================================================
        public const int PixelRefCountY = 34;
        public const int PixelRefCountScale = 2;
        /// <summary>The count turns hot (red) from this number.</summary>
        public const int PixelRefCountHotFrom = 7;
        /// <summary>The number pops up this many px for a couple of frames when it changes.</summary>
        public const int PixelRefCountBumpPx = 2, PixelRefCountBumpFrames = 4;

        // =====================================================================
        // LOCK-UP (collar-and-elbow): the approach before the Grapple move
        // =====================================================================
        /// <summary>Both back off a step, circling a few px in depth, then step in to the tie-up.</summary>
        public const int PixelCircleFrames = 18, PixelStepInFrames = 12;
        public const int PixelCircleBackPx = 8, PixelCircleDepthPx = 4;
        /// <summary>The tie-up gap between the two wrestlers' feet (px).</summary>
        public const int PixelLockupDx = 15;
        /// <summary>The loser of the lock-up is shoved away this far (world units) when it breaks.</summary>
        public const float PixelLockupShove = 0.5f;
    }
}
