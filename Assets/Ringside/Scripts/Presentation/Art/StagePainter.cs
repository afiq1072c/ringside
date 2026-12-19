using System;
using System.Collections.Generic;

namespace Ringside.Presentation.Art
{
    /// <summary>What an arena item does after it is placed (ArenaView animates by role).</summary>
    public enum PropRole { Static, Fan, Flash, Laser, Flicker, Pyro, Beam, Screen, FarCrowd }

    /// <summary>A sprite recipe: painted once into a canvas with the given unit bounds, pivot in units.</summary>
    public sealed class PropArt
    {
        public string Key;
        public float MinX, MinY, MaxX, MaxY, Ppu;
        public V2 Pivot;
        public Action<ArtCanvas> Paint;
        /// <summary>True for tiny gradient textures that are meant to be stretched with SX/SY.</summary>
        public bool Stretch;
    }

    /// <summary>One placed item of the stage.</summary>
    public sealed class Placement
    {
        public PropArt Art;
        public float X, Y, Rot, SX = 1f, SY = 1f;
        public Rgba Tint = Rgba.White;
        public int Order;
        public PropRole Role;
        /// <summary>Fans: atlas variant. Lights: phase seed.</summary>
        public int Variant;
        public float Param;
        public string Name = "prop";
    }

    public sealed class StageLayout
    {
        public int Tier;
        public Rgba Sky, Dust;
        public readonly List<Placement> Items = new List<Placement>();
        public int Count(PropRole r) { int n = 0; foreach (var p in Items) if (p.Role == r) n++; return n; }
    }

    /// <summary>
    /// Tier stages drawn in code in the same cartoon style as the wrestlers (thick outline, flat color, cel shade):
    /// Tier 0 sunset backyard, Tier 1 small gym, Tier 2 TV arena, Tier 3 dome. Pure layout + paint recipes;
    /// ArenaView turns them into sprites and animates fans, lights, pyro and lasers.
    /// SPRITE SWAP POINT: each PropArt recipe becomes a drawn background sprite with the same key and pivot.
    /// </summary>
    public static class StagePainter
    {
        // Sorting bands (shared with ArenaView and the wrestler sorting bases in MatchDirector).
        public const int BgOrder = -1000, CrowdOrder = -600, BackRingOrder = -60, MatOrder = -40, FrontOrder = 400;

        static Rgba Ink => CartoonPainter.Ink;
        static float Ol => Balance.ArtStageOutline;
        static float StagePpu => Balance.ArtStagePixelsPerUnit;
        static float Floor => Balance.RingFloorY;
        static float RingW => Balance.RingHalfWidth + 0.5f;

        static Paint Cel(Rgba c, float outline = -1f, float shade = 0.12f) => new Paint
        {
            Fill = c, Shade = CartoonPainter.ShadeOf(c), Ink = Ink, Outline = outline < 0 ? Ol : outline, ShadeWidth = shade,
        };

        public static Rgba Hsv(float h, float s, float v, float a = 1f)
        {
            h = ((h % 1f) + 1f) % 1f * 6f;
            int i = (int)Math.Floor(h);
            float f = h - i, p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
            switch (i % 6)
            {
                case 0: return new Rgba(v, t, p, a);
                case 1: return new Rgba(q, v, p, a);
                case 2: return new Rgba(p, v, t, a);
                case 3: return new Rgba(p, q, v, a);
                case 4: return new Rgba(t, p, v, a);
                default: return new Rgba(v, p, q, a);
            }
        }

        // ================================================================== layout entry

        public static StageLayout Build(int tier, int seed)
        {
            var L = new StageLayout { Tier = Math.Max(0, Math.Min(3, tier)) };
            var rng = new Random(seed);
            switch (L.Tier)
            {
                case 0: Backyard(L, rng); break;
                case 1: Gym(L, rng); break;
                case 2: TvArena(L, rng); break;
                default: Dome(L, rng); break;
            }
            return L;
        }

