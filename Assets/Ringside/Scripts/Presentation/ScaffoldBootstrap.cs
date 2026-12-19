using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Milestone 0 placeholder: proves the scene runs and the pure-C# Core assembly links.
    /// Draws one 6-rect placeholder wrestler that idles with a simple squash-and-stretch.
    /// This is NOT the PoseAnimator (that arrives in Milestone 3) and will be deleted then.
    /// </summary>
    public sealed class ScaffoldBootstrap : MonoBehaviour
    {
        // SPRITE SWAP POINT: these rects become drawn sprites later. Part names match the
        // Milestone 3 rig (head, torso, armL, armR, legL, legR).
        static readonly (string name, Vector2 pos, Vector2 size, Color color)[] Parts =
        {
            ("legL",  new Vector2(-0.35f, -1.3f), new Vector2(0.45f, 1.1f), new Color(0.20f, 0.20f, 0.30f)),
            ("legR",  new Vector2( 0.35f, -1.3f), new Vector2(0.45f, 1.1f), new Color(0.20f, 0.20f, 0.30f)),
            ("torso", new Vector2( 0.00f,  0.0f), new Vector2(1.40f, 1.6f), new Color(0.90f, 0.25f, 0.20f)),
            ("armL",  new Vector2(-1.00f,  0.1f), new Vector2(0.50f, 1.3f), new Color(0.95f, 0.75f, 0.55f)),
            ("armR",  new Vector2( 1.00f,  0.1f), new Vector2(0.50f, 1.3f), new Color(0.95f, 0.75f, 0.55f)),
            ("head",  new Vector2( 0.00f,  1.35f), new Vector2(1.10f, 1.0f), new Color(0.95f, 0.75f, 0.55f)),
        };

        Transform _torso;

        void Start()
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            int order = 0;
            foreach (var p in Parts)
            {
                var go = new GameObject(p.name);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = p.pos;
                go.transform.localScale = new Vector3(p.size.x, p.size.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = p.color;
                sr.sortingOrder = order++;
                if (p.name == "torso") _torso = go.transform;
            }
        }

        void Update()
        {
            // Placeholder idle: squash/stretch on the torso only.
            if (_torso == null) return;
            float s = Mathf.Sin(Time.time * 3f) * 0.06f;
            _torso.localScale = new Vector3(1.40f * (1f - s), 1.6f * (1f + s), 1f);
        }

        void OnGUI()
        {
            GUI.Label(new Rect(16, 16, 600, 24), $"RINGSIDE: Milestone 0 scaffold | Core Balance v{Balance.Version}");
        }
    }
}
