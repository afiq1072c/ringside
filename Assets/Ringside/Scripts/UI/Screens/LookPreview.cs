using Ringside.Data;
using Ringside.Sim;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>A wrestler standing in a 170 x 230 box (times scale): New Game and the locker's identity card.</summary>
    public static class LookPreview
    {
        public static VisualElement Build(WrestlerLook look, float scale = 1f, Archetype? archetype = null, string name = null) =>
            WrestlerPortrait.Body(look, archetype ?? Archetype.Technician, name, 170 * scale, 230 * scale);
    }
}
