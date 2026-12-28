using System;
using System.Diagnostics;
using System.IO;
using Ringside.Animation.Pixel;
using Ringside.Walk;

namespace PixelPreview
{
    /// <summary>The walkable rooms: whole panoramas and game-sized views with a wrestler for scale. dotnet run -- outDir walkart</summary>
    static class WalkArtPreview
    {
        public static void Run(string outDir)
        {
            var hero = new PixelLook { Trunks = Rgba.Hex(0xD8262C), Boots = Rgba.Hex(0xD8262C), Hair = Rgba.Hex(0x3A2414) };
            var man = PixelLargePainter.Paint(hero, "idle");
            foreach (WalkPlace place in Enum.GetValues(typeof(WalkPlace)))
            {
                var room = WalkRooms.Get(place);
                foreach (int tier in new[] { 0, 1, 2, 3 })
                {
                    var clock = Stopwatch.StartNew();
                    var back = WalkScenery.Room(place, tier);
                    var front = WalkScenery.Foreground(place, tier);
                    Console.WriteLine($"{place} tier {tier}: {clock.ElapsedMilliseconds} ms");
                    var full = new PixelCanvas(room.Width, WalkRooms.Height);
                    full.Draw(back, 0, 0);
                    if (front != null) full.Draw(front, 0, 0);
                    Png.Save(full, Path.Combine(outDir, $"walk_{place}_{tier}.png"));

                    // game-sized views, two across, a wrestler standing on every spot and standing place
                    var xs = new System.Collections.Generic.List<int>();
                    foreach (var s in room.Spots) xs.Add(s.X);
                    xs.AddRange(room.Standing);
                    xs.Sort();
                    var sheet = new PixelCanvas(WalkRooms.ViewWidth * 2 + 4, (xs.Count + 1) / 2 * (WalkRooms.Height + 4));
                    sheet.Clear(Rgba.White);
                    for (int i = 0; i < xs.Count; i++)
                    {
                        var stage = new PixelCanvas(room.Width, WalkRooms.Height);
                        stage.Draw(back, 0, 0);
                        stage.Draw(man, xs[i] - man.OriginX, WalkRooms.FeetY - man.OriginY);
                        if (front != null) stage.Draw(front, 0, 0);
                        int cam = Math.Clamp(xs[i] - WalkRooms.ViewWidth / 2, 0, room.Width - WalkRooms.ViewWidth);
                        sheet.Draw(stage.Crop(cam, 0, WalkRooms.ViewWidth, WalkRooms.Height), i % 2 * (WalkRooms.ViewWidth + 4), i / 2 * (WalkRooms.Height + 4));
                    }
                    Png.Save(sheet, Path.Combine(outDir, $"views_{place}_{tier}.png"));
                    WalkPreview.Peopled(outDir, place, tier);
                }
            }
        }
    }
}
