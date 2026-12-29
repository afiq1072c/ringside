using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using Ringside.Walk;

namespace PixelPreview
{
    /// <summary>The walkable rooms: stills of each, strips of the walk and the training acts, and a short film (needs ffmpeg).</summary>
    static class WalkPreview
    {
        const float Dt = 1f / 30f;
        static readonly WalkRenderer Renderer = new WalkRenderer();
        static readonly PixelLook Me = new PixelLook();

        static WalkPerson Who(string id, string name, WalkPlace place, int x, Archetype a, WalkSpotKind kind = WalkSpotKind.Person,
            bool alert = false, bool right = false, PixelOutfit outfit = PixelOutfit.Gear) => new WalkPerson
        {
            Id = id, Name = name, Place = place, X = x, Kind = kind, Alert = alert, FacesRight = right, Outfit = outfit, Archetype = a,
            Look = new PixelLook
            {
                Archetype = a, Head = (PixelHead)((id.Length + x) % 3), Trunks = Rgba.Hex((x * 2654435) & 0xFFFFFF), Boots = Rgba.Hex(0x2A2632),
            },
        };

        static List<WalkPerson> People(WalkPlace place)
        {
            if (place == WalkPlace.Gym)
                return new List<WalkPerson>
                {
                    Who("sparring", "Sam", place, 390, Archetype.Technician, WalkSpotKind.Sparring),
                    Who("coach", "Old Ray", place, 760, Archetype.Powerhouse, WalkSpotKind.Coach, outfit: PixelOutfit.Tracksuit),
                    Who("star", "Jon Raze", place, WalkTalks.VeteranX, Archetype.Showman, alert: true, outfit: PixelOutfit.Tracksuit),
                };
            if (place == WalkPlace.LockerRoom)
            {
                var stand = WalkRooms.LockerRoom.Standing;
                return new List<WalkPerson>
                {
                    Who("a", "Benny Marsh", place, stand[0], Archetype.Showman, alert: true, right: true),
                    Who("b", "Tom Vale", place, stand[1], Archetype.HighFlyer, outfit: PixelOutfit.Tracksuit),
                    Who("c", "Iron Kade", place, stand[2], Archetype.Powerhouse, right: true),
                    Who("physio", "Dana", place, SpotX(place, WalkSpotKind.Physio), Archetype.Technician, WalkSpotKind.Physio, outfit: PixelOutfit.Tracksuit),
                };
            }
            if (place == WalkPlace.Office)
                return new List<WalkPerson>
                {
                    Who("promoter", "Mr Cole", place, SpotX(place, WalkSpotKind.Promoter), Archetype.Showman, WalkSpotKind.Promoter, true, outfit: PixelOutfit.Suit),
                };
            return new List<WalkPerson>
            {
                Who("d", "Lou Penn", place, 520, Archetype.Technician, right: true, alert: true),
                Who("e", "Max Orr", place, 900, Archetype.Powerhouse),
            };
        }

        static int SpotX(WalkPlace place, WalkSpotKind kind) => WalkRooms.Get(place).Spots.Find(p => p.Kind == kind).X;

        /// <summary>Game views with the people in the room and the player on every spot, two across.</summary>
        public static void Peopled(string outDir, WalkPlace place, int tier)
        {
            var xs = new List<int>();
            foreach (var s in At(place, 0).Room.Spots) xs.Add(s.X);
            xs.AddRange(WalkRooms.Get(place).Standing);
            xs.Sort();
            var sheet = new PixelCanvas(WalkRooms.ViewWidth * 2 + 4, (xs.Count + 1) / 2 * (WalkRooms.Height + 4));
            sheet.Clear(Rgba.White);
            for (int i = 0; i < xs.Count; i++)
                sheet.Draw(Renderer.Render(At(place, xs[i]), Me, 0.2f, tier), i % 2 * (WalkRooms.ViewWidth + 4), i / 2 * (WalkRooms.Height + 4));
            Png.Save(sheet, Path.Combine(outDir, $"people_{place}_{tier}.png"));
        }

        static WalkState At(WalkPlace place, int x, bool right = true)
        {
            var s = new WalkState();
            s.Enter(WalkRooms.Get(place), People(place), x, right);
            return s;
        }

        public static void Run(string outDir)
        {
            MovesPreview.UseMotionAssets();
            Stills(outDir);
            WalkStrip(outDir);
            ActStrips(outDir);
            Time();
            Film(outDir);
        }

