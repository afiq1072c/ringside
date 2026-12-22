using System;
using System.Collections.Generic;

namespace Ringside.Sim
{
    /// <summary>A control's box on screen (y grows downwards).</summary>
    public readonly struct NavBox
    {
        public readonly float X, Y, W, H;
        public NavBox(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public float Cx => X + W / 2f;
        public float Cy => Y + H / 2f;
    }

    /// <summary>Which button a d-pad press moves to (controller navigation). Pure, so it can be tested.</summary>
    public static class SpatialNav
    {
        /// <summary>
        /// The box to move to from <paramref name="from"/> going (dx, dy), one of them -1 or 1 and the other 0.
        /// Prefers what is straight ahead and close; with nothing ahead it wraps to the far side.
        /// Returns <paramref name="from"/> when there is nowhere else to go.
        /// </summary>
        public static int Pick(IReadOnlyList<NavBox> boxes, int from, int dx, int dy)
        {
            if (boxes == null || from < 0 || from >= boxes.Count) return from;
            var a = boxes[from];
            int best = -1, wrap = -1;
            float bestScore = float.MaxValue, wrapScore = float.MaxValue;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (i == from) continue;
                var b = boxes[i];
                float along = (b.Cx - a.Cx) * dx + (b.Cy - a.Cy) * dy;
                // Sideways distance is the gap between the two boxes: anything overlapping the row or column counts as in line.
                float gap = dx != 0
                    ? Math.Max(0f, Math.Max(b.Y - (a.Y + a.H), a.Y - (b.Y + b.H)))
                    : Math.Max(0f, Math.Max(b.X - (a.X + a.W), a.X - (b.X + b.W)));
                float off = dx != 0 ? Math.Abs(b.Cy - a.Cy) : Math.Abs(b.Cx - a.Cx);
                if (along > 1f)
                {
                    float score = along + gap * 4f + off * 0.3f;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                else if (gap <= 0f && along < -1f)
                {
                    float score = along + off * 0.3f; // the farthest the other way, in line
                    if (score < wrapScore) { wrapScore = score; wrap = i; }
                }
            }
            return best >= 0 ? best : wrap >= 0 ? wrap : from;
        }
    }
}
