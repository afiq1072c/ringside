using System;
using Ringside.Animation.Pixel;

namespace Ringside.Walk
{
    public static partial class WalkScenery
    {
        /// <summary>Brick hall with high windows: platform and rack, sparring mats, the training ring, the coach's corner, the door.</summary>
        static void Gym(PixelCanvas c, WalkRoom room, Style s, WalkKeepsakes own)
        {
            var rng = new Random(11);
            int weights = 0, spar = 0, ropes = 0, coach = 0, door = 0;
            foreach (var p in room.Spots)
                switch (p.Kind)
                {
                    case WalkSpotKind.Weights: weights = p.X; break;
                    case WalkSpotKind.Sparring: spar = p.X; break;
                    case WalkSpotKind.Ropes: ropes = p.X; break;
                    case WalkSpotKind.Coach: coach = p.X; break;
                    case WalkSpotKind.Door: door = p.X; break;
                }

            if (s.Home) GarageWall(c, rng); else GymWall(c, s, rng);
            var windows = s.Home ? new[] { 246 } : s.Shabby ? new[] { 24, 246, 628 } : new[] { 24, 246, 478, 628, 782 };
            if (own.School > 0) windows = Array.FindAll(windows, x => x < coach); // the way to the school is there now
            foreach (int x in windows) Window(c, x, s);
            if (s.Home) { GarageDoor(c, ropes); GarageFloor(c); }
            else GymFloorMat(c, s);
            Ambient(c);

            // ---- the wall
            if (own.School > 0) School(c, coach, s, own.School, own.SchoolName);
            if (s.Home) { TinShelf(c, 10, 62, 92); Pegboard(c, coach + 20, 74); }
            Poster(c, 232, 84, Rgba.Hex(0x7E3A34), s);
            Mirror(c, spar - 66, s);
            Clock(c, coach - 40, 40);
            if (!s.Home) TrophyShelf(c, coach - 34, 120, s);
            JumpRopes(c, spar + 58, s);
            Poster(c, coach - 34, 62, Rgba.Hex(0x3A5468), s);
            if (!s.Home && own.School == 0) Whiteboard(c, coach + 26, 74);
            Poster(c, door + 56, 70, Rgba.Hex(0x6A5A2E), s);
            if (!s.Shabby)
            {
                if (!own.GymKit) Sign(c, ropes, 30, "TRAIN HARD", s.Fine ? s.Stripe.Shade(0.7f) : Rgba.Hex(0x3A2E3A), Paper);
                Poster(c, door + 56, 116, Rgba.Hex(0x3A6A50), s);
            }
            foreach (int x in s.Fine ? new[] { 130, 204, 444, 752, 1022 } : new[] { 204, 444, 752 }) if (own.School == 0 || x < coach || x > door) Pendant(c, x, 16, s);

            // ---- what stands on the floor, left to right
            Dumbbells(c, 8, s);
            if (own.GymKit) PowerRack(c, weights); else Rack(c, weights, s);
            PlateTree(c, weights + 88, s);
            MedicineBalls(c, spar - 76, s);
            if (s.Home) HomeRing(c, ropes); else Ring(c, ropes, s);
            if (own.GymKit) Neon(c, ropes - 10, 194, "NO DAYS OFF"); // on the ring's skirt: the plates and prompts of the screen cover the wall
            CoachCorner(c, coach, s, own.School == 0);
            if (own.School == 0) HeavyBag(c, door - 66, s);
            Doorway(c, door, "LOCKER ROOM", Rgba.Hex(0x7A3A2E), s);
            WaterStand(c, door + 70, s);
            Shafts(c, windows, s);
        }

