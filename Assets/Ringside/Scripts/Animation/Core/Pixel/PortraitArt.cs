using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// Menu portraits cut from the match wrestlers: the large cutscene model (the small sprite if the large frames
    /// are missing), trimmed to the figure or to head and shoulders. Painted through the painters every time, so
    /// changes to the art show up here too.
    /// </summary>
    public static class PortraitArt
    {
        /// <summary>The whole wrestler, trimmed to their pixels.</summary>
        public static PixelCanvas Body(PixelLook look, string pose = "idle.down")
        {
            var c = PixelLargePainter.Paint(look, pose) ?? PixelWrestlerPainter.Paint(look, pose);
            Bounds(c, 0, c.Height, out int x0, out int y0, out int x1, out int y1);
            return Cut(c, x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        /// <summary>A square of head and shoulders.</summary>
        public static PixelCanvas Head(PixelLook look, string pose = "idle.down")
        {
            var body = Body(look, pose);
            int side = Math.Max(8, (int)Math.Round(body.Height * 0.36));
            // Centre on the head: the pixels in the top part of the figure, not the whole body (arms stick out).
            Bounds(body, 0, side / 2, out int x0, out _, out int x1, out _);
            return Cut(body, (x0 + x1 + 1 - side) / 2, -2, side, side);
        }

        static void Bounds(PixelCanvas c, int fromRow, int toRow, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = c.Width; y0 = c.Height; x1 = -1; y1 = -1;
            for (int y = Math.Max(0, fromRow); y < Math.Min(c.Height, toRow); y++)
                for (int x = 0; x < c.Width; x++)
                {
                    if (c.Pixels[y * c.Width + x].A == 0) continue;
                    x0 = Math.Min(x0, x); x1 = Math.Max(x1, x);
                    y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                }
            if (x1 < 0) { x0 = 0; y0 = 0; x1 = c.Width - 1; y1 = c.Height - 1; }
        }

        static PixelCanvas Cut(PixelCanvas c, int left, int top, int w, int h)
        {
            var o = new PixelCanvas(w, h);
            for (int y = 0; y < o.Height; y++)
                for (int x = 0; x < o.Width; x++)
                    o.Pixels[y * o.Width + x] = c.Get(left + x, top + y);
            return o;
        }
    }
}
