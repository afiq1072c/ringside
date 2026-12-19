using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// Fire Pro-style follow camera, pure C#: keeps the focus point (midpoint of the two wrestlers, or the
    /// entrance walker) inside a deadzone around the screen center, easing toward it, clamped so the view
    /// never leaves the arena art, and reported in WHOLE pixels (offset of the view from the home frame).
    /// </summary>
    public sealed class PixelFollowCamera
    {
        float _x, _y;
        /// <summary>Max |offset| (px) the view may pan from the home frame (the arena margins).</summary>
        public int MaxX = Balance.PixelArenaMarginX, MaxY = Balance.PixelArenaMarginY;
        public int DeadzoneX = Balance.PixelCameraDeadzoneX, DeadzoneY = Balance.PixelCameraDeadzoneY;
        public float FollowPerSecond = Balance.PixelCameraFollowPerSecond;

        public int X => (int)Math.Round(_x);
        public int Y => (int)Math.Round(_y);

        /// <summary>Jump straight to frame <paramref name="focusX"/>, <paramref name="focusY"/> (screen px of the home frame).</summary>
        public void SnapTo(float focusX, float focusY)
        {
            _x = Clamp(focusX - Balance.PixelRefWidth / 2f, MaxX);
            _y = Clamp(focusY - Balance.PixelRefHeight / 2f, MaxY);
        }

        /// <summary>Advance by <paramref name="dt"/> seconds toward the focus point (screen px of the home frame).</summary>
        public void Update(float focusX, float focusY, float dt)
        {
            float cx = _x + Balance.PixelRefWidth / 2f, cy = _y + Balance.PixelRefHeight / 2f;
            float wantX = _x, wantY = _y;
            if (focusX > cx + DeadzoneX) wantX = _x + (focusX - (cx + DeadzoneX));
            else if (focusX < cx - DeadzoneX) wantX = _x + (focusX - (cx - DeadzoneX));
            if (focusY > cy + DeadzoneY) wantY = _y + (focusY - (cy + DeadzoneY));
            else if (focusY < cy - DeadzoneY) wantY = _y + (focusY - (cy - DeadzoneY));
            float k = 1f - (float)Math.Exp(-FollowPerSecond * Math.Max(0f, dt));
            _x = Clamp(_x + (wantX - _x) * k, MaxX);
            _y = Clamp(_y + (wantY - _y) * k, MaxY);
        }

        static float Clamp(float v, int max) => Math.Max(-max, Math.Min(max, v));
    }
}