        static void GymWall(PixelCanvas c, Style s, Random rng)
        {
            var brick = s.Wall(Rgba.Hex(0x8A6658));
            var mortar = brick.Shade(0.82f);
            c.FillRect(0, 0, c.Width, Floor, brick);
            for (int y = 0, row = 0; y < Floor; y += 11, row++)
            {
                for (int x = -(row % 2) * 13; x < c.Width; x += 26)
                {
                    int odd = rng.Next(14);
                    if (odd < 2) c.FillRect(x + 2, y + 2, 24, 9, odd == 0 ? brick.Shade(0.93f) : brick.Lighten(0.05f));
                    c.FillRect(x, y, 2, 11, mortar);
                }
                c.FillRect(0, y, c.Width, 2, mortar);
            }
            // the painted lower wall, so hips and legs read against something plain
            var dado = s.Wall(Rgba.Hex(0x3E565C));
            c.FillRect(0, 134, c.Width, Floor - 134, dado);
            c.FillRect(0, 132, c.Width, 3, Ink);
            c.FillRect(0, 135, c.Width, 3, dado.Lighten(0.14f));
            if (s.Fine) { c.FillRect(0, 122, c.Width, 8, s.Stripe); c.FillRect(0, 130, c.Width, 2, s.Stripe.Shade(0.65f)); }
            // the roof beam and its posts
            var beam = Rgba.Hex(0x5A4038);
            c.FillRect(0, 0, c.Width, 7, beam); c.FillRect(0, 7, c.Width, 2, Ink);
            for (int x = 40; x < c.Width; x += 160) { c.FillRect(x, 3, 3, 2, Ink); c.FillRect(x + 8, 3, 3, 2, Ink); }
            if (!s.Shabby) return;
            foreach (var (x, y, w) in new[] { (96, 150, 28), (330, 30, 36), (505, 160, 22), (706, 112, 24), (868, 148, 30), (1000, 26, 30) })
                Peel(c, x, y, w, y > 134 ? brick : Rgba.Hex(0xA89484));
            foreach (var (x, y) in new[] { (220, 9), (470, 40), (775, 9), (1018, 90) }) Crack(c, rng, x, y, 9);
        }

        static void Window(PixelCanvas c, int x, Style s)
        {
            Box(c, x - 4, 12, 82, 52, Rgba.Hex(0x4A3C40));
            c.FillRect(x, 16, 74, 44, Ink);
            var sky = s.Shabby ? Rgba.Hex(0xC8B890) : Rgba.Hex(0xBFE0F0);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                {
                    int px = x + 2 + i * 24, py = 18 + j * 21;
                    c.FillRect(px, py, 22, 19, j == 0 ? sky : sky.Shade(0.92f));
                    c.FillRect(px, py, 8, 3, sky.Lighten(0.5f));
                }
            if (s.Shabby) { c.Line(x + 28, 20, x + 40, 36, Ink); c.Line(x + 34, 28, x + 46, 24, Ink); c.FillRect(x + 50, 39, 22, 19, Rgba.Hex(0x8A6A48)); }
            c.FillRect(x - 8, 63, 90, 5, Ink); c.FillRect(x - 6, 64, 86, 2, Rgba.Hex(0xB0A094));
        }

        static void Shafts(PixelCanvas c, int[] windows, Style s)
        {
            var light = new Rgba(255, 238, 200, s.Fine ? (byte)22 : (byte)18);
            foreach (int x in windows)
            {
                Poly(c, light, x + 4, 60, x + 30, 60, x - 34, 226, x - 74, 226);
                Poly(c, light, x + 40, 60, x + 70, 60, x + 14, 236, x - 24, 236);
            }
        }

        static void GymFloorMat(PixelCanvas c, Style s)
        {
            var mat = s.Shabby ? Rgba.Hex(0x4A3E3C) : s.Fine ? Rgba.Hex(0x45475A) : Rgba.Hex(0x413E4A);
            c.FillRect(0, Floor, c.Width, H - Floor, mat);
            var seam = mat.Shade(0.8f);
            foreach (int y in new[] { 208, 232, 260 }) { c.FillRect(0, y, c.Width, 2, seam); c.FillRect(0, y + 2, c.Width, 1, mat.Lighten(0.06f)); }
            for (int x = 40; x < c.Width; x += 96) c.Line(x, Floor, x - 26, H, seam);
            if (s.Shabby) foreach (var (x, y) in new[] { (300, 252), (690, 258), (905, 214) }) c.FillEllipse(x, y, 22, 5, seam);
        }

