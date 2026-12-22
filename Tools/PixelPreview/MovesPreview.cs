using System;
using System.Collections.Generic;
using System.IO;
using Ringside;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>Previews of the extra animation set: sprite sheets of the new poses (with names for labelling).</summary>
    static partial class MovesPreview
    {
        /// <summary>Sheet of sprites (rows of <paramref name="perRow"/>) for one look; writes the name list next to it.</summary>
        public static void Sheet(string path, IList<string> names, PixelLook look, int perRow = 12, int scale = 3)
        {
            int cw = 64, ch = 66, rows = (names.Count + perRow - 1) / perRow;
            var sheet = new PixelCanvas(perRow * cw, rows * ch);
            sheet.Clear(Rgba.Hex(0x6E7FA0));
            for (int i = 0; i < names.Count; i++)
            {
                int cx = (i % perRow) * cw, cy = (i / perRow) * ch;
                sheet.FillRect(cx, cy + 60, cw, 1, Rgba.Hex(0x5A6A8A));
                var spr = PixelWrestlerPainter.Paint(look, names[i]);
                sheet.Draw(PixelWrestlerPainter.Shadow(), cx + 32 - 11, cy + 57);
                sheet.Draw(spr, cx + 32 - spr.OriginX, cy + Balance.PixelCellFootRow - spr.OriginY);
            }
            Png.Save(sheet.Upscale(scale), path);
            File.WriteAllLines(Path.ChangeExtension(path, ".txt"), names);
            Console.WriteLine("wrote " + path);
        }
    }
}

namespace PixelPreview
{
    using Ringside.Animation;

    static partial class MovesPreview
    {
        static readonly float Ring = Balance.PixelFeetY;

        /// <summary>
        /// Load the baked Blender frames (what the game shows for walk, strikes, lock-up, slams and get-ups). Throws
        /// when they can't be loaded: a preview drawn with the stand-ins looks plausible and is wrong.
        /// </summary>
        public static void UseMotionAssets()
        {
            if (PixelMotionLibrary.Active != null) return;
            const string rel = "Assets/Ringside/Resources/Ringside/PixelSprites";
            string dir = null;
            foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                for (var d = new DirectoryInfo(start); d != null && dir == null; d = d.Parent)
                    if (Directory.Exists(Path.Combine(d.FullName, rel))) dir = Path.Combine(d.FullName, rel);
            if (dir == null) throw new DirectoryNotFoundException("No " + rel + " above the program or the current folder; run the preview inside the repository.");
            var errors = new List<string>();
            PixelMotionLibrary LoadFrom(string manifest) => PixelMotionLibrary.Load(File.ReadAllText(Path.Combine(dir, manifest)), name =>
            {
                string p = Path.Combine(dir, name + ".png");
                if (!File.Exists(p)) return null;
                var rgba = Png.Load(p, out int w, out int h);
                return new PixelMotionAtlas { Width = w, Height = h, Rgba = rgba };
            }, errors);
            PixelMotionLibrary.Active = LoadFrom("pixel_motion.json");
            PixelLargePainter.Library = LoadFrom("pixel_large.json");
            if (PixelMotionLibrary.Active == null || PixelLargePainter.Library == null)
                throw new InvalidDataException("Baked sprites in " + dir + " did not load: " + string.Join("; ", errors));
        }

        public static void SaveGif(List<PixelCanvas> frames, string dir, string gifPath, int fps = 30)
        {
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            for (int i = 0; i < frames.Count; i++) Png.Save(frames[i], Path.Combine(dir, $"f{i:0000}.png"));
            Console.WriteLine("wrote " + frames.Count + " frames to " + dir + (gifPath != null ? " (gif: " + gifPath + ")" : ""));
            if (gifPath == null) return;
            var psi = new System.Diagnostics.ProcessStartInfo("ffmpeg",
                $"-y -loglevel error -framerate {fps} -i \"{Path.Combine(dir, "f%04d.png")}\" -vf \"scale=iw*2:-1:flags=neighbor,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=none\" \"{gifPath}\"")
            { UseShellExecute = false, RedirectStandardInput = true };
            using (var pr = System.Diagnostics.Process.Start(psi)) { pr.StandardInput.Close(); pr.WaitForExit(); }
        }

