using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The cutscene places away from the ring, painted in the match art's flat, hard-pixel style: 480x270, with the
    /// floor's far edge at y 176 and room to stand down to y 240.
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
            var c = new PixelCanvas(Balance.PixelRefWidth, Balance.PixelRefHeight);
            switch (place)
            {
                case CinePlace.Curtain: Curtain(c); break;
                case CinePlace.Corridor: Corridor(c); break;
                case CinePlace.LockerRoom: LockerRoom(c); break;
                case CinePlace.Gym: Gym(c); break;
                case CinePlace.Airport: Airport(c); break;
                default: Road(c); break;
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

        static void LockerRoom(PixelCanvas c)
        {
            Room(c, 0x2A3448, 0x3A3440);
            for (int i = 0; i < 9; i++)
            {
                int x = 22 + i * 49;
                Box(c, x, 52, 42, 112, Rgba.Hex(i % 3 == 1 ? 0x3C5A8C : 0x34507C));
                for (int v = 0; v < 4; v++) c.FillRect(x + 10, 62 + v * 5, 22, 2, Ink);
                c.FillRect(x + 34, 108, 3, 9, Rgba.Hex(0xC0C0CC));
            }
            Box(c, 150, 204, 180, 9, Rgba.Hex(0x9E6C3C));
            Box(c, 160, 214, 8, 20, Rgba.Hex(0x5A5460));
            Box(c, 312, 214, 8, 20, Rgba.Hex(0x5A5460));
            Box(c, 214, 8, 52, 8, Rgba.Hex(0xE8E8F8));
        }

        static void Gym(PixelCanvas c)
        {
            Room(c, 0x6A4A3A, 0x34303C);
            for (int i = 0; i < 3; i++)
            {
                int x = 40 + i * 160;
                Box(c, x, 42, 86, 52, Rgba.Hex(0x8CC8F0));
                c.FillRect(x + 42, 42, 3, 52, Ink);
            }
            for (int x = 18; x < 130; x += 28) { c.FillEllipse(x, 160, 13, 13, Ink); c.FillEllipse(x, 160, 5, 5, Rgba.Hex(0x6A6470)); }
            Box(c, 10, 172, 134, 6, Rgba.Hex(0x9A9AA8));
            c.Line(404, 36, 404, 74, Ink); Box(c, 392, 74, 24, 66, Rgba.Hex(0xB83A30));
            Box(c, 196, 110, 90, 30, Rgba.Hex(0xE8E0C8));
            for (int x = 204; x < 280; x += 12) c.FillRect(x, 120, 8, 10, Rgba.Hex(0xB83A30));
        }

        /// <summary>Departures: a wall of glass, a plane out on the apron, the board.</summary>
        static void Airport(PixelCanvas c)
        {
            Room(c, 0x8CC8F0, 0xB8B4C0);
            c.FillRect(0, 138, c.Width, 28, Rgba.Hex(0x70707C));
            c.FillEllipse(300, 112, 96, 16, Rgba.Hex(0xF4F1EA));
            c.FillPolygon(new[] { 210f, 226f, 250f, 232f }, new[] { 112f, 66f, 66f, 112f }, Rgba.Hex(0xD92E33));
            c.FillPolygon(new[] { 286f, 334f, 300f, 266f }, new[] { 114f, 152f, 152f, 118f }, Rgba.Hex(0xC0C0CC));
            for (int x = 262; x < 372; x += 12) c.FillRect(x, 106, 6, 5, Rgba.Hex(0x3C6CF0));
            for (int x = 0; x <= c.Width; x += 80) c.FillRect(x, 0, 5, Floor, Rgba.Hex(0x3A3440));
            c.FillRect(0, 56, c.Width, 3, Rgba.Hex(0x3A3440));
            Box(c, 26, 70, 120, 46, Rgba.Hex(0x14121E));
            for (int r = 0; r < 4; r++) { c.FillRect(34, 78 + r * 10, 56, 3, Rgba.Hex(0xF5C842)); c.FillRect(100, 78 + r * 10, 34, 3, Rgba.Hex(0x4CB848)); }
        }

        /// <summary>A night road out of town, for leaving and going home.</summary>
        static void Road(PixelCanvas c)
        {
            Room(c, 0x14102A, 0x24222E);
            for (int i = 0; i < 70; i++) c.FillRect((i * 137) % 480, (i * 71) % 110, 1, 1, Rgba.White);
            c.FillEllipse(392, 50, 16, 16, Rgba.Hex(0xF4F1EA));
            for (int i = 0; i < 12; i++)
            {
                int x = i * 42, h = 30 + (i * 53) % 58;
                Box(c, x, Floor - h, 34, h, Rgba.Hex(0x221C3A));
                for (int wy = Floor - h + 8; wy < Floor - 6; wy += 12)
                    if ((i + wy) % 3 != 0) c.FillRect(x + 8, wy, 5, 5, Rgba.Hex(0xF5C842));
            }
            c.FillRect(0, 196, c.Width, 48, Rgba.Hex(0x34303C));
            for (int x = 10; x < 480; x += 56) c.FillRect(x, 218, 28, 3, Rgba.Hex(0xF5C842));
            Box(c, 70, 96, 5, 100, Rgba.Hex(0x5A5460));
            c.FillEllipse(73, 94, 9, 7, Rgba.Hex(0xFFF2B0));
        }
    }
}
