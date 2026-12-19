using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Presentation.Art;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Tier-themed stage plus the crowd. Cartoon path (default): <see cref="StagePainter"/> lays out a stage drawn in
    /// code (Tier 0 sunset backyard, Tier 1 small gym, Tier 2 TV arena, Tier 3 dome) and this view animates it:
    /// cartoon fans bob and throw their arms up with the crowd channel (read, never recomputed), camera flashes,
    /// lasers, flickering lights, swaying beams, pulsing screens and pyro on big pops.
    /// Legacy path (cartoon art off or failed): the original flat primitives.
    /// SPRITE SWAP POINT: every PropArt recipe / Rect/Ellipse call here becomes a background sprite later.
    /// </summary>
    public sealed class ArenaView : MonoBehaviour
    {
        sealed class Blob { public Transform T; public float BaseY, Phase, Excite; public SpriteRenderer Sr; public int Variant; public bool Cheering; }
        sealed class Animated { public SpriteRenderer Sr; public Placement P; public Color Base; public float BaseY, BaseRot, Timer; }

        // Sorting bands
        const int BgOrder = -1000, CrowdOrder = -600, BackRingOrder = -60, MatOrder = -40, FrontOrder = 400;

        public int Tier { get; private set; }
        public Color SkyColor { get; private set; }
        /// <summary>Tint for dust puffs kicked up from this floor.</summary>
        public Color DustColor { get; private set; } = new Color(0.9f, 0.85f, 0.75f);
        /// <summary>True when the stage was drawn by the cartoon StagePainter.</summary>
        public bool IsCartoon { get; private set; }
        public int RendererCount => GetComponentsInChildren<SpriteRenderer>(true).Length;

        readonly List<Animated> _animated = new List<Animated>();

        readonly List<Blob> _crowd = new List<Blob>();
        readonly List<Transform> _lasers = new List<Transform>();
        readonly List<SpriteRenderer> _flashes = new List<SpriteRenderer>();
        float _intensity, _pop, _time;
        System.Random _rng;

        public static ArenaView Build(Transform parent, int tier, int seed)
        {
            var go = new GameObject("Arena T" + tier);
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<ArenaView>();
            a.Tier = Mathf.Clamp(tier, 0, 3);
            a._rng = new System.Random(seed);
            if (SpriteFactory.Enabled)
            {
                try { a.BuildCartoon(seed); return a; }
                catch (System.Exception e)
                {
                    Debug.LogException(e);
                    a.ClearAll();
                    a._rng = new System.Random(seed);
                }
            }
            switch (a.Tier)
            {
                case 0: a.BuildBackyard(); break;
                case 1: a.BuildGym(); break;
                case 2: a.BuildTvArena(); break;
                default: a.BuildDome(); break;
            }
            return a;
        }

        /// <summary>0..100 from the crowd channel.</summary>
        public void SetIntensity(float crowd) => _intensity = Mathf.Clamp(crowd, 0f, 100f) / 100f;

        /// <summary>A big moment: the crowd jumps (and the pyro fires on the biggest ones).</summary>
        public void Pop(float strength = 1f)
        {
            _pop = Mathf.Max(_pop, strength);
            if (strength >= Balance.ArtPyroPopThreshold)
                foreach (var an in _animated)
                    if (an.P.Role == PropRole.Pyro) an.Timer = Balance.ArtPyroSeconds;
        }

        // ------------------------------------------------------------------ cartoon stage

        void BuildCartoon(int seed)
        {
            var layout = StagePainter.Build(Tier, seed);
            SkyColor = SpriteFactory.ToColor(layout.Sky);
            DustColor = SpriteFactory.ToColor(layout.Dust);
            bool cheer0 = false;
            foreach (var p in layout.Items)
            {
                Sprite sprite = p.Role == PropRole.Fan ? SpriteFactory.Fan(p.Variant, cheer0) : SpriteFactory.Stage(p.Art);
                var sr = SpriteFactory.Renderer(transform, p.Name, sprite, SpriteFactory.ToColor(p.Tint), p.Order);
                var tr = sr.transform;
                tr.localPosition = new Vector3(p.X, p.Y, 0f);
                tr.localRotation = Quaternion.Euler(0f, 0f, p.Rot);
                tr.localScale = new Vector3(p.SX, p.SY, 1f);
                switch (p.Role)
                {
                    case PropRole.Fan:
                        _crowd.Add(new Blob { T = tr, Sr = sr, BaseY = p.Y, Phase = p.Param, Excite = 0.6f + (p.Variant % 7) * 0.1f, Variant = p.Variant });
                        break;
                    case PropRole.Flash:
                        _flashes.Add(sr);
                        break;
                    case PropRole.Laser:
                        _lasers.Add(tr);
                        break;
                    case PropRole.Static:
                        break;
                    default:
                        if (p.Role == PropRole.Pyro) tr.localScale = new Vector3(p.SX, 0.01f, 1f);
                        _animated.Add(new Animated { Sr = sr, P = p, Base = sr.color, BaseY = p.Y, BaseRot = p.Rot });
                        break;
                }
            }
            IsCartoon = true;
        }

        void ClearAll()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            _crowd.Clear(); _lasers.Clear(); _flashes.Clear(); _animated.Clear();
            IsCartoon = false;
        }

        void UpdateCartoon(float dt)
        {
            float cheerLevel = _intensity + _pop * 0.8f;
            for (int i = 0; i < _crowd.Count; i++)
            {
                var b = _crowd[i];
                if (b.Sr == null) continue;
                bool cheer = cheerLevel * b.Excite > Balance.ArtCrowdCheerThreshold || _pop * b.Excite > Balance.ArtCrowdCheerPop;
                if (cheer != b.Cheering)
                {
                    b.Cheering = cheer;
                    b.Sr.sprite = SpriteFactory.Fan(b.Variant, cheer);
                }
            }
            float hz = Mathf.Lerp(Balance.CrowdBobMinHz, Balance.CrowdBobMaxHz, _intensity);
            for (int i = 0; i < _animated.Count; i++)
            {
                var an = _animated[i];
                if (an.Sr == null) continue;
                var tr = an.Sr.transform;
                switch (an.P.Role)
                {
                    case PropRole.FarCrowd:
                    {
                        float s = Mathf.Abs(Mathf.Sin(_time * hz * Mathf.PI));
                        var p = tr.localPosition; p.y = an.BaseY + s * Balance.ArtFarCrowdBobAmplitude * (0.3f + _intensity + _pop * 2f);
                        tr.localPosition = p;
                        break;
                    }
                    case PropRole.Flicker:
                    {
                        // Fluorescents buzz and drop out now and then; string lights twinkle.
                        if (an.Timer > 0f) an.Timer -= dt;
                        else if (_rng.NextDouble() < Balance.ArtFluorescentFlickerChance * dt * 10f) an.Timer = 0.06f + (float)_rng.NextDouble() * 0.12f;
                        float k = an.Timer > 0f ? 0.45f : 0.85f + 0.15f * Mathf.Sin(_time * 3f + an.P.Param);
                        var c = an.Base; c.r *= k; c.g *= k; c.b *= k;
                        an.Sr.color = c;
                        break;
                    }
                    case PropRole.Beam:
                    {
                        tr.localRotation = Quaternion.Euler(0, 0, an.BaseRot + Mathf.Sin(_time * (0.5f + _intensity) + an.P.Param) * (4f + 10f * _intensity));
                        var c = an.Base; c.a = an.Base.a * (0.6f + 0.6f * _intensity + _pop);
                        an.Sr.color = c;
                        break;
                    }
                    case PropRole.Screen:
                    {
                        float k = 0.8f + 0.12f * Mathf.Sin(_time * (1.5f + _intensity * 4f)) + 0.2f * _pop;
                        var c = an.Base; c.r = Mathf.Min(1f, c.r * k); c.g = Mathf.Min(1f, c.g * k); c.b = Mathf.Min(1f, c.b * k);
                        an.Sr.color = c;
                        break;
                    }
                    case PropRole.Pyro:
                    {
                        if (an.Timer > 0f)
                        {
                            an.Timer -= dt;
                            float t = 1f - Mathf.Clamp01(an.Timer / Balance.ArtPyroSeconds);
                            float h = t < 0.2f ? t / 0.2f : 1f + Mathf.Sin(_time * 40f) * 0.06f;
                            tr.localScale = new Vector3(an.P.SX * (0.85f + 0.15f * Mathf.Sin(_time * 33f)), Mathf.Max(0.01f, h), 1f);
                            an.Sr.color = new Color(1f, 1f, 1f, t < 0.75f ? 1f : 1f - (t - 0.75f) / 0.25f);
                        }
                        else an.Sr.color = new Color(1f, 1f, 1f, 0f);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ builders

        SpriteRenderer Rect(string n, float x, float y, float w, float h, Color c, int order) =>
            PrimitiveSprites.Make(transform, n, new Vector2(x, y), new Vector2(w, h), c, order);

        SpriteRenderer Ellipse(string n, float x, float y, float w, float h, Color c, int order) =>
            PrimitiveSprites.Make(transform, n, new Vector2(x, y), new Vector2(w, h), c, order, circle: true);

        float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        static readonly Color Outline = new Color(0.07f, 0.05f, 0.1f);
        float Floor => Balance.RingFloorY;
        float RingW => Balance.RingHalfWidth + 0.5f;

        void Ring(Color mat, Color skirt, Color rope, Color post, bool ropes = true)
        {
            // Mat (top surface) + skirt (front apron)
            Rect("matOutline", 0, Floor - 0.2f, RingW * 2 + 0.2f, 0.55f, Outline, MatOrder - 1);
            Rect("mat", 0, Floor - 0.2f, RingW * 2, 0.4f, mat, MatOrder);
            Rect("skirtOutline", 0, Floor - 1.0f, RingW * 2 + 0.2f, 1.35f, Outline, MatOrder - 1);
            Rect("skirt", 0, Floor - 1.0f, RingW * 2, 1.2f, skirt, MatOrder);
            Rect("skirtShade", 0, Floor - 1.35f, RingW * 2, 0.5f, PrimitiveSprites.Darken(skirt, 0.75f), MatOrder + 1);
            if (!ropes) return;
            float px = RingW - 0.15f;
            foreach (float sx in new[] { -px, px })
            {
                Rect("postOutline", sx, Floor + 1.15f, 0.36f, 2.9f, Outline, BackRingOrder - 1);
                Rect("post", sx, Floor + 1.15f, 0.24f, 2.8f, post, BackRingOrder);
                Rect("turnbuckle", sx, Floor + 2.45f, 0.34f, 0.3f, rope, BackRingOrder + 1);
            }
            for (int i = 0; i < 3; i++)
            {
                float y = Floor + 0.75f + i * 0.75f;
                Rect("ropeOutline" + i, 0, y, px * 2, 0.16f, Outline, BackRingOrder - 2);
                Rect("rope" + i, 0, y, px * 2, 0.09f, rope, BackRingOrder - 1);
            }
        }

        void CrowdRows(int rows, float baseY, float rowStep, float spacing, float density, float dark, float scale)
        {
            for (int r = rows - 1; r >= 0; r--)
            {
                float y = baseY + r * rowStep;
                for (float x = -19f; x <= 19f; x += spacing)
                {
                    if (_rng.NextDouble() > density) continue;
                    var holder = new GameObject("fan").transform;
                    holder.SetParent(transform, false);
                    float jx = x + Rand(-0.12f, 0.12f) * spacing;
                    holder.localPosition = new Vector3(jx, y, 0);
                    holder.localScale = Vector3.one * scale * Rand(0.9f, 1.1f);
                    int order = CrowdOrder + (rows - r) * 4;
                    var shirt = Color.HSVToRGB(Rand(0f, 1f), Rand(0.4f, 0.8f), Rand(0.55f, 0.95f) * dark);
                    var skin = Color.Lerp(new Color(0.98f, 0.8f, 0.65f), new Color(0.45f, 0.3f, 0.2f), Rand(0f, 1f)) * dark;
                    skin.a = 1f;
                    PrimitiveSprites.Make(holder, "body", new Vector2(0, 0), new Vector2(0.62f, 0.75f), shirt, order, true);
                    PrimitiveSprites.Make(holder, "head", new Vector2(0, 0.55f), new Vector2(0.42f, 0.42f), skin, order + 1, true);
                    _crowd.Add(new Blob { T = holder, BaseY = y, Phase = Rand(0f, 6.28f), Excite = Rand(0.6f, 1.3f) });
                }
            }
        }

        void BuildBackyard()
        {
            SkyColor = new Color(0.55f, 0.80f, 0.98f);
            Rect("sky", 0, 3f, 60, 14, SkyColor, BgOrder);
            Ellipse("sun", -6.5f, 3.2f, 1.6f, 1.6f, new Color(1f, 0.92f, 0.45f), BgOrder + 1);
            for (int i = 0; i < 5; i++) Ellipse("cloud", -14 + i * 7 + Rand(-1, 1), 3.4f + Rand(-0.4f, 0.4f), Rand(2f, 3.2f), Rand(0.7f, 1f), Color.white, BgOrder + 2);
            Rect("houseWall", 9f, 0.8f, 6f, 4.5f, new Color(0.93f, 0.85f, 0.7f), BgOrder + 3);
            Rect("houseRoof", 9f, 3.3f, 6.8f, 0.8f, new Color(0.6f, 0.25f, 0.2f), BgOrder + 4);
            Rect("houseWindow", 8f, 1.2f, 1.2f, 1.1f, new Color(0.5f, 0.75f, 0.95f), BgOrder + 5);
            // A few neighborhood kids peeking over the fence (the "crowd").
            CrowdRows(1, 0.35f, 0.5f, 2.6f, 0.55f, 1f, 0.95f);
            // Fence
            for (float x = -20f; x <= 20f; x += 0.72f)
            {
                var wood = x % 1.44f < 0.72f ? new Color(0.62f, 0.42f, 0.24f) : new Color(0.56f, 0.37f, 0.2f);
                Rect("plankOutline", x, -1.0f, 0.68f, 2.9f, Outline, CrowdOrder + 40);
                Rect("plank", x, -1.0f, 0.6f, 2.8f, wood, CrowdOrder + 41);
            }
            Rect("rail", 0, -0.2f, 42f, 0.18f, new Color(0.45f, 0.3f, 0.16f), CrowdOrder + 42);
            Rect("grass", 0, -6f, 60f, 8.4f, new Color(0.36f, 0.72f, 0.3f), BgOrder + 20);
            Rect("grassDark", 0, -2.6f, 60f, 0.3f, new Color(0.28f, 0.58f, 0.24f), BgOrder + 21);
            // Kiddie pool ring: blue mat with an inflatable striped rim and pool-noodle ropes.
            Ring(new Color(0.55f, 0.85f, 0.98f), new Color(0.3f, 0.65f, 0.95f), new Color(1f, 0.9f, 0.2f), new Color(0.55f, 0.36f, 0.2f));
            for (float x = -RingW; x <= RingW + 0.01f; x += 0.62f)
                Ellipse("rim", x, Floor - 0.45f, 0.7f, 0.6f, Mathf.RoundToInt(x / 0.62f) % 2 == 0 ? new Color(0.95f, 0.25f, 0.25f) : Color.white, MatOrder + 3);
            Ellipse("lawnChair", -7.2f, -2.6f, 1.2f, 0.5f, new Color(0.2f, 0.6f, 0.9f), BgOrder + 25);
        }

        void BuildGym()
        {
            SkyColor = new Color(0.78f, 0.7f, 0.56f);
            Rect("wall", 0, 2f, 60, 10, SkyColor, BgOrder);
            Rect("wallStripe", 0, 2.4f, 60, 0.5f, new Color(0.2f, 0.35f, 0.6f), BgOrder + 1);
            Rect("backboard", 6.5f, 3.2f, 1.8f, 1.2f, Color.white, BgOrder + 2);
            Rect("hoop", 6.5f, 2.55f, 0.9f, 0.1f, new Color(1f, 0.5f, 0.1f), BgOrder + 3);
            Rect("window", -8f, 3.2f, 2.5f, 1f, new Color(0.6f, 0.8f, 0.95f), BgOrder + 2);
            for (int i = 0; i < 3; i++) Rect("bleacher" + i, 0, -1.6f + i * 0.8f, 40f, 0.25f, new Color(0.55f, 0.55f, 0.6f), CrowdOrder - 10 + i);
            CrowdRows(3, -1.3f, 0.8f, 0.9f, 0.45f, 0.95f, 0.9f);
            Rect("floor", 0, -6f, 60, 8.4f, new Color(0.78f, 0.55f, 0.32f), BgOrder + 20);
            for (int i = 0; i < 6; i++) Rect("floorLine", 0, -2.7f - i * 0.6f, 60, 0.04f, new Color(0.65f, 0.45f, 0.25f), BgOrder + 21);
            Ring(new Color(0.88f, 0.88f, 0.9f), new Color(0.15f, 0.2f, 0.45f), new Color(0.9f, 0.2f, 0.2f), new Color(0.6f, 0.6f, 0.65f));
        }

        void BuildTvArena()
        {
            SkyColor = new Color(0.07f, 0.06f, 0.13f);
            Rect("dark", 0, 2f, 60, 12, SkyColor, BgOrder);
            Rect("screenOutline", 0, 2.6f, 5.4f, 2.4f, Outline, BgOrder + 2);
            Rect("screen", 0, 2.6f, 5f, 2.1f, new Color(0.2f, 0.25f, 0.55f), BgOrder + 3);
            Rect("screenLogo", 0, 2.6f, 2.4f, 0.7f, new Color(0.95f, 0.8f, 0.2f), BgOrder + 4);
            CrowdRows(5, -1.6f, 0.65f, 0.62f, 0.85f, 0.55f, 0.85f);
            Rect("truss", 0, 3.9f, 40f, 0.3f, new Color(0.35f, 0.35f, 0.4f), FrontOrder);
            for (int i = 0; i < 5; i++)
            {
                float x = -6f + i * 3f;
                Ellipse("spot", x, 3.7f, 0.5f, 0.5f, new Color(1f, 0.95f, 0.7f), FrontOrder + 1);
                var beam = Rect("beam", x, 1.2f, 1.6f, 5.5f, new Color(1f, 0.95f, 0.7f, 0.07f), FrontOrder - 1);
                beam.transform.localRotation = Quaternion.Euler(0, 0, (x > 0 ? 1 : -1) * Mathf.Min(14f, Mathf.Abs(x) * 3f));
            }
            Rect("floor", 0, -6f, 60, 8.4f, new Color(0.12f, 0.11f, 0.16f), BgOrder + 20);
            Ring(new Color(0.75f, 0.8f, 0.9f), new Color(0.08f, 0.08f, 0.1f), new Color(0.25f, 0.45f, 0.95f), new Color(0.75f, 0.75f, 0.8f));
            AddFlashes(10);
        }

        void BuildDome()
        {
            SkyColor = new Color(0.03f, 0.03f, 0.08f);
            Rect("dark", 0, 2f, 60, 12, SkyColor, BgOrder);
            Ellipse("domeOutline", 0, 1.5f, 44f, 14f, new Color(0.12f, 0.12f, 0.2f), BgOrder + 1);
            Ellipse("dome", 0, 1.3f, 43f, 13.4f, new Color(0.05f, 0.05f, 0.11f), BgOrder + 2);
            for (int i = 0; i < 6; i++)
            {
                float x = -12f + i * 4.8f;
                Rect("banner", x, 3.2f, 1.1f, 2.2f, Color.HSVToRGB(i / 6f, 0.7f, 0.85f), BgOrder + 3);
            }
            Rect("screenOutline", 0, 2.7f, 7.4f, 2.6f, Outline, BgOrder + 4);
            Rect("screen", 0, 2.7f, 7f, 2.3f, new Color(0.55f, 0.1f, 0.12f), BgOrder + 5);
            Rect("screenLogo", 0, 2.7f, 3.2f, 0.8f, new Color(1f, 0.85f, 0.25f), BgOrder + 6);
            CrowdRows(8, -1.8f, 0.5f, 0.52f, 0.95f, 0.5f, 0.72f);
            for (int i = 0; i < 4; i++)
            {
                var l = Rect("laser", -6f + i * 4f, 3.8f, 0.06f, 9f, Color.HSVToRGB(0.5f + i * 0.12f, 0.9f, 1f) * new Color(1, 1, 1, 0.45f), FrontOrder - 2);
                _lasers.Add(l.transform);
            }
            Rect("floor", 0, -6f, 60, 8.4f, new Color(0.08f, 0.07f, 0.12f), BgOrder + 20);
            Ring(Color.white, new Color(0.6f, 0.08f, 0.1f), new Color(1f, 0.82f, 0.2f), new Color(0.85f, 0.75f, 0.35f));
            Rect("skirtTrim", 0, Floor - 0.5f, RingW * 2, 0.08f, new Color(1f, 0.82f, 0.2f), MatOrder + 2);
            AddFlashes(24);
        }

        void AddFlashes(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var f = Ellipse("cameraFlash", Rand(-14f, 14f), Rand(-1.4f, 1.6f), 0.35f, 0.35f, new Color(1, 1, 1, 0), CrowdOrder + 60);
                _flashes.Add(f);
            }
        }

        // ------------------------------------------------------------------ animation

        void Update()
        {
            float dt = Time.deltaTime;
            _time += dt;
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 0.8f);
            if (IsCartoon) UpdateCartoon(dt);
            float hz = Mathf.Lerp(Balance.CrowdBobMinHz, Balance.CrowdBobMaxHz, _intensity);
            float amp = Balance.CrowdBobAmplitude * (0.25f + _intensity + _pop * 2f);
            for (int i = 0; i < _crowd.Count; i++)
            {
                var b = _crowd[i];
                float s = Mathf.Abs(Mathf.Sin(b.Phase + _time * hz * Mathf.PI * b.Excite));
                var p = b.T.localPosition;
                p.y = b.BaseY + s * amp * b.Excite;
                b.T.localPosition = p;
            }
            for (int i = 0; i < _lasers.Count; i++)
                _lasers[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_time * (0.6f + i * 0.2f) + i) * 35f * (0.4f + _intensity));
            float flashChance = dt * (0.5f + _intensity * 6f + _pop * 20f);
            for (int i = 0; i < _flashes.Count; i++)
            {
                var f = _flashes[i];
                var c = f.color;
                c.a = Mathf.MoveTowards(c.a, 0f, dt * 6f);
                if (_rng.NextDouble() < flashChance / _flashes.Count * 4f) c.a = 1f;
                f.color = c;
            }
        }
    }
}
