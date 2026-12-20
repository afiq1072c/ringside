using System;

namespace Ringside.Animation
{
    /// <summary>
    /// Classic (box rig) poses for the sell and floor poses the pixel set added (seated, kneel, all-fours, doubled over, the corner
    /// slump...). The JSON pose libraries only define the required poses; every other name used to fall back to idle, so a man
    /// hit by a corner splash stayed standing in the box view. These are simple stand-ins built from the library's own idle (so
    /// each archetype keeps its proportions): one explicit shape per floor pose, plus aliases onto poses the libraries do have.
    /// </summary>
    public static class BoxPoses
    {
        /// <summary>Names that borrow an existing pose of the library.</summary>
        static string AliasOf(string name)
        {
            switch (name)
            {
                case "prone": case "roll": return PoseNames.Down;
                case "hurt-head": case "hurt-back": case "corner-hit": case "sell-head": case "sell-back": return PoseNames.HitReact;
                case "corner-slump": case "perch-seated": return "seated";
                case "hit-react-b": return PoseNames.HitReact;
                case "stagger-b": return PoseNames.Stagger;
                default: return null;
            }
        }

        /// <summary>The box pose for <paramref name="name"/> when the library has none of its own (false = nothing special: idle).</summary>
        public static bool TryBuild(string name, PoseLibrary lib, Pose idle, out Pose pose)
        {
            pose = null;
            if (name == null || idle == null) return false;
            string n = name.ToLowerInvariant();
            string alias = AliasOf(n);
            if (alias != null)
            {
                if (lib.Has(alias)) { pose = lib.Get(alias).Clone(n); return true; }
                return TryBuild(alias, lib, idle, out pose);
            }
            pose = new Pose(n);
            // Part order: head, torso, armL (back arm), armR (front arm), legL (back leg), legR (front leg); [x, y, rot]. Idle's scales kept.
            switch (n)
            {
                case "seated":     // on the mat, legs out front, propped on the back hand
                    Set(pose, idle, 0.05f, 1.62f, 6f, 0f, 0.32f, 6f, -0.20f, 1.40f, -38f, 0.40f, 1.30f, 48f, -0.05f, 0.30f, 80f, 0.10f, 0.22f, 86f);
                    return true;
                case "kneel":      // upright on the knees, one foot planted
                    Set(pose, idle, 0.12f, 1.92f, -5f, 0.05f, 0.62f, -5f, -0.10f, 1.75f, 8f, 0.30f, 1.70f, 38f, -0.05f, 0.36f, -85f, 0.12f, 0.56f, 58f);
                    return true;
                case "all-fours":  // hands and knees, head hanging
                    Set(pose, idle, 0.70f, 1.28f, -55f, -0.60f, 0.85f, -75f, 0.52f, 1.15f, 4f, 0.80f, 1.15f, -4f, -0.62f, 0.80f, -50f, -0.55f, 0.80f, -44f);
                    return true;
                case "hurt-gut":   // doubled over, clutching the stomach
                    Set(pose, idle, 0.85f, 2.00f, -52f, 0.00f, 1.00f, -38f, 0.62f, 1.85f, 22f, 0.92f, 1.78f, 42f, -0.28f, 1.02f, -14f, 0.24f, 0.98f, 14f);
                    return true;
            }
            pose = null;
            return false;
        }

        static void Set(Pose pose, Pose idle, params float[] v)
        {
            for (int i = 0; i < RigLayout.PartCount; i++)
            {
                var s = idle.Parts[i];
                pose.Parts[i] = new PartPose(v[i * 3], v[i * 3 + 1], v[i * 3 + 2], s.SX, s.SY);
            }
        }
    }
}
