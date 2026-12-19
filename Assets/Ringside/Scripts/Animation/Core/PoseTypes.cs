using System;

namespace Ringside.Animation
{
    /// <summary>The 6 rig parts. Order is the array index in <see cref="Pose"/>.</summary>
    public enum PartId { Head = 0, Torso = 1, ArmL = 2, ArmR = 3, LegL = 4, LegR = 5 }

    /// <summary>
    /// Rig layout shared by the pose data and the Unity rig. Facing right (+x = forward), feet at y = 0.
    /// Each part's pose position is its JOINT (pivot): torso = pelvis, head = neck, arms = shoulders,
    /// legs = hips. Rotation in degrees, counter-clockwise; limbs hang down at 0, point forward at +90.
    /// ArmL/LegL are the BACK limbs (drawn behind the torso), ArmR/LegR the FRONT limbs.
    /// </summary>
    public static class RigLayout
    {
        public const int PartCount = 6;
        public static readonly string[] PartNames = { "head", "torso", "armL", "armR", "legL", "legR" };

        public const float TorsoWidth = 1.2f, TorsoHeight = 1.3f;
        public const float HeadWidth = 1.1f, HeadHeight = 1.05f;
        public const float ArmWidth = 0.36f, ArmLength = 1.05f, HandSize = 0.5f;
        public const float LegWidth = 0.44f, LegLength = 1.1f, BootWidth = 0.6f, BootHeight = 0.3f;

        public static int IndexOf(string partName)
        {
            for (int i = 0; i < PartNames.Length; i++)
                if (string.Equals(PartNames[i], partName, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }

    /// <summary>Local transform of one part: joint position, rotation (deg), scale.</summary>
    [Serializable]
    public struct PartPose : IEquatable<PartPose>
    {
        public float X, Y, Rot, SX, SY;

        public PartPose(float x, float y, float rot, float sx = 1f, float sy = 1f) { X = x; Y = y; Rot = rot; SX = sx; SY = sy; }

        public static readonly PartPose Identity = new PartPose(0, 0, 0, 1, 1);

        public static PartPose Lerp(PartPose a, PartPose b, float t) => new PartPose(
            a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Rot + (b.Rot - a.Rot) * t,
            a.SX + (b.SX - a.SX) * t, a.SY + (b.SY - a.SY) * t);

        public bool Approximately(PartPose o, float eps = 1e-4f) =>
            Math.Abs(X - o.X) < eps && Math.Abs(Y - o.Y) < eps && Math.Abs(Rot - o.Rot) < eps &&
            Math.Abs(SX - o.SX) < eps && Math.Abs(SY - o.SY) < eps;

        public bool Equals(PartPose o) => X == o.X && Y == o.Y && Rot == o.Rot && SX == o.SX && SY == o.SY;
        public override bool Equals(object obj) => obj is PartPose p && Equals(p);
        public override int GetHashCode() => (X, Y, Rot, SX, SY).GetHashCode();
        public override string ToString() => $"({X:0.##},{Y:0.##}) r{Rot:0.#} s({SX:0.##},{SY:0.##})";
    }

    /// <summary>A full-body pose: one <see cref="PartPose"/> per rig part.</summary>
    [Serializable]
    public sealed class Pose
    {
        public string Name;
        public readonly PartPose[] Parts = new PartPose[RigLayout.PartCount];

        public Pose(string name = "") { Name = name; for (int i = 0; i < Parts.Length; i++) Parts[i] = PartPose.Identity; }

        public PartPose this[PartId id] { get => Parts[(int)id]; set => Parts[(int)id] = value; }

        public Pose Clone(string name = null)
        {
            var p = new Pose(name ?? Name);
            Array.Copy(Parts, p.Parts, Parts.Length);
            return p;
        }

        public void CopyFrom(Pose other) { Array.Copy(other.Parts, Parts, Parts.Length); }

        /// <summary>Writes lerp(a, b, t) into this pose (no allocation).</summary>
        public void SetLerp(Pose a, Pose b, float t)
        {
            for (int i = 0; i < Parts.Length; i++) Parts[i] = PartPose.Lerp(a.Parts[i], b.Parts[i], t);
        }

        public bool Approximately(Pose o, float eps = 1e-4f)
        {
            for (int i = 0; i < Parts.Length; i++) if (!Parts[i].Approximately(o.Parts[i], eps)) return false;
            return true;
        }
    }

    public enum EaseType { Linear, EaseIn, EaseOut, EaseInOut, BackOut, Snap }

    /// <summary>Easing curves on t in [0,1]; every curve maps 0 to 0 and 1 to 1 exactly.</summary>
    public static class Easing
    {
        const float BackOvershoot = 1.70158f;

        public static float Apply(EaseType type, float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            switch (type)
            {
                case EaseType.EaseIn: return t * t * t;
                case EaseType.EaseOut: { float u = 1f - t; return 1f - u * u * u; }
                case EaseType.EaseInOut: return t < 0.5f ? 4f * t * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f;
                case EaseType.BackOut:
                {
                    float c3 = BackOvershoot + 1f, u = t - 1f;
                    return 1f + c3 * u * u * u + BackOvershoot * u * u;
                }
                case EaseType.Snap: return 1f;
                default: return t;
            }
        }

        public static EaseType Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return EaseType.Linear;
            switch (s.Trim().ToLowerInvariant().Replace("-", "").Replace("_", ""))
            {
                case "easein": case "in": return EaseType.EaseIn;
                case "easeout": case "out": return EaseType.EaseOut;
                case "easeinout": case "inout": return EaseType.EaseInOut;
                case "backout": case "back": case "overshoot": return EaseType.BackOut;
                case "snap": case "step": return EaseType.Snap;
                default: return EaseType.Linear;
            }
        }
    }
}