        static void Stills(string outDir)
        {
            void Still(string name, WalkPlace place, int x, bool right = true, float time = 0.2f) =>
                Png.Save(Renderer.Render(At(place, x, right), Me, time, 1).Upscale(2), Path.Combine(outDir, "walk_" + name + ".png"));
            Still("gym_1", WalkPlace.Gym, 170);
            Still("gym_2", WalkPlace.Gym, 450, false);
            Still("gym_3", WalkPlace.Gym, 880);
            Still("locker_1", WalkPlace.LockerRoom, 90);
            foreach (int tier in new[] { 0, 1 })
                foreach (int x in new[] { 200, 520, 900, 1330 })
                {
                    Renderer.Poster = WalkScenery.NightPoster(Me, new PixelLook { Skin = Rgba.Hex(0x9A6242), Trunks = Rgba.Hex(0x2E8A9A), Boots = Rgba.Hex(0x2A2632), Archetype = Archetype.Powerhouse, Head = PixelHead.Mohawk }, tier == 1);
                    Png.Save(Renderer.Render(At(WalkPlace.Corridor, x), Me, 0.2f, tier).Upscale(2), Path.Combine(outDir, $"walk_back_{tier}_{x}.png"));
                }
            Renderer.Poster = null;
            var news = At(WalkPlace.LockerRoom, 260, false);
            news.Mark(WalkSpotKind.Locker, true);
            Png.Save(Renderer.Render(news, Me, 0.2f, 1).Upscale(2), Path.Combine(outDir, "walk_locker_news.png"));
            Still("locker_2", WalkPlace.LockerRoom, 560);
            Still("locker_3", WalkPlace.LockerRoom, 1000, true, 0.6f);
            Still("locker_4", WalkPlace.LockerRoom, 1400);
            Still("office_1", WalkPlace.Office, 90);
            Still("office_2", WalkPlace.Office, 450);
            Still("corridor_1", WalkPlace.Corridor, 90);
            Still("corridor_2", WalkPlace.Corridor, 640, false);
            Still("corridor_3", WalkPlace.Corridor, 1340);
            // the gold robe, on every build and head, backstage
            int n = 0;
            foreach (var arch in new[] { Archetype.Powerhouse, Archetype.HighFlyer, Archetype.Technician })
                foreach (var head in new[] { PixelHead.LongHair, PixelHead.Mohawk })
                {
                    var look = new PixelLook { Skin = Me.Skin, Trunks = Me.Trunks, Boots = Me.Boots, Archetype = arch, Head = head };
                    var s = At(WalkPlace.Corridor, 500);
                    for (int i = 0; i < n * 7; i++) s.Step(Dt, 1, false);
                    Png.Save(Renderer.Render(s, look.InRobe(), 0.2f, 3).Upscale(2), Path.Combine(outDir, $"robe_{n++}.png"));
                }
            // and at the match's size, in every pose of the walk to the ring; bottom row a singlet
            var tl = EntranceTimeline.Build(0, false);
            var seen = new List<string>();
            for (int f = 0; f < tl.TotalFrames; f++)
            {
                var at = tl.Sample(f, 0, 0);
                string name = PixelPoseMap.SpriteFor(PixelDirections.Directional(at.Sprite, at.Depth));
                if (at.Visible && !seen.Contains(name)) seen.Add(name);
            }
            var poses = seen.ToArray();
            Console.WriteLine("robe poses: " + string.Join(" ", poses.Select(p => p + (PixelMotionLibrary.Active.Flags(Me, p) == null ? "(drawn)" : ""))));
            var ring = new PixelCanvas(96 * poses.Length, 96 * 3);
            ring.FillRect(0, 0, ring.Width, ring.Height, Rgba.Hex(0x4A5A7A));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < poses.Length; i++)
                {
                    var look = new PixelLook { Skin = Me.Skin, Trunks = Me.Trunks, Boots = Me.Boots, Archetype = row == 1 ? Archetype.Powerhouse : Archetype.Technician, Head = Me.Head, Singlet = row == 2 };
                    var p = PixelWrestlerPainter.Paint(look.InRobe(), poses[i]);
                    ring.Draw(p, 48 + 96 * i - p.OriginX, 90 + 96 * row - p.OriginY);
                }
            Png.Save(ring.Upscale(2), Path.Combine(outDir, "robe_ring.png"));
        }

        /// <summary>Walk (top) and run (bottom), every tenth of a second, cut from the same stretch of floor: a planted foot
        /// should stay on the same floor mark from one picture to the next.</summary>
        static void WalkStrip(string outDir)
        {
            const int Cell = 130, High = 190, Count = 9;
            var sheet = new PixelCanvas(Cell * Count, High * 2);
            for (int row = 0; row < 2; row++)
            {
                var s = At(WalkPlace.Gym, 420);
                for (int i = 0; i < 20; i++) s.Step(Dt, 1, row == 1); // under way
                int from = (int)Math.Round(s.X) - s.CameraX - 60;
                for (int i = 0; i < Count; i++)
                {
                    var f = Renderer.Render(s, Me, 0f, 1);
                    int x = (int)Math.Round(s.X) - s.CameraX - Cell / 2;
                    for (int y = 0; y < High; y++)
                        for (int k = 0; k < Cell; k++) sheet.Set(i * Cell + k, row * High + y, f.Get(x + k, 80 + y));
                    // A tick every 22 px of room floor, fixed to the room.
                    int left = s.CameraX + x;
                    for (int k = 0; k < Cell; k++) if ((left + k) % 22 == 0) sheet.FillRect(i * Cell + k, row * High + 180, 1, 9, Rgba.White);
                    sheet.FillRect(i * Cell, row * High, 1, High, Rgba.Black);
                    for (int n = 0; n < 3; n++) s.Step(Dt, 1, row == 1);
                }
            }
            Png.Save(sheet.Upscale(2), Path.Combine(outDir, "walk_strip.png"));
        }

