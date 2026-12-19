using System;
using System.IO;
using System.IO.Compression;
using Ringside.Animation.Pixel;

namespace PixelPreview
{
    /// <summary>Minimal RGBA PNG writer (no dependencies).</summary>
    static class Png
    {
        static readonly uint[] Crc = MakeCrc();

        static uint[] MakeCrc()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[n] = c; }
            return t;
        }

        static void Chunk(Stream s, string type, byte[] data)
        {
            var len = BitConverter.GetBytes(data.Length); Array.Reverse(len); s.Write(len, 0, 4);
            var tb = System.Text.Encoding.ASCII.GetBytes(type); s.Write(tb, 0, 4); s.Write(data, 0, data.Length);
            uint c = 0xFFFFFFFFu;
            foreach (var b in tb) c = Crc[(c ^ b) & 0xFF] ^ (c >> 8);
            foreach (var b in data) c = Crc[(c ^ b) & 0xFF] ^ (c >> 8);
            var cb = BitConverter.GetBytes(c ^ 0xFFFFFFFFu); Array.Reverse(cb); s.Write(cb, 0, 4);
        }

        public static void Save(PixelCanvas c, string path)
        {
            using var f = File.Create(path);
            f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            var ihdr = new byte[13];
            void BE(int v, int o) { ihdr[o] = (byte)(v >> 24); ihdr[o + 1] = (byte)(v >> 16); ihdr[o + 2] = (byte)(v >> 8); ihdr[o + 3] = (byte)v; }
            BE(c.Width, 0); BE(c.Height, 4); ihdr[8] = 8; ihdr[9] = 6;
            Chunk(f, "IHDR", ihdr);
            var raw = new byte[(c.Width * 4 + 1) * c.Height];
            int k = 0;
            for (int y = 0; y < c.Height; y++)
            {
                raw[k++] = 0;
                for (int x = 0; x < c.Width; x++) { var p = c.Pixels[y * c.Width + x]; raw[k++] = p.R; raw[k++] = p.G; raw[k++] = p.B; raw[k++] = p.A; }
            }
            using var ms = new MemoryStream();
            using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
            Chunk(f, "IDAT", ms.ToArray());
            Chunk(f, "IEND", Array.Empty<byte>());
        }
    }
}
