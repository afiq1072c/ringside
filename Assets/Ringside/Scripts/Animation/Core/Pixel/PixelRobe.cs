using System;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The gold ring robe, laid over a painted wrestler of either size: shoulders to knees in one cloth with a red sash,
    /// a white edge and hem. Works from the atlas flags, so every upright pose can wear it; the outline is unchanged.
    /// </summary>
    public static class PixelRobe
    {
        const byte Head = PixelMotionLibrary.FlagHead, Leg = PixelMotionLibrary.FlagLeg, Knee = PixelMotionLibrary.FlagKneePad,
            Sleeve = PixelMotionLibrary.FlagSleeve, Shaft = PixelMotionLibrary.FlagShaft;
        // Palette indices of PixelWrestlerPainter.
        const byte Outline = 1, SkinShade = 3, Trunk = 5, TrunkShade = 6, Boot = 7, BootShade = 8;

        static readonly Rgba Cloth = Rgba.Hex(0xE0A82E), Fold = Rgba.Hex(0xA87420), Lit = Rgba.Hex(0xFFE08A),
            Edge = Rgba.Hex(0xF4F1EA), Sash = Rgba.Hex(0xC8303A);

        /// <summary><paramref name="idx"/> and <paramref name="flags"/> lie pixel for pixel on <paramref name="c"/>.</summary>
        public static void PutOn(PixelCanvas c, byte[] idx, byte[] flags, int detail)
        {
            if (idx == null || flags == null || flags.Length != idx.Length) return;
            int w = c.Width, h = c.Height, trim = detail > 1 ? 4 : 1;
            int knee = h, waist = h, bottom = 0;
            for (int i = 0; i < idx.Length; i++)
            {
                if (idx[i] == 0 || (flags[i] & Head) != 0) continue;
                int y = i / w;
                bottom = Math.Max(bottom, y);
                if ((flags[i] & Knee) != 0) knee = Math.Min(knee, y);
                if ((idx[i] == Trunk || idx[i] == TrunkShade) && (flags[i] & (Leg | Sleeve)) == 0) waist = Math.Min(waist, y);
            }
            int top = 0; while (top < h && !Any(idx, flags, w, top)) top++;
            // a singlet carries the trunks colour up to the chest: the sash still goes round the middle
            if (waist >= h || waist < top + (bottom - top) * 35 / 100) waist = top + (bottom - top) * 45 / 100;
            if (knee >= h) knee = top + (bottom - top) * 3 / 4;
            int hem = Math.Min(bottom, knee + trim);

            for (int y = top; y <= hem; y++)
            {
                // below the waist the cloth hangs across both legs
                int from = -1, to = -1;
                if (y >= waist)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        bool lower = idx[i] != 0 && (flags[i] & (Head | Sleeve)) == 0 && ((flags[i] & (Leg | Knee)) != 0 || idx[i] == Trunk || idx[i] == TrunkShade);
                        if (lower) { if (from < 0) from = x; to = x; }
                    }
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    bool across = from >= 0 && x > from && x < to;
                    bool arm = (flags[i] & Sleeve) != 0;
                    if ((flags[i] & Head) != 0 || arm && (flags[i] & Shaft) != 0) continue; // face and hands stay as they are
                    if (idx[i] == 0 && !across || idx[i] == Outline && !(across && !arm && y > waist + trim)) continue;
                    if (idx[i] == Boot || idx[i] == BootShade) continue;
                    bool fold = idx[i] == 0 || idx[i] == Outline || idx[i] == SkinShade || idx[i] == TrunkShade;
                    Rgba col = fold ? Fold : (x * 7 + y * 13) % (detail > 1 ? 41 : 19) == 0 ? Lit : Cloth;
                    if (!arm && y >= waist - trim && y < waist) col = fold ? Sash.Shade(0.7f) : Sash;
                    if (across && y > hem - trim) col = Edge;
                    else if (across && x >= to - 2 * trim && x < to - trim) col = Edge; // where the two sides meet
                    c.Pixels[i] = col;
                }
            }
        }

        static bool Any(byte[] idx, byte[] flags, int w, int y)
        {
            for (int x = 0; x < w; x++) if (idx[y * w + x] != 0 && (flags[y * w + x] & Head) == 0) return true;
            return false;
        }
    }
}
