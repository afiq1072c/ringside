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
        /// <summary>Max |offset| (px) the view centre may pan from the home frame's centre (the arena margins plus the
        /// slack of the zoomed-in view, Balance.PixelViewWidth/Height, so the view never leaves the arena art).</summary>
        public float MaxX = Balance.PixelViewPanX, MaxY = Balance.PixelViewPanY;
        public int DeadzoneX = Balance.PixelCameraDeadzoneX, DeadzoneY = Balance.PixelCameraDeadzoneY;
        public float FollowPerSecond = Balance.PixelCameraFollowPerSecond;

        /// <summary>Offset of the view centre from the home frame's centre (240, 135), whole px.</summary>
        public int X => (int)Math.Round(_x);
        public int Y => (int)Math.Round(_y);
        /// <summary>The same before rounding.</summary>
        public float XExact => _x;
        public float YExact => _y;
        /// <summary>Left / top edge of the shown view (Balance.PixelViewWidth x PixelViewHeight) in home-frame px.</summary>
        public int ViewLeft => X + (Balance.PixelRefWidth - Balance.PixelViewWidth) / 2;
        public int ViewTop => Y + (Balance.PixelRefHeight - Balance.PixelViewHeight) / 2;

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

        static float Clamp(float v, float max) => Math.Max(-max, Math.Min(max, v));
    }
}
