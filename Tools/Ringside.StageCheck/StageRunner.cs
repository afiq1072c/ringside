using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Presentation;
using Ringside.Sim;
using PixelPreview;
using UnityEngine;

namespace Ringside.StageCheck
{
    /// <summary>A body that was drawn further from where it was one frame before than anyone can move.</summary>
    public sealed class Jump
    {
        public int Seed, Frame, Tick, Slot;
        public float Dx, Dy;
        public string Kind, Detail;
        public override string ToString() => $"seed {Seed} frame {Frame} tick {Tick} slot {Slot} dx {Dx:0} dy {Dy:0} [{Kind}] {Detail}";
    }

    /// <summary>
    /// Plays whole matches through the real <see cref="MatchDirector"/> (compiled against a stand-in UnityEngine) at 1x, one
    /// screen frame at a time, and compares where every body is drawn with where it was drawn the frame before.
    /// </summary>
    public static class StageRunner
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static object Get(object o, string name)
        {
            var t = o.GetType();
            var f = t.GetField(name, Any);
            if (f != null) return f.GetValue(o);
            return t.GetProperty(name, Any).GetValue(o);
        }

        public static void LoadArt()
        {
            if (PixelMotionLibrary.Active != null) return;
            const string rel = "Assets/Ringside/Resources/Ringside/PixelSprites";
            string dir = null;
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null && dir == null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, rel))) dir = Path.Combine(d.FullName, rel);
            var errors = new List<string>();
            PixelMotionLibrary.Active = PixelMotionLibrary.Load(File.ReadAllText(Path.Combine(dir, "pixel_motion.json")), name =>
            {
                var rgba = Png.Load(Path.Combine(dir, name + ".png"), out int w, out int h);
                return new PixelMotionAtlas { Width = w, Height = h, Rgba = rgba };
            }, errors);
            if (PixelMotionLibrary.Active == null) throw new InvalidDataException(string.Join("; ", errors));
        }

        public static MatchConfig Config(int seed)
        {
            var rng = new System.Random(seed);
            WrestlerSnapshot W(string n)
            {
                var w = WrestlerSnapshot.Uniform(n, 40 + rng.Next(55));
                w.Archetype = (Archetype)rng.Next(Enum.GetValues(typeof(Archetype)).Length);
                return w;
            }
            int tier = rng.Next(4);
            var c = seed % 3 == 0 ? MatchConfig.Tag(W("Abe"), W("Ben"), W("Cal"), W("Dan"), tier, seed)
                                  : MatchConfig.Singles(W("Abe"), W("Cal"), tier, seed);
            if (seed % 5 == 1) c.Stipulation = MatchStipulation.TwoOutOfThreeFalls;
            if (seed % 5 == 2) c.Stipulation = MatchStipulation.Hardcore;
            if (seed % 10 == 3) c.Stipulation = MatchStipulation.IronMan;
            if (seed % 4 == 0) c.Stakes = Stakes.Title;
            c.TeamA[0].FinisherName = "Junkyard Driver"; c.TeamB[0].FinisherName = "Neon Lights";
            c.Story = MatchStory.Auto;
            return c;
        }

        /// <summary>The story's last fight: the Grand Dome, a grudge, the Showdown.</summary>
        public static MatchConfig MakeFinal(MatchConfig c)
        {
            c.Tier = 3; c.Stipulation = MatchStipulation.Standard; c.Stakes = Stakes.Grudge; c.RivalryMeter = 90; c.HasHistory = true;
            c.CareerMomentFlag = true; c.Showdown = true; c.Story = MatchStory.Auto;
            return c;
        }

        /// <summary>Called after every screen frame with the director and the frame number (ClipTests films with it).</summary>
        public static Action<MatchDirector, int> OnFrame;

        public const float MaxStepPx = 8f, MaxBodyPx = 16f;

        static readonly Dictionary<string, (float x, float y)> Middles = new Dictionary<string, (float x, float y)>();

        /// <summary>Where the middle of the drawn body is, from the feet anchor (px, facing right, y up).</summary>
        static (float x, float y) Middle(string sprite)
        {
            if (Middles.TryGetValue(sprite, out var m)) return m;
            var c = PixelWrestlerPainter.Paint(default(PixelLook), sprite);
            double sx = 0, sy = 0; int n = 0;
            for (int y = 0; y < c.Height; y++)
                for (int x = 0; x < c.Width; x++)
                    if (c.Pixels[y * c.Width + x].A > 0) { sx += x; sy += y; n++; }
            return Middles[sprite] = n == 0 ? (0f, 0f) : ((float)(sx / n - c.OriginX), (float)(c.OriginY - sy / n));
        }

        /// <summary>Seconds from the bell to the end of the last match played, at 1x.</summary>
        public static float WatchedSeconds;

        public static List<Jump> Play(int seed, bool entrances, List<string> errors, out int frames, int traceFrom = -1, int traceTo = -1) =>
            Play(Config(seed), entrances, errors, out frames, traceFrom, traceTo);

        public static List<Jump> Play(MatchConfig cfg, bool entrances, List<string> errors, out int frames, int traceFrom = -1, int traceTo = -1)
        {
            int seed = cfg.Seed;
            var jumps = new List<Jump>();
            UnityEngine.Debug.Errors.Clear();
            Time.time = 0f; Time.frameCount = 0; PixelArenaView.Dark = false;
            var director = new GameObject("d").AddComponent<MatchDirector>();
            typeof(MatchDirector).GetProperty("Instance").SetValue(null, director);
            bool done = false;
            MatchDirector.Play(cfg, new MatchPresentationOptions { Entrances = entrances, ShowResultsPanel = false, Speed = 1f }, r => done = true);
            var update = typeof(MatchDirector).GetMethod("Update", Any);
            var last = new (float x, float y, float ax, float ay, int lift, bool on, string what)[5];
            for (frames = 0; !done && frames < 200000; frames++)
            {
                Time.frameCount++; Time.time += Time.deltaTime;
                update.Invoke(director, null);
                director.RunCoroutines();
                var rig = (CameraRig)Get(director, "_cam");
                var focus = rig.FocusPx ?? new Vector2(Balance.PixelRingCenterX, Balance.PixelFeetY - Balance.PixelCameraFeetBias);
                rig.View.Update(focus.x, focus.y, rig.SpanPx.x, rig.SpanPx.y, Time.deltaTime, Screen.width, Screen.height); // CameraRig.LateUpdate
                OnFrame?.Invoke(director, frames);
                var views = (IEnumerable)Get(director, "_views");
                var sim = (MatchSimulator)Get(director, "_sim");
                int slot = -1;
                foreach (var v in views)
                {
                    slot++;
                    if (v == null) continue;
                    var anim = (PoseAnimator)Get(v, "Anim");
                    var p = anim.transform.localPosition;
                    float x = p.x * Balance.PixelPPU, y = p.y * Balance.PixelPPU;
                    var view = (PixelWrestlerView)anim.Pixel;
                    var mid = Middle(view.CurrentSprite);
                    float bx = x + mid.x * view.Facing, by = y + mid.y + view.Lift;
                    var path = (PixelPath)Get(v, "Path");
                    string what = $"{Get(v, "Loc")} sprite={anim.ShownSprite} move={anim.Core.Current?.Name} path={(path == null ? "-" : Get(v, "PathFrame") + "/" + path.TotalFrames)} lock={LockOf(director, v)}";
                    what += $" anchor=({x:0},{y:0}) body=({bx:0},{by:0}) drawn={view.CurrentSprite}/{view.Facing}";
                    Note(jumps, ref last[slot], bx, by, x, y, view.Lift, view.Visible, what, seed, frames, sim.CurrentTick, slot, director);
                }
                var root = (Transform)Get(director, "_refRoot");
                if (root != null)
                {
                    float rx = root.localPosition.x * Balance.PixelPPU, ry = root.localPosition.y * Balance.PixelPPU;
                    Note(jumps, ref last[4], rx, ry, rx, ry, 0, true, "referee " + Get(Get(director, "_ref"), "Mode"), seed, frames, sim.CurrentTick, 4, director);
                }
                if (frames >= traceFrom && frames <= traceTo)
                    for (int k = 0; k < 5; k++) if (last[k].what != null) NUnit.Framework.TestContext.Progress.WriteLine($"f{frames} s{k} {last[k].what}");
                if (UnityEngine.Debug.Errors.Count > 0) { int at = frames; errors.AddRange(UnityEngine.Debug.Errors.Select(e => $"seed {seed} frame {at}: {e}")); UnityEngine.Debug.Errors.Clear(); }
            }
            WatchedSeconds = (float)Get(director, "_watched1x");
            if (!done) errors.Add($"seed {seed}: the match never finished");
            return jumps;
        }

        static string LockOf(MatchDirector d, object view)
        {
            var l = Get(d, "_lock");
            if (l == null) return "-";
            var info = Get(l, "Info");
            return ReferenceEquals(Get(info, "Def"), view) ? "def" : ReferenceEquals(Get(info, "Atk"), view) ? "atk" : "-";
        }

        static void Note(List<Jump> jumps, ref (float x, float y, float ax, float ay, int lift, bool on, string what) last, float x, float y, float ax, float ay, int lift, bool on, string what,
                         int seed, int frame, int tick, int slot, MatchDirector d)
        {
            if (on && last.on && (Math.Abs(ax - last.ax) > MaxStepPx || Math.Abs(ay - last.ay) > MaxStepPx || Math.Abs(x - last.x) > MaxBodyPx))
            {
                var events = (List<MatchEvent>)Get(d, "_tickEvents");
                jumps.Add(new Jump
                {
                    Seed = seed, Frame = frame, Tick = tick, Slot = slot, Dx = x - last.x, Dy = y - last.y,
                    Kind = events == null ? "" : string.Join(",", events.Select(e => e.Type + (e.Type == MatchEventType.Interaction || e.Type == MatchEventType.Move ? ":" + e.MoveName : ""))),
                    Detail = $"\n     before {last.what}\n     after  {what}",
                });
            }
            last = (x, y, ax, ay, lift, on, what);
        }
    }
}
