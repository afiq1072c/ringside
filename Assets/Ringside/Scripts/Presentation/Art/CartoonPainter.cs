using System;

namespace Ringside.Presentation.Art
{
    public enum Expression { Neutral, Angry, Hurt, Cheer }

    /// <summary>Body silhouette, one per archetype (index order matches Ringside.Sim.Archetype).</summary>
    public enum BodyBuild { Powerhouse, Technician, HighFlyer, Showman }

    public enum HairStyle { Bald, Short, Mohawk, Long, Mask, Pompadour }

    /// <summary>Engine-free description of one wrestler's look for the painter.</summary>
    public sealed class LookSpec
    {
        public Rgba Skin = new Rgba(0.94f, 0.74f, 0.56f);
        public Rgba Primary = new Rgba(0.85f, 0.18f, 0.20f);
        public Rgba Secondary = new Rgba(0.98f, 0.85f, 0.20f);
        public Rgba Hair = new Rgba(0.20f, 0.13f, 0.08f);
        public HairStyle Style = HairStyle.Short;
        public BodyBuild Build = BodyBuild.Technician;

        public string Key => $"{Build}|{Style}|{K(Skin)}|{K(Primary)}|{K(Secondary)}|{K(Hair)}";
        static string K(Rgba c) => ((int)(c.R * 255)).ToString("X2") + ((int)(c.G * 255)).ToString("X2") + ((int)(c.B * 255)).ToString("X2");
    }

    /// <summary>Per-build proportions in rig units (from Balance.Art*ByBuild).</summary>
    public readonly struct BuildDims
    {
        public readonly float Torso, Chest, Waist, Arm, Fist, Leg, Boot, Head;
        public BuildDims(BodyBuild b)
        {
            int i = (int)b;
            Torso = Pick(Balance.ArtTorsoWidthByBuild, i);
            Chest = Pick(Balance.ArtChestFlareByBuild, i);
            Waist = Pick(Balance.ArtWaistByBuild, i);
            Arm = Pick(Balance.ArtArmThicknessByBuild, i);
            Fist = Pick(Balance.ArtFistByBuild, i);
            Leg = Pick(Balance.ArtLegThicknessByBuild, i);
            Boot = Pick(Balance.ArtBootByBuild, i);
            Head = Pick(Balance.ArtHeadByBuild, i);
        }
        static float Pick(float[] a, int i) => a == null || a.Length == 0 ? 1f : a[Math.Max(0, Math.Min(a.Length - 1, i))];
    }

    /// <summary>
    /// Draws the cartoon look with code: chunky proportions, thick dark outlines, flat colors, 2-tone cel shade.
    /// Every part is painted facing +x with its pivot at the rig joint (neck, pelvis, shoulder, hip) at (0,0).
    /// SPRITE SWAP POINT: drawn part sprites replace these paintings one-for-one (same pivots).
    /// </summary>
    public static class CartoonPainter
    {
        public static Rgba Ink => Rgba.FromArray(Balance.ArtInkColor);
        static float Ol => Balance.ArtOutline;
        static float Line => Balance.ArtDetailLine;

        public static Rgba ShadeOf(Rgba c) => new Rgba(
            c.R * Balance.ArtShadeMulR + Balance.ArtShadeAddR,
            c.G * Balance.ArtShadeMulG + Balance.ArtShadeAddG,
            c.B * Balance.ArtShadeMulB + Balance.ArtShadeAddB, c.A);

        /// <summary>Standard cel paint: fill, shadow crescent, outline.</summary>
        public static Paint Cel(Rgba fill, float outline = -1f, float shade = -1f) => new Paint
        {
            Fill = fill, Shade = ShadeOf(fill), Ink = Ink,
            Outline = outline < 0 ? Ol : outline, ShadeWidth = shade < 0 ? Balance.ArtShadeWidth : shade,
        };

        static Paint InkPaint => Paint.Flat(Ink);

        static float Pad => Ol + 0.08f;

        // ================================================================== HEAD (pivot = neck)

        /// <summary>Head-local geometry, scaled by build; shared by the rig head and the portrait.</summary>
        struct HeadGeo
        {
            public float S;
            public Shape Skull, Ear;
            public V2 EyeN, EyeF, Mouth, Brow;
        }

        static HeadGeo Geo(LookSpec look)
        {
            float s = Balance.ArtHeadScale * new BuildDims(look.Build).Head;
            var g = new HeadGeo { S = s };
            var cranium = Shape.Ellipse(new V2(0.02f, 0.64f) * s, 0.54f * s, 0.50f * s);
            var jaw = Shape.RoundRect(new V2(0.13f, 0.34f) * s, new V2(0.37f, 0.22f) * s, 0.19f * s);
            var nose = Shape.Circle(new V2(0.55f, 0.52f) * s, 0.09f * s);
            var skull = Shape.SmoothUnion(cranium, jaw, 0.14f * s);
            if (look.Build == BodyBuild.Powerhouse)
                skull = Shape.SmoothUnion(skull, Shape.RoundRect(new V2(0.18f, 0.30f) * s, new V2(0.36f, 0.2f) * s, 0.16f * s), 0.1f * s); // lantern jaw
            g.Skull = Shape.SmoothUnion(skull, nose, 0.06f * s);
            g.Ear = Shape.Ellipse(new V2(-0.17f, 0.52f) * s, 0.09f * s, 0.13f * s, -10f);
            g.EyeN = new V2(0.27f, 0.62f) * s;
            g.EyeF = new V2(0.48f, 0.63f) * s;
            g.Mouth = new V2(0.38f, 0.29f) * s;
            g.Brow = new V2(0.36f, 0.79f) * s;
            return g;
        }