        static float R(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static Placement Put(StageLayout L, PropArt art, float x, float y, int order, PropRole role = PropRole.Static, string name = "prop")
        {
            var p = new Placement { Art = art, X = x, Y = y, Order = order, Role = role, Name = name };
            L.Items.Add(p);
            return p;
        }

        /// <summary>A stretched gradient quad (cheap big backgrounds).</summary>
        static Placement Gradient(StageLayout L, string name, float cx, float cy, float w, float h, Rgba bottom, Rgba top, int order, PropRole role = PropRole.Static)
        {
            var art = new PropArt
            {
                Key = $"grad|{K(bottom)}|{K(top)}", MinX = -0.5f, MinY = -0.5f, MaxX = 0.5f, MaxY = 0.5f, Ppu = 64f, Pivot = new V2(0, 0), Stretch = true,
                Paint = c => c.VerticalGradient(bottom, top),
            };
            var p = Put(L, art, cx, cy, order, role, name);
            p.SX = w; p.SY = h;
            return p;
        }

        static string K(Rgba c) => ((int)(c.R * 255)).ToString("X2") + ((int)(c.G * 255)).ToString("X2") + ((int)(c.B * 255)).ToString("X2") + ((int)(c.A * 255)).ToString("X2");

        /// <summary>A panel painted at its real size (outline stays even). Centered pivot.</summary>
        static PropArt PanelArt(float w, float h, Rgba color, float radius, float ppu = -1f, float shade = 0.12f)
        {
            float pad = Ol + 0.06f;
            return new PropArt
            {
                Key = $"panel|{w:0.00}|{h:0.00}|{K(color)}|{radius:0.00}|{shade:0.00}", MinX = -w / 2 - pad, MinY = -h / 2 - pad, MaxX = w / 2 + pad, MaxY = h / 2 + pad,
                Ppu = ppu > 0 ? ppu : StagePpu, Pivot = new V2(0, 0),
                Paint = c => c.Draw(Shape.RoundRect(new V2(0, 0), new V2(w / 2, h / 2), radius), Cel(color, -1f, shade)),
            };
        }

        static PropArt Art(string key, float minX, float minY, float maxX, float maxY, Action<ArtCanvas> paint, float ppu = -1f, V2 pivot = default) =>
            new PropArt { Key = key, MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY, Ppu = ppu > 0 ? ppu : StagePpu, Pivot = pivot, Paint = paint };

        // ================================================================== ring (all tiers)

        sealed class RingStyle
        {
            public Rgba Mat, Skirt, Post, Pad, Trim;
            public Rgba[] Ropes;
            public bool Logo, Noodles, Inflatable;
        }

        static void Ring(StageLayout L, RingStyle st)
        {
            float w = RingW * 2f;
            // Shadow on the floor
            Put(L, Art("ringShadow", -w / 2 - 1f, -0.5f, w / 2 + 1f, 0.5f, c => c.Draw(Shape.Ellipse(new V2(0, 0), w / 2 + 0.8f, 0.35f), Paint.Flat(new Rgba(0, 0, 0, 0.35f))), 24f), 0, Floor - 1.75f, MatOrder - 6, PropRole.Static, "ringShadow");

            // Apron / skirt
            var skirt = Art($"skirt|{K(st.Skirt)}|{K(st.Trim)}|{st.Logo}|{st.Inflatable}", -w / 2 - 0.15f, -0.75f, w / 2 + 0.15f, 0.75f, c =>
            {
                if (st.Inflatable)
                {
                    // Kiddie pool: two stacked inflatable rings with stripes.
                    for (int i = 0; i < 2; i++)
                    {
                        float y = -0.3f + i * 0.58f;
                        var tube = Shape.RoundRect(new V2(0, y), new V2(w / 2, 0.29f), 0.29f);
                        c.Draw(tube, Cel(st.Skirt, -1f, 0.14f));
                        for (float x = -w / 2 + 0.4f; x < w / 2; x += 0.9f)
                            c.Draw(Shape.Intersect(tube.Inflate(-Ol), Shape.RoundRect(new V2(x, y), new V2(0.2f, 0.4f), 0.05f)), Cel(st.Trim, 0f, 0.14f));
                        c.Draw(Shape.Intersect(tube, Shape.Ellipse(new V2(-w * 0.2f, y + 0.14f), w * 0.3f, 0.04f)), Paint.Flat(new Rgba(1, 1, 1, 0.6f)));
                    }
                    return;
                }
                var body = Shape.RoundRect(new V2(0, 0), new V2(w / 2, 0.62f), 0.1f);
                c.Draw(body, Cel(st.Skirt, -1f, 0.2f));
                // vertical fold lines
                for (float x = -w / 2 + 0.7f; x < w / 2 - 0.3f; x += 1.1f)
                    c.Draw(Shape.Intersect(body.Inflate(-Ol), Shape.Stroke(0.025f, new V2(x, 0.5f), new V2(x - 0.05f, -0.55f))), Paint.Flat(CartoonPainter.ShadeOf(st.Skirt).WithA(0.8f)));
                c.Draw(Shape.Intersect(body.Inflate(0.01f), Shape.HalfPlaneAbove(0.44f)), Cel(st.Trim, -1f, 0.04f));
                if (st.Logo)
                {
                    var star = Shape.Star(new V2(0, -0.06f), 5, 0.42f, 0.18f);
                    c.Draw(Shape.Circle(new V2(0, -0.06f), 0.5f), Cel(Ink.Tint(0.1f), Ol * 0.6f, 0f));
                    c.Draw(star, Cel(st.Trim, -1f, 0.05f));
                    for (int s = -1; s <= 1; s += 2)
                        c.Draw(Shape.RoundRect(new V2(s * 1.6f, -0.06f), new V2(0.9f, 0.08f), 0.06f), Cel(st.Trim, Ol * 0.6f, 0.02f));
                }
            });
            Put(L, skirt, 0, Floor - 1.02f, MatOrder, PropRole.Static, "apron");

            // Mat (top surface, seen edge-on)
            var mat = Art($"mat|{K(st.Mat)}", -w / 2 - 0.15f, -0.32f, w / 2 + 0.15f, 0.32f, c =>
            {
                var m = Shape.RoundRect(new V2(0, 0), new V2(w / 2 + 0.05f, 0.22f), 0.1f);
                c.Draw(m, Cel(st.Mat, -1f, 0.12f));
                c.Draw(Shape.Intersect(m.Inflate(-Ol), Shape.HalfPlaneAbove(0.1f)), Paint.Flat(st.Mat.Tint(0.35f)));
            });
            Put(L, mat, 0, Floor - 0.2f, MatOrder + 1, PropRole.Static, "mat");

            float px = RingW - 0.15f;
            // Ropes (behind wrestlers), then posts, then turnbuckle pads.
            for (int i = 0; i < 3; i++)
            {
                var rc = st.Ropes[i % st.Ropes.Length];
                float th = st.Noodles ? 0.2f : 0.12f;
                var rope = Art($"rope|{K(rc)}|{th:0.00}|{px:0.00}", -px - 0.2f, -0.2f, px + 0.2f, 0.2f, c =>
                {
                    var r = Shape.RoundRect(new V2(0, 0), new V2(px, th / 2), th / 2);
                    c.Draw(r, Cel(rc, Ol * 0.8f, th * 0.45f));
                    c.Draw(Shape.Intersect(r.Inflate(-0.015f), Shape.RoundRect(new V2(0, th * 0.18f), new V2(px - 0.1f, th * 0.1f), th * 0.1f)), Paint.Flat(rc.Tint(0.6f).WithA(0.8f)));
                });
                Put(L, rope, 0, Floor + 0.75f + i * 0.75f, BackRingOrder - 3, PropRole.Static, "rope" + i);
            }
            var post = Art($"post|{K(st.Post)}", -0.25f, -1.6f, 0.25f, 1.6f, c =>
            {
                var p = Shape.RoundRect(new V2(0, 0), new V2(0.14f, 1.48f), 0.08f);
                c.Draw(p, Cel(st.Post, -1f, 0.08f));
                c.Draw(Shape.Intersect(p.Inflate(-Ol), Shape.RoundRect(new V2(-0.05f, 0), new V2(0.025f, 1.35f), 0.02f)), Paint.Flat(st.Post.Tint(0.6f)));
            });
            var pad = Art($"pad|{K(st.Pad)}", -0.32f, -0.26f, 0.32f, 0.26f, c =>
            {
                var p = Shape.RoundRect(new V2(0, 0), new V2(0.24f, 0.18f), 0.12f);
                c.Draw(p, Cel(st.Pad, -1f, 0.08f));
                c.Draw(Shape.Intersect(p, Shape.Ellipse(new V2(-0.06f, 0.08f), 0.1f, 0.04f)), Paint.Flat(new Rgba(1, 1, 1, 0.55f)));
            });
            foreach (float sx in new[] { -px, px })
            {
                Put(L, post, sx, Floor + 1.15f, BackRingOrder - 1, PropRole.Static, "post");
                for (int i = 0; i < 3; i++) Put(L, pad, sx, Floor + 0.75f + i * 0.75f, BackRingOrder + 1, PropRole.Static, "turnbuckle");
            }
        }

        // ================================================================== crowd

        /// <summary>Near crowd rows: one Fan placement per fan (variant into the fan atlas), capped by Balance.ArtCrowdMaxFans.</summary>
        static void Fans(StageLayout L, Random rng, int rows, float baseY, float rowStep, float dark, float scale, int orderBase)
        {
            int t = L.Tier;
            float spacing = Balance.ArtCrowdSpacingByTier[t], density = Balance.ArtCrowdDensityByTier[t];
            int placed = L.Count(PropRole.Fan);
            for (int r = rows - 1; r >= 0; r--)
            {
                float y = baseY + r * rowStep;
                float rowDark = dark * (1f - r * 0.06f);
                for (float x = -17f; x <= 17f; x += spacing)
                {
                    if (rng.NextDouble() > density) continue;
                    if (placed >= Balance.ArtCrowdMaxFans) return;
                    var p = Put(L, null, x + R(rng, -0.15f, 0.15f) * spacing, y, orderBase + (rows - r) * 4, PropRole.Fan, "fan");
                    p.Variant = rng.Next(Balance.ArtCrowdVariants);
                    float k = scale * R(rng, 0.9f, 1.1f);
                    p.SX = k; p.SY = k;
                    p.Tint = new Rgba(rowDark, rowDark, rowDark);
                    p.Param = R(rng, 0f, 6.28f);
                    placed++;
                }
            }
        }

        /// <summary>The fan atlas: Balance.ArtCrowdVariants variants x (calm, cheer), 8 columns.</summary>
        public const int FanCols = 8;
        public const float FanCellW = 1.0f, FanCellH = 1.25f;
        public static int FanRows => (Balance.ArtCrowdVariants * 2 + FanCols - 1) / FanCols;

        public static ArtCanvas PaintFanAtlas()
        {
            int rows = FanRows;
            var c = new ArtCanvas(0, 0, FanCols * FanCellW, rows * FanCellH, Balance.ArtCrowdPixelsPerUnit);
            for (int v = 0; v < Balance.ArtCrowdVariants; v++)
            {
                var rng = new Random(v * 7919 + 17);
                var skin = Rgba.Lerp(new Rgba(0.98f, 0.82f, 0.68f), new Rgba(0.42f, 0.28f, 0.18f), (float)rng.NextDouble());
                var shirt = Hsv((float)rng.NextDouble(), 0.55f + 0.3f * (float)rng.NextDouble(), 0.6f + 0.35f * (float)rng.NextDouble());
                var hair = Hsv(0.07f, 0.6f, 0.15f + 0.5f * (float)rng.NextDouble());
                var prop = Hsv((float)rng.NextDouble(), 0.8f, 0.95f);
                for (int cheer = 0; cheer < 2; cheer++)
                {
                    FanCell(v, cheer == 1, out float x0, out float y0);
                    CartoonPainter.PaintFan(c, new V2(x0 + FanCellW * 0.5f, y0 + 0.16f), v, cheer == 1, skin, shirt, hair, prop);
                }
            }
            return c;
        }

        /// <summary>Bottom-left of a fan cell in atlas units; the fan's pivot is (x0 + 0.5, y0 + 0.16).</summary>
        public static void FanCell(int variant, bool cheer, out float x0, out float y0)
        {
            int idx = variant * 2 + (cheer ? 1 : 0);
            x0 = (idx % FanCols) * FanCellW;
            y0 = (idx / FanCols) * FanCellH;
        }

        /// <summary>Far crowd backdrop: rows of tiny heads on dark tiers, baked into ONE sprite.</summary>
        static void FarCrowd(StageLayout L, float y, float w, int rows, float rowH, Rgba tierColor, float dark, int order, int seed)
        {
            int perRow = Balance.ArtFarCrowdHeadsPerRow;
            float h = rows * rowH;
            var art = Art($"farCrowd|{w:0}|{rows}|{rowH:0.00}|{K(tierColor)}|{dark:0.00}|{seed}", -w / 2, -0.2f, w / 2, h + 0.3f, c =>
            {
                var rng = new Random(seed);
                for (int r = rows - 1; r >= 0; r--)
                {
                    float ry = r * rowH;
                    c.Draw(Shape.RoundRect(new V2(0, ry + rowH * 0.25f), new V2(w / 2, rowH * 0.25f), 0.02f), Paint.Flat(tierColor.Scale(1f - r * 0.04f)));
                    float step = w / perRow;
                    for (int i = 0; i < perRow; i++)
                    {
                        if (rng.NextDouble() < 0.12) continue;
                        float x = -w / 2 + (i + 0.5f) * step + R(rng, -0.3f, 0.3f) * step;
                        float k = rowH * 0.42f * R(rng, 0.85f, 1.1f);
                        float dd = dark * (1f - r * 0.05f);
                        var shirt = Hsv((float)rng.NextDouble(), 0.5f, 0.75f).Scale(dd);
                        var skin = Rgba.Lerp(new Rgba(0.98f, 0.82f, 0.68f), new Rgba(0.42f, 0.28f, 0.18f), (float)rng.NextDouble()).Scale(dd);
                        c.Draw(Shape.Ellipse(new V2(x, ry + rowH * 0.45f), k * 0.75f, k * 0.55f), new Paint { Fill = shirt, Ink = Ink, Outline = 0.02f });
                        c.Draw(Shape.Circle(new V2(x, ry + rowH * 0.45f + k * 0.75f), k * 0.48f), new Paint { Fill = skin, Ink = Ink, Outline = 0.02f });
                    }
                }
            }, 28f, new V2(0, 0));
            Put(L, art, 0, y, order, PropRole.FarCrowd, "farCrowd");
        }

        static void Flashes(StageLayout L, Random rng, int n, float yMin, float yMax)
        {
            var art = Art("flash", -0.3f, -0.3f, 0.3f, 0.3f, c =>
            {
                c.Draw(Shape.Circle(new V2(0, 0), 0.22f), Paint.Flat(new Rgba(1, 1, 1, 0.35f)));
                c.Draw(Shape.Star(new V2(0, 0), 4, 0.28f, 0.05f, 0f), Paint.Flat(Rgba.White));
            }, 64f);
            for (int i = 0; i < n; i++)
            {
                var p = Put(L, art, R(rng, -14f, 14f), R(rng, yMin, yMax), CrowdOrder + 60, PropRole.Flash, "cameraFlash");
                p.Tint = new Rgba(1, 1, 1, 0);
            }
        }

        // ================================================================== TIER 0: sunset backyard

        static void Backyard(StageLayout L, Random rng)
        {
            L.Sky = new Rgba(1f, 0.62f, 0.38f);
            L.Dust = new Rgba(0.82f, 0.74f, 0.55f);
            Gradient(L, "skyHigh", 0, 6.5f, 70, 7, new Rgba(1f, 0.55f, 0.42f), new Rgba(0.33f, 0.22f, 0.52f), BgOrder);
            Gradient(L, "skyLow", 0, 1.5f, 70, 3.02f, new Rgba(1f, 0.86f, 0.5f), new Rgba(1f, 0.55f, 0.42f), BgOrder);
            var sun = Art("sunsetSun", -1.6f, -1.6f, 1.6f, 1.6f, c =>
            {
                c.Draw(Shape.Circle(new V2(0, 0), 1.5f), Paint.Flat(new Rgba(1f, 0.92f, 0.55f, 0.35f)));
                c.Draw(Shape.Circle(new V2(0, 0), 1.05f), Cel(new Rgba(1f, 0.82f, 0.3f), -1f, 0.18f));
            });
            Put(L, sun, -5.5f, 1.4f, BgOrder + 1, PropRole.Static, "sun");
            var cloud = Art("cloud", -1.7f, -0.6f, 1.7f, 0.8f, c =>
            {
                var s = Shape.Union(Shape.Union(Shape.Circle(new V2(-0.8f, -0.05f), 0.45f), Shape.Circle(new V2(0, 0.15f), 0.62f)),
                    Shape.Union(Shape.Circle(new V2(0.85f, -0.05f), 0.45f), Shape.RoundRect(new V2(0, -0.2f), new V2(1.25f, 0.3f), 0.3f)));
                c.Draw(s, new Paint { Fill = new Rgba(1f, 0.86f, 0.82f), Shade = new Rgba(0.93f, 0.6f, 0.62f), Ink = new Rgba(0.45f, 0.22f, 0.35f), Outline = Ol, ShadeWidth = 0.2f });
            });
            for (int i = 0; i < 5; i++)
            {
                var p = Put(L, cloud, -15f + i * 7f + R(rng, -1, 1), 3.0f + R(rng, -0.3f, 0.5f), BgOrder + 2, PropRole.Static, "cloud");
                float k = R(rng, 0.7f, 1.15f); p.SX = k * (rng.NextDouble() < 0.5 ? -1 : 1); p.SY = k;
            }
            // Distant tree line silhouette
            var hills = Art("treeLine", -18f, -0.8f, 18f, 1.2f, c =>
            {
                var r2 = new Random(4);
                Shape s = Shape.RoundRect(new V2(0, -0.4f), new V2(18f, 0.4f), 0.1f);
                for (float x = -17.5f; x < 18f; x += 0.9f) s = Shape.Union(s, Shape.Circle(new V2(x, R(r2, -0.1f, 0.4f)), R(r2, 0.45f, 0.75f)));
                c.Draw(s, Paint.Flat(new Rgba(0.42f, 0.3f, 0.45f)));
            }, 20f);
            Put(L, hills, 0, -0.2f, BgOrder + 3, PropRole.Static, "treeLine");
            // House
            var house = Art("house", -3.4f, -2.6f, 3.4f, 3.0f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(1.6f, 2.2f), new V2(0.25f, 0.55f), 0.05f), Cel(new Rgba(0.6f, 0.32f, 0.26f)));
                c.Draw(Shape.RoundRect(new V2(0, -0.2f), new V2(2.9f, 2.2f), 0.08f), Cel(new Rgba(0.96f, 0.84f, 0.66f), -1f, 0.25f));
                for (float y = -2f; y < 2f; y += 0.36f) c.Draw(Shape.Stroke(0.018f, new V2(-2.8f, y), new V2(2.8f, y)), Paint.Flat(new Rgba(0.8f, 0.62f, 0.48f)));
                c.Draw(Shape.Polygon(new V2(-3.3f, 1.8f), new V2(0f, 2.9f), new V2(3.3f, 1.8f)), Cel(new Rgba(0.62f, 0.25f, 0.24f), -1f, 0.18f));
                foreach (float wx in new[] { -1.6f, 1.4f })
                {
                    c.Draw(Shape.RoundRect(new V2(wx, 0.5f), new V2(0.62f, 0.55f), 0.06f), Cel(new Rgba(1f, 0.85f, 0.45f), -1f, 0.1f));
                    c.Draw(Shape.Stroke(0.035f, new V2(wx, -0.05f), new V2(wx, 1.05f)), Paint.Flat(Ink));
                    c.Draw(Shape.Stroke(0.035f, new V2(wx - 0.62f, 0.5f), new V2(wx + 0.62f, 0.5f)), Paint.Flat(Ink));
                }
                c.Draw(Shape.RoundRect(new V2(-0.1f, -1.5f), new V2(0.45f, 0.95f), 0.08f), Cel(new Rgba(0.35f, 0.55f, 0.7f)));
            });
            Put(L, house, 8.6f, 0.9f, BgOrder + 4, PropRole.Static, "house");
            var tree = Art("tree", -1.8f, -2.4f, 1.8f, 2.4f, c =>
            {
                c.Draw(Shape.Capsule(new V2(0, -2.2f), new V2(0.05f, 0.2f), 0.28f, 0.18f), Cel(new Rgba(0.45f, 0.28f, 0.18f)));
                var foliage = Shape.Union(Shape.Union(Shape.Circle(new V2(-0.7f, 0.6f), 0.85f), Shape.Circle(new V2(0.6f, 0.7f), 0.9f)), Shape.Circle(new V2(0f, 1.3f), 0.95f));
                c.Draw(foliage, new Paint { Fill = new Rgba(0.36f, 0.6f, 0.3f), Shade = new Rgba(0.24f, 0.4f, 0.28f), Ink = Ink, Outline = Ol, ShadeWidth = 0.4f });
            });
            Put(L, tree, -9.5f, 0.2f, BgOrder + 5, PropRole.Static, "tree");