        /// <summary>Two tiers of dumbbells under the first window.</summary>
        static void Dumbbells(PixelCanvas c, int x, Style s)
        {
            Shadow(c, x + 46, 218, 52);
            foreach (int lx in new[] { x + 4, x + 82 }) Box(c, lx, 138, 8, 80, Iron.Lighten(0.12f));
            var iron = s.Fine ? Rgba.Hex(0x4A5268) : Iron.Lighten(0.06f);
            for (int tier = 0; tier < 2; tier++)
            {
                int y = 164 + tier * 34;
                for (int i = 0; i < 3; i++)
                {
                    if (s.Shabby && tier == 0 && i == 1) continue;
                    int dx = x + 3 + i * 31, h = 13 + (s.Shabby ? 0 : i * 2);
                    Box(c, dx, y - h - 2, 10, h + 4, iron); c.FillRect(dx + 10, y - h / 2 - 2, 6, 4, Steel); Box(c, dx + 16, y - h - 2, 10, h + 4, iron);
                }
                Box(c, x, y + 1, 96, 8, Steel.Shade(0.75f));
            }
        }

        static void TrophyShelf(PixelCanvas c, int x, int y, Style s)
        {
            Box(c, x - 4, y, 40, 6, Wood.Shade(0.6f));
            if (s.Shabby) { Box(c, x + 8, y - 9, 12, 10, Steel.Shade(0.6f)); return; }
            var gold = Rgba.Hex(0xC8A040);
            foreach (var (dx, h) in new[] { (2, 12), (20, 18) })
            {
                Poly(c, Ink, x + dx - 2, y - h - 2, x + dx + 12, y - h - 2, x + dx + 8, y - h + 8, x + dx + 2, y - h + 8);
                Poly(c, gold, x + dx, y - h, x + dx + 10, y - h, x + dx + 7, y - h + 6, x + dx + 3, y - h + 6);
                c.FillRect(x + dx + 4, y - h + 6, 2, h - 9, gold.Shade(0.7f)); Box(c, x + dx, y - 5, 10, 6, gold.Shade(0.6f));
            }
        }

        static void JumpRopes(PixelCanvas c, int x, Style s)
        {
            Box(c, x, 66, 18, 5, Wood.Shade(0.6f));
            foreach (var (dx, len, col) in new[] { (3, 44, Red), (11, 36, s.Shabby ? Wood : Blue.Lighten(0.2f)) })
            {
                c.FillRect(x + dx, 70, 2, len, col); c.FillRect(x + dx + 4, 70, 2, len - 6, col);
                c.Line(x + dx + 1, 70 + len, x + dx + 4, 64 + len, col);
                Box(c, x + dx - 1, 68 + len / 4, 4, 10, Iron);
            }
        }

