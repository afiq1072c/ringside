using Ringside.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>Chunky placeholder portrait of a WrestlerLook built from boxes (big head, big hands). SPRITE SWAP POINT.</summary>
    public static class LookPreview
    {
        public static VisualElement Build(WrestlerLook look, float scale = 1f)
        {
            var root = new VisualElement();
            root.style.width = 150 * scale; root.style.height = 230 * scale;
            root.style.flexShrink = 0;

            Part(root, 40, 150, 28, 70, look.Primary, scale);   // leg L
            Part(root, 82, 150, 28, 70, look.Primary, scale);   // leg R
            Part(root, 36, 206, 36, 18, look.Secondary, scale); // boot L
            Part(root, 80, 206, 36, 18, look.Secondary, scale); // boot R
            Part(root, 8, 84, 26, 66, look.Skin, scale);        // arm L
            Part(root, 116, 84, 26, 66, look.Skin, scale);      // arm R
            Part(root, 2, 140, 38, 30, look.Skin, scale, 14);   // big hand L
            Part(root, 110, 140, 38, 30, look.Skin, scale, 14); // big hand R
            Part(root, 32, 78, 86, 82, look.Skin, scale, 10);   // torso
            Part(root, 32, 128, 86, 34, look.Primary, scale, 6); // trunks
            var head = Part(root, 33, 4, 84, 80, look.Head == HeadVariant.Mask ? look.Secondary : look.Skin, scale, 34);
            switch (look.Head)
            {
                case HeadVariant.ShortHair: Part(root, 33, 0, 84, 26, look.Hair, scale, 20); break;
                case HeadVariant.Mohawk: Part(root, 64, -14, 22, 36, look.Hair, scale, 8); break;
                case HeadVariant.LongHair:
                    Part(root, 26, 0, 98, 24, look.Hair, scale, 18);
                    Part(root, 22, 14, 18, 70, look.Hair, scale, 8);
                    Part(root, 110, 14, 18, 70, look.Hair, scale, 8);
                    break;
                case HeadVariant.Mask:
                    Part(root, 46, 30, 20, 14, look.Primary, scale, 6);
                    Part(root, 84, 30, 20, 14, look.Primary, scale, 6);
                    break;
            }
            // Eyes (on top of everything on the head)
            Part(root, 54, 38, 10, 12, UiKit.Ink, scale, 4);
            Part(root, 86, 38, 10, 12, UiKit.Ink, scale, 4);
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
