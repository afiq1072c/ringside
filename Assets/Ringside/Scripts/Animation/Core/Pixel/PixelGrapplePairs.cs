using System;
using System.Collections.Generic;

namespace Ringside.Animation.Pixel
{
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
        };

        public static bool TryGet(string attackerSprite, out GrapplePair pair)
        {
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
            foreach (var k in seq.Keys) if (Pairs.ContainsKey(PixelPoseMap.SpriteFor(k.PoseName))) return true;
            return false;
        }
    }
}