        static void ActStrips(string outDir)
        {
            var kinds = new[] { (WalkSpotKind.Weights, WalkPlace.Gym, 170), (WalkSpotKind.Ropes, WalkPlace.Gym, 590),
                (WalkSpotKind.Sparring, WalkPlace.Gym, 390), (WalkSpotKind.Bench, WalkPlace.LockerRoom, SpotX(WalkPlace.LockerRoom, WalkSpotKind.Bench)) };
            float[] at = { 0.05f, 0.3f, 0.5f, 0.95f, 1.2f, 1.45f, 1.7f, 2.15f };
            foreach (var (kind, place, x) in kinds)
            {
                var sheet = new PixelCanvas(480 * 4, 270 * 2);
                var s = At(place, x);
                s.Act = true;
                var act = WalkAct.Begin(kind, 0f);
                for (int i = 0; i < at.Length; i++) sheet.Draw(Renderer.Render(s, Me, at[i], 1, act), i % 4 * 480, i / 4 * 270);
                Png.Save(sheet, Path.Combine(outDir, "walk_act_" + kind.ToString().ToLowerInvariant() + ".png"));
            }
        }

        static void Time()
        {
            var s = At(WalkPlace.LockerRoom, 500);
            var into = Renderer.Render(s, Me, 0f, 1);
            void Frame(int i)
            {
                s.Step(Dt, i / 90 % 2 == 0 ? 1 : -1, false);
                Renderer.Render(s, Me, i * Dt, 1, null, into);
            }
            for (int i = 0; i < 400; i++) Frame(i); // warm: every sprite painted
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            var w = Stopwatch.StartNew();
            for (int i = 400; i < 2400; i++) Frame(i);
            Console.WriteLine($"render {w.Elapsed.TotalMilliseconds / 2000:0.00} ms, {(GC.GetAllocatedBytesForCurrentThread() - bytes) / 2000} bytes allocated a frame");
        }

        static void Film(string outDir)
        {
            const int W = 960, H = 540;
            string outFile = Path.Combine(outDir, "walk.mp4");
            var p = Process.Start(new ProcessStartInfo("ffmpeg", "-y -loglevel error -f rawvideo -pix_fmt rgb24 -s " + W + "x" + H
                + " -r 30 -i - -c:v libx264 -crf 18 -preset medium -pix_fmt yuv420p -movflags +faststart \"" + outFile + "\"") { RedirectStandardInput = true });
            var o = p.StandardInput.BaseStream;
            var rgb = new byte[W * H * 3];
            var canvas = new PixelCanvas(480, 270);
            var s = At(WalkPlace.Gym, 80);
            float time = 0f;
            WalkAct act = null;

            void Frame(float dir = 0, bool run = false)
            {
                time += Dt;
                if (act != null && act.Done(time)) { act = null; s.Act = false; }
                s.Step(Dt, dir, run);
                Renderer.Render(s, Me, time, 1, act, canvas);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        var c = canvas.Pixels[y / 2 * 480 + x / 2]; int i = (y * W + x) * 3;
                        rgb[i] = c.R; rgb[i + 1] = c.G; rgb[i + 2] = c.B;
                    }
                o.Write(rgb, 0, rgb.Length);
            }
            void Wait(float seconds) { for (int i = 0; i < seconds * 30; i++) Frame(); }
            void Go(int x) { s.WalkTo(x); for (int i = 0; i < 600 && !s.Arrived; i++) Frame(); }
            void Train(WalkSpotKind kind) { act = WalkAct.Begin(kind, time); s.Act = true; while (act != null) Frame(); }
            void Door(WalkPlace to, int x, bool right) { s.Enter(WalkRooms.Get(to), People(to), x, right); Wait(0.6f); }

            Wait(0.8f);
            Go(170); Train(WalkSpotKind.Weights);
            Go(390); Train(WalkSpotKind.Sparring);
            Go(590); Train(WalkSpotKind.Ropes);
            Go(720); Wait(0.8f);
            Go(950); Wait(0.4f);
            Door(WalkPlace.LockerRoom, 90, true);
            Go(SpotX(WalkPlace.LockerRoom, WalkSpotKind.Bench)); Train(WalkSpotKind.Bench);
            for (int i = 0; i < 45; i++) Frame(1);
            Go(720); Wait(0.8f);
            for (int i = 0; i < 40; i++) Frame(1, true);
            Wait(0.8f);
            Go(SpotX(WalkPlace.LockerRoom, WalkSpotKind.Calendar)); Wait(0.6f);
            Door(WalkPlace.Office, 90, true);
            Go(SpotX(WalkPlace.Office, WalkSpotKind.Promoter)); Wait(0.8f);
            Door(WalkPlace.Corridor, 90, true);
            Go(300); Wait(0.6f);
            Go(850); Wait(0.6f);
            Go(1340); Wait(1f);
            o.Close(); p.WaitForExit();
            Console.WriteLine(outFile + " " + time.ToString("0.0") + " s");
        }
    }
}