        /// <summary>The platform in the floor and the power rack behind it; the bar itself travels with the wrestler.</summary>
        static void Rack(PixelCanvas c, int x, Style s)
        {
            // platform: boards in the middle, rubber at the ends
            Poly(c, Ink, x - 62, 226, x + 62, 226, x + 76, 265, x - 76, 265);
            Poly(c, Rgba.Hex(0x2A2832), x - 60, 228, x + 60, 228, x + 73, 263, x - 73, 263);
            var wood = s.Shabby ? Wood.Shade(0.75f) : Wood;
            Poly(c, wood, x - 34, 228, x + 34, 228, x + 41, 263, x - 41, 263);
            foreach (int i in new[] { -12, 11 }) c.Line(x + i, 228, x + i * 5 / 4, 262, wood.Shade(0.75f));
            c.FillRect(x - 76, 265, 152, 3, Ink);

            var post = s.Fine ? s.Stripe.Shade(0.75f) : s.Shabby ? Rgba.Hex(0x6E4A40) : Rgba.Hex(0x53566A);
            Shadow(c, x, 222, 72);
            foreach (int back in new[] { x - 40, x + 33 }) c.FillRect(back, 34, 7, 176, post.Shade(0.55f));
            foreach (int px in new[] { x - 58, x + 48 })
            {
                Box(c, px, 28, 10, 194, post);
                for (int y = 46; y < 200; y += 10) c.FillRect(px + 3, y, 3, 3, Ink);
                Box(c, px - 6, 218, 22, 8, post.Shade(0.8f));
                Box(c, px + (px < x ? 7 : -9), 112, 12, 8, Steel); // J hooks, empty
            }
            Box(c, x - 58, 28, 116, 10, post);
            Box(c, x - 52, 46, 104, 6, Steel.Shade(0.8f)); // chin bar
            if (!s.Shabby) { Towel(c, x + 14, 46, 36, Rgba.Hex(0xC8C4B8)); }
        }

        static void Plate(PixelCanvas c, int x, int y, int r, Rgba col)
        {
            Oval(c, x, y, r * 0.62f, r, col);
            c.FillEllipse(x, y, r * 0.38f, r * 0.62f, col.Shade(0.75f));
            c.FillEllipse(x, y, 2, 3, Steel);
        }

        static void PlateTree(PixelCanvas c, int x, Style s)
        {
            Shadow(c, x, 216, 30);
            Box(c, x - 4, 128, 8, 86, Iron.Lighten(0.15f));
            Box(c, x - 22, 209, 44, 8, Iron.Lighten(0.15f));
            var cols = s.Shabby ? new[] { Iron, Iron, Iron } : new[] { Red, Blue.Lighten(0.1f), Iron };
            Plate(c, x - 12, 190, 17, cols[0]); Plate(c, x + 12, 190, 17, cols[0]);
            Plate(c, x - 10, 161, 13, cols[1]); if (!s.Shabby) Plate(c, x + 10, 161, 13, cols[1]);
            Plate(c, x + 7, 138, 9, cols[2]);
        }

        /// <summary>Three medicine balls on a low steel stand.</summary>
        static void MedicineBalls(PixelCanvas c, int x, Style s)
        {
            Shadow(c, x, 216, 34);
            foreach (int px in new[] { x - 27, x + 22 }) Box(c, px, 146, 5, 70, Iron.Lighten(0.18f));
            var tan = Rgba.Hex(0x9A5A34);
            foreach (var (dx, dy, col) in new[] { (-12, 201, tan), (12, 201, s.Shabby ? tan : Blue), (0, 163, s.Shabby ? Rgba.Hex(0x5A4A40) : Red) })
            {
                Oval(c, x + dx, dy, 11, 10, col);
                c.FillRect(x + dx - 10, dy - 1, 20, 2, col.Shade(0.6f));
                c.FillRect(x + dx - 6, dy - 7, 6, 3, col.Lighten(0.25f));
            }
            foreach (int y in new[] { 175, 212 }) Box(c, x - 27, y, 54, 5, Steel.Shade(0.75f));
        }

