// Balance.PixelMotion.cs: the 3D-rendered (Blender pipeline) wrestler frames mixed into the pixel sprites.
namespace Ringside
{
    public static partial class Balance
    {
        /// <summary>
        /// Use the baked Blender frames (Resources/Ringside/PixelSprites) for walks, strikes, kicks, get-ups, bumps
        /// and locked grapples. Off, or when the assets are missing: the procedural painter draws everything.
        /// </summary>
        public const bool PixelUseBlenderMotion = true;
    }
}
