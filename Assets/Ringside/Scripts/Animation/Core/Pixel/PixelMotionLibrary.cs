using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>An RGBA image, row 0 = top (the loader converts from whatever its source uses).</summary>
    public sealed class PixelMotionAtlas
    {
        public int Width, Height;
        /// <summary>RGBA bytes, row 0 = top. R = palette index, G = flags, A = filled.</summary>
        public byte[] Rgba;
    }

    /// <summary>
    /// Baked wrestler frames rendered from 3D (the Blender sprite pipeline, tools outside the repo): palette-index
    /// atlases + a manifest that maps game sprite names to frames. Pure C#. When <see cref="Active"/> is set (the
    /// Unity loader sets it when Balance.PixelUseBlenderMotion is on and the assets load), the pixel renderer
    /// uses these frames for the sprites they cover and the procedural painter for everything else.
    /// <list type="bullet">
    /// <item>Pixels hold PixelWrestlerPainter's palette indices, so palette swaps work the same way.</item>
    /// <item>A sprite can have sub-frames that step over its hold (get-up: all fours, then rising); the shown names
    /// are "name" then "name~1", "name~2".</item>
    /// <item>Locked pairs: the attacker frame is a whole body; the defender ("shown name@d") is the part of the
    /// rendered pair he owns, drawn in front at Dx along the attacker's facing, so the contact points line up.</item>
    /// <item>Head styles: short and long hair are baked; bald / mohawk / mask, tights, singlet and knee pads recolor flagged pixels. Light and heavy bodies are separate atlases sharing the standard frame rects.</item>
    /// </list>
    /// </summary>
    public sealed class PixelMotionLibrary
    {
        public const byte FlagHead = 1, FlagLeg = 2, FlagEyePatch = 4, FlagTorso = 8, FlagKneePad = 16;
        /// <summary>Large frames only: arm skin a sleeve covers, the boot shaft trousers cover, and the pixel where the
        /// face is drawn.</summary>
        public const byte FlagSleeve = 32, FlagShaft = 64, FlagUpperArm = 128; // arm + shaft bit = a bare hand
        /// <summary>Large frames only, on the body: a drawn detail (muscle line, trim, lace) that flat cloth hides.
        /// The same bit as <see cref="FlagEyePatch"/>, which only counts on the head.</summary>
        public const byte FlagDetail = 4;
        public const string DefenderSuffix = "@d", SubFrameMark = "~";

        /// <summary>The library the pixel renderer uses (null = procedural sprites only).</summary>
        public static PixelMotionLibrary Active { get; set; }

        struct Frame { public int X, Y, W, H, Ox, Oy; }
        struct Sub { public string Frame; public int Hold; }
        struct PairInfo { public string Def; public int Dx; public bool Faces, Carried; }

        readonly Dictionary<string, Frame> _frames = new Dictionary<string, Frame>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, Sub[]> _sprites = new Dictionary<string, Sub[]>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, PairInfo> _pairs = new Dictionary<string, PairInfo>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Shown sprite name -> frame id (sub-frames and defender cuts included).</summary>
        readonly Dictionary<string, string> _shown = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Per-archetype replacements for single-frame sprites (entrance, taunt, celebrate...): archetype -> shown name -> frame id.</summary>
        readonly Dictionary<string, Dictionary<string, string>> _arch = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        PixelMotionAtlas _short, _long;
        /// <summary>Manifest "detail": how many times larger than a match sprite these frames are (1 = match size).</summary>
        int _detail = 1;
        /// <summary>Optional light/heavy body atlases (same frame rects and anchors as the standard ones); null = use standard.</summary>
        PixelMotionAtlas _lightShort, _lightLong, _heavyShort, _heavyLong;
        PixelMotionAtlas _referee;

        /// <summary>Every sprite name this library draws (pass to the painter's sprite set).</summary>
        public IEnumerable<string> ShownNames => _shown.Keys;
        public IEnumerable<string> BaseSprites => _sprites.Keys;

        public bool Covers(string spriteName) => spriteName != null && _shown.ContainsKey(spriteName);

        /// <summary>
        /// Parse a manifest (pixel_motion.json) and its atlases. <paramref name="loadAtlas"/> gets the atlas names from
        /// the manifest and returns null when one is missing. Returns null when the manifest or the short-hair atlas is
        /// unusable, so the caller falls back to the procedural sprites.
        /// </summary>
        public static PixelMotionLibrary Load(string manifestJson, Func<string, PixelMotionAtlas> loadAtlas, List<string> errors = null)
        {
            try
            {
                var root = MiniJson.Obj(MiniJson.Parse(manifestJson ?? ""));
                if (root == null) throw new FormatException("manifest root must be an object");
                var lib = new PixelMotionLibrary();
                var atl = MiniJson.Obj(root.TryGetValue("atlases", out var a) ? a : null);
                if (atl == null) throw new FormatException("no atlases");
                if (root.TryGetValue("detail", out var dt)) lib._detail = Math.Max(1, I(dt));
                lib._short = Checked(loadAtlas(MiniJson.Str(atl, "short")));
                lib._long = Checked(loadAtlas(MiniJson.Str(atl, "long"))) ?? lib._short;
                if (lib._short == null) throw new FormatException("short-hair atlas missing");
                lib._lightShort = Checked(loadAtlas(MiniJson.Str(atl, "light_short")));
                lib._lightLong = Checked(loadAtlas(MiniJson.Str(atl, "light_long"))) ?? lib._lightShort;
                lib._heavyShort = Checked(loadAtlas(MiniJson.Str(atl, "heavy_short")));
                lib._heavyLong = Checked(loadAtlas(MiniJson.Str(atl, "heavy_long"))) ?? lib._heavyShort;
                string referee = MiniJson.Str(atl, "referee");
                if (!string.IsNullOrEmpty(referee)) lib._referee = Checked(loadAtlas(referee));

                foreach (var kv in MiniJson.Obj(root["frames"]))
                {
                    var r = MiniJson.Arr(kv.Value);
                    var f = new Frame { X = I(r[0]), Y = I(r[1]), W = I(r[2]), H = I(r[3]), Ox = I(r[4]), Oy = I(r[5]) };
                    if (f.W <= 0 || f.H <= 0 || f.X < 0 || f.Y < 0 || f.X + f.W > lib._short.Width || f.Y + f.H > lib._short.Height)
                        throw new FormatException("frame outside the atlas: " + kv.Key);
                    lib._frames[kv.Key] = f;
                }
                if (root.TryGetValue("pairs", out var po))
                    foreach (var kv in MiniJson.Obj(po))
                    {
                        var p = MiniJson.Obj(kv.Value);
                        lib._pairs[kv.Key] = new PairInfo
                        {
                            Def = MiniJson.Str(p, "def"), Dx = (int)Math.Round(MiniJson.Num(p, "dx")),
                            Faces = MiniJson.Bool(p, "faces"), Carried = MiniJson.Bool(p, "carried"),
                        };
                    }
                foreach (var kv in MiniJson.Obj(root["sprites"]))
                {
                    var subs = new List<Sub>();
                    foreach (var o in MiniJson.Arr(kv.Value))
                    {
                        var d = MiniJson.Obj(o);
                        var id = MiniJson.Str(d, "frame");
                        if (!lib._frames.ContainsKey(id)) { errors?.Add("sprite " + kv.Key + ": missing frame " + id); subs.Clear(); break; }
                        subs.Add(new Sub { Frame = id, Hold = (int)MiniJson.Num(d, "hold") });
                    }
                    if (subs.Count == 0) continue;
                    string name = kv.Key.ToLowerInvariant();
                    lib._sprites[name] = subs.ToArray();
                    for (int k = 0; k < subs.Count; k++)
                    {
                        string shown = k == 0 ? name : name + SubFrameMark + k;
                        lib._shown[shown] = subs[k].Frame;
                        if (lib._pairs.TryGetValue(subs[k].Frame, out var pi) && lib._frames.ContainsKey(pi.Def))
                            lib._shown[shown + DefenderSuffix] = pi.Def;
                    }
                }
                if (root.TryGetValue("archetype_sprites", out var ao) && MiniJson.Obj(ao) != null)
                    foreach (var ak in MiniJson.Obj(ao))
                    {
                        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var sk in MiniJson.Obj(ak.Value))
                        {
                            var arr = MiniJson.Arr(sk.Value);
                            var id = arr != null && arr.Count > 0 ? MiniJson.Str(MiniJson.Obj(arr[0]), "frame") : "";
                            if (lib._frames.ContainsKey(id)) map[sk.Key] = id;
                            else errors?.Add("archetype sprite " + ak.Key + "/" + sk.Key + ": missing frame " + id);
                        }
                        lib._arch[ak.Key] = map;
                    }
                return lib._sprites.Count > 0 ? lib : null;
            }
            catch (Exception e)
            {
                errors?.Add("pixel motion: " + e.Message);
                return null;
            }
        }

        static int I(object o) => (int)Math.Round(Convert.ToDouble(o));

        static PixelMotionAtlas Checked(PixelMotionAtlas a) =>
            a != null && a.Rgba != null && a.Width > 0 && a.Height > 0 && a.Rgba.Length >= a.Width * a.Height * 4 ? a : null;

        /// <summary>
        /// The sub-frame of <paramref name="baseSprite"/> to show after it has been held <paramref name="heldFrames"/>
        /// frames, or null when this library has no sub-frames for it.
        /// </summary>
        public string Animate(string baseSprite, long heldFrames)
        {
            if (baseSprite == null || !_sprites.TryGetValue(baseSprite, out var subs) || subs.Length < 2) return null;
            long t = Math.Max(0, heldFrames);
            for (int k = 0; k < subs.Length; k++)
            {
                if (subs[k].Hold <= 0 || t < subs[k].Hold) return k == 0 ? baseSprite.ToLowerInvariant() : baseSprite.ToLowerInvariant() + SubFrameMark + k;
                t -= subs[k].Hold;
            }
            return baseSprite.ToLowerInvariant() + SubFrameMark + (subs.Length - 1);
        }

        /// <summary>Locked-pair placement for an attacker showing <paramref name="shownAttackerSprite"/>.</summary>
        public bool TryGetPair(string shownAttackerSprite, out GrapplePair pair)
        {
            pair = default;
            if (shownAttackerSprite == null || !_shown.TryGetValue(shownAttackerSprite, out var id) || !_pairs.TryGetValue(id, out var p)) return false;
            if (!_shown.ContainsKey(shownAttackerSprite + DefenderSuffix)) return false;
            pair = new GrapplePair
            {
                Defender = shownAttackerSprite.ToLowerInvariant() + DefenderSuffix, Dx = p.Dx, Lift = 0,
                FacesAttacker = p.Faces, DefenderInFront = true, Carried = p.Carried,
            };
            return true;
        }

        /// <summary>The base sprite has a locked pair in this library (any sub-frame).</summary>
        public bool HasPair(string baseSprite)
        {
            if (baseSprite == null || !_sprites.TryGetValue(baseSprite, out var subs)) return false;
            foreach (var s in subs) if (_pairs.ContainsKey(s.Frame)) return true;
            return false;
        }

        /// <summary>Paint a shown sprite for one look (null when not covered). Same palette as the procedural painter.</summary>
        public PixelCanvas Paint(PixelLook look, string shownName) => Paint(look, shownName, PixelOutfit.Gear);

        /// <summary><see cref="Paint(PixelLook, string)"/> in street clothes (large frames only).</summary>
        public PixelCanvas Paint(PixelLook look, string shownName, PixelOutfit outfit)
        {
            if (shownName == null || !_shown.TryGetValue(shownName, out var id)) return null;
            look = look ?? new PixelLook();
            // entrance / taunt / celebrate poses differ per archetype
            if (_arch.Count > 0 && _arch.TryGetValue(look.Archetype.ToString(), out var byName) && byName.TryGetValue(shownName, out var archId)) id = archId;
            if (!_frames.TryGetValue(id, out var f)) return null;
            var atlas = AtlasFor(look);
            var pal = PixelWrestlerPainter.Palette(look);
            int lift = NeckLift(look, f, AtlasFor(look));
            var c = new PixelCanvas(f.W, f.H + lift) { OriginX = f.Ox, OriginY = f.Oy + lift };
            int stride = atlas.Width * 4;
            byte Idx(int x, int y) => x < 0 || y < 0 || x >= f.W || y >= f.H ? (byte)0 : atlas.Rgba[(f.Y + y) * stride + (f.X + x) * 4];
            var idx = new byte[f.W * f.H];
            for (int y = 0; y < f.H; y++)
                for (int x = 0; x < f.W; x++)
                {
                    int o = (f.Y + y) * stride + (f.X + x) * 4;
                    if (atlas.Rgba[o + 3] == 0) continue;
                    byte i = atlas.Rgba[o], fl = atlas.Rgba[o + 1];
                    if (i == 0 || i >= pal.Length) continue;
                    i = Restyle(i, fl, look, Idx(x, y - _detail));
                    if (look.Referee && _detail > 1) i = RefereeKit(i, atlas.Rgba[o], fl, x);
                    else if (outfit == PixelOutfit.Tracksuit) i = Tracksuit(i, atlas.Rgba[o], fl);
                    else if (outfit == PixelOutfit.Suit) i = Suit(i, atlas.Rgba[o], fl);
                    // Large singlets cover the whole body, also the back a bent wrestler shows above his chin.
                    if (_detail > 1 && look.Singlet && !look.Referee && (fl & (FlagHead | FlagSleeve | FlagLeg | FlagKneePad)) == 0)
                        i = i == Skin ? Trunk : i == SkinShade ? TrunkShade : i == SkinLight ? TrunkLight : i;
                    idx[y * f.W + x] = i;
                }
            if (look.Referee && _detail > 1) RefereeTrim(idx, Flags(look, shownName), f.W, f.H);
            if (!look.Referee && _detail == 1) PixelWrestlerPainter.GearTrim(idx, f.W, f.H);
            if (lift > 0) idx = RaiseHead(idx, Flags(look, shownName), f.W, f.H + lift, lift);
            for (int k = 0; k < idx.Length; k++) if (idx[k] != 0) c.Pixels[k] = pal[idx[k]];
            if (look.Robe && !look.Referee && outfit == PixelOutfit.Gear)
            {
                var parts = Flags(look, shownName);
                int up = lift * f.W; // the head went up by the neck: so does its flag
                if (up > 0) for (int k = up; k < parts.Length; k++) if ((parts[k] & FlagHead) != 0) parts[k - up] = FlagHead;
                PixelRobe.PutOn(c, idx, parts, _detail);
            }
            return c;
        }

        /// <summary>The G-channel flags of a shown frame, the same size and layout as <see cref="Paint(PixelLook, string)"/>'s
        /// canvas (0 where the frame is empty); null when not covered.</summary>
        public byte[] Flags(PixelLook look, string shownName)
        {
            if (shownName == null || !_shown.TryGetValue(shownName, out var id)) return null;
            look = look ?? new PixelLook();
            if (_arch.Count > 0 && _arch.TryGetValue(look.Archetype.ToString(), out var byName) && byName.TryGetValue(shownName, out var archId)) id = archId;
            if (!_frames.TryGetValue(id, out var f)) return null;
            var atlas = AtlasFor(look);
            int lift = NeckLift(look, f, AtlasFor(look));
            var flags = new byte[f.W * (f.H + lift)];
            for (int y = 0; y < f.H; y++)
                for (int x = 0; x < f.W; x++)
                {
                    int o = ((f.Y + y) * atlas.Width + f.X + x) * 4;
                    if (atlas.Rgba[o + 3] != 0) flags[(y + lift) * f.W + x] = atlas.Rgba[o + 1];
                }
            return flags;
        }

        /// <summary>
        /// Where a baked sprite's head and chest are, in the pixels of the canvas <see cref="Paint"/> returns (the middle
        /// of the pixels the atlas flags as head and torso). False when the sprite is not baked or has no head pixels.
        /// </summary>
        public bool TryGetHeadAndChest(PixelLook look, string shownName, out int headX, out int headY, out int chestX, out int chestY)
        {
            headX = headY = chestX = chestY = 0;
            if (shownName == null || !_shown.TryGetValue(shownName, out var id)) return false;
            look = look ?? new PixelLook();
            if (_arch.Count > 0 && _arch.TryGetValue(look.Archetype.ToString(), out var byName) && byName.TryGetValue(shownName, out var archId)) id = archId;
            if (!_frames.TryGetValue(id, out var f)) return false;
            var atlas = AtlasFor(look);
            int hn = 0, tn = 0, hx = 0, hy = 0, tx = 0, ty = 0;
            for (int y = 0; y < f.H; y++)
                for (int x = 0; x < f.W; x++)
                {
                    int o = ((f.Y + y) * atlas.Width + f.X + x) * 4;
                    if (atlas.Rgba[o + 3] == 0 || atlas.Rgba[o] == 0) continue;
                    if ((atlas.Rgba[o + 1] & FlagHead) != 0) { hx += x; hy += y; hn++; }
                    else if ((atlas.Rgba[o + 1] & FlagTorso) != 0) { tx += x; ty += y; tn++; }
                }
            if (hn == 0) return false;
            headX = (hx + hn / 2) / hn; headY = (hy + hn / 2) / hn;
            chestX = tn == 0 ? headX : (tx + tn / 2) / tn; chestY = tn == 0 ? headY + 7 : (ty + tn / 2) / tn;
            return true;
        }

        /// <summary>The atlas for a look's body type and hair length; a body atlas that is missing or a different size falls back to the standard one.</summary>
        /// <summary>Rows a heavy match wrestler's head is raised, so a neck shows above the shoulders.</summary>
        int NeckLift(PixelLook look, Frame f, PixelMotionAtlas atlas)
        {
            if (_detail != 1 || look == null || look.Referee || look.BodyResolved != PixelBody.Heavy) return 0;
            for (int y = 0; y < f.H; y++)
                for (int x = 0; x < f.W; x++)
                {
                    int o = ((f.Y + y) * atlas.Width + f.X + x) * 4;
                    if (atlas.Rgba[o + 3] != 0 && (atlas.Rgba[o + 1] & FlagHead) != 0) return 2;
                }
            return 0;
        }

        /// <summary><paramref name="src"/> (without the headroom) with the head moved up and a neck drawn under it.
        /// <paramref name="flags"/> and the result are <paramref name="h"/> rows, headroom included.</summary>
        static byte[] RaiseHead(byte[] src, byte[] flags, int w, int h, int lift)
        {
            var to = new byte[w * h];
            Array.Copy(src, 0, to, lift * w, src.Length);
            bool Head(int at) => at >= 0 && at < to.Length && (flags[at] & FlagHead) != 0;
            var moved = (byte[])to.Clone();
            for (int at = 0; at < to.Length; at++) if (Head(at)) moved[at] = 0;
            for (int at = lift * w; at < to.Length; at++) if (Head(at) && to[at] != 0) moved[at - lift * w] = to[at];

            // Where the head was and the body carries on below, fill in a neck, lined off from the shoulders.
            var neck = new bool[w * h];
            for (int at = 0; at < to.Length; at++)
            {
                if (!Head(at) || moved[at] != 0) continue;
                for (int k = 1; k <= lift && at + k * w < to.Length; k++)
                    if (!Head(at + k * w)) { neck[at] = to[at + k * w] != 0; break; }
            }
            for (int at = 1; at < to.Length - 1; at++)
                if (neck[at]) moved[at] = neck[at - 1] && neck[at + 1] ? SkinShade : Outline;
            return moved;
        }

        PixelMotionAtlas AtlasFor(PixelLook look)
        {
            // The referee has his own slimmer, shorter body without knee pads (large frames only).
            if (look.Referee && _referee != null) return _referee;
            bool lng = look.Head == PixelHead.LongHair;
            PixelMotionAtlas a = null;
            switch (look.BodyResolved)
            {
                case PixelBody.Light: a = lng ? _lightLong : _lightShort; break;
                case PixelBody.Heavy: a = lng ? _heavyLong : _heavyShort; break;
            }
            if (a != null && a.Width == _short.Width && a.Height == _short.Height) return a;
            return lng ? _long : _short;
        }

        /// <summary>A jacket in the gear colour, dark trousers and white trainers. <paramref name="baked"/> is the
        /// frame's own index, before head and gear restyling.</summary>
        static byte Tracksuit(byte i, byte baked, byte flags)
        {
            if ((flags & FlagHead) != 0) return i;
            bool shade = baked == SkinShade || baked == TrunkShade || baked == BootShade || baked == HairShade;
            bool light = baked == SkinLight || baked == TrunkLight || baked == Pad;
            if ((flags & FlagDetail) != 0)
            {
                shade = light = false;
                if (baked == 1 || baked == White) baked = (flags & (FlagTorso | FlagSleeve | FlagLeg | FlagShaft)) != 0 ? Skin : Boot;
            }
            byte jacket = shade ? TrunkShade : Trunk; // flat cloth: highlights would read as rolls
            byte trousers = shade ? (byte)1 : (byte)16;
            byte trainer = shade ? (byte)15 : White;
            if (baked == 1) return i; // ink
            if ((flags & FlagSleeve) != 0) return (flags & FlagShaft) != 0 ? i : jacket;
            if ((flags & (FlagLeg | FlagKneePad)) != 0) return trousers;
            // Any other skin is the body: chest, shoulders, or the back of a bent wrestler.
            if ((flags & FlagTorso) != 0 || baked == Skin || baked == SkinShade || baked == SkinLight) return jacket;
            if (baked == Trunk || baked == TrunkShade || baked == TrunkLight) return trousers;
            if (baked == Boot || baked == BootShade || baked == Pad) return (flags & FlagShaft) != 0 ? trousers : trainer;
            return i;
        }

        /// <summary>A suit in the gear colour, one cloth from shoulder to ankle, and black shoes; only the hands stay bare.</summary>
        static byte Suit(byte i, byte baked, byte flags)
        {
            if ((flags & FlagHead) != 0 || baked == Outline) return i;
            bool shade = baked == SkinShade || baked == TrunkShade || baked == BootShade || baked == HairShade;
            if ((flags & FlagSleeve) != 0) return (flags & FlagShaft) != 0 ? (shade ? BootShade : TrunkShade) : shade ? TrunkShade : Trunk; // dark gloves
            bool shoe = (baked == Boot || baked == BootShade || baked == Pad) && (flags & (FlagShaft | FlagKneePad | FlagLeg | FlagTorso)) == 0;
            return shoe ? BootShade : shade && (flags & FlagDetail) == 0 ? TrunkShade : Trunk;
        }

        /// <summary>
        /// Large referee only (the match referee is painted by hand): a short-sleeved shirt with broad vertical
        /// stripes, matte black trousers over the whole leg and plain black shoes. <paramref name="baked"/> is the
        /// frame's own index, before head and gear restyling.
        /// </summary>
        static byte RefereeKit(byte i, byte baked, byte flags, int x)
        {
            if ((flags & FlagHead) != 0) return i;
            // The wrestlers' stripes, laces and seams go: the kit is plain.
            if ((flags & FlagDetail) != 0 && (baked == Outline || baked == White))
                baked = (flags & (FlagTorso | FlagSleeve)) != 0 ? Skin : (flags & (FlagLeg | FlagShaft)) != 0 ? Trunk : Boot;
            if (baked == Outline) return Outline;
            // White below the shirt is lacing or boot trim.
            if ((baked == White || baked == WhiteShade) && (flags & (FlagTorso | FlagSleeve)) == 0) return (flags & (FlagLeg | FlagShaft)) != 0 ? Trunk : Boot;
            bool shade = (flags & FlagDetail) == 0 && (baked == SkinShade || baked == TrunkShade || baked == BootShade || baked == HairShade);
            byte shirt = x / RefStripe % 2 == 0 ? Stripe : shade ? WhiteShade : White;
            byte trousers = shade ? TrunkShade : Trunk; // no highlights: cloth, not tights
            if ((flags & FlagSleeve) != 0)
                return (flags & FlagShaft) == 0 && (flags & FlagUpperArm) != 0 ? shirt : i;
            bool leg = (flags & (FlagLeg | FlagKneePad)) != 0;
            bool boot = baked == Boot || baked == BootShade || baked == Pad;
            if (boot && (flags & (FlagShaft | FlagKneePad)) == 0) return shade ? BootShade : Boot;
            if (leg || boot || baked == Trunk || baked == TrunkShade || baked == TrunkLight) return (flags & FlagTorso) != 0 && !leg ? shirt : trousers;
            return shirt;
        }

        /// <summary>The black collar, sleeve cuffs and belt that make the kit read as a uniform.</summary>
        static void RefereeTrim(byte[] idx, byte[] flags, int w, int h)
        {
            StraightTrousers(idx, flags, w, h);
            bool Shirt(byte i) => i == White || i == WhiteShade || i == Stripe;
            var trim = new List<(int at, byte to)>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int at = y * w + x;
                    if (Shirt(idx[at]))
                    {
                        bool collar = false, cuff = false;
                        for (int k = 1; k <= 4 && y - k >= 0; k++) collar |= (flags[at - k * w] & FlagHead) != 0;
                        if ((flags[at] & FlagSleeve) != 0)
                            foreach (int n in new[] { at - 2, at + 2, at - 2 * w, at + 2 * w })
                                cuff |= n >= 0 && n < idx.Length && (flags[n] & FlagSleeve) != 0 && (idx[n] == Skin || idx[n] == SkinShade || idx[n] == SkinLight);
                        if (collar || cuff) trim.Add((at, Stripe));
                    }
                    else if ((idx[at] == Trunk || idx[at] == TrunkShade) && (flags[at] & FlagSleeve) == 0)
                        for (int k = 1; k <= 4 && y - k >= 0; k++)
                            if (Shirt(idx[at - k * w]) && (flags[at - k * w] & FlagSleeve) == 0) { trim.Add((at, Outline)); break; }
                }
            foreach (var (at, to) in trim) idx[at] = to;
        }

        /// <summary>
        /// Trousers, not boots: the muscle lines and the line round the boot top go, and the shin keeps the
        /// width of the leg above it instead of tapering to an ankle.
        /// </summary>
        static void StraightTrousers(byte[] idx, byte[] flags, int w, int h)
        {
            bool Cloth(byte i) => i == Trunk || i == TrunkShade;
            const byte LegBits = FlagLeg | FlagKneePad | FlagShaft;
            bool IsLeg(int at) => (flags[at] & FlagSleeve) == 0 && (flags[at] & LegBits) != 0;

            var seams = new List<int>();
            for (int y = 3; y < h - 3; y++)
                for (int x = 3; x < w - 3; x++)
                {
                    int at = y * w + x;
                    if (idx[at] != Outline || idx[at - 1] == 0 || idx[at + 1] == 0 || idx[at - w] == 0 || idx[at + w] == 0) continue;
                    bool above = Cloth(idx[at - w]) || Cloth(idx[at - 2 * w]);
                    bool below = Cloth(idx[at + w]) || Cloth(idx[at + 2 * w]);
                    if (above && below && IsLeg(at)) seams.Add(at);
                }
            foreach (int at in seams) idx[at] = Trunk;
            // Knee and shin strokes take the shading of the cloth above them.
            for (int at = w; at < idx.Length; at++)
                if (IsLeg(at) && (flags[at] & FlagDetail) != 0 && Cloth(idx[at]) && Cloth(idx[at - w])) idx[at] = idx[at - w];
            foreach (int at in seams) if (Cloth(idx[at - w])) idx[at] = idx[at - w];

            for (int y = 1; y < h; y++)
                for (int x = 2; x < w - 2; x++)
                {
                    int at = y * w + x, up = at - w;
                    // An outline pixel on the side of a shin with cloth straight above it: move the line outwards.
                    if (idx[at] != Outline || !Cloth(idx[up])) continue;
                    foreach (int side in new[] { -1, 1 })
                        if (idx[at + side] == 0 && Cloth(idx[at - side]) && (flags[at - side] & FlagShaft) != 0 && IsLeg(at - side))
                        {
                            idx[at] = idx[up];
                            flags[at] = flags[at - side];
                            idx[at + side] = Outline;
                        }
                }
        }

        // Palette indices (PixelWrestlerPainter).
        const byte Outline = 1, Skin = 2, SkinShade = 3, SkinLight = 4, Trunk = 5, TrunkShade = 6, Boot = 7, BootShade = 8,
            Hair = 9, HairShade = 10, White = 11, Pad = 13, TrunkLight = 14, WhiteShade = 15, Stripe = 16, PadCol = 17, PadColShade = 18;
        const int RefStripe = 6;

        /// <summary>Head style and tights on top of the baked short/long-hair frame.</summary>
        static byte Restyle(byte i, byte flags, PixelLook look, byte above)
        {
            if ((flags & FlagHead) != 0)
            {
                switch (look.Head)
                {
                    case PixelHead.Bald:
                        if (i == Hair) return Skin;
                        if (i == HairShade) return SkinShade;
                        break;
                    case PixelHead.Mohawk:
                        // A crest along the top edge of the head; the rest of the scalp is bare.
                        if ((i == Hair || i == HairShade) && above != 0 && above != Outline) return i == Hair ? Skin : SkinShade;
                        break;
                    case PixelHead.Mask:
                        if ((flags & FlagEyePatch) != 0) return White;
                        if (i == Skin || i == Hair) return Boot;
                        if (i == SkinShade || i == HairShade) return BootShade;
                        if (i == SkinLight) return Pad;
                        break;
                }
            }
            if ((flags & FlagKneePad) != 0)
            {
                if (i == Pad) return PadCol;
                if (i == BootShade) return PadColShade;
            }
            if ((flags & FlagTorso) != 0 && look.Singlet)
            {
                if (i == Skin) return Trunk;
                if (i == SkinShade) return TrunkShade;
                if (i == SkinLight) return TrunkLight;
            }
            if ((flags & FlagLeg) != 0 && look.Tights)
            {
                if (i == Skin) return Trunk;
                if (i == SkinShade) return TrunkShade;
                if (i == SkinLight) return TrunkLight;
            }
            return i;
        }
    }
}