        /// <summary>The long mirror behind the mats: dull glass so a face in front of it still reads.</summary>
        static void Mirror(PixelCanvas c, int x, Style s)
        {
            int w = 116, y = 38, h = 140;
            Box(c, x, y, w, h, s.Fine ? Steel : Rgba.Hex(0x6A5048));
            var glass = s.Shabby ? Rgba.Hex(0x637478) : Rgba.Hex(0x6E8A98);
            c.FillRect(x + 5, y + 5, w - 10, h - 10, Ink);
            c.FillRect(x + 7, y + 7, w - 14, h - 14, glass);
            c.FillRect(x + 7, 134, w - 14, y + h - 7 - 134, glass.Shade(0.84f));
            var shine = new Rgba(235, 250, 255, 34);
            Poly(c, shine, x + 14, y + 7, x + 32, y + 7, x + 7, y + 74, x + 7, y + 38);
            Poly(c, shine, x + 92, y + 7, x + 98, y + 7, x + 62, y + h - 7, x + 56, y + h - 7);
            foreach (int sx in new[] { x + w / 3, x + 2 * w / 3 }) c.FillRect(sx, y + 7, 2, h - 14, glass.Shade(0.75f));
            if (s.Shabby) { c.Line(x + 80, y + 7, x + 92, y + 40, Paper); c.Line(x + 92, y + 40, x + 109, y + 52, Paper); c.Line(x + 92, y + 40, x + 86, y + 58, Paper); }

            // the sparring mats: interlocking squares
            var a = s.Shabby ? Rgba.Hex(0x3C5270) : Rgba.Hex(0x2F5C98); var b = s.Shabby ? Rgba.Hex(0x6E3C40) : Rgba.Hex(0x9A3840);
            int cx = x + w / 2;
            Poly(c, Ink, cx - 74, 204, cx + 74, 204, cx + 92, 266, cx - 92, 266);
            Poly(c, b, cx - 72, 206, cx + 72, 206, cx + 89, 264, cx - 89, 264);
            Poly(c, a, cx - 56, 212, cx + 56, 212, cx + 69, 257, cx - 69, 257);
            foreach (int i in new[] { -24, 24 }) c.Line(cx + i, 206, cx + i * 5 / 4, 263, Ink.WithAlpha(90), true);
            c.FillRect(cx - 62, 232, 124, 1, Ink.WithAlpha(90), true);
        }

        static void Clock(PixelCanvas c, int x, int y)
        {
            Oval(c, x, y, 14, 14, Iron);
            c.FillEllipse(x, y, 11, 11, Paper);
            for (int i = 0; i < 4; i++) c.FillRect(x - 1 + new[] { 0, 8, 0, -8 }[i], y - 1 + new[] { -8, 0, 8, 0 }[i], 2, 2, Ink);
            Thick(c, x - 1, y, x - 1, y - 7, 2, Ink); c.Line(x, y, x + 6, y + 3, Ink);
        }

