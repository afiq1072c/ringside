using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Animation.Pixel
{
    /// <summary>Head styles (same order as Ringside.Data.HeadVariant so the Unity side can cast).</summary>
    public enum PixelHead { Bald = 0, ShortHair = 1, Mohawk = 2, LongHair = 3, Mask = 4 }

    /// <summary>Baked body types (light, standard, heavy); Auto picks from the archetype.</summary>
    public enum PixelBody { Auto = 0, Light = 1, Standard = 2, Heavy = 3 }

    /// <summary>What a pixel wrestler looks like: the palette-swap colors + head + build. Pure C#.</summary>
    public sealed class PixelLook
    {
        public Rgba Skin = Rgba.Hex(0xF0BC8F);
        /// <summary>Trunks / tights.</summary>
        public Rgba Trunks = Rgba.Hex(0xD92E33);
        /// <summary>Boots, knee pads, mask.</summary>
        public Rgba Boots = Rgba.Hex(0xFAD933);
        public Rgba Hair = Rgba.Hex(0x33210F);
        public PixelHead Head = PixelHead.ShortHair;
        public Archetype Archetype = Archetype.Technician;
        /// <summary>Full-length tights instead of trunks + bare legs.</summary>
        public bool Tights;
        /// <summary>Singlet: the torso takes the Trunks colour too (the legs stay bare unless <see cref="Tights"/>, which makes it a full bodysuit).</summary>
        public bool Singlet;
        /// <summary>Knee pad colour; when <see cref="CustomPads"/> is false the pads are the boots' light tone, as before.</summary>
        public Rgba Pads = Rgba.Hex(0xFFFFFF);
        public bool CustomPads;
        /// <summary>Body type; Auto = from <see cref="Archetype"/> (Powerhouse heavy, HighFlyer light, others standard).</summary>
        public PixelBody Body = PixelBody.Auto;

        /// <summary>The body type actually drawn (Auto resolved).</summary>
        public PixelBody BodyResolved => Body != PixelBody.Auto ? Body :
            Archetype == Archetype.Powerhouse ? PixelBody.Heavy : Archetype == Archetype.HighFlyer ? PixelBody.Light : PixelBody.Standard;
        /// <summary>The referee: striped short-sleeved shirt (white with dark stripes), trousers in the Trunks colour,
        /// shoes in the Boots colour, no knee pads, a slimmer build; poses come from <see cref="PixelRefereePoses"/>.</summary>
        public bool Referee;
        /// <summary>A gold ring robe over the gear, for the walk to the ring (<see cref="PixelRobe"/>).</summary>
        public bool Robe;

        public PixelLook InRobe() { var l = (PixelLook)MemberwiseClone(); l.Robe = true; return l; }

        /// <summary>Stable key for sprite caches.</summary>
        public string Key => $"{Skin}{Trunks}{Boots}{Hair}{(int)Head}{(int)Archetype}{(Tights ? 1 : 0)}{(Singlet ? 1 : 0)}{(CustomPads ? Pads.ToString() : "-")}{(int)BodyResolved}{(Referee ? "R" : "")}{(Robe ? "G" : "")}";
    }

    /// <summary>Body build per archetype: overall scale + limb/torso thickness (radii in px).</summary>
    public struct PixelBuild
    {
        public float Scale, Chest, Waist, Arm, Hand, Thigh, Shin, HeadRx, HeadRy;

        /// <summary>The referee: a touch smaller and slimmer than any wrestler.</summary>
        public static PixelBuild Referee => new PixelBuild { Scale = 0.95f, Chest = 5.4f, Waist = 4.6f, Arm = 1.6f, Hand = 1.9f, Thigh = 2.0f, Shin = 1.7f, HeadRx = 3.5f, HeadRy = 4.1f };

        public static PixelBuild For(Archetype a)
        {
            switch (a)
            {
                case Archetype.Powerhouse: return new PixelBuild { Scale = 1.05f, Chest = 7.6f, Waist = 6.4f, Arm = 2.4f, Hand = 2.6f, Thigh = 2.7f, Shin = 2.2f, HeadRx = 3.7f, HeadRy = 4.2f };
                case Archetype.HighFlyer: return new PixelBuild { Scale = 0.95f, Chest = 5.4f, Waist = 4.2f, Arm = 1.75f, Hand = 2.1f, Thigh = 2.0f, Shin = 1.6f, HeadRx = 3.5f, HeadRy = 4.1f };
                case Archetype.Showman: return new PixelBuild { Scale = 1.0f, Chest = 6.5f, Waist = 5.2f, Arm = 2.1f, Hand = 2.3f, Thigh = 2.3f, Shin = 1.9f, HeadRx = 3.6f, HeadRy = 4.2f };
                default: return new PixelBuild { Scale = 1.0f, Chest = 6.0f, Waist = 4.8f, Arm = 2.0f, Hand = 2.2f, Thigh = 2.2f, Shin = 1.8f, HeadRx = 3.6f, HeadRy = 4.2f };
            }
        }
    }

    /// <summary>
    /// Paints Fire Pro-sized wrestler sprites (64x64 cell, ~43 px tall, facing right, feet on
    /// Balance.PixelCellFootRow) with hard pixels from a <see cref="PixelSkeleton"/>: five layers back to
    /// front (back arm, back leg, body+head, front leg, front arm), each with its own dark 1 px outline,
    /// 2-tone shading (back/bottom edge shaded, top edge lit; back limbs fully shaded) and a small
    /// indexed palette that is swapped per wrestler. Pure C#: the Unity side uploads the canvases.
    /// </summary>
    public static class PixelWrestlerPainter
    {
        // Palette indices.
        const byte None = 0, Outline = 1, Skin = 2, SkinShade = 3, SkinLight = 4, Trunk = 5, TrunkShade = 6, Boot = 7, BootShade = 8,
            Hair = 9, HairShade = 10, White = 11, Eye = 12, Pad = 13, TrunkLight = 14, WhiteShade = 15, Stripe = 16, PadCol = 17, PadColShade = 18;
        const int PaletteSize = 19;
        public static readonly Rgba OutlineColor = Rgba.Hex(0x140E1C);

        static int N => Balance.PixelCell;

        public static Rgba[] Palette(PixelLook look)
        {
            float k = Balance.PixelShadeFactor, l = Balance.PixelLightAmount;
            var p = new Rgba[PaletteSize];
            p[Outline] = OutlineColor;
            p[Skin] = look.Skin; p[SkinShade] = look.Skin.Shade(k + 0.08f); p[SkinLight] = look.Skin.Lighten(l * 0.7f);
            p[Trunk] = Visible(look.Trunks); p[TrunkShade] = p[Trunk].Shade(k); p[TrunkLight] = p[Trunk].Lighten(l);
            p[Boot] = Visible(look.Boots); p[BootShade] = p[Boot].Shade(k); p[Pad] = p[Boot].Lighten(l);
            p[Hair] = Visible(look.Hair); p[HairShade] = p[Hair].Shade(k);
            p[White] = Rgba.Hex(0xF4F1EA); p[WhiteShade] = Rgba.Hex(0xB9B3C4);
            p[Eye] = OutlineColor;
            p[Stripe] = Rgba.Hex(0x2A2733);
            if (look.CustomPads) { p[PadCol] = Visible(look.Pads); p[PadColShade] = p[PadCol].Shade(k); }
            else { p[PadCol] = p[Pad]; p[PadColShade] = p[BootShade]; }
            if (look.Referee) { p[Boot] = look.Boots; p[BootShade] = look.Boots.Shade(k); p[Pad] = look.Boots.Lighten(l * 0.6f); p[PadCol] = p[Pad]; p[PadColShade] = p[BootShade]; }
            return p;
        }

        /// <summary>Very dark gear would vanish into the outline: lift it a little.</summary>
        static Rgba Visible(Rgba c) => c.Luma < 48 ? c.Lighten(0.16f) : c;

        static byte ShadeOf(byte c)
        {
            switch (c)
            {
                case Skin: case SkinLight: return SkinShade;
                case Trunk: case TrunkLight: return TrunkShade;
                case Boot: case Pad: return BootShade;
                case PadCol: return PadColShade;
                case Hair: return HairShade;
                case White: return WhiteShade;
                default: return c;
            }
        }

        static byte LightOf(byte c)
        {
            switch (c)
            {
                case Skin: return SkinLight;
                case Trunk: return TrunkLight;
                case Boot: return Pad;
                default: return c;
            }
        }

        /// <summary>All sprites of one wrestler, by sprite name (see <see cref="PixelPoseMap.SpriteNames"/>).</summary>
        public static Dictionary<string, PixelCanvas> PaintAll(PixelLook look)
        {
            var d = new Dictionary<string, PixelCanvas>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in AllSpriteNames()) d[n] = Paint(look, n);
            return d;
        }

        /// <summary>Every sprite name a wrestler has: the pose map's, plus the baked motion frames.</summary>
        public static HashSet<string> AllSpriteNames()
        {
            var names = new HashSet<string>(PixelPoseMap.SpriteNames, StringComparer.OrdinalIgnoreCase);
            var motion = PixelMotionLibrary.Active;
            if (motion != null) names.UnionWith(motion.ShownNames);
            return names;
        }

        public static PixelCanvas Paint(PixelLook look, string spriteName)
        {
            look = look ?? new PixelLook();
            if (look.Referee) return PaintSkeleton(look, PixelRefereePoses.Get(spriteName));
            var baked = PixelMotionLibrary.Active?.Paint(look, spriteName);
            if (baked != null) return baked;
            return PaintSkeleton(look, PixelPoses.Get(PixelPoseMap.SpriteFor(spriteName)));
        }

        /// <summary>Paint one hand-authored skeleton with <paramref name="look"/> (no baked frames).</summary>
        public static PixelCanvas PaintSkeleton(PixelLook look, PixelSkeleton pose)
        {
            var parts = look.Robe && !look.Referee ? new byte[N * N] : null;
            var idx = PaintIndices(look, pose, parts);
            if (!look.Referee) GearTrim(idx, N, N);
            var pal = Palette(look);
            var c = new PixelCanvas(N, N);
            for (int i = 0; i < idx.Length; i++) if (idx[i] != None) c.Pixels[i] = pal[idx[i]];
            if (parts != null) PixelRobe.PutOn(c, idx, parts, 1);
            return c;
        }

        /// <summary>
        /// Gear edges a match-sized sprite can still carry, to match the life-size cutscene art: a white line round
        /// the top of each boot and a light waistband on the trunks, wherever bare skin meets them. Colour only; the
        /// silhouette and every pose are unchanged. <paramref name="idx"/> holds palette indices.
        /// </summary>
        public static void GearTrim(byte[] idx, int w, int h)
        {
            for (int y = h - 1; y > 0; y--) // bottom up, so a trimmed pixel never counts as skin for the one below
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    byte above = idx[i - w];
                    if (above != Skin && above != SkinShade && above != SkinLight) continue;
                    if (idx[i] == Boot || idx[i] == BootShade || idx[i] == Pad) idx[i] = idx[i] == BootShade ? WhiteShade : White;
                    else if (idx[i] == Trunk) idx[i] = TrunkLight;
                }
        }

        /// <summary>
        /// The hit flash: the same sprite washed toward white (Balance.PixelHitFlashWhite), outline kept. A fully white
        /// silhouette erased the pose on exactly the impact frame a viewer needs to read; the wash keeps the shading,
        /// gear and limbs visible while still popping.
        /// </summary>
        public static PixelCanvas WhiteSilhouette(PixelCanvas src)
        {
            var o = new PixelCanvas(src.Width, src.Height) { OriginX = src.OriginX, OriginY = src.OriginY };
            for (int i = 0; i < src.Pixels.Length; i++)
            {
                var p = src.Pixels[i];
                if (p.A == 0) continue;
                o.Pixels[i] = p.Equals(OutlineColor) ? OutlineColor : p.Lighten(Balance.PixelHitFlashWhite);
            }
            return o;
        }

        /// <summary>Soft ground shadow (drawn under the feet, stays on the floor when the body leaves it).</summary>
        public static PixelCanvas Shadow(int w = 22, int h = 6)
        {
            var c = new PixelCanvas(w, h);
            c.FillEllipse(w / 2f, h / 2f, w / 2f, h / 2f, new Rgba(10, 6, 20, 90));
            c.FillEllipse(w / 2f, h / 2f, w / 2f - 3, h / 2f - 1, new Rgba(10, 6, 20, 140));
            return c;
        }

        // ------------------------------------------------------------------ rasterizer

        sealed class Layer
        {
            public readonly byte[] C = new byte[Balance.PixelCell * Balance.PixelCell];
            public bool Has(int x, int y) => x >= 0 && y >= 0 && x < Balance.PixelCell && y < Balance.PixelCell && C[y * Balance.PixelCell + x] != None;
        }

        // Sprite space -> cell: x=0 is the center of column 32, y=0 the center of the foot row.
        static float CellX(float x) => 32.5f + x;
        static float CellY(float y) => Balance.PixelCellFootRow + 0.5f - y;

        static void Capsule(Layer L, Pt a, Pt b, float ra, float rb, byte color, Func<float, byte> colorAt = null)
        {
            float ax = CellX(a.X), ay = CellY(a.Y), bx = CellX(b.X), by = CellY(b.Y);
            float r = Math.Max(ra, rb);
            int x0 = (int)Math.Floor(Math.Min(ax, bx) - r - 1), x1 = (int)Math.Ceiling(Math.Max(ax, bx) + r + 1);
            int y0 = (int)Math.Floor(Math.Min(ay, by) - r - 1), y1 = (int)Math.Ceiling(Math.Max(ay, by) + r + 1);
            float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            for (int y = Math.Max(0, y0); y <= Math.Min(N - 1, y1); y++)
                for (int x = Math.Max(0, x0); x <= Math.Min(N - 1, x1); x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float t = len2 < 1e-5f ? 0f : Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (py - ay) * dy) / len2));
                    float cx = ax + dx * t, cy = ay + dy * t;
                    float rr = ra + (rb - ra) * t;
                    float ex = px - cx, ey = py - cy;
                    if (ex * ex + ey * ey <= rr * rr + 0.05f) L.C[y * N + x] = colorAt != null ? colorAt(t) : color;
                }
        }

        static void Disc(Layer L, Pt c, float r, byte color) => Capsule(L, c, c, r, r, color);

        /// <summary>Composite a layer: own outline (4-neighbour), then shaded fill. <paramref name="parts"/> collects which
        /// part of the body each pixel shows, in the baked frames' flags.</summary>
        static void Composite(byte[] dst, Layer L, bool back, byte[] parts = null, byte part = 0, Pt hand = default)
        {
            if (parts != null)
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        if (!L.Has(x, y) && !L.Has(x - 1, y) && !L.Has(x + 1, y) && !L.Has(x, y - 1) && !L.Has(x, y + 1)) continue;
                        byte p = part;
                        if (L.C[y * N + x] == PadCol) p |= PixelMotionLibrary.FlagKneePad;
                        float dx = x + 0.5f - CellX(hand.X), dy = y + 0.5f - CellY(hand.Y);
                        if (part == PixelMotionLibrary.FlagSleeve && dx * dx + dy * dy < 7f) p |= PixelMotionLibrary.FlagShaft; // the bare hand
                        parts[y * N + x] = p;
                    }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    if (L.Has(x, y)) continue;
                    if (L.Has(x - 1, y) || L.Has(x + 1, y) || L.Has(x, y - 1) || L.Has(x, y + 1)) dst[y * N + x] = Outline;
                }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    byte c = L.C[y * N + x];
                    if (c == None) continue;
                    if (c == Eye || c == Outline) { dst[y * N + x] = c; continue; }
                    if (back) c = ShadeOf(c);
                    else if (!L.Has(x - 1, y) || !L.Has(x, y + 1)) c = ShadeOf(c);
                    else if (!L.Has(x, y - 1) || !L.Has(x, y - 2)) c = LightOf(c);
                    dst[y * N + x] = c;
                }
        }

        static byte[] PaintIndices(PixelLook look, PixelSkeleton pose, byte[] parts = null)
        {
            bool r = look.Referee;
            var b = r ? PixelBuild.Referee : PixelBuild.For(look.Archetype);
            var s = pose.Scale(b.Scale);
            // Big shoulders swallow the head: drop them a little and push the head out, so a neck shows.
            if (!r && look.BodyResolved == PixelBody.Heavy)
            {
                var up = (s.Neck - s.Pelvis).Normalized;
                s.ShB = s.ShB - up * 2f; s.ShF = s.ShF - up * 2f;
                s.Head += up * 1f;
                s.Neck = s.Neck - up * 1.5f;
            }
            var dst = new byte[N * N];
            if (s.View != PixelView.Side) { PaintFacing(dst, look, s, b, parts); if (r) { Stripes(dst); Uniform(dst); } return dst; }

            // Back arm, back leg (shaded: depth), body + head, front leg, front arm.
            bool tights = look.Tights || r;
            var la = new Layer(); Arm(la, s.ShB, s.ElB, s.HaB, b, r, s.FingersB); Composite(dst, la, true, parts, PixelMotionLibrary.FlagSleeve, s.HaB);
            var ll = new Layer(); Leg(ll, s.HipB, s.KnB, s.AnB, b, tights, s.ToesDown, r); Composite(dst, ll, true, parts, PixelMotionLibrary.FlagLeg);
            var body = new Layer(); Torso(body, s, b, r, look.Singlet); Composite(dst, body, false, parts);
            var head = new Layer(); HeadLayer(head, s, b, look); Composite(dst, head, false, parts, PixelMotionLibrary.FlagHead);
            var lf = new Layer(); Leg(lf, s.HipF, s.KnF, s.AnF, b, tights, s.ToesDown, r); Composite(dst, lf, false, parts, PixelMotionLibrary.FlagLeg);
            var af = new Layer(); Arm(af, s.ShF, s.ElF, s.HaF, b, r, s.FingersF); Composite(dst, af, false, parts, PixelMotionLibrary.FlagSleeve, s.HaF);
            Face(dst, s, b, look);
            if (r) { Stripes(dst); Uniform(dst); }
            return dst;
        }

        /// <summary>A black collar and belt, and trousers without the tights' highlight.</summary>
        static void Uniform(byte[] dst)
        {
            for (int y = N - 1; y > 0; y--)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    byte c = dst[i], above = dst[i - N];
                    bool shirt = c == White || c == WhiteShade || c == Stripe;
                    if (c == TrunkLight) c = dst[i] = Trunk;
                    if (shirt && y > 1 && (above == Skin || above == SkinShade) && dst[i - 2 * N] != White) dst[i] = Stripe;
                    else if ((c == Trunk || c == TrunkShade) && (above == White || above == WhiteShade || above == Stripe)) dst[i] = BootShade;
                }
        }

        /// <summary>The referee's shirt: every Balance.PixelRefStripePeriod-th column of white cloth becomes a dark stripe.</summary>
        static void Stripes(byte[] dst)
        {
            int period = Math.Max(2, Balance.PixelRefStripePeriod);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    byte c = dst[y * N + x];
                    if ((c == White || c == WhiteShade) && x % period == 0) dst[y * N + x] = Stripe;
                }
        }

        /// <summary>
        /// Front view (facing the camera) / back view (facing away): both legs, the torso, the head, then both arms on
        /// top, none shaded as "behind". Shoulders sit on the build's chest width; feet are short ovals pointing at the
        /// viewer. The front view gets two eyes; the back view the back of the head (hair, mask laces).
        /// </summary>
        static void PaintFacing(byte[] dst, PixelLook look, PixelSkeleton s, PixelBuild b, byte[] parts = null)
        {
            float sw = Math.Max(0f, b.Chest - 6f) * 0.9f, hw = Math.Max(0f, b.Waist - 4.8f) * 0.5f;
            Pt Out(Pt p, float k) => new Pt(p.X + Math.Sign(p.X - s.Pelvis.X) * k, p.Y);
            var w = new PixelSkeleton
            {
                Head = s.Head, Neck = s.Neck, Pelvis = s.Pelvis, View = s.View, Hurt = s.Hurt,
                ShB = Out(s.ShB, sw), ElB = Out(s.ElB, sw), HaB = Out(s.HaB, sw), ShF = Out(s.ShF, sw), ElF = Out(s.ElF, sw), HaF = Out(s.HaF, sw),
                HipB = Out(s.HipB, hw), KnB = Out(s.KnB, hw), AnB = Out(s.AnB, hw), HipF = Out(s.HipF, hw), KnF = Out(s.KnF, hw), AnF = Out(s.AnF, hw),
            };
            bool back = s.View == PixelView.Back, r = look.Referee, tights = look.Tights || r;
            var lb = new Layer(); LegFacing(lb, w.HipB, w.KnB, w.AnB, b, tights, back, r); Composite(dst, lb, false, parts, PixelMotionLibrary.FlagLeg);
            var lf = new Layer(); LegFacing(lf, w.HipF, w.KnF, w.AnF, b, tights, back, r); Composite(dst, lf, false, parts, PixelMotionLibrary.FlagLeg);
            var body = new Layer(); TorsoFacing(body, w, b, r, look.Singlet); Composite(dst, body, false, parts);
            var head = new Layer(); HeadFacing(head, w, b, look, back); Composite(dst, head, false, parts, PixelMotionLibrary.FlagHead);
            var ab = new Layer(); Arm(ab, w.ShB, w.ElB, w.HaB, b, r, s.FingersB); Composite(dst, ab, false, parts, PixelMotionLibrary.FlagSleeve, w.HaB);
            var af = new Layer(); Arm(af, w.ShF, w.ElF, w.HaF, b, r, s.FingersF); Composite(dst, af, false, parts, PixelMotionLibrary.FlagSleeve, w.HaF);
            if (!back) FaceFront(dst, w, b, look);
        }

        /// <summary>Front/back torso: a V from the shoulders to a narrower waist, trunks as a short band over both hips.</summary>
        static void TorsoFacing(Layer L, PixelSkeleton s, PixelBuild b, bool referee = false, bool singlet = false)
        {
            Capsule(L, s.Neck, s.Head, 1.7f, 1.7f, Skin);
            var up = (s.Neck - s.Pelvis).Normalized;
            var chest = s.Neck - up * 3f;
            Capsule(L, chest, s.Pelvis + up * 2f, b.Chest * 0.95f, b.Waist * 0.85f, singlet ? Trunk : referee ? White : Skin);
            float r = Math.Max(2.2f, b.Waist * 0.55f);
            Capsule(L, s.HipB + up * 1f, s.HipF + up * 1f, r, r, Trunk);
        }

        static void LegFacing(Layer L, Pt hip, Pt kn, Pt an, PixelBuild b, bool tights, bool back, bool referee = false)
        {
            float boot = referee ? 0.86f : 0.4f;
            Capsule(L, hip, kn, b.Thigh, b.Thigh - 0.3f, Skin, t => tights || t < 0.42f ? Trunk : Skin);
            Capsule(L, kn, an, b.Shin, b.Shin, Skin, t => t > boot ? Boot : tights ? Trunk : Skin);
            Capsule(L, an + new Pt(-0.8f, -0.6f), an + new Pt(0.8f, -0.6f), b.Shin - 0.1f, b.Shin - 0.1f, Boot);
            if (!back && !referee) Disc(L, kn, b.Shin + 0.3f, PadCol);
        }

        static void HeadFacing(Layer L, PixelSkeleton s, PixelBuild b, PixelLook look, bool back)
        {
            var u = (s.Head - s.Neck).Normalized;
            var f = new Pt(u.Y, -u.X); // screen-lateral
            float hx = CellX(s.Head.X), hy = CellY(s.Head.Y);
            float rx = b.HeadRx * 0.95f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float ox = x + 0.5f - hx, oy = hy - (y + 0.5f);
                    float du = ox * u.X + oy * u.Y, df = ox * f.X + oy * f.Y, adf = Math.Abs(df);
                    float e = (df * df) / (rx * rx) + (du * du) / (b.HeadRy * b.HeadRy);
                    bool inHead = e <= 1.02f;
                    byte c = None;
                    switch (look.Head)
                    {
                        case PixelHead.ShortHair:
                            if (inHead) c = back ? (du > -2.2f ? Hair : Skin) : (du > 1.4f || (adf > rx - 1.1f && du > 0f) ? Hair : Skin);
                            break;
                        case PixelHead.Mohawk:
                            if (inHead) c = du > (back ? -1.5f : 1.5f) && adf < 1.0f ? Hair : Skin;
                            else if (du > 0 && du < b.HeadRy + 2.6f && adf < 0.9f) c = Hair;
                            break;
                        case PixelHead.LongHair:
                            if (inHead) c = back || du > 1.0f || adf > rx - 1.3f ? Hair : Skin;
                            else if (back ? (adf < rx + 0.6f && du < 0.5f && du > -b.HeadRy - 4.5f)
                                          : (adf > rx - 1.4f && adf < rx + 1.3f && du < 0.5f && du > -b.HeadRy - 2.5f)) c = Hair;
                            break;
                        case PixelHead.Mask:
                            if (inHead) c = back && adf < 0.6f && du < 1.5f && du > -2.5f ? BootShade : Boot;
                            break;
                        default:
                            if (inHead) c = Skin;
                            break;
                    }
                    if (c != None) L.C[y * N + x] = c;
                }
        }

        static void FaceFront(byte[] dst, PixelSkeleton s, PixelBuild b, PixelLook look)
        {
            var u = (s.Head - s.Neck).Normalized;
            var f = new Pt(u.Y, -u.X);
            void Put(int x, int y, byte c) { if (x >= 0 && y >= 0 && x < N && y < N && dst[y * N + x] != None && dst[y * N + x] != Outline) dst[y * N + x] = c; }
            foreach (int side in new[] { -1, 1 })
            {
                var eye = s.Head + f * (side * 1.6f) + u * 0.5f;
                int ex = (int)Math.Floor(CellX(eye.X)), ey = (int)Math.Floor(CellY(eye.Y));
                if (look.Head == PixelHead.Mask) { Put(ex, ey, White); Put(ex + side, ey, White); Put(ex, ey - 1, White); }
                Put(ex, ey, Eye);
                if (!s.Hurt) Put(ex, ey - 1, Eye);
            }
        }

        static PixelSkeleton Scale(this PixelSkeleton p, float k) => Math.Abs(k - 1f) < 1e-3f ? p : p.Scaled(k);

        /// <param name="sleeve">Referee: a short white sleeve over the upper arm.</param>
        /// <param name="fingers">Raised fingers (0 = a fist / flat hand): 1 px digits fanned out past the hand, so a count reads.</param>
        static void Arm(Layer L, Pt sh, Pt el, Pt ha, PixelBuild b, bool sleeve = false, int fingers = 0)
        {
            Capsule(L, sh, el, b.Arm + 0.4f, b.Arm, Skin, sleeve ? (Func<float, byte>)(t => t < 0.6f ? White : Skin) : null);
            Capsule(L, el, ha, b.Arm, b.Arm - 0.1f, Skin);
            Disc(L, ha, b.Hand, Skin);
            if (fingers <= 0) return;
            var dir = (ha - el).Normalized;
            int n = Math.Min(5, fingers);
            float step = Balance.PixelRefFingerSpreadDeg * (float)Math.PI / 180f;
            for (int i = 0; i < n; i++)
            {
                float ang = (i - (n - 1) * 0.5f) * step;
                float ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
                var fd = new Pt(dir.X * ca - dir.Y * sa, dir.X * sa + dir.Y * ca);
                var from = ha + fd * (b.Hand - 0.2f);
                Capsule(L, from, from + fd * Balance.PixelRefFingerPx, 0.45f, 0.45f, Skin);
            }
        }

        static void Leg(Layer L, Pt hip, Pt kn, Pt an, PixelBuild b, bool tights, bool toesDown = false, bool referee = false)
        {
            float boot = referee ? 0.86f : 0.4f;
            Capsule(L, hip, kn, b.Thigh, b.Thigh - 0.3f, Skin, t => tights || t < 0.42f ? Trunk : Skin);
            Capsule(L, kn, an, b.Shin, b.Shin, Skin, t => t > boot ? Boot : tights ? Trunk : Skin);
            // Foot points along the shin's forward normal (toes forward when standing).
            var d = (an - kn).Normalized;
            var toe = an + new Pt(-d.Y, d.X) * (toesDown ? -3f : 3f) + d * 0.5f;
            Capsule(L, an, toe, b.Shin, b.Shin - 0.4f, Boot);
            if (!referee) Disc(L, kn, b.Shin + 0.4f, PadCol);
        }

        static void Torso(Layer L, PixelSkeleton s, PixelBuild b, bool referee = false, bool singlet = false)
        {
            Capsule(L, s.Neck, s.Head, 1.6f, 1.6f, Skin);
            var up = (s.Neck - s.Pelvis).Normalized;
            var chest = s.Neck - up * 2.5f;
            Capsule(L, chest, s.Pelvis, b.Chest, b.Waist, Skin, t => singlet || t > (referee ? 0.8f : 0.68f) ? Trunk : referee ? White : Skin);
            // Hips: a trunks block joining both thighs.
            Capsule(L, s.HipB, s.HipF, b.Waist - 0.6f, b.Waist - 0.6f, Trunk);
        }

        static float Dist(Pt a, Pt b) => (a - b).Length;

        static void HeadLayer(Layer L, PixelSkeleton s, PixelBuild b, PixelLook look)
        {
            var u = (s.Head - s.Neck).Normalized;          // head up
            var f = new Pt(u.Y, -u.X);                      // face direction (forward when upright)
            if (s.FaceDown) f = f * -1f;                    // lying face down: the back of the head is up
            float hx = CellX(s.Head.X), hy = CellY(s.Head.Y);
            float tf = Pt.Dot(s.HairTrail, f), tu = Pt.Dot(s.HairTrail, u); // secondary motion: loose hair trails
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // Sprite-space offset from the head center (y up).
                    float ox = x + 0.5f - hx, oy = hy - (y + 0.5f);
                    float du = ox * u.X + oy * u.Y, df = ox * f.X + oy * f.Y;
                    float e = (df * df) / (b.HeadRx * b.HeadRx) + (du * du) / (b.HeadRy * b.HeadRy);
                    bool inHead = e <= 1.02f;
                    byte c = None;
                    switch (look.Head)
                    {
                        case PixelHead.ShortHair:
                            if (inHead) c = du > 1.2f || (df < -1.2f && du > -1.5f) ? Hair : Skin;
                            break;
                        case PixelHead.Mohawk:
                            if (inHead) c = du > 1.5f && Math.Abs(df + 0.3f) < 1.3f ? Hair : Skin;
                            else if (du > 0 && du < b.HeadRy + 2.6f && Math.Abs(df + 0.3f - tf * Math.Max(0f, du - b.HeadRy) * 0.5f) < 1.1f) c = Hair;
                            break;
                        case PixelHead.LongHair:
                            if (inHead) c = du > 0.9f || df < -0.6f ? Hair : Skin;
                            else
                            {
                                float k = Math.Max(0f, Math.Min(1f, -du / (b.HeadRy + 1.5f)));
                                float hf = df - tf * k, hu = du - tu * k;
                                if (hf < -0.5f && hf > -b.HeadRx - 1.4f && hu < 0.5f && hu > -b.HeadRy - 1.5f) c = Hair;
                            }
                            break;
                        case PixelHead.Mask:
                            if (inHead) c = Boot;
                            break;
                        default:
                            if (inHead) c = Skin;
                            break;
                    }
                    if (c != None) L.C[y * N + x] = c;
                }
        }

        static void Face(byte[] dst, PixelSkeleton s, PixelBuild b, PixelLook look)
        {
            if (s.FaceDown) return;
            var u = (s.Head - s.Neck).Normalized;
            var f = new Pt(u.Y, -u.X);
            var eye = s.Head + f * (b.HeadRx - 1.4f) + u * 0.6f;
            int ex = (int)Math.Floor(CellX(eye.X)), ey = (int)Math.Floor(CellY(eye.Y));
            void Put(int x, int y, byte c) { if (x >= 0 && y >= 0 && x < N && y < N && dst[y * N + x] != None && dst[y * N + x] != Outline) dst[y * N + x] = c; }
            if (look.Head == PixelHead.Mask)
            {
                // White eye patch around the eye.
                Put(ex, ey, White); Put(ex - 1, ey, White); Put(ex, ey - 1, White); Put(ex - 1, ey - 1, White);
            }
            if (s.Hurt) { Put(ex, ey, Eye); Put(ex - 1, ey, Eye); }
            else { Put(ex, ey, Eye); Put(ex, ey - 1, Eye); }
        }
    }
}
