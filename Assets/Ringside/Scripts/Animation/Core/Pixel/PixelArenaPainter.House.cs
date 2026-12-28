namespace Ringside.Animation.Pixel
{
    /// <summary>The hall with the house lights down: the story's last fight.</summary>
    public static partial class PixelArenaPainter
    {
        /// <summary>What the hall is multiplied by when it is this bright (1 = as painted): the dark is a cold blue.</summary>
        public static Rgba HouseTint(float light)
        {
            byte B(float v) => (byte)System.Math.Min(255, (int)(v * 255f + 0.5f));
            float dark = 1f - light;
            return new Rgba(B(light), B(light + 0.04f * dark), B(light + 0.18f * dark), 255);
        }

        /// <summary>
        /// The dark laid over the mat with the house lights down, so a white canvas doesn't light up the picture: a pool of
        /// light in the middle, in flat steps, and dim out at the ropes. The wrestlers are drawn over it at full brightness.
        /// </summary>
        public static PixelCanvas RingShade(PixelArenaLayers L)
        {
            var ring = L.RingBack;
            var c = new PixelCanvas(ring.Width, ring.Height);
            float cx = Mx + Balance.PixelRingCenterX, cy = My + (Balance.PixelRingBackY + Balance.PixelRingFrontY) / 2f;
            float rx = Balance.PixelRingFrontHalf, ry = (Balance.PixelRingFrontY - Balance.PixelRingBackY) * 0.75f;
            for (int y = 0; y < ring.Height; y++)
                for (int x = 0; x < ring.Width; x++)
                {
                    int i = y * ring.Width + x;
                    if (ring.Pixels[i].A == 0) continue;
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float far = System.Math.Min(1f, (float)System.Math.Sqrt(dx * dx + dy * dy));
                    float step = (float)System.Math.Floor(far * (Balance.RingShadeSteps - 0.01f)) / (Balance.RingShadeSteps - 1);
                    float dark = Balance.RingShadeMiddle + (Balance.RingShadeEdge - Balance.RingShadeMiddle) * step;
                    c.Pixels[i] = new Rgba(8, 10, 30, (byte)(dark * ring.Pixels[i].A));
                }
            return c;
        }

        /// <summary>Phones held up in the dark crowd: small cold lights where somebody sits. The two frames share most of them.</summary>
        public static PixelCanvas Phones(PixelArenaLayers L, int frame)
        {
            var crowd = L.Crowd[0];
            var c = new PixelCanvas(crowd.Width, crowd.Height);
            for (int y = 2; y < crowd.Height - 1; y += 5)
                for (int x = 2 + y % 3; x < crowd.Width - 2; x += 5)
                {
                    if (crowd.Pixels[y * crowd.Width + x].A < 255) continue;
                    uint h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ 0x9E3779B9u);
                    h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13;
                    if (h % Balance.HousePhonesOneIn != 0) continue;
                    if ((h >> 8) % 4 == (uint)frame) continue; // put down for a moment
                    c.FillRect(x, y, 1, 2, (h >> 12) % 3 == 0 ? Rgba.Hex(0xFFE9C0) : Rgba.Hex(0xDCEBFF));
                }
            return c;
        }
    }
}
