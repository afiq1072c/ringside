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
