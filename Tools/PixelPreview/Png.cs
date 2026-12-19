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

        /// <summary>Read an 8-bit RGBA (color type 6) or RGB (2) non-interlaced PNG: width, height, RGBA rows top first.</summary>
        public static byte[] Load(string path, out int width, out int height)
        {
            var data = File.ReadAllBytes(path);
            int p = 8, w = 0, h = 0, ctype = 0;
            var idat = new MemoryStream();
            int BE(int o) => (data[o] << 24) | (data[o + 1] << 16) | (data[o + 2] << 8) | data[o + 3];
            while (p + 8 <= data.Length)
            {
                int len = BE(p); string type = System.Text.Encoding.ASCII.GetString(data, p + 4, 4);
                if (type == "IHDR")
                {
                    w = BE(p + 8); h = BE(p + 12); ctype = data[p + 17];
                    if (data[p + 16] != 8 || (ctype != 6 && ctype != 2) || data[p + 20] != 0) throw new NotSupportedException("PNG must be 8-bit RGB/RGBA, not interlaced: " + path);
                }
                else if (type == "IDAT") idat.Write(data, p + 8, len);
                else if (type == "IEND") break;
                p += 12 + len;
            }
            int bpp = ctype == 6 ? 4 : 3, stride = w * bpp;
            var raw = new MemoryStream();
            idat.Position = 0;
            using (var z = new ZLibStream(idat, CompressionMode.Decompress)) z.CopyTo(raw);
            var src = raw.ToArray();
            var cur = new byte[stride]; var prev = new byte[stride];
            var outp = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
            {
                int f = src[y * (stride + 1)];
                Array.Copy(src, y * (stride + 1) + 1, cur, 0, stride);
                for (int i = 0; i < stride; i++)
                {
                    int a = i >= bpp ? cur[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0;
                    int add = f switch
                    {
                        1 => a, 2 => b, 3 => (a + b) / 2,
                        4 => Paeth(a, b, c),
                        _ => 0,
                    };
                    cur[i] = (byte)(cur[i] + add);
                }
                for (int x = 0; x < w; x++)
                {
                    int o = (y * w + x) * 4;
                    outp[o] = cur[x * bpp]; outp[o + 1] = cur[x * bpp + 1]; outp[o + 2] = cur[x * bpp + 2];
                    outp[o + 3] = bpp == 4 ? cur[x * bpp + 3] : (byte)255;
                }
                var t = prev; prev = cur; cur = t;
            }
            width = w; height = h;
            return outp;
        }

        static int Paeth(int a, int b, int c)
        {
            int pp = a + b - c, pa = Math.Abs(pp - a), pb = Math.Abs(pp - b), pc = Math.Abs(pp - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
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
