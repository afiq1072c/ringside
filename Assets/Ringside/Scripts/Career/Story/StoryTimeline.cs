using System;

namespace Ringside.Career
{
    /// <summary>What is on screen at one moment of a chapter.</summary>
    public struct StoryMoment
    {
        /// <summary>The shot, and the seconds since it started.</summary>
        public int Shot; public float Local;
        /// <summary>How much of the shot covers the one before it (1 = only this shot).</summary>
        public float Mix;
        /// <summary>The shot still showing underneath, or -1, and its own time.</summary>
        public int Under; public float UnderLocal;
        /// <summary>Black over everything (0 to 1).</summary>
        public float Dark;
    }

    /// <summary>
    /// How a chapter runs: cuts, dissolves, fades through black, the slow camera and the captions. Pure, so the game's
    /// player (UI/StoryPlayer) and the preview film (Tools/PixelPreview) show exactly the same thing.
    /// </summary>
    public static class StoryTimeline
    {
        /// <summary>The picture is a wide strip (about 2.35:1): this share of a 16:9 screen's height. Words sit in the bar below it.</summary>
        public const float PictureShare = 0.76f;
        /// <summary>The bar above it; the rest is the bar below, tall enough for the speaker and two lines.</summary>
        public const float TopShare = 0.055f;
        public const float LineFade = 0.35f;

        static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        static float Smooth(float x) { x = Clamp01(x); return x * x * (3f - 2f * x); }

        public static float StartOf(StorySequence q, int shot)
        { float s = 0f; for (int i = 0; i < shot && i < q.Shots.Count; i++) s += q.Shots[i].Seconds; return s; }

        public static StoryMoment Sample(StorySequence q, float t)
        {
            int i = 0; float start = 0f;
            while (i < q.Shots.Count - 1 && t >= start + q.Shots[i].Seconds) start += q.Shots[i++].Seconds;
            var shot = q.Shots[i];
            var m = new StoryMoment { Shot = i, Local = Math.Max(0f, t - start), Mix = 1f, Under = -1 };
            float k = shot.FadeIn <= 0f || shot.Cut == StoryCut.Cut ? 1f : m.Local / shot.FadeIn;
            if (k >= 1f) return m;
            float before = i > 0 ? q.Shots[i - 1].Seconds + m.Local : 0f;
            if (shot.Cut == StoryCut.Dissolve && i > 0) { m.Mix = Smooth(k); m.Under = i - 1; m.UnderLocal = before; }
            else if (i == 0) m.Dark = 1f - Smooth(k);
            else if (k < 0.45f) { m.Mix = 0f; m.Under = i - 1; m.UnderLocal = before; m.Dark = Smooth(k / 0.4f); }
            else m.Dark = 1f - Smooth((k - 0.45f) / 0.55f);
            return m;
        }

        /// <summary>How far along its move the camera is, 0 to 1: never quite stops, never jerks.</summary>
        public static float Travel(StoryShot s, float local)
        {
            float over = s.Move > 0f ? s.Move : s.Seconds, p = over <= 0f ? 1f : Clamp01(local / over);
            return (p + Smooth(p)) * 0.5f;
        }

        /// <summary>The part of the 16:9 picture the camera shows: centre and size, 0 to 1 (v runs down), kept inside.</summary>
        public static void Camera(StoryShot s, float local, bool still, out float u, out float v, out float w, out float h)
        {
            float p = still ? 0.5f : Travel(s, local);
            float z = Math.Max(1f, s.Zoom0 + (s.Zoom1 - s.Zoom0) * p);
            u = s.U0 + (s.U1 - s.U0) * p; v = s.V0 + (s.V1 - s.V0) * p;
            w = 1f / z; h = PictureShare / z;
            u = Math.Min(1f - w / 2f, Math.Max(w / 2f, u)); v = Math.Min(1f - h / 2f, Math.Max(h / 2f, v));
        }

        /// <summary>The line being said, or null, and how visible it is.</summary>
        public static StoryLine LineAt(StoryShot s, float local, out float alpha)
        {
            foreach (var l in s.Lines)
                if (local >= l.At && local < l.At + l.Hold + LineFade)
                { alpha = Math.Min(Clamp01((local - l.At) / LineFade), Clamp01((l.At + l.Hold + LineFade - local) / LineFade)); return l; }
            alpha = 0f; return null;
        }

        /// <summary>The small title of a shot fades in and out over its first seconds; a chapter's name sits on its card.</summary>
        public static float CaptionAlpha(StoryShot s, float local)
        {
            if (string.IsNullOrEmpty(s.Caption)) return 0f;
            return s.Scene == StoryScript.CardScene
                ? Math.Min(Clamp01((local - 0.3f) / 0.6f), Clamp01((s.Seconds - 0.2f - local) / 0.6f))
                : Math.Min(Clamp01((local - 0.8f) / 0.8f), Clamp01((4.4f - local) / 0.8f));
        }

        /// <summary>Where "next" goes: the next line of this shot, else the next shot, else the end.</summary>
        public static float NextBeat(StorySequence q, float t)
        {
            var m = Sample(q, t); float start = StartOf(q, m.Shot);
            foreach (var l in q.Shots[m.Shot].Lines) if (l.At > m.Local + 0.05f) return start + l.At;
            return start + q.Shots[m.Shot].Seconds;
        }
    }
}
