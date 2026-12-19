using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>What the match director needs from an arena (box-primitive ArenaView or PixelArenaView).</summary>
    public interface IArenaView
    {
        Color SkyColor { get; }
        /// <summary>0..100 from the crowd channel.</summary>
        void SetIntensity(float crowd);
        /// <summary>A big moment: the crowd jumps.</summary>
        void Pop(float strength = 1f);
    }

    /// <summary>
    /// Fire Pro-style pixel arena: procedural layers from <see cref="PixelArenaPainter"/> as point-filtered
    /// sprites at PPU 16 (background, 2-frame crowd, ring back, ring front, light overlay, tier-3 titantron),
    /// world-aligned so texels sit on the 1/16 grid. Crowd frames swap faster as the crowd channel rises.
    /// Sorting: background -1000, crowd -900, titantron -950, ring back -500, (shadows -60, wrestlers 0..400),
    /// ring front 500, lights 800; a wrestler on the floor in front of the ring sorts above the ring front.
    /// </summary>
    public sealed class PixelArenaView : MonoBehaviour, IArenaView
    {
        public const int BackgroundOrder = -1000, TitantronOrder = -950, CrowdOrder = -900, RingBackOrder = -500, RingFrontOrder = 500, LightsOrder = 800;
        /// <summary>Front guard rail: above wrestlers on the floor (700+), below the lights.</summary>
        public const int BarricadeOrder = 780;

        public int Tier { get; private set; }
        public Color SkyColor { get; private set; }
        /// <summary>Arena bounds in world units (for the follow camera clamp).</summary>
        public Rect WorldBounds { get; private set; }

        SpriteRenderer _crowd, _titantron, _barricade;
        int _barricadeShake;
        Sprite[] _crowdFrames;
        float _intensity, _pop, _crowdClock;
        int _crowdIndex;

        static readonly Dictionary<long, PixelArenaLayers> _cache = new Dictionary<long, PixelArenaLayers>();

        public static PixelArenaView Build(Transform parent, int tier, int seed)
        {
            var go = new GameObject("PixelArena T" + tier);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<PixelArenaView>();
            a.Construct(Mathf.Clamp(tier, 0, 3), seed);
            return a;
        }

        void Construct(int tier, int seed)
        {
            Tier = tier;
            long key = tier * 1000003L + (seed & 0xFFFF);
            if (!_cache.TryGetValue(key, out var L))
            {
                if (_cache.Count > 8) _cache.Clear();
                _cache[key] = L = PixelArenaPainter.Paint(tier, seed & 0xFFFF);
            }
            SkyColor = new Color32(L.Sky.R, L.Sky.G, L.Sky.B, 255);
            // The canvas top-left is screen px (-MarginX, -MarginY); screen (240,135) is world (0,0).
            var pivot = new Vector2((Balance.PixelArenaMarginX + Balance.PixelRefWidth / 2f) / L.Width,
                                    1f - (Balance.PixelArenaMarginY + Balance.PixelRefHeight / 2f) / L.Height);
            Layer("Background", L.Background, pivot, BackgroundOrder);
            _crowdFrames = new Sprite[L.Crowd.Length];
            for (int i = 0; i < L.Crowd.Length; i++) _crowdFrames[i] = PixelSprites.ToSprite(L.Crowd[i], "crowd" + i, pivot);
            _crowd = Layer("Crowd", null, pivot, CrowdOrder);
            _crowd.sprite = _crowdFrames[0];
            if (L.Titantron != null) _titantron = Layer("Titantron", L.Titantron, pivot, TitantronOrder);
            Layer("RingBack", L.RingBack, pivot, RingBackOrder);
            Layer("RingFront", L.RingFront, pivot, RingFrontOrder);
            Layer("Lights", L.Lights, pivot, LightsOrder);
            if (L.Barricade != null) _barricade = Layer("Barricade", L.Barricade, pivot, BarricadeOrder);
            float ppu = Balance.PixelPPU;
            WorldBounds = new Rect(-(Balance.PixelRefWidth / 2f + Balance.PixelArenaMarginX) / ppu, -(Balance.PixelRefHeight / 2f + Balance.PixelArenaMarginY) / ppu,
                                   L.Width / ppu, L.Height / ppu);
            SetTitantron(new Color(0.6f, 0.1f, 0.12f));
        }

        SpriteRenderer Layer(string name, PixelCanvas c, Vector2 pivot, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (c != null) sr.sprite = PixelSprites.ToSprite(c, name, pivot);
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Big arena: show the entering wrestler's colours on the titantron.</summary>
        public void SetTitantron(Color c) { if (_titantron != null) _titantron.color = c; }

        public void SetIntensity(float crowd) => _intensity = Mathf.Clamp(crowd, 0f, 100f) / 100f;

        public void Pop(float strength = 1f) => _pop = Mathf.Max(_pop, strength);

        /// <summary>Someone was whipped into the guard rail: it wobbles a couple of whole pixels.</summary>
        public void ShakeBarricade() => _barricadeShake = Balance.PixelBarricadeShakeFrames;

        /// <summary>One animation frame (only frames the stage advanced).</summary>
        public void FrameTick()
        {
            if (_barricade == null) return;
            int px = 0;
            if (_barricadeShake > 0)
            {
                _barricadeShake--;
                int amp = _barricadeShake > Balance.PixelBarricadeShakeFrames / 2 ? Balance.PixelBarricadeShakePx : 1;
                px = _barricadeShake == 0 ? 0 : ((_barricadeShake / 2) % 2 == 0 ? amp : -amp);
            }
            _barricade.transform.localPosition = new Vector3(0f, px / (float)Balance.PixelPPU, 0f);
        }

        void Update()
        {
            float dt = MatchTime.DeltaTime;
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 0.8f);
            // Crowd frame swaps per second: a slow sway when quiet, a frenzy on a pop.
            float rate = Mathf.Lerp(Balance.CrowdBobMinHz, Balance.CrowdBobMaxHz, Mathf.Clamp01(_intensity + _pop)) * 2f;
            _crowdClock += dt * rate;
            if (_crowdClock >= 1f)
            {
                _crowdClock -= Mathf.Floor(_crowdClock);
                _crowdIndex = (_crowdIndex + 1) % _crowdFrames.Length;
                _crowd.sprite = _crowdFrames[_crowdIndex];
            }
        }
    }
}
