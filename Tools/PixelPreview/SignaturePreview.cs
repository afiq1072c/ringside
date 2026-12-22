using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Ringside;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace PixelPreview
{
    /// <summary>
    /// The signature clips of the pre-match video screen, without Unity: dotnet run -- outDir signature. Writes a strip
    /// of moments per animation (from the left and from the right) and prints how long each runs and costs.
    /// </summary>
    static class SignaturePreview
    {
        public static readonly string[] Anims =
        {
            SignatureMoves.AnimSlam, SignatureMoves.AnimPowerbomb, SignatureMoves.AnimSpinebuster, SignatureMoves.AnimSuplex, SignatureMoves.AnimSubmission, SignatureMoves.AnimSpringboard,
            SignatureMoves.AnimMoonsault, SignatureMoves.AnimCrossbody, SignatureMoves.AnimDropkick, SignatureMoves.AnimLariat, SignatureMoves.AnimSuperkick, SignatureMoves.AnimElbow,
        };

        public static void Run(string outDir, PixelLook[] looks)
        {
            Directory.CreateDirectory(outDir);
            var sw = Stopwatch.StartNew();
            var arena = PixelArenaPainter.Paint(3, 7);
            Console.WriteLine("arena " + sw.ElapsedMilliseconds + " ms");
            var db = AnimationDatabase.Default();
            const int cols = 9; int w = SignatureClip.Width, h = SignatureClip.Height;
            var sheet = new PixelCanvas(cols * (w + 2), Anims.Length * (h + 2));
            for (int r = 0; r < Anims.Length; r++)
            {
                SignatureClip New() => new SignatureClip(new SignatureShot { Attacker = looks[r % 2], Defender = looks[(r + 1) % 2], Sequence = Anims[r], Right = r % 2 == 1 }, db);
                var probe = New(); while (!probe.Done) probe.Step();
                var c = New(); var pic = new PixelCanvas(w, h);
                int impact = probe.ImpactFrame, end = probe.Frame;
                int[] at = { 1, impact * 3 / 10, impact * 5 / 10, impact * 7 / 10, impact * 17 / 20, impact - 4, impact + 12, impact + 45, end };
                sw.Restart(); double worst = 0; int drawn = 0;
                for (int k = 0, f = 0; f < end; f++)
                {
                    var one = Stopwatch.StartNew();
                    c.Step();
                    if (f % 2 == 0) { c.Render(pic, arena); drawn++; }
                    worst = Math.Max(worst, one.Elapsed.TotalMilliseconds);
                    while (k < cols && c.Frame == at[k]) { c.Render(pic, arena); sheet.Draw(pic.Crop(0, 0, c.ViewWidth, c.ViewHeight), k * (w + 2), r * (h + 2)); k++; }
                }
                Console.WriteLine($"{Anims[r],-20} lands {impact,3}  ends {end,3} frames ({end / 60f / Balance.PlayRate1x:0.0} s)  {sw.Elapsed.TotalMilliseconds / drawn:0.00} ms a picture, worst {worst:0.0} ms");
            }
            Png.Save(sheet, Path.Combine(outDir, "signatures.png"));
            int y = 0; var cards = new PixelCanvas(w * 4 + 6, h);
            foreach (var (s, m) in new[] { (Stakes.Standard, MatchStipulation.Standard), (Stakes.Title, MatchStipulation.Standard), (Stakes.Standard, MatchStipulation.IronMan), (Stakes.Grudge, MatchStipulation.Hardcore) })
                cards.Draw(SignatureReel.Card(s, m), y++ * (w + 2), 0);
            Png.Save(cards.Upscale(2), Path.Combine(outDir, "cards.png"));
        }
    }
}