        public static void HeadBounds(LookSpec look, out float minX, out float minY, out float maxX, out float maxY)
        {
            float s = Balance.ArtHeadScale * new BuildDims(look.Build).Head;
            minX = -0.75f * s - Pad; maxX = 0.75f * s + Pad;
            minY = -0.3f - Pad; maxY = 1.45f * s + Pad;
        }

        /// <summary>Paint the whole head (neck stub, hair, skull, ear, face) at <paramref name="at"/> (neck point).</summary>
        public static void PaintHead(ArtCanvas c, LookSpec look, Expression ex, V2 at, float scale = 1f)
        {
            PaintHeadBase(c, look, at, scale);
            PaintHeadFace(c, look, ex, at, scale);
        }

        /// <summary>The expression layer alone (paint over a copy of <see cref="PaintHeadBase"/>).</summary>
        public static void PaintHeadFace(ArtCanvas c, LookSpec look, Expression ex, V2 at, float scale = 1f)
        {
            var g = Geo(look);
            PaintFace(c, g, ex, at + new V2(0f, -Balance.ArtHeadDrop * g.S) * scale, scale, look);
        }

        /// <summary>Everything on the head except the expression: neck, hair, skull, ear, beard, mask.</summary>
        public static void PaintHeadBase(ArtCanvas c, LookSpec look, V2 at, float scale = 1f)
        {
            var g = Geo(look);
            float s = g.S;
            Shape T(Shape sh) => Scale(sh, scale, at);

            // Neck stub (behind the head, covers the gap to the torso).
            float nw = 0.21f * new BuildDims(look.Build).Torso;
            c.Draw(T(Shape.RoundRect(new V2(0.02f, 0.06f), new V2(nw, 0.24f), 0.08f)), Cel(look.Skin));
            at = at + new V2(0f, -Balance.ArtHeadDrop * s) * scale; // sit the big head low on a short neck

            // Hair that sits BEHIND the skull.
            if (look.Style == HairStyle.Long)
            {
                var back = Shape.SmoothUnion(Shape.Ellipse(new V2(-0.2f, 0.62f) * s, 0.48f * s, 0.52f * s),
                    Shape.RoundRect(new V2(-0.36f, 0.12f) * s, new V2(0.24f, 0.42f) * s, 0.2f * s), 0.12f * s);
                c.Draw(T(back), Cel(look.Hair));
            }
            else if (look.Style == HairStyle.Mohawk)
            {
                var fin = Shape.Polygon(new V2(-0.52f, 0.62f) * s, new V2(-0.56f, 1.0f) * s, new V2(-0.34f, 1.22f) * s, new V2(-0.12f, 1.16f) * s,
                    new V2(0.02f, 1.34f) * s, new V2(0.16f, 1.2f) * s, new V2(0.36f, 1.26f) * s, new V2(0.38f, 1.04f) * s, new V2(0.3f, 0.86f) * s);
                c.Draw(T(fin), Cel(look.Hair));
            }

            // Skull + ear
            var skin = Cel(look.Skin);
            skin.HighlightWidth = look.Style == HairStyle.Bald ? 0.05f * s : 0f;
            skin.Highlight = look.Skin.Tint(0.45f).WithA(0.9f);
            c.Draw(T(g.Skull), skin);

            bool masked = look.Style == HairStyle.Mask;
            if (!masked)
            {
                c.Draw(T(g.Ear), Cel(look.Skin));
                c.Draw(T(Shape.Stroke(Line * 0.9f, new V2(-0.13f, 0.6f) * s, new V2(-0.19f, 0.52f) * s, new V2(-0.14f, 0.44f) * s)), InkPaint);
            }

            // Beard for big men (under the mouth, over the jaw)
            if (look.Build == BodyBuild.Powerhouse && !masked)
            {
                var beard = Shape.Intersect(g.Skull.Inflate(0.015f * s),
                    Shape.Polygon(new V2(-0.05f, 0.4f) * s, new V2(0.08f, 0.2f) * s, new V2(0.6f, 0.21f) * s, new V2(0.7f, 0.0f) * s, new V2(-0.1f, 0.0f) * s));
                c.Draw(T(beard), Cel(look.Hair));
            }

            // Hair ON the skull
            switch (look.Style)
            {
                case HairStyle.Short:
                case HairStyle.Long:
                case HairStyle.Pompadour:
                {
                    var cap = Shape.Intersect(g.Skull.Inflate(0.05f * s),
                        Shape.Polygon(new V2(-0.9f, 0.3f) * s, new V2(-0.9f, 1.6f) * s, new V2(0.9f, 1.6f) * s, new V2(0.62f, 0.86f) * s, new V2(0.32f, 0.9f) * s, new V2(0.1f, 0.8f) * s, new V2(-0.12f, 0.66f) * s, new V2(-0.3f, 0.36f) * s));
                    if (look.Style == HairStyle.Short)
                        cap = Shape.Union(cap, Shape.Polygon(new V2(-0.42f, 1.0f) * s, new V2(-0.3f, 1.27f) * s, new V2(-0.14f, 1.08f) * s, new V2(0.02f, 1.3f) * s, new V2(0.16f, 1.1f) * s, new V2(0.34f, 1.24f) * s, new V2(0.4f, 0.98f) * s, new V2(-0.2f, 0.9f) * s));
                    if (look.Style == HairStyle.Pompadour)
                        cap = Shape.SmoothUnion(cap, Shape.Ellipse(new V2(0.2f, 1.08f) * s, 0.5f * s, 0.24f * s, 12f), 0.12f * s);
                    var hp = Cel(look.Hair);
                    hp.HighlightWidth = look.Style == HairStyle.Pompadour ? 0.06f * s : 0.035f * s;
                    hp.Highlight = look.Hair.Tint(0.4f).WithA(0.85f);
                    c.Draw(T(cap), hp);
                    break;
                }
                case HairStyle.Mohawk:
                {
                    var strip = Shape.Intersect(g.Skull.Inflate(0.03f * s), Shape.Polygon(new V2(-0.6f, 0.62f) * s, new V2(-0.5f, 1.3f) * s, new V2(0.4f, 1.3f) * s, new V2(0.3f, 0.9f) * s, new V2(-0.3f, 0.95f) * s));
                    c.Draw(T(strip), Cel(look.Hair));
                    break;
                }
                case HairStyle.Mask:
                {
                    var mouthHole = Shape.Ellipse(g.Mouth + new V2(0.02f, -0.04f) * s, 0.22f * s, 0.15f * s);
                    var mask = Shape.Subtract(g.Skull.Inflate(0.01f * s), mouthHole);
                    c.Draw(T(mask), Cel(look.Secondary));
                    // crest stripe + eye trims in the primary color
                    var crest = Shape.Intersect(g.Skull, Shape.Stroke(0.07f * s, new V2(-0.5f, 0.85f) * s, new V2(0.0f, 1.1f) * s, new V2(0.45f, 0.86f) * s));
                    c.Draw(T(crest), Cel(look.Primary, Ol * 0.6f));
                    var trim = Shape.Union(Shape.Ellipse(g.EyeN, 0.15f * s, 0.17f * s, 15f), Shape.Ellipse(g.EyeF, 0.11f * s, 0.16f * s, -15f));
                    c.Draw(T(trim), Cel(look.Primary, Ol * 0.6f));
                    break;
                }
            }
        }

