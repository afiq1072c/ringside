using System;
using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Career;
using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// A camera move over one still, in crop space: the visible window's centre (U, V: 0..1 across the still)
    /// and zoom (1 = the still just covers the frame). Interpolated linearly between the two ends.
    /// </summary>
    public struct Shot
    {
        public float Zoom0, U0, V0, Zoom1, U1, V1;

        public Shot(float zoom0, float u0, float v0, float zoom1, float u1, float v1)
        {
            Zoom0 = zoom0; U0 = u0; V0 = v0; Zoom1 = zoom1; U1 = u1; V1 = v1;
        }

        /// <summary>A still frame (no move).</summary>
        public static Shot Hold(float zoom, float u = 0.5f, float v = 0.5f) => new Shot(zoom, u, v, zoom, u, v);
    }

    /// <summary>
    /// The 480x270 pixel-art cinematic stills (Assets/Ringside/Resources/Ringside/Cinematics): loading (Point filter),
    /// which still goes with which moment, where each one's watermark sits, and small helpers (loop driver,
    /// training flash card). StillView draws one; PixelParticles adds embers, camera flashes or rain over it.
    /// </summary>
    public static class Cinematics
    {
        public const string Folder = "Ringside/Cinematics/";

        public const string WalkToCurtain = "walk_to_curtain", IntroEntrance = "intro_entrance", TitleArena = "title_arena";
        public const string TrainWeights = "train_weights", TrainRopes = "train_ropes", TrainSparring = "train_sparring";
        public const string Tier0 = "tier0_backyard", Tier1 = "tier1_indie_hall", Tier2 = "tier2_tv_studio", Tier3 = "tier3_stadium";
        public const string TheFall = "the_fall", TitleWinRaise = "title_win_raise", TitleWinKneel = "title_win_kneel";

        // ------------------------------------------------------------------ who is in the staged scenes

        /// <summary>The career whose wrestler and rival act the scenes (null on the title screen: stock wrestlers).</summary>
        public static Func<CareerManager> CareerSource;
        /// <summary>The opponent of the moment being shown (the last match's), in place of The Rival.</summary>
        public static string FoeName;
        public static Archetype FoeArchetype;
        /// <summary>The tag partner or protege of the moment (null: a stock friend).</summary>
        public static string FriendName;

        public static CineCast Cast()
        {
            var cast = new CineCast();
            try
            {
                var career = CareerSource?.Invoke();
                if (career == null) return cast;
                var p = career.Player;
                cast.Player = PixelSprites.LookFrom(WrestlerLook.Of(p), p.Archetype, p.Name);
                string foe = !string.IsNullOrEmpty(FoeName) ? FoeName : career.Rival?.Name;
                var arch = !string.IsNullOrEmpty(FoeName) ? FoeArchetype : Archetype.Technician;
                if (!string.IsNullOrEmpty(foe)) cast.Rival = PixelSprites.LookFrom(WrestlerLook.FromName(foe, arch), arch, foe);
                string friend = string.IsNullOrEmpty(FriendName) ? "Old Friend" : FriendName;
                cast.Other = PixelSprites.LookFrom(WrestlerLook.FromName(friend, Archetype.Powerhouse), Archetype.Powerhouse, friend);
            }
            catch (Exception e) { Debug.LogException(e); }
            return cast;
        }

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>The still as a texture (cached), Point-filtered so it stays crisp at any scale. Null if missing.</summary>
        public static Texture2D Load(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            // Kling outputs may only be shown with a Kling credit; with them switched off, every screen falls back to its painted art.
            if (!Balance.UiCineShowKlingStills && IsKling(name)) return null;
            if (Cache.TryGetValue(name, out var t)) return t;
            try { t = Resources.Load<Texture2D>(Folder + name); }
            catch (Exception e) { Debug.LogException(e); t = null; }
            if (t != null)
            {
                // Import settings come from CinematicsImporter, but without .meta files they can't be relied on.
                t.filterMode = FilterMode.Point;
                t.wrapMode = TextureWrapMode.Clamp;
            }
            else Debug.LogWarning("[Ringside] Cinematic still missing: Resources/" + Folder + name);
            Cache[name] = t;
            return t;
        }

        // ------------------------------------------------------------------ which still for which moment

        static readonly string[] TierStills = { Tier0, Tier1, Tier2, Tier3 };

        public static string TierStill(int tier) => TierStills[Mathf.Clamp(tier, 0, TierStills.Length - 1)];

        /// <summary>Training still for a week action (null for anything that isn't training).</summary>
        public static string TrainingStill(CareerAction a)
        {
            if (a == null) return null;
            if (a.Type == CareerActionType.Presence) return TrainSparring;
            if (a.Type != CareerActionType.Train) return null;
            return TrainingStill(a.Stat);
        }

        public static string TrainingStill(StatType st)
        {
            switch (st)
            {
                case StatType.Power:
                case StatType.Toughness: return TrainWeights;
                case StatType.Speed:
                case StatType.Stamina: return TrainRopes;
                default: return TrainSparring;
            }
        }

        public static string TrainingLabel(CareerAction a)
        {
            if (a == null) return "TRAINING";
            if (a.Type == CareerActionType.Presence) return "PRESENCE · SPARRING";
            return "TRAINING · " + UiFormat.StatName(a.Stat).ToUpperInvariant();
        }

        // ------------------------------------------------------------------ watermarks

        // The free Kling tier stamps a small "AI" tag top-left and/or a "KlingAI" logo bottom-right on some stills.
        // Rects in still pixels (x, y, w, h; top-left origin), with a couple of pixels of margin. StillView keeps
        // every rect outside the visible window, whatever the shot asks for.
        static readonly RectInt AiTag = new RectInt(0, 0, 36, 36);
        static readonly RectInt KlingLogo = new RectInt(356, 228, 124, 42);

        // Every still is now Kling-free (all Google Flow), so no marks remain. AiTag / KlingLogo stay for reference.
        static readonly Dictionary<string, RectInt[]> Marks = new Dictionary<string, RectInt[]>();

        /// <summary>Stills whose corner marks are cleared by cropping top/bottom even where the side crop would be thinner
        /// (intro_entrance: the pyro columns sit on both edges, the roof above is expendable).</summary>
        static readonly HashSet<string> ClearVertically = new HashSet<string> { IntroEntrance };

        /// <summary>Stills made with Google Flow (20 Dec) instead of Kling: no marks and no Kling credit.
        /// That is now every still.</summary>
        static readonly HashSet<string> NotKling = new HashSet<string>
        {
            WalkToCurtain, IntroEntrance, TitleArena,
            TrainWeights, TrainRopes, TrainSparring, Tier0, Tier1, Tier2, Tier3, TheFall, TitleWinRaise, TitleWinKneel,
        };

        public static bool IsKling(string still) => still != null && !NotKling.Contains(still);

        public static bool HasWatermark(string still) => still != null && Marks.ContainsKey(still);

        /// <summary>
        /// How much of each edge (0..1 of the still) must stay outside the window. Each corner mark is cleared along
        /// the axis where it's thinner (one fixed choice per still, so moves stay smooth).
        /// </summary>
        public static void Margins(string still, out float left, out float right, out float top, out float bottom)
        {
            left = right = top = bottom = 0f;
            if (still == null || !Marks.TryGetValue(still, out var rects)) return;
            float W = Balance.UiCineWidth, H = Balance.UiCineHeight;
            bool forceV = ClearVertically.Contains(still);
            foreach (var r in rects)
            {
                bool isLeft = r.x + r.width * 0.5f < W * 0.5f, isTop = r.y + r.height * 0.5f < H * 0.5f;
                float hx = isLeft ? r.xMax / W : 1f - r.x / W;
                float vy = isTop ? r.yMax / H : 1f - r.y / H;
                if (hx <= vy && !forceV) { if (isLeft) left = Mathf.Max(left, hx); else right = Mathf.Max(right, hx); }
                else { if (isTop) top = Mathf.Max(top, vy); else bottom = Mathf.Max(bottom, vy); }
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// Call tick(seconds since start) every frame on host's scheduler (real time) until it returns false.
        /// Unlike Motion.Run it also runs under Reduce motion: callers use it for fades and timelines and skip moves themselves.
        /// </summary>
        public static IVisualElementScheduledItem Loop(VisualElement host, Func<float, bool> tick, float delayMs = 0f)
        {
            if (host == null || tick == null) return null;
            float start = Time.realtimeSinceStartup + delayMs / 1000f;
            IVisualElementScheduledItem item = null;
            item = host.schedule.Execute(() =>
            {
                float t = Time.realtimeSinceStartup - start;
                if (t < 0f) return;
                bool go;
                try { go = tick(t); }
                catch (Exception e) { Debug.LogException(e); go = false; }
                if (!go) item?.Pause();
            }).Every(0);
            return item;
        }

        /// <summary>Full-screen darkening layer.</summary>
        public static VisualElement Dim(float alpha)
        {
            var d = UiKit.Fill(new VisualElement { name = "CineDim", pickingMode = PickingMode.Ignore });
            d.style.backgroundColor = new Color(0.02f, 0.01f, 0.04f, alpha);
            return d;
        }

        /// <summary>
        /// A full-screen still that pans slowly over `seconds` once it's on screen (Reduce motion: holds the end frame),
        /// with an optional darkening layer above it. Returns null if the still is missing.
        /// </summary>
        public static VisualElement Backdrop(string still, Shot shot, float seconds, float dim)
        {
            var view = new StillView(still, shot);
            if (!view.HasImage) return null;
            var host = UiKit.Fill(new VisualElement { name = "CineBackdrop", pickingMode = PickingMode.Ignore });
            host.style.overflow = Overflow.Hidden;
            host.Add(view);
            if (dim > 0f) host.Add(Dim(dim));
            Interstitials.OnAttach(host, () => view.Play(seconds * 1000f, Motion.InOutSine));
            return host;
        }

        /// <summary>
        /// The training flash: a cinematic strip across the middle of the screen for Balance.UiTrainFlashMs (still pushing
        /// in, label in the corner), never pickable. Sits under the floaters so "+3 POWER" pops over it.
        /// </summary>
        public static void FlashCard(VisualElement layer, string still, string label, Color accent)
        {
            if (layer == null || layer.panel == null) return;
            var view = new StillView(still, new Shot(1.10f, 0.5f, 0.52f, 1.22f, 0.5f, 0.48f));
            if (!view.HasImage) return;
            var strip = new VisualElement { name = "TrainingFlash", pickingMode = PickingMode.Ignore };
            strip.style.position = Position.Absolute;
            strip.style.left = 0; strip.style.right = 0;
            strip.style.height = Length.Percent(Balance.UiTrainFlashHeightPct);
            strip.style.top = Length.Percent((100f - Balance.UiTrainFlashHeightPct) * 0.5f);
            strip.style.overflow = Overflow.Hidden;
            strip.style.borderTopWidth = 6; strip.style.borderBottomWidth = 6;
            strip.style.borderTopColor = accent; strip.style.borderBottomColor = accent;
            strip.Add(view);
            var tag = UiKit.Text(label, 30, UiKit.Paper, true);
            UiKit.UseFont(tag, UiKit.FontRole.Display);
            tag.style.fontSize = UiKit.DisplaySize(30);
            tag.style.position = Position.Absolute;
            tag.style.left = 28; tag.style.bottom = 16;
            tag.style.unityTextOutlineColor = UiKit.Ink;
            tag.style.unityTextOutlineWidth = 3;
            tag.style.letterSpacing = 4;
            tag.pickingMode = PickingMode.Ignore;
            strip.Add(tag);
            layer.Add(strip);

            float total = Balance.UiTrainFlashMs / 1000f, fin = Balance.UiTrainFlashFadeInMs / 1000f, fout = Balance.UiTrainFlashFadeOutMs / 1000f;
            bool still01 = Motion.Reduced;
            strip.style.opacity = 0f;
            Loop(strip, t =>
            {
                if (t >= total) { strip.RemoveFromHierarchy(); return false; }
                float a = t < fin ? t / fin : t > total - fout ? (total - t) / fout : 1f;
                strip.style.opacity = Mathf.Clamp01(a);
                if (!still01)
                {
                    view.Set(Motion.OutCubic(t / total));
                    Motion.SetTranslate(tag, -40f * (1f - Motion.OutCubic(Mathf.Clamp01(t / 0.35f))), 0);
                }
                return true;
            });
        }

        /// <summary>A header-banner still (fixed height) drifting slowly back and forth.</summary>
        public static VisualElement Banner(string still, float height, string label, Color accent)
        {
            var view = new StillView(still, new Shot(1.12f, 0.40f, 0.45f, 1.18f, 0.60f, 0.55f));
            if (!view.HasImage) return null;
            var b = new VisualElement { name = "CineBanner", pickingMode = PickingMode.Ignore };
            b.style.height = height;
            b.style.flexShrink = 0;
            b.style.overflow = Overflow.Hidden;
            b.style.marginBottom = Balance.UiSpaceM;
            UiKit.Border(b, 4, UiKit.Ink);
            b.style.borderBottomColor = accent;
            b.style.borderBottomWidth = 6;
            UiKit.Radius(b, 10);
            b.Add(view);
            if (!string.IsNullOrEmpty(label))
            {
                var tag = UiKit.Text(label, 26, UiKit.Paper, true);
                UiKit.UseFont(tag, UiKit.FontRole.Display);
                tag.style.fontSize = UiKit.DisplaySize(26);
                tag.style.position = Position.Absolute;
                tag.style.left = 18; tag.style.bottom = 10;
                tag.style.unityTextOutlineColor = UiKit.Ink;
                tag.style.unityTextOutlineWidth = 3;
                tag.style.letterSpacing = 3;
                b.Add(tag);
            }
            Interstitials.OnAttach(b, () => view.Drift(Balance.UiTrainHeaderDriftSeconds));
            return b;
        }
    }

    /// <summary>
    /// One cinematic still filling its parent: scaled to cover (whole-number scale when that over-crops only a little,
    /// otherwise scale-to-fill; Point filtering keeps pixels square), moved along a Shot, with soft corner vignettes.
    /// Every frame is solved so the still's watermark corners stay outside the window (zooming in a touch if needed).
    /// </summary>
    public sealed class StillView : VisualElement
    {
        readonly VisualElement _img, _vignette;
        Texture2D _tex;
        readonly CineScene _scene;
        PixelCanvas _canvas;
        Color32[] _pixels;
        float _sceneStart;
        IVisualElementScheduledItem _act;
        readonly float _mL, _mR, _mT, _mB;
        Shot _shot;
        float _t;
        float _vignetteH = -1f;
        float _left, _top, _iw, _ih;
        IVisualElementScheduledItem _run;

        public bool HasImage => _tex != null || _scene != null;
        public string Still { get; }
        /// <summary>Acted by the stage (its own pyro and weather), not a painted still.</summary>
        public bool Staged => _scene != null;

        public StillView(string still, Shot shot, bool vignette = true)
        {
            Still = still;
            _shot = shot;
            name = "Still_" + still;
            pickingMode = PickingMode.Ignore;
            UiKit.Fill(this);
            style.overflow = Overflow.Hidden;
            style.backgroundColor = Color.black;
            // Any moment the stage knows is acted live by the match's wrestlers; the still is only a fallback.
            if (CineScenes.Has(still))
            {
                try
                {
                    PixelMotionAssets.EnsureLoaded();
                    _scene = CineScenes.Build(still, Cinematics.Cast());
                }
                catch (Exception e) { Debug.LogException(e); _scene = null; }
            }
            if (_scene == null) _tex = Cinematics.Load(still);
            _img = new VisualElement { name = "StillImage", pickingMode = PickingMode.Ignore };
            _img.style.position = Position.Absolute;
            if (_tex != null)
            {
                _img.style.backgroundImage = Background.FromTexture2D(_tex);
                _img.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            }
            Add(_img);
            // Kling's terms require its outputs to keep their marks or carry a credit, so marks are not cropped out
            // (UiCineCropWatermarks = false) and every Kling still carries a visible "Made with Kling AI" credit.
            if (Balance.UiCineCropWatermarks) Cinematics.Margins(still, out _mL, out _mR, out _mT, out _mB);
            else { _mL = _mR = _mT = _mB = 0f; }
            if (vignette)
            {
                _vignette = UiKit.Fill(new VisualElement { name = "Vignette", pickingMode = PickingMode.Ignore });
                Add(_vignette);
            }
            if (_scene != null)
            {
                RegisterCallback<AttachToPanelEvent>(_ => StartScene());
                RegisterCallback<DetachFromPanelEvent>(_ => StopScene());
            }
            if (_tex != null && Cinematics.IsKling(still))
            {
                var credit = UiKit.Text(Balance.UiCineCreditText, Balance.UiCineCreditSize, new Color(1f, 1f, 1f, 0.85f));
                credit.name = "KlingCredit";
                credit.pickingMode = PickingMode.Ignore;
                credit.style.position = Position.Absolute;
                credit.style.left = 10; credit.style.bottom = 6;
                credit.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);
                credit.style.paddingLeft = 6; credit.style.paddingRight = 6; credit.style.paddingTop = 1; credit.style.paddingBottom = 1;
                credit.style.borderTopLeftRadius = credit.style.borderTopRightRadius = credit.style.borderBottomLeftRadius = credit.style.borderBottomRightRadius = 4;
                Add(credit);
            }
            RegisterCallback<GeometryChangedEvent>(_ => Apply());
        }

        void StartScene()
        {
            if (_tex == null)
            {
                _tex = new Texture2D(CineStage.Width, CineStage.Height, TextureFormat.RGBA32, false)
                    { name = "Scene_" + Still, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                _img.style.backgroundImage = Background.FromTexture2D(_tex);
                _img.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            }
            _sceneStart = Time.realtimeSinceStartup;
            _act?.Pause();
            if (Motion.Reduced) { DrawScene(_scene.Hero); return; }
            DrawScene(0f);
            _act = schedule.Execute(() => DrawScene(Time.realtimeSinceStartup - _sceneStart)).Every(50);
            Apply();
        }

        void StopScene()
        {
            _act?.Pause();
            _act = null;
            if (_tex == null) return;
            _img.style.backgroundImage = StyleKeyword.None;
            UnityEngine.Object.Destroy(_tex);
            _tex = null;
        }

        void DrawScene(float t)
        {
            if (_tex == null) return;
            try
            {
                if (_canvas == null) _canvas = new PixelCanvas(CineStage.Width, CineStage.Height);
                CineStage.Render(_scene, t, _canvas);
                int w = _canvas.Width, h = _canvas.Height;
                if (_pixels == null) _pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    int src = y * w, dst = (h - 1 - y) * w; // texture rows run bottom-up
                    for (int x = 0; x < w; x++) { var c = _canvas.Pixels[src + x]; _pixels[dst + x] = new Color32(c.R, c.G, c.B, c.A); }
                }
                _tex.SetPixels32(_pixels);
                _tex.Apply(false);
                _img.MarkDirtyRepaint();
            }
            catch (Exception e) { Debug.LogException(e); _act?.Pause(); }
        }

        /// <summary>Start the acting again from the top (a layer that only now comes into view).</summary>
        public void Restart()
        {
            if (_scene != null) _sceneStart = Time.realtimeSinceStartup;
        }

        /// <summary>Jump to a point of the shot (0 = start, 1 = end).</summary>
        public void Set(float t01) { _t = t01; Apply(); }

        public void SetShot(Shot s) { _shot = s; Apply(); }

        /// <summary>Play the shot once over ms (Reduce motion: hold the end frame).</summary>
        public void Play(float ms, Func<float, float> ease = null)
        {
            _run?.Pause();
            // The shot and the acting start together.
            if (_scene != null) _sceneStart = Time.realtimeSinceStartup;
            if (Motion.Reduced || ms <= 0f) { Set(1f); return; }
            ease = ease ?? Motion.Linear;
            float secs = ms / 1000f;
            Set(0f);
            _run = Cinematics.Loop(this, t => { Set(ease(Mathf.Clamp01(t / secs))); return t < secs; });
        }

        /// <summary>Drift between the shot's ends and back forever, one round trip per periodSeconds (Reduce motion: hold the middle).</summary>
        public void Drift(float periodSeconds)
        {
            _run?.Pause();
            if (Motion.Reduced || periodSeconds <= 0f) { Set(0.5f); return; }
            Set(0f);
            _run = Cinematics.Loop(this, t => { Set(0.5f - 0.5f * Mathf.Cos(t / periodSeconds * Mathf.PI * 2f)); return true; });
        }

        public void Stop() { _run?.Pause(); _run = null; }

        /// <summary>Where a point of the still (0..1 across it) is on screen right now, in this element's local space.</summary>
        public Vector2 ToLocal(Vector2 uv) => new Vector2(_left + uv.x * _iw, _top + uv.y * _ih);

        void Apply()
        {
            if (!HasImage) return;
            float w = layout.width, h = layout.height;
            if (float.IsNaN(w) || float.IsNaN(h) || w <= 1f || h <= 1f) return;
            float W = Balance.UiCineWidth, H = Balance.UiCineHeight;

            // Base scale: just cover the frame; snap to a whole number of screen pixels per still pixel when close.
            float cover = Mathf.Max(w / W, h / H);
            float ppu = PixelsPerUnit();
            float phys = cover * ppu;
            float k = Mathf.Ceil(phys - 0.001f);
            float f = k >= 1f && k / phys <= 1f + Balance.UiCineIntegerSlack ? k / ppu : cover;

            float t = Mathf.Clamp01(_t);
            float z = Mathf.Max(Balance.UiCineMinZoom, Mathf.Lerp(_shot.Zoom0, _shot.Zoom1, t));
            float u = Mathf.Lerp(_shot.U0, _shot.U1, t), v = Mathf.Lerp(_shot.V0, _shot.V1, t);
            if (_scene != null)
            {
                // The shots were framed for the old stills: keep their push and drift, centred on the scene's action.
                z *= _scene.Zoom / 1.15f;
                u = _scene.FocusU + (u - 0.5f) * 0.3f;
                v = _scene.FocusV + (v - 0.5f) * 0.15f;
            }

            // Watermarks: the window must fit between the edge margins (zoom in if it can't), then clamp its centre.
            float spanU = Mathf.Max(0.2f, 1f - _mL - _mR), spanV = Mathf.Max(0.2f, 1f - _mT - _mB);
            z = Mathf.Max(z, w / (W * f * spanU), h / (H * f * spanV));
            float cw = w / (W * f * z), ch = h / (H * f * z);
            u = Mathf.Clamp(u, _mL + cw * 0.5f, 1f - _mR - cw * 0.5f);
            v = Mathf.Clamp(v, _mT + ch * 0.5f, 1f - _mB - ch * 0.5f);

            float iw = W * f * z, ih = H * f * z;
            _img.style.width = iw;
            _img.style.height = ih;
            _iw = iw; _ih = ih;
            _left = w * 0.5f - u * iw;
            _top = h * 0.5f - v * ih;
            _img.style.left = _left;
            _img.style.top = _top;

            if (_vignette != null && Mathf.Abs(h - _vignetteH) > 2f) BuildVignette(h);
        }

        float PixelsPerUnit()
        {
            var root = panel?.visualTree;
            if (root == null) return 1f;
            float rw = root.layout.width;
            if (float.IsNaN(rw) || rw <= 1f) return 1f;
            return Mathf.Max(0.25f, Screen.width / rw);
        }

        void BuildVignette(float h)
        {
            _vignetteH = h;
            _vignette.Clear();
            float r = h * Balance.UiCineVignetteRadius;
            float[] steps = { 1f, 0.78f, 0.58f, 0.4f };
            for (int corner = 0; corner < 4; corner++)
            {
                bool right = corner % 2 == 1, bottom = corner >= 2;
                foreach (var s in steps)
                {
                    float d = r * 2f * s;
                    var disc = new VisualElement { pickingMode = PickingMode.Ignore };
                    disc.style.position = Position.Absolute;
                    disc.style.width = d; disc.style.height = d;
                    if (right) disc.style.right = -d * 0.5f; else disc.style.left = -d * 0.5f;
                    if (bottom) disc.style.bottom = -d * 0.5f; else disc.style.top = -d * 0.5f;
                    disc.style.backgroundColor = new Color(0f, 0f, 0f, Balance.UiCineVignetteAlpha / steps.Length);
                    UiKit.Radius(disc, d * 0.5f);
                    _vignette.Add(disc);
                }
            }
        }
    }

    public enum ParticleKind { Embers, Flashes, Rain }

    /// <summary>
    /// Chunky pixel particles over a still, one scheduler for the whole field: embers and sparks rising off pyro,
    /// camera flashes popping in the crowd, or rain streaks. Sizes are in still pixels (frame height / 270) and
    /// positions snap to that grid, so they match the art. Off under Reduce motion.
    /// </summary>
    public sealed class PixelParticles : VisualElement
    {
        sealed class P
        {
            public VisualElement E;
            public float X, Y, VX, VY, Age, Life, Phase;
            public bool Spark;
        }

        readonly ParticleKind _kind;
        readonly Rect _area;
        readonly Vector2[] _sources;
        readonly List<P> _live = new List<P>();
        readonly System.Random _rng = new System.Random(Environment.TickCount);
        float _acc, _nextBurst, _last = -1f;
        IVisualElementScheduledItem _run;

        /// <summary>Optional: emitters are points on a still (0..1 of the image) mapped through this (e.g. StillView.ToLocal),
        /// so embers keep coming off the pyro while the camera moves. Null: emitters are 0..1 of this field.</summary>
        public Func<Vector2, Vector2> Map;

        /// <param name="area">Where particles appear (0..1 of the field): crowd band for flashes, whole field for rain.</param>
        /// <param name="sources">Ember/spark emitters (0..1 of the field), e.g. the pyro columns.</param>
        public PixelParticles(ParticleKind kind, Rect area, params Vector2[] sources)
        {
            _kind = kind;
            _area = area;
            _sources = sources ?? new Vector2[0];
            name = "Particles_" + kind;
            pickingMode = PickingMode.Ignore;
            UiKit.Fill(this);
            style.overflow = Overflow.Hidden;
            Interstitials.OnAttach(this, Start);
        }

        void Start()
        {
            if (Motion.Reduced) return;
            _run = Cinematics.Loop(this, Tick);
        }

        public void Stop() { _run?.Pause(); _run = null; }

        float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        bool Tick(float time)
        {
            float w = layout.width, h = layout.height;
            if (float.IsNaN(w) || w <= 1f || h <= 1f) { _last = time; return true; }
            float dt = _last < 0f ? 0f : Mathf.Min(0.05f, time - _last);
            _last = time;
            float unit = Mathf.Max(1f, h / Balance.UiCineHeight);

            switch (_kind)
            {
                case ParticleKind.Embers: SpawnEmbers(dt, w, h, unit); break;
                case ParticleKind.Flashes: SpawnFlashes(dt, w, h, unit); break;
                case ParticleKind.Rain: KeepRain(w, h, unit); break;
            }

            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += dt;
                float k = p.Life > 0f ? p.Age / p.Life : 0f;
                switch (_kind)
                {
                    case ParticleKind.Embers:
                        if (p.Spark) p.VY += Balance.UiSparkGravity * dt;
                        else p.VX = Mathf.Sin(p.Age * 3.1f + p.Phase) * 18f;
                        p.X += p.VX * dt; p.Y += p.VY * dt;
                        float flicker = p.Spark ? 1f : 0.65f + 0.35f * Mathf.Sin(p.Age * 21f + p.Phase);
                        p.E.style.opacity = Mathf.Clamp01((1f - k) * 1.4f) * flicker;
                        if (!p.Spark) p.E.style.backgroundColor = Color.Lerp(new Color(1f, 0.86f, 0.35f), new Color(0.85f, 0.18f, 0.08f), k);
                        break;
                    case ParticleKind.Flashes:
                        p.E.style.opacity = k < 0.2f ? 1f : Mathf.Clamp01((1f - k) / 0.8f);
                        break;
                    case ParticleKind.Rain:
                        p.X += p.VX * dt; p.Y += p.VY * dt;
                        if (p.Y > h + 20f) { p.Y = -R(10f, h * 0.4f); p.X = R(-0.1f * w, w); }
                        break;
                }
                if (_kind != ParticleKind.Rain && (k >= 1f || p.Y < -20f || p.Y > h + 20f))
                {
                    p.E.RemoveFromHierarchy();
                    _live.RemoveAt(i);
                    continue;
                }
                p.E.style.translate = new Translate(Mathf.Round(p.X / unit) * unit, Mathf.Round(p.Y / unit) * unit);
            }
            return true;
        }

        P Spawn(float x, float y, float size, Color c, float life)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.left = 0; e.style.top = 0;
            e.style.width = size; e.style.height = size;
            e.style.backgroundColor = c;
            Add(e);
            var p = new P { E = e, X = x, Y = y, Life = life, Phase = R(0f, 6.28f) };
            e.style.translate = new Translate(x, y);
            _live.Add(p);
            return p;
        }

        void SpawnEmbers(float dt, float w, float h, float unit)
        {
            if (_sources.Length == 0) return;
            _acc += dt * Balance.UiEmberRate;
            while (_acc >= 1f && _live.Count < Balance.UiParticleCap)
            {
                _acc -= 1f;
                var s = Source(w, h);
                var p = Spawn(s.x + R(-14f, 14f) * unit, s.y + R(-6f, 6f) * unit, unit * (_rng.Next(3) == 0 ? 2f : 1f),
                    new Color(1f, 0.86f, 0.35f), R(Balance.UiEmberLifeMin, Balance.UiEmberLifeMax));
                p.VY = -R(Balance.UiEmberRiseMin, Balance.UiEmberRiseMax) * unit / 2.8f;
            }
            _nextBurst -= dt;
            if (_nextBurst <= 0f)
            {
                _nextBurst = R(Balance.UiSparkIntervalMin, Balance.UiSparkIntervalMax);
                var s = Source(w, h);
                for (int i = 0; i < Balance.UiSparkBurst && _live.Count < Balance.UiParticleCap; i++)
                {
                    var c = _rng.Next(2) == 0 ? new Color(1f, 0.97f, 0.8f) : new Color(1f, 0.75f, 0.25f);
                    var p = Spawn(s.x, s.y - 10f * unit, unit, c, R(0.35f, 0.8f));
                    p.Spark = true;
                    float ang = R(-2.6f, -0.55f), sp = Balance.UiSparkSpeed * R(0.5f, 1.1f) * unit / 2.8f;
                    p.VX = Mathf.Cos(ang) * sp; p.VY = Mathf.Sin(ang) * sp;
                }
            }
        }

        /// <summary>A random emitter in local pixels.</summary>
        Vector2 Source(float w, float h)
        {
            var s = _sources[_rng.Next(_sources.Length)];
            if (Map != null) { try { return Map(s); } catch (Exception) { } }
            return new Vector2(s.x * w, s.y * h);
        }

        void SpawnFlashes(float dt, float w, float h, float unit)
        {
            _acc += dt * Balance.UiFlashRate;
            while (_acc >= 1f && _live.Count < Balance.UiParticleCap)
            {
                _acc -= 1f;
                float x = R(_area.xMin, _area.xMax) * w, y = R(_area.yMin, _area.yMax) * h;
                bool big = _rng.Next(4) == 0;
                float glow = unit * (big ? 7f : 4f);
                var p = Spawn(x - glow * 0.5f, y - glow * 0.5f, glow, new Color(1f, 1f, 1f, 0.22f), R(Balance.UiFlashLifeMin, Balance.UiFlashLifeMax));
                // A hard white core (2x2 still pixels) inside the soft square.
                var core = new VisualElement { pickingMode = PickingMode.Ignore };
                core.style.position = Position.Absolute;
                float cs = unit * (big ? 2f : 1f);
                core.style.width = cs; core.style.height = cs;
                core.style.left = (glow - cs) * 0.5f; core.style.top = (glow - cs) * 0.5f;
                core.style.backgroundColor = Color.white;
                p.E.Add(core);
            }
        }

        void KeepRain(float w, float h, float unit)
        {
            while (_live.Count < Balance.UiRainStreaks)
            {
                float len = R(Balance.UiRainLenMin, Balance.UiRainLenMax) * unit;
                var p = Spawn(R(-0.1f * w, w), R(-h, h), unit, new Color(0.72f, 0.80f, 1f, Balance.UiRainAlpha), 0f);
                p.E.style.height = len;
                p.VY = R(Balance.UiRainSpeedMin, Balance.UiRainSpeedMax) * unit / 2.8f;
                p.VX = p.VY * Balance.UiRainSlant;
                p.E.style.opacity = R(0.5f, 1f);
            }
        }
    }
}
