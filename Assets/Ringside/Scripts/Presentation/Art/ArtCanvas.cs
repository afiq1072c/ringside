using System;
using System.Collections.Generic;

namespace Ringside.Presentation.Art
{
    // Pure C# (no UnityEngine): the cartoon art is painted here with signed distance functions, then
    // SpriteFactory turns a canvas into a Texture2D. Keeping it engine-free lets the drawing math be
    // checked offline. Units are rig/world units; +x is the direction the wrestler faces, +y is up.

    /// <summary>Tiny 2D vector for the painter.</summary>
    public readonly struct V2
    {
        public readonly float X, Y;
        public V2(float x, float y) { X = x; Y = y; }
        public static V2 operator +(V2 a, V2 b) => new V2(a.X + b.X, a.Y + b.Y);
        public static V2 operator -(V2 a, V2 b) => new V2(a.X - b.X, a.Y - b.Y);
        public static V2 operator *(V2 a, float s) => new V2(a.X * s, a.Y * s);
        public static V2 operator *(float s, V2 a) => new V2(a.X * s, a.Y * s);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public static float Dot(V2 a, V2 b) => a.X * b.X + a.Y * b.Y;
        public V2 Rotate(float deg)
        {
            double r = deg * Math.PI / 180.0;
            float c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            return new V2(X * c - Y * s, X * s + Y * c);
        }
        public override string ToString() => $"({X:0.##},{Y:0.##})";
    }