            // Neighborhood kids peeking over the fence.
            Fans(L, rng, Balance.ArtCrowdRowsByTier[0], 0.1f, 0.5f, 0.95f, 0.95f, CrowdOrder);

            // Fence: pointed planks + rails + string lights on top.
            var plank = Art("plank", -0.36f, -1.5f, 0.36f, 1.6f, c =>
            {
                var p = Shape.Polygon(new V2(-0.3f, -1.42f), new V2(0.3f, -1.42f), new V2(0.3f, 1.25f), new V2(0f, 1.52f), new V2(-0.3f, 1.25f));
                c.Draw(p, Cel(new Rgba(0.78f, 0.55f, 0.34f), -1f, 0.1f));
                c.Draw(Shape.Intersect(p.Inflate(-Ol), Shape.Stroke(0.02f, new V2(-0.08f, -1.3f), new V2(-0.12f, 0.2f), new V2(-0.06f, 1.0f))), Paint.Flat(new Rgba(0.55f, 0.36f, 0.22f)));
                c.Draw(Shape.Circle(new V2(0.12f, 0.8f), 0.04f), Paint.Flat(new Rgba(0.4f, 0.3f, 0.25f)));
                c.Draw(Shape.Circle(new V2(0.12f, -0.9f), 0.04f), Paint.Flat(new Rgba(0.4f, 0.3f, 0.25f)));
            });
            for (float x = -19f; x <= 19f; x += 0.66f)
            {
                var p = Put(L, plank, x, -1.15f, CrowdOrder + 40, PropRole.Static, "plank");
                float v = R(rng, 0.85f, 1.05f); p.Tint = new Rgba(v, v * 0.98f, v * 0.95f);
                p.SY = R(rng, 0.96f, 1.04f);
            }
            var rail = PanelArt(40f, 0.2f, new Rgba(0.55f, 0.36f, 0.22f), 0.06f, 24f);
            Put(L, rail, 0, -0.45f, CrowdOrder + 39, PropRole.Static, "rail");
            var bulb = Art("bulb", -0.14f, -0.2f, 0.14f, 0.14f, c =>
            {
                c.Draw(Shape.Circle(new V2(0, -0.05f), 0.13f), Paint.Flat(new Rgba(1, 1, 1, 0.3f)));
                c.Draw(Shape.Ellipse(new V2(0, -0.06f), 0.06f, 0.08f), new Paint { Fill = Rgba.White, Ink = Ink, Outline = 0.02f });
            }, 64f);
            var wire = Art("wire", -10f, -0.3f, 10f, 0.1f, c =>
            {
                var pts = new List<V2>();
                for (float x = -10f; x <= 10f; x += 0.25f) pts.Add(new V2(x, -0.18f * (1f - (float)Math.Pow(((x % 2.5f) + 2.5f) % 2.5f / 1.25f - 1f, 2))));
                c.Draw(Shape.Stroke(0.015f, pts.ToArray()), Paint.Flat(Ink));
            }, 32f);
            for (int s = -1; s <= 1; s += 2) Put(L, wire, s * 10f, 0.42f, CrowdOrder + 42, PropRole.Static, "wire");
            for (float x = -19f; x <= 19f; x += 1.25f)
            {
                var p = Put(L, bulb, x, 0.36f - 0.18f * (1f - (float)Math.Pow(((x % 2.5f) + 2.5f) % 2.5f / 1.25f - 1f, 2)), CrowdOrder + 43, PropRole.Flicker, "stringLight");
                p.Tint = Hsv(R(rng, 0f, 1f), 0.45f, 1f); p.Param = R(rng, 0f, 6.28f);
            }

