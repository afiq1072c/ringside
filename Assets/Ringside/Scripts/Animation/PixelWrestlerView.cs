using Ringside.Animation.Pixel;
using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>
    /// Fire Pro-style single-sprite wrestler: shows the sprite for one pose name (palette-swapped set from
    /// <see cref="PixelSprites"/>), facing left via flipX, body offsets in whole pixels, with a ground shadow
    /// that stays on the floor when the body is lifted. Driven by <see cref="PoseAnimator"/>.
    /// </summary>
    public sealed class PixelWrestlerView : MonoBehaviour
    {
        SpriteRenderer _body, _shadow;
        PixelSprites.WrestlerSet _set;
        public string CurrentSprite { get; private set; } = PoseNames.Idle;
        int _flashLeft, _sortingBase, _blood;
        /// <summary>The referee's set: sprite names are its own (not wrestler pose names to map).</summary>
        bool _rawNames;

        public static PixelWrestlerView Build(Transform parent, PixelLook look)
        {
            var go = new GameObject("PixelBody");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PixelWrestlerView>();
            v._set = PixelSprites.For(look);
            v._rawNames = look.Referee;
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(go.transform, false);
            v._shadow = sh.AddComponent<SpriteRenderer>();
            v._shadow.sprite = PixelSprites.Shadow;
            var body = new GameObject("Sprite");
            body.transform.SetParent(go.transform, false);
            v._body = body.AddComponent<SpriteRenderer>();
            v._body.sprite = v._set.Get(PoseNames.Idle);
            return v;
        }

        /// <summary>Change clothes: the same wrestler from another painted set, from the next frame shown.</summary>
        public void Wear(PixelLook look) => _set = PixelSprites.For(look);

        public int SortingBase => _sortingBase;

        public void SetSortingBase(int order)
        {
            _sortingBase = order;
            if (_body != null) _body.sortingOrder = order + 2;
            if (_shadow != null) _shadow.sortingOrder = -60; // every shadow under every body, above the mat
        }

        /// <summary>Blood on the face and chest (0 = none, up to PixelHardcorePainter.MaxBlood).</summary>
        public void SetBlood(int level) => _blood = level;

        /// <summary>White silhouette for a few animation frames (heavy hit).</summary>
        public void FlashWhite(int frames) => _flashLeft = Mathf.Max(_flashLeft, frames);

        /// <summary>Call once per animation frame the stage advanced (flash countdown).</summary>
        public void FrameTick() { if (_flashLeft > 0) _flashLeft--; }

        public void SetVisible(bool visible)
        {
            if (_body != null) _body.enabled = visible;
            if (_shadow != null && !visible) _shadow.enabled = false;
        }

        /// <summary>
        /// Show <paramref name="sprite"/> (a PixelPoseMap sprite name). The view's parent sits at the feet
        /// (already snapped); <paramref name="liftPx"/> raises the body only; <paramref name="shakePx"/> jitters it.
        /// </summary>
        public void Show(string sprite, int facing, int liftPx = 0, int shakePx = 0, bool shadow = true)
        {
            CurrentSprite = _rawNames ? (sprite ?? PoseNames.Idle) : PixelPoseMap.SpriteFor(sprite);
            _body.sprite = _flashLeft > 0 ? _set.Flash(CurrentSprite) : _blood > 0 ? _set.Bloody(CurrentSprite, _blood) : _set.Get(CurrentSprite);
            _body.flipX = facing < 0;
            float ppu = Balance.PixelPPU;
            _body.transform.localPosition = new Vector3(shakePx / ppu, liftPx / ppu, 0f);
            _shadow.enabled = shadow && _body.enabled;
        }
    }
}
