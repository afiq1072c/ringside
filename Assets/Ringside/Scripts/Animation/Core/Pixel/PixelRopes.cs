using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>The four sides of the ring's ropes (between post 0 back-left, 1 back-right, 2 front-left, 3 front-right).</summary>
    public enum RopeSide { Back = 0, Left = 1, Right = 2, Front = 3 }

    public enum RopeProfile
    {
        /// <summary>Smooth in and out (rolling under, stepping through).</summary>
        Bump,
        /// <summary>Snaps in fast, then springs back with a decaying wobble (rebound, corner hit, dive take-off).</summary>
        Hit,
        /// <summary>Eases in, holds, lets go at the end (standing on the ropes).</summary>
        Hold,
    }

    /// <summary>
    /// How a body moves the ropes during one path leg: which side, how far each rope (bottom, middle, top) is pushed
    /// outward (away from the ring) and up, over how long a stretch, with what timing. Presets cover every contact
    /// the presentation scripts (roll under, step through, rebound, dive over, climb, corner hit, springboard).
    /// </summary>
    public sealed class RopeTouch
    {
        public RopeSide Side;
        /// <summary>A corner touch (post index 0..3) flexes both sides that meet there, at the post. -1 = along <see cref="Side"/>.</summary>
        public int Corner = -1;
        /// <summary>Outward push (px) per rope: bottom, middle, top.</summary>
        public int[] Push = new int[3];
        /// <summary>Upward lift (px, negative = pressed down) per rope.</summary>
        public int[] Lift = new int[3];
        /// <summary>Half length (px) of the bent stretch of rope.</summary>
        public float Spread = 12f;
        public RopeProfile Shape = RopeProfile.Bump;

        /// <summary>Strength 0..1 (Hit can briefly go negative: the spring-back) at leg time <paramref name="t"/> in [0,1].</summary>
        public float Profile(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            switch (Shape)
            {
                case RopeProfile.Hit:
                    if (t < 0.22f) return t / 0.22f;
                    float u = (t - 0.22f) / 0.78f;
                    return (float)(Math.Cos(u * Math.PI * 3.0) * (1.0 - u));
                case RopeProfile.Hold:
                    return t < 0.2f ? t / 0.2f : t > 0.85f ? (1f - t) / 0.15f : 1f;
                default:
                    return (float)Math.Sin(t * Math.PI);
            }
        }

        static RopeTouch Make(RopeSide side, int[] push, int[] lift, float spread, RopeProfile shape, int corner = -1) =>
            new RopeTouch { Side = side, Push = push, Lift = lift, Spread = spread, Shape = shape, Corner = corner };

        /// <summary>Rolling under the bottom rope: the body lifts it as it passes.</summary>
        public static RopeTouch RollUnder(RopeSide side = RopeSide.Front) => Make(side, new[] { 1, 0, 0 }, new[] { 4, 1, 0 }, 14, RopeProfile.Bump);
        /// <summary>Stepping through: the middle rope is held up, the bottom rope pushed down with a boot.</summary>
        public static RopeTouch StepThrough(RopeSide side = RopeSide.Front) => Make(side, new[] { 1, 2, 0 }, new[] { -3, 5, 1 }, 12, RopeProfile.Bump);
        /// <summary>Running into the ropes and bouncing off: all three bow outward, then spring back.</summary>
        public static RopeTouch Rebound(RopeSide side) => Make(side, new[] { 4, 6, 6 }, new[] { 0, 0, 0 }, 22, RopeProfile.Hit);
        /// <summary>Taking off over the top rope: hands press it down, the ropes shake after.</summary>
        public static RopeTouch DiveOver(RopeSide side = RopeSide.Front) => Make(side, new[] { 0, 1, 2 }, new[] { 0, -1, -4 }, 12, RopeProfile.Hit);
        /// <summary>Climbing the turnbuckle / standing on the ropes at a corner: the ropes sag near the post.</summary>
        public static RopeTouch Climb(int corner) => Make(RopeSide.Front, new[] { 0, 1, 1 }, new[] { -1, -2, -3 }, 16, RopeProfile.Hold, corner);
        /// <summary>Whipped back-first into the turnbuckle: both sides at the corner bow out and wobble.</summary>
        public static RopeTouch CornerHit(int corner) => Make(RopeSide.Front, new[] { 2, 4, 5 }, new[] { 0, 0, 0 }, 20, RopeProfile.Hit, corner);
        /// <summary>Springboard: standing on the top rope, it dips, then flings him off.</summary>
        public static RopeTouch Springboard(RopeSide side) => Make(side, new[] { 1, 2, 3 }, new[] { 0, -2, -5 }, 16, RopeProfile.Hit);
    }

    /// <summary>One active rope contact this frame: the touch, where along the rope (screen x for front/back, y for the sides), how strong.</summary>
    public struct RopeFlex
    {
        public RopeTouch Touch;
        public float At;
        public float Amount;
        public RopeFlex(RopeTouch touch, float at, float amount) { Touch = touch; At = at; Amount = amount; }
    }

    /// <summary>
    /// The ring ropes on their own layers (pure C#): back ropes behind the wrestlers, side and front ropes in front,
    /// painted as polylines between the turnbuckles and bent by the frame's <see cref="RopeFlex"/>es (whole pixels).
    /// The canvases cover only the ring (top-left = screen px <see cref="OriginX"/>, <see cref="OriginY"/>) so a
    /// repaint per flexing frame is cheap.
    /// </summary>
    public static class PixelRopes
    {
        public static int OriginX => Balance.PixelRingCenterX - Balance.PixelRingFrontHalf - 16;
        public static int OriginY => Balance.PixelRingBackY - Balance.PixelPostHeight - 16;
        public static int Width => (Balance.PixelRingFrontHalf + 16) * 2;
        public static int Height => Balance.PixelRingFrontY - Balance.PixelRingBackY + Balance.PixelPostHeight + 32;

        /// <summary>The side that a body at screen (x, y) inside the ring is closest to (for rebounds).</summary>
        public static RopeSide NearestSide(float x, float y)
        {
            float half = PixelLayout.MatHalfAt(y) - Balance.PixelApronInset;
            float dl = x - (Balance.PixelRingCenterX - half), dr = (Balance.PixelRingCenterX + half) - x;
            float db = y - Balance.PixelRingBackY, df = Balance.PixelRingFrontY - y;
            float m = Math.Min(Math.Min(dl, dr), Math.Min(db, df) * 1.6f);
            if (m == dl) return RopeSide.Left;
            if (m == dr) return RopeSide.Right;
            return db < df ? RopeSide.Back : RopeSide.Front;
        }

        /// <summary>Screen x of the side rope (at mat level, inside face) at feet line <paramref name="y"/>.</summary>
        public static float SideRopeX(int side, float y) =>
            Balance.PixelRingCenterX + side * (PixelLayout.MatHalfAt(y) - Balance.PixelApronInset);

        static void Ends(RopeSide s, out int a, out int b)
        {
            switch (s)
            {
                case RopeSide.Back: a = 0; b = 1; break;
                case RopeSide.Left: a = 0; b = 2; break;
                case RopeSide.Right: a = 1; b = 3; break;
                default: a = 2; b = 3; break;
            }
        }

        static bool Touches(RopeTouch t, RopeSide side, out float at)
        {
            at = 0f;
            if (t.Corner < 0) return t.Side == side;
            Ends(side, out int a, out int b);
            if (t.Corner != a && t.Corner != b) return false;
            PixelLayout.PostBase(t.Corner, out int px, out int py);
            at = side == RopeSide.Front || side == RopeSide.Back ? px : py;
            return true;
        }

        /// <summary>Repaint both rope canvases (cleared first) with the given flexes (null = straight ropes).</summary>
        public static void Paint(PixelCanvas back, PixelCanvas front, Rgba rope, Rgba shade, IList<RopeFlex> flex)
        {
            back.Clear(Rgba.Clear); front.Clear(Rgba.Clear);
            Side(back, RopeSide.Back, rope, shade, flex);
            Side(front, RopeSide.Left, rope, shade, flex);
            Side(front, RopeSide.Right, rope, shade, flex);
            Side(front, RopeSide.Front, rope, shade, flex);
        }

        static void Side(PixelCanvas c, RopeSide side, Rgba rope, Rgba shade, IList<RopeFlex> flex)
        {
            Ends(side, out int a, out int b);
            PixelLayout.PostBase(a, out int ax, out int ay);
            PixelLayout.PostBase(b, out int bx, out int by);
            bool horizontal = side == RopeSide.Back || side == RopeSide.Front;
            float ox = side == RopeSide.Left ? -1 : side == RopeSide.Right ? 1 : 0, oy = side == RopeSide.Front ? 1 : side == RopeSide.Back ? -1 : 0;
            var heights = Balance.PixelRopeHeights;
            const int clip = 3; // stop at the turnbuckle pads
            for (int r = 0; r < heights.Length; r++)
            {
                int rh = heights[r];
                float len = horizontal ? Math.Abs(bx - ax) : Math.Abs(by - ay);
                int steps = Math.Max(2, (int)len);
                var pts = new List<(int x, int y, bool joined)>(steps + 1);
                bool has = false;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float x = ax + (bx - ax) * t, y = ay + (by - ay) * t;
                    float along = horizontal ? x : y;
                    if (Math.Abs(along - (horizontal ? ax : ay)) < clip || Math.Abs(along - (horizontal ? bx : by)) < clip) { has = false; continue; }
                    float push = 0f, lift = 0f;
                    if (flex != null)
                        foreach (var f in flex)
                        {
                            if (f.Touch == null || !Touches(f.Touch, side, out float cornerAt)) continue;
                            float at = f.Touch.Corner >= 0 ? cornerAt : f.At;
                            float d = Math.Abs(along - at), sp = Math.Max(1f, f.Touch.Spread);
                            if (d >= sp) continue;
                            float w = 0.5f * (1f + (float)Math.Cos(Math.PI * d / sp)) * f.Amount;
                            push += f.Touch.Push[r] * w; lift += f.Touch.Lift[r] * w;
                        }
                    int px = (int)Math.Round(x + ox * push) - OriginX;
                    int py = (int)Math.Round(y - rh + oy * push - lift) - OriginY;
                    pts.Add((px, py, has)); has = true;
                }
                // Like the static ring: the rope line, then its shade one pixel under it.
                for (int i = 1; i < pts.Count; i++) if (pts[i].joined) c.Line(pts[i - 1].x, pts[i - 1].y, pts[i].x, pts[i].y, rope);
                for (int i = 1; i < pts.Count; i++) if (pts[i].joined) c.Line(pts[i - 1].x, pts[i - 1].y + 1, pts[i].x, pts[i].y + 1, shade);
            }
        }
    }
}
