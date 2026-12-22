using System;
using System.Collections.Generic;
using System.IO;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>The story's art: dotnet run -- outDir storyart (props and backdrops on contact sheets).</summary>
    static class StoryPreview
    {
        public static void Art(string outDir)
        {
            MovesPreview.UseMotionAssets();
            string[] sets = { "hill", "grey:hill", "kitchen", "grey:kitchen", "ringside", "grey:ringside", "ringside_empty", "dark:ringside_empty", "door", "grey:dome" };
            var sheet = new PixelCanvas(484 * 2, 274 * 5); int i = 0;
            foreach (var n in sets)
            {
                var c = new PixelCanvas(480, 270); c.Draw(StoryArt.Set(n), 0, 0);
                if (n.EndsWith("hill")) StoryArt.Kite(c, 360, 60, 22, 0.3f, 1f, true, 200, 180);
                if (n.EndsWith("kitchen")) StoryArt.Phone(c, 262, 96, true, 0.6f);
                if (n.Contains("ringside")) { StoryArt.NearRopes(c, n[0] == 'g'); if (n == "ringside") StoryArt.SeatedBack(c, 300, 250, Rgba.Hex(0x3C4048), Rgba.Hex(0x55504C)); StoryArt.Chair(c, 200, 250, n.StartsWith("dark"), n[0] == 'g'); StoryArt.Boots(c, 100, 250); }
                sheet.Draw(c, i % 2 * 484, i / 2 * 274); i++;
            }
            Png.Save(sheet, Path.Combine(outDir, "story_sets.png"));
            var p = new PixelCanvas(960, 270); p.Clear(Rgba.Hex(0x707888));
            var crane = StoryScenes.Crane; string[] poses = { "idle", "idle.down", "act-point", "act-stare", "walk", "idle.up" };
            for (int k = 0; k < poses.Length; k++) { var s = PixelLargePainter.Paint(crane, poses[k], 0, PixelFace.Neutral, PixelOutfit.Suit); p.Draw(s, 80 + k * 110 - s.OriginX, 250 - s.OriginY); }
            var kid = StoryArt.Shrink(PixelLargePainter.Paint(new PixelLook(), "idle", 0, PixelFace.Happy, PixelOutfit.Tracksuit), 0.6f); p.Draw(kid, 740, 250 - kid.OriginY);
            var kid2 = StoryArt.Shrink(PixelLargePainter.Paint(new PixelLook(), "idle.up", 0, PixelFace.Happy, PixelOutfit.Tracksuit), 0.6f); p.Draw(kid2, 840, 250 - kid2.OriginY);
            Png.Save(p, Path.Combine(outDir, "story_people.png"));
        }
    }
}