        static void PaintFace(ArtCanvas c, HeadGeo g, Expression ex, V2 at, float scale, LookSpec look)
        {
            float s = g.S;
            Shape T(Shape sh) => Scale(sh, scale, at);
            var white = new Paint { Fill = new Rgba(1, 1, 1), Shade = new Rgba(0.86f, 0.86f, 0.92f), Ink = Ink, Outline = Line * 1.1f, ShadeWidth = 0.025f * s };
            var ink = InkPaint;
            var mouthIn = Rgba.FromArray(Balance.ArtMouthColor);
            var tongue = Rgba.FromArray(Balance.ArtTongueColor);
            float lw = Line * 1.6f; // brow / feature stroke radius
            V2 n = g.EyeN, f = g.EyeF, m = g.Mouth;

            switch (ex)
            {
                case Expression.Neutral:
                    Eyes(c, g, white, at, scale, 0f, 0.0f);
                    c.Draw(T(Shape.Stroke(lw, n + new V2(-0.12f, 0.15f) * s, n + new V2(0.08f, 0.16f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw * 0.9f, f + new V2(-0.05f, 0.15f) * s, f + new V2(0.08f, 0.13f) * s)), ink);
                    c.Draw(T(Shape.Stroke(Line * 1.3f, m + new V2(-0.1f, 0.02f) * s, m + new V2(0.03f, -0.01f) * s, m + new V2(0.12f, 0.04f) * s)), ink);
                    break;

                case Expression.Angry:
                    Eyes(c, g, white, at, scale, 0.45f, -0.01f);
                    c.Draw(T(Shape.Stroke(lw * 1.15f, n + new V2(-0.14f, 0.2f) * s, n + new V2(0.1f, 0.09f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw, f + new V2(-0.06f, 0.09f) * s, f + new V2(0.09f, 0.18f) * s)), ink);
                    {
                        var teeth = Shape.RoundRect(m, new V2(0.14f, 0.065f) * s, 0.04f * s);
                        c.Draw(T(teeth), white);
                        c.Draw(T(Shape.Stroke(Line * 0.7f, m + new V2(-0.13f, 0f) * s, m + new V2(0.13f, 0f) * s)), ink);
                        for (int i = -2; i <= 2; i++)
                            c.Draw(T(Shape.Stroke(Line * 0.6f, m + new V2(i * 0.05f, -0.06f) * s, m + new V2(i * 0.05f, 0.06f) * s)), ink);
                    }
                    break;

                case Expression.Hurt:
                    c.Draw(T(Shape.Stroke(lw * 0.85f, n + new V2(-0.08f, 0.08f) * s, n + new V2(0.04f, 0.0f) * s, n + new V2(-0.08f, -0.07f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw * 0.8f, f + new V2(0.07f, 0.08f) * s, f + new V2(-0.03f, 0.0f) * s, f + new V2(0.07f, -0.07f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw, n + new V2(-0.12f, 0.12f) * s, n + new V2(0.08f, 0.2f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw * 0.9f, f + new V2(-0.04f, 0.2f) * s, f + new V2(0.09f, 0.13f) * s)), ink);
                    {
                        var open = Shape.Ellipse(m + new V2(0.0f, -0.02f) * s, 0.1f * s, 0.085f * s, -8f);
                        c.Draw(T(open), new Paint { Fill = mouthIn, Shade = mouthIn, Ink = Ink, Outline = Line * 1.2f });
                        c.Draw(T(Shape.Intersect(open.Inflate(-Line), Shape.Ellipse(m + new V2(0.02f, -0.09f) * s, 0.07f * s, 0.05f * s))), Paint.Flat(tongue));
                    }
                    break;

                case Expression.Cheer:
                    c.Draw(T(Shape.Stroke(lw * 0.85f, n + new V2(-0.08f, -0.03f) * s, n + new V2(0.0f, 0.06f) * s, n + new V2(0.08f, -0.03f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw * 0.8f, f + new V2(-0.06f, -0.03f) * s, f + new V2(0.0f, 0.05f) * s, f + new V2(0.06f, -0.03f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw, n + new V2(-0.12f, 0.17f) * s, n + new V2(0.0f, 0.23f) * s, n + new V2(0.1f, 0.19f) * s)), ink);
                    c.Draw(T(Shape.Stroke(lw * 0.9f, f + new V2(-0.05f, 0.19f) * s, f + new V2(0.08f, 0.2f) * s)), ink);
                    {
                        var grin = Shape.Intersect(Shape.Ellipse(m + new V2(0.0f, 0.04f) * s, 0.17f * s, 0.15f * s), Shape.HalfPlaneBelow(m.Y + 0.05f * s));
                        c.Draw(T(grin), new Paint { Fill = mouthIn, Shade = mouthIn, Ink = Ink, Outline = Line * 1.2f });
                        var inner = grin.Inflate(-Line * 1.2f);
                        c.Draw(T(Shape.Intersect(inner, Shape.HalfPlaneAbove(m.Y - 0.005f * s))), Paint.Flat(new Rgba(1, 1, 1)));
                        c.Draw(T(Shape.Intersect(inner, Shape.Ellipse(m + new V2(0.02f, -0.1f) * s, 0.1f * s, 0.06f * s))), Paint.Flat(tongue));
                    }
                    break;
            }
        }

        /// <summary>Two eye whites with pupils looking forward; lid (0..1) closes from the top along an angry slant.</summary>
        static void Eyes(ArtCanvas c, HeadGeo g, Paint white, V2 at, float scale, float lid, float pupilDy)
        {
            float s = g.S;
            Shape T(Shape sh) => Scale(sh, scale, at);
            var eyeN = Shape.Ellipse(g.EyeN, 0.085f * s, 0.115f * s);
            var eyeF = Shape.Ellipse(g.EyeF, 0.065f * s, 0.105f * s);
            if (lid > 0f)
            {
                // Angry lids: cut the top of each eye with a line slanting down toward the nose.
                float cut = 0.115f * s * (1f - lid * 1.4f);
                eyeN = Shape.Intersect(eyeN, new Shape(p => V2.Dot(p - (g.EyeN + new V2(0, cut)), new V2(0.35f, 0.94f)), -1e4f, -1e4f, 1e4f, 1e4f));
                eyeF = Shape.Intersect(eyeF, new Shape(p => V2.Dot(p - (g.EyeF + new V2(0, cut)), new V2(-0.35f, 0.94f)), -1e4f, -1e4f, 1e4f, 1e4f));
            }
            c.Draw(T(eyeN), white);
            c.Draw(T(eyeF), white);
            var pup = Paint.Flat(Ink);
            float pr = lid > 0 ? 0.04f : 0.048f;
            c.Draw(T(Shape.Intersect(Shape.Circle(g.EyeN + new V2(0.03f, pupilDy) * s, pr * s), eyeN)), pup);
            c.Draw(T(Shape.Intersect(Shape.Circle(g.EyeF + new V2(0.025f, pupilDy) * s, pr * 0.9f * s), eyeF)), pup);
            // catch-light
            c.Draw(T(Shape.Intersect(Shape.Circle(g.EyeN + new V2(0.045f, 0.03f + pupilDy) * s, 0.016f * s), eyeN)), Paint.Flat(new Rgba(1, 1, 1)));
        }

        // ================================================================== TORSO (pivot = pelvis)

        static Shape TorsoShape(LookSpec look)
        {
            var d = new BuildDims(look.Build);
            float w = Balance.ArtTorsoBaseWidth * d.Torso;
            float h = Balance.ArtTorsoHeight;
            var chest = Shape.RoundRect(new V2(0.02f, h * 0.68f), new V2(w * 0.5f * d.Chest, h * 0.3f), 0.3f);
            var waist = Shape.RoundRect(new V2(0f, h * 0.27f), new V2(w * 0.5f * d.Waist, h * 0.3f), 0.18f);
            var t = Shape.SmoothUnion(chest, waist, 0.28f);
            if (look.Build == BodyBuild.Powerhouse)
                t = Shape.SmoothUnion(t, Shape.Ellipse(new V2(0.1f, h * 0.36f), w * 0.46f, h * 0.3f), 0.15f); // gut
            return t;
        }

        public static void TorsoBounds(LookSpec look, out float minX, out float minY, out float maxX, out float maxY)
        {
            var d = new BuildDims(look.Build);
            float w = Balance.ArtTorsoBaseWidth * d.Torso * Math.Max(d.Chest, 1f);
            minX = -w * 0.6f - Pad - 0.2f; maxX = w * 0.6f + Pad + 0.2f;
            minY = -0.2f - Pad; maxY = Balance.ArtTorsoHeight + 0.15f + Pad;
        }

        public static void PaintTorso(ArtCanvas c, LookSpec look, V2 at, float scale = 1f)
        {
            Shape T(Shape sh) => Scale(sh, scale, at);
            var t = TorsoShape(look);
            float h = Balance.ArtTorsoHeight;
            var gearLine = Balance.ArtTrunksTop;

            c.Draw(T(t), Cel(look.Skin));
            // Muscle ink: pec line, abs, navel.
            var ink = InkPaint;
            float w = Balance.ArtTorsoBaseWidth * new BuildDims(look.Build).Torso;
            c.Draw(T(Shape.Stroke(Line, new V2(-0.12f * w, h * 0.68f), new V2(0.08f * w, h * 0.6f), new V2(0.32f * w, h * 0.66f))), ink);
            c.Draw(T(Shape.Stroke(Line * 0.8f, new V2(0.08f * w, h * 0.6f), new V2(0.1f * w, h * 0.5f))), ink);
            if (look.Build != BodyBuild.Powerhouse)
                for (int i = 0; i < 2; i++)
                    c.Draw(T(Shape.Stroke(Line * 0.7f, new V2(0.0f, h * (0.44f - i * 0.08f)), new V2(0.2f * w, h * (0.45f - i * 0.08f)))), ink);
            c.Draw(T(Shape.Circle(new V2(0.12f * w, gearLine + 0.08f), Line * 1.1f)), ink);

            Shape gear = Shape.Intersect(t.Inflate(0.01f), Shape.HalfPlaneBelow(gearLine));
            if (look.Build == BodyBuild.Technician)
            {
                // Singlet: a strap over the far shoulder and a scooped front.
                var strap = Shape.Polygon(new V2(-0.42f * w, gearLine), new V2(-0.36f * w, h + 0.1f), new V2(-0.12f * w, h + 0.1f), new V2(-0.02f * w, gearLine));
                gear = Shape.Intersect(t.Inflate(0.01f), Shape.Union(Shape.HalfPlaneBelow(gearLine), strap));
            }
            c.Draw(T(gear), Cel(look.Primary));
            if (look.Build == BodyBuild.Showman)
            {
                var star = Shape.Star(new V2(0.12f * w, gearLine * 0.48f), 5, 0.17f, 0.075f);
                c.Draw(T(star), Cel(look.Secondary, Ol * 0.55f, 0.02f));
                for (int i = 0; i < 3; i++) // sequin sparkles
                    c.Draw(T(Shape.Star(new V2((-0.3f + i * 0.26f) * w, gearLine * (0.25f + (i % 2) * 0.45f)), 4, 0.05f, 0.015f)), Paint.Flat(new Rgba(1, 1, 1, 0.9f)));
            }
            // Belt
            var belt = Shape.Intersect(t.Inflate(0.015f), Shape.Intersect(Shape.HalfPlaneBelow(gearLine + 0.05f), Shape.HalfPlaneAbove(gearLine - 0.06f)));
            c.Draw(T(belt), Cel(look.Secondary, Ol * 0.7f, 0.02f));
        }

        // ================================================================== ARM (pivot = shoulder, hangs down)

        public static void ArmBounds(LookSpec look, out float minX, out float minY, out float maxX, out float maxY)
        {
            var d = new BuildDims(look.Build);
            float r = Balance.ArtArmRadius * d.Arm * 1.25f;
            float f = Balance.ArtFistSize * d.Fist;
            minX = -Math.Max(r, f * 0.6f) - Pad; maxX = Math.Max(r, f * 0.7f) + Pad;
            minY = -Balance.ArtArmLength - f * 0.6f - Pad; maxY = r + Pad;
        }

        public static void PaintArm(ArtCanvas c, LookSpec look, bool far, V2 at, float scale = 1f, float rotDeg = 0f)
        {
            Shape T(Shape sh) => Rot(Scale(sh, scale, at), rotDeg, at);
            var d = new BuildDims(look.Build);
            float r = Balance.ArtArmRadius * d.Arm, L = Balance.ArtArmLength, f = Balance.ArtFistSize * d.Fist;
            float dim = far ? Balance.ArtFarLimbShade : 1f;
            var skin = look.Skin.Scale(dim);
            var upper = Shape.Capsule(new V2(0, -0.02f), new V2(0.01f, -L * 0.5f), r * 1.12f, r * 0.92f);
            var lower = Shape.Capsule(new V2(0.01f, -L * 0.5f), new V2(0.03f, -L * 0.86f), r * 0.95f, r * 0.8f);
            var arm = Shape.SmoothUnion(upper, lower, r * 0.5f);
            if (look.Build == BodyBuild.Powerhouse) arm = Shape.SmoothUnion(arm, Shape.Ellipse(new V2(0.05f, -L * 0.3f), r * 1.15f, r * 1.0f), r * 0.4f);
            c.Draw(T(arm), Cel(skin));
            c.Draw(T(Shape.Stroke(Line * 0.75f, new V2(r * 0.15f, -L * 0.46f), new V2(r * 0.55f, -L * 0.52f))), InkPaint);
            var band = Shape.Intersect(lower.Inflate(0.025f), Shape.Intersect(Shape.HalfPlaneBelow(-L * 0.72f), Shape.HalfPlaneAbove(-L * 0.9f)));
            c.Draw(T(band), Cel(look.Secondary.Scale(dim), Ol * 0.7f, 0.03f));
            PaintFist(c, skin, new V2(0.03f, -L), f, T);
        }

        static void PaintFist(ArtCanvas c, Rgba skin, V2 center, float f, Func<Shape, Shape> T)
        {
            var palm = Shape.RoundRect(center, new V2(f * 0.5f, f * 0.44f), f * 0.26f);
            var thumb = Shape.Ellipse(center + new V2(f * 0.36f, f * 0.12f), f * 0.17f, f * 0.25f, -20f);
            c.Draw(T(palm), Cel(skin));
            c.Draw(T(thumb), Cel(skin, Ol * 0.8f));
            var ink = InkPaint;
            for (int i = 0; i < 3; i++)
            {
                float x = center.X - f * 0.3f + i * f * 0.22f;
                c.Draw(T(Shape.Stroke(Line * 0.8f, new V2(x, center.Y - f * 0.4f), new V2(x, center.Y - f * 0.2f))), ink);
            }
        }

        // ================================================================== LEG (pivot = hip, hangs down)

        public static void LegBounds(LookSpec look, out float minX, out float minY, out float maxX, out float maxY)
        {
            var d = new BuildDims(look.Build);
            float r = Balance.ArtLegRadius * d.Leg * 1.2f;
            minX = -r - Pad - 0.05f; maxX = Math.Max(r, Balance.ArtBootToe * d.Boot + 0.1f) + Pad;
            minY = -Balance.ArtLegLength - 0.12f - Pad; maxY = r + Pad;
        }

        public static void PaintLeg(ArtCanvas c, LookSpec look, bool far, V2 at, float scale = 1f, float rotDeg = 0f)
        {
            Shape T(Shape sh) => Rot(Scale(sh, scale, at), rotDeg, at);
            var d = new BuildDims(look.Build);
            float r = Balance.ArtLegRadius * d.Leg, L = Balance.ArtLegLength, b = d.Boot;
            float dim = far ? Balance.ArtFarLimbShade : 1f;
            var tights = look.Primary.Scale(dim);
            var boot = look.Secondary.Scale(dim * 0.92f);
            var thigh = Shape.Capsule(new V2(0, 0), new V2(0.02f, -L * 0.5f), r * 1.1f, r * 0.9f);
            var shin = Shape.Capsule(new V2(0.02f, -L * 0.5f), new V2(0.03f, -L * 0.8f), r * 0.9f, r * 0.78f);
            c.Draw(T(Shape.SmoothUnion(thigh, shin, r * 0.4f)), Cel(tights));
            c.Draw(T(Shape.Ellipse(new V2(0.06f, -L * 0.5f), r * 0.95f, r * 0.7f)), Cel(boot));

            var shaft = Shape.RoundRect(new V2(0.03f, -L * 0.8f), new V2(r * 0.95f, L * 0.18f), r * 0.4f);
            var foot = Shape.RoundRect(new V2(Balance.ArtBootToe * b * 0.42f, -L + 0.02f), new V2(Balance.ArtBootToe * b * 0.6f, 0.12f * b), 0.1f * b);
            var bootShape = Shape.SmoothUnion(shaft, foot, 0.12f);
            c.Draw(T(bootShape), Cel(boot));
            c.Draw(T(Shape.Intersect(bootShape.Inflate(0.005f), Shape.HalfPlaneBelow(-L - 0.04f))), Cel(Ink.Tint(0.25f), Ol * 0.6f, 0f));
            for (int i = 0; i < 3; i++) // laces
                c.Draw(T(Shape.Stroke(Line * 0.7f, new V2(-0.02f + r * 0.2f, -L * 0.68f - i * 0.08f), new V2(r * 0.8f, -L * 0.7f - i * 0.08f))), InkPaint);
            if (look.Build == BodyBuild.Showman) // boot tassels
                c.Draw(T(Shape.Polygon(new V2(-r * 0.8f, -L * 0.62f), new V2(-r * 1.5f, -L * 0.8f), new V2(-r * 1.25f, -L * 0.83f), new V2(-r * 1.45f, -L * 0.9f), new V2(-r * 0.85f, -L * 0.86f))), Cel(look.Primary.Tint(0.3f).Scale(dim), Ol * 0.6f, 0.02f));
        }

        // ================================================================== PORTRAIT

        /// <summary>Head-and-shoulders bust for the Tale of the Tape: background, torso, arms crossed up front, head.</summary>
        public static ArtCanvas PaintPortrait(LookSpec look, Expression ex, Rgba bg, int px)
        {
            float units = Balance.ArtPortraitUnits;
            var c = new ArtCanvas(-units * 0.5f, 0f, units * 0.5f, units, px / units);
            c.VerticalGradient(bg.Scale(0.55f), bg);
            // spotlight disc
            c.Draw(Shape.Ellipse(new V2(0, units * 0.62f), units * 0.42f, units * 0.42f), Paint.Flat(bg.Tint(0.25f).WithA(0.6f)));
            var d = new BuildDims(look.Build);
            float k = Balance.ArtPortraitBodyScale;
            // Torso (cropped by the frame bottom) + shoulder arms + head.
            var torsoAt = new V2(-0.05f, -0.8f);
            PaintArm(c, look, true, torsoAt + new V2(-0.42f * d.Torso, Balance.ArtTorsoHeight * 0.92f) * k, k, -12f);
            PaintTorso(c, look, torsoAt, k);
            PaintArm(c, look, false, torsoAt + new V2(0.48f * d.Torso, Balance.ArtTorsoHeight * 0.9f) * k, k, 20f);
            PaintHead(c, look, ex, torsoAt + new V2(0.1f, Balance.ArtTorsoHeight + 0.02f) * k, k * Balance.ArtPortraitHeadScale);
            return c;
        }

        // ================================================================== FX (white-based: tint with SpriteRenderer.color)

        public static ArtCanvas StarBurst(float ppu)
        {
            var c = new ArtCanvas(-0.62f, -0.62f, 0.62f, 0.62f, ppu);
            c.Draw(Shape.Star(new V2(0, 0), 9, 0.55f, 0.28f, 80f), new Paint { Fill = new Rgba(0.92f, 0.92f, 0.92f), Shade = new Rgba(0.8f, 0.8f, 0.8f), Ink = Ink, Outline = 0.05f, ShadeWidth = 0.06f });
            c.Draw(Shape.Star(new V2(0.02f, 0.02f), 9, 0.32f, 0.17f, 100f), Paint.Flat(new Rgba(1, 1, 1)));
            return c;
        }

        /// <summary>Speed line: tapered spike pointing +x, pivot at the base (0, 0.5 normalized).</summary>
        public static ArtCanvas SpeedSpike(float ppu)
        {
            var c = new ArtCanvas(0f, -0.5f, 1f, 0.5f, ppu);
            c.Draw(Shape.Polygon(new V2(0.02f, -0.32f), new V2(0.98f, 0f), new V2(0.02f, 0.32f)), new Paint { Fill = Rgba.White, Ink = Ink, Outline = 0.04f });
            return c;
        }

        public static ArtCanvas SweatDrop(float ppu)
        {
            var c = new ArtCanvas(-0.2f, -0.2f, 0.2f, 0.36f, ppu);
            var drop = Shape.SmoothUnion(Shape.Circle(new V2(0, 0), 0.12f), Shape.Polygon(new V2(-0.08f, 0.06f), new V2(0, 0.3f), new V2(0.08f, 0.06f)), 0.04f);
            var p = Cel(Rgba.FromArray(Balance.ArtSweatColor), 0.03f, 0.04f);
            p.HighlightWidth = 0.03f; p.Highlight = new Rgba(1, 1, 1, 0.9f);
            c.Draw(drop, p);
            return c;
        }

        public static ArtCanvas DustPuff(float ppu)
        {
            var c = new ArtCanvas(-0.62f, -0.3f, 0.62f, 0.5f, ppu);
            var puff = Shape.Union(Shape.Union(Shape.Circle(new V2(-0.3f, 0f), 0.22f), Shape.Circle(new V2(0.02f, 0.12f), 0.3f)), Shape.Circle(new V2(0.32f, 0.0f), 0.22f));
            puff = Shape.Intersect(puff, Shape.HalfPlaneAbove(-0.16f));
            c.Draw(puff, new Paint { Fill = Rgba.White, Shade = new Rgba(0.78f, 0.78f, 0.8f), Ink = Ink.Tint(0.15f), Outline = 0.04f, ShadeWidth = 0.08f });
            return c;
        }

        // ================================================================== CROWD

        /// <summary>One cartoon fan in a crowd-atlas cell: shirt shoulders + head with a hair style; cheering = arms up, mouth open.</summary>
        public static void PaintFan(ArtCanvas c, V2 at, int variant, bool cheer, Rgba skin, Rgba shirt, Rgba hair, Rgba prop)
        {
            float o = Balance.ArtCrowdOutline;
            Paint P(Rgba col) => Cel(col, o, 0.05f);
            int hairStyle = variant % 5;
            if (cheer)
            {
                c.Draw(Shape.Capsule(at + new V2(-0.24f, 0.28f), at + new V2(-0.34f, 0.78f), 0.075f, 0.06f), P(skin));
                c.Draw(Shape.Capsule(at + new V2(0.24f, 0.28f), at + new V2(0.36f, 0.8f), 0.075f, 0.06f), P(skin));
                if (variant % 4 == 1) // foam finger
                    c.Draw(Shape.RoundRect(at + new V2(0.37f, 0.9f), new V2(0.07f, 0.16f), 0.05f), P(prop));
            }
            c.Draw(Shape.Ellipse(at + new V2(0, 0.12f), 0.31f, 0.25f), P(shirt));
            if (hairStyle == 3) c.Draw(Shape.Circle(at + new V2(0, 0.6f), 0.26f), P(hair)); // afro behind
            c.Draw(Shape.Ellipse(at + new V2(0, 0.52f), 0.19f, 0.21f), P(skin));
            switch (hairStyle)
            {
                case 1: c.Draw(Shape.Intersect(Shape.Ellipse(at + new V2(0, 0.54f), 0.21f, 0.23f), Shape.HalfPlaneAbove(at.Y + 0.6f)), P(hair)); break;
                case 2: // ball cap
                    c.Draw(Shape.Intersect(Shape.Ellipse(at + new V2(0, 0.56f), 0.21f, 0.22f), Shape.HalfPlaneAbove(at.Y + 0.6f)), P(prop));
                    c.Draw(Shape.RoundRect(at + new V2(0.1f, 0.6f), new V2(0.16f, 0.03f), 0.03f), P(prop));
                    break;
                case 4: c.Draw(Shape.Polygon(at + new V2(-0.05f, 0.68f), at + new V2(0f, 0.86f), at + new V2(0.06f, 0.68f)), P(hair)); break;
            }
            var ink = Paint.Flat(Ink);
            c.Draw(Shape.Circle(at + new V2(-0.06f, 0.54f), 0.028f), ink);
            c.Draw(Shape.Circle(at + new V2(0.07f, 0.54f), 0.028f), ink);
            if (cheer) c.Draw(Shape.Ellipse(at + new V2(0.01f, 0.42f), 0.06f, 0.055f), new Paint { Fill = Rgba.FromArray(Balance.ArtMouthColor), Ink = Ink, Outline = 0.015f });
            else c.Draw(Shape.Stroke(0.016f, at + new V2(-0.04f, 0.44f), at + new V2(0.06f, 0.43f)), ink);
        }

        // ================================================================== helpers

        /// <summary>Scale a shape about the origin then move it to <paramref name="at"/>.</summary>
        public static Shape Scale(Shape s, float k, V2 at)
        {
            if (Math.Abs(k - 1f) < 1e-5f) return s.Offset(at);
            var d = s.D;
            float inv = 1f / k;
            return new Shape(p => d((p - at) * inv) * k, at.X + s.MinX * k, at.Y + s.MinY * k, at.X + s.MaxX * k, at.Y + s.MaxY * k);
        }

        /// <summary>Rotate a shape about <paramref name="pivot"/> (degrees, CCW).</summary>
        public static Shape Rot(Shape s, float deg, V2 pivot)
        {
            if (Math.Abs(deg) < 1e-4f) return s;
            var d = s.D;
            float ext = Math.Max(Math.Max(Math.Abs(s.MinX - pivot.X), Math.Abs(s.MaxX - pivot.X)), Math.Max(Math.Abs(s.MinY - pivot.Y), Math.Abs(s.MaxY - pivot.Y))) * 1.42f;
            return new Shape(p => d(pivot + (p - pivot).Rotate(-deg)), pivot.X - ext, pivot.Y - ext, pivot.X + ext, pivot.Y + ext);
        }
    }
}
