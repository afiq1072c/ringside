using System;
using System.IO;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>Cutscene contact sheets: every scene at four moments, through its camera. dotnet run -- outDir cine [name]</summary>
    static class CinePreview
    {
        /// <summary>What a full screen shows: the scene's camera (StillView), clamped to the stage.</summary>
        static PixelCanvas Framed(CineScene s, PixelCanvas src)
        {
            int w = src.Width, h = src.Height;
            var dst = new PixelCanvas(w, h);
            float cw = w / s.Zoom, ch = h / s.Zoom;
            float x0 = Math.Clamp(s.FocusU * w - cw / 2, 0, w - cw), y0 = Math.Clamp(s.FocusV * h - ch / 2, 0, h - ch);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    dst.Pixels[y * w + x] = src.Pixels[(int)(y0 + y / (float)h * ch) * w + (int)(x0 + x / (float)w * cw)];
            return dst;
        }

        /// <summary>One scene as a looping GIF at 10 fps, through its camera: -- outDir cine gif:name</summary>
        static void Gif(string outDir, string name)
        {
            var s = CineScenes.Build(name, new CineCast());
            var frames = new System.Collections.Generic.List<PixelCanvas>();
            for (float t = 0f; t < s.Duration; t += 0.1f) frames.Add(Framed(s, CineStage.Render(s, t)));
            MovesPreview.SaveGif(frames, Path.Combine(outDir, name), Path.Combine(outDir, name + ".gif"), 10);
        }

        public static void Run(string outDir, string only)
        {
            MovesPreview.UseMotionAssets();
            if (only != null && only.StartsWith("gif:", StringComparison.Ordinal))
            {
                foreach (var n in only.Substring(4).Split(',')) Gif(outDir, n);
                return;
            }
            var cast = new CineCast();
            string[] names = only != null ? only.Split(',') : CineScenes.Names;
            const int perSheet = 7;
            int w = CineStage.Width, h = CineStage.Height;
            for (int page = 0; page * perSheet < names.Length; page++)
            {
                int rows = Math.Min(perSheet, names.Length - page * perSheet);
                var sheet = new PixelCanvas(w * 4 + 12, rows * (h + 4));
                sheet.Clear(Rgba.White);
                for (int r = 0; r < rows; r++)
                {
                    var s = CineScenes.Build(names[page * perSheet + r], cast);
                    for (int k = 0; k < 4; k++) sheet.Draw(Framed(s, CineStage.Render(s, s.Duration * (0.05f + 0.3f * k))), k * (w + 4), r * (h + 4));
                }
                Png.Save(sheet, Path.Combine(outDir, "cine_" + page + ".png"));
            }
        }
    }
}
