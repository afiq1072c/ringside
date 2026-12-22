using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    /// <summary>
    /// The match wrestlers drawn large for cutscenes: the same 3D model, gear colours, head styles and body types,
    /// about 170 px tall standing, facing right (flip for left). Draw 1:1 on the 480x270 cutscene canvas with the
    /// canvas's OriginX/OriginY on the feet; no scaling. Every pose name a scene may ask for resolves to a drawn
    /// frame (idle when nothing closer exists).
    /// </summary>
    public static class PixelLargePainter
    {
        /// <summary>The large frames (pixel_large.json), set by the Unity loader; null = use the small sprites.</summary>
        public static PixelMotionLibrary Library { get; set; }

        public static bool Ready => Library != null;

        /// <summary>Where a standing wrestler's feet go on the large backdrops.</summary>
        public const int FeetY = 248;

        /// <summary>
        /// The pose for one look, or null when the large frames are not loaded. <paramref name="heldFrames"/> (at 60
        /// per second) drives the walk cycle, breathing and the get-up.
        /// </summary>
        public static PixelCanvas Paint(PixelLook look, string poseName, long heldFrames = 0)
        {
            var lib = Library;
            if (lib == null) return null;
            look = look ?? new PixelLook();
            if (look.Referee) look = RefereeLook(look);
            return lib.Paint(look, Resolve(look, poseName, heldFrames));
        }

        /// <summary>The frame name shown for a pose name.</summary>
        public static string Resolve(PixelLook look, string poseName, long heldFrames = 0)
        {
            var lib = Library;
            string n = (poseName ?? "").Trim().ToLowerInvariant();
            string view = "";
            if (n.EndsWith(".down", StringComparison.Ordinal)) { view = ".down"; n = n.Substring(0, n.Length - 5); }
            else if (n.EndsWith(".up", StringComparison.Ordinal)) { view = ".up"; n = n.Substring(0, n.Length - 3); }
            bool referee = look != null && look.Referee;
            long t = Math.Max(0, heldFrames);

            if (n == "walk" || n == "run")
                n = "walk-" + "abcd"[(int)(t / (n == "run" ? 5 : 10) % 4)];
            else if (n.StartsWith("ref-", StringComparison.Ordinal))
                n = n == "ref-kneel" || n.StartsWith("ref-count", StringComparison.Ordinal) ? "ref-kneel"
                    : n == "ref-watch" || n == "ref-crouch" ? "ref-watch" : "ref-idle";
            else if (referee && (n == "" || n == "idle" || n == "idle-b")) n = "ref-idle";
            else if (n == "kneel") n = referee ? "ref-kneel" : "act-kneel";
            else
                switch (n)
                {
                    case "": case "idle": n = t / 30 % 2 == 1 && view.Length == 0 ? "idle-b" : "idle"; break;
                    case "punch": case "chop": n = "strike"; break;
                    case "hurt": case "sell": case "hit-react-b": n = "hit-react"; break;
                    case "stagger-b": n = "stagger"; break;
                    case "lying": case "prone": case "cover-down": case "cover": n = "down"; break;
                    case "pose": n = "flex"; break;
                    case "point": n = "act-point"; break;
                    case "lockup-b": case "tie-up": case "collar-and-elbow": case "grapple-start": n = "lockup"; break;
                    case "celebrate_b": n = "celebrate-b"; break;
                }

            if (lib != null)
            {
                if (n == "get-up" && t >= 10) n = "get-up~1";
                if (n == "down" && t >= 4) n = "down~1";
                if (view.Length > 0 && lib.Covers(n + view)) return n + view;
                if (!lib.Covers(n)) n = referee ? "ref-idle" : "idle";
                if (view.Length > 0 && (n == "idle" || n == "idle-b") && lib.Covers("idle" + view)) return "idle" + view;
            }
            return n;
        }

        /// <summary>The referee on the slim body, in trousers and a striped shirt.</summary>
        static PixelLook RefereeLook(PixelLook r) => new PixelLook
        {
            Skin = r.Skin, Trunks = r.Trunks, Boots = r.Boots, Hair = r.Hair, Head = r.Head, Archetype = r.Archetype,
            Referee = true, Body = PixelBody.Light, Tights = true, Singlet = true,
        };
    }
}