    /// <summary>Straight-alpha RGBA in 0..1.</summary>
    public readonly struct Rgba
    {
        public readonly float R, G, B, A;
        public Rgba(float r, float g, float b, float a = 1f) { R = r; G = g; B = b; A = a; }
        public static Rgba FromArray(float[] c) => c == null || c.Length < 3 ? new Rgba(1, 0, 1) : new Rgba(c[0], c[1], c[2], c.Length > 3 ? c[3] : 1f);
        public Rgba Scale(float f) => new Rgba(Clamp(R * f), Clamp(G * f), Clamp(B * f), A);
        public Rgba WithA(float a) => new Rgba(R, G, B, a);
        public static Rgba Lerp(Rgba a, Rgba b, float t) =>
            new Rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
        /// <summary>Toward white by t.</summary>
        public Rgba Tint(float t) => Lerp(this, new Rgba(1, 1, 1, A), t);
        static float Clamp(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static readonly Rgba White = new Rgba(1, 1, 1), Clear = new Rgba(0, 0, 0, 0);
    }

    /// <summary>Signed distance in units: negative inside.</summary>
    public delegate float Sdf(V2 p);

    /// <summary>A shape: its distance function plus a conservative bounding box (units).</summary>
    public readonly struct Shape
    {
        public readonly Sdf D;
        public readonly float MinX, MinY, MaxX, MaxY;
        public Shape(Sdf d, float minX, float minY, float maxX, float maxY) { D = d; MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; }
        public bool IsValid => D != null;

        // ------------------------------------------------------------ primitives

        public static Shape Circle(V2 c, float r) =>
            new Shape(p => (p - c).Length - r, c.X - r, c.Y - r, c.X + r, c.Y + r);

        /// <summary>Approximate ellipse distance (exact on the axes, close enough elsewhere for cartoon edges).</summary>
        public static Shape Ellipse(V2 c, float rx, float ry, float rotDeg = 0f)
        {
            float m = Math.Min(rx, ry);
            float rr = Math.Max(rx, ry);
            return new Shape(p =>
            {
                var q = (p - c).Rotate(-rotDeg);
                float k0 = new V2(q.X / rx, q.Y / ry).Length;
                if (k0 < 1e-5f) return -m;
                float k1 = new V2(q.X / (rx * rx), q.Y / (ry * ry)).Length;
                return k0 * (k0 - 1f) / k1;
            }, c.X - rr, c.Y - rr, c.X + rr, c.Y + rr);
        }

        /// <summary>Rounded rectangle centred on c with half extents h and corner radius r (rotated).</summary>
        public static Shape RoundRect(V2 c, V2 h, float r, float rotDeg = 0f)
        {
            r = Math.Min(r, Math.Min(h.X, h.Y));
            float ext = new V2(h.X, h.Y).Length;
            return new Shape(p =>
            {
                var q = (p - c).Rotate(-rotDeg);
                float qx = Math.Abs(q.X) - h.X + r, qy = Math.Abs(q.Y) - h.Y + r;
                float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
                return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - r;
            }, c.X - ext, c.Y - ext, c.X + ext, c.Y + ext);
        }

        /// <summary>Capsule from a (radius ra) to b (radius rb): tapered limb.</summary>
        public static Shape Capsule(V2 a, V2 b, float ra, float rb)
        {
            var ba = b - a;
            float len2 = Math.Max(1e-6f, V2.Dot(ba, ba));
            float rmax = Math.Max(ra, rb);
            return new Shape(p =>
            {
                var pa = p - a;
                float t = V2.Dot(pa, ba) / len2;
                t = t < 0 ? 0 : t > 1 ? 1 : t;
                return (pa - ba * t).Length - (ra + (rb - ra) * t);
            }, Math.Min(a.X, b.X) - rmax, Math.Min(a.Y, b.Y) - rmax, Math.Max(a.X, b.X) + rmax, Math.Max(a.Y, b.Y) + rmax);
        }

        /// <summary>Polyline stroke (thickness = 2*r), e.g. brows, ink lines, mouths.</summary>
        public static Shape Stroke(float r, params V2[] pts)
        {
            Shape s = default;
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                var seg = Capsule(pts[i], pts[i + 1], r, r);
                s = s.IsValid ? Union(s, seg) : seg;
            }
            return s.IsValid ? s : Circle(pts[0], r);
        }

        /// <summary>Simple polygon (any winding, may be concave).</summary>
        public static Shape Polygon(params V2[] v)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var q in v) { minX = Math.Min(minX, q.X); minY = Math.Min(minY, q.Y); maxX = Math.Max(maxX, q.X); maxY = Math.Max(maxY, q.Y); }
            var pts = (V2[])v.Clone();
            return new Shape(p =>
            {
                float d = V2.Dot(p - pts[0], p - pts[0]);
                float s = 1f;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i, i++)
                {
                    var e = pts[j] - pts[i];
                    var w = p - pts[i];
                    float t = V2.Dot(w, e) / Math.Max(1e-8f, V2.Dot(e, e));
                    t = t < 0 ? 0 : t > 1 ? 1 : t;
                    var b = w - e * t;
                    d = Math.Min(d, V2.Dot(b, b));
                    bool c1 = p.Y >= pts[i].Y, c2 = p.Y < pts[j].Y, c3 = e.X * w.Y > e.Y * w.X;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * (float)Math.Sqrt(d);
            }, minX, minY, maxX, maxY);
        }

        /// <summary>N-point star (burst) centred on c.</summary>
        public static Shape Star(V2 c, int points, float rOuter, float rInner, float rotDeg = 90f)
        {
            var v = new V2[points * 2];
            for (int i = 0; i < v.Length; i++)
            {
                float r = i % 2 == 0 ? rOuter : rInner;
                double a = (rotDeg + i * 180.0 / points) * Math.PI / 180.0;
                v[i] = c + new V2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
            }
            return Polygon(v);
        }

        public static Shape HalfPlaneBelow(float y) => new Shape(p => p.Y - y, -1e4f, -1e4f, 1e4f, 1e4f);
        public static Shape HalfPlaneAbove(float y) => new Shape(p => y - p.Y, -1e4f, -1e4f, 1e4f, 1e4f);

        // ------------------------------------------------------------ combinators

        public static Shape Union(Shape a, Shape b) =>
            new Shape(p => Math.Min(a.D(p), b.D(p)), Math.Min(a.MinX, b.MinX), Math.Min(a.MinY, b.MinY), Math.Max(a.MaxX, b.MaxX), Math.Max(a.MaxY, b.MaxY));

        /// <summary>Smooth union (soft blend radius k): organic torsos, fists.</summary>
        public static Shape SmoothUnion(Shape a, Shape b, float k) =>
            new Shape(p =>
            {
                float da = a.D(p), db = b.D(p);
                float h = Math.Max(k - Math.Abs(da - db), 0f) / k;
                return Math.Min(da, db) - h * h * k * 0.25f;
            }, Math.Min(a.MinX, b.MinX) - k, Math.Min(a.MinY, b.MinY) - k, Math.Max(a.MaxX, b.MaxX) + k, Math.Max(a.MaxY, b.MaxY) + k);

        /// <summary>Intersection: bounds of a clipped by b.</summary>
        public static Shape Intersect(Shape a, Shape b) =>
            new Shape(p => Math.Max(a.D(p), b.D(p)), Math.Max(a.MinX, b.MinX), Math.Max(a.MinY, b.MinY), Math.Min(a.MaxX, b.MaxX), Math.Min(a.MaxY, b.MaxY));

        public static Shape Subtract(Shape a, Shape b) =>
            new Shape(p => Math.Max(a.D(p), -b.D(p)), a.MinX, a.MinY, a.MaxX, a.MaxY);

        /// <summary>Grow (r &gt; 0) or shrink the shape.</summary>
        public Shape Inflate(float r)
        {
            var d = D;
            return new Shape(p => d(p) - r, MinX - r, MinY - r, MaxX + r, MaxY + r);
        }

        public Shape Offset(V2 o)
        {
            var d = D;
            return new Shape(p => d(p - o), MinX + o.X, MinY + o.Y, MaxX + o.X, MaxY + o.Y);
        }
    }

    /// <summary>How a shape is painted: flat fill, 2-tone cel shadow crescent, thick dark outline.</summary>
    public struct Paint
    {
        public Rgba Fill, Shade, Ink;
        /// <summary>Outline width in units (0 = none).</summary>
        public float Outline;
        /// <summary>Width of the shadow crescent in units (0 = flat).</summary>
        public float ShadeWidth;
        /// <summary>Optional small light rim on the lit side (0 = none).</summary>
        public float HighlightWidth;
        public Rgba Highlight;

        public static Paint Flat(Rgba c) => new Paint { Fill = c, Shade = c, Ink = c };
    }

    /// <summary>
    /// A straight-alpha float canvas in unit space. Pixel (0,0) is the bottom-left; <see cref="Origin"/> is
    /// the unit-space position of that corner. Shapes are composited "over" in call order.
    /// </summary>
    public sealed class ArtCanvas
    {
        public readonly int W, H;
        public readonly float Ppu;
        public readonly V2 Origin;
        public readonly float[] Px; // r,g,b,a per pixel
        /// <summary>Direction the shadow falls toward (unit vector): light comes from the opposite side.</summary>
        public V2 ShadeDir = new V2(0.55f, -0.835f);

        public ArtCanvas(float minX, float minY, float maxX, float maxY, float ppu, Rgba background = default)
        {
            Ppu = ppu;
            W = Math.Max(4, (int)Math.Ceiling((maxX - minX) * ppu));
            H = Math.Max(4, (int)Math.Ceiling((maxY - minY) * ppu));
            Origin = new V2(minX, minY);
            Px = new float[W * H * 4];
            for (int i = 0; i < W * H; i++)
            {
                Px[i * 4] = background.R; Px[i * 4 + 1] = background.G; Px[i * 4 + 2] = background.B; Px[i * 4 + 3] = background.A;
            }
        }

        ArtCanvas(ArtCanvas src)
        {
            W = src.W; H = src.H; Ppu = src.Ppu; Origin = src.Origin; ShadeDir = src.ShadeDir;
            Px = (float[])src.Px.Clone();
        }

        public ArtCanvas Clone() => new ArtCanvas(this);

        public float UnitsW => W / Ppu;
        public float UnitsH => H / Ppu;

        static float Sat(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Paint a shape: outline + fill + shadow crescent, anti-aliased, composited over.</summary>
        public void Draw(Shape s, Paint paint, float alpha = 1f)
        {
            if (!s.IsValid) return;
            float aa = 1f / Ppu;
            float pad = paint.Outline + 2f * aa;
            int x0 = Math.Max(0, (int)Math.Floor((s.MinX - pad - Origin.X) * Ppu));
            int y0 = Math.Max(0, (int)Math.Floor((s.MinY - pad - Origin.Y) * Ppu));
            int x1 = Math.Min(W - 1, (int)Math.Ceiling((s.MaxX + pad - Origin.X) * Ppu));
            int y1 = Math.Min(H - 1, (int)Math.Ceiling((s.MaxY + pad - Origin.Y) * Ppu));
            var shadeOff = ShadeDir * paint.ShadeWidth;
            var hiOff = ShadeDir * -paint.HighlightWidth;
            for (int y = y0; y <= y1; y++)
            {
                float py = Origin.Y + (y + 0.5f) * aa;
                for (int x = x0; x <= x1; x++)
                {
                    var p = new V2(Origin.X + (x + 0.5f) * aa, py);
                    float d = s.D(p);
                    float cov = Sat(0.5f - d / aa) * alpha;
                    if (cov <= 0f) continue;
                    Rgba body = paint.Fill;
                    if (paint.ShadeWidth > 0f)
                    {
                        float ds = s.D(p + shadeOff);
                        body = Rgba.Lerp(body, paint.Shade, Sat(0.5f + ds / aa));
                    }
                    if (paint.HighlightWidth > 0f)
                    {
                        float dh = s.D(p + hiOff);
                        float dhs = s.D(p + hiOff * 2.2f);
                        body = Rgba.Lerp(body, paint.Highlight, Sat(0.5f + dh / aa) * Sat(0.5f - dhs / aa) * paint.Highlight.A);
                    }
                    Rgba c = paint.Outline > 0f ? Rgba.Lerp(paint.Ink, body, Sat(0.5f - (d + paint.Outline) / aa)) : body;
                    Over(x, y, c, cov * c.A);
                }
            }
        }

        /// <summary>Vertical gradient fill of the whole canvas (top color at the top).</summary>
        public void VerticalGradient(Rgba bottom, Rgba top)
        {
            for (int y = 0; y < H; y++)
            {
                var c = Rgba.Lerp(bottom, top, H <= 1 ? 0 : (float)y / (H - 1));
                for (int x = 0; x < W; x++) Over(x, y, c, c.A);
            }
        }

        void Over(int x, int y, Rgba c, float a)
        {
            if (a <= 0f) return;
            int i = (y * W + x) * 4;
            float da = Px[i + 3];
            float oa = a + da * (1f - a);
            if (oa <= 1e-6f) return;
            float k = da * (1f - a);
            Px[i] = (c.R * a + Px[i] * k) / oa;
            Px[i + 1] = (c.G * a + Px[i + 1] * k) / oa;
            Px[i + 2] = (c.B * a + Px[i + 2] * k) / oa;
            Px[i + 3] = oa;
        }

        /// <summary>Unit point to normalized pivot (0..1) in this canvas.</summary>
        public V2 PivotOf(V2 unitPoint) => new V2((unitPoint.X - Origin.X) / UnitsW, (unitPoint.Y - Origin.Y) / UnitsH);

        /// <summary>Fully transparent pixels take this RGB so bilinear filtering never bleeds white/black fringes.</summary>
        public void BleedTransparent(Rgba ink)
        {
            for (int i = 0; i < W * H; i++)
            {
                if (Px[i * 4 + 3] > 0.002f) continue;
                Px[i * 4] = ink.R; Px[i * 4 + 1] = ink.G; Px[i * 4 + 2] = ink.B; Px[i * 4 + 3] = 0f;
            }
        }

        /// <summary>RGBA32 bytes, row-major from the bottom (Texture2D order).</summary>
        public byte[] ToBytes()
        {
            var b = new byte[W * H * 4];
            for (int i = 0; i < b.Length; i++) b[i] = (byte)(Sat(Px[i]) * 255f + 0.5f);
            return b;
        }
    }
}
