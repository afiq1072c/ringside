using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>Orthographic match camera: follows the action, trauma shake, punch-zoom. Camera only (never bodies).</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public float TargetX;
        public float CenterY = Balance.RingFloorY + Balance.CameraYOffset;
        public float BaseSize = Balance.CameraOrthoSize;

        float _followX, _shake, _zoom, _zoomPeak, _seed;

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
            cam.orthographicSize = Balance.CameraOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            return rig;
        }

        void Awake() { Cam = GetComponent<Camera>(); _seed = Random.value * 100f; }

        public void SetBackground(Color c) { if (Cam != null) Cam.backgroundColor = c; }

        /// <summary>Add shake (world units of amplitude). Stacks by max.</summary>
        public void Shake(float amplitude) { _shake = Mathf.Max(_shake, amplitude); }

        /// <summary>Punch-zoom: fraction of the ortho size to remove, eased back.</summary>
        public void PunchZoom(float fraction)
        {
            _zoom = Mathf.Max(_zoom, fraction);
            _zoomPeak = Mathf.Max(_zoom, 0.0001f);
        }

        public void SnapTo(float x) { TargetX = x; _followX = x; }

        void LateUpdate()
        {
            if (Cam == null) return;
            float dt = Time.unscaledDeltaTime;
            _followX = Mathf.Lerp(_followX, TargetX, 1f - Mathf.Exp(-Balance.CameraFollowLerpPerSecond * dt));
            _shake *= Mathf.Exp(-Balance.ShakeDecayPerSecond * dt);
            if (_shake < 0.001f) _shake = 0f;
            _zoom = Mathf.MoveTowards(_zoom, 0f, dt / Balance.PunchZoomReturnSeconds * _zoomPeak);

            float t = Time.unscaledTime * Balance.ShakeFrequency;
            float sx = (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f * _shake;
            float sy = (Mathf.PerlinNoise(_seed + 17f, t) - 0.5f) * 2f * _shake;
            Cam.orthographicSize = BaseSize * (1f - _zoom);
            transform.position = new Vector3(_followX + sx, CenterY + sy - _zoom * BaseSize * 0.3f, -10f);
        }
    }
}
