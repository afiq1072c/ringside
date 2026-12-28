using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>How close the match camera is. Tight is kept for the counts and the finish of the story's last fight.</summary>
    public enum FightShot { Wide, Medium, Close, Tight }

    /// <summary>
    /// The match camera, pure C#. The arena is drawn with a whole number of screen pixels per art pixel
    /// (<see cref="Scale"/>), so it stays sharp at every distance, and it always fills the window: a wider window simply shows
    /// more of the arena. Wide shows the whole ring; Medium (where most of a fight is seen) and Close push in through the whole scales between, one short step
    /// at a time, but never so far that one of the wrestlers would leave the picture. Panning is on whole screen pixels and
    /// stops at the edge of the arena art.
    /// </summary>
    public sealed class FightCamera
    {
        readonly PixelFollowCamera _follow = new PixelFollowCamera();
        int _w = Balance.PixelViewWidth * 6, _h = Balance.PixelViewHeight * 6;
        float _step, _settle;

        /// <summary>The shot asked for; the camera travels there.</summary>
        public FightShot Shot;
        /// <summary>Screen pixels per art pixel now.</summary>
        public int Scale { get; private set; } = 6;
        /// <summary>Size of the arena shown (art px; can end in half a pixel when the window does not divide evenly).</summary>
        public float ViewWidth => _w / (float)Scale;
        public float ViewHeight => _h / (float)Scale;
        /// <summary>Offset of the view centre from the home frame's centre (art px, on whole screen pixels).</summary>
        public float X => OnScreenPixel(_follow.XExact);
        public float Y => OnScreenPixel(_follow.YExact);

        float OnScreenPixel(float v) => (float)Math.Round(v * Scale) / Scale;

        /// <summary>Whole screen pixels per art pixel for a shot in a window of this size.</summary>
        public static int ScaleFor(FightShot shot, int screenW, int screenH)
        {
            int wide = Math.Max(1, (int)Math.Round(screenH / (double)Balance.PixelViewHeight));
            wide = Math.Min(wide, Math.Max(1, screenW / Balance.FightCameraMinWidth)); // the whole ring fits
            wide = Math.Max(wide, MinScale(screenW, screenH));
            if (shot == FightShot.Wide) return wide;
            int medium = Math.Max(wide + 1, (int)Math.Round(wide * Balance.FightCameraMedium));
            if (shot == FightShot.Medium) return medium;
            int close = Math.Max(medium + 1, (int)Math.Round(wide * Balance.FightCameraClose));
            return shot == FightShot.Close ? close : Math.Max(close + 1, (int)Math.Round(wide * Balance.FightCameraTight));
        }

        /// <summary>The smallest scale at which the arena art still covers the window.</summary>
        static int MinScale(int screenW, int screenH)
        {
            int artW = Balance.PixelRefWidth + 2 * Balance.PixelArenaMarginX, artH = Balance.PixelRefHeight + 2 * Balance.PixelArenaMarginY;
            return Math.Max(1, Math.Max((screenW + artW - 1) / artW, (screenH + artH - 1) / artH));
        }

        /// <summary>Cut to a shot and a focus point (screen px of the home frame).</summary>
        public void SnapTo(FightShot shot, float focusX, float focusY, int screenW, int screenH)
        {
            Shot = shot; _w = Math.Max(1, screenW); _h = Math.Max(1, screenH); _step = _settle = 0f;
            Scale = ScaleFor(shot, _w, _h);
            Limits();
            _follow.SnapTo(focusX, focusY);
        }

        /// <summary>
        /// One frame. <paramref name="focusX"/>, <paramref name="focusY"/>: the point to frame; <paramref name="spanX"/>,
        /// <paramref name="spanY"/>: how far apart the bodies that must stay in the picture are (all in px of the home frame).
        /// </summary>
        public void Update(float focusX, float focusY, float spanX, float spanY, float dt, int screenW, int screenH)
        {
            if (screenW != _w || screenH != _h) { _w = Math.Max(1, screenW); _h = Math.Max(1, screenH); Scale = ScaleFor(Shot, _w, _h); }
            int wide = ScaleFor(FightShot.Wide, _w, _h), want = ScaleFor(Shot, _w, _h);
            while (want > wide && (_w / (float)want < spanX + 2 * Balance.FightCameraRoomX || _h / (float)want < spanY + 2 * Balance.FightCameraRoomY)) { want--; _settle = Balance.FightCameraSettleSeconds; }
            // They ran apart and the view opened up for them: it closes in again only once they have stayed together a moment.
            _settle -= dt;
            if (_settle > 0f && want > Scale) want = Scale;
            _step -= dt;
            if (Scale != want && _step <= 0f)
            {
                Scale += Math.Sign(want - Scale);
                _step = Balance.FightCameraStepSeconds * StepFactor(wide);
            }
            Limits();
            _follow.Update(focusX, focusY, dt);
        }

        /// <summary>Big windows have more scales between two shots: shorter steps, the same length of push.</summary>
        static float StepFactor(int wide) => 6f / Math.Max(1, wide);

        void Limits()
        {
            _follow.MaxX = Math.Max(0f, Balance.PixelArenaMarginX + (Balance.PixelRefWidth - ViewWidth) / 2f);
            _follow.MaxY = Math.Max(0f, Balance.PixelArenaMarginY + (Balance.PixelRefHeight - ViewHeight) / 2f);
            bool wide = Scale <= ScaleFor(FightShot.Wide, _w, _h);
            _follow.DeadzoneX = wide ? Balance.PixelCameraDeadzoneX : Balance.FightCameraCloseDeadzone;
            _follow.DeadzoneY = wide ? Balance.PixelCameraDeadzoneY : Balance.FightCameraCloseDeadzone;
        }
    }
}
