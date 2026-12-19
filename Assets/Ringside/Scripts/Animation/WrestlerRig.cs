using System.Collections.Generic;
using Ringside.Data;
using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>
    /// 6-part cartoon rig built from colored rects: thick dark outline (a larger dark rect behind each
    /// piece), big head and hands, 2-tone flat shading (darker lower half). Each part is a JOINT
    /// transform (pelvis, neck, shoulders, hips) so pose rotations pivot correctly; the art hangs off it.
    /// Facing right at scale.x = +1. Only <see cref="PoseAnimator"/> moves the joints.
    /// </summary>
    public sealed class WrestlerRig : MonoBehaviour
    {
        const float Outline = 0.09f;
        const float ShadeFactor = 0.74f;
        const int OrdersPerLayer = 6;
        static readonly Color OutlineColor = new Color(0.07f, 0.05f, 0.10f);
        // Back-to-front draw layers.
        static readonly PartId[] DrawOrder = { PartId.ArmL, PartId.LegL, PartId.Torso, PartId.LegR, PartId.Head, PartId.ArmR };

        readonly Transform[] _joints = new Transform[RigLayout.PartCount];
        readonly List<(SpriteRenderer sr, int offset)> _renderers = new List<(SpriteRenderer, int)>();
        int _sortingBase;

        /// <summary>
        /// Optional art provider (the procedural cartoon art registers itself here). Called after the six joints
        /// exist; it parents its renderers under the joints via <see cref="AddPartRenderer"/>. Returning false
        /// (or throwing) falls back to the placeholder rects below.
        /// </summary>
        public static System.Func<WrestlerRig, WrestlerLook, bool> ArtProvider;

        public WrestlerLook Look { get; private set; }
        /// <summary>True when the art came from <see cref="ArtProvider"/> instead of placeholder rects.</summary>
        public bool UsesProvidedArt { get; private set; }
        public Transform Joint(PartId id) => _joints[(int)id];
        public int SortingBase => _sortingBase;

        public static WrestlerRig Build(Transform parent, string name, WrestlerLook look, int sortingBase)
        {
            var go = new GameObject("Rig " + name);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<WrestlerRig>();
            rig.Construct(look ?? new WrestlerLook(), sortingBase);
            return rig;
        }

        void Construct(WrestlerLook look, int sortingBase)
        {
            Look = look;
            _sortingBase = sortingBase;
            for (int i = 0; i < RigLayout.PartCount; i++)
            {
                var j = new GameObject(RigLayout.PartNames[i]).transform;
                j.SetParent(transform, false);
                _joints[i] = j;
            }

            if (ArtProvider != null)
            {
                bool ok = false;
                try { ok = ArtProvider(this, look); }
                catch (System.Exception e) { Debug.LogException(e); }
                if (ok) { UsesProvidedArt = true; return; }
                ClearRenderers();
            }

            // SPRITE SWAP POINT: replace each Box(...) group below with one SpriteRenderer per part
            // (pivot at the joint) using WrestlerData.PartSprites; ApplyPose stays unchanged.
            // Torso (pelvis pivot, extends up)
            Box(PartId.Torso, "torso", new Vector2(0, RigLayout.TorsoHeight / 2f), new Vector2(RigLayout.TorsoWidth, RigLayout.TorsoHeight), look.Skin, 0);
            Detail(PartId.Torso, "trunks", new Vector2(0, 0.22f), new Vector2(RigLayout.TorsoWidth + 0.02f, 0.46f), look.Primary, 3);
            Detail(PartId.Torso, "belt", new Vector2(0, 0.47f), new Vector2(RigLayout.TorsoWidth + 0.02f, 0.08f), look.Secondary, 4);

            // Head (neck pivot, extends up): big cartoon head
            var hc = new Vector2(0.06f, RigLayout.HeadHeight / 2f + 0.02f);
            Box(PartId.Head, "head", hc, new Vector2(RigLayout.HeadWidth, RigLayout.HeadHeight), look.Skin, 0);
            HeadDetails(look, hc);

            // Arms (shoulder pivot, hang down) with big hands
            foreach (var arm in new[] { PartId.ArmL, PartId.ArmR })
            {
                Box(arm, "arm", new Vector2(0, -RigLayout.ArmLength / 2f), new Vector2(RigLayout.ArmWidth, RigLayout.ArmLength), look.Skin, 0);
                Box(arm, "hand", new Vector2(0, -RigLayout.ArmLength), new Vector2(RigLayout.HandSize, RigLayout.HandSize), look.Secondary, 3);
            }
            // Legs (hip pivot, hang down) with boots pointing forward
            foreach (var leg in new[] { PartId.LegL, PartId.LegR })
            {
                Box(leg, "leg", new Vector2(0, -RigLayout.LegLength / 2f), new Vector2(RigLayout.LegWidth, RigLayout.LegLength), look.Primary, 0);
                Box(leg, "boot", new Vector2(0.1f, -RigLayout.LegLength + 0.08f), new Vector2(RigLayout.BootWidth, RigLayout.BootHeight), look.Secondary, 3);
            }
        }

        void HeadDetails(WrestlerLook look, Vector2 hc)
        {
            float top = hc.y + RigLayout.HeadHeight / 2f;
            switch (look.Head)
            {
                case HeadVariant.ShortHair:
                case HeadVariant.Pompadour:
                    Detail(PartId.Head, "hair", new Vector2(hc.x - 0.04f, top - 0.12f), new Vector2(RigLayout.HeadWidth + 0.06f, 0.28f), look.Hair, 3);
                    break;
                case HeadVariant.Mohawk:
                    Detail(PartId.Head, "mohawk", new Vector2(hc.x - 0.05f, top + 0.12f), new Vector2(0.24f, 0.36f), look.Hair, 3);
                    break;
                case HeadVariant.LongHair:
                    Detail(PartId.Head, "hair", new Vector2(hc.x - 0.04f, top - 0.12f), new Vector2(RigLayout.HeadWidth + 0.06f, 0.28f), look.Hair, 3);
                    Detail(PartId.Head, "hairBack", new Vector2(hc.x - 0.48f, hc.y - 0.15f), new Vector2(0.3f, 0.95f), look.Hair, 3);
                    break;
                case HeadVariant.Mask:
                    Detail(PartId.Head, "mask", hc + new Vector2(0, 0.05f), new Vector2(RigLayout.HeadWidth - 0.04f, RigLayout.HeadHeight * 0.8f), look.Secondary, 3);
                    Detail(PartId.Head, "eyeHole", new Vector2(hc.x + 0.3f, hc.y + 0.12f), new Vector2(0.26f, 0.3f), Color.white, 4);
                    break;
            }
            Detail(PartId.Head, "eye", new Vector2(hc.x + 0.32f, hc.y + 0.12f), new Vector2(0.11f, 0.2f), OutlineColor, 5);
            Detail(PartId.Head, "brow", new Vector2(hc.x + 0.28f, hc.y + 0.3f), new Vector2(0.3f, 0.07f), OutlineColor, 5);
        }

        int Layer(PartId id) => System.Array.IndexOf(DrawOrder, id) * OrdersPerLayer;

        /// <summary>Outline + flat fill + darker lower half (2-tone cel shading).</summary>
        void Box(PartId part, string name, Vector2 center, Vector2 size, Color color, int k)
        {
            var j = _joints[(int)part];
            int baseOrder = Layer(part) + k;
            Add(PrimitiveSprites.Make(j, name + "_outline", center, size + new Vector2(Outline * 2f, Outline * 2f), OutlineColor, 0), baseOrder);
            Add(PrimitiveSprites.Make(j, name, center, size, color, 0), baseOrder + 1);
            Add(PrimitiveSprites.Make(j, name + "_shade", center - new Vector2(0, size.y / 4f), new Vector2(size.x, size.y / 2f), PrimitiveSprites.Darken(color, ShadeFactor), 0), baseOrder + 2);
        }

        void Detail(PartId part, string name, Vector2 center, Vector2 size, Color color, int k)
        {
            Add(PrimitiveSprites.Make(_joints[(int)part], name, center, size, color, 0), Layer(part) + k);
        }

        /// <summary>Register an art renderer on a part (sub-order k within the part's draw layer, 0..OrdersPerLayer-1).</summary>
        public void AddPartRenderer(PartId part, SpriteRenderer sr, int k = 0) =>
            Add(sr, Layer(part) + Mathf.Clamp(k, 0, OrdersPerLayer - 1));

        void ClearRenderers()
        {
            foreach (var (sr, _) in _renderers)
                if (sr != null)
                {
                    if (Application.isPlaying) Destroy(sr.gameObject);
                    else DestroyImmediate(sr.gameObject);
                }
            _renderers.Clear();
        }

        void Add(SpriteRenderer sr, int offset)
        {
            _renderers.Add((sr, offset));
            sr.sortingOrder = _sortingBase + offset;
        }

        /// <summary>Move the whole rig in the draw order (e.g. apron partner behind the ropes, legal wrestler in front).</summary>
        public void SetSortingBase(int sortingBase)
        {
            _sortingBase = sortingBase;
            foreach (var (sr, offset) in _renderers) if (sr != null) sr.sortingOrder = sortingBase + offset;
        }

        /// <summary>Writes a pose into the joint transforms.</summary>
        public void ApplyPose(Pose pose)
        {
            for (int i = 0; i < RigLayout.PartCount; i++)
            {
                var p = pose.Parts[i];
                var j = _joints[i];
                j.localPosition = new Vector3(p.X, p.Y, 0f);
                j.localRotation = Quaternion.Euler(0f, 0f, p.Rot);
                j.localScale = new Vector3(p.SX, p.SY, 1f);
            }
        }
    }
}
