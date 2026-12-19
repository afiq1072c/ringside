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
            Clip(outDir);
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

        /// <summary>The preview clip: entrance walk (tier 3), strike exchange, grapple -> slam with hit-stop, cover + pin.</summary>
        static void Clip(string outDir)
        {
            var looks = Looks;
            var frames = new System.Collections.Generic.List<PixelCanvas>();
            var labels = new System.Collections.Generic.List<string>();

            // 1) Entrance walk, sampled from the real EntranceTimeline.
            {
                var m = new MatchPreview { Arena = PixelArenaPainter.Paint(3, 7) };
                var a = m.Add(looks[1], 0, 1); var b = m.Add(looks[0], 0, -1);
                var tl = EntranceTimeline.Build(0, false);
                m.Titan = looks[0].Trunks;
                int start = tl.TeamStart[1], end = tl.EndOf(1, 0);
                int startB = tl.TeamStart[0];
                int[] ranges = { start, start + 130, start + 150, end - 20, startB + 40, startB + 200 };
                for (int r = 0; r < ranges.Length; r += 2)
                    for (int f = ranges[r]; f < ranges[r + 1]; f += 2)
                    {
                        foreach (var (w, team) in new[] { (a, 0), (b, 1) })
                        {
                            var s = tl.Sample(f, team, 0);
                            w.Visible = s.Visible; w.Override = s.Sprite; w.Facing = s.Facing; w.HomePx = s.Sx; w.FeetY = s.Sy; w.Core.RootX = 0;
                        }
                        if (team1Focus(tl, f, out var fx, out var fy)) frames.Add(m.Render(new Vector2Focus(fx, fy))); else frames.Add(m.Render(new Vector2Focus(240, 134)));
                        labels.Add("entrance");
                    }
                bool team1Focus(EntranceTimeline t, int f, out float x, out float y)
                {
                    for (int team = 0; team < 2; team++)
                    {
                        int tm = t.Order[1 - team];
                        var s = t.Sample(f, tm, 0);
                        if (s.Visible && !s.Done) { x = s.Sx; y = s.Sy - Ringside.Balance.PixelCameraFeetBias; return true; }
                    }
                    x = 240; y = 134; return false;
                }
            }

            // 2) Strike exchange + 3) grapple -> slam + 4) cover and pin (tier 2).
            {
                var m = new MatchPreview { Arena = PixelArenaPainter.Paint(2, 9) };
                var a = m.Add(looks[1], 226, 1); var b = m.Add(looks[0], 254, -1);
                m.Step(30);
                m.Exchange(a, b, "Punch", false); m.Step(40);
                m.Exchange(b, a, "Clothesline", false); m.Step(60);
                a.HomePx = a.FeetPx; a.Core.RootX = 0; a.Facing = 1; b.HomePx = 254; b.Facing = -1; m.Step(10);
                m.Exchange(a, b, "Kick", false); m.Step(44);
                b.HomePx = Math.Max(b.HomePx, a.FeetPx + 26); m.Step(10);
                // Grapple -> slam: the defender is locked to the attacker's paired frames.
                m.Exchange(b, a, "Slam", true); m.Step(40);
                // Cover and pin.
                b.HomePx = b.FeetPx; b.Core.RootX = 0;
                b.HomePx = a.FeetPx + 17; b.Facing = -1;
                b.Core.Play(m.Db.Moves.Move("Cover")); m.Step(70);
                foreach (var f in m.Frames) { frames.Add(f); labels.Add("match"); }
            }
            var dir = Path.Combine(outDir, "clip");
            Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            for (int i = 0; i < frames.Count; i++) Png.Save(frames[i], Path.Combine(dir, $"f{i:0000}.png"));
            Console.WriteLine("wrote " + frames.Count + " clip frames to " + dir);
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
