using System;
using System.Collections.Generic;
using System.IO;
using Ringside;
using Ringside.Animation;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>
    /// Readability reel: a handful of moves (suplex, lariat, body slam, a top-rope dive, a submission) played one
    /// after another in the real camera view. Writes the frames plus captions.txt ("frame caption" for the frame each
    /// move's caption pops), so a script can lay the HUD caption over them for the GIF.
    /// </summary>
    static class ReadablePreview
    {
        public static readonly string[] Reel = { "Suplex", "Lariat", "Slam", "Diving Splash", "Boston Crab" };

        public static void Run(PixelLook[] looks, string dir, IList<string> moves = null)
        {
            moves = moves ?? Reel;
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            var all = new List<PixelCanvas>();
            var captions = new List<string>();
            int idx = 0;
            foreach (var name in moves)
            {
                var m = new MatchPreview { Arena = PixelArenaPainter.Paint(2, 9) };
                var a = m.Add(looks[idx % 2 == 0 ? 0 : 2], 222, 1); var b = m.Add(looks[idx % 2 == 0 ? 1 : 3], 258, -1);
                m.Step(10);
                var seq = m.Db.Moves.Move(name);
                var plan = MoveChoreo.Plan(ExtraMoves.SetupFor(name), seq, a.FeetPx, a.FeetY, b.FeetPx, b.FeetY, true, ExtraMoves.TargetDown(name));
                int at = all.Count + m.Frames.Count + plan.ExchangeAt / 2;
                m.PlayMove(a, b, name, true);
                m.Settle(400);
                m.Step(16);
                string cap = MoveCaptions.For(name);
                if (cap != null) captions.Add(at + " " + cap);
                all.AddRange(m.Frames);
                idx++;
            }
            for (int i = 0; i < all.Count; i++) Png.Save(all[i], Path.Combine(dir, $"f{i:0000}.png"));
            File.WriteAllLines(Path.Combine(dir, "captions.txt"), captions);
            Console.WriteLine("wrote " + all.Count + " readable frames to " + dir);
        }
    }
}
