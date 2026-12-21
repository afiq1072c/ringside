using Ringside.Data;
using Ringside.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Chunky portrait of a WrestlerLook built from boxes (big head, big hands). It shows the gear cut (trunks, tights,
    /// singlet, bodysuit), the body type (light, standard, heavy; Auto follows the archetype) and the colours.
    /// SPRITE SWAP POINT.
    /// </summary>
    public static class LookPreview
    {
        public static VisualElement Build(WrestlerLook look, float scale = 1f, Archetype? archetype = null)
        {
            var root = new VisualElement();
            root.style.width = 170 * scale; root.style.height = 230 * scale;
            root.style.flexShrink = 0;

            // Body type: width multiplier around the centre line (x = 85).
            var kind = look.Body;
            if (kind == BodyKind.Auto)
                kind = archetype == Archetype.Powerhouse ? BodyKind.Heavy : archetype == Archetype.HighFlyer ? BodyKind.Light : BodyKind.Standard;
            float bw = kind == BodyKind.Heavy ? 1.18f : kind == BodyKind.Light ? 0.86f : 1f;
            float cx = 85f;
            // Left edge of a part that is widened by the body type (X) or keeps its width but moves out/in (XU).
            float X(float x, float w) => cx + (x + w / 2f - cx) * bw - w * bw / 2f;
            float XU(float x, float w) => cx + (x + w / 2f - cx) * bw - w / 2f;
            // Gear cut: which parts take the gear colour.
            var gear = look.Gear == GearStyle.Auto ? GearStyle.Tights : look.Gear;
            Color legs = gear == GearStyle.Tights || gear == GearStyle.Bodysuit ? look.Primary : look.Skin;
            Color torso = gear == GearStyle.Singlet || gear == GearStyle.Bodysuit ? look.Primary : look.Skin;
            Color trunks = gear == GearStyle.Tights ? look.Secondary : look.Primary;
            Color pads = look.CustomPads ? look.Pads : Color.Lerp(look.Secondary, Color.white, 0.5f);

            Part(root, X(50, 28), 150, 28 * bw, 70, legs, scale);   // leg L
            Part(root, X(92, 28), 150, 28 * bw, 70, legs, scale);    // leg R
            Part(root, X(50, 28), 180, 28 * bw, 12, pads, scale, 3); // knee pad L
            Part(root, X(92, 28), 180, 28 * bw, 12, pads, scale, 3); // knee pad R
            Part(root, X(46, 36), 206, 36 * bw, 18, look.Secondary, scale); // boot L
            Part(root, X(90, 36), 206, 36 * bw, 18, look.Secondary, scale); // boot R
            Part(root, XU(18, 26), 84, 26, 66, look.Skin, scale);          // arm L
            Part(root, XU(126, 26), 84, 26, 66, look.Skin, scale);         // arm R
            Part(root, XU(12, 38), 140, 38, 30, look.Secondary, scale, 14); // wrist tape / glove L
            Part(root, XU(120, 38), 140, 38, 30, look.Secondary, scale, 14); // wrist tape / glove R
            Part(root, X(42, 86), 78, 86 * bw, 82, torso, scale, 10);     // torso
            Part(root, X(42, 86), 128, 86 * bw, 34, trunks, scale, 6);    // trunks
            Part(root, X(42, 86), 126, 86 * bw, 6, look.Secondary, scale, 2); // waistband
            Part(root, 43, 4, 84, 80, look.Head == HeadVariant.Mask ? look.Secondary : look.Skin, scale, 34);
            switch (look.Head)
            {
                case HeadVariant.ShortHair: Part(root, 43, 0, 84, 26, look.Hair, scale, 20); break;
                case HeadVariant.Mohawk: Part(root, 74, -14, 22, 36, look.Hair, scale, 8); break;
                case HeadVariant.LongHair:
                    Part(root, 36, 0, 98, 24, look.Hair, scale, 18);
                    Part(root, 32, 14, 18, 70, look.Hair, scale, 8);
                    Part(root, 120, 14, 18, 70, look.Hair, scale, 8);
                    break;
                case HeadVariant.Mask:
                    Part(root, 56, 30, 20, 14, look.Primary, scale, 6);
                    Part(root, 94, 30, 20, 14, look.Primary, scale, 6);
                    break;
            }
            // Eyes (on top of everything on the head)
            Part(root, 64, 38, 10, 12, UiKit.Ink, scale, 4);
            Part(root, 96, 38, 10, 12, UiKit.Ink, scale, 4);
            return root;
        }

        static VisualElement Part(VisualElement parent, float x, float y, float w, float h, Color c, float s, float radius = 4)
        {
            var p = new VisualElement();
            p.pickingMode = PickingMode.Ignore;
            p.style.position = Position.Absolute;
            p.style.left = x * s; p.style.top = y * s; p.style.width = w * s; p.style.height = h * s;
            p.style.backgroundColor = c;
            UiKit.Border(p, Mathf.Max(2f, 3f * s), UiKit.Ink);
            UiKit.Radius(p, radius * s);
            parent.Add(p);
            return p;
        }
    }
}
