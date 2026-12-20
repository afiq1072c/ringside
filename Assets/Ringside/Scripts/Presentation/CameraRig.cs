using Ringside.Animation.Pixel;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ringside.Presentation
{
    /// <summary>
    /// Orthographic match camera. Box mode: follows the action, trauma shake, punch-zoom. Pixel mode
    /// (Fire Pro style): URP 2D PixelPerfectCamera showing a 384x216 window (Balance.PixelViewWidth/Height) of the 480x270 layout (assets PPU 16, upscale render texture,
    /// windowbox), a deadzone follow camera that frames both wrestlers (whole-pixel pans clamped to the
    /// arena), whole-pixel shake (1-4 px) and a short landing nudge; no zoom. Camera only (never bodies).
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
        public readonly PixelFollowCamera Follow = new PixelFollowCamera();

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
                if (_ppc == null) _ppc = gameObject.AddComponent<PixelPerfectCamera>();
                _ppc.assetsPPU = Balance.PixelPPU;
                _ppc.refResolutionX = Balance.PixelViewWidth;
                _ppc.refResolutionY = Balance.PixelViewHeight;
                _ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
                _ppc.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
                _ppc.enabled = true;
                _zoom = 0f;
                if (Cam != null) Cam.orthographicSize = Balance.PixelViewHeight / 2f / Balance.PixelPPU;
                Follow.SnapTo(Balance.PixelRingCenterX, Balance.PixelFeetY - Balance.PixelCameraFeetBias);
            }
            else
            {
                if (_ppc != null) _ppc.enabled = false;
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
            if (PixelMode) Follow.SnapTo(FocusPx?.x ?? Balance.PixelRingCenterX, FocusPx?.y ?? Balance.PixelFeetY - Balance.PixelCameraFeetBias);
        }

        void LateUpdate()
        {
            if (Cam == null) return;
            float dt = MatchTime.UnscaledDeltaTime;
            _shake *= Mathf.Exp(-Balance.ShakeDecayPerSecond * dt);
            if (_shake < 0.001f) _shake = 0f;

            if (PixelMode)
            {
                var focus = FocusPx ?? new Vector2(Balance.PixelRingCenterX, Balance.PixelFeetY - Balance.PixelCameraFeetBias);
                Follow.Update(focus.x, focus.y, dt);
                int amp = _shake > 0.004f ? Mathf.Clamp(Mathf.RoundToInt(_shake * Balance.PixelShakePxPerUnit), 1, Balance.PixelShakeMaxPx) : 0;
                int sx = amp > 0 ? Random.Range(-amp, amp + 1) : 0, sy = amp > 0 ? Random.Range(-amp, amp + 1) : 0;
                if (_nudgeFrames > 0) { sy += _nudgePx; _nudgeFrames--; }
                float ppu = Balance.PixelPPU;
                // Screen y grows down; world y grows up.
                transform.position = new Vector3((Follow.X + sx) / ppu, -(Follow.Y + sy) / ppu, -10f);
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
