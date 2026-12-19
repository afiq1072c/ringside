using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// Geometry of the pixel match screen (480x270 reference, screen px, y DOWN) and the screen/world
    /// conversion (PPU 16, camera centered on world 0,0). All numbers come from Balance.Pixel.
    /// </summary>
    public static class PixelLayout
    {
        public static int W => Balance.PixelRefWidth;
        public static int H => Balance.PixelRefHeight;
        public static int Ppu => Balance.PixelPPU;

        /// <summary>World x of a screen px column (camera centered).</summary>
        public static float WorldX(float sx) => (sx - W / 2f) / Ppu;
        public static float WorldY(float sy) => (H / 2f - sy) / Ppu;
        public static float ScreenX(float wx) => wx * Ppu + W / 2f;
        public static float ScreenY(float wy) => H / 2f - wy * Ppu;

        /// <summary>Round a world coordinate to the 1/16 pixel grid.</summary>
        public static float Snap(float world) => (float)Math.Round(world * Ppu) / Ppu;

        /// <summary>Half width of the mat at screen row <paramref name="sy"/> (linear between back and front edge).</summary>
        public static float MatHalfAt(float sy)
        {
            float t = (sy - Balance.PixelRingBackY) / (float)(Balance.PixelRingFrontY - Balance.PixelRingBackY);
            return Balance.PixelRingBackHalf + (Balance.PixelRingFrontHalf - Balance.PixelRingBackHalf) * t;
        }

        /// <summary>World y of the in-ring feet line.</summary>
        public static float FeetWorldY => WorldY(Balance.PixelFeetY);

        // Ring corners (mat), screen px.
        public static float MatBackLeft => Balance.PixelRingCenterX - Balance.PixelRingBackHalf;
        public static float MatBackRight => Balance.PixelRingCenterX + Balance.PixelRingBackHalf;
        public static float MatFrontLeft => Balance.PixelRingCenterX - Balance.PixelRingFrontHalf;
        public static float MatFrontRight => Balance.PixelRingCenterX + Balance.PixelRingFrontHalf;

        /// <summary>Post base positions (screen px) inset from the mat corners: 0 back-left, 1 back-right, 2 front-left, 3 front-right.</summary>
        public static void PostBase(int corner, out int x, out int y)
        {
            int ins = Balance.PixelApronInset;
            bool back = corner < 2, left = corner % 2 == 0;
            y = back ? Balance.PixelRingBackY + ins / 2 : Balance.PixelRingFrontY - ins / 2;
            float half = MatHalfAt(y) - ins;
            x = (int)Math.Round(Balance.PixelRingCenterX + (left ? -half : half));
        }
    }
}