        /// <summary>The training ring seen from the side, behind the walking line: far ropes, canvas, apron, near ropes.</summary>
        static void Ring(PixelCanvas c, int x, Style s)
        {
            const int Half = 122, Deck = 184;
            var rope = s.Fine ? s.Stripe : Red;
            var post = s.Shabby ? Rgba.Hex(0x6A6068) : Rgba.Hex(0x7E8294);
            Shadow(c, x, 224, Half + 16, 8);
            // the far side, smaller and dimmer
            foreach (int px in new[] { x - Half + 26, x + Half - 34 })
            {
                Box(c, px, 84, 8, Deck - 88, post.Shade(0.6f));
                Box(c, px - 1, 84, 10, 9, rope.Shade(0.5f));
            }
            foreach (int y in new[] { 102, 124, 148 }) { c.FillRect(x - Half + 32, y, 2 * Half - 62, 3, rope.Shade(0.55f)); c.FillRect(x - Half + 32, y + 3, 2 * Half - 62, 1, Ink); }
            // canvas and apron
            var canvas = s.Shabby ? Rgba.Hex(0xA8A090) : Rgba.Hex(0xC8CCD4);
            Poly(c, Ink, x - Half + 24, Deck - 14, x + Half - 24, Deck - 14, x + Half + 6, Deck + 2, x - Half - 6, Deck + 2);
            Poly(c, canvas, x - Half + 26, Deck - 12, x + Half - 26, Deck - 12, x + Half + 2, Deck, x - Half - 2, Deck);
            if (s.Shabby) { c.FillEllipse(x - 30, Deck - 6, 16, 3, canvas.Shade(0.85f)); c.FillEllipse(x + 52, Deck - 5, 10, 2, canvas.Shade(0.85f)); }
            var skirt = s.Fine ? Rgba.Hex(0x24244A) : s.Shabby ? Rgba.Hex(0x3A2C38) : Rgba.Hex(0x2A3462);
            Box(c, x - Half - 6, Deck, 2 * Half + 12, 38, skirt);
            c.FillRect(x - Half - 4, Deck + 2, 2 * Half + 8, 5, canvas.Shade(0.8f));
            for (int px = x - Half + 16; px < x + Half; px += 30) c.FillRect(px, Deck + 9, 2, 27, skirt.Shade(0.7f));
            c.FillRect(x - Half - 4, Deck + 30, 2 * Half + 8, 3, rope);
            if (s.Shabby) for (int i = 0; i < 2; i++) Box(c, x - 70 + i * 104, Deck + 12, 22, 14, Rgba.Hex(0x8A8A90)); // taped patches
            // slanting ropes joining near and far corners
            foreach (var (near, far) in new[] { (x - Half, x - Half + 30), (x + Half, x + Half - 30) })
                foreach (var (ny, fy) in new[] { (110, 102), (137, 124), (163, 148) })
                    Thick(c, near, ny, far, fy, 2, rope.Shade(0.7f));
            // near posts, pads and ropes
            foreach (int px in new[] { x - Half - 6, x + Half - 6 })
            {
                Box(c, px, 94, 12, Deck - 94 + 14, post);
                Box(c, px - 2, 90, 16, 8, post.Lighten(0.2f));
            }
            foreach (int y in new[] { 108, 135, 161 })
            {
                c.FillRect(x - Half + 6, y, 2 * Half - 12, 6, Ink);
                c.FillRect(x - Half + 6, y + 1, 2 * Half - 12, 3, rope);
                c.FillRect(x - Half + 6, y + 1, 2 * Half - 12, 1, rope.Lighten(0.35f));
                Box(c, x - Half - 1, y - 5, 17, 16, rope);
                Box(c, x + Half - 16, y - 5, 17, 16, s.Fine ? rope : Blue.Lighten(0.08f));
            }
            foreach (int px in new[] { x - 40, x + 40 }) c.FillRect(px, 111, 3, 50, Ink); // rope spacers
            // the step up
            Box(c, x + Half - 48, 210, 40, 14, Steel.Shade(0.75f));
        }

        static void Whiteboard(PixelCanvas c, int x, int y)
        {
            Box(c, x, y, 66, 50, Steel);
            c.FillRect(x + 4, y + 4, 58, 42, Rgba.Hex(0xBCC4C8));
            var pen = Rgba.Hex(0x3A5478);
            for (int i = 0; i < 3; i++) c.FillRect(x + 8, y + 9 + i * 7, 22 - i * 4, 2, pen);
            foreach (var (dx, dy) in new[] { (40, 12), (52, 30) }) { c.FillEllipse(x + dx, y + dy, 4, 4, pen); c.FillEllipse(x + dx, y + dy, 2, 2, Rgba.Hex(0xBCC4C8)); }
            c.Line(x + 40, y + 18, x + 50, y + 26, Red); c.Line(x + 50, y + 26, x + 45, y + 25, Red); c.Line(x + 50, y + 26, x + 49, y + 21, Red);
            c.Line(x + 12, y + 33, x + 20, y + 41, Red); c.Line(x + 20, y + 33, x + 12, y + 41, Red);
            c.FillRect(x + 8, y + 50, 50, 4, Ink);
        }

