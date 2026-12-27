using System;

namespace Ringside.Walk
{
    /// <summary>What the acted moment looks like at one instant, measured from where the player stood.</summary>
    internal struct WalkActFrame
    {
        public string Pose, PartnerPose;
        /// <summary>Sideways from the player's spot, and which way the player faces (1 right, -1 left).</summary>
        public int Dx, Face;
        /// <summary>Ground run so far, for the run cycle.</summary>
        public int Run;
        public bool Barbell;
        /// <summary>How far the partner has stepped in from where they stand (0..1).</summary>
        public float PartnerIn;
    }

    /// <summary>A short acted training moment; it starts and ends where the player stands.</summary>
    public sealed class WalkAct
    {
        public WalkSpotKind Kind;
        public float Start;
        public float Length;

        /// <summary>How far the rope run goes and how far apart sparring partners stand.</summary>
        internal const int RopeRun = 130, SparGap = 76;

        public static WalkAct Begin(WalkSpotKind kind, float now) => new WalkAct { Kind = kind, Start = now, Length = 2.2f };

        public bool Done(float now) => now - Start >= Length;

        /// <param name="face">The way the player faced when it began.</param>
        /// <param name="room">Floor left to the right of the player, for the rope run.</param>
        internal WalkActFrame At(float now, int face, int room)
        {
            float u = Math.Max(0f, Math.Min(1f, (now - Start) / Length)) * 2.2f; // the timings below are for 2.2 s
            var f = new WalkActFrame { Pose = "idle", Face = face };
            switch (Kind)
            {
                case WalkSpotKind.Weights:
                {
                    // Three reps: hips, chest, overhead, chest.
                    float rep = u % 0.72f;
                    f.Barbell = true;
                    f.Pose = rep < 0.24f ? "idle" : rep < 0.34f ? "ready" : rep < 0.62f ? "hands-up" : "ready";
                    break;
                }
                case WalkSpotKind.Ropes:
                {
                    int far = Math.Max(0, Math.Min(RopeRun, room));
                    if (u < 0.8f) { f.Pose = "run"; f.Face = 1; f.Dx = (int)Math.Round(far * u / 0.8f); f.Run = f.Dx; }
                    else if (u < 1.2f)
                    {
                        // Turned, back into the ropes: they give a little and throw the runner out again.
                        f.Pose = "rebound"; f.Face = -1;
                        f.Dx = far + (int)Math.Round(14 * Math.Sin((u - 0.8f) / 0.4f * Math.PI));
                    }
                    else if (u < 2.05f) { f.Pose = "run"; f.Face = -1; f.Dx = (int)Math.Round(far * (2.05f - u) / 0.85f); f.Run = far - f.Dx; }
                    break;
                }
                case WalkSpotKind.Sparring:
                {
                    f.PartnerIn = Math.Max(0f, Math.Min(1f, Math.Min(u / 0.25f, (2.2f - u) / 0.25f)));
                    string me, them;
                    if (u < 0.25f) { me = "idle"; them = "idle"; }
                    else if (u < 0.85f) { me = them = "lockup"; }
                    else if (u < 1.1f) { me = "windup"; them = "ready"; }
                    else if (u < 1.35f) { me = "strike"; them = "hit-react"; }
                    else if (u < 1.55f) { me = them = "ready"; }
                    else if (u < 1.8f) { me = "hit-react"; them = "strike"; }
                    else if (u < 1.95f) { me = them = "ready"; }
                    else { me = them = "idle"; }
                    f.Pose = me; f.PartnerPose = them;
                    break;
                }
                case WalkSpotKind.Bench:
                    if (u >= 0.15f && u < 2.05f) f.Pose = "act-sit";
                    break;
            }
            return f;
        }
    }
}
