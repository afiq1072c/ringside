using System.IO;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace PixelPreview
{
    /// <summary>The menu portraits (full body and head), for a few looks: dotnet run -- outDir portraits</summary>
    static class PortraitPreview
    {
        public static void Run(string outDir)
        {
            MovesPreview.UseMotionAssets();
            var looks = new[]
            {
                new PixelLook { Archetype = Archetype.Technician },
                new PixelLook { Trunks = Rgba.Hex(0x1660E5), Head = PixelHead.LongHair, Body = PixelBody.Heavy, Archetype = Archetype.Powerhouse },
                new PixelLook { Trunks = Rgba.Hex(0x19B359), Head = PixelHead.Mask, Body = PixelBody.Light, Tights = true, Archetype = Archetype.HighFlyer },
                new PixelLook { Trunks = Rgba.Hex(0x9433CC), Head = PixelHead.Mohawk, Singlet = true, Archetype = Archetype.Showman },
            };
            string[] poses = { "idle", "idle.down", "ready", "flex", "act-stare" };
            var sheet = new PixelCanvas(poses.Length * 170, looks.Length * 260);
            sheet.Clear(Rgba.Hex(0xDBD2F2));
            for (int r = 0; r < looks.Length; r++)
                for (int k = 0; k < poses.Length; k++)
                {
                    var c = PortraitArt.Body(looks[r], poses[k]);
                    sheet.Draw(c, k * 170 + 10, r * 260 + 250 - c.Height);
                }
            Png.Save(sheet, Path.Combine(outDir, "portrait_bodies.png"));
            var heads = new PixelCanvas(looks.Length * 100, 100);
            heads.Clear(Rgba.Hex(0xDBD2F2));
            for (int r = 0; r < looks.Length; r++) { var c = PortraitArt.Head(looks[r]); heads.Draw(c, r * 100 + 2, 2); System.Console.WriteLine("head " + c.Width + " body " + PortraitArt.Body(looks[r]).Height); }
            Png.Save(heads, Path.Combine(outDir, "portrait_heads.png"));
        }
    }
}
