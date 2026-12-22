using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>Where a cutscene plays. Ring places are the match arenas; the rest are painted by <see cref="CineBackdrops"/>.</summary>
    public enum CinePlace { Backyard, IndieHall, TvStudio, BigArena, Dojo, Overseas, Curtain, Corridor, LockerRoom, Gym, Airport, Road }

    /// <summary>One moment of an actor: from <see cref="T"/> the pose holds, and the actor glides to the next key's spot.</summary>
    public struct CineKey
    {
        public float T, X, Y;
        public string Pose;
        public bool Flip;
    }

    /// <summary>A wrestler on the cutscene stage: the same sprites as in matches, moved along keys.</summary>
    public sealed class CineActor
    {
        public PixelLook Look;
        public readonly List<CineKey> Keys = new List<CineKey>();
        /// <summary>From this time the actor carries the championship belt (negative: never).</summary>
        public float BeltFrom = -1f;

        /// <summary>Add a key; coordinates are 480x270 screen px, y = where the feet are.</summary>
        public CineActor At(float t, float x, float y, string pose, bool flip = false)
        {
            Keys.Add(new CineKey { T = t, X = x, Y = y, Pose = pose, Flip = flip });
            return this;
        }

        public CineActor Belt(float from = 0f) { BeltFrom = from; return this; }

        /// <summary>Holds a barbell: at the hips, or overhead with both arms up.</summary>
        public bool Barbell;
        /// <summary>The face on the life-size wrestler (Auto: picked from the pose).</summary>
        public PixelFace Face = PixelFace.Auto;
        /// <summary>What they wear; null = the place decides (a tracksuit on the road, ring gear elsewhere).</summary>
        public PixelOutfit? Outfit;
        /// <summary>Under 1 for a child.</summary>
        public float Scale = 1f;
        /// <summary>Colours their pixels before they are drawn (a memory, a silhouette); the name keeps the sprite cache apart.</summary>
        public Func<Rgba, Rgba> Tint;
        public string TintName = "";
        /// <summary>Somebody who is not a wrestler, painted by hand (<see cref="StoryFigures"/>): look, pose and time held to a sprite.
        /// PainterName keeps the sprite cache apart.</summary>
        public Func<PixelLook, string, long, PixelCanvas> Painter;
        public string PainterName = "";
        /// <summary>No shadow on the floor (somebody up in the ring, seen from below).</summary>
        public bool NoShadow;

        /// <summary>Position, sprite and facing at <paramref name="t"/>. "walk" and "run" cycle their frames.</summary>
        public void Sample(float t, out float x, out float y, out string pose, out bool flip)
            => Sample(t, out x, out y, out pose, out flip, out _, false);

        /// <summary>As above; <paramref name="large"/> keeps "walk" and "run" by name (the large painter cycles them)
        /// and <paramref name="held"/> is the time the pose has been held, in 60ths of a second.</summary>
        public void Sample(float t, out float x, out float y, out string pose, out bool flip, out long held, bool large)
        {
            int i = 0;
            while (i + 1 < Keys.Count && Keys[i + 1].T <= t) i++;
            var a = Keys[i];
            x = a.X; y = a.Y; pose = a.Pose; flip = a.Flip;
            bool moving = false;
            if (i + 1 < Keys.Count && t > a.T)
            {
                var b = Keys[i + 1];
                float k = (t - a.T) / Math.Max(0.001f, b.T - a.T);
                x = a.X + (b.X - a.X) * k; y = a.Y + (b.Y - a.Y) * k;
                moving = Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y) > 1f;
            }
            // Directional walks and runs: "walk", "walk.up" (away from the camera), "walk.down" (toward it).
            int dot = pose.IndexOf('.');
            string stem = dot < 0 ? pose : pose.Substring(0, dot), suffix = dot < 0 ? "" : pose.Substring(dot);
            held = (long)(Math.Max(0f, stem == "walk" || stem == "run" || stem == "idle" ? t : t - a.T) * 60f);
            if (large)
            {
                if ((stem == "walk" || stem == "run") && !moving) pose = "idle" + suffix;
            }
            else if (stem == "walk") pose = moving ? PixelPoseMap.WalkCycle[(int)(t / 0.14f) % 4] + suffix : "idle" + suffix;
            else if (stem == "run") pose = moving ? PixelPosesExtra.RunCycle[(int)(t / 0.09f) % 4] + suffix : "idle" + suffix;
        }
    }

    [Flags]
    public enum CineFx { None = 0, Confetti = 1, Flashes = 2, Rain = 4, Pyro = 8, Spotlight = 16 }

    /// <summary>A short scene: a place, its actors and what falls, flashes or burns over them.</summary>
    public sealed class CineScene
    {
        public CinePlace Place;
        public float Duration = 4f;
        public CineFx Fx;
        /// <summary>0 = crowd calm, 1 = cheering, 2 = on its feet.</summary>
        public int Crowd;
        /// <summary>A still moment to show when motion is reduced.</summary>
        public float Hero = 1f;
        /// <summary>Seconds the scene opens on the whole ring (<see cref="PixelArenaPainter.WideRing"/>) before the cut.</summary>
        public float Open;
        /// <summary>Where the camera looks (0..1 across the stage) and how close it starts: screen shots move around this.</summary>
        public float FocusU = 0.5f, FocusV = 0.52f, Zoom = 1.45f;
        /// <summary>Where a changing bench stands (its feet), or null for none.</summary>
        public (int x, int y)? Bench;
        public readonly List<CineActor> Actors = new List<CineActor>();
        /// <summary>A story backdrop (<see cref="StoryArt.Set"/>) instead of the place's own.</summary>
        public string SetName;
        /// <summary>Props drawn after the backdrop and after the actors.</summary>
        public Action<PixelCanvas, float> Behind, Front;
        /// <summary>The shot is framed exactly as asked for, instead of around FocusU/FocusV.</summary>
        public bool ExactFrame;

        public CineActor Add(PixelLook look)
        {
            var a = new CineActor { Look = look };
            Actors.Add(a);
            return a;
        }
    }

    /// <summary>
    /// Draws a <see cref="CineScene"/> at a moment into a 480x270 canvas with the match's own arena and wrestler
    /// painters. Pure C#: the game uploads the canvas to a texture, Tools/PixelPreview writes it to PNG.
    /// </summary>
    public static class CineStage
    {
        public static int Width => Balance.PixelRefWidth;
        public static int Height => Balance.PixelRefHeight;

        static readonly Dictionary<CinePlace, PixelArenaLayers> _arenas = new Dictionary<CinePlace, PixelArenaLayers>();
        static readonly Dictionary<CinePlace, PixelCanvas> _rooms = new Dictionary<CinePlace, PixelCanvas>();
        static readonly Dictionary<string, PixelCanvas> _sprites = new Dictionary<string, PixelCanvas>();
        static PixelCanvas _shadow, _bench, _bag, _belt;

        static void Prop(PixelCanvas c, PixelCanvas prop, int x, int y) => c.Draw(prop, x - prop.OriginX, y - prop.OriginY);

        static bool IsRing(CinePlace p) => p <= CinePlace.Overseas;

        public static PixelCanvas Render(CineScene s, float t, PixelCanvas into = null)
        {
            var c = into ?? new PixelCanvas(Width, Height);
            if (PixelLargePainter.Ready || s.SetName != null)
            {
                if (t < s.Open) RenderWide(c, s);
                else RenderLarge(c, s, t - s.Open);
            }
            else if (IsRing(s.Place)) RenderRing(c, s, t);
            else
            {
                if (!_rooms.TryGetValue(s.Place, out var room)) _rooms[s.Place] = room = CineBackdrops.Paint(s.Place);
                Array.Copy(room.Pixels, c.Pixels, c.Pixels.Length);
                if (s.Bench.HasValue) Prop(c, _bench ?? (_bench = PixelCutsceneArt.Bench()), s.Bench.Value.x, s.Bench.Value.y);
                if ((s.Fx & CineFx.Spotlight) != 0) Spotlight(c, s, t);
                Actors(c, s, t, float.MinValue, float.MaxValue);
            }
            Effects(c, s, t);
            return c;
        }

        // ------------------------------------------------------------------ life-size

        static readonly Dictionary<CinePlace, PixelCanvas> _sets = new Dictionary<CinePlace, PixelCanvas>();
        static readonly Dictionary<string, PixelCanvas> _large = new Dictionary<string, PixelCanvas>();
        static PixelCanvas _bigBench, _bigBag, _bigBelt;

        internal static PixelCanvas PlaceSet(CinePlace p) => Set(p);

        static PixelCanvas Set(CinePlace p)
        {
            if (_sets.TryGetValue(p, out var c)) return c;
            switch (p)
            {
                case CinePlace.Dojo: c = PixelArenaPainter.CloseRing(1, ArenaVenue.Dojo); break;
                case CinePlace.Overseas: c = PixelArenaPainter.CloseRing(1, ArenaVenue.Overseas); break;
                case CinePlace.Curtain: c = PixelCineDressing.Entrance(); break;
                case CinePlace.Corridor: c = PixelLargeScenery.Corridor(); break;
                case CinePlace.LockerRoom: c = PixelLargeScenery.Backdrop(CutsceneSet.LockerRoom); break;
                case CinePlace.Gym: c = PixelLargeScenery.Backdrop(CutsceneSet.Gym); break;
                case CinePlace.Airport: c = PixelLargeScenery.Backdrop(CutsceneSet.Airport); break;
                case CinePlace.Road: c = PixelLargeScenery.Backdrop(CutsceneSet.CarPark); break;
                default: c = PixelArenaPainter.CloseRing((int)p); break;
            }
            if (p == CinePlace.TvStudio || p == CinePlace.BigArena) PixelCineDressing.StageLight(c);
            return _sets[p] = c;
        }

        /// <summary>The opening shot: the whole ring, the scene's people in it at match size.</summary>
        static void RenderWide(PixelCanvas c, CineScene s)
        {
            int tier = s.Place <= CinePlace.BigArena ? (int)s.Place : 3;
            var set = PixelArenaPainter.WideRing(tier, ring =>
            {
                // Referee at the back, then the two corners.
                for (int i = s.Actors.Count - 1; i >= 0; i--)
                {
                    var look = s.Actors[i].Look;
                    bool referee = look.Referee;
                    bool flip = !referee && i == 1;
                    var sp = Sprite(look, referee ? PixelRefereePoses.Idle : "ready");
                    int x = referee ? 240 : i == 0 ? 192 : 288, y = referee ? PixelArenaPainter.WideBackFeet : PixelArenaPainter.WideFrontFeet - 6;
                    ring.FillEllipse(x, y, 13f, 3f, new Rgba(0, 0, 0, 80), true);
                    ring.Draw(sp, x - (flip ? sp.Width - 1 - sp.OriginX : sp.OriginX), y - sp.OriginY, flip);
                }
            });
            Array.Copy(set.Pixels, c.Pixels, c.Pixels.Length);
        }

        static PixelCanvas _greyBench;
        static PixelCanvas GreyBench()
        {
            if (_greyBench == null) { _greyBench = PixelLargeScenery.Bench(); StoryArt.Recolour(_greyBench, StoryArt.Grey); }
            return _greyBench;
        }

        /// <summary>One frame with life-size wrestlers, drawn 1:1 (scene keys are already in large coordinates).</summary>
        static void RenderLarge(PixelCanvas c, CineScene s, float t)
        {
            var set = s.SetName != null ? StoryArt.Set(s.SetName) : Set(s.Place);
            Array.Copy(set.Pixels, c.Pixels, c.Pixels.Length);
            s.Behind?.Invoke(c, t);
            if ((s.Fx & CineFx.Spotlight) != 0) Spotlight(c, s, t);
            if (s.Bench.HasValue) Prop(c, s.SetName != null && s.SetName.StartsWith("grey:", StringComparison.Ordinal) ? GreyBench() : _bigBench ?? (_bigBench = PixelLargeScenery.Bench()), s.Bench.Value.x, s.Bench.Value.y);
            var order = new List<(float y, int i)>();
            for (int i = 0; i < s.Actors.Count; i++)
            {
                if (s.Actors[i].Keys.Count == 0 || t < s.Actors[i].Keys[0].T) continue;
                s.Actors[i].Sample(t, out _, out var y, out _, out _);
                order.Add((y, i));
            }
            order.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.i.CompareTo(b.i));
            foreach (var (_, i) in order)
            {
                var actor = s.Actors[i];
                actor.Sample(t, out var x, out var y, out var pose, out var flip, out var held, true);
                int ix = (int)Math.Round(x), iy = (int)Math.Round(y);
                if (!actor.NoShadow) c.FillEllipse(ix, iy, 34f * actor.Scale, 7f * actor.Scale, new Rgba(0, 0, 0, 70), true);
                // Street clothes on the road; the ring gear everywhere else.
                var outfit = actor.Outfit ?? ((s.Place == CinePlace.Airport || s.Place == CinePlace.Road) && !actor.Look.Referee ? PixelOutfit.Tracksuit : PixelOutfit.Gear);
                bool lit = s.SetName == null && s.Place == CinePlace.TvStudio || s.SetName == null && s.Place == CinePlace.BigArena;
                string key = (lit ? "r" : "") + actor.Look.Key + (actor.Painter != null ? actor.PainterName + StoryFigures.Frame(pose, held) : PixelLargePainter.Resolve(actor.Look, pose, held)) + "/" + pose + (int)actor.Face + (int)outfit + actor.TintName + (actor.Scale == 1f ? "" : actor.Scale.ToString());
                if (!_large.TryGetValue(key, out var sp))
                {
                    if (_large.Count > 120) _large.Clear();
                    sp = actor.Painter != null ? actor.Painter(actor.Look, pose, held) : PixelLargePainter.Paint(actor.Look, pose, held, actor.Face, outfit);
                    if (sp != null && actor.Scale != 1f) sp = StoryArt.Shrink(sp, actor.Scale);
                    if (sp != null && actor.Tint != null) StoryArt.Recolour(sp, actor.Tint);
                    _large[key] = sp = lit && sp != null ? PixelCineDressing.Rim(sp, Rgba.Hex(0xFFE7B8)) : sp;
                }
                if (sp == null) continue;
                if (pose == PixelCutsceneArt.ActCarry) Prop(c, _bigBag ?? (_bigBag = PixelLargeScenery.Bag()), ix + (flip ? 24 : -24), iy - 108);
                int left = ix - (flip ? sp.Width - 1 - sp.OriginX : sp.OriginX);
                c.Draw(sp, left, iy - sp.OriginY, flip);
                if (actor.BeltFrom >= 0f && t >= actor.BeltFrom)
                {
                    int bx = ix, by = iy - (pose.EndsWith("kneel", StringComparison.Ordinal) ? 58 : 84);
                    if (pose == PixelCutsceneArt.ActBeltUp)
                    {
                        PixelCutsceneArt.TopPoint(sp, out var hx, out var hy);
                        bx = left + (flip ? sp.Width - 1 - hx : hx); by = iy - sp.OriginY + hy;
                    }
                    Prop(c, _bigBelt ?? (_bigBelt = PixelLargeScenery.Belt()), bx, by);
                }
                if (actor.Barbell)
                {
                    sp.OpaqueBounds(out _, out var top, out _, out _);
                    int by = pose.StartsWith("hands-up", StringComparison.Ordinal) ? iy - sp.OriginY + top + 4 : iy - 62;
                    c.FillRect(ix - 82, by - 2, 165, 7, Ink);
                    c.FillRect(ix - 81, by - 1, 163, 5, Rgba.Hex(0xC0C0CC));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        c.FillEllipse(ix + side * 76 + 0.5f, by + 1.5f, 11f, 28f, Ink);
                        c.FillEllipse(ix + side * 76 + 0.5f, by + 1.5f, 8f, 24f, Rgba.Hex(0x3C3A48));
                        c.FillEllipse(ix + side * 76 + 0.5f, by + 1.5f, 3f, 8f, Rgba.Hex(0x8A8694));
                    }
                }
            }
            s.Front?.Invoke(c, t);
        }

        static readonly Rgba Ink = Rgba.Hex(0x140E1C);

        static PixelArenaLayers Arena(CinePlace p)
        {
            if (_arenas.TryGetValue(p, out var L)) return L;
            if (_arenas.Count > 2) _arenas.Clear(); // each arena is a few MB of pixels
            L = p == CinePlace.Dojo ? PixelArenaPainter.Paint(1, 7, ArenaVenue.Dojo)
              : p == CinePlace.Overseas ? PixelArenaPainter.Paint(1, 7, ArenaVenue.Overseas)
              : PixelArenaPainter.Paint((int)p, 7);
            return _arenas[p] = L;
        }

        static void RenderRing(PixelCanvas c, CineScene s, float t)
        {
            var L = Arena(s.Place);
            int mx = -Balance.PixelArenaMarginX, my = -Balance.PixelArenaMarginY;
            c.Clear(L.Sky);
            c.Draw(L.Background, mx, my);
            float swap = s.Crowd == 0 ? 0.7f : s.Crowd == 1 ? 0.28f : 0.18f;
            int frame = CrowdReactions.FrameIndex((CrowdMood)Math.Min(2, s.Crowd), (int)(t / swap));
            if (L.Crowd != null && L.Crowd.Length > 0) c.Draw(L.Crowd[Math.Min(frame, L.Crowd.Length - 1)], mx, my);
            c.Draw(L.RingBack, mx, my);
            c.Draw(L.RopesBack, PixelRopes.OriginX, PixelRopes.OriginY);
            Actors(c, s, t, float.MinValue, Balance.PixelRingFrontY);
            c.Draw(L.RopesFront, PixelRopes.OriginX, PixelRopes.OriginY);
            c.Draw(L.RingFront, mx, my);
            if (L.Barricade != null) c.Draw(L.Barricade, mx, my);
            Actors(c, s, t, Balance.PixelRingFrontY, float.MaxValue); // outside the ring, in front of it
            c.Draw(L.Lights, mx, my);
        }

        /// <summary>The cached sprite of a look in a pose (unknown poses fall back to idle, as in matches).</summary>
        static PixelCanvas Sprite(PixelLook look, string pose)
        {
            string key = look.Key + pose;
            if (_sprites.TryGetValue(key, out var c)) return c;
            if (_sprites.Count > 400) _sprites.Clear();
            var painted = look.Referee ? PixelRefereePoses.PaintAll(look) : null;
            if (painted != null)
            {
                foreach (var kv in painted) _sprites[look.Key + kv.Key] = kv.Value;
                return painted.TryGetValue(pose, out var r) ? r : painted[PixelRefereePoses.Idle];
            }
            // Extra poses have their own skeletons; the rest go through the match's pose-name map.
            var p = PixelPoses.Has(pose) ? PixelWrestlerPainter.PaintSkeleton(look, PixelPoses.Get(pose)) : PixelWrestlerPainter.Paint(look, pose);
            return _sprites[key] = p;
        }

        static void Actors(PixelCanvas c, CineScene s, float t, float minY, float maxY)
        {
            var order = new List<(float y, int i)>();
            for (int i = 0; i < s.Actors.Count; i++)
            {
                if (s.Actors[i].Keys.Count == 0 || t < s.Actors[i].Keys[0].T) continue;
                s.Actors[i].Sample(t, out _, out var y, out _, out _);
                if (y > minY && y <= maxY) order.Add((y, i));
            }
            order.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.i.CompareTo(b.i));
            if (_shadow == null) _shadow = PixelWrestlerPainter.Shadow();
            foreach (var (_, i) in order)
            {
                var actor = s.Actors[i];
                actor.Sample(t, out var x, out var y, out var pose, out var flip);
                int ix = (int)Math.Round(x), iy = (int)Math.Round(y);
                c.Draw(_shadow, ix - _shadow.Width / 2, iy - _shadow.Height / 2);
                var sp = Sprite(actor.Look, pose);
                if (pose == PixelCutsceneArt.ActCarry) Prop(c, _bag ?? (_bag = PixelCutsceneArt.Bag()), ix + (flip ? 7 : -7), iy - 30);
                c.Draw(sp, ix - (flip ? sp.Width - 1 - sp.OriginX : sp.OriginX), iy - sp.OriginY, flip);
                if (actor.BeltFrom >= 0f && t >= actor.BeltFrom)
                {
                    if (pose == PixelCutsceneArt.ActBeltUp)
                    {
                        PixelCutsceneArt.TopPoint(sp, out var hx, out var hy);
                        int left = ix - (flip ? sp.Width - 1 - sp.OriginX : sp.OriginX);
                        Prop(c, _belt ?? (_belt = PixelCutsceneArt.Belt()), left + (flip ? sp.Width - 1 - hx : hx), iy - sp.OriginY + hy);
                    }
                    else Belt(c, sp, pose, ix, iy, flip);
                }
                if (actor.Barbell) Barbell(c, sp, pose, ix, iy);
            }
        }

        static readonly Rgba Gold = Rgba.Hex(0xF5C842), GoldDark = Rgba.Hex(0xA87C18), Leather = Rgba.Hex(0x1C1420), Gem = Rgba.Hex(0xE0383C);

        /// <summary>Overhead when both arms are up, otherwise round the waist.</summary>
        static void Belt(PixelCanvas c, PixelCanvas sprite, string pose, int x, int feetY, bool flip)
        {
            sprite.OpaqueBounds(out _, out var top, out _, out _);
            bool up = pose.StartsWith("hands-up", StringComparison.Ordinal) || pose.StartsWith("celebrate", StringComparison.Ordinal);
            int y = up ? feetY - sprite.OriginY + top - 3 : feetY - (pose == PixelPosesExtra.Kneel ? 12 : 21);
            int half = up ? 13 : 8;
            c.FillRect(x - half, y - 1, half * 2 + 1, 4, Leather);
            c.FillEllipse(x + 0.5f, y + 1f, 6f, 4.5f, GoldDark);
            c.FillEllipse(x + 0.5f, y + 0.5f, 4.5f, 3.2f, Gold);
            c.FillRect(x, y, 1, 2, Gem);
        }

        static void Barbell(PixelCanvas c, PixelCanvas sprite, string pose, int x, int feetY)
        {
            sprite.OpaqueBounds(out _, out var top, out _, out _);
            int y = pose.StartsWith("hands-up", StringComparison.Ordinal) ? feetY - sprite.OriginY + top : feetY - 14;
            c.FillRect(x - 23, y, 47, 2, Rgba.Hex(0xC0C0CC));
            for (int side = -1; side <= 1; side += 2) { c.FillEllipse(x + side * 23 + 0.5f, y + 1f, 3.5f, 8f, Leather); c.FillEllipse(x + side * 23 + 0.5f, y + 1f, 1.5f, 4f, Rgba.Hex(0x6A6470)); }
        }

        // ------------------------------------------------------------------ effects (deterministic in t)

        static int Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return (int)((h ^ (h >> 16)) & 0x7FFFFFFF);
            }
        }

        static void Spotlight(PixelCanvas c, CineScene s, float t)
        {
            float x = Width / 2f;
            if (s.Actors.Count > 0 && s.Actors[0].Keys.Count > 0) s.Actors[0].Sample(t, out x, out _, out _, out _);
            c.FillPolygon(new[] { x - 14f, x + 14f, x + 62f, x - 62f }, new[] { 0f, 0f, 226f, 226f }, new Rgba(255, 240, 200, 26), true);
            c.FillEllipse(x, 222f, 62f, 10f, new Rgba(255, 240, 200, 40), true);
        }

        static void Effects(PixelCanvas c, CineScene s, float t)
        {
            if ((s.Fx & CineFx.Pyro) != 0)
                for (int side = 0; side < 2; side++)
                {
                    int edge = PixelLargePainter.Ready ? 34 : 92; // clear of the life-size wrestlers
                    int bx = side == 0 ? edge : Width - edge;
                    c.FillEllipse(bx, 156, 26f, 68f, new Rgba(255, 170, 60, 34), true);
                    for (int i = 0; i < 170; i++)
                    {
                        float life = (t * 1.6f + (Hash(i, side) % 1000) / 1000f) % 1f;
                        int x = bx + (int)((Hash(i, 7) % 29 - 14) * (0.3f + life));
                        int y = 208 - (int)(life * (110 + Hash(i, 3) % 70));
                        var col = life < 0.35f ? Rgba.Hex(0xFFF2B0) : life < 0.7f ? Rgba.Hex(0xF8A030) : new Rgba(200, 70, 40, 180);
                        c.FillRect(x, y, life < 0.5f ? 3 : 2, life < 0.5f ? 4 : 2, col, true);
                    }
                }
            if ((s.Fx & CineFx.Flashes) != 0)
                for (int i = 0; i < 6; i++)
                {
                    int step = (int)(t * 7f) + i * 3;
                    if (step % 4 != 0) continue;
                    int x = 30 + Hash(step, i) % (Width - 60), y = 46 + Hash(step, i + 9) % 60;
                    c.FillRect(x - 2, y, 5, 1, Rgba.White);
                    c.FillRect(x, y - 2, 1, 5, Rgba.White);
                }
            if ((s.Fx & CineFx.Confetti) != 0)
            {
                Rgba[] cols = { Gold, Gem, Rgba.Hex(0x3C6CF0), Rgba.White, Rgba.Hex(0x4CB848) };
                for (int i = 0; i < 160; i++)
                {
                    float fall = 34f + Hash(i, 1) % 40;
                    float y = (Hash(i, 2) % Height + t * fall) % (Height + 10) - 5;
                    float x = Hash(i, 3) % Width + (float)Math.Sin(t * 2.2f + i) * 7f;
                    bool wide = ((int)(t * 8f) + i) % 2 == 0;
                    c.FillRect((int)x, (int)y, wide ? 3 : 1, wide ? 2 : 3, cols[i % cols.Length]);
                }
            }
            if ((s.Fx & CineFx.Rain) != 0)
                for (int i = 0; i < 150; i++)
                {
                    int y = (int)((Hash(i, 4) % Height + t * (230f + Hash(i, 5) % 80)) % (Height + 12)) - 8;
                    int x = (Hash(i, 6) % (Width + 40)) - (int)(y * 0.18f);
                    c.Line(x, y, x - 1, y + 6, new Rgba(170, 195, 255, 110), true);
                }
        }
    }
}
