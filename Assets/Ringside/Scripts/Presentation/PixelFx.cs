using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>Tiny frame-by-frame pixel effects (hit sparks, dust, sweat, pyro) on whole pixels, advanced on animation frames.</summary>
    public sealed class PixelFx : MonoBehaviour
    {
        sealed class Live { public SpriteRenderer Sr; public Sprite[] Frames; public int Hold, Age; }

        static readonly Dictionary<PixelFxKind, Sprite[]> _frames = new Dictionary<PixelFxKind, Sprite[]>();
        readonly List<Live> _live = new List<Live>();
        readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        const int Order = 790; // above wrestlers on the floor (700+) and the barricade

        static Sprite[] FramesFor(PixelFxKind k)
        {
            if (_frames.TryGetValue(k, out var f) && f[0] != null) return f;
            using var timed = Hitch.Time("effect " + k);
            var canv = PixelFxPainter.Frames(k);
            f = new Sprite[canv.Length];
            for (int i = 0; i < canv.Length; i++) f[i] = PixelSprites.ToSprite(canv[i], k + "" + i, new Vector2(0.5f, 0.5f));
            _frames[k] = f;
            return f;
        }

        /// <summary>Spawn at a world position (snapped to the pixel grid). Dust sits on the floor (y = feet).</summary>
        public void Spawn(PixelFxKind kind, Vector3 world, bool flip = false)
        {
            var sr = _pool.Count > 0 ? _pool.Pop() : new GameObject("pfx").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.gameObject.SetActive(true);
            sr.transform.position = new Vector3(PixelLayout.Snap(world.x), PixelLayout.Snap(world.y), 0f);
            sr.flipX = flip;
            sr.sortingOrder = Order;
            var fr = FramesFor(kind);
            sr.sprite = fr[0];
            _live.Add(new Live { Sr = sr, Frames = fr, Hold = PixelFxPainter.HoldFrames(kind) });
        }

        /// <summary>One animation frame (call on frames the stage advanced, so hit-stop freezes the spark too).</summary>
        public void FrameTick()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var l = _live[i];
                l.Age++;
                int idx = l.Age / Mathf.Max(1, l.Hold);
                if (idx >= l.Frames.Length)
                {
                    l.Sr.gameObject.SetActive(false);
                    _pool.Push(l.Sr);
                    _live.RemoveAt(i);
                    continue;
                }
                l.Sr.sprite = l.Frames[idx];
            }
        }
    }
}