        /// <summary>Up / down / side: one walks a box around the ring (front view toward the camera, back view away), one runs it.</summary>
        public static List<PixelCanvas> Directions(PixelLook[] looks)
        {
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(2, 9) };
            var a = m.Add(looks[1], 200, 1); var b = m.Add(looks[3], 290, -1);
            var focus = new Vector2Focus(240, 128);
            void Run(int frames) { for (int i = 0; i < frames; i += 2) { m.Step(2, 1000); m.Frames.Add(m.Render(focus)); } }
            a.Depth = PixelDepth.Down; b.Depth = PixelDepth.Down; Run(30);
            a.Depth = PixelDepth.Up; b.Depth = PixelDepth.Up; Run(30);
            a.Depth = PixelDepth.Side; b.Depth = PixelDepth.Side; Run(16);
            // a box walk / run: right, toward the camera, left, away
            float y0 = 128, y1 = 178;
            var pa = new PixelPath(200, Ring).To(200, y0, 24, PixelPath.Walk).To(280, y0, 56, PixelPath.Walk).To(280, y1, 40, PixelPath.Walk)
                .To(200, y1, 56, PixelPath.Walk).To(200, y0, 40, PixelPath.Walk).Hold(10, PoseNames.Idle);
            var pb = new PixelPath(290, Ring).To(300, y0 - 6, 14, PixelPosesExtra.RunToken).To(180, y0 - 6, 40, PixelPosesExtra.RunToken)
                .To(180, y1 + 6, 22, PixelPosesExtra.RunToken).To(300, y1 + 6, 40, PixelPosesExtra.RunToken).To(300, y0 - 6, 22, PixelPosesExtra.RunToken)
                .To(290, Ring, 12, PixelPosesExtra.RunToken).Hold(40, PoseNames.Idle);
            m.Go(a, pa); m.Go(b, pb);
            for (int i = 0; i < 240; i += 2) { m.Step(2, 1000); m.Frames.Add(m.Render(focus)); }
            return m.Frames;
        }

        /// <summary>Roll out under the bottom rope, step through to the apron and drop down, then roll back in / climb up and step back in.</summary>
        public static List<PixelCanvas> RingExit(PixelLook[] looks)
        {
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(3, 7) };
            m.Titan = looks[0].Trunks;
            var a = m.Add(looks[2], 212, 1); var b = m.Add(looks[0], 240, -1);
            m.Step(10);
            m.Exchange(a, b, "Clothesline", false); m.Step(50);
            b.Core.SetPose(PoseNames.Down); b.HomePx = b.FeetPx; b.Core.RootX = 0;
            m.Go(b, OutsideChoreo.RollOut(b.FeetPx, Ring));
            m.Settle(); b.Core.SetPose(PoseNames.Idle); m.Step(8);
            // The flyer follows him out: through the ropes, onto the apron, down to the floor.
            a.HomePx = a.FeetPx; a.Core.RootX = 0;
            m.Go(a, OutsideChoreo.ClimbOut(a.FeetPx, Ring, b.FeetPx - 26));
            m.Settle(); a.Facing = 1; b.Facing = -1; m.Step(16);
            // Back in: the big man climbs to the apron and steps through; the flyer rolls in under the bottom rope.
            m.Go(b, OutsideChoreo.ToApron(b.FeetPx, Balance.PixelFloorY, b.FeetPx + 10));
            m.Go(a, OutsideChoreo.Return(a.FeetPx, Balance.PixelFloorY, false, 210, 20));
            m.Settle();
            m.Go(b, OutsideChoreo.Return(b.FeetPx, Balance.PixelApronFeetY, true, 262, 0));
            m.Settle(); a.Facing = 1; b.Facing = -1;
            m.Step(30);
            return m.Frames;
        }
    }
}

namespace PixelPreview
{
    using Ringside.Animation;

    static partial class MovesPreview
    {
        static List<PixelCanvas> Showcase(PixelLook[] looks, (string seq, bool landed, int atkLook, int defLook)[] moves, int seed)
        {
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(seed % 4, seed) };
            var a = m.Add(looks[0], 216, 1); var b = m.Add(looks[1], 262, -1);
            m.Step(12);
            foreach (var (seq, landed, al, dl) in moves)
            {
                a.Sprites = PixelWrestlerPainter.PaintAll(looks[al]); b.Sprites = PixelWrestlerPainter.PaintAll(looks[dl]);
                a.Flash.Clear(); b.Flash.Clear();
                m.PlayMove(a, b, seq, landed);
                m.Settle(400);
                m.Step(16);
                // Reset to a neutral stance in the middle before the next one.
                a.Core.SetPose(PoseNames.Idle); b.Core.SetPose(PoseNames.Idle);
                var pa = new PixelPath(a.FeetPx, a.FeetY).To(216, Ring, 20, PixelPath.Walk).Face(1);
                var pb = new PixelPath(b.FeetPx, b.FeetY).To(262, Ring, 20, PixelPath.Walk).Face(-1);
                m.Go(a, pa); m.Go(b, pb); m.Settle(60); m.Step(8);
            }
            return m.Frames;
        }

        /// <summary>Irish whips: clothesline off the rebound, back body drop, spinebuster, corner splash.</summary>
        public static List<PixelCanvas> IrishWhip(PixelLook[] looks) => Showcase(looks, new[]
        {
            ("Whip Clothesline", true, 0, 1), ("Back Body Drop", true, 2, 3), ("Spinebuster", true, 0, 2), ("Corner Splash", true, 0, 1), ("Whip Dropkick", true, 2, 0),
        }, 4);

