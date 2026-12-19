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

        /// <summary>Load the baked Blender frames (the game's default look) if the assets are there.</summary>
        public static void UseMotionAssets()
        {
            string dir = null;
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Assets/Ringside/Resources/Ringside/PixelSprites"))) { dir = Path.Combine(d.FullName, "Assets/Ringside/Resources/Ringside/PixelSprites"); break; }
            if (dir == null) return;
            PixelMotionLibrary.Active = PixelMotionLibrary.Load(File.ReadAllText(Path.Combine(dir, "pixel_motion.json")), name =>
            {
                string p = Path.Combine(dir, name + ".png");
                if (!File.Exists(p)) return null;
                var rgba = Png.Load(p, out int w, out int h);
                return new PixelMotionAtlas { Width = w, Height = h, Rgba = rgba };
            });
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