        static void CoachCorner(PixelCanvas c, int x, Style s, bool stool)
        {
            // chalk bucket
            Box(c, x - 46, 202, 22, 20, Steel); Oval(c, x - 35, 201, 9, 3, Paper);
            if (!stool) return; // it would stand in the way to the school
            // the stool, a bucket under it and a stopwatch on the seat
            int sx = x + 46;
            Shadow(c, sx, 222, 22);
            Thick(c, sx - 11, 178, sx - 16, 222, 4, Ink); Thick(c, sx + 8, 178, sx + 13, 222, 4, Ink);
            c.FillRect(sx - 12, 204, 25, 3, Steel.Shade(0.6f));
            Box(c, sx - 17, 172, 36, 9, s.Fine ? s.Stripe : Rgba.Hex(0x8A3A30));
            Towel(c, sx + 3, 170, 28, Paper);
        }

        static void HeavyBag(PixelCanvas c, int x, Style s)
        {
            Box(c, x - 22, 8, 44, 6, Iron);
            c.Line(x, 14, x - 15, 46, Steel); c.Line(x, 14, x + 15, 46, Steel); c.Line(x, 14, x, 46, Steel);
            var leather = s.Fine ? Rgba.Hex(0x2C2A38) : Rgba.Hex(0x7A2C24);
            Box(c, x - 19, 44, 38, 122, leather);
            c.FillRect(x - 13, 50, 6, 110, leather.Lighten(0.16f));
            foreach (int y in new[] { 56, 150 }) { c.FillRect(x - 17, y, 34, 6, s.Fine ? s.Stripe : Ink); }
            if (s.Shabby) { Box(c, x - 18, 98, 36, 12, Rgba.Hex(0x8A8A90)); c.Line(x - 8, 124, x + 6, 138, Ink); }
        }

        /// <summary>A double-height plain door in the gym wall, with its sign on the glass.</summary>
        static void Doorway(PixelCanvas c, int x, string label, Rgba paint, Style s)
        {
            int w = Math.Max(68, TextWidth(label) + 22);
            Box(c, x - w / 2 - 6, 2, w + 12, Floor - 2, Rgba.Hex(0x2E2A34));
            if (s.Shabby) paint = paint.Mix(Rgba.Hex(0x5A4A40), 0.4f);
            Box(c, x - w / 2, 8, w, Floor - 8, paint);
            Sign(c, x, 88, label, Paper, Ink); // under the window: the top of the picture lies behind the info plates
            Box(c, x - 18, 46, 36, 34, Rgba.Hex(0x6E8A98)); // wired glass
            c.Line(x - 14, 76, x + 8, 50, Rgba.Hex(0xA8C4CC)); c.FillRect(x - 1, 48, 2, 30, Ink);
            foreach (int y in new[] { 106, 142 }) { c.FillRect(x - w / 2 + 8, y, w - 16, 32, paint.Shade(0.82f)); c.FillRect(x - w / 2 + 8, y + 30, w - 16, 2, paint.Lighten(0.12f)); }
            Box(c, x + w / 2 - 16, 116, 12, 7, Lamp.Shade(0.85f));
            Box(c, x - w / 2 + 2, 178, w - 4, 12, Steel.Shade(0.7f)); // kick plate
            if (s.Shabby) { Peel(c, x - w / 2 + 6, 156, 20, Rgba.Hex(0x8A7060)); Peel(c, x + 6, 96, 16, Rgba.Hex(0x8A7060)); }
        }

        static void WaterStand(PixelCanvas c, int x, Style s)
        {
            if (s.Shabby) { Box(c, x - 14, 196, 26, 24, Rgba.Hex(0x6A5040)); Box(c, x - 6, 178, 10, 20, Rgba.Hex(0x8AB0C0)); return; }
            Shadow(c, x, 214, 20);
            Box(c, x - 14, 158, 28, 56, Paper);
            Oval(c, x, 140, 11, 17, Rgba.Hex(0x8AC0DC)); c.FillRect(x - 6, 130, 4, 18, Rgba.Hex(0xC8E8F4));
            c.FillRect(x - 6, 168, 4, 6, Blue); c.FillRect(x + 3, 168, 4, 6, Red);
            c.FillRect(x - 10, 182, 20, 3, Ink);
        }
    }
}
