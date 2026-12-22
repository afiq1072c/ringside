using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The cutscene places away from the ring, painted in the match art's flat, hard-pixel style at 480x270. Rooms come
    /// from <see cref="PixelCutsceneArt"/>; the entrance ramp and the corridor are here.
    /// </summary>
    public static class CineBackdrops
    {
        static readonly Rgba Ink = Rgba.Hex(0x140E1C);
        const int Floor = 176;

        static void Box(PixelCanvas c, int x, int y, int w, int h, Rgba fill)
        {
            c.FillRect(x - 1, y - 1, w + 2, h + 2, Ink);
            c.FillRect(x, y, w, h, fill);
            c.FillRect(x, y, w, 2, fill.Lighten(0.18f));
            c.FillRect(x, y + h - 3, w, 3, fill.Shade(0.72f));
        }

        static void Room(PixelCanvas c, int wall, int floor)
        {
            var w = Rgba.Hex(wall); var f = Rgba.Hex(floor);
            c.Clear(w);
            c.FillRect(0, 0, c.Width, 36, w.Shade(0.7f));
            c.FillRect(0, Floor - 10, c.Width, 10, w.Shade(0.8f));
            c.FillRect(0, Floor, c.Width, c.Height - Floor, f);
            for (int y = Floor; y < c.Height; y += 16) c.FillRect(0, y, c.Width, 1, f.Shade(0.82f));
            c.FillRect(0, Floor, c.Width, 2, Ink);
        }

        public static PixelCanvas Paint(CinePlace place)
        {
            // The pixel art set's rooms; only the entrance ramp and the corridor are painted here.
            switch (place)
            {
                case CinePlace.LockerRoom: return PixelCutsceneArt.Backdrop(CutsceneSet.LockerRoom);
                case CinePlace.Gym: return PixelCutsceneArt.Backdrop(CutsceneSet.Gym);
                case CinePlace.Airport: return PixelCutsceneArt.Backdrop(CutsceneSet.Airport);
                case CinePlace.Road: return PixelCutsceneArt.Backdrop(CutsceneSet.CarPark);
            }
            var c = new PixelCanvas(Balance.PixelRefWidth, Balance.PixelRefHeight);
            switch (place)
            {
                case CinePlace.Curtain: Curtain(c); break;
                default: Corridor(c); break;
            }
            return c;
        }

        /// <summary>The entrance: a dark stage, a red curtain split in the middle, a lit ramp toward the camera.</summary>
        static void Curtain(PixelCanvas c)
        {
            Room(c, 0x120E22, 0x14121E);
            var red = Rgba.Hex(0x8C1420);
            Box(c, 96, 22, 288, Floor - 22, red);
            for (int x = 100; x < 384; x += 18) c.FillRect(x, 24, 7, Floor - 26, red.Shade(0.7f));
            c.FillPolygon(new[] { 232f, 248f, 262f, 218f }, new[] { 24f, 24f, 176f, 176f }, Rgba.Hex(0xFFF2C8));
            Box(c, 88, 14, 304, 12, Rgba.Hex(0xF5C842));
            for (int x = 96; x < 392; x += 16) c.FillRect(x, 18, 4, 4, Rgba.White);
            c.FillPolygon(new[] { 192f, 288f, 344f, 136f }, new[] { 176f, 176f, 270f, 270f }, Rgba.Hex(0x8C1420));
            for (int y = 184; y < 270; y += 14)
            {
                float k = (y - 176) / 94f;
                c.FillRect((int)(190 - 56 * k), y, 4, 4, Rgba.Hex(0xF5C842));
                c.FillRect((int)(286 + 56 * k), y, 4, 4, Rgba.Hex(0xF5C842));
            }
        }

        /// <summary>Backstage, looking down to the lit doorway the wrestler walks toward.</summary>
        static void Corridor(PixelCanvas c)
        {
            c.Clear(Rgba.Hex(0x1C1A24));
            c.FillPolygon(new[] { 0f, 190f, 190f, 0f }, new[] { 0f, 66f, 170f, 270f }, Rgba.Hex(0x3A3440));
            c.FillPolygon(new[] { 480f, 290f, 290f, 480f }, new[] { 0f, 66f, 170f, 270f }, Rgba.Hex(0x302A38));
            c.FillPolygon(new[] { 0f, 480f, 290f, 190f }, new[] { 270f, 270f, 170f, 170f }, Rgba.Hex(0x4A4450));
            Box(c, 196, 76, 88, 94, Rgba.Hex(0xFFF2C8));
            c.FillPolygon(new[] { 196f, 284f, 372f, 108f }, new[] { 170f, 170f, 270f, 270f }, new Rgba(255, 240, 200, 46), true);
            for (int i = 0; i < 4; i++)
            {
                float k = i / 4f;
                int w = (int)(70 - 52 * k), y = (int)(10 + 52 * k);
                c.FillRect(240 - w / 2, y, w, (int)(7 - 4 * k), Rgba.Hex(0xE8E8F8));
            }
            c.Line(0, 40, 190, 92, Rgba.Hex(0x6A6470)); c.Line(480, 40, 290, 92, Rgba.Hex(0x5A5460));
        }

    }
}