            // Lawn
            Gradient(L, "grass", 0, -6.5f, 70, 9, new Rgba(0.25f, 0.5f, 0.24f), new Rgba(0.46f, 0.74f, 0.32f), BgOrder + 20);
            var tuft = Art("tuft", -0.3f, -0.05f, 0.3f, 0.35f, c =>
                c.Draw(Shape.Polygon(new V2(-0.25f, 0f), new V2(-0.18f, 0.28f), new V2(-0.08f, 0.08f), new V2(0f, 0.32f), new V2(0.08f, 0.08f), new V2(0.2f, 0.26f), new V2(0.25f, 0f)), Cel(new Rgba(0.32f, 0.6f, 0.26f), 0.03f, 0.04f)), 64f, new V2(0, 0));
            for (int i = 0; i < 26; i++) Put(L, tuft, R(rng, -16f, 16f), R(rng, -4.8f, -2.6f), BgOrder + 22, PropRole.Static, "tuft");

            // Kiddie-pool ring: pool-noodle ropes, 2x4 posts, pillow pads.
            Ring(L, new RingStyle
            {
                Mat = new Rgba(0.55f, 0.86f, 0.98f), Skirt = new Rgba(0.95f, 0.3f, 0.32f), Trim = Rgba.White, Post = new Rgba(0.68f, 0.48f, 0.3f),
                Pad = new Rgba(0.98f, 0.92f, 0.7f), Ropes = new[] { new Rgba(1f, 0.45f, 0.7f), new Rgba(1f, 0.88f, 0.2f), new Rgba(0.4f, 0.9f, 0.4f) },
                Noodles = true, Inflatable = true,
            });