        /// <summary>Turnbuckle: climb, balance, elbow drop / splash / moonsault (missed) / crossbody; a springboard.</summary>
        public static List<PixelCanvas> TopRope(PixelLook[] looks) => Showcase(looks, new[]
        {
            ("Diving Elbow Drop", true, 0, 1), ("Moonsault", false, 2, 3), ("Diving Crossbody", true, 2, 0), ("Diving Splash", true, 0, 2), ("Springboard", true, 2, 1),
        }, 6);

        static (MatchPreview m, MatchPreview.W a, MatchPreview.W b) Pair(PixelLook[] looks, int seed, int la = 0, int lb = 1)
        {
            var m = new MatchPreview { Arena = PixelArenaPainter.Paint(seed % 4, seed) };
            var a = m.Add(looks[la], 214, 1); var b = m.Add(looks[lb], 254, -1);
            m.Step(10);
            return (m, a, b);
        }

        /// <summary>Recipe 1: side headlock, whip, lariat cut off by a drop toe hold, dropkick (no resets between links).</summary>
        public static List<PixelCanvas> SeqRecipe1(PixelLook[] looks)
        {
            var (m, a, b) = Pair(looks, 5, 0, 1);
            m.PlayLink(a, b, "Side Headlock"); m.Until(a, 44);
            m.PlayLink(a, b, "Irish Whip"); m.Until(a);
            m.RunIn(a, b, "Lariat");
            m.Interrupt(a, b, "Lariat");
            // the runner is on his way in: he drops for the toe hold
            m.PlayLink(b, a, "Drop Toe Hold"); m.Settle(150);
            m.PlayLink(b, a, "Dropkick"); m.Settle(200); m.Step(20);
            return m.Frames;
        }

        /// <summary>Wristlock reversals into a standoff (a mirror sequence).</summary>
        public static List<PixelCanvas> SeqMirror(PixelLook[] looks)
        {
            var (m, a, b) = Pair(looks, 6, 1, 3);
            m.PlayLink(a, b, "Lock-Up"); m.Until(a, 30);
            m.PlayLink(a, b, "Wristlock"); m.Until(a, 30);
            m.Interrupt(a, b, "Arm Wringer"); m.PlayLink(b, a, "Wristlock"); m.Until(b, 30);
            m.Interrupt(b, a, "Arm Wringer"); m.PlayLink(a, b, "Wristlock"); m.Until(a, 30);
            m.Interrupt(a, b, "Arm Wringer"); m.PlayLink(b, a, "Wristlock"); m.Until(b, 30);
            m.PlayLink(b, a, "Standoff"); m.Settle(120); m.Step(20);
            return m.Frames;
        }

        /// <summary>Counter of a counter: slam blocked into a waistlock, German blocked with elbows, superkick; then the rope-run hub.</summary>
        public static List<PixelCanvas> SeqCounterChain(PixelLook[] looks)
        {
            var (m, a, b) = Pair(looks, 7, 2, 0);
            m.Interrupt(a, b, "Slam");
            m.PlayLink(b, a, "Waistlock"); m.Until(b, 24);
            m.Interrupt(b, a, "German Suplex");
            m.PlayLink(a, b, "Forearm"); m.Until(a);
            m.PlayLink(a, b, "Superkick"); m.Settle(160);
            m.PlayLink(a, b, "Irish Whip"); m.Until(a);
            m.PlayLink(a, b, "Leapfrog", true, ropeRunIn: true); m.Until(a);
            m.PlayLink(a, b, "Hip Toss", true, ropeRunIn: true); m.Settle(200); m.Step(20);
            return m.Frames;
        }

        /// <summary>One row per sequence: frames sampled across its set-up and the move (cells written as PNGs for labelling).</summary>
        public static void MovesSheet(PixelLook[] looks, string dir, IList<string> names, int cells = 7)
        {
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            int idx = 0;
            foreach (var name in names)
            {
                var m = new MatchPreview { Arena = PixelArenaPainter.Paint(idx % 4, idx) };
                var a = m.Add(looks[idx % 2 == 0 ? 0 : 2], 220, 1); var b = m.Add(looks[idx % 2 == 0 ? 1 : 3], 258, -1);
                m.Step(4);
                int start = m.Frames.Count;
                bool landed = true;
                m.PlayMove(a, b, name, landed);
                m.Settle(400);
                int end = m.Frames.Count;
                var seq = m.Db.Moves.Move(name);
                for (int c = 0; c < cells; c++)
                {
                    int fi = start + (int)Math.Round((end - start - 1) * (c + 0.5) / cells);
                    var fr = m.Frames[Math.Max(start, Math.Min(end - 1, fi))];
                    var cell = new PixelCanvas(150, 96);
                    cell.Draw(fr, -165, -84);
                    Png.Save(cell.Upscale(2), Path.Combine(dir, $"{idx:000}_{c}.png"));
                }
                idx++;
            }
            File.WriteAllLines(Path.Combine(dir, "names.txt"), names);
            Console.WriteLine("wrote " + names.Count + " move rows to " + dir);
        }
    }
}
