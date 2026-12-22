using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>The painted layers of one arena (all the same size; top-left = screen px (-MarginX, -MarginY)).</summary>
    public sealed class PixelArenaLayers
    {
        public int Tier;
        public ArenaVenue Venue;
        /// <summary>Walls, floor, entrance stage/curtain, ramp (furthest back).</summary>
        public PixelCanvas Background;
        /// <summary>Crowd animation frames (drawn over the background, behind the ring).</summary>
        public PixelCanvas[] Crowd;
        /// <summary>Mat, skirts, back posts and back ropes (behind the wrestlers).</summary>
        public PixelCanvas RingBack;
        /// <summary>Front posts, side and front ropes (in front of the wrestlers).</summary>
        public PixelCanvas RingFront;
        /// <summary>Light overlay (spot cones, fluorescent glow, lit ring): drawn over the wrestlers, low alpha.</summary>
        public PixelCanvas Lights;
        /// <summary>Big arena only: the titantron screen in greys, tinted with the entering wrestler's colours at runtime. Null below tier 3.</summary>
        public PixelCanvas Titantron;
        /// <summary>The front guard rail on its own layer (it shakes when someone is whipped into it). Null in the backyard.</summary>
        public PixelCanvas Barricade;
        /// <summary>Ring ropes on their own small layers (they flex): back ropes behind the wrestlers, side + front ropes in
        /// front. Top-left at screen px (<see cref="PixelRopes.OriginX"/>, <see cref="PixelRopes.OriginY"/>). Repaint with
        /// <see cref="PixelArenaPainter.PaintRopes"/>.</summary>
        public PixelCanvas RopesBack, RopesFront;
        public Rgba RopeColor, RopeShade;
        /// <summary>Clear color around the art (camera background).</summary>
        public Rgba Sky;
        public int Width => Background.Width;
        public int Height => Background.Height;
    }

    /// <summary>
    /// Paints the ring, ropes, turnbuckles, apron, entrance curtain + ramp, crowd (pixel heads, 2 animation
    /// frames) and per-tier dressing (0 backyard, 1 indie hall, 2 TV studio, 3 big arena) at PPU 16.
    /// Fixed, slightly high camera: the ring is a trapezoid (back edge narrower than the front), the
    /// whole ring and the crowd/apron edges are in view. Pure C#, deterministic per (tier, seed).
    /// </summary>
    public static partial class PixelArenaPainter
    {
        sealed class Style
        {
            public Rgba WallTop, WallBottom, Floor, FloorAlt, Mat, MatEdge, Skirt, SkirtTrim, Rope, RopeShade, Post, Pad, Ramp, RampEdge, Curtain, CurtainShade, Rail;
            public float CrowdDensity, CrowdDark;
            public int CrowdRows;
        }

        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        static int Mx => Balance.PixelArenaMarginX;
        static int My => Balance.PixelArenaMarginY;

        static Style StyleFor(int tier)
        {
            switch (tier)
            {
                case 0:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x6FB6F0), WallBottom = Rgba.Hex(0xB4E0FA), Floor = Rgba.Hex(0x58A83C), FloorAlt = Rgba.Hex(0x47902F),
                        Mat = Rgba.Hex(0x5AA8E8), MatEdge = Rgba.Hex(0x3C7FC0), Skirt = Rgba.Hex(0x2D5FA8), SkirtTrim = Rgba.Hex(0xE8E8E8),
                        Rope = Rgba.Hex(0x4CB848), RopeShade = Rgba.Hex(0x2A7A2C), Post = Rgba.Hex(0x8A5A32), Pad = Rgba.Hex(0xE04848),
                        Ramp = Rgba.Hex(0x9C7A50), RampEdge = Rgba.Hex(0x7A5A38), Curtain = Rgba.Hex(0xA8643A), CurtainShade = Rgba.Hex(0x7E4628),
                        Rail = Rgba.Hex(0x9E6C3C), CrowdDensity = 0.22f, CrowdDark = 1f, CrowdRows = 2,
                    };
                case 1:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x5A6458), WallBottom = Rgba.Hex(0x7A8270), Floor = Rgba.Hex(0xB88A52), FloorAlt = Rgba.Hex(0xA27A46),
                        Mat = Rgba.Hex(0xDCDCE2), MatEdge = Rgba.Hex(0xB2B2BC), Skirt = Rgba.Hex(0x23305E), SkirtTrim = Rgba.Hex(0xE8E8E8),
                        Rope = Rgba.Hex(0xE0383C), RopeShade = Rgba.Hex(0x9A2428), Post = Rgba.Hex(0x9A9AA8), Pad = Rgba.Hex(0x23305E),
                        Ramp = Rgba.Hex(0x3A3440), RampEdge = Rgba.Hex(0x25202C), Curtain = Rgba.Hex(0x26222E), CurtainShade = Rgba.Hex(0x16131C),
                        Rail = Rgba.Hex(0x8C8C98), CrowdDensity = 0.55f, CrowdDark = 0.85f, CrowdRows = 5,
                    };
                case 2:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x0C0B1A), WallBottom = Rgba.Hex(0x1C1A34), Floor = Rgba.Hex(0x22203A), FloorAlt = Rgba.Hex(0x1A1830),
                        Mat = Rgba.Hex(0xC4CCDE), MatEdge = Rgba.Hex(0x98A2BC), Skirt = Rgba.Hex(0x121218), SkirtTrim = Rgba.Hex(0x3C6CF0),
                        Rope = Rgba.Hex(0x3C6CF0), RopeShade = Rgba.Hex(0x24409C), Post = Rgba.Hex(0xC0C0CC), Pad = Rgba.Hex(0x3C6CF0),
                        Ramp = Rgba.Hex(0x30304A), RampEdge = Rgba.Hex(0x5A80F0), Curtain = Rgba.Hex(0x1E2450), CurtainShade = Rgba.Hex(0x121634),
                        Rail = Rgba.Hex(0x3C6CF0), CrowdDensity = 0.85f, CrowdDark = 0.45f, CrowdRows = 7,
                    };
                default:
                    return new Style
                    {
                        WallTop = Rgba.Hex(0x05050E), WallBottom = Rgba.Hex(0x120E22), Floor = Rgba.Hex(0x14121E), FloorAlt = Rgba.Hex(0x0E0C16),
                        Mat = Rgba.Hex(0xF2F2F6), MatEdge = Rgba.Hex(0xC8C8D4), Skirt = Rgba.Hex(0x9C1420), SkirtTrim = Rgba.Hex(0xF5C842),
                        Rope = Rgba.Hex(0xF5C842), RopeShade = Rgba.Hex(0xA88420), Post = Rgba.Hex(0xD8C070), Pad = Rgba.Hex(0x9C1420),
                        Ramp = Rgba.Hex(0x8C1420), RampEdge = Rgba.Hex(0xF5C842), Curtain = Rgba.Hex(0x2A0A10), CurtainShade = Rgba.Hex(0x180408),
                        Rail = Rgba.Hex(0xF5C842), CrowdDensity = 0.96f, CrowdDark = 0.34f, CrowdRows = 8,
                    };
            }
        }

        public static PixelArenaLayers Paint(int tier, int seed, ArenaVenue venue = ArenaVenue.ByTier)
        {
            tier = Math.Max(0, Math.Min(3, tier));
            // A named venue has one look at any tier, built on the small-hall layout (tier 1).
            if (venue != ArenaVenue.ByTier) tier = 1;
            var st = venue == ArenaVenue.ByTier ? StyleFor(tier) : VenueStyle(venue);
            int w = Balance.PixelRefWidth + Mx * 2, h = Balance.PixelRefHeight + My * 2;
            var L = new PixelArenaLayers
            {
                Tier = tier, Venue = venue, Sky = st.WallTop,
                Background = new PixelCanvas(w, h), Lights = new PixelCanvas(w, h), RingBack = new PixelCanvas(w, h), RingFront = new PixelCanvas(w, h),
                Crowd = NewCrowdFrames(w, h),
            };
            if (venue == ArenaVenue.ByTier)
            {
                Backdrop(L.Background, st, tier, seed);
                Stage(L.Background, st, tier);
                if (tier == 0) Backyard(L.Background, L.Crowd, seed);
                else CrowdLayer(L.Crowd, st, tier, seed);
            }
            else PaintVenueRoom(L, st, venue, seed);
            Ring(L.RingBack, L.RingFront, st, tier);
            L.RopeColor = st.Rope; L.RopeShade = st.RopeShade;
            L.RopesBack = new PixelCanvas(PixelRopes.Width, PixelRopes.Height);
            L.RopesFront = new PixelCanvas(PixelRopes.Width, PixelRopes.Height);
            PaintRopes(L, null);
            if (venue == ArenaVenue.ByTier) Dress(L, st, tier, seed);
            else DressVenue(L, venue, seed);
            // Venues get the plain rail (no hazard tape or sponsor boards), so whips into it still read.
            if (tier > 0) { L.Barricade = new PixelCanvas(w, h); FrontBarricade(L.Barricade, st, venue == ArenaVenue.ByTier ? tier : 0, seed); }
            return L;
        }

        /// <summary>Crowd frames: calm, cheer and stand, two frames each (see <see cref="CrowdReactions"/>).</summary>
        public const int CrowdFrameCount = 3 * CrowdReactions.FramesPerMood;

        static PixelCanvas[] NewCrowdFrames(int w, int h)
        {
            var f = new PixelCanvas[CrowdFrameCount];
            for (int i = 0; i < f.Length; i++) f[i] = new PixelCanvas(w, h);
            return f;
        }

        /// <summary>Share of a tier's fans who throw their hands up when the crowd cheers / get to their feet when it stands.</summary>
        static readonly float[] CheerShare = { 0.9f, 0.65f, 0.7f, 0.75f }, StandShare = { 0.6f, 0.4f, 0.5f, 0.6f };

        /// <summary>Repaint the rope layers bent by <paramref name="flex"/> (null or empty = straight).</summary>
        public static void PaintRopes(PixelArenaLayers L, IList<RopeFlex> flex) =>
            PixelRopes.Paint(L.RopesBack, L.RopesFront, L.RopeColor, L.RopeShade, flex);

        // ------------------------------------------------------------------ per-tier identity (production value escalates)

        static void Dress(PixelArenaLayers L, Style st, int tier, int seed)
        {
            var rng = new Random(seed * 7 + 11);
            var bg = L.Background; var lights = L.Lights;
            int right = Balance.PixelRefWidth + Mx;
            switch (tier)
            {
                case 0:
                {
                    // Handmade bedsheet banner on the fence, kiddie pool, trampoline.
                    Poly(bg, Rgba.Hex(0xF4F0E4), 176, 62, 300, 60, 298, 84, 178, 86);
                    Poly(bg, Rgba.Hex(0xD8D2C2), 176, 80, 300, 78, 298, 84, 178, 86);
                    int[] letters = { 186, 198, 210, 226, 238, 250, 266, 278 };
                    foreach (int lx in letters) { Rect(bg, lx, 66 + rng.Next(0, 3), 2, 9, Rgba.Hex(0xC8282C)); Rect(bg, lx + 2, 66 + rng.Next(0, 3), 4, 2, Rgba.Hex(0xC8282C)); }
                    Px(bg, 176, 62, Ink); Px(bg, 300, 60, Ink);
                    // Kiddie pool (right foreground) and a trampoline (far left).
                    bg.FillEllipse(482 + Mx, 238 + My, 22, 8, Rgba.Hex(0x2D6FD0));
                    bg.FillEllipse(482 + Mx, 237 + My, 19, 6, Rgba.Hex(0x7FD0F5));
                    for (int x = 462; x < 504; x += 6) Px(bg, x, 236 + (x / 6) % 2, Rgba.White);
                    bg.FillEllipse(-50 + Mx, 150 + My, 30, 9, Rgba.Hex(0x2A2A34));
                    bg.FillEllipse(-50 + Mx, 149 + My, 27, 7, Rgba.Hex(0x14141C));
                    for (int k = -24; k <= 24; k += 12) Ln(bg, -50 + k, 156, -50 + k, 166, Rgba.Hex(0x3A6AD8));
                    // Ringside clutter: a stack of tyres by the corner and a heap of folded chairs for the "hardcore" spots.
                    for (int t = 0; t < 3; t++)
                    {
                        bg.FillEllipse(112 + Mx + 0.5f, 214 - t * 5 + My, 8, 3.2f, Rgba.Hex(0x1A1A20));
                        bg.FillEllipse(112 + Mx + 0.5f, 213 - t * 5 + My, 5.5f, 1.8f, Rgba.Hex(0x4A4A54));
                    }
                    for (int k = 0; k < 4; k++) { Ln(bg, 362 + k * 3, 208, 366 + k * 3, 192, Rgba.Hex(0xC8C8D2)); Ln(bg, 363 + k * 3, 208, 367 + k * 3, 192, Rgba.Hex(0x7A7A88)); }
                    Rect(bg, 360, 206, 18, 2, Rgba.Hex(0x7A7A88));
                    break;
                }
                case 1:
                {
                    // Fluorescent tubes (with a soft glow), spray-painted banner, merch tables, ring announcer.
                    for (int i = 0; i < 7; i++)
                    {
                        int lx = -60 + i * 96;
                        Rect(bg, lx, 0, 30, 3, Rgba.Hex(0x3A3440)); Rect(bg, lx + 1, 1, 28, 1, Rgba.Hex(0xF2FFF6));
                        lights.FillEllipse(lx + 15 + Mx, 4 + My, 30, 10, new Rgba(220, 255, 235, 26));
                    }
                    Poly(bg, Rgba.Hex(0x1A1A1E), 192, 22, 322, 24, 320, 40, 194, 38);
                    for (int x = 200; x < 312; x += 3)
                    {
                        int y = 27 + (int)(Math.Sin(x * 0.35) * 2);
                        Rect(bg, x, y, 3, 5, (x / 18) % 2 == 0 ? Rgba.Hex(0xF2E640) : Rgba.Hex(0x44E0F0));
                    }
                    for (int k = 0; k < 6; k++) Px(bg, 204 + k * 19, 36 + k % 2, Rgba.Hex(0xF2E640)); // drips
                    foreach (int tx in new[] { -84, 452 })
                    {
                        Rect(bg, tx, 178, 44, 3, Rgba.Hex(0xE8E8EE)); Rect(bg, tx, 181, 44, 1, Rgba.Hex(0x8A8A98));
                        Ln(bg, tx + 3, 182, tx + 2, 190, Rgba.Hex(0x4A4A58)); Ln(bg, tx + 40, 182, tx + 41, 190, Rgba.Hex(0x4A4A58));
                        for (int s = 0; s < 4; s++) Rect(bg, tx + 3 + s * 10, 172, 7, 6, Shirts[(s + tx) & 7]);
                        Fan(L.Crowd, tx + 22, 176, 0.9f, rng, 1, false);
                    }
                    Announcer(L.Crowd, 392, 236, Rgba.Hex(0x1A1A22));
                    Timekeeper(bg, L.Crowd, 92, 240, rng, 1);
                    break;
                }
                case 2:
                {
                    // Spotlight cones onto the ring, TV cameras on cranes, commentary desk, LED stage screen.
                    foreach (int sx in new[] { 150, 240, 330 })
                        lights.FillPolygon(new[] { sx - 4f + Mx, sx + 4f + Mx, sx + 46f + Mx, sx - 46f + Mx }, new[] { 10f + My, 10f + My, 178f + My, 178f + My }, new Rgba(190, 210, 255, 22));
                    lights.FillEllipse(240 + Mx, 150 + My, 140, 44, new Rgba(200, 220, 255, 16));
                    Crane(bg, -70, 236, true); Crane(bg, 548, 236, false);
                    Desk(bg, L.Crowd, 402, 240, Rgba.Hex(0x3C6CF0), rng);
                    Timekeeper(bg, L.Crowd, 92, 240, rng, 2);
                    int cx = Balance.PixelCurtainX, cy = Balance.PixelCurtainY;
                    Rect(bg, cx - 34, cy - 74, 68, 18, Rgba.Hex(0x0A0A12));
                    for (int y = cy - 72; y < cy - 58; y += 2) for (int x = cx - 32; x < cx + 32; x += 2)
                        Px(bg, x, y, ((x + y) / 4) % 3 == 0 ? Rgba.Hex(0x5A8CFF) : Rgba.Hex(0x1C2C70));
                    break;
                }
                default:
                {
                    // Dimmed house, lit ring, huge stage + titantron (tinted per wrestler at runtime), upper deck with
                    // signs, timekeeper, commentary table.
                    lights.FillEllipse(240 + Mx, 150 + My, 170, 62, new Rgba(255, 236, 200, 22));
                    lights.FillEllipse(240 + Mx, 150 + My, 130, 44, new Rgba(255, 236, 200, 18));
                    int cx = Balance.PixelCurtainX, cy = Balance.PixelCurtainY;
                    Rect(bg, cx - 70, cy - 82, 140, 28, Rgba.Hex(0x22222C));
                    L.Titantron = new PixelCanvas(bg.Width, bg.Height);
                    for (int y = cy - 80; y < cy - 56; y++)
                        for (int x = cx - 68; x < cx + 68; x++)
                        {
                            int v = ((x - y) / 5) % 2 == 0 ? 255 : 170;
                            if (((x + y) % 7) == 0) v = 120;
                            Px(L.Titantron, x, y, new Rgba((byte)v, (byte)v, (byte)v));
                        }
                    // Upper deck divider + signs in the crowd.
                    Rect(bg, -Mx, 38, right + Mx, 3, Rgba.Hex(0x2A2A3A));
                    for (int i = 0; i < 14; i++)
                    {
                        int sx = rng.Next(-Mx, right), sy = rng.Next(46, 90);
                        if (sx > cx - 60 && sx < cx + 60) continue;
                        foreach (var f in L.Crowd) { Rect(f, sx - 5, sy - 6, 10, 6, Rgba.White); Rect(f, sx - 3, sy - 4, 6, 2, i % 2 == 0 ? Rgba.Hex(0xD83A3A) : Rgba.Hex(0x3A6AD8)); }
                    }
                    Desk(bg, L.Crowd, 402, 240, Rgba.Hex(0xF5C842), rng);
                    Timekeeper(bg, L.Crowd, 92, 240, rng, 3);
                    break;
                }
            }
        }

        static void Announcer(PixelCanvas[] frames, int x, int y, Rgba suit)
        {
            foreach (var c in frames)
            {
                c.FillEllipse(x + Mx + 0.5f, y + My + 0.5f, 4, 1.5f, new Rgba(0, 0, 0, 80), true);
                Rect(c, x - 2, y - 6, 2, 6, suit); Rect(c, x + 1, y - 6, 2, 6, suit);
                Rect(c, x - 3, y - 13, 7, 7, suit); Rect(c, x, y - 13, 1, 4, Rgba.White);
                Rect(c, x - 2, y - 17, 4, 4, Skins[1]); Rect(c, x - 2, y - 17, 4, 1, Hairs[3]);
                Rect(c, x + 3, y - 13, 1, 3, Skins[1]); Px(c, x + 3, y - 14, Ink);
            }
        }

        static void Crane(PixelCanvas c, int x, int y, bool left)
        {
            int dir = left ? 1 : -1;
            Rect(c, x - 6, y - 4, 12, 4, Rgba.Hex(0x2A2A34));
            Ln(c, x, y - 4, x, y - 30, Rgba.Hex(0x5A5A6A)); Ln(c, x + 1, y - 4, x + 1, y - 30, Rgba.Hex(0x3A3A4A));
            Ln(c, x - dir * 14, y - 26, x + dir * 40, y - 40, Rgba.Hex(0x7A7A8A));
            Rect(c, x + dir * 40 - 5, y - 46, 10, 7, Rgba.Hex(0x14141C)); Rect(c, x + dir * 40 + (left ? 5 : -7), y - 44, 2, 3, Rgba.Hex(0x5A8CFF));
            Px(c, x + dir * 40, y - 47, Rgba.Hex(0xFF3A3A));
        }

        static void Desk(PixelCanvas bg, PixelCanvas[] frames, int x, int y, Rgba trim, Random rng)
        {
            Fan(frames, x - 8, y - 2, 0.9f, rng, 2, false);
            Fan(frames, x + 8, y - 2, 0.9f, rng, 2, false);
            foreach (var c in frames)
            {
                Rect(c, x - 18, y - 8, 36, 8, Rgba.Hex(0x14141C)); Rect(c, x - 18, y - 8, 36, 1, trim); Rect(c, x - 14, y - 5, 28, 2, trim);
                Rect(c, x - 9, y - 12, 2, 2, Ink); Rect(c, x + 7, y - 12, 2, 2, Ink); // headsets
                Rect(c, x - 4, y - 10, 8, 2, Rgba.Hex(0x9AA0B0)); // monitor
            }
        }

        /// <summary>The timekeeper's table by the ring: indie = folding table, a stopwatch and a hand bell; TV = a desk with a timer
        /// monitor; arena = a lit desk with a big timer and the gold bell.</summary>
        static void Timekeeper(PixelCanvas bg, PixelCanvas[] frames, int x, int y, Random rng, int tier = 3)
        {
            Fan(frames, x, y - 2, 0.9f, rng, Math.Max(1, tier), false);
            var gold = Rgba.Hex(0xF5C842);
            foreach (var c in frames)
            {
                if (tier == 1)
                {
                    Rect(c, x - 9, y - 7, 18, 3, Rgba.Hex(0xE8E8EE)); Rect(c, x - 9, y - 4, 18, 1, Rgba.Hex(0x8A8A98));
                    Ln(c, x - 7, y - 3, x - 8, y, Rgba.Hex(0x4A4A58)); Ln(c, x + 7, y - 3, x + 8, y, Rgba.Hex(0x4A4A58));
                    Rect(c, x - 6, y - 9, 3, 2, Ink); Px(c, x - 5, y - 9, Rgba.White);              // stopwatch
                    c.FillEllipse(x + 5 + Mx + 0.5f, y - 9 + My, 2f, 1.6f, Rgba.Hex(0xB8B8C0));      // hand bell
                    continue;
                }
                Rect(c, x - 10, y - 7, 20, 7, Rgba.Hex(0x14141C)); Rect(c, x - 10, y - 7, 20, 1, tier == 3 ? gold : Rgba.Hex(0x3C6CF0));
                Rect(c, x - 7, y - 11, 8, 4, Ink); Rect(c, x - 6, y - 10, 6, 2, Rgba.Hex(0x1E3A18));   // timer display
                for (int k = 0; k < 3; k++) Rect(c, x - 6 + k * 2, y - 10, 1, 2, Rgba.Hex(0x58F070));
                c.FillEllipse(x + 6 + Mx + 0.5f, y - 9 + My, 2.5f, 2f, tier == 3 ? Rgba.Hex(0xE8C83A) : Rgba.Hex(0xC8C8D0)); // the bell
                if (tier == 3) { Rect(c, x - 10, y - 1, 20, 1, gold); Px(c, x + 9, y - 12, Rgba.Hex(0xFF3A3A)); }
            }
        }

        // ------------------------------------------------------------------ helpers (screen coords)

        static void Rect(PixelCanvas c, int sx, int sy, int w, int h, Rgba col) => c.FillRect(sx + Mx, sy + My, w, h, col);
        static void Px(PixelCanvas c, int sx, int sy, Rgba col) => c.Set(sx + Mx, sy + My, col);
        static void Ln(PixelCanvas c, int x0, int y0, int x1, int y1, Rgba col) => c.Line(x0 + Mx, y0 + My, x1 + Mx, y1 + My, col);
        static void Poly(PixelCanvas c, Rgba col, params float[] xy)
        {
            var xs = new float[xy.Length / 2]; var ys = new float[xy.Length / 2];
            for (int i = 0; i < xs.Length; i++) { xs[i] = xy[i * 2] + Mx; ys[i] = xy[i * 2 + 1] + My; }
            c.FillPolygon(xs, ys, col);
        }

        /// <summary>Two-color ordered dither band (top color -> bottom color).</summary>
        static void Gradient(PixelCanvas c, int y0, int y1, Rgba top, Rgba bottom)
        {
            for (int y = y0; y < y1; y++)
            {
                float t = (y - y0) / (float)Math.Max(1, y1 - y0 - 1);
                int steps = 4; float q = t * steps; int band = (int)q; float frac = q - band;
                for (int x = -Mx; x < Balance.PixelRefWidth + Mx; x++)
                {
                    bool up = ((x + y) & 1) == 0 ? frac > 0.5f : frac > 0.75f;
                    float tt = Math.Min(steps, band + (up ? 1 : 0)) / (float)steps;
                    Px(c, x, y, top.Mix(bottom, tt));
                }
            }
        }

        // ------------------------------------------------------------------ backdrop + floor

        static void Backdrop(PixelCanvas c, Style st, int tier, int seed)
        {
            var rng = new Random(seed ^ 0x5EED);
            int top = -My, wallEnd = 98, right = Balance.PixelRefWidth + Mx;
            Gradient(c, top, wallEnd, st.WallTop, st.WallBottom);
            switch (tier)
            {
                case 0:
                    // Sun, clouds, house, fence.
                    c.FillEllipse(420 + Mx, 22 + My, 11, 11, Rgba.Hex(0xFFE36A));
                    for (int i = 0; i < 5; i++)
                    {
                        int cx = 140 + i * 70 + rng.Next(-10, 10), cy = 12 + rng.Next(0, 18);
                        c.FillEllipse(cx + Mx, cy + My, 14, 4, Rgba.Hex(0xF6FBFF)); c.FillEllipse(cx + 6 + Mx, cy - 3 + My, 8, 4, Rgba.White);
                    }
                    Rect(c, 300, 18, 110, 52, Rgba.Hex(0xE8D8B4)); Poly(c, Rgba.Hex(0x9A3C30), 292, 20, 418, 20, 404, 4, 306, 4);
                    Rect(c, 318, 32, 16, 14, Rgba.Hex(0x7FB8E6)); Rect(c, 372, 32, 16, 14, Rgba.Hex(0x7FB8E6)); Rect(c, 346, 40, 14, 30, Rgba.Hex(0x8A5A32));
                    for (int x = -Mx; x < right; x += 8)
                    {
                        Rect(c, x, 58, 7, 40, (x / 8) % 2 == 0 ? Rgba.Hex(0xB0804C) : Rgba.Hex(0xA0723F));
                        Rect(c, x + 7, 58, 1, 40, Rgba.Hex(0x6E4824)); Poly(c, Rgba.Hex(0xB0804C), x, 58, x + 7, 58, x + 3.5f, 54);
                    }
                    Rect(c, -Mx, 66, right + Mx, 2, Rgba.Hex(0x6E4824)); Rect(c, -Mx, 88, right + Mx, 2, Rgba.Hex(0x6E4824));
                    break;
                case 1:
                    // Painted cinder-block wall, high windows, banner.
                    for (int y = 0; y < wallEnd; y += 6) Ln(c, -Mx, y, right, y, st.WallTop.Shade(0.8f));
                    for (int y = 0; y < wallEnd; y += 6) for (int x = (y / 6) % 2 * 8; x < right; x += 16) Ln(c, x, y, x, y + 5, st.WallTop.Shade(0.8f));
                    for (int i = 0; i < 4; i++) { Rect(c, 150 + i * 80, 6, 34, 14, Rgba.Hex(0x9CC2DE)); Rect(c, 150 + i * 80 + 16, 6, 2, 14, st.WallTop); }
                    Rect(c, 196, 24, 120, 12, Rgba.Hex(0xC82C30)); Rect(c, 200, 27, 112, 6, Rgba.Hex(0xF2E6C8));
                    for (int x = 206; x < 306; x += 6) Rect(c, x, 28, 3, 4, Rgba.Hex(0xC82C30));
                    // Bleacher steps.
                    for (int r = 0; r < 6; r++) Rect(c, -Mx, 44 + r * 9, right + Mx, 2, Rgba.Hex(0x8C8C98));
                    break;
                case 2:
                    // Lighting truss + lamps, side LED walls.
                    Rect(c, -Mx, 2, right + Mx, 5, Rgba.Hex(0x5A5A6E));
                    for (int x = -Mx; x < right; x += 6) { Ln(c, x, 2, x + 3, 6, Rgba.Hex(0x34344A)); Ln(c, x + 3, 6, x + 6, 2, Rgba.Hex(0x34344A)); }
                    for (int i = 0; i < 9; i++) { int lx = 130 + i * 30; Rect(c, lx, 7, 5, 4, Rgba.Hex(0x2A2A38)); Rect(c, lx + 1, 10, 3, 2, Rgba.Hex(0xFFF2B0)); }
                    for (int i = 0; i < 2; i++)
                    {
                        int x0 = i == 0 ? 160 : 330;
                        Rect(c, x0, 16, 70, 22, Rgba.Hex(0x0A0A12));
                        for (int y = 18; y < 36; y += 2) for (int x = x0 + 2; x < x0 + 68; x += 2) Px(c, x, y, ((x + y) / 2) % 5 == 0 ? Rgba.Hex(0x3C6CF0) : Rgba.Hex(0x1C2450));
                    }
                    break;
                default:
                    // Jumbotron, banners, spot rigs.
                    Rect(c, 186, 6, 108, 38, Rgba.Hex(0x2A2A34)); Rect(c, 189, 9, 102, 32, Rgba.Hex(0x0E0A16));
                    for (int y = 11; y < 39; y++) for (int x = 191; x < 289; x++)
                        if (((x * 3 + y * 7) % 11) == 0) Px(c, x, y, Rgba.Hex(0x9C1420));
                    Rect(c, 206, 20, 68, 10, Rgba.Hex(0xF5C842)); Rect(c, 209, 22, 62, 6, Rgba.Hex(0x9C1420));
                    for (int i = 0; i < 6; i++) { int bx = 126 + i * 44 + (i >= 3 ? 130 : 0) - (i >= 3 ? 130 : 0); if (bx > 180 && bx < 300) continue; Rect(c, bx, 4, 14, 24, i % 2 == 0 ? Rgba.Hex(0x9C1420) : Rgba.Hex(0xF5C842)); Poly(c, i % 2 == 0 ? Rgba.Hex(0x9C1420) : Rgba.Hex(0xF5C842), bx, 28, bx + 14, 28, bx + 7, 33); }
                    for (int i = 0; i < 14; i++) { int lx = 110 + i * 28; Px(c, lx, 1, Rgba.Hex(0xFFF6D0)); Px(c, lx + 1, 1, Rgba.Hex(0xFFF6D0)); }
                    break;
            }

            // Floor (from the back barricade to the bottom), with a subtle pattern.
            for (int y = wallEnd; y < Balance.PixelRefHeight + My; y++)
                for (int x = -Mx; x < right; x++)
                {
                    bool alt = tier == 0 ? rng.Next(7) == 0 : tier == 1 ? (y % 7 == 0) : ((x / 4 + y / 4) % 2 == 0 && tier == 2);
                    Px(c, x, y, alt ? st.FloorAlt : st.Floor);
                }
            if (tier >= 2)
            {
                // Mats around the ring.
                Poly(c, tier == 3 ? Rgba.Hex(0x1C1A2A) : Rgba.Hex(0x1E2C64), 82, 100, 398, 100, 420, 232, 60, 232);
            }
            // Back barricade (in front of the back crowd) and the front barricade.
            if (tier > 0)
            {
                Rect(c, -Mx, 96, right + Mx, 4, st.Rail); Rect(c, -Mx, 99, right + Mx, 1, st.Rail.Shade(0.6f));
            }
        }

        /// <summary>The front guard rail: a top rail, posts and a kick panel, between the floor and the front rows.</summary>
        static void FrontBarricade(PixelCanvas c, Style st, int tier, int seed)
        {
            int fb = Balance.PixelFrontBarricadeY, x0 = -Mx, w = Balance.PixelRefWidth + Mx * 2;
            Rect(c, x0, fb - 5, w, 9, new Rgba(0, 0, 0, 60));
            Rect(c, x0, fb - 6, w, 2, st.Rail.Lighten(0.2f));
            Rect(c, x0, fb - 4, w, 1, st.Rail.Shade(0.6f));
            for (int x = x0; x < x0 + w; x += 24) Rect(c, x, fb - 4, 2, 8, st.Rail.Shade(0.75f));
            Rect(c, x0, fb, w, 4, st.Rail); Rect(c, x0, fb + 3, w, 1, st.Rail.Shade(0.6f));
            switch (tier)
            {
                case 1: // indie hall: the rail is plain steel; a strip of hazard tape marks the fan line
                    for (int x = x0; x < x0 + w; x += 6) Rect(c, x, fb + 4, 3, 1, Rgba.Hex(0xF2E640));
                    break;
                case 2: // TV: padded barricade with sponsor panels between the posts
                    for (int x = x0 + 2; x < x0 + w - 22; x += 24)
                    {
                        int k = (x / 24 + seed) & 3;
                        Rect(c, x, fb + 4, 22, 6, new Rgba(0, 0, 0, 90)); Rect(c, x, fb + 4, 22, 5, k % 2 == 0 ? st.Pad : st.Rail.Shade(0.55f));
                        Rect(c, x + 2, fb + 6, 18, 1, Rgba.White); if (k >= 2) Rect(c, x + 6, fb + 5, 4, 3, Rgba.Hex(0xF2E640));
                    }
                    break;
                case 3: // arena: LED ad boards along the barricade
                    for (int x = x0 + 2; x < x0 + w - 22; x += 24)
                    {
                        Rect(c, x, fb + 4, 22, 5, Ink); // kept shallow so front-row heads stay visible
                        for (int lx = x + 1; lx < x + 21; lx++)
                            for (int ly = fb + 5; ly < fb + 8; ly++)
                                if (((lx * 3 + ly * 5 + (x / 24) * 7 + seed) % 5) < 2) Px(c, lx, ly, (lx / 5 + x / 24) % 2 == 0 ? Rgba.Hex(0xF5C842) : Rgba.Hex(0xE04848));
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ entrance stage + ramp

        static void Stage(PixelCanvas c, Style st, int tier)
        {
            int cx = Balance.PixelCurtainX, cy = Balance.PixelCurtainY;
            // Ramp / aisle from the stage down to ringside.
            float rx0 = cx - 13, rx1 = cx + 13, bx = Balance.PixelRampBottomX;
            int by = Balance.PixelRampBottomY;
            Poly(c, st.RampEdge, rx0 - 2, cy, rx1 + 2, cy, bx + 16, by + 4, bx - 16, by + 4);
            Poly(c, st.Ramp, rx0, cy, rx1, cy, bx + 14, by + 2, bx - 14, by + 2);
            if (tier >= 1)
            {
                // Crowd rail along both sides of the aisle.
                foreach (int side in new[] { -1, 1 })
                {
                    Ln(c, (int)(cx + side * 17), cy, (int)(bx + side * 20), by + 4, st.Rail);
                    Ln(c, (int)(cx + side * 17) + side, cy + 1, (int)(bx + side * 20) + side, by + 5, st.Rail.Shade(0.6f));
                    for (int k = 1; k <= 4; k++) { float t = k / 4f; int px = (int)(cx + side * 17 + (bx + side * 20 - cx - side * 17) * t), py = (int)(cy + (by + 4 - cy) * t); Rect(c, px, py, 1, 5, st.Rail.Shade(0.75f)); }
                }
            }
            if (tier == 3)
                for (int y = cy + 6; y < by; y += 10) { float t = (y - cy) / (float)(by - cy); int x = (int)(cx + (bx - cx) * t); Rect(c, x - 1, y, 3, 2, st.RampEdge); }
            if (tier == 0)
            {
                // Shed with a door instead of a curtain.
                Rect(c, cx - 26, cy - 46, 52, 46, Rgba.Hex(0x8C5A34)); Poly(c, Rgba.Hex(0x5C3A22), cx - 30, cy - 44, cx + 30, cy - 44, cx, cy - 58);
                for (int x = cx - 24; x < cx + 26; x += 5) Rect(c, x, cy - 44, 1, 44, Rgba.Hex(0x6E4628));
                Rect(c, cx - 9, cy - 30, 18, 30, Ink); Rect(c, cx - 8, cy - 29, 16, 29, Rgba.Hex(0x3A2414));
                return;
            }
            // Stage deck + curtain + header.
            Rect(c, cx - 36, cy - 6, 72, 8, st.RampEdge); Rect(c, cx - 36, cy - 6, 72, 2, st.RampEdge.Lighten(0.2f));
            Rect(c, cx - 30, cy - 50, 60, 44, st.Curtain);
            for (int x = cx - 30; x < cx + 30; x += 5) { Rect(c, x, cy - 50, 2, 44, st.CurtainShade); Px(c, x + 3, cy - 50, st.Curtain.Lighten(0.15f)); }
            Rect(c, cx - 2, cy - 46, 4, 40, Ink); // the split in the curtain
            Rect(c, cx - 34, cy - 56, 68, 8, tier >= 2 ? Rgba.Hex(0x0A0A12) : Rgba.Hex(0x3A3440));
            for (int x = cx - 32; x < cx + 32; x += 3) Px(c, x, cy - 52, tier == 3 ? Rgba.Hex(0xF5C842) : tier == 2 ? Rgba.Hex(0x3C6CF0) : Rgba.Hex(0xC8C8D0));
            if (tier >= 2)
            {
                // Light towers either side of the stage.
                foreach (int px in new[] { cx - 40, cx + 36 })
                {
                    Rect(c, px, cy - 58, 4, 58, Rgba.Hex(0x3A3A4A));
                    for (int y = cy - 54; y < cy - 4; y += 8) Rect(c, px, y, 4, 2, tier == 3 ? Rgba.Hex(0xFFD860) : Rgba.Hex(0x9CB8FF));
                }
            }
        }

        // ------------------------------------------------------------------ crowd

        static void CrowdLayer(PixelCanvas[] frames, Style st, int tier, int seed)
        {
            var rng = new Random(seed * 31 + tier);
            int right = Balance.PixelRefWidth + Mx;
            // Back stands: rows from the top of the stands down to the back barricade.
            int rows = st.CrowdRows;
            for (int r = 0; r < rows; r++)
            {
                int y = 94 - (rows - 1 - r) * 8; // feet row of this crowd row (front row lowest)
                if (tier == 0) y = 96 - r * 4;
                float dark = st.CrowdDark + (1f - st.CrowdDark) * (r / (float)Math.Max(1, rows - 1));
                for (int x = -Mx + 4 + (r % 2) * 4; x < right - 4; x += 8)
                {
                    if (x > Balance.PixelCurtainX - 48 && x < Balance.PixelCurtainX + 48) continue; // entrance stage
                    if (rng.NextDouble() > st.CrowdDensity) continue;
                    Fan(frames, x + rng.Next(-1, 2), y, dark, rng, tier, false);
                }
            }
            // Front rows (backs of heads) along the bottom edge, in front of the front barricade.
            if (tier > 0)
            {
                for (int r = 0; r < 2; r++)
                    for (int x = -Mx + 4 + r * 4; x < right - 2; x += 8)
                    {
                        if (rng.NextDouble() > Math.Min(1f, st.CrowdDensity + 0.15f)) continue;
                    {
                        int fx = x + rng.Next(-1, 2), fy = Balance.PixelFrontBarricadeY + 20 + r * 14;
                        if (tier >= 2 && r == 0 && ((x + 8) / 8) % 9 == 0) { Guard(frames, fx, fy); continue; }
                        Fan(frames, fx, fy, 0.55f + r * 0.1f, rng, tier, true);
                        if (tier == 1) foreach (var c in frames) ChairFromBehind(c, fx, fy);
                    }
                    }
            }
            // Camera flashes (TV + arena) on the second frame.
            if (tier >= 2)
                for (int i = 0; i < 10 + tier * 6; i++)
                {
                    int fx = rng.Next(-Mx, right), fy = rng.Next(40, 92);
                    foreach (int fi in new[] { 1, 3, 5 }) { Px(frames[fi], fx, fy, Rgba.White); Px(frames[fi], fx + 1, fy, Rgba.Hex(0xFFF6C8)); Px(frames[fi], fx, fy - 1, Rgba.Hex(0xFFF6C8)); }
                }
        }

        /// <summary>A security guard facing the crowd (back to us): black shirt, yellow band, arms crossed; he never reacts.</summary>
        static void Guard(PixelCanvas[] frames, int x, int y)
        {
            foreach (var c in frames)
            {
                Rect(c, x - 3, y - 7, 7, 7, Rgba.Hex(0x1A1A22)); Rect(c, x - 3, y - 4, 7, 1, Rgba.Hex(0xF2E640));
                Rect(c, x - 2, y - 11, 5, 4, Skins[3].Shade(0.7f)); Rect(c, x - 2, y - 11, 5, 3, Rgba.Hex(0x14141C));
                Rect(c, x - 4, y - 6, 1, 4, Rgba.Hex(0x1A1A22)); Rect(c, x + 4, y - 6, 1, 4, Rgba.Hex(0x1A1A22));
                Rect(c, x - 2, y, 2, 3, Rgba.Hex(0x14141C)); Rect(c, x + 1, y, 2, 3, Rgba.Hex(0x14141C));
            }
        }

        /// <summary>Grey folding chair seen from behind: the backrest bar across the shoulders, legs to the floor.</summary>
        static void ChairFromBehind(PixelCanvas c, int x, int y)
        {
            var metal = Rgba.Hex(0x8A8A98); var dark = Rgba.Hex(0x4A4A58);
            Rect(c, x - 4, y - 4, 8, 2, metal); Rect(c, x - 4, y - 2, 8, 1, dark);
            Rect(c, x - 4, y - 1, 1, 3, dark); Rect(c, x + 3, y - 1, 1, 3, dark);
        }

        // ------------------------------------------------------------------ backyard (small, natural crowd)

        static readonly Rgba GrassShadow = new Rgba(20, 40, 10, 90);

        static void GroundShadow(PixelCanvas c, int x, int y, int w) => c.FillEllipse(x + Mx + 0.5f, y + My + 0.5f, w / 2f, 1.6f, GrassShadow, true);

        /// <summary>
        /// Backyard show: about 20 neighbours in loose, uneven clusters around the ring: mismatched lawn chairs
        /// (folding webbed chairs, white patio chairs), coolers, a picnic table and a grill; people sitting
        /// in some chairs, a few standing at the fence and on the porch, kids sitting on the grass up front.
        /// Everyone has a ground shadow. Props go on the background; people on the animated crowd frames.
        /// </summary>
        static void Backyard(PixelCanvas bg, PixelCanvas[] frames, int seed)
        {
            var rng = new Random(seed * 17 + 3);
            int J(int v) => v + rng.Next(-3, 4);

            PicnicTable(bg, J(430), J(124));
            Grill(bg, J(470), J(156));
            Cooler(bg, J(398), J(190), Rgba.Hex(0xD83A3A));
            Cooler(bg, J(158), J(99), Rgba.Hex(0x3A6AD8));

            var seats = new List<(int x, int y, int kind, bool sit)>
            {
                (J(146), J(101), 0, true), (J(178), J(103), 1, true), (J(203), J(100), 0, false),
                (J(286), J(101), 0, true), (J(307), J(104), 1, true), (J(332), J(100), 0, true), (J(356), J(105), 1, false),
                (J(410), J(160), 0, true), (J(436), J(178), 1, true), (J(416), J(206), 0, true),
                (J(452), J(216), 1, false), (J(396), J(236), 0, true), (J(40), J(206), 1, true), (J(24), J(226), 0, true),
            };
            var webs = new[] { Rgba.Hex(0x3AB060), Rgba.Hex(0x3A6AD8), Rgba.Hex(0xE8843A), Rgba.Hex(0xD83A3A) };
            foreach (var (x, y, kind, sit) in seats)
            {
                GroundShadow(bg, x, y, 11);
                if (kind == 0) FoldingChair(bg, x, y, webs[rng.Next(webs.Length)]); else PatioChair(bg, x, y);
                if (sit) Sitter(frames, x, y, rng);
            }
            // Standing at the fence and on the porch.
            foreach (var (x, y) in new[] { (J(238), 97), (J(252), 98), (J(272), 96), (J(346), 64), (J(372), 65), (J(470), 99) })
            {
                GroundShadow(bg, x, y, 8);
                Fan(frames, x, y, 1f, rng, 0, false);
            }
            // Kids on the grass up front (backs to us), unevenly spaced.
            int kx = 128;
            for (int i = 0; i < 6; i++)
            {
                kx += rng.Next(26, 48);
                int ky = 256 + rng.Next(-4, 10);
                GroundShadow(bg, kx, ky, 9);
                Kid(frames, kx, ky, rng);
            }
        }

        static void FoldingChair(PixelCanvas c, int x, int y, Rgba web)
        {
            var frame = Rgba.Hex(0xC8C8D2); var dark = Rgba.Hex(0x7A7A88);
            Rect(c, x - 4, y - 13, 8, 8, frame);
            for (int k = 0; k < 4; k++) Rect(c, x - 3, y - 12 + k * 2, 6, 1, k % 2 == 0 ? web : Rgba.Hex(0xF2F2F2));
            Rect(c, x - 4, y - 5, 8, 2, web); Rect(c, x - 4, y - 3, 8, 1, dark);
            Ln(c, x - 4, y - 3, x - 3, y, dark); Ln(c, x + 3, y - 3, x + 2, y, dark);
        }

        static void PatioChair(PixelCanvas c, int x, int y)
        {
            var w = Rgba.Hex(0xF4F4F0); var sh = Rgba.Hex(0xBEBEC8);
            Rect(c, x - 4, y - 12, 8, 7, w); Rect(c, x - 3, y - 13, 6, 1, w); Rect(c, x - 4, y - 7, 8, 1, sh);
            Rect(c, x - 5, y - 5, 10, 2, w); Rect(c, x - 5, y - 3, 10, 1, sh);
            Rect(c, x - 5, y - 3, 1, 3, sh); Rect(c, x + 4, y - 3, 1, 3, sh);
        }

        static void Cooler(PixelCanvas c, int x, int y, Rgba body)
        {
            GroundShadow(c, x, y, 12);
            Rect(c, x - 6, y - 8, 12, 8, Ink); Rect(c, x - 5, y - 7, 10, 6, body); Rect(c, x - 5, y - 7, 10, 2, Rgba.Hex(0xF2F2F2));
            Rect(c, x - 2, y - 9, 4, 1, Ink);
        }

        static void PicnicTable(PixelCanvas c, int x, int y)
        {
            var wood = Rgba.Hex(0x9C6A3A); var dark = Rgba.Hex(0x6E4824);
            c.FillEllipse(x + Mx, y + My + 1, 18, 3, GrassShadow, true);
            Rect(c, x - 16, y - 11, 32, 4, wood); Rect(c, x - 16, y - 7, 32, 1, dark);
            Rect(c, x - 18, y - 5, 36, 2, wood);
            Ln(c, x - 12, y - 7, x - 15, y, dark); Ln(c, x + 12, y - 7, x + 15, y, dark);
            Rect(c, x - 6, y - 13, 4, 2, Rgba.Hex(0xE8C83A)); Rect(c, x + 3, y - 13, 3, 2, Rgba.Hex(0xD83A3A));
        }

        static void Grill(PixelCanvas c, int x, int y)
        {
            GroundShadow(c, x, y, 10);
            c.FillEllipse(x + Mx + 0.5f, y - 9 + My, 5, 4, Ink);
            Rect(c, x - 5, y - 10, 11, 2, Rgba.Hex(0x3A3A44));
            Ln(c, x - 3, y - 6, x - 4, y, Ink); Ln(c, x + 3, y - 6, x + 4, y, Ink);
            for (int k = 0; k < 3; k++) Px(c, x - 1 + k, y - 14 - k * 2, new Rgba(220, 220, 230, 120));
        }

        /// <summary>Someone sitting in a chair (front view). Calm frame 1: some cheer with both arms up, some bounce. Cheer: the eager
        /// ones throw their arms up; stand: they get out of the chair.</summary>
        static void Sitter(PixelCanvas[] frames, int x, int y, Random rng)
        {
            var shirt = Shirts[rng.Next(Shirts.Length)]; var skin = Skins[rng.Next(Skins.Length)]; var hair = Hairs[rng.Next(Hairs.Length)];
            var pants = rng.Next(2) == 0 ? Rgba.Hex(0x34508C) : Rgba.Hex(0x6E6458);
            int mode = rng.Next(6);
            float eager = (float)rng.NextDouble();
            for (int f = 0; f < frames.Length; f++)
            {
                var c = frames[f];
                int mood = f / CrowdReactions.FramesPerMood, ph = f % CrowdReactions.FramesPerMood;
                bool cheer = mood == 1 && eager < CheerShare[0], stand = mood == 2 && eager < StandShare[0];
                int dy = ph == 1 && (mode == 1 || cheer) ? -1 : 0;
                bool arms = (ph == 1 && mode == 0) || cheer || stand;
                int up = stand ? 4 + ph : 0;
                Rect(c, x - 3, y - 4, 6, 2, pants); Rect(c, x - 3, y - 2, 2, 2, pants); Rect(c, x + 1, y - 2, 2, 2, pants);
                if (stand) { Rect(c, x - 3, y - 8 - up + 4, 6, 4 + up - 4 + 4, pants); Rect(c, x - 3, y - 4, 2, 4, pants); Rect(c, x + 1, y - 4, 2, 4, pants); }
                Rect(c, x - 3, y - 10 + dy - up, 6, 6, shirt); Rect(c, x - 3, y - 10 + dy - up, 1, 6, shirt.Shade(0.75f));
                Rect(c, x - 2, y - 14 + dy - up, 4, 4, skin); Rect(c, x - 2, y - 14 + dy - up, 4, 1, hair);
                Px(c, x - 3, y - 13 + dy - up, Ink); Px(c, x + 2, y - 13 + dy - up, Ink); Px(c, x - 1, y - 15 + dy - up, Ink); Px(c, x, y - 15 + dy - up, Ink);
                if (arms) { Rect(c, x - 4, y - 17 - up, 1, 7, skin); Rect(c, x + 3, y - 17 - up, 1, 7, skin); }
                else { Rect(c, x - 4, y - 9 + dy, 1, 4, skin); Rect(c, x + 3, y - 9 + dy, 1, 4, skin); }
            }
        }

        /// <summary>A kid sitting cross-legged on the grass, back to the camera. Cheer: arms up; stand: jumps up and down.</summary>
        static void Kid(PixelCanvas[] frames, int x, int y, Random rng)
        {
            var shirt = Shirts[rng.Next(Shirts.Length)]; var hair = Hairs[rng.Next(Hairs.Length)]; var skin = Skins[rng.Next(Skins.Length)];
            int mode = rng.Next(3);
            float eager = (float)rng.NextDouble();
            for (int f = 0; f < frames.Length; f++)
            {
                var c = frames[f];
                int mood = f / CrowdReactions.FramesPerMood, ph = f % CrowdReactions.FramesPerMood;
                bool cheer = mood == 1 && eager < CheerShare[0], stand = mood == 2 && eager < StandShare[0];
                int dy = (ph == 1 && mode == 1) || cheer ? -ph : 0;
                if (stand) dy = -2 - 2 * ph;
                Rect(c, x - 3, y - 2, 6, 2, Rgba.Hex(0x34508C));
                if (stand) Rect(c, x - 2, y - 4 + dy, 4, 2 - dy - 2 + 2, Rgba.Hex(0x34508C));
                Rect(c, x - 2, y - 6 + dy, 4, 4, shirt);
                Rect(c, x - 2, y - 9 + dy, 4, 3, hair);
                Px(c, x - 3, y - 8 + dy, Ink); Px(c, x + 2, y - 8 + dy, Ink);
                if ((ph == 1 && mode == 0 && mood == 0) || cheer || stand) { Px(c, x - 3, y - 10 + dy, skin); Px(c, x - 3, y - 11 + dy, skin); Px(c, x + 2, y - 10 + dy, skin); Px(c, x + 2, y - 11 + dy, skin); }
            }
        }

        static readonly Rgba[] Shirts =
        {
            Rgba.Hex(0xD83A3A), Rgba.Hex(0x3A6AD8), Rgba.Hex(0xE8E8E8), Rgba.Hex(0x2E2E36), Rgba.Hex(0x3AB060), Rgba.Hex(0xE8C83A),
            Rgba.Hex(0x9A4AC8), Rgba.Hex(0xE8843A), Rgba.Hex(0x48B8C8),
        };
        static readonly Rgba[] Skins = { Rgba.Hex(0xF6CCA6), Rgba.Hex(0xE0A878), Rgba.Hex(0xB57A50), Rgba.Hex(0x8A5634), Rgba.Hex(0x5E3A24) };
        static readonly Rgba[] Hairs = { Rgba.Hex(0x2A1A10), Rgba.Hex(0x5A3A1C), Rgba.Hex(0xD8B860), Rgba.Hex(0x1A1A1A), Rgba.Hex(0x9A3A20), Rgba.Hex(0xB8B8C0) };

        /// <summary>
        /// One fan: 4x4 head + 6x5 shirt. Frames come in pairs per mood: calm (some bob up 1 px, some throw their arms up),
        /// cheer (the eager share of the tier have both hands up and bounce) and stand (the eager share are on their feet,
        /// taller, hands up, bouncing).
        /// </summary>
        static void Fan(PixelCanvas[] frames, int x, int y, float dark, Random rng, int tier, bool fromBehind, Rgba? kit = null)
        {
            var shirt = Shirts[rng.Next(Shirts.Length)];
            shirt = (kit ?? shirt).Shade(dark);
            var skin = Skins[rng.Next(Skins.Length)].Shade(dark);
            var hair = Hairs[rng.Next(Hairs.Length)].Shade(dark);
            var ink = Ink;
            int mode = rng.Next(10); // 0..3 arms up on frame 1, 4..6 bob, rest still
            float eager = (float)rng.NextDouble();
            int t = Math.Max(0, Math.Min(3, tier));
            for (int f = 0; f < frames.Length; f++)
            {
                var c = frames[f];
                int mood = f / CrowdReactions.FramesPerMood, ph = f % CrowdReactions.FramesPerMood;
                bool cheer = mood == 1 && eager < CheerShare[t], stand = mood == 2 && eager < StandShare[t];
                int dy = 0, arm = 0;
                bool arms;
                if (stand) { dy = -3 - ph; arms = true; arm = ph; }
                else if (cheer) { dy = -ph; arms = true; arm = ph; }
                else { int cp = ph; dy = cp == 1 && mode >= 4 && mode <= 6 ? -1 : 0; arms = cp == 1 && mode <= 3; }
                int by = y + dy;
                // Shirt (a standing fan's reaches down to where he was sitting).
                int shirtH = stand ? 5 - dy : 5;
                Rect(c, x - 3, by - 5, 6, shirtH, shirt);
                Rect(c, x - 3, by - 5, 1, shirtH, shirt.Shade(0.75f));
                // Head.
                Rect(c, x - 2, by - 9, 4, 4, skin);
                if (fromBehind) Rect(c, x - 2, by - 9, 4, 3, hair);
                else { Rect(c, x - 2, by - 9, 4, 1, hair); Px(c, x - 2, by - 8, hair); }
                Px(c, x - 3, by - 8, ink); Px(c, x + 2, by - 8, ink); Px(c, x - 1, by - 10, ink); Px(c, x, by - 10, ink);
                if (arms) { Rect(c, x - 4, by - 12 - arm, 1, 6 + arm, skin); Rect(c, x + 3, by - 12 - (1 - arm), 1, 6 + (1 - arm), skin); }
            }
        }

        // ------------------------------------------------------------------ ring

        /// <summary>The padded cover over a corner post, from just under the bottom rope to just over the top one.
        /// Backyard: foam pool noodle taped on; indie: plain pad; TV: pad with a stripe; arena: pad with a trim stripe and logo block.</summary>
        static void TurnbuckleCover(PixelCanvas c, int x, int y, int[] ropeH, Style st, int tier)
        {
            int lo = int.MaxValue, hi = 0;
            foreach (int rh in ropeH) { lo = Math.Min(lo, rh); hi = Math.Max(hi, rh); }
            int top = y - hi - 4, h = hi - lo + 8;
            var pad = tier == 0 ? Rgba.Hex(0x3AA0E0) : st.Pad;
            Rect(c, x - 4, top - 1, 9, h + 2, Ink);
            Rect(c, x - 3, top, 7, h, pad);
            Rect(c, x - 3, top, 1, h, pad.Lighten(0.25f));
            Rect(c, x + 3, top, 1, h, pad.Shade(0.7f));
            Rect(c, x - 3, top, 7, 1, pad.Lighten(0.15f));
            switch (tier)
            {
                case 0:
                    for (int ty = top + 3; ty < top + h - 2; ty += 6) Rect(c, x - 3, ty, 7, 1, Rgba.Hex(0xE8E0C8)); // duct tape
                    break;
                case 2:
                    Rect(c, x - 3, top + h / 2 - 1, 7, 2, Rgba.White);
                    break;
                case 3:
                    Rect(c, x - 3, top + 2, 7, 1, Rgba.Hex(0xF5C842)); Rect(c, x - 3, top + h - 3, 7, 1, Rgba.Hex(0xF5C842));
                    Rect(c, x - 2, top + h / 2 - 2, 5, 4, Rgba.Hex(0xF5C842)); Rect(c, x - 1, top + h / 2 - 1, 3, 2, pad.Shade(0.6f));
                    break;
            }
        }

        static void Ring(PixelCanvas back, PixelCanvas front, Style st, int tier)
        {
            float cx = Balance.PixelRingCenterX;
            float by = Balance.PixelRingBackY, fy = Balance.PixelRingFrontY;
            float bl = PixelLayout.MatBackLeft, br = PixelLayout.MatBackRight, fl = PixelLayout.MatFrontLeft, fr = PixelLayout.MatFrontRight;
            int sk = Balance.PixelRingSkirt;

            // Shadow on the floor around the ring.
            Poly(back, new Rgba(0, 0, 0, 70), fl - 6, fy + sk + 3, fr + 6, fy + sk + 3, fr + 2, fy + 2, fl - 2, fy + 2);
            // Side skirts (visible because the sides recede) and the front skirt.
            Poly(back, st.Skirt.Shade(0.7f), fl, fy, bl, by, bl, by + sk * 0.75f, fl, fy + sk);
            Poly(back, st.Skirt.Shade(0.7f), fr, fy, br, by, br, by + sk * 0.75f, fr, fy + sk);
            Poly(back, st.Skirt, fl, fy, fr, fy, fr, fy + sk, fl, fy + sk);
            Rect(back, (int)fl, (int)fy + sk - 4, (int)(fr - fl), 4, st.Skirt.Shade(0.8f));
            Rect(back, (int)fl, (int)fy + 1, (int)(fr - fl), 2, st.SkirtTrim);
            if (tier >= 1)
            {
                // Promotion logo panel on the skirt.
                int lw = tier == 3 ? 72 : 52;
                Rect(back, (int)cx - lw / 2, (int)fy + 7, lw, 11, st.SkirtTrim);
                Rect(back, (int)cx - lw / 2 + 2, (int)fy + 9, lw - 4, 7, st.Skirt.Shade(0.6f));
                for (int x = (int)cx - lw / 2 + 5; x < cx + lw / 2 - 5; x += 4) Rect(back, x, (int)fy + 11, 2, 3, st.SkirtTrim);
            }
            else
            {
                for (int x = (int)fl + 4; x < fr - 4; x += 12) Rect(back, x, (int)fy + 6, 6, sk - 12, Rgba.Hex(0x264E90));
                // Backyard apron: an old tarp with duct tape patches.
                foreach (int tx in new[] { (int)fl + 30, (int)cx + 20, (int)fr - 50 }) Rect(back, tx, (int)fy + 3, 16, 3, Rgba.Hex(0xB4B4BC));
                for (int x = (int)fl + 8; x < fr - 8; x += 22) Px(back, x, (int)fy + sk - 6, Rgba.Hex(0x1C3A70));
            }
            if (tier >= 2)
            {
                // Logo blocks on the side skirts and a lighting strip along the apron edge.
                foreach (int side in new[] { 0, 1 })
                {
                    float sx0 = side == 0 ? fl : fr, sx1 = side == 0 ? bl : br;
                    int mx = (int)((sx0 + sx1) / 2f), my = (int)((fy + by) / 2f);
                    Rect(back, mx - 5, my + 6, 10, 5, st.SkirtTrim); Rect(back, mx - 3, my + 7, 6, 3, st.Skirt.Shade(0.6f));
                }
                for (int x = (int)fl + 3; x < fr - 2; x += 4)
                    Px(back, x, (int)fy + sk - 2, tier == 3 ? (x / 4 % 2 == 0 ? Rgba.Hex(0xFFD860) : Rgba.Hex(0xA88420)) : (x / 4 % 2 == 0 ? Rgba.Hex(0x9CB8FF) : Rgba.Hex(0x3C6CF0)));
            }
            // Mat with an apron edge band and a darker outline.
            Poly(back, Ink, fl - 1, fy + 1, fr + 1, fy + 1, br + 1, by - 1, bl - 1, by - 1);
            Poly(back, st.MatEdge, fl, fy, fr, fy, br, by, bl, by);
            int ins = Balance.PixelApronInset;
            float ihb = Balance.PixelRingBackHalf - ins, ihf = Balance.PixelRingFrontHalf - ins;
            Poly(back, st.Mat, cx - ihf, fy - ins / 2f, cx + ihf, fy - ins / 2f, cx + ihb, by + ins / 2f, cx - ihb, by + ins / 2f);
            // Subtle mat texture: a few dithered seams + center logo.
            for (int y = (int)by + 12; y < fy - 6; y += 22)
                for (int x = (int)(cx - PixelLayout.MatHalfAt(y) + 10); x < cx + PixelLayout.MatHalfAt(y) - 10; x += 2) Px(back, x, y, st.Mat.Shade(0.93f));
            if (tier >= 2)
            {
                var logo = tier == 3 ? Rgba.Hex(0xE8D0D4) : Rgba.Hex(0xB0BAD4);
                back.FillEllipse(cx + Mx, (by + fy) / 2f + 4 + My, 30, 14, logo);
                back.FillEllipse(cx + Mx, (by + fy) / 2f + 4 + My, 24, 10, st.Mat);
            }

            // Posts: 0 BL, 1 BR (back layer), 2 FL, 3 FR (front layer). Ropes between post tops.
            int[] ropeH = Balance.PixelRopeHeights;
            int[] px = new int[4], py = new int[4];
            for (int i = 0; i < 4; i++) PixelLayout.PostBase(i, out px[i], out py[i]);
            void Post(PixelCanvas c, int i)
            {
                int ph = Balance.PixelPostHeight;
                Rect(c, px[i] - 2, py[i] - ph, 5, ph + 1, Ink);
                Rect(c, px[i] - 1, py[i] - ph + 1, 3, ph - 1, st.Post);
                Rect(c, px[i] + 1, py[i] - ph + 1, 1, ph - 1, st.Post.Shade(0.75f));
                TurnbuckleCover(c, px[i], py[i], ropeH, st, tier);
                foreach (int rh in ropeH)
                {
                    Rect(c, px[i] - 3, py[i] - rh - 2, 7, 5, Ink);
                    Rect(c, px[i] - 2, py[i] - rh - 1, 5, 3, st.Pad);
                    Px(c, px[i] - 2, py[i] - rh - 1, st.Pad.Lighten(0.3f));
                }
            }
            // The ropes themselves are their own layers (PixelRopes): they flex when bodies hit them.
            Post(back, 0); Post(back, 1);
            Post(front, 2); Post(front, 3);
            // Ring steps at the front-left corner (floor level).
            Rect(back, (int)fl - 12, (int)fy + sk - 12, 12, 12, Ink);
            Rect(back, (int)fl - 11, (int)fy + sk - 11, 10, 4, st.Post.Shade(0.8f));
            Rect(back, (int)fl - 11, (int)fy + sk - 6, 10, 5, st.Post.Shade(0.65f));
        }
    }
}