            // Lawn chairs, a cooler and a garden gnome at ringside.
            var chair = Art("lawnChair", -0.8f, -0.1f, 0.8f, 1.5f, c =>
            {
                var frame = Paint.Flat(Ink.Tint(0.55f));
                c.Draw(Shape.Stroke(0.04f, new V2(-0.55f, 0f), new V2(0.45f, 0.62f)), frame);
                c.Draw(Shape.Stroke(0.04f, new V2(0.5f, 0f), new V2(-0.4f, 0.62f)), frame);
                var back = Shape.RoundRect(new V2(-0.42f, 0.98f), new V2(0.14f, 0.42f), 0.05f, -12f);
                var seat = Shape.RoundRect(new V2(0.02f, 0.62f), new V2(0.48f, 0.08f), 0.05f);
                c.Draw(back, Cel(new Rgba(0.25f, 0.65f, 0.9f), -1f, 0.05f));
                c.Draw(seat, Cel(new Rgba(0.25f, 0.65f, 0.9f), -1f, 0.05f));
                for (int i = 0; i < 3; i++) c.Draw(Shape.Intersect(back.Inflate(-0.03f), Shape.Stroke(0.035f, new V2(-0.7f, 0.72f + i * 0.22f), new V2(-0.1f, 0.84f + i * 0.22f))), Paint.Flat(new Rgba(1, 1, 1, 0.75f)));
            }, 64f, new V2(0, 0));
            Put(L, chair, -7.0f, -3.25f, MatOrder + 10, PropRole.Static, "lawnChair");
            var c2 = Put(L, chair, 7.3f, -3.35f, MatOrder + 10, PropRole.Static, "lawnChair"); c2.SX = -1f;
            var cooler = Art("cooler", -0.55f, -0.1f, 0.55f, 0.75f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0.3f), new V2(0.45f, 0.3f), 0.08f), Cel(new Rgba(0.9f, 0.2f, 0.2f)));
                c.Draw(Shape.RoundRect(new V2(0, 0.62f), new V2(0.48f, 0.08f), 0.06f), Cel(Rgba.White));
            }, 64f, new V2(0, 0));
            Put(L, cooler, -6.1f, -3.55f, MatOrder + 11, PropRole.Static, "cooler");
            var gnome = Art("gnome", -0.3f, -0.05f, 0.3f, 0.95f, c =>
            {
                c.Draw(Shape.Ellipse(new V2(0, 0.22f), 0.2f, 0.22f), Cel(new Rgba(0.2f, 0.45f, 0.85f)));
                c.Draw(Shape.Polygon(new V2(-0.16f, 0.5f), new V2(0.02f, 0.92f), new V2(0.16f, 0.5f)), Cel(new Rgba(0.9f, 0.2f, 0.2f)));
                c.Draw(Shape.Circle(new V2(0, 0.48f), 0.11f), Cel(new Rgba(0.98f, 0.8f, 0.68f)));
                c.Draw(Shape.Polygon(new V2(-0.12f, 0.44f), new V2(0f, 0.22f), new V2(0.12f, 0.44f)), Cel(Rgba.White, 0.03f, 0f));
            }, 64f, new V2(0, 0));
            Put(L, gnome, 6.2f, -3.7f, MatOrder + 11, PropRole.Static, "gnome");
        }

        // ================================================================== TIER 1: small gym

        static void Gym(StageLayout L, Random rng)
        {
            L.Sky = new Rgba(0.78f, 0.7f, 0.56f);
            L.Dust = new Rgba(0.9f, 0.82f, 0.68f);
            var wallC = new Rgba(0.86f, 0.8f, 0.68f);
            var wall = Art("gymWall", -20f, -4f, 20f, 6f, c =>
            {
                c.VerticalGradient(wallC.Scale(0.85f), wallC);
                for (float y = -4f; y < 6f; y += 0.5f)
                {
                    c.Draw(Shape.Stroke(0.02f, new V2(-20f, y), new V2(20f, y)), Paint.Flat(wallC.Scale(0.78f)));
                    float off = ((int)Math.Round(y * 2f) % 2 == 0) ? 0f : 0.5f;
                    for (float x = -20f + off; x < 20f; x += 1f) c.Draw(Shape.Stroke(0.02f, new V2(x, y), new V2(x, y + 0.5f)), Paint.Flat(wallC.Scale(0.78f)));
                }
                c.Draw(Shape.RoundRect(new V2(0, 0.9f), new V2(20f, 0.28f), 0f), Paint.Flat(new Rgba(0.2f, 0.33f, 0.62f)));
                c.Draw(Shape.RoundRect(new V2(0, 0.5f), new V2(20f, 0.1f), 0f), Paint.Flat(new Rgba(0.95f, 0.75f, 0.2f)));
            }, 12f, new V2(0, 0));
            Put(L, wall, 0, 1.5f, BgOrder, PropRole.Static, "wall");
            // Hanging banners
            for (int i = 0; i < 5; i++)
            {
                var col = Hsv(new[] { 0.0f, 0.6f, 0.12f, 0.33f, 0.75f }[i], 0.7f, 0.85f);
                var banner = Art($"gymBanner|{i}", -0.7f, -1.3f, 0.7f, 0.3f, c =>
                {
                    var b = Shape.Polygon(new V2(-0.55f, 0.15f), new V2(0.55f, 0.15f), new V2(0.55f, -0.9f), new V2(0f, -1.2f), new V2(-0.55f, -0.9f));
                    c.Draw(b, Cel(col, -1f, 0.1f));
                    c.Draw(Shape.Intersect(b.Inflate(-Ol), Shape.RoundRect(new V2(0, -0.1f), new V2(0.6f, 0.08f), 0f)), Paint.Flat(Rgba.White));
                    c.Draw(Shape.Star(new V2(0, -0.55f), 5, 0.26f, 0.11f), Cel(new Rgba(1f, 0.9f, 0.3f), Ol * 0.6f, 0.03f));
                    c.Draw(Shape.Stroke(0.03f, new V2(-0.62f, 0.16f), new V2(0.62f, 0.16f)), Paint.Flat(Ink));
                }, 48f, new V2(0, 0));
                Put(L, banner, -10f + i * 5f, 3.3f, BgOrder + 3, PropRole.Static, "banner");
            }
            var hoop = Art("hoop", -1.1f, -1.3f, 1.1f, 0.8f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0f), new V2(1f, 0.65f), 0.06f), Cel(Rgba.White));
                c.Draw(Shape.RoundRect(new V2(0, -0.15f), new V2(0.35f, 0.25f), 0.02f), new Paint { Fill = new Rgba(0, 0, 0, 0), Ink = new Rgba(0.9f, 0.3f, 0.15f), Outline = 0.05f });
                c.Draw(Shape.RoundRect(new V2(0, -0.6f), new V2(0.42f, 0.04f), 0.04f), Cel(new Rgba(1f, 0.45f, 0.1f), 0.03f, 0f));
                for (int i = 0; i < 5; i++) c.Draw(Shape.Stroke(0.015f, new V2(-0.38f + i * 0.19f, -0.62f), new V2(-0.28f + i * 0.14f, -1.15f)), Paint.Flat(Rgba.White));
            }, 48f);
            Put(L, hoop, 7.5f, 2.9f, BgOrder + 3, PropRole.Static, "hoop");
            var clock = Art("clock", -0.4f, -0.4f, 0.4f, 0.4f, c =>
            {
                c.Draw(Shape.Circle(new V2(0, 0), 0.32f), Cel(Rgba.White));
                c.Draw(Shape.Stroke(0.025f, new V2(0, 0), new V2(0, 0.2f)), Paint.Flat(Ink));
                c.Draw(Shape.Stroke(0.025f, new V2(0, 0), new V2(0.14f, -0.06f)), Paint.Flat(Ink));
            }, 64f);
            Put(L, clock, -6.5f, 3.2f, BgOrder + 3, PropRole.Static, "clock");
            // Fluorescent lights hanging from the ceiling (flicker).
            var tube = Art("fluorescent", -1.3f, -0.3f, 1.3f, 0.7f, c =>
            {
                c.Draw(Shape.Stroke(0.02f, new V2(-0.9f, 0.1f), new V2(-0.9f, 0.7f)), Paint.Flat(Ink));
                c.Draw(Shape.Stroke(0.02f, new V2(0.9f, 0.1f), new V2(0.9f, 0.7f)), Paint.Flat(Ink));
                c.Draw(Shape.RoundRect(new V2(0, 0.04f), new V2(1.15f, 0.12f), 0.04f), Cel(new Rgba(0.65f, 0.67f, 0.7f)));
                c.Draw(Shape.RoundRect(new V2(0, -0.1f), new V2(1.02f, 0.06f), 0.06f), new Paint { Fill = new Rgba(0.92f, 1f, 1f), Ink = Ink, Outline = 0.03f });
            }, 48f);
            var glow = Art("fluorescentGlow", -2f, -1.4f, 2f, 0.2f, c =>
                c.Draw(Shape.Polygon(new V2(-1f, 0f), new V2(1f, 0f), new V2(1.9f, -1.3f), new V2(-1.9f, -1.3f)), Paint.Flat(new Rgba(0.9f, 1f, 1f, 0.12f))), 16f, new V2(0, 0));
            for (int i = 0; i < 4; i++)
            {
                float x = -7.5f + i * 5f;
                var g = Put(L, glow, x, 3.45f, FrontOrder - 2, PropRole.Flicker, "lightGlow"); g.Param = R(rng, 0, 6.28f); g.Variant = i;
                var t = Put(L, tube, x, 3.6f, FrontOrder, PropRole.Flicker, "fluorescent"); t.Param = g.Param; t.Variant = i;
            }
            // Bleachers + fans
            var bench = PanelArt(36f, 0.26f, new Rgba(0.72f, 0.56f, 0.36f), 0.06f, 20f);
            var riser = PanelArt(36f, 0.55f, new Rgba(0.45f, 0.45f, 0.5f), 0.02f, 16f);
            for (int i = 0; i < 4; i++)
            {
                float y = -1.75f + i * 0.72f;
                Put(L, riser, 0, y - 0.32f, CrowdOrder - 12 + (3 - i) * 4, PropRole.Static, "riser");
                Put(L, bench, 0, y, CrowdOrder - 10 + (3 - i) * 4 + 1, PropRole.Static, "bench");
            }
            Fans(L, rng, Balance.ArtCrowdRowsByTier[1], -1.6f, 0.72f, 0.95f, 0.88f, CrowdOrder);
            // Gym floor
            var floor = Art("gymFloor", -20f, -4.5f, 20f, 0.2f, c =>
            {
                c.VerticalGradient(new Rgba(0.68f, 0.46f, 0.26f), new Rgba(0.86f, 0.62f, 0.36f));
                for (float y = -4.4f; y < 0f; y += 0.42f) c.Draw(Shape.Stroke(0.015f, new V2(-20f, y), new V2(20f, y)), Paint.Flat(new Rgba(0.62f, 0.42f, 0.24f)));
                c.Draw(Shape.Stroke(0.05f, new V2(-20f, -0.6f), new V2(20f, -0.6f)), Paint.Flat(new Rgba(0.95f, 0.95f, 0.95f)));
                c.Draw(Shape.Stroke(0.05f, new V2(-20f, -3.6f), new V2(20f, -3.6f)), Paint.Flat(new Rgba(0.2f, 0.33f, 0.62f)));
            }, 12f, new V2(0, 0));
            Put(L, floor, 0, -2.2f, BgOrder + 20, PropRole.Static, "floor");
            Ring(L, new RingStyle
            {
                Mat = new Rgba(0.88f, 0.88f, 0.9f), Skirt = new Rgba(0.15f, 0.22f, 0.48f), Trim = new Rgba(0.95f, 0.75f, 0.2f), Post = new Rgba(0.62f, 0.62f, 0.67f),
                Pad = new Rgba(0.9f, 0.2f, 0.2f), Ropes = new[] { new Rgba(0.9f, 0.2f, 0.2f), Rgba.White, new Rgba(0.2f, 0.4f, 0.9f) },
            });
            // Folding chairs at ringside
            var fchair = Art("foldingChair", -0.45f, -0.05f, 0.45f, 1.25f, c =>
            {
                var metal = Cel(new Rgba(0.6f, 0.62f, 0.68f), 0.04f, 0.04f);
                c.Draw(Shape.Stroke(0.035f, new V2(-0.3f, 0f), new V2(-0.25f, 1.15f)), metal);
                c.Draw(Shape.Stroke(0.035f, new V2(0.3f, 0f), new V2(0.25f, 0.55f)), metal);
                c.Draw(Shape.RoundRect(new V2(0, 0.55f), new V2(0.33f, 0.06f), 0.04f), metal);
                c.Draw(Shape.RoundRect(new V2(-0.24f, 0.95f), new V2(0.08f, 0.22f), 0.04f), metal);
            }, 64f, new V2(0, 0));
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 2; i++)
                {
                    var p = Put(L, fchair, s * (6.6f + i * 0.8f), -3.3f - i * 0.25f, MatOrder + 10 + i, PropRole.Static, "chair");
                    p.SX = -s;
                }
        }

        // ================================================================== TIER 2: TV arena

        static void TvArena(StageLayout L, Random rng)
        {
            L.Sky = new Rgba(0.07f, 0.06f, 0.13f);
            L.Dust = new Rgba(0.75f, 0.78f, 0.9f);
            Gradient(L, "dark", 0, 3f, 70, 14, new Rgba(0.1f, 0.08f, 0.2f), new Rgba(0.02f, 0.02f, 0.06f), BgOrder);
            // Entrance set: big screen with frame, side pillars.
            var set = Art("tvSet", -5.2f, -1.9f, 5.2f, 2.1f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0), new V2(5f, 1.8f), 0.12f), Cel(new Rgba(0.16f, 0.16f, 0.24f), -1f, 0.15f));
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 6; i++)
                        c.Draw(Shape.RoundRect(new V2(s * 4.3f, -1.4f + i * 0.55f), new V2(0.45f, 0.18f), 0.06f), Cel(Hsv(0.6f + i * 0.04f, 0.6f, 0.9f), Ol * 0.6f, 0.04f));
            });
            Put(L, set, 0, 2.4f, BgOrder + 2, PropRole.Static, "set");
            var screen = Art("tvScreen", -3.4f, -1.6f, 3.4f, 1.6f, c =>
            {
                var s = Shape.RoundRect(new V2(0, 0), new V2(3.2f, 1.42f), 0.08f);
                c.Draw(s, Cel(new Rgba(0.12f, 0.2f, 0.55f), -1f, 0f));
                c.Draw(Shape.Intersect(s.Inflate(-Ol), Shape.Circle(new V2(0, 0), 1.25f)), Paint.Flat(new Rgba(0.25f, 0.4f, 0.9f)));
                c.Draw(Shape.Star(new V2(0, 0), 5, 0.95f, 0.42f), Cel(new Rgba(1f, 0.82f, 0.2f), -1f, 0.12f));
                for (float y = -1.35f; y < 1.4f; y += 0.12f) c.Draw(Shape.Intersect(s.Inflate(-Ol), Shape.Stroke(0.012f, new V2(-3.2f, y), new V2(3.2f, y))), Paint.Flat(new Rgba(0, 0, 0, 0.18f)));
            });
            Put(L, screen, 0, 2.55f, BgOrder + 3, PropRole.Screen, "screen");
            FarCrowd(L, -1.1f, 36f, Balance.ArtFarCrowdRowsByTier[2], 0.42f, new Rgba(0.12f, 0.1f, 0.2f), 0.55f, CrowdOrder - 20, 22);
            // LED ribbon board in front of the far crowd.
            var ribbon = Art("ledRibbon", -18f, -0.2f, 18f, 0.2f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0), new V2(17.9f, 0.13f), 0.02f), Paint.Flat(new Rgba(0.05f, 0.05f, 0.1f)));
                for (float x = -17.5f; x < 18f; x += 1.2f) c.Draw(Shape.RoundRect(new V2(x, 0), new V2(0.5f, 0.07f), 0.03f), Paint.Flat(Hsv(x * 0.03f + 0.55f, 0.7f, 1f)));
            }, 24f);
            Put(L, ribbon, 0, -1.25f, CrowdOrder - 5, PropRole.Screen, "ribbon");
            Fans(L, rng, Balance.ArtCrowdRowsByTier[2], -1.75f, 0.55f, 0.62f, 0.82f, CrowdOrder);
            // Truss with stage lights + beams
            var truss = Art("truss", -18f, -0.25f, 18f, 0.25f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0.12f), new V2(17.9f, 0.04f), 0.03f), Cel(new Rgba(0.55f, 0.55f, 0.6f), 0.03f, 0f));
                c.Draw(Shape.RoundRect(new V2(0, -0.12f), new V2(17.9f, 0.04f), 0.03f), Cel(new Rgba(0.55f, 0.55f, 0.6f), 0.03f, 0f));
                for (float x = -17.8f; x < 17.8f; x += 0.4f) c.Draw(Shape.Stroke(0.02f, new V2(x, -0.12f), new V2(x + 0.2f, 0.12f), new V2(x + 0.4f, -0.12f)), Paint.Flat(new Rgba(0.45f, 0.45f, 0.5f)));
            }, 32f);
            Put(L, truss, 0, 4.0f, FrontOrder, PropRole.Static, "truss");
            StageLights(L, rng, Balance.ArtStageLights, 3.75f, new Rgba(1f, 0.95f, 0.7f));
            Gradient(L, "floor", 0, -6.5f, 70, 9, new Rgba(0.05f, 0.05f, 0.08f), new Rgba(0.14f, 0.13f, 0.2f), BgOrder + 20);
            Ring(L, new RingStyle
            {
                Mat = new Rgba(0.82f, 0.86f, 0.94f), Skirt = new Rgba(0.1f, 0.1f, 0.13f), Trim = new Rgba(0.25f, 0.5f, 1f), Post = new Rgba(0.75f, 0.75f, 0.8f),
                Pad = new Rgba(0.2f, 0.4f, 0.95f), Ropes = new[] { new Rgba(0.95f, 0.2f, 0.2f), Rgba.White, new Rgba(0.25f, 0.45f, 0.95f) }, Logo = true,
            });
            // TV camera rigs: a hard camera on a tripod (left) and a jib crane (right).
            var cam = Art("tvCamera", -0.9f, -0.05f, 0.9f, 1.9f, c =>
            {
                var leg = Paint.Flat(Ink.Tint(0.3f));
                c.Draw(Shape.Stroke(0.04f, new V2(0, 1.05f), new V2(-0.55f, 0f)), leg);
                c.Draw(Shape.Stroke(0.04f, new V2(0, 1.05f), new V2(0.55f, 0f)), leg);
                c.Draw(Shape.Stroke(0.04f, new V2(0, 1.05f), new V2(0.05f, 0f)), leg);
                c.Draw(Shape.RoundRect(new V2(0.05f, 1.35f), new V2(0.45f, 0.26f), 0.06f), Cel(new Rgba(0.22f, 0.22f, 0.26f)));
                c.Draw(Shape.RoundRect(new V2(0.62f, 1.38f), new V2(0.18f, 0.16f), 0.04f), Cel(new Rgba(0.15f, 0.15f, 0.18f)));
                c.Draw(Shape.Circle(new V2(-0.2f, 1.42f), 0.06f), Paint.Flat(new Rgba(1f, 0.15f, 0.15f)));
                c.Draw(Shape.RoundRect(new V2(-0.1f, 1.7f), new V2(0.22f, 0.1f), 0.03f), Cel(new Rgba(0.3f, 0.3f, 0.35f)));
            }, 48f, new V2(0, 0));
            Put(L, cam, -7.2f, -4.2f, FrontOrder + 5, PropRole.Static, "camera");
            var jib = Art("jib", -3.2f, -0.05f, 1.2f, 3.6f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0.5f), new V2(0.12f, 0.55f), 0.04f), Cel(new Rgba(0.35f, 0.35f, 0.4f)));
                c.Draw(Shape.Capsule(new V2(0.9f, 0.9f), new V2(-2.8f, 3.0f), 0.08f, 0.06f), Cel(new Rgba(0.45f, 0.45f, 0.5f), -1f, 0.03f));
                c.Draw(Shape.RoundRect(new V2(0.95f, 0.85f), new V2(0.22f, 0.2f), 0.05f), Cel(new Rgba(0.25f, 0.25f, 0.3f)));
                c.Draw(Shape.RoundRect(new V2(-2.9f, 2.85f), new V2(0.3f, 0.2f), 0.05f), Cel(new Rgba(0.2f, 0.2f, 0.24f)));
                c.Draw(Shape.Circle(new V2(-3.05f, 2.85f), 0.07f), Paint.Flat(new Rgba(1f, 0.15f, 0.15f)));
            }, 40f, new V2(0, 0));
            Put(L, jib, 9.9f, -4.7f, FrontOrder + 4, PropRole.Static, "jib");
            Flashes(L, rng, 10, -1.6f, 0.6f);
        }

        static void StageLights(StageLayout L, Random rng, int n, float y, Rgba beamColor)
        {
            var can = Art("lightCan", -0.3f, -0.35f, 0.3f, 0.3f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0), new V2(0.2f, 0.22f), 0.06f), Cel(new Rgba(0.2f, 0.2f, 0.24f)));
                c.Draw(Shape.Ellipse(new V2(0, -0.22f), 0.17f, 0.07f), new Paint { Fill = new Rgba(1f, 0.97f, 0.8f), Ink = Ink, Outline = 0.03f });
            }, 64f);
            var beam = Art($"beam|{K(beamColor)}", -1.3f, -6.2f, 1.3f, 0.1f, c =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float k = 1f - i * 0.3f;
                    c.Draw(Shape.Polygon(new V2(-0.15f * k, 0f), new V2(0.15f * k, 0f), new V2(1.2f * k, -6f), new V2(-1.2f * k, -6f)), Paint.Flat(beamColor.WithA(0.05f)));
                }
            }, 12f, new V2(0, 0));
            for (int i = 0; i < n; i++)
            {
                float x = -6f + i * 12f / Math.Max(1, n - 1);
                var b = Put(L, beam, x, y - 0.2f, FrontOrder - 1, PropRole.Beam, "beam");
                b.Rot = (x > 0 ? 1 : -1) * Math.Min(14f, Math.Abs(x) * 3f); b.Param = R(rng, 0, 6.28f);
                Put(L, can, x, y, FrontOrder + 1, PropRole.Static, "spot");
            }
        }

        // ================================================================== TIER 3: dome

        static void Dome(StageLayout L, Random rng)
        {
            L.Sky = new Rgba(0.03f, 0.03f, 0.08f);
            L.Dust = new Rgba(0.85f, 0.8f, 0.7f);
            Gradient(L, "dark", 0, 3f, 70, 14, new Rgba(0.08f, 0.06f, 0.16f), new Rgba(0.01f, 0.01f, 0.04f), BgOrder);
            // Dome ceiling ribs
            var dome = Art("domeRoof", -22f, -1f, 22f, 7.5f, c =>
            {
                var shell = Shape.Ellipse(new V2(0, -1f), 21.5f, 8f);
                c.Draw(shell, new Paint { Fill = new Rgba(0.07f, 0.07f, 0.15f), Shade = new Rgba(0.04f, 0.04f, 0.09f), Ink = new Rgba(0.2f, 0.2f, 0.35f), Outline = 0.12f, ShadeWidth = 1.2f });
                for (int i = -6; i <= 6; i++)
                    c.Draw(Shape.Intersect(shell, Shape.Stroke(0.05f, new V2(0, -1f), new V2(i * 3.6f, 7.5f))), Paint.Flat(new Rgba(0.18f, 0.18f, 0.3f)));
                for (int k = 1; k <= 3; k++)
                    c.Draw(Shape.Intersect(shell, Shape.Subtract(Shape.Ellipse(new V2(0, -1f), 21.5f - k * 4f, 8f - k * 1.6f), Shape.Ellipse(new V2(0, -1f), 21.5f - k * 4f - 0.08f, 8f - k * 1.6f - 0.08f))), Paint.Flat(new Rgba(0.18f, 0.18f, 0.3f)));
            }, 12f, new V2(0, 0));
            Put(L, dome, 0, 0f, BgOrder + 1, PropRole.Static, "dome");
            // Huge crowd tiers: three baked decks with balcony rails between.
            FarCrowd(L, 1.6f, 40f, 4, 0.3f, new Rgba(0.08f, 0.07f, 0.14f), 0.38f, BgOrder + 6, 31);
            Put(L, PanelArt(40f, 0.18f, new Rgba(0.55f, 0.1f, 0.14f), 0.04f, 20f), 0, 1.55f, BgOrder + 7, PropRole.Static, "balcony");
            FarCrowd(L, 0.0f, 40f, 4, 0.36f, new Rgba(0.1f, 0.08f, 0.16f), 0.45f, BgOrder + 8, 32);
            Put(L, PanelArt(40f, 0.2f, new Rgba(0.75f, 0.6f, 0.2f), 0.04f, 20f), 0, -0.05f, BgOrder + 9, PropRole.Static, "balcony");
            FarCrowd(L, -1.3f, 40f, Balance.ArtFarCrowdRowsByTier[3] - 6, 0.42f, new Rgba(0.12f, 0.1f, 0.18f), 0.55f, CrowdOrder - 20, 33);
            // Banners
            for (int i = 0; i < 6; i++)
            {
                var col = Hsv(i / 6f, 0.7f, 0.85f);
                var banner = Art($"domeBanner|{i}", -0.65f, -2.4f, 0.65f, 0.2f, c =>
                {
                    var b = Shape.RoundRect(new V2(0, -1.1f), new V2(0.5f, 1.15f), 0.05f);
                    c.Draw(b, Cel(col, -1f, 0.12f));
                    c.Draw(Shape.Star(new V2(0, -0.8f), 5, 0.32f, 0.14f), Cel(new Rgba(1f, 0.85f, 0.3f), Ol * 0.6f, 0.03f));
                    c.Draw(Shape.Intersect(b.Inflate(-Ol), Shape.RoundRect(new V2(0, -1.6f), new V2(0.6f, 0.1f), 0f)), Paint.Flat(Rgba.White));
                }, 40f, new V2(0, 0));
                if (i == 2 || i == 3) continue; // giant screen sits there
                Put(L, banner, -12f + i * 4.8f, 4.3f, BgOrder + 10, PropRole.Static, "banner");
            }
            // Giant screen
            var screen = Art("domeScreen", -4.4f, -1.8f, 4.4f, 1.8f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 0), new V2(4.25f, 1.65f), 0.1f), Cel(new Rgba(0.2f, 0.2f, 0.25f), -1f, 0.1f));
                var s = Shape.RoundRect(new V2(0, 0), new V2(3.95f, 1.38f), 0.06f);
                c.Draw(s, Paint.Flat(new Rgba(0.55f, 0.08f, 0.12f)));
                c.Draw(Shape.Intersect(s, Shape.Star(new V2(0, 0), 12, 3.6f, 1.6f, 0f)), Paint.Flat(new Rgba(0.8f, 0.18f, 0.18f)));
                c.Draw(Shape.Star(new V2(0, 0), 5, 1.0f, 0.44f), Cel(new Rgba(1f, 0.85f, 0.25f), -1f, 0.12f));
                for (float y = -1.3f; y < 1.4f; y += 0.12f) c.Draw(Shape.Intersect(s, Shape.Stroke(0.012f, new V2(-4f, y), new V2(4f, y))), Paint.Flat(new Rgba(0, 0, 0, 0.18f)));
            });
            Put(L, screen, 0, 2.75f, BgOrder + 12, PropRole.Screen, "screen");
            Fans(L, rng, Balance.ArtCrowdRowsByTier[3], -1.85f, 0.46f, 0.55f, 0.74f, CrowdOrder);
            // Lasers
            var laser = Art("laser", -0.12f, -9.2f, 0.12f, 0.1f, c => c.Draw(Shape.RoundRect(new V2(0, -4.55f), new V2(0.04f, 4.55f), 0.04f), Paint.Flat(new Rgba(1, 1, 1, 0.55f))), 24f, new V2(0, 0));
            for (int i = 0; i < 4; i++)
            {
                var p = Put(L, laser, -6f + i * 4f, 4.2f, FrontOrder - 2, PropRole.Laser, "laser");
                p.Tint = Hsv(0.5f + i * 0.12f, 0.9f, 1f, 0.8f); p.Variant = i;
            }
            // Pyro poles both sides of the ring, flames burst on big pops.
            var pole = Art("pyroPole", -0.3f, -0.05f, 0.3f, 2.6f, c =>
            {
                c.Draw(Shape.RoundRect(new V2(0, 1.2f), new V2(0.14f, 1.2f), 0.06f), Cel(new Rgba(0.35f, 0.35f, 0.4f)));
                c.Draw(Shape.RoundRect(new V2(0, 2.42f), new V2(0.22f, 0.1f), 0.05f), Cel(new Rgba(0.85f, 0.7f, 0.25f)));
                c.Draw(Shape.Stroke(0.03f, new V2(-0.14f, 0.5f), new V2(0.14f, 0.5f)), Paint.Flat(new Rgba(1f, 0.82f, 0.2f)));
            }, 48f, new V2(0, 0));
            var flame = Art("pyroFlame", -0.8f, -0.1f, 0.8f, 3.6f, c =>
            {
                var outer = Shape.SmoothUnion(Shape.Ellipse(new V2(0, 0.8f), 0.6f, 0.85f), Shape.Polygon(new V2(-0.45f, 1.1f), new V2(0f, 3.4f), new V2(0.45f, 1.1f)), 0.3f);
                c.Draw(outer, new Paint { Fill = new Rgba(1f, 0.45f, 0.1f), Shade = new Rgba(0.9f, 0.2f, 0.1f), Ink = Ink, Outline = Ol, ShadeWidth = 0.2f });
                var inner = Shape.SmoothUnion(Shape.Ellipse(new V2(0, 0.7f), 0.35f, 0.5f), Shape.Polygon(new V2(-0.25f, 0.9f), new V2(0f, 2.3f), new V2(0.25f, 0.9f)), 0.2f);
                c.Draw(inner, Paint.Flat(new Rgba(1f, 0.9f, 0.35f)));
            }, 40f, new V2(0, 0));
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (RingW + 1.3f);
                Put(L, pole, x, -2.9f, MatOrder - 4, PropRole.Static, "pyroPole");
                var f = Put(L, flame, x, -2.9f + 2.5f, MatOrder - 5, PropRole.Pyro, "pyro");
                f.Tint = new Rgba(1, 1, 1, 0);
            }
            Gradient(L, "floor", 0, -6.5f, 70, 9, new Rgba(0.04f, 0.03f, 0.06f), new Rgba(0.1f, 0.08f, 0.14f), BgOrder + 20);
            Ring(L, new RingStyle
            {
                Mat = new Rgba(0.97f, 0.97f, 1f), Skirt = new Rgba(0.62f, 0.08f, 0.12f), Trim = new Rgba(1f, 0.82f, 0.2f), Post = new Rgba(0.88f, 0.76f, 0.35f),
                Pad = new Rgba(1f, 0.82f, 0.2f), Ropes = new[] { new Rgba(1f, 0.82f, 0.2f), new Rgba(1f, 0.92f, 0.55f), new Rgba(1f, 0.82f, 0.2f) }, Logo = true,
            });
            StageLights(L, rng, Balance.ArtStageLights + 2, 3.9f, new Rgba(1f, 0.9f, 0.75f));
            Flashes(L, rng, 24, -1.6f, 2.2f);
        }
    }
}
