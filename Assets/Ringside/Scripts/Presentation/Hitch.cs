using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Ringside.Presentation
{
    /// <summary>
    /// Names the heavy work of the last frames, so that a timing run can say what a slow frame was busy with. Costs next to
    /// nothing: a clock around things that happen a few times a minute.
    /// </summary>
    public static class Hitch
    {
        const float WorthNoting = 5f;
        static readonly List<(int frame, string what)> _did = new List<(int, string)>();

        public readonly struct Watch : IDisposable
        {
            readonly string _what;
            readonly long _from;
            internal Watch(string what) { _what = what; _from = Stopwatch.GetTimestamp(); }

            public void Dispose()
            {
                float ms = (Stopwatch.GetTimestamp() - _from) * 1000f / Stopwatch.Frequency;
                if (ms < WorthNoting) return;
                if (_did.Count > 32) _did.RemoveRange(0, 16);
                _did.Add((UnityEngine.Time.frameCount, _what + " " + ms.ToString("0") + " ms"));
            }
        }

        public static Watch Time(string what) => new Watch(what);

        /// <summary>What the frame before this one did (its length is what deltaTime tells now).</summary>
        public static string LastFrame()
        {
            string s = "";
            foreach (var (frame, what) in _did) if (frame == UnityEngine.Time.frameCount - 1) s += (s.Length > 0 ? ", " : "") + what;
            return s.Length > 0 ? s : "nothing known";
        }
    }
}
