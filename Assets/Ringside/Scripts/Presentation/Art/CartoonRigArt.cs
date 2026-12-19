using System;
using Ringside.Animation;
using Ringside.Data;
using UnityEngine;

namespace Ringside.Presentation.Art
{
    /// <summary>
    /// Plugs the procedural cartoon sprites into <see cref="WrestlerRig"/>: one sprite per part, pivoted at the
    /// joint, so <see cref="PoseAnimator"/> drives them unchanged. Adds a <see cref="CartoonFace"/> for expressions.
    /// Registered as <see cref="WrestlerRig.ArtProvider"/>; if anything fails the rig falls back to its rects.
    /// SPRITE SWAP POINT: drawn part sprites (WrestlerData.PartSprites) would be assigned here instead.
    /// </summary>
    public static class CartoonRigArt
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Register() => WrestlerRig.ArtProvider = TryBuild;

        public static bool TryBuild(WrestlerRig rig, WrestlerLook look)
        {
            if (!SpriteFactory.Enabled || rig == null) return false;
            var spec = SpriteFactory.Spec(look);
            var head = SpriteFactory.Head(spec, Expression.Neutral);
            var torso = SpriteFactory.Torso(spec);
            var armFar = SpriteFactory.Arm(spec, true);
            var armNear = SpriteFactory.Arm(spec, false);
            var legFar = SpriteFactory.Leg(spec, true);
            var legNear = SpriteFactory.Leg(spec, false);
            if (head == null || torso == null || armFar == null || armNear == null || legFar == null || legNear == null) return false;

            var headSr = Part(rig, PartId.Head, "headArt", head);
            Part(rig, PartId.Torso, "torsoArt", torso);
            Part(rig, PartId.ArmL, "armArt", armFar);
            Part(rig, PartId.ArmR, "armArt", armNear);
            Part(rig, PartId.LegL, "legArt", legFar);
            Part(rig, PartId.LegR, "legArt", legNear);

            // Pre-paint the other expressions now so the first hit never hitches.
            foreach (Expression e in Enum.GetValues(typeof(Expression))) SpriteFactory.Head(spec, e);
            var face = rig.gameObject.AddComponent<CartoonFace>();
            face.Init(spec, headSr);
            return true;
        }

        static SpriteRenderer Part(WrestlerRig rig, PartId id, string name, Sprite sprite)
        {
            var sr = SpriteFactory.Renderer(rig.Joint(id), name, sprite, Color.white, 0);
            rig.AddPartRenderer(id, sr, 0);
            return sr;
        }

        /// <summary>The face controller on a rig (null when the rig uses placeholder rects).</summary>
        public static CartoonFace Face(WrestlerRig rig) => rig != null ? rig.GetComponent<CartoonFace>() : null;
    }
}
