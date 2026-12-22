using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// The referee's outside count as a pixel-font overlay ("3!", "8!") at the top centre of the 480x270
    /// frame. It is a world sprite that rides the camera in whole pixels, so it stays crisp under the
    /// PixelPerfectCamera. White while the count is low, red from Balance.PixelRefCountHotFrom; each new
    /// number pops up a couple of pixels. Drama only: the count never ends a match.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after CameraRig.LateUpdate
    public sealed class PixelRefCount : MonoBehaviour
    {
        public const int Order = 900;

        SpriteRenderer _sr;
        Transform _cam;
        CameraRig _rig;
        int _count, _bumpFrames;
        float _hideTimer;
        readonly Dictionary<int, Sprite> _sprites = new Dictionary<int, Sprite>();

        public int Count => _count;

        public static PixelRefCount Build(Transform parent, Transform camera)
        {
            var go = new GameObject("RefCount");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<PixelRefCount>();
            r._cam = camera;
            r._rig = camera != null ? camera.GetComponent<CameraRig>() : null;
            r._sr = go.AddComponent<SpriteRenderer>();
            r._sr.sortingOrder = Order;
            r._sr.enabled = false;
            return r;
        }

        /// <summary>Show the count (1..9); 0 hides it after a short beat.</summary>
        public void Show(int count)
        {
            if (count <= 0) { if (_count > 0) _hideTimer = 0.5f; _count = 0; return; }
            if (count != _count) _bumpFrames = Balance.PixelRefCountBumpFrames;
            _count = count;
            _hideTimer = 0f;
            _sr.sprite = SpriteFor(count);
            _sr.enabled = true;
        }

        public void Hide() { _count = 0; _hideTimer = 0f; if (_sr != null) _sr.enabled = false; }

        /// <summary>One animation frame (only frames the stage advanced).</summary>
        public void FrameTick() { if (_bumpFrames > 0) _bumpFrames--; }

        Sprite SpriteFor(int n)
        {
            if (_sprites.TryGetValue(n, out var s)) return s;
            bool hot = n >= Balance.PixelRefCountHotFrom;
            var fill = hot ? Rgba.Hex(0xF04438) : Rgba.Hex(0xF4F4F8);
            var c = PixelGlyphs.Paint(n + "!", Balance.PixelRefCountScale, fill, Rgba.Hex(0x140E1C));
            // Pivot on a whole texel (top centre) so the sprite lands on the pixel grid.
            var pivot = new Vector2(Mathf.Floor(c.Width / 2f) / c.Width, 1f);
            s = PixelSprites.ToSprite(c, "refcount" + n, pivot);
            _sprites[n] = s;
            return s;
        }

        void OnDestroy()
        {
            foreach (var s in _sprites.Values) PixelSprites.Destroy(s);
            _sprites.Clear();
        }

        void LateUpdate()
        {
            if (_hideTimer > 0f)
            {
                _hideTimer -= MatchTime.DeltaTime;
                if (_hideTimer <= 0f && _count == 0) _sr.enabled = false;
            }
            if (_cam == null || !_sr.enabled) return;
            float ppu = Balance.PixelPPU;
            int y = Balance.PixelRefCountY - (_bumpFrames > 0 ? Balance.PixelRefCountBumpPx : 0);
            var p = _cam.position;
            // Offset from the top of the picture, on whole screen pixels like the camera.
            float half = _rig != null ? Mathf.Floor(_rig.View.ViewHeight * _rig.View.Scale / 2f) / _rig.View.Scale : Balance.PixelViewHeight / 2f;
            transform.position = new Vector3(p.x, p.y + (half - y) / ppu, 0f);
        }
    }
}
