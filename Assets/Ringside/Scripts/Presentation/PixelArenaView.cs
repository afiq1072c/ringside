using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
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
        /// <summary>Hands up for a while (a near-fall count). Optional: arenas without a reacting crowd ignore it.</summary>
        void HandsUp(float seconds) { }
        /// <summary>On their feet for a while (finisher, hot tag, the finish, a new champion). Optional.</summary>
        void Ovation(float seconds) { }
        /// <summary>The near-fall is over: hands down. Optional.</summary>
        void SettleCrowd() { }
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
        PixelArenaLayers _layers;
        Texture2D _ropesBackTex, _ropesFrontTex;
        readonly System.Text.StringBuilder _ropeKey = new System.Text.StringBuilder();
        string _ropeShown = "";
        int _barricadeShake;
        Sprite[] _crowdFrames;
        float _intensity, _pop, _crowdClock;
        int _crowdToggle;
        /// <summary>How bright the hall is (1 = as painted), where it is going, and the phones held up while it is dark.</summary>
        float _house = 1f, _houseWant = 1f;
        SpriteRenderer _phones, _background, _ringFront, _ringShade;
        Sprite[] _phoneFrames;
        readonly CrowdReactions _reactions = new CrowdReactions();
        /// <summary>Sprites (and textures) built for this view, freed with it.</summary>
        readonly List<Sprite> _owned = new List<Sprite>();

        static readonly Dictionary<long, PixelArenaLayers> _cache = new Dictionary<long, PixelArenaLayers>();

        public static PixelArenaView Build(Transform parent, int tier, int seed, ArenaVenue venue = ArenaVenue.ByTier)
        {
            var go = new GameObject("PixelArena T" + tier);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<PixelArenaView>();
            a.Construct(Mathf.Clamp(tier, 0, 3), seed, venue);
            return a;
        }

        /// <summary>The painted arena of a match, kept for it: the screen before the bell shows it first, so the match start finds it ready.</summary>
        public static PixelArenaLayers Layers(int tier, int seed, ArenaVenue venue)
        {
            tier = Mathf.Clamp(tier, 0, 3);
            long key = ((int)venue * 4 + tier) * 1000003L + (seed & 0xFFFF);
            if (!_cache.TryGetValue(key, out var L))
            {
                if (_cache.Count >= 2) _cache.Clear(); // ~10 MB each; only a replay of the same match hits it
                _cache[key] = L = PixelArenaPainter.Paint(tier, seed & 0xFFFF, venue);
            }
            return L;
        }

        void Construct(int tier, int seed, ArenaVenue venue)
        {
            Tier = tier;
            using var timed = Hitch.Time("arena");
            var L = Layers(tier, seed, venue);
            SkyColor = new Color32(L.Sky.R, L.Sky.G, L.Sky.B, 255);
            // The canvas top-left is screen px (-MarginX, -MarginY); screen (240,135) is world (0,0).
            var pivot = new Vector2((Balance.PixelArenaMarginX + Balance.PixelRefWidth / 2f) / L.Width,
                                    1f - (Balance.PixelArenaMarginY + Balance.PixelRefHeight / 2f) / L.Height);
            _background = Layer("Background", L.Background, pivot, BackgroundOrder);
            _crowdFrames = new Sprite[L.Crowd.Length];
            for (int i = 0; i < L.Crowd.Length; i++) _owned.Add(_crowdFrames[i] = PixelSprites.ToSprite(L.Crowd[i], "crowd" + i, pivot));
            _crowd = Layer("Crowd", null, pivot, CrowdOrder);
            _crowd.sprite = _crowdFrames[0];
            if (L.Titantron != null) _titantron = Layer("Titantron", L.Titantron, pivot, TitantronOrder);
            Layer("RingBack", L.RingBack, pivot, RingBackOrder);
            _ringFront = Layer("RingFront", L.RingFront, pivot, RingFrontOrder);
            BuildRopes(L);
            Layer("Lights", L.Lights, pivot, LightsOrder);
            if (L.Barricade != null) _barricade = Layer("Barricade", L.Barricade, pivot, BarricadeOrder);
            float ppu = Balance.PixelPPU;
            WorldBounds = new Rect(-(Balance.PixelRefWidth / 2f + Balance.PixelArenaMarginX) / ppu, -(Balance.PixelRefHeight / 2f + Balance.PixelArenaMarginY) / ppu,
                                   L.Width / ppu, L.Height / ppu);
            SetTitantron(new Color(0.6f, 0.1f, 0.12f));
        }

        /// <summary>The story at ringside: the seat and the boots in the far front row, kites over the crowd.</summary>
        public void SetStory(Ringside.Career.StoryCorner story)
        {
            if (story == null || _layers == null) return;
            var pivot = new Vector2((Balance.PixelArenaMarginX + Balance.PixelRefWidth / 2f) / _layers.Width,
                                    1f - (Balance.PixelArenaMarginY + Balance.PixelRefHeight / 2f) / _layers.Height);
            Layer("StorySeat", StoryRingside.Seat(story, Tier, _layers.Width, _layers.Height), pivot, CrowdOrder + 6);
            var kites = StoryRingside.Kites(story, Tier, _layers.Width, _layers.Height);
            if (kites != null) Layer("StoryKites", kites, pivot, CrowdOrder + 5);
        }

        /// <summary>
        /// House lights up (they fade in), or down at once: the hall goes dark around a lit ring, and phones come up in the
        /// crowd. The ring is lit by one lamp; the titantron and whoever the story put in the front row stay lit.
        /// </summary>
        public void HouseLights(bool up)
        {
            _houseWant = up ? 1f : Balance.HouseLightsDown;
            if (up || _layers == null) return;
            _house = _houseWant;
            if (_phones == null)
            {
                var pivot = new Vector2((Balance.PixelArenaMarginX + Balance.PixelRefWidth / 2f) / _layers.Width,
                                        1f - (Balance.PixelArenaMarginY + Balance.PixelRefHeight / 2f) / _layers.Height);
                _phoneFrames = new Sprite[2];
                for (int i = 0; i < 2; i++) _owned.Add(_phoneFrames[i] = PixelSprites.ToSprite(PixelArenaPainter.Phones(_layers, i), "phones" + i, pivot));
                _phones = Layer("Phones", null, pivot, CrowdOrder + 1);
                _phones.sprite = _phoneFrames[0];
                _ringShade = Layer("RingShade", PixelArenaPainter.RingShade(_layers), pivot, RingBackOrder + 1);
            }
            ShowHouse();
        }

        void ShowHouse()
        {
            var tint = PixelArenaPainter.HouseTint(_house);
            Color c = new Color32(tint.R, tint.G, tint.B, 255);
            _background.color = c; _crowd.color = c;
            if (_barricade != null) _barricade.color = c;
            float down = Mathf.InverseLerp(1f, Balance.HouseLightsDown, _house);
            var front = PixelArenaPainter.HouseTint(Mathf.Lerp(1f, Balance.RingFrontDown, down));
            _ringFront.color = new Color32(front.R, front.G, front.B, 255);
            if (_phones != null) _phones.color = _ringShade.color = new Color(1f, 1f, 1f, down);
        }

        SpriteRenderer Layer(string name, PixelCanvas c, Vector2 pivot, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (c != null) _owned.Add(sr.sprite = PixelSprites.ToSprite(c, name, pivot));
            sr.sortingOrder = order;
            return sr;
        }

        // ------------------------------------------------------------------ ropes (their own small layers: they flex)

        void BuildRopes(PixelArenaLayers L)
        {
            _layers = L;
            PixelArenaPainter.PaintRopes(L, null); // the cached layers may hold a bent frame from the last match
            _ropeShown = "";
            float ppu = Balance.PixelPPU;
            var pos = new Vector3((PixelRopes.OriginX - Balance.PixelRefWidth / 2f) / ppu, (Balance.PixelRefHeight / 2f - PixelRopes.OriginY) / ppu, 0f);
            _ropesBackTex = RopeLayer("RopesBack", L.RopesBack, pos, RingBackOrder + 2);
            _ropesFrontTex = RopeLayer("RopesFront", L.RopesFront, pos, RingFrontOrder - 1);
        }

        Texture2D RopeLayer(string name, PixelCanvas c, Vector3 pos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            // Kept readable (unlike the static layers) so a flex can repaint it in place.
            var tex = new Texture2D(c.Width, c.Height, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0,
            };
            Upload(tex, c);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, c.Width, c.Height), new Vector2(0f, 1f), Balance.PixelPPU, 0, SpriteMeshType.FullRect);
            _owned.Add(sr.sprite);
            sr.sortingOrder = order;
            return tex;
        }

        /// <summary>
        /// Bend the ropes for this frame's contacts (rolling under, stepping through, rebounds, dives, corners).
        /// Repaints only when the bend changes, whole pixels; an empty list straightens them.
        /// </summary>
        public void SetRopes(List<RopeFlex> flex)
        {
            if (_layers == null) return;
            _ropeKey.Clear();
            if (flex != null)
                foreach (var f in flex)
                    _ropeKey.Append((int)f.Touch.Side).Append(f.Touch.Corner).Append(':').Append(Mathf.RoundToInt(f.At)).Append(':').Append(Mathf.RoundToInt(f.Amount * 12f)).Append(';');
            string key = _ropeKey.ToString();
            if (key == _ropeShown) return;
            _ropeShown = key;
            PixelArenaPainter.PaintRopes(_layers, flex);
            Upload(_ropesBackTex, _layers.RopesBack);
            Upload(_ropesFrontTex, _layers.RopesFront);
        }

        static Color32[] _upload;

        static void Upload(Texture2D tex, PixelCanvas c)
        {
            if (tex == null) return;
            if (_upload == null || _upload.Length != c.Width * c.Height) _upload = new Color32[c.Width * c.Height];
            var px = _upload;
            for (int y = 0; y < c.Height; y++)
            {
                int src = y * c.Width, dst = (c.Height - 1 - y) * c.Width;
                for (int x = 0; x < c.Width; x++) { var p = c.Pixels[src + x]; px[dst + x] = new Color32(p.R, p.G, p.B, p.A); }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
        }

        /// <summary>Big arena: show the entering wrestler's colours on the titantron.</summary>
        public void SetTitantron(Color c) { if (_titantron != null) _titantron.color = c; }

        public void SetIntensity(float crowd) => _intensity = Mathf.Clamp(crowd, 0f, 100f) / 100f;

        public void Pop(float strength = 1f)
        {
            _pop = Mathf.Max(_pop, strength);
            _reactions.Pop(strength);
        }

        public void HandsUp(float seconds) => _reactions.HandsUp(seconds);
        public void Ovation(float seconds) => _reactions.Ovation(seconds);
        public void SettleCrowd() => _reactions.Settle();

        /// <summary>The crowd's mood right now (for tests and debug HUDs).</summary>
        public CrowdMood Mood => _reactions.Mood;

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

        void OnDestroy()
        {
            foreach (var s in _owned) PixelSprites.Destroy(s);
            _owned.Clear();
        }

        void Update()
        {
            float dt = MatchTime.DeltaTime;
            if (_house != _houseWant)
            {
                _house = Mathf.MoveTowards(_house, _houseWant, dt * (1f - Balance.HouseLightsDown) / Balance.HouseLightsSeconds);
                ShowHouse();
            }
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 0.8f);
            // The crowd's mood (calm / cheer / stand) picks the pair of frames; the pair alternates faster the more excited it is.
            _reactions.Tick(dt, _intensity);
            _crowdClock += dt;
            if (_crowdClock >= CrowdReactions.SwapSeconds(_reactions.Mood, Mathf.Clamp01(_intensity + _pop * 0.5f)))
            {
                _crowdClock = 0f;
                _crowdToggle ^= 1;
                if (_phones != null) _phones.sprite = _phoneFrames[_crowdToggle];
            }
            int idx = Mathf.Min(CrowdReactions.FrameIndex(_reactions.Mood, _crowdToggle), _crowdFrames.Length - 1);
            if (_crowd.sprite != _crowdFrames[idx]) _crowd.sprite = _crowdFrames[idx];
        }
    }
}
