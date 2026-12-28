using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
    using X = PixelPosesExtra;

    /// <summary>Where the locked defender goes while the attacker shows a grapple sprite.</summary>
    public struct GrapplePair
    {
        /// <summary>Defender sprite (a paired frame drawn to fit the attacker's).</summary>
        public string Defender;
        /// <summary>Defender feet offset from the attacker's feet: px along the attacker's facing.</summary>
        public int Dx;
        /// <summary>Defender body raised above the floor (px; the shadow stays on the floor and is shared).</summary>
        public int Lift;
        /// <summary>True: defender faces the attacker (tie-up). False: same facing as the attacker (carried body).</summary>
        public bool FacesAttacker;
        /// <summary>Draw the defender in front of the attacker.</summary>
        public bool DefenderInFront;
        /// <summary>Carried off the floor (baked pairs draw the height in the frame): hide the defender's own shadow.</summary>
        public bool Carried;
    }

    /// <summary>
    /// Grapple lock: paired frames that pin the defender to anchor points on the attacker's sprite
    /// (hands at the collar for the tie-up, at the waist for the lift, overhead for the press, in front
    /// on the slam landing), so the two bodies move as one unit with no sliding or gap.
    /// </summary>
    public static class PixelGrapplePairs
    {
        static readonly Dictionary<string, GrapplePair> Pairs = new Dictionary<string, GrapplePair>(StringComparer.OrdinalIgnoreCase)
        {
            [PoseNames.GrappleStart] = new GrapplePair { Defender = PixelPoseMap.Tied, Dx = 17, FacesAttacker = true },
            [PoseNames.Lockup] = new GrapplePair { Defender = PoseNames.Lockup, Dx = Balance.PixelLockupDx, FacesAttacker = true },
            [PoseNames.LockupB] = new GrapplePair { Defender = PoseNames.Lockup, Dx = Balance.PixelLockupDx, FacesAttacker = true },
            [PoseNames.Lift] = new GrapplePair { Defender = PixelPoseMap.LiftedMid, Dx = 6, Lift = 12, DefenderInFront = true },
            [PoseNames.GrappleHold] = new GrapplePair { Defender = PixelPoseMap.Lifted, Dx = 1, Lift = Balance.PixelLiftHeightPx, DefenderInFront = true },
            [PoseNames.Slam] = new GrapplePair { Defender = PoseNames.Down, Dx = 16, DefenderInFront = true },

            // Extra move set (ExtraMoves). Attacker sprite -> the defender's paired frame.
            [X.WhipGrab] = new GrapplePair { Defender = X.WhipHeld, Dx = Balance.PixelWhipGrabDx, FacesAttacker = true },
            [X.SuplexHook] = new GrapplePair { Defender = X.SuplexHooked, Dx = 12, FacesAttacker = true, DefenderInFront = true },
            [X.SuplexLift] = new GrapplePair { Defender = X.SuplexedUp, Dx = 2, Lift = 32, FacesAttacker = true, DefenderInFront = true, Carried = true },
            [X.SuplexFall] = new GrapplePair { Defender = PoseNames.Down, Dx = -15, FacesAttacker = true },
            [X.GermanHold] = new GrapplePair { Defender = X.HeldFront, Dx = 6, DefenderInFront = true },
            [X.GermanLift] = new GrapplePair { Defender = X.SuplexedUp, Dx = 0, Lift = 22, Carried = true },
            [X.Bridge] = new GrapplePair { Defender = PoseNames.Down, Dx = -16 },
            [X.PbHook] = new GrapplePair { Defender = X.PbBent, Dx = 11, FacesAttacker = true, DefenderInFront = true },
            [X.PbLift] = new GrapplePair { Defender = X.OnShoulders, Dx = 1, Lift = 28, FacesAttacker = true, DefenderInFront = true, Carried = true },
            [X.PbSlam] = new GrapplePair { Defender = PoseNames.Down, Dx = 15, FacesAttacker = true, DefenderInFront = true },
            [X.PdHold] = new GrapplePair { Defender = X.Inverted, Dx = 6, Lift = 6, FacesAttacker = true, DefenderInFront = true, Carried = true },
            [X.PdSit] = new GrapplePair { Defender = X.Spiked, Dx = 5, FacesAttacker = true, DefenderInFront = true },
            [X.DdtFall] = new GrapplePair { Defender = X.Spiked, Dx = 8, FacesAttacker = true, DefenderInFront = true },
            [X.Spinebuster] = new GrapplePair { Defender = PoseNames.Down, Dx = 14, FacesAttacker = true, DefenderInFront = true },
            [X.Headlock] = new GrapplePair { Defender = X.SuplexHooked, Dx = 9, FacesAttacker = true, DefenderInFront = true },
            [X.HeadlockB] = new GrapplePair { Defender = X.SuplexHooked, Dx = 8, FacesAttacker = true, DefenderInFront = true },
            [X.Snapmare] = new GrapplePair { Defender = PoseNames.Thrown, Dx = 6, Lift = 10, DefenderInFront = true },
            [X.Headscissors] = new GrapplePair { Defender = PoseNames.Thrown, Dx = 8, Lift = 8, FacesAttacker = true },
            [X.Wristlock] = new GrapplePair { Defender = X.Wristlocked, Dx = 18, FacesAttacker = true },
            [X.ArmDrag] = new GrapplePair { Defender = PoseNames.Thrown, Dx = 10, Lift = 8, FacesAttacker = true, DefenderInFront = true },
            [X.HipToss] = new GrapplePair { Defender = PoseNames.Thrown, Dx = 4, Lift = 14, FacesAttacker = true, DefenderInFront = true, Carried = true },
            [X.BbdRise] = new GrapplePair { Defender = PoseNames.Thrown, Dx = 0, Lift = 22, FacesAttacker = true, DefenderInFront = true, Carried = true },
            [X.Armbar] = new GrapplePair { Defender = X.Armbarred, Dx = 22 },
            [X.ArmbarB] = new GrapplePair { Defender = X.ArmbarredB, Dx = 22 },
            [X.Crab] = new GrapplePair { Defender = X.Crabbed, Dx = -5, DefenderInFront = true },
            [X.CrabB] = new GrapplePair { Defender = X.CrabbedB, Dx = -5, DefenderInFront = true },
            [X.Sleeper] = new GrapplePair { Defender = X.Choked, Dx = 4, DefenderInFront = true },
            [X.Crossface] = new GrapplePair { Defender = X.ProneHeld, Dx = 2, FacesAttacker = true }, // head in his hands, not his feet
            [X.CrossfaceB] = new GrapplePair { Defender = X.ProneHeld, Dx = 2, FacesAttacker = true },
            [X.LegHold] = new GrapplePair { Defender = X.LegHeld, Dx = 20, FacesAttacker = true },
            [X.LegHoldB] = new GrapplePair { Defender = X.LegHeldB, Dx = 20, FacesAttacker = true },
            [X.Superplex] = new GrapplePair { Defender = X.SuplexedUp, Dx = 0, Lift = 26, FacesAttacker = true, Carried = true },
        };

        static PixelGrapplePairs()
        {
            // Each struggle frame pairs like its hold (same placement, the defender's matching frame).
            for (int i = 0; i < X.HoldBases.Length; i++)
                foreach (var suffix in X.HoldSuffixes)
                {
                    var p = Pairs[X.HoldBases[i]];
                    p.Defender = X.HoldDefenders[i] + suffix;
                    Pairs[X.HoldBases[i] + suffix] = p;
                }
        }

        public static bool TryGet(string attackerSprite, out GrapplePair pair)
        {
            var motion = PixelMotionLibrary.Active;
            if (motion != null && motion.Covers(attackerSprite)) return motion.TryGetPair(attackerSprite, out pair);
            if (attackerSprite != null && Pairs.TryGetValue(attackerSprite, out pair)) return true;
            pair = default;
            return false;
        }

        public static IEnumerable<string> AttackerSprites => Pairs.Keys;

        /// <summary>Defender feet x (px) and facing for an attacker at <paramref name="attackerX"/> facing <paramref name="attackerFacing"/>.</summary>
        public static void Place(GrapplePair p, float attackerX, int attackerFacing, out float defenderX, out int defenderFacing)
        {
            int f = attackerFacing >= 0 ? 1 : -1;
            defenderX = (float)Math.Round(attackerX) + p.Dx * f;
            defenderFacing = p.FacesAttacker ? -f : f;
        }

        /// <summary>The move contains a lockable grapple (the defender is carried, not just hit).</summary>
        public static bool IsGrappleMove(MoveSequence seq)
        {
            if (seq == null) return false;
            var motion = PixelMotionLibrary.Active;
            foreach (var k in seq.Keys)
            {
                string s = PixelPoseMap.SpriteFor(k.PoseName);
                if (Pairs.ContainsKey(s) || (motion != null && motion.HasPair(s))) return true;
            }
            return false;
        }
    }
}
