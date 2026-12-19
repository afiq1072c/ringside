// Balance.Pixel.cs: every number of the Fire Pro-style pixel match presentation (pixel-perfect
// camera, sprite cells, ring layout, motion scale, entrances). Part of Ringside.Core: never
// reference UnityEngine. Screen coordinates are pixels of the 480x270 reference frame, origin
// top-left, y DOWN (like the art). World = (px - 240) / 16, (135 - py) / 16.

namespace Ringside
{
    public static partial class Balance
    {
        // =====================================================================
        // PIXEL-PERFECT CAMERA
        // =====================================================================
        public const int PixelRefWidth = 480;
        public const int PixelRefHeight = 270;
        /// <summary>Pixels per world unit for every procedural sprite.</summary>
        public const int PixelPPU = 16;
        /// <summary>Max horizontal camera pan (px) following the action; the whole ring always stays in view.</summary>
        public const int PixelCameraPanMaxPx = 12;
        /// <summary>Camera shake: world amplitude (Shake*) x this = pixels, rounded, clamped to [1, PixelShakeMaxPx].</summary>
        public const float PixelShakePxPerUnit = 10f;
        public const int PixelShakeMaxPx = 4;
        /// <summary>Margin (px) the arena art extends past the reference frame on each side, for pan + shake.</summary>
        public const int PixelArenaMarginX = 24;
        public const int PixelArenaMarginY = 8;

        // =====================================================================
        // WRESTLER SPRITES (64x64 cells, feet on row PixelCellFootRow, ~43 px tall)
        // =====================================================================
        public const int PixelCell = 64;
        /// <summary>Row (from the top) of the lowest boot pixel; the sprite pivot sits just under it.</summary>
        public const int PixelCellFootRow = 59;
        public const int PixelWrestlerHeight = 43;
        /// <summary>Lunge / shake / knockback world scale for the small pixel wrestlers (rig units -> world).</summary>
        public const float PixelMotionScale = 0.62f;
        /// <summary>Knockback world distances (Balance.Knockback*) are multiplied by this in pixel mode.</summary>
        public const float PixelKnockbackScale = 0.7f;
        /// <summary>Defender hit-stop shake: rig-unit offset x this = pixels (0.06 -> 1 px, 0.18 -> 3 px).</summary>
        public const float PixelDefenderShakePxPerUnit = 16f;
        public const int PixelDefenderShakeMaxPx = 3;
        /// <summary>Frames per walk-cycle step (2-frame cycle).</summary>
        public const int PixelWalkStepFrames = 9;
        /// <summary>A slam victim is shown lifted this many px above the attacker's feet during grapple-hold.</summary>
        public const int PixelLiftHeightPx = 24;
        public const int PixelLiftForwardPx = 2;
        /// <summary>White silhouette flash on heavy hits (animation frames).</summary>
        public const int PixelWhiteFlashFrames = 2;
        /// <summary>Shade = color x this (plus a slight cool shift); light = lerp to white by PixelLightAmount.</summary>
        public const float PixelShadeFactor = 0.66f;
        public const float PixelLightAmount = 0.28f;

        // =====================================================================
        // RING LAYOUT (screen px of the 480x270 frame)
        // =====================================================================
        public const int PixelRingCenterX = 240;
        public const int PixelRingBackY = 104;
        public const int PixelRingFrontY = 194;
        public const int PixelRingBackHalf = 112;
        public const int PixelRingFrontHalf = 140;
        /// <summary>Height of the ring skirt below the mat edge (the ring is raised this much above the floor).</summary>
        public const int PixelRingSkirt = 24;
        public const int PixelPostHeight = 34;
        /// <summary>Rope heights above the mat at the posts.</summary>
        public static readonly int[] PixelRopeHeights = { 11, 20, 29 };
        /// <summary>Distance the posts sit inside the mat corners (the apron strip).</summary>
        public const int PixelApronInset = 6;
        /// <summary>Feet line of the wrestlers in the ring (screen y).</summary>
        public const int PixelFeetY = 156;
        /// <summary>Half width (world units) the legal wrestlers may use inside the ropes.</summary>
        public const float PixelRingHalfWidth = 6.3f;
        /// <summary>Distance between the two legal wrestlers' feet during an exchange (world units).</summary>
        public const float PixelExchangeSpacing = 1.625f;
        /// <summary>Tag partners wait on the apron this far from center (world units).</summary>
        public const float PixelApronX = 7.9f;

        // =====================================================================
        // ENTRANCES (frames at 1x, 60 fps; scaled by match speed; skippable)
        // =====================================================================
        /// <summary>Curtain (screen px): where the entrance starts, and the bottom of the ramp/aisle.</summary>
        public const int PixelCurtainX = 58, PixelCurtainY = 84;
        public const int PixelRampBottomX = 70, PixelRampBottomY = 176;
        /// <summary>Floor spot at ringside next to the left ring post (on the floor).</summary>
        public const int PixelRingsideX = 92, PixelRingsideY = 180;
        /// <summary>Apron spot (left side, mat level) and the first step inside the ropes.</summary>
        public const int PixelApronStepX = 114;
        public const int PixelInsideStepX = 134;
        /// <summary>Corner spots (screen x on the feet line) where each team poses after climbing in.</summary>
        public const int PixelCornerLeftX = 140, PixelCornerRightX = 340;
        public const int EntranceCurtainFrames = 66;
        /// <summary>Walking speed down the aisle and inside the ring (px per frame at 1x).</summary>
        public const float EntranceWalkPxPerFrame = 1.25f;
        public const float EntranceRingWalkPxPerFrame = 1.6f;
        public const int EntranceClimbFrames = 30;
        public const int EntranceCornerPoseFrames = 54;
        /// <summary>Tag partners follow this many frames behind and end on the apron.</summary>
        public const int EntrancePartnerLagFrames = 16;
        public const int EntranceGapFrames = 18;
        public const int EntranceBellFrames = 48;
        /// <summary>Crowd pop on the curtain = lerp(min, max, popularity/100).</summary>
        public const float EntrancePopMin = 0.3f;
        public const float EntrancePopMax = 1f;
        /// <summary>Crowd channel shown during entrances = lerp(min, max, popularity/100) (the sim has not started yet).</summary>
        public const float EntranceCrowdMin = 30f;
        public const float EntranceCrowdMax = 85f;
        public const float EntranceThemeVolume = 0.55f;
        public const float EntranceRoarVolume = 0.6f;
    }
}
