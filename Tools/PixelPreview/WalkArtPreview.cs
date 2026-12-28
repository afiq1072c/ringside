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
            MovesPreview.UseMotionAssets();
            var hero = new PixelLook { Trunks = Rgba.Hex(0xD8262C), Boots = Rgba.Hex(0xD8262C), Hair = Rgba.Hex(0x3A2414) };
            var man = PixelLargePainter.Paint(hero, "idle");
            var own = new WalkKeepsakes { Belt = 3, SecondBelt = 1, Cups = 3, FiveStars = true, HundredMatches = true, OldFriend = true, Champion = true, TagChampion = true, Injured = true, Pictures = 3 };
            foreach (var place in new[] { WalkPlace.LockerRoom, WalkPlace.Office })
                foreach (int tier in new[] { 0, 3 })
                    Png.Save(WalkScenery.Room(place, tier, own).Crop(place == WalkPlace.Office ? 160 : 90, 0, 300, WalkRooms.Height), Path.Combine(outDir, $"own_{place}_{tier}.png"));
            var bought = new WalkKeepsakes { Pictures = 2, Belt = 2, GymKit = true, IceBath = true, Entrance = true };
            foreach (int tier in new[] { 0, 1, 2, 3 })
                foreach (var (place, x) in new[] { (WalkPlace.Gym, 60), (WalkPlace.Gym, 370), (WalkPlace.LockerRoom, 60), (WalkPlace.LockerRoom, 690), (WalkPlace.Corridor, 960) })
                {
                    var view = WalkScenery.Room(place, tier, bought).Crop(x, 0, WalkRooms.ViewWidth, WalkRooms.Height);
                    view.Draw(man, WalkRooms.ViewWidth / 2 - man.OriginX - 60, WalkRooms.FeetY - man.OriginY);
                    Png.Save(view, Path.Combine(outDir, $"bought_{tier}_{place}_{x}.png"));
                }
            for (int step = 1; step <= 3; step++)
            {
                var view = WalkScenery.Room(WalkPlace.Gym, 3, new WalkKeepsakes { GymKit = true, School = step, SchoolName = "Axel Esparza" }).Crop(560, 0, WalkRooms.ViewWidth, WalkRooms.Height);
                view.Draw(man, 110 - man.OriginX, WalkRooms.FeetY - 7 - man.OriginY);
                view.Draw(man, (step == 2 ? 365 : 200) - (man.Width - 1 - man.OriginX), WalkRooms.FeetY - man.OriginY, true);
                Png.Save(view, Path.Combine(outDir, $"school_{step}.png"));
            }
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
