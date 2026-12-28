using System;
using System.Collections.Generic;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    /// <summary>
    /// Draws the 480x270 view of a room: the room slice, the people, the player, then whatever stands nearer than the
    /// wrestlers. Rooms and sprites are painted once and kept, so a frame is only copying pixels.
    /// </summary>
    public sealed class WalkRenderer
    {
        const int MaxSprites = 160;

        static readonly string[] Cycle = { "walk-a", "walk-b", "walk-c", "walk-d" };
        static readonly Rgba Ink = Rgba.Hex(0x140E1C), Yellow = Rgba.Hex(0xFAD933), Steel = Rgba.Hex(0xC0C0CC),
            Plate = Rgba.Hex(0x3C3A48), Hub = Rgba.Hex(0x8A8694), Shade = new Rgba(0, 0, 0, 70);

        sealed class Sprite
        {
            public PixelCanvas Canvas;
            /// <summary>The highest drawn row and the column of the head there, for the mark and the barbell.</summary>
            public int Top, HeadX;
        }

        readonly Dictionary<(WalkPlace, int, WalkKeepsakes), (PixelCanvas room, PixelCanvas front)> _rooms =
            new Dictionary<(WalkPlace, int, WalkKeepsakes), (PixelCanvas, PixelCanvas)>();
        readonly Dictionary<(string, string, PixelOutfit), Sprite> _sprites = new Dictionary<(string, string, PixelOutfit), Sprite>();
        readonly Dictionary<PixelLook, string> _keys = new Dictionary<PixelLook, string>();
        readonly PixelLook _nobody = new PixelLook();
        /// <summary>How far above the floor line the "!" of a thing hangs (px).</summary>
        const int ThingMarkUp = 208;

        /// <summary>Tonight's poster (<see cref="WalkScenery.NightPoster"/>), hung over the painted one.</summary>
        public PixelCanvas Poster;
        /// <summary>What the career has put in the trophy case and the locker.</summary>
        public WalkKeepsakes Own;

        public PixelCanvas Render(WalkState s, PixelLook player, float time, int tier, WalkAct act = null, PixelCanvas into = null)
        {
            var c = into ?? new PixelCanvas(WalkRooms.ViewWidth, WalkRooms.Height);
            var place = s.Room.Place;
            // only two rooms show them; the others need no new paint
            var own = place == WalkPlace.LockerRoom || place == WalkPlace.Office ? Own : default;
            if (!_rooms.TryGetValue((place, tier, own), out var set))
            {
                if (_rooms.Count > 3) _rooms.Clear(); // each room is a few MB of pixels
                _rooms[(place, tier, own)] = set = (WalkScenery.Room(place, tier, own), WalkScenery.Foreground(place, tier));
            }
            int cam = s.CameraX;
            for (int y = 0; y < c.Height; y++)
                Array.Copy(set.room.Pixels, y * set.room.Width + cam, c.Pixels, y * c.Width, c.Width);

            if (place == WalkPlace.Corridor && Poster != null)
                foreach (var spot in s.Room.Spots)
                    if (spot.Kind == WalkSpotKind.Poster) c.Draw(Poster, spot.X - Poster.Width / 2 - cam, WalkScenery.PosterTop);

            int me = s.PixelX, face = s.FacingRight ? 1 : -1;
            bool acting = act != null && !act.Done(time);
            var now = acting ? act.At(time, face, s.Room.MaxX - me) : default;

            int partner = -1;
            var people = s.People;
            if (acting && now.PartnerPose != null)
                for (int i = 0; i < people.Count && partner < 0; i++)
                    if (people[i].Kind == WalkSpotKind.Sparring) partner = i;

            // News in the locker; every other mark belongs to a person.
            foreach (var spot in s.Spots)
                if (spot.Alert && spot.Kind == WalkSpotKind.Locker)
                    Mark(c, spot.X - cam, WalkRooms.FeetY - ThingMarkUp, time);

            // Further back first.
            for (int back = 16; back >= 0; back--)
                for (int i = 0; i < people.Count; i++)
                    if (i != partner && Math.Max(0, Math.Min(16, people[i].Back)) == back)
                        Person(c, people[i], s.Stands[i] - cam, me - cam, time);

            var outfit = place == WalkPlace.LockerRoom || place == WalkPlace.Office ? PixelOutfit.Tracksuit : PixelOutfit.Gear;
            if (partner >= 0)
            {
                var p = people[partner];
                float k = now.PartnerIn;
                int from = s.Stands[partner], to = me + face * WalkAct.SparGap;
                int x = (int)Math.Round(from + (to - from) * k), y = (int)Math.Round(WalkRooms.FeetY - p.Back * (1f - k));
                string pose = k < 1f && Math.Abs(to - from) > 12 && k > 0f ? Cycle[(int)(time * 8f) % 4] : now.PartnerPose;
                Draw(c, p.Look ?? _nobody, pose, p.Outfit, x - cam, y, k > 0f ? face > 0 : me < from);
            }

            var look = player ?? _nobody;
            string shown = acting ? now.Pose : s.Pose;
            if (shown == "walk") shown = Cycle[s.Held / 10 % 4];
            else if (shown == "run") shown = Cycle[acting ? (int)(now.Run / WalkState.RunFramePx) % 4 : (int)(s.Held / 5 % 4)];
            else if (shown == "idle" && !acting && (int)(time * 2f) % 2 == 1) shown = "idle-b";
            int px = me - cam + (acting ? now.Dx : 0);
            var sprite = Draw(c, look, shown, outfit, px, WalkRooms.FeetY, (acting ? now.Face : face) < 0);
            if (acting && now.Barbell && sprite != null)
            {
                int top = WalkRooms.FeetY - sprite.Canvas.OriginY + sprite.Top;
                Barbell(c, px, now.Pose == "hands-up" ? top + 4 : WalkRooms.FeetY - (now.Pose == "ready" ? 100 : 76));
            }

            if (set.front != null)
                for (int y = 0; y < c.Height; y++)
                    for (int x = 0, row = y * set.front.Width + cam; x < c.Width; x++)
                    {
                        var col = set.front.Pixels[row + x];
                        if (col.A != 0) c.Blend(x, y, col);
                    }
            return c;
        }

        void Person(PixelCanvas c, WalkPerson p, int x, int playerX, float time)
        {
            if (x < -90 || x > c.Width + 90) return;
            int phase = 0;
            foreach (char ch in p.Id) phase = phase * 31 + ch;
            float offset = (phase & 0x7FFF) % 100 / 100f;

            int dx = playerX - x;
            bool left = Math.Abs(dx) <= 90 && Math.Abs(dx) > 6 ? dx < 0 : !p.FacesRight;
            string pose = p.Pose == "idle" && (int)((time + offset) * 2f) % 2 == 1 ? "idle-b" : p.Pose;
            int feet = WalkRooms.FeetY - p.Back;
            var sprite = Draw(c, p.Look ?? _nobody, pose, p.Outfit, x, feet, left);
            if (!p.Alert || sprite == null) return;
            Mark(c, x + (left ? -sprite.HeadX : sprite.HeadX), feet - sprite.Canvas.OriginY + sprite.Top - 18, time + offset);
        }

        /// <summary>A bobbing yellow "!".</summary>
        static void Mark(PixelCanvas c, int head, int top, float time)
        {
            int y = Math.Max(1, top) + (int)Math.Round(Math.Sin(time * 5f) * 2f);
            c.FillRect(head - 3, y - 1, 7, 11, Ink);
            c.FillRect(head - 2, y, 5, 9, Yellow);
            c.FillRect(head - 3, y + 11, 7, 6, Ink);
            c.FillRect(head - 2, y + 12, 5, 4, Yellow);
        }

        /// <summary>A shadow and a wrestler with their feet at (x, feet); null while the large frames are not loaded.</summary>
        Sprite Draw(PixelCanvas c, PixelLook look, string pose, PixelOutfit outfit, int x, int feet, bool flip)
        {
            if (!_keys.TryGetValue(look, out var key))
            {
                if (_keys.Count > 64) _keys.Clear();
                _keys[look] = key = look.Key;
            }
            if (!_sprites.TryGetValue((key, pose, outfit), out var s))
            {
                var painted = outfit == PixelOutfit.Suit ? Office(look, pose) : PixelLargePainter.Paint(look, pose, 0, PixelFace.Auto, outfit);
                if (painted == null) return null;
                if (_sprites.Count >= MaxSprites) _sprites.Clear();
                _sprites[(key, pose, outfit)] = s = Measure(painted);
            }
            var sp = s.Canvas;
            c.FillEllipse(x, feet, 34f, 7f, Shade, true);
            c.Draw(sp, x - (flip ? sp.Width - 1 - sp.OriginX : sp.OriginX), feet - sp.OriginY, flip);
            return s;
        }

        /// <summary>A businessperson: the tailored figure from the story, in a brown suit with a green tie.</summary>
        static PixelCanvas Office(PixelLook look, string pose)
        {
            var c = StoryFigures.Crane(look, pose == "idle" || pose == "idle-b" || pose == "act-point" ? pose : "idle", 0);
            StoryArt.Recolour(c, p => p.Equals(StoryFigures.Cloth) ? Rgba.Hex(0x7A5236) : p.Equals(StoryFigures.Lit) ? Rgba.Hex(0xA0764E)
                : p.Equals(StoryFigures.Fold) ? Rgba.Hex(0x563824) : p.Equals(StoryFigures.Tie) ? Rgba.Hex(0x2E7A54) : p);
            return c;
        }

        static Sprite Measure(PixelCanvas c)
        {
            c.OpaqueBounds(out _, out var top, out _, out _);
            int sum = 0, n = 0;
            for (int y = Math.Max(0, top); y < Math.Min(c.Height, top + 12); y++)
                for (int x = 0; x < c.Width; x++)
                    if (c.Pixels[y * c.Width + x].A != 0) { sum += x; n++; }
            return new Sprite { Canvas = c, Top = top, HeadX = n == 0 ? 0 : sum / n - c.OriginX };
        }

        /// <summary>The cutscene barbell, centred on the lifter.</summary>
        static void Barbell(PixelCanvas c, int x, int y)
        {
            c.FillRect(x - 70, y - 2, 141, 7, Ink);
            c.FillRect(x - 69, y - 1, 139, 5, Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float cx = x + side * 64 + 0.5f;
                c.FillEllipse(cx, y + 1.5f, 10f, 24f, Ink);
                c.FillEllipse(cx, y + 1.5f, 7f, 21f, Plate);
                c.FillEllipse(cx, y + 1.5f, 3f, 7f, Hub);
            }
        }
    }
}
