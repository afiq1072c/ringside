using System;
using System.IO;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace PixelPreview
{
    static class Program
    {
        static int Main(string[] args)
        {
            string outDir = args.Length > 0 ? args[0] : "output";
            Directory.CreateDirectory(outDir);
            Sheet(Path.Combine(outDir, "sprites.png"));
            Tiers(outDir);
            return 0;
        }

        static PixelLook[] Looks => new[]
        {
            new PixelLook { Archetype = Archetype.Powerhouse, Head = PixelHead.Bald, Trunks = Rgba.Hex(0x1F1F29), Boots = Rgba.Hex(0xD92E33), Skin = Rgba.Hex(0xC99466) },
            new PixelLook { Archetype = Archetype.Technician, Head = PixelHead.ShortHair, Trunks = Rgba.Hex(0x2961E6), Boots = Rgba.Hex(0xF2F2F2), Hair = Rgba.Hex(0x3B2412) },
            new PixelLook { Archetype = Archetype.HighFlyer, Head = PixelHead.Mask, Trunks = Rgba.Hex(0x1AB359), Boots = Rgba.Hex(0xF2D933), Tights = true },
            new PixelLook { Archetype = Archetype.Showman, Head = PixelHead.LongHair, Trunks = Rgba.Hex(0x9433CC), Boots = Rgba.Hex(0xF28C1A), Hair = Rgba.Hex(0xE6C766), Skin = Rgba.Hex(0x9E6B47) },
        };

        static void Tiers(string outDir)
        {
            var looks = Looks;
            for (int t = 0; t < 4; t++)
            {
                var sc = new Scene { Arena = PixelArenaPainter.Paint(t, 7) };
                float fy = Ringside.Balance.PixelFeetY;
                sc.Actors.Add(new Scene.Actor { Sprite = PixelWrestlerPainter.Paint(looks[t], "strike"), Sx = 226, Sy = fy, Shadow = true, Order = 1 });
                sc.Actors.Add(new Scene.Actor { Sprite = PixelWrestlerPainter.Paint(looks[(t + 1) % 4], "hit-react"), Sx = 252, Sy = fy, Flip = true, Shadow = true });
                sc.Actors.Add(new Scene.Actor { Sprite = PixelWrestlerPainter.Paint(looks[(t + 2) % 4], "walk-a"), Sx = 64, Sy = 120, Shadow = true });
                Png.Save(sc.Render().Upscale(2), Path.Combine(outDir, "tier" + t + ".png"));
            }
        }

        static void Sheet(string path)
        {
            var looks = new[]
            {
                new PixelLook { Archetype = Archetype.Powerhouse, Head = PixelHead.Bald, Trunks = Rgba.Hex(0x1F1F29), Boots = Rgba.Hex(0xD92E33), Skin = Rgba.Hex(0xC99466) },
                new PixelLook { Archetype = Archetype.Technician, Head = PixelHead.ShortHair, Trunks = Rgba.Hex(0x2961E6), Boots = Rgba.Hex(0xF2F2F2), Hair = Rgba.Hex(0x3B2412) },
                new PixelLook { Archetype = Archetype.HighFlyer, Head = PixelHead.Mask, Trunks = Rgba.Hex(0x1AB359), Boots = Rgba.Hex(0xF2D933), Tights = true },
                new PixelLook { Archetype = Archetype.Showman, Head = PixelHead.LongHair, Trunks = Rgba.Hex(0x9433CC), Boots = Rgba.Hex(0xF28C1A), Hair = Rgba.Hex(0xE6C766), Skin = Rgba.Hex(0x9E6B47) },
            };
            int n = PixelPoseMap.SpriteNames.Length, cell = Ringside.Balance.PixelCell;
            var sheet = new PixelCanvas(n * cell, looks.Length * cell);
            sheet.Clear(Rgba.Hex(0x6E7FA0));
            for (int r = 0; r < looks.Length; r++)
                for (int i = 0; i < n; i++)
                {
                    var spr = PixelWrestlerPainter.Paint(looks[r], PixelPoseMap.SpriteNames[i]);
                    sheet.Draw(PixelWrestlerPainter.Shadow(), i * cell + 32 - 11, r * cell + 57);
                    sheet.Draw(spr, i * cell, r * cell);
                }
            Png.Save(sheet.Upscale(3), path);
            Console.WriteLine("wrote " + path);
        }
    }
}
