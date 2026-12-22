using UnityEngine;
using UnityEngine.UIElements;

namespace Ringside.UI
{
    /// <summary>
    /// Keeps <see cref="PadNav.Guard"/> on a UIDocument. A component because a document makes a new root element each
    /// time it is re-enabled.
    /// </summary>
    public sealed class PadGuard : MonoBehaviour
    {
        VisualElement _guarded;

        void Update()
        {
            var doc = GetComponent<UIDocument>();
            var root = doc != null ? doc.rootVisualElement : null;
            if (root == null || root == _guarded) return;
            _guarded = root;
            PadNav.Guard(root);
        }
    }
}
