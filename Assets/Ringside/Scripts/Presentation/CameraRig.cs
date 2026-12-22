using Ringside.Animation.Pixel;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ringside.Presentation
{
    /// <summary>
    /// Orthographic match camera. Box mode: follows the action, trauma shake, punch-zoom. Pixel mode (Fire Pro style):
    /// <see cref="FightCamera"/> picks a whole number of screen pixels per art pixel, fills any window shape with arena (no
    /// black bars), frames both wrestlers and pushes in for the moments that matter; this puts the Unity camera there. Shake
    /// is one art pixel at the most, with a short landing nudge. Camera only (never bodies).
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public float TargetX;
        public float CenterY = Balance.RingFloorY + Balance.CameraYOffset;
        public float BaseSize = Balance.CameraOrthoSize;

        /// <summary>Pixel mode: the point to frame, in screen px of the home frame (null = ring center).</summary>
        public Vector2? FocusPx;
        public bool PixelMode { get; private set; }
        /// <summary>Distance between the bodies that must stay in the picture (px), set with <see cref="FocusPx"/>.</summary>
        public Vector2 SpanPx;
        public readonly FightCamera View = new FightCamera();
        /// <summary>How close to be: the camera travels there.</summary>
        public FightShot Shot { get => View.Shot; set => View.Shot = value; }

        float _followX, _shake, _zoom, _zoomPeak, _seed;
        int _nudgePx, _nudgeFrames;
        PixelPerfectCamera _ppc;

        public static CameraRig Ensure()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null && Object.FindAnyObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
            var rig = cam.GetComponent<CameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<CameraRig>();
            rig.Cam = cam;
            cam.orthographic = true;
            if (!rig.PixelMode) cam.orthographicSize = Balance.CameraOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            return rig;
        }

        void Awake() { Cam = GetComponent<Camera>(); _seed = Random.value * 100f; }

        /// <summary>Switch the pixel-perfect 480x270 match view on (match) or off (manager screens, box rig).</summary>
        public void SetPixelMode(bool on)
        {
            PixelMode = on;
            if (on)
            {
                if (_ppc == null) _ppc = GetComponent<PixelPerfectCamera>();
                if (_ppc != null) _ppc.enabled = false; // it scales in fixed steps and leaves bars: FightCamera does this job
                _zoom = 0f;
                if (Cam != null) Cam.rect = new Rect(0f, 0f, 1f, 1f);
                Snap();
            }
            else
            {
                if (Cam != null) Cam.orthographicSize = Balance.CameraOrthoSize;
            }
        }

        public void SetBackground(Color c) { if (Cam != null) Cam.backgroundColor = c; }

        /// <summary>Add shake (world units of amplitude). Stacks by max. Pixel mode: whole pixels, 1-4 px.</summary>
        public void Shake(float amplitude) { _shake = Mathf.Max(_shake, amplitude); }

        /// <summary>Punch-zoom: fraction of the ortho size to remove, eased back. Ignored in pixel mode (no sub-pixel scaling).</summary>
        public void PunchZoom(float fraction)
        {
            if (PixelMode) return;
            _zoom = Mathf.Max(_zoom, fraction);
            _zoomPeak = Mathf.Max(_zoom, 0.0001f);
        }

        /// <summary>Pixel mode: drop the view by <paramref name="px"/> for a couple of frames (a body landing).</summary>
        public void Nudge(int px, int frames = 2) { _nudgePx = px; _nudgeFrames = frames; }

        public void SnapTo(float x)
        {
            TargetX = x; _followX = x;
            if (PixelMode) Snap();
        }

        Vector2 Focus => FocusPx ?? new Vector2(Balance.PixelRingCenterX, Balance.PixelFeetY - Balance.PixelCameraFeetBias);

        void Snap()
        {
            if (Cam == null) return;
            var f = Focus;
            View.SnapTo(FightShot.Wide, f.x, f.y, Cam.pixelWidth, Cam.pixelHeight);
        }

        void LateUpdate()
        {
            if (Cam == null) return;
            float dt = MatchTime.UnscaledDeltaTime;
            _shake *= Mathf.Exp(-Balance.ShakeDecayPerSecond * dt);
            if (_shake < 0.001f) _shake = 0f;

            if (PixelMode)
            {
                var focus = Focus;
                int w = Cam.pixelWidth, h = Cam.pixelHeight;
                View.Update(focus.x, focus.y, SpanPx.x, SpanPx.y, dt, w, h);
                int amp = _shake > 0.004f ? Mathf.Clamp(Mathf.RoundToInt(_shake * Balance.PixelShakePxPerUnit), 1, Balance.PixelShakeMaxPx) : 0;
                int sx = amp > 0 ? Random.Range(-amp, amp + 1) : 0, sy = amp > 0 ? Random.Range(-amp, amp + 1) : 0;
                if (_nudgeFrames > 0) { sy += _nudgePx; _nudgeFrames--; }
                float ppu = Balance.PixelPPU;
                Cam.orthographicSize = h / (2f * View.Scale * ppu);
                // An odd window size puts the centre in the middle of a screen pixel: half a pixel back onto the grid.
                float ox = (w & 1) == 1 ? 0.5f / View.Scale : 0f, oy = (h & 1) == 1 ? 0.5f / View.Scale : 0f;
                // Screen y grows down; world y grows up.
                transform.position = new Vector3((View.X + sx + ox) / ppu, -(View.Y + sy + oy) / ppu, -10f);
                return;
            }

            _followX = Mathf.Lerp(_followX, TargetX, 1f - Mathf.Exp(-Balance.CameraFollowLerpPerSecond * dt));
            _zoom = Mathf.MoveTowards(_zoom, 0f, dt / Balance.PunchZoomReturnSeconds * _zoomPeak);
            float t = Time.unscaledTime * Balance.ShakeFrequency;
            float shx = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f * _shake;
            float shy = (Mathf.PerlinNoise(_seed + 17f, t) - 0.5f) * 2f * _shake;
            Cam.orthographicSize = BaseSize * (1f - _zoom);
            transform.position = new Vector3(_followX + shx, CenterY + shy - _zoom * BaseSize * 0.3f, -10f);
        }
    }
}
